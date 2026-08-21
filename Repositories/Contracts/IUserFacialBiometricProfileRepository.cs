using BakeryPay.Backend.Entities;

namespace BakeryPay.Backend.Interfaces.Repositories;

public interface IUserFacialBiometricProfileRepository : IGenericRepository<UserFacialBiometricProfile>
{
    Task<UserFacialBiometricProfile?> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
}
