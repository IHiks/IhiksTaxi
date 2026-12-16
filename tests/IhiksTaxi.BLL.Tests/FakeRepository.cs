using IhiksTaxi.Interfaces;

namespace IhiksTaxi.BLL.Tests;

internal sealed class FakeRepository<T> : IRepository<T> where T : class
{
	private readonly Func<T, int> _getId;
	private readonly Action<T, int> _setId;

	public FakeRepository(Func<T, int> getId, Action<T, int> setId)
	{
		_getId = getId;
		_setId = setId;
	}

	public List<T> Items { get; } = new();
	public IQueryable<T> Query() => Items.AsQueryable();
	public Task<T?> FindAsync(int id, CancellationToken ct = default)
		=> Task.FromResult(Items.FirstOrDefault(x => _getId(x) == id));
	public void Add(T entity) => Items.Add(entity);

	public void AssignIds()
	{
		var next = Items.Select(_getId).DefaultIfEmpty().Max() + 1;
		foreach (var item in Items.Where(x => _getId(x) == 0))
			_setId(item, next++);
	}
}
