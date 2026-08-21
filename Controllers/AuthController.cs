using System.Security.Claims;
using BakeryPay.Backend.DTOs.Auth;
using BakeryPay.Backend.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BakeryPay.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IFacialAuthenticationService _facialAuthenticationService;

    public AuthController(IAuthService authService, IFacialAuthenticationService facialAuthenticationService)
    {
        _authService = authService;
        _facialAuthenticationService = facialAuthenticationService;
    }

    [AllowAnonymous]
    [HttpPost("register-cashier")]
    public async Task<IActionResult> RegisterCashier([FromBody] RegisterCashierRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _authService.RegisterCashierAsync(request, cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(request, cancellationToken);
        return result.Success ? Ok(result) : Unauthorized(result);
    }

    [AllowAnonymous]
    [HttpPost("biometric-login")]
    public async Task<IActionResult> BiometricLogin([FromBody] BiometricLoginRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _authService.BiometricLoginAsync(request, cancellationToken);
        return result.Success ? Ok(result) : Unauthorized(result);
    }

    [AllowAnonymous]
    [HttpPost("facial-login")]
    public async Task<IActionResult> FacialLogin([FromBody] FacialLoginRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _facialAuthenticationService.LoginAsync(request, cancellationToken);
        return result.Success ? Ok(result) : Unauthorized(result);
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto request, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _authService.ChangePasswordAsync(userId.Value, request, cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [Authorize]
    [HttpPost("register-biometric")]
    public async Task<IActionResult> RegisterBiometric([FromBody] RegisterBiometricRequestDto request, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _authService.RegisterBiometricAsync(userId.Value, request, cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [Authorize]
    [HttpPost("register-facial")]
    public async Task<IActionResult> RegisterFacial([FromBody] RegisterFacialBiometricRequestDto request, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();
        var result = await _facialAuthenticationService.RegisterAsync(userId.Value, request, cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    private Guid? GetCurrentUserId()
    {
        var claimValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claimValue, out var userId) ? userId : null;
    }
}
