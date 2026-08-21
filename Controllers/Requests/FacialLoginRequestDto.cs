namespace BakeryPay.Backend.DTOs.Auth;

public class FacialLoginRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string ImageBase64 { get; set; } = string.Empty;
}
