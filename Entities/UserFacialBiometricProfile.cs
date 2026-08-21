using BakeryPay.Backend.Shared.Common;

namespace BakeryPay.Backend.Entities;

public class UserFacialBiometricProfile : AuditableEntity
{
    public Guid UserId { get; set; }
    public byte[] ProtectedTemplate { get; set; } = Array.Empty<byte>();
    public string TemplateAlgorithm { get; set; } = "InsightFace";
    public string TemplateVersion { get; set; } = "buffalo_l";
    public decimal EnrollmentQuality { get; set; }
    public DateTime EnrolledAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastUsedAtUtc { get; set; }

    public User? User { get; set; }
}
