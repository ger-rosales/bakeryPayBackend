using BakeryPay.Backend.Shared.Extensions;
using BakeryPay.Backend.DTOs.Receipts;
using BakeryPay.Backend.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BakeryPay.Backend.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class ReceiptsController : ControllerBase
{
    private readonly IReceiptService _receiptService;
    private readonly IPaymentService _paymentService;

    public ReceiptsController(IReceiptService receiptService, IPaymentService paymentService)
    {
        _receiptService = receiptService;
        _paymentService = paymentService;
    }

    [HttpGet("payment/{paymentId:guid}")]
    public async Task<IActionResult> GetByPayment(Guid paymentId, CancellationToken cancellationToken)
    {
        var payment = await _paymentService.GetByIdAsync(paymentId, cancellationToken);
        if (payment is null)
        {
            return NotFound();
        }

        var currentProviderId = User.GetProviderId();
        if (User.IsInRole("Provider") && currentProviderId != payment.ProviderId)
        {
            return Forbid();
        }

        return Ok(await _receiptService.GetByPaymentIdAsync(paymentId, cancellationToken));
    }

    [HttpPost("upload")]
    [Authorize(Roles = "Administrator,Cashier")]
    [RequestSizeLimit(10_000_000)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload([FromForm] UploadReceiptRequest request, CancellationToken cancellationToken)
    {
        if (request.File is null)
        {
            return BadRequest("Debes seleccionar un archivo.");
        }

        await using var stream = request.File.OpenReadStream();
        var result = await _receiptService.UploadAsync(
            new UploadReceiptContentDto
            {
                PaymentId = request.PaymentId,
                FileName = request.File.FileName,
                ContentType = request.File.ContentType,
                Length = request.File.Length,
                Content = stream
            },
            cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("download/{id:guid}")]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var receipt = await _receiptService.GetAvailableForDownloadAsync(id, cancellationToken);
        if (receipt is null)
        {
            return NotFound();
        }

        var payment = await _paymentService.GetByIdAsync(receipt.PaymentId, cancellationToken);
        if (payment is null)
        {
            return NotFound();
        }

        var currentProviderId = User.GetProviderId();
        if (User.IsInRole("Provider") && currentProviderId != payment.ProviderId)
        {
            return Forbid();
        }

        return PhysicalFile(receipt.StoragePath, receipt.ContentType, receipt.FileName);
    }
}
