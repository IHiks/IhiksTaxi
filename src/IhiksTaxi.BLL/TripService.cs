using IhiksTaxi.DomainModel;
using IhiksTaxi.Interfaces;

namespace IhiksTaxi.BLL;

public sealed class TripService
{
	private readonly ITaxiUnitOfWorkFactory _factory;
	private readonly IRouteService _routes;
	private readonly IGeocoder _geocoder;

	public TripService(ITaxiUnitOfWorkFactory factory, IRouteService routes, IGeocoder geocoder)
	{
		_factory = factory;
		_routes = routes;
		_geocoder = geocoder;
	}

	public async Task<IReadOnlyList<GeocodeResult>> FindAddressesAsync(string street, string house,
		CancellationToken ct = default)
	{
		var trimmedStreet = (street ?? string.Empty).Trim();
		var trimmedHouse = (house ?? string.Empty).Trim();

		var found = await _geocoder.SearchAsync(trimmedStreet, trimmedHouse, ct);

		if (found.Count > 0)
			return found;

		var streets = await GetStreetsAsync(ct);
		var center = streets.FirstOrDefault(s => NameMatches(s.Name, trimmedStreet))
			?? streets.FirstOrDefault(s => trimmedStreet.Length >= 4 && s.Name.Contains(trimmedStreet, StringComparison.OrdinalIgnoreCase));

		if (center is null)
			return Array.Empty<GeocodeResult>();

		return new[]
		{
			new GeocodeResult
			{
				DisplayName = ComposePlace(center.Name, trimmedHouse),
				Point = center.ToGeoPoint(),
				Exact = false,
				FromStreetFallback = true,
			},
		};
	}

	public Task<IReadOnlyList<GeocodeResult>> SearchAddressesAsync(string query,
		CancellationToken ct = default)
	{
		var (street, house) = AddressQuery.Parse(query);
		if (street.Length == 0)
			return Task.FromResult<IReadOnlyList<GeocodeResult>>(Array.Empty<GeocodeResult>());

		return FindAddressesAsync(street, house, ct);
	}

	public async Task<FareEstimate> EstimateAsync(int fromStreetId, int toStreetId, int tariffId,
		CancellationToken ct = default)
	{
		var streets = await GetStreetsAsync(ct);
		var from = FindStreet(streets, fromStreetId, "отправления").ToGeoPoint();
		var to = FindStreet(streets, toStreetId, "назначения").ToGeoPoint();

		return await EstimateAsync(from, to, tariffId, ct);
	}

	public async Task<FareEstimate> EstimateAsync(GeoPoint from, GeoPoint to, int tariffId,
		CancellationToken ct = default)
	{
		var route = await _routes.GetRouteAsync(from, to, ct);
		await using var db = await _factory.CreateAsync(ct);
		var tariff = await db.Queries.GetTariffAsync(tariffId, ct)
			?? throw new InvalidOperationException("Тариф не найден.");
		var cost = FareCalculator.Calculate(tariff, route.DistanceKm, route.DurationMin);

		return new FareEstimate
		{
			DistanceKm = route.DistanceKm,
			DurationMin = route.DurationMin,
			Cost = cost,
			IsApproximate = !route.IsRoadRoute,
			Geometry = route.Geometry,
		};
	}

	public async Task<string?> GetApproachGeometryAsync(GeoPoint origin, GeoPoint pickup,
		CancellationToken ct = default)
	{
		var route = await _routes.GetRouteAsync(origin, pickup, ct);
		return route.IsRoadRoute ? route.Geometry : null;
	}

	public async Task<IReadOnlyList<TariffInfo>> GetTariffsAsync(CancellationToken ct = default)
	{
		await using var db = await _factory.CreateAsync(ct);
		return await db.Queries.GetTariffsAsync(ct);
	}

	public async Task<IReadOnlyList<StreetInfo>> GetStreetsAsync(CancellationToken ct = default)
	{
		await using var db = await _factory.CreateAsync(ct);
		return await db.Queries.GetStreetsAsync(ct);
	}

	public async Task<IReadOnlyList<DriverMapPoint>> GetDriverMapPointsAsync(CancellationToken ct = default)
	{
		await using var db = await _factory.CreateAsync(ct);
		return await db.Queries.GetDriverMapPointsAsync(ct);
	}

	public async Task<PassengerInfo?> GetPassengerAsync(int passengerId, CancellationToken ct = default)
	{
		await using var db = await _factory.CreateAsync(ct);
		return await db.Queries.GetPassengerAsync(passengerId, ct);
	}

	public async Task<TripInfo?> GetActiveTripAsync(int passengerId, CancellationToken ct = default)
	{
		await using var db = await _factory.CreateAsync(ct);
		return await db.Queries.GetActiveTripAsync(passengerId, ct);
	}

	public async Task<IReadOnlyList<TripInfo>> GetHistoryAsync(int passengerId, CancellationToken ct = default)
	{
		await using var db = await _factory.CreateAsync(ct);
		return await db.Queries.GetHistoryAsync(passengerId, ct);
	}

	public async Task<TripInfo> CreateTripAsync(int passengerId, int tariffId, int fromStreetId, string fromHouse,
		int toStreetId, string toHouse, CancellationToken ct = default)
	{
		var streets = await GetStreetsAsync(ct);
		var fromStreet = FindStreet(streets, fromStreetId, "отправления");
		var toStreet = FindStreet(streets, toStreetId, "назначения");

		return await CreateTripAsync(passengerId, tariffId,
			(fromStreet.Name, fromHouse, fromStreet.ToGeoPoint()),
			(toStreet.Name, toHouse, toStreet.ToGeoPoint()), ct);
	}

	public async Task<TripInfo> CreateTripAsync(int passengerId, int tariffId,
		(string Name, string House, GeoPoint Point) fromAddress,
		(string Name, string House, GeoPoint Point) toAddress, CancellationToken ct = default)
	{
		var route = await _routes.GetRouteAsync(fromAddress.Point, toAddress.Point, ct);

		await using var db = await _factory.CreateAsync(ct);
		var tariff = await db.Queries.GetTariffAsync(tariffId, ct)
			?? throw new InvalidOperationException("Тариф не найден.");

		var cost = FareCalculator.Calculate(tariff, route.DistanceKm, route.DurationMin);

		await db.BeginTransactionAsync(ct);
		var trip = new Trip
		{
			PassengerId = passengerId,
			TariffId = tariffId,
			FromAddress = ComposePlace(fromAddress.Name, fromAddress.House),
			ToAddress = ComposePlace(toAddress.Name, toAddress.House),
			DistanceKm = route.DistanceKm,
			DurationMin = route.DurationMin,
			Cost = cost,
			CreatedAt = DateTime.Now,
			TripStatusId = StatusId(db, TripStatusNames.Created),
		};
		db.Trips.Add(trip);
		await db.SaveAsync(ct);

		var assigned = await AssignDriverAsync(db, trip.Id, tariffId, fromAddress.Point, ct);
		trip.TripStatusId = StatusId(db, assigned
			? TripStatusNames.DriverAssigned
			: TripStatusNames.SearchingDriver);
		await db.SaveAsync(ct);
		var result = await GetRequiredTripAsync(db, trip.Id, ct);
		await db.CommitAsync(ct);

		return result;
	}

	public async Task<TripInfo> SearchDriverAsync(int tripId, CancellationToken ct = default)
	{
		await using var db = await _factory.CreateAsync(ct);
		await db.BeginTransactionAsync(ct);
		var trip = await GetRequiredTripAsync(db, tripId, ct);

		if (trip.StatusName != TripStatusNames.SearchingDriver)
			throw new InvalidOperationException("Поиск водителя возможен только до его назначения.");

		var assigned = await AssignDriverAsync(db, tripId, trip.TariffId, null, ct);
		var entity = await RequiredTripAsync(db, tripId, ct);
		entity.TripStatusId = StatusId(db, assigned
			? TripStatusNames.DriverAssigned
			: TripStatusNames.SearchingDriver);
		await db.SaveAsync(ct);
		var result = await GetRequiredTripAsync(db, tripId, ct);
		await db.CommitAsync(ct);

		return result;
	}

	public async Task<TripInfo> AdvanceAsync(int tripId, CancellationToken ct = default)
	{
		await using var db = await _factory.CreateAsync(ct);
		var trip = await GetRequiredTripAsync(db, tripId, ct);

		var next = TripStatusRules.Next(trip.StatusName)
			?? throw new InvalidOperationException($"Поездку из состояния «{trip.StatusName}» дальше перевести нельзя.");

		if (next == TripStatusNames.DriverAssigned && trip.DriverId is null)
			throw new InvalidOperationException("Сначала необходимо назначить водителя.");

		var entity = await RequiredTripAsync(db, tripId, ct);
		entity.TripStatusId = StatusId(db, next);

		if (next == TripStatusNames.Completed)
			await ParkDriverAtDestinationAsync(db, trip, ct);

		await db.SaveAsync(ct);
		return await GetRequiredTripAsync(db, tripId, ct);
	}

	public async Task<TripInfo> CancelAsync(int tripId, CancellationToken ct = default)
	{
		await using var db = await _factory.CreateAsync(ct);
		var trip = await GetRequiredTripAsync(db, tripId, ct);

		if (!TripStatusRules.CanCancel(trip.StatusName))
			throw new InvalidOperationException($"Поездку из состояния «{trip.StatusName}» отменить нельзя.");

		var entity = await RequiredTripAsync(db, tripId, ct);
		entity.TripStatusId = StatusId(db, TripStatusNames.Cancelled);
		await db.SaveAsync(ct);
		return await GetRequiredTripAsync(db, tripId, ct);
	}

	public async Task RateAsync(int tripId, int rate, CancellationToken ct = default)
	{
		if (rate is < 1 or > 5)
			throw new ArgumentOutOfRangeException(nameof(rate), "Оценка должна быть от 1 до 5.");

		await using var db = await _factory.CreateAsync(ct);
		var trip = await GetRequiredTripAsync(db, tripId, ct);

		if (trip.StatusName != TripStatusNames.Completed)
			throw new InvalidOperationException("Оценить можно только завершённую поездку.");

		if (trip.DriverId is null)
			throw new InvalidOperationException("У поездки нет водителя, оценивать нечего.");

		var rating = db.Ratings.Query().SingleOrDefault(r => r.TripId == tripId);
		if (rating is null)
			db.Ratings.Add(new Rating { TripId = tripId, DriverId = trip.DriverId.Value, Rate = rate });
		else
			rating.Rate = rate;
		await db.SaveAsync(ct);
	}

	private async Task ParkDriverAtDestinationAsync(ITaxiUnitOfWork db, TripInfo trip, CancellationToken ct)
	{
		if (trip.DriverId is null)
			return;

		var (street, house) = AddressQuery.Parse(trip.ToAddress);
		var found = await FindAddressesAsync(street, house, ct);
		if (found.Count == 0)
			return;

		var point = found[0].Point;
		var streets = await db.Queries.GetStreetsAsync(ct);
		var nearest = streets
			.OrderBy(s => GeoDistance.Km(s.ToGeoPoint(), point))
			.FirstOrDefault();

		if (nearest is not null)
		{
			var driver = await db.Drivers.FindAsync(trip.DriverId.Value, ct)
				?? throw new InvalidOperationException("Водитель не найден.");
			driver.CurrentStreetId = nearest.Id;
		}
	}

	private static async Task<bool> AssignDriverAsync(ITaxiUnitOfWork db, int tripId, int tariffId, GeoPoint? from, CancellationToken ct)
	{
		var candidates = await db.Queries.GetDriverCandidatesAsync(tariffId, ct);
		var remaining = candidates.ToList();

		while (true)
		{
			var candidate = DriverSelector.Select(remaining, tariffId, from);
			if (candidate is null)
				return false;

			if (await db.TryAssignDriverAsync(tripId, candidate.DriverId, ct))
				return true;

			remaining.Remove(candidate);
		}
	}

	private static async Task<TripInfo> GetRequiredTripAsync(ITaxiUnitOfWork db, int tripId, CancellationToken ct)
		=> await db.Queries.GetTripAsync(tripId, ct)
			?? throw new InvalidOperationException("Поездка не найдена.");

	private static async Task<Trip> RequiredTripAsync(ITaxiUnitOfWork db, int tripId, CancellationToken ct)
		=> await db.Trips.FindAsync(tripId, ct)
			?? throw new InvalidOperationException("Поездка не найдена.");

	private static int StatusId(ITaxiUnitOfWork db, string name)
		=> db.TripStatuses.Query().SingleOrDefault(s => s.Name == name)?.Id
			?? throw new InvalidOperationException($"Статус «{name}» не найден в справочнике.");

	private static StreetInfo FindStreet(IReadOnlyList<StreetInfo> streets, int streetId, string role)
		=> streets.FirstOrDefault(s => s.Id == streetId)
			?? throw new InvalidOperationException($"Улица {role} не найдена.");

	private static bool NameMatches(string stored, string requested)
	{
		var a = Normalize(stored);
		var b = Normalize(requested);

		return a.Length > 0 && a == b || a.Length > 0 && b.Length > 0 && a.Contains(b, StringComparison.Ordinal);

		static string Normalize(string value)
		{
			var parts = (value ?? string.Empty)
				.ToLowerInvariant()
				.Split(new[] { ' ', '.', ',' }, StringSplitOptions.RemoveEmptyEntries);

			Array.Sort(parts, StringComparer.Ordinal);
			return string.Join(" ", parts);
		}
	}

	private static string ComposePlace(string streetName, string? house)
	{
		var trimmed = (house ?? string.Empty).Trim();
		return trimmed.Length == 0 ? streetName : $"{streetName}, {trimmed}";
	}
}
