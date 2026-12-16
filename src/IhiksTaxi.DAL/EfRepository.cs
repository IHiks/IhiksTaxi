using IhiksTaxi.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace IhiksTaxi.DAL;

internal sealed class EfRepository<T> : IRepository<T> where T : class
{
	private readonly DbSet<T> _set;

	public EfRepository(IhiksTaxiDbContext db) => _set = db.Set<T>();

	public IQueryable<T> Query() => _set;

	public async Task<T?> FindAsync(int id, CancellationToken ct = default)
		=> await _set.FindAsync(new object[] { id }, ct);

	public void Add(T entity) => _set.Add(entity);
}
