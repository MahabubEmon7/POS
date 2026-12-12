using Microsoft.EntityFrameworkCore;
using POS.Application.Common.Interfaces;
using POS.Domain.Entities;

namespace POS.Infrastructure.Persistence.Repositories;

public class CustomerRepository : GenericRepository<Customer>, ICustomerRepository
{
    public CustomerRepository(PosDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Customer>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Where(c => !c.IsDeleted && c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Customer?> GetByPhoneAsync(
        string phone,
        CancellationToken cancellationToken = default)
    {
        var normalized = phone.Trim();
        return await DbSet
            .AsNoTracking()
            .Where(c => !c.IsDeleted && c.Phone != null)
            .FirstOrDefaultAsync(c => c.Phone == normalized, cancellationToken);
    }

    public async Task<Customer?> GetByIdWithPaymentsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Include(c => c.DuePayments.OrderByDescending(p => p.PaidAtUtc))
                .ThenInclude(p => p.CollectedByUser)
            .Where(c => !c.IsDeleted)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }
}
