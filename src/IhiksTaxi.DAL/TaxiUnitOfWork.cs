using IhiksTaxi.DomainModel;
using IhiksTaxi.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace IhiksTaxi.DAL;

internal sealed class TaxiUnitOfWork : ITaxiUnitOfWork
{
	private readonly IhiksTaxiDbContext _db;
	private IDbContextTransaction? _transaction;

	public TaxiUnitOfWork(IhiksTaxiDbContext db)
	{
		_db = db;
		Passengers = new EfRepository<Passenger>(db);
		Drivers = new EfRepository<Driver>(db);
		Trips = new EfRepository<Trip>(db);
		TripStatuses = new EfRepository<TripStatus>(db);
		Ratings = new EfRepository<Rating>(db);
		Queries = new TaxiQueries(db);
	}

	public IRepository<Passenger> Passengers { get; }
	public IRepository<Driver> Drivers { get; }
	public IRepository<Trip> Trips { get; }
	public IRepository<TripStatus> TripStatuses { get; }
	public IRepository<Rating> Ratings { get; }
	public ITaxiQueries Queries { get; }

	public async Task BeginTransactionAsync(CancellationToken ct = default)
		=> _transaction = await _db.Database.BeginTransactionAsync(ct);

	public async Task<bool> TryAssignDriverAsync(int tripId, int driverId, CancellationToken ct = default)
	{
		var statuses = await _db.TripStatuses.ToDictionaryAsync(s => s.Name, s => s.Id, ct);
		var assigned = statuses[TripStatusNames.DriverAssigned];
		var completed = statuses[TripStatusNames.Completed];
		var cancelled = statuses[TripStatusNames.Cancelled];

		var affected = await _db.Trips
			.Where(t => t.Id == tripId && !_db.Trips.Any(other => other.DriverId == driverId
				&& other.Id != tripId && other.TripStatusId != completed && other.TripStatusId != cancelled))
			.ExecuteUpdateAsync(setters => setters
				.SetProperty(t => t.DriverId, driverId)
				.SetProperty(t => t.TripStatusId, assigned), ct);

		if (affected != 1)
			return false;

		var trip = await _db.Trips.FindAsync(new object[] { tripId }, ct);
		if (trip is not null)
			await _db.Entry(trip).ReloadAsync(ct);
		return true;
	}

	public async Task SaveAsync(CancellationToken ct = default) => await _db.SaveChangesAsync(ct);

	public async Task CommitAsync(CancellationToken ct = default)
		=> await _transaction!.CommitAsync(ct);

	public async ValueTask DisposeAsync()
	{
		if (_transaction is not null)
			await _transaction.DisposeAsync();
		await _db.DisposeAsync();
	}
}
