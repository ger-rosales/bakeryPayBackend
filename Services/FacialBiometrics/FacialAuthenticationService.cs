using BakeryPay.Backend.DTOs.Auth;
using BakeryPay.Backend.Entities;
using BakeryPay.Backend.Interfaces.Repositories;
using BakeryPay.Backend.Interfaces.Services;
using BakeryPay.Backend.Security.Contracts;
using BakeryPay.Backend.Shared.Common;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;

namespace BakeryPay.Backend.Services.FacialBiometrics;

public sealed class FacialAuthenticationService : IFacialAuthenticationService
{
    private readonly IUserRepository _users;
    private readonly IUserFacialBiometricProfileRepository _profiles;
    private readonly IFacialRecognitionService _recognition;
    private readonly IDataProtector _protector;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IJwtTokenGenerator _jwt;
    private readonly ILogger<FacialAuthenticationService> _logger;
    private readonly double _matchThreshold;
    private readonly int _maximumImageBytes;
    private readonly string _templateAlgorithm;
    private readonly string _templateVersion;

    public FacialAuthenticationService(IUserRepository users, IUserFacialBiometricProfileRepository profiles,
        IFacialRecognitionService recognition, IDataProtectionProvider protectionProvider,
        IUnitOfWork unitOfWork, IJwtTokenGenerator jwt, ILogger<FacialAuthenticationService> logger,
        IOptions<FacialBiometricSettings> facialSettings)
    {
        _users = users; _profiles = profiles; _recognition = recognition;
        _protector = protectionProvider.CreateProtector("BakeryPay.FacialTemplate.v1");
        _unitOfWork = unitOfWork; _jwt = jwt; _logger = logger;
        _matchThreshold = facialSettings.Value.MatchThreshold;
        _maximumImageBytes = facialSettings.Value.MaximumImageBytes;
        _templateAlgorithm = facialSettings.Value.TemplateAlgorithm;
        _templateVersion = facialSettings.Value.TemplateVersion;
    }

    public async Task<ServiceResult<AuthResponseDto>> RegisterAsync(Guid userId, RegisterFacialBiometricRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByIdAsync(userId, cancellationToken);
        if (user is null) return ServiceResult<AuthResponseDto>.Fail("Usuario no encontrado.");

        FacialTemplate template;
        try { template = CreateTemplate(request.ImageBase64); }
        catch (InvalidOperationException ex) { return ServiceResult<AuthResponseDto>.Fail(ex.Message); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear la plantilla durante el registro facial del usuario {UserId}.", userId);
            return ServiceResult<AuthResponseDto>.Fail("No se pudo procesar el rostro. Revise que el motor facial local esté instalado.");
        }
        var profile = await _profiles.GetActiveByUserIdAsync(userId, cancellationToken);
        var isNewProfile = profile is null;
        if (profile is null)
        {
            profile = new UserFacialBiometricProfile { UserId = userId };
            await _profiles.AddAsync(profile, cancellationToken);
        }

        profile.ProtectedTemplate = _protector.Protect(template.Embedding);
        profile.TemplateAlgorithm = _templateAlgorithm;
        profile.TemplateVersion = _templateVersion;
        profile.EnrollmentQuality = template.Quality;
        profile.EnrolledAtUtc = DateTime.UtcNow;
        profile.UpdatedAtUtc = DateTime.UtcNow;
        profile.IsActive = true;
        if (!isNewProfile)
        {
            _profiles.Update(profile);
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult<AuthResponseDto>.Ok(_jwt.GenerateToken(user), "Reconocimiento facial registrado correctamente.");
    }

    public async Task<ServiceResult<AuthResponseDto>> LoginAsync(FacialLoginRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), cancellationToken);
        if (user is null) return ServiceResult<AuthResponseDto>.Fail("Credenciales faciales inválidas.");
        var profile = await _profiles.GetActiveByUserIdAsync(user.Id, cancellationToken);
        if (profile is null) return ServiceResult<AuthResponseDto>.Fail("No existe un registro facial activo para este usuario.");

        FacialTemplate presented;
        try { presented = CreateTemplate(request.ImageBase64); }
        catch (InvalidOperationException ex) { return ServiceResult<AuthResponseDto>.Fail(ex.Message); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear la plantilla durante el inicio facial del usuario {UserId}.", user.Id);
            return ServiceResult<AuthResponseDto>.Fail("No se pudo procesar el rostro. Revise que el motor facial local esté instalado.");
        }
        var similarity = _recognition.CalculateSimilarity(_protector.Unprotect(profile.ProtectedTemplate), presented.Embedding);
        _logger.LogInformation("Similitud facial para usuario {UserId}: {Similarity:P2}; umbral: {Threshold:P0}.", user.Id, similarity, _matchThreshold);
        if (similarity < _matchThreshold)
            return ServiceResult<AuthResponseDto>.Fail("El rostro no coincide con el registro.");

        profile.LastUsedAtUtc = DateTime.UtcNow;
        profile.UpdatedAtUtc = DateTime.UtcNow;
        _profiles.Update(profile);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var response = _jwt.GenerateToken(user);
        response.FacialSimilarityPercent = decimal.Round((decimal)(similarity * 100), 2);
        return ServiceResult<AuthResponseDto>.Ok(response, $"Autenticación facial exitosa. Coincidencia: {response.FacialSimilarityPercent:N2}%.");
    }

    private FacialTemplate CreateTemplate(string imageBase64)
    {
        if (string.IsNullOrWhiteSpace(imageBase64))
            throw new InvalidOperationException("La imagen facial es obligatoria.");

        try
        {
            var imageBytes = Convert.FromBase64String(imageBase64);
            if (imageBytes.Length == 0 || imageBytes.Length > _maximumImageBytes)
                throw new InvalidOperationException($"La imagen facial debe tener entre 1 byte y {_maximumImageBytes} bytes.");

            return _recognition.CreateTemplate(imageBytes);
        }
        catch (FormatException) { throw new InvalidOperationException("La imagen facial debe estar codificada en Base64."); }
    }
}
