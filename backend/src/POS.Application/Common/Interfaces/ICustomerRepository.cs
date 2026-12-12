using POS.Domain.Entities;

namespace POS.Application.Common.Interfaces;

public interface ICustomerRepository : IGenericRepository<Customer>
{
    Task<IReadOnlyList<Customer>> GetActiveAsync(CancellationToken cancellationToken = default);
    Task<Customer?> GetByPhoneAsync(string phone, CancellationToken cancellationToken = default);
    Task<Customer?> GetByIdWithPaymentsAsync(Guid id, CancellationToken cancellationToken = default);
}
