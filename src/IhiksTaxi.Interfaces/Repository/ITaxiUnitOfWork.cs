using IhiksTaxi.DomainModel;

namespace IhiksTaxi.Interfaces;

public interface ITaxiUnitOfWork : IAsyncDisposable
{
	IRepository<Passenger> Passengers { get; }
	IRepository<Driver> Drivers { get; }
	IRepository<Trip> Trips { get; }
	IRepository<TripStatus> TripStatuses { get; }
	IRepository<Rating> Ratings { get; }
	ITaxiQueries Queries { get; }

	Task BeginTransactionAsync(CancellationToken ct = default);
	Task<bool> TryAssignDriverAsync(int tripId, int driverId, CancellationToken ct = default);
	Task SaveAsync(CancellationToken ct = default);
	Task CommitAsync(CancellationToken ct = default);
}
