using BakeryPay.Backend.Entities;
using BakeryPay.Backend.Interfaces.Repositories;
using BakeryPay.Backend.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BakeryPay.Backend.Repositories;

public class UserFacialBiometricProfileRepository : GenericRepository<UserFacialBiometricProfile>, IUserFacialBiometricProfileRepository
{
    public UserFacialBiometricProfileRepository(BakeryPayDbContext context) : base(context) { }

    public Task<UserFacialBiometricProfile?> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Context.UserFacialBiometricProfiles.SingleOrDefaultAsync(x => x.UserId == userId && x.IsActive, cancellationToken);
}
