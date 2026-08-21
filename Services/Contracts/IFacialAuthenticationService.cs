using BakeryPay.Backend.DTOs.Auth;
using BakeryPay.Backend.Shared.Common;

namespace BakeryPay.Backend.Interfaces.Services;

public interface IFacialAuthenticationService
{
    Task<ServiceResult<AuthResponseDto>> RegisterAsync(Guid userId, RegisterFacialBiometricRequestDto request, CancellationToken cancellationToken = default);
    Task<ServiceResult<AuthResponseDto>> LoginAsync(FacialLoginRequestDto request, CancellationToken cancellationToken = default);
}
