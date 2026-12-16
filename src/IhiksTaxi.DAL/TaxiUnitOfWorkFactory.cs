using IhiksTaxi.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace IhiksTaxi.DAL;

public sealed class TaxiUnitOfWorkFactory : ITaxiUnitOfWorkFactory
{
	private readonly IDbContextFactory<IhiksTaxiDbContext> _factory;

	public TaxiUnitOfWorkFactory(IDbContextFactory<IhiksTaxiDbContext> factory) => _factory = factory;

	public async Task<ITaxiUnitOfWork> CreateAsync(CancellationToken ct = default)
		=> new TaxiUnitOfWork(await _factory.CreateDbContextAsync(ct));
}
