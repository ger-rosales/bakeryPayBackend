using BakeryPay.Backend.DTOs.Receipts;

namespace BakeryPay.Backend.Interfaces.Services;

public interface IReceiptFileStorageService
{
    Task<(string SafeFileName, string StoredFileName, string StoragePath)> SaveAsync(
        UploadReceiptContentDto dto,
        CancellationToken cancellationToken = default);

    Task DeleteIfExistsAsync(string storagePath, CancellationToken cancellationToken = default);
    bool Exists(string storagePath);
}
