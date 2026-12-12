using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore.Storage;
using POS.Application.Common.Interfaces;
using POS.Domain.Common;
using POS.Infrastructure.Persistence.Repositories;

namespace POS.Infrastructure.Persistence;

/// <summary>
/// EF Core Unit of Work managing repository instances and explicit SQL transactions.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly PosDbContext _context;
    private readonly ConcurrentDictionary<Type, object> _repositories = new();
    private IDbContextTransaction? _transaction;
    private IUserRepository? _users;
    private ICategoryRepository? _categories;
    private IUnitRepository? _units;
    private IProductRepository? _products;
    private ISupplierRepository? _suppliers;
    private IPurchaseRepository? _purchases;
    private IStockLedgerRepository? _stockLedgers;
    private IShiftRepository? _shifts;
    private ISalesRepository? _sales;
    private ICustomerRepository? _customers;
    private ISalesReturnRepository? _returns;
    private IBranchStockRepository? _branchStocks;

    public UnitOfWork(PosDbContext context)
    {
        _context = context;
    }

    public IUserRepository Users => _users ??= new UserRepository(_context);
    public ICategoryRepository Categories => _categories ??= new CategoryRepository(_context);
    public IUnitRepository Units => _units ??= new UnitRepository(_context);
    public IProductRepository Products => _products ??= new ProductRepository(_context);
    public ISupplierRepository Suppliers => _suppliers ??= new SupplierRepository(_context);
    public IPurchaseRepository Purchases => _purchases ??= new PurchaseRepository(_context);
    public IStockLedgerRepository StockLedgers => _stockLedgers ??= new StockLedgerRepository(_context);
    public IShiftRepository Shifts => _shifts ??= new ShiftRepository(_context);
    public ISalesRepository Sales => _sales ??= new SalesRepository(_context);
    public ICustomerRepository Customers => _customers ??= new CustomerRepository(_context);
    public ISalesReturnRepository Returns => _returns ??= new SalesReturnRepository(_context);
    public IBranchStockRepository BranchStocks => _branchStocks ??= new BranchStockRepository(_context);

    public IGenericRepository<T> Repository<T>() where T : BaseEntity
    {
        return (IGenericRepository<T>)_repositories.GetOrAdd(
            typeof(T),
            _ => new GenericRepository<T>(_context));
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is not null)
        {
            return;
        }

        _transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
        {
            return;
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            await _transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await RollbackTransactionAsync(cancellationToken);
            throw;
        }
        finally
        {
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
        {
            return;
        }

        try
        {
            await _transaction.RollbackAsync(cancellationToken);
        }
        finally
        {
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _context.Dispose();
    }
}
