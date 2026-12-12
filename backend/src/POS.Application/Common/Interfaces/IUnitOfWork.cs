using POS.Domain.Common;

namespace POS.Application.Common.Interfaces;

/// <summary>
/// Coordinates atomic persistence and database transactions across repositories.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    IUserRepository Users { get; }
    ICategoryRepository Categories { get; }
    IUnitRepository Units { get; }
    IProductRepository Products { get; }
    ISupplierRepository Suppliers { get; }
    IPurchaseRepository Purchases { get; }
    IStockLedgerRepository StockLedgers { get; }
    IShiftRepository Shifts { get; }
    ISalesRepository Sales { get; }
    ICustomerRepository Customers { get; }
    ISalesReturnRepository Returns { get; }
    IBranchStockRepository BranchStocks { get; }

    IGenericRepository<T> Repository<T>() where T : BaseEntity;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
