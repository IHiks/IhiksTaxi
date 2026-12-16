using IhiksTaxi.DomainModel;
using IhiksTaxi.Interfaces;

namespace IhiksTaxi.BLL;

public static class DemoCarPosition
{
	private const int ApproachDurationMs = 60_000;
	private const int DefaultRideMinutes = 10;

	public static CarMotion? Resolve(string statusName, GeoPoint? origin, GeoPoint? from, GeoPoint? to,
		int? rideMinutes)
		=> statusName switch
		{
			TripStatusNames.DriverAssigned => Stationary(origin),

			TripStatusNames.DriverArriving => from is null || origin is null
				? Stationary(origin ?? from)
				: new CarMotion(origin.Value, from, ApproachDurationMs, false),

			TripStatusNames.PassengerPickedUp => Stationary(from),

			TripStatusNames.InProgress => from is null || to is null
				? Stationary(from ?? to)
				: new CarMotion(from.Value, to, RideDurationMs(rideMinutes), true),

			TripStatusNames.Completed => Stationary(to),

			_ => null,
		};

	private static CarMotion? Stationary(GeoPoint? point)
		=> point is null ? null : new CarMotion(point.Value, null, 0, false);

	private static int RideDurationMs(int? minutes)
		=> (minutes is > 0 ? minutes.Value : DefaultRideMinutes) * 60_000;
}
