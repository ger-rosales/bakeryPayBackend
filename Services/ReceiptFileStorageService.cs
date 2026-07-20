using BakeryPay.Backend.DTOs.Receipts;
using BakeryPay.Backend.Interfaces.Services;

namespace BakeryPay.Backend.Services;

public class ReceiptFileStorageService : IReceiptFileStorageService
{
    private readonly IWebHostEnvironment _environment;

    public ReceiptFileStorageService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<(string SafeFileName, string StoredFileName, string StoragePath)> SaveAsync(
        UploadReceiptContentDto dto,
        CancellationToken cancellationToken = default)
    {
        var uploadsRoot = Path.Combine(_environment.ContentRootPath, "uploads", "receipts");
        Directory.CreateDirectory(uploadsRoot);

        var safeFileName = Path.GetFileName(dto.FileName);
        var storedFileName = $"{Guid.NewGuid()}_{safeFileName}";
        var fullPath = Path.Combine(uploadsRoot, storedFileName);

        await using var output = File.Create(fullPath);
        await dto.Content.CopyToAsync(output, cancellationToken);

        return (safeFileName, storedFileName, fullPath);
    }

    public async Task DeleteIfExistsAsync(string storagePath, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (File.Exists(storagePath))
        {
            File.Delete(storagePath);
        }

        await Task.CompletedTask;
    }

    public bool Exists(string storagePath) => File.Exists(storagePath);
}
