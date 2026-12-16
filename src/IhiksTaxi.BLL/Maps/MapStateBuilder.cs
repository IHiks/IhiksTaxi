using IhiksTaxi.DomainModel;
using IhiksTaxi.Interfaces;

namespace IhiksTaxi.BLL;

public static class MapStateBuilder
{
	public static MapState Build(
		IReadOnlyList<DriverMapPoint> drivers,
		GeoPoint? from, string? fromName,
		GeoPoint? to, string? toName,
		FareEstimate? estimate,
		TripInfo? activeTrip,
		string? approachGeometry = null)
	{
		return new MapState
		{
			From = from,
			FromName = fromName,
			To = to,
			ToName = toName,
			Geometry = estimate?.Geometry,
			ApproachGeometry = approachGeometry,
			IsApproximate = estimate?.IsApproximate ?? false,
			Cars = BuildCars(drivers, from, to, activeTrip),
			StatusName = activeTrip?.StatusName,
		};
	}

	private static IReadOnlyList<MapCar> BuildCars(
		IReadOnlyList<DriverMapPoint> drivers, GeoPoint? from, GeoPoint? to, TripInfo? activeTrip)
	{
		var cars = new List<MapCar>();
		var assignedDriverId = activeTrip?.DriverId;

		if (activeTrip is not null && assignedDriverId is not null)
		{
			var driver = drivers.FirstOrDefault(d => d.DriverId == assignedDriverId);
			var motion = DemoCarPosition.Resolve(activeTrip.StatusName, driver?.Point, from, to,
				activeTrip.DurationMin);

			if (motion is not null)
			{
				cars.Add(new MapCar
				{
					DriverId = assignedDriverId.Value,
					Name = driver?.Name ?? activeTrip.DriverName ?? string.Empty,
					Vehicle = driver?.Vehicle ?? activeTrip.Vehicle ?? string.Empty,
					Point = motion.Value.Point,
					Target = motion.Value.Target,
					DurationMs = motion.Value.DurationMs,
					AlongRoute = motion.Value.AlongRoute,
					AlongApproach = activeTrip.StatusName == TripStatusNames.DriverArriving,
					IsAssigned = true,
				});
			}
		}

		foreach (var driver in drivers)
		{
			if (driver.HasActiveTrip || driver.Point is null || driver.DriverId == assignedDriverId)
				continue;

			cars.Add(new MapCar
			{
				DriverId = driver.DriverId,
				Name = driver.Name,
				Vehicle = driver.Vehicle,
				Point = driver.Point.Value,
				IsAssigned = false,
			});
		}

		return cars;
	}
}
