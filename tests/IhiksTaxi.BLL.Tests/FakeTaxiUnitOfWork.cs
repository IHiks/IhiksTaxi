using IhiksTaxi.DomainModel;
using IhiksTaxi.Interfaces;

namespace IhiksTaxi.BLL.Tests;

internal sealed class FakeTaxiUnitOfWork : ITaxiUnitOfWorkFactory, ITaxiUnitOfWork, ITaxiQueries
{
	public FakeRepository<Passenger> PassengerRows { get; } = new(p => p.Id, (p, id) => p.Id = id);
	public FakeRepository<Driver> DriverRows { get; } = new(d => d.Id, (d, id) => d.Id = id);
	public FakeRepository<Trip> TripRows { get; } = new(t => t.Id, (t, id) => t.Id = id);
	public FakeRepository<TripStatus> StatusRows { get; } = new(s => s.Id, (s, id) => s.Id = id);
	public FakeRepository<Rating> RatingRows { get; } = new(r => r.Id, (r, id) => r.Id = id);
	public List<StreetInfo> Streets { get; } = new();
	public List<TariffInfo> Tariffs { get; } = new();
	public List<DriverCandidate> Candidates { get; } = new();
	public int SaveCount { get; private set; }
	public int CommitCount { get; private set; }
	public int BeginCount { get; private set; }
	public bool FailAssignment { get; set; }
	public bool FailStreets { get; set; }

	public FakeTaxiUnitOfWork()
	{
		var names = new[] { TripStatusNames.Created, TripStatusNames.SearchingDriver,
			TripStatusNames.DriverAssigned, TripStatusNames.DriverArriving,
			TripStatusNames.PassengerPickedUp, TripStatusNames.InProgress,
			TripStatusNames.Completed, TripStatusNames.Cancelled };
		for (var i = 0; i < names.Length; i++)
			StatusRows.Add(new TripStatus { Id = i + 1, Name = names[i] });
	}

	public IRepository<Passenger> Passengers => PassengerRows;
	public IRepository<Driver> Drivers => DriverRows;
	public IRepository<Trip> Trips => TripRows;
	public IRepository<TripStatus> TripStatuses => StatusRows;
	public IRepository<Rating> Ratings => RatingRows;
	public ITaxiQueries Queries => this;

	public Task<ITaxiUnitOfWork> CreateAsync(CancellationToken ct = default)
		=> Task.FromResult<ITaxiUnitOfWork>(this);

	public Task BeginTransactionAsync(CancellationToken ct = default)
	{
		BeginCount++;
		return Task.CompletedTask;
	}

	public Task SaveAsync(CancellationToken ct = default)
	{
		SaveCount++;
		PassengerRows.AssignIds();
		TripRows.AssignIds();
		RatingRows.AssignIds();
		return Task.CompletedTask;
	}

	public Task CommitAsync(CancellationToken ct = default)
	{
		CommitCount++;
		return Task.CompletedTask;
	}

	public ValueTask DisposeAsync() => ValueTask.CompletedTask;

	public Task<bool> TryAssignDriverAsync(int tripId, int driverId, CancellationToken ct = default)
	{
		if (FailAssignment)
			throw new InvalidOperationException("Ошибка назначения");
		var trip = TripRows.Items.Single(t => t.Id == tripId);
		trip.DriverId = driverId;
		trip.TripStatusId = StatusRows.Items.Single(s => s.Name == TripStatusNames.DriverAssigned).Id;
		return Task.FromResult(true);
	}

	public Task<bool> PhoneExistsAsync(string normalizedPhone, CancellationToken ct = default)
		=> Task.FromResult(PassengerRows.Items.Any(p => p.PhoneNormalized == normalizedPhone));

	public Task<PassengerAccount?> GetAccountByPhoneAsync(string normalizedPhone, CancellationToken ct = default)
	{
		var p = PassengerRows.Items.FirstOrDefault(p => p.PhoneNormalized == normalizedPhone);
		return Task.FromResult(p is null ? null : new PassengerAccount
		{
			Id = p.Id, FullName = p.FullName, PhoneNormalized = p.PhoneNormalized!, PasswordHash = p.PasswordHash,
		});
	}

	public Task<PassengerInfo?> GetPassengerAsync(int passengerId, CancellationToken ct = default)
	{
		var p = PassengerRows.Items.FirstOrDefault(p => p.Id == passengerId);
		return Task.FromResult(p is null ? null : new PassengerInfo
		{
			Id = p.Id, FullName = p.FullName, Phone = p.Phone,
		});
	}

	public Task<IReadOnlyList<TariffInfo>> GetTariffsAsync(CancellationToken ct = default)
		=> Task.FromResult<IReadOnlyList<TariffInfo>>(Tariffs);

	public Task<TariffInfo?> GetTariffAsync(int tariffId, CancellationToken ct = default)
		=> Task.FromResult(Tariffs.FirstOrDefault(t => t.Id == tariffId));

	public Task<IReadOnlyList<StreetInfo>> GetStreetsAsync(CancellationToken ct = default)
		=> FailStreets ? throw new InvalidOperationException("Ошибка чтения улиц")
			: Task.FromResult<IReadOnlyList<StreetInfo>>(Streets);

	public Task<TripInfo?> GetTripAsync(int tripId, CancellationToken ct = default)
	{
		var t = TripRows.Items.FirstOrDefault(t => t.Id == tripId);
		return Task.FromResult(t is null ? null : new TripInfo
		{
			Id = t.Id, TariffId = t.TariffId, FromAddress = t.FromAddress, ToAddress = t.ToAddress,
			DistanceKm = t.DistanceKm, DurationMin = t.DurationMin, Cost = t.Cost, CreatedAt = t.CreatedAt,
			StatusName = StatusRows.Items.Single(s => s.Id == t.TripStatusId).Name, DriverId = t.DriverId,
		});
	}

	public Task<TripInfo?> GetActiveTripAsync(int passengerId, CancellationToken ct = default)
		=> Task.FromResult<TripInfo?>(null);

	public Task<IReadOnlyList<TripInfo>> GetHistoryAsync(int passengerId, CancellationToken ct = default)
		=> Task.FromResult<IReadOnlyList<TripInfo>>(Array.Empty<TripInfo>());

	public Task<IReadOnlyList<DriverCandidate>> GetDriverCandidatesAsync(int tariffId, CancellationToken ct = default)
		=> Task.FromResult<IReadOnlyList<DriverCandidate>>(Candidates);

	public Task<IReadOnlyList<DriverMapPoint>> GetDriverMapPointsAsync(CancellationToken ct = default)
		=> Task.FromResult<IReadOnlyList<DriverMapPoint>>(Array.Empty<DriverMapPoint>());
}
