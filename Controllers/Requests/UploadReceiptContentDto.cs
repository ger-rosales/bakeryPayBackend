using System.IO;

namespace BakeryPay.Backend.DTOs.Receipts;

public class UploadReceiptContentDto
{
    public Guid PaymentId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long Length { get; set; }
    public Stream Content { get; set; } = Stream.Null;
}
