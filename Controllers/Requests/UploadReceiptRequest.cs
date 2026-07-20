using Microsoft.AspNetCore.Mvc;

namespace BakeryPay.Backend.DTOs.Receipts;

public class UploadReceiptRequest
{
    [FromForm(Name = "paymentId")]
    public Guid PaymentId { get; set; }

    [FromForm(Name = "file")]
    public IFormFile File { get; set; } = default!;
}
