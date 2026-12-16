namespace IhiksTaxi.Interfaces;

public interface IRepository<T> where T : class
{
	IQueryable<T> Query();
	Task<T?> FindAsync(int id, CancellationToken ct = default);
	void Add(T entity);
}
