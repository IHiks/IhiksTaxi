using IhiksTaxi.Interfaces;
using IhiksTaxi.DomainModel;
using Microsoft.EntityFrameworkCore;

namespace IhiksTaxi.DAL;

internal sealed class TaxiQueries : ITaxiQueries
{
	private readonly IhiksTaxiDbContext db;

	public TaxiQueries(IhiksTaxiDbContext context)
	{
		db = context;
	}

	public async Task<IReadOnlyList<TariffInfo>> GetTariffsAsync(CancellationToken ct = default)
	{
		return await db.Tariffs
			.OrderBy(t => t.Id)
			.Select(t => new TariffInfo
			{
				Id = t.Id,
				Name = t.Name,
				BaseCost = t.BaseCost,
				RatePerKm = t.RatePerKm,
				RatePerMinute = t.RatePerMinute,
				DemandFactorDefault = t.DemandFactorDefault,
			})
			.ToListAsync(ct);
	}

	public async Task<TariffInfo?> GetTariffAsync(int tariffId, CancellationToken ct = default)
	{
		return await db.Tariffs
			.Where(t => t.Id == tariffId)
			.Select(t => new TariffInfo
			{
				Id = t.Id,
				Name = t.Name,
				BaseCost = t.BaseCost,
				RatePerKm = t.RatePerKm,
				RatePerMinute = t.RatePerMinute,
				DemandFactorDefault = t.DemandFactorDefault,
			})
			.FirstOrDefaultAsync(ct);
	}

	public async Task<IReadOnlyList<StreetInfo>> GetStreetsAsync(CancellationToken ct = default)
	{
		return await db.Streets
			.OrderBy(s => s.Name)
			.Select(s => new StreetInfo
			{
				Id = s.Id,
				Name = s.Name,
				Latitude = s.Latitude,
				Longitude = s.Longitude,
			})
			.ToListAsync(ct);
	}

	public async Task<bool> PhoneExistsAsync(string normalizedPhone, CancellationToken ct = default)
	{
		return await db.Passengers.AnyAsync(p => p.PhoneNormalized == normalizedPhone, ct);
	}

	public async Task<PassengerAccount?> GetAccountByPhoneAsync(string normalizedPhone, CancellationToken ct = default)
	{
		return await db.Passengers
			.Where(p => p.PhoneNormalized == normalizedPhone)
			.Select(p => new PassengerAccount
			{
				Id = p.Id,
				FullName = p.FullName,
				PhoneNormalized = p.PhoneNormalized!,
				PasswordHash = p.PasswordHash,
			})
			.FirstOrDefaultAsync(ct);
	}

	public async Task<PassengerInfo?> GetPassengerAsync(int passengerId, CancellationToken ct = default)
	{
		return await db.Passengers
			.Where(p => p.Id == passengerId)
			.Select(p => new PassengerInfo
			{
				Id = p.Id,
				FullName = p.FullName,
				Phone = p.Phone,
				Email = p.Email,
				TripsCount = p.Trips.Count,
			})
			.FirstOrDefaultAsync(ct);
	}

	public async Task<TripInfo?> GetTripAsync(int tripId, CancellationToken ct = default)
	{
		var trip = await TripsWithDetails(db).FirstOrDefaultAsync(t => t.Id == tripId, ct);
		return trip is null ? null : ToTripInfo(trip);
	}

	public async Task<TripInfo?> GetActiveTripAsync(int passengerId, CancellationToken ct = default)
	{
		var statusIds = await GetStatusIdsAsync(db, ct);

		var trip = await TripsWithDetails(db)
			.Where(t => t.PassengerId == passengerId
				&& t.TripStatusId != statusIds[TripStatusNames.Cancelled]
				&& t.TripStatusId != statusIds[TripStatusNames.Completed])
			.OrderByDescending(t => t.Id)
			.FirstOrDefaultAsync(ct);

		return trip is null ? null : ToTripInfo(trip);
	}

	public async Task<IReadOnlyList<TripInfo>> GetHistoryAsync(int passengerId, CancellationToken ct = default)
	{
		var statusIds = await GetStatusIdsAsync(db, ct);

		var trips = await TripsWithDetails(db)
			.Where(t => t.PassengerId == passengerId
				&& (t.TripStatusId == statusIds[TripStatusNames.Completed]
					|| t.TripStatusId == statusIds[TripStatusNames.Cancelled]))
			.OrderByDescending(t => t.CreatedAt)
			.ToListAsync(ct);

		return trips.Select(ToTripInfo).ToList();
	}

	public async Task<IReadOnlyList<DriverCandidate>> GetDriverCandidatesAsync(int tariffId,
		CancellationToken ct = default)
	{
		var statusIds = await GetStatusIdsAsync(db, ct);
		var completed = statusIds[TripStatusNames.Completed];
		var cancelled = statusIds[TripStatusNames.Cancelled];

		var rows = await db.Drivers
			.SelectMany(driver => driver.Vehicles.Where(vehicle => vehicle.TariffId == tariffId),
			(driver, vehicle) => new
			{
				DriverId = driver.Id,
				VehicleId = vehicle.Id,
				vehicle.TariffId,
				Rating = driver.Ratings.Any() ? driver.Ratings.Average(r => (double)r.Rate) : 5,
				CurrentLatitude = driver.CurrentStreet == null ? (decimal?)null : driver.CurrentStreet.Latitude,
				CurrentLongitude = driver.CurrentStreet == null ? (decimal?)null : driver.CurrentStreet.Longitude,
				HasActiveTrip = db.Trips.Any(t => t.DriverId == driver.Id
					&& t.TripStatusId != completed
					&& t.TripStatusId != cancelled),
			}).ToListAsync(ct);

		return rows
			.Select(r => new DriverCandidate
			{
				DriverId = r.DriverId,
				VehicleId = r.VehicleId,
				TariffId = r.TariffId,
				HasActiveTrip = r.HasActiveTrip,
				Rating = r.Rating,
				CurrentPoint = r.CurrentLatitude is null || r.CurrentLongitude is null
					? null
					: new GeoPoint((double)r.CurrentLatitude.Value, (double)r.CurrentLongitude.Value),
			})
			.ToList();
	}

	public async Task<IReadOnlyList<DriverMapPoint>> GetDriverMapPointsAsync(CancellationToken ct = default)
	{
		var statusIds = await GetStatusIdsAsync(db, ct);
		var completed = statusIds[TripStatusNames.Completed];
		var cancelled = statusIds[TripStatusNames.Cancelled];

		var rows = await db.Drivers
			.Select(driver => new
			{
				DriverId = driver.Id,
				driver.FullName,
				Brand = driver.Vehicles.OrderBy(v => v.Id).Select(v => v.Brand).FirstOrDefault(),
				Model = driver.Vehicles.OrderBy(v => v.Id).Select(v => v.Model).FirstOrDefault(),
				Plate = driver.Vehicles.OrderBy(v => v.Id).Select(v => v.Plate).FirstOrDefault(),
				CurrentLatitude = driver.CurrentStreet == null ? (decimal?)null : driver.CurrentStreet.Latitude,
				CurrentLongitude = driver.CurrentStreet == null ? (decimal?)null : driver.CurrentStreet.Longitude,
				HasActiveTrip = db.Trips.Any(t => t.DriverId == driver.Id
					&& t.TripStatusId != completed
					&& t.TripStatusId != cancelled),
			}).ToListAsync(ct);

		return rows
			.Select(r => new DriverMapPoint
			{
				DriverId = r.DriverId,
				Name = r.FullName,
				Vehicle = r.Brand is null ? string.Empty : $"{r.Brand} {r.Model} · {r.Plate}",
				HasActiveTrip = r.HasActiveTrip,
				Point = r.CurrentLatitude is null || r.CurrentLongitude is null
					? null
					: new GeoPoint((double)r.CurrentLatitude.Value, (double)r.CurrentLongitude.Value),
			})
			.ToList();
	}

	private static IQueryable<Trip> TripsWithDetails(IhiksTaxiDbContext db) =>
		db.Trips
			.Include(t => t.TripStatus)
			.Include(t => t.Rating)
			.Include(t => t.Driver!).ThenInclude(d => d.Vehicles)
			.Include(t => t.Driver!).ThenInclude(d => d.Ratings);

	private static async Task<Dictionary<string, int>> GetStatusIdsAsync(IhiksTaxiDbContext db,
		CancellationToken ct) =>
		await db.TripStatuses.ToDictionaryAsync(s => s.Name, s => s.Id, ct);

	private static TripInfo ToTripInfo(Trip trip)
	{
		var vehicle = trip.Driver?.Vehicles.FirstOrDefault(v => v.TariffId == trip.TariffId)
			?? trip.Driver?.Vehicles.FirstOrDefault();

		return new TripInfo
		{
			Id = trip.Id,
			TariffId = trip.TariffId,
			FromAddress = trip.FromAddress,
			ToAddress = trip.ToAddress,
			DistanceKm = trip.DistanceKm,
			DurationMin = trip.DurationMin,
			Cost = trip.Cost,
			CreatedAt = trip.CreatedAt,
			StatusName = trip.TripStatus?.Name ?? string.Empty,
			DriverId = trip.DriverId,
			DriverName = trip.Driver?.FullName,
			DriverPhone = trip.Driver?.Phone,
			Vehicle = vehicle is null ? null : $"{vehicle.Brand} {vehicle.Model}",
			VehiclePlate = vehicle?.Plate,
			VehicleColor = vehicle?.Color,
			Rating = trip.Rating?.Rate,
			DriverRating = trip.Driver?.AverageRating,
		};
	}
}
