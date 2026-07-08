using BakeryPay.Backend.DTOs.Auth;
using BakeryPay.Backend.Entities;

namespace BakeryPay.Backend.Security.Contracts;

public interface IJwtTokenGenerator
{
    AuthResponseDto GenerateToken(User user);
}
