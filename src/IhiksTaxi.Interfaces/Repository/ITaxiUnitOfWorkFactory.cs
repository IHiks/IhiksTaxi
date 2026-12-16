namespace IhiksTaxi.Interfaces;

public interface ITaxiUnitOfWorkFactory
{
	Task<ITaxiUnitOfWork> CreateAsync(CancellationToken ct = default);
}
