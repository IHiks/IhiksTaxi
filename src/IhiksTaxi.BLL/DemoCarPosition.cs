using IhiksTaxi.DomainModel;
using IhiksTaxi.Interfaces;

namespace IhiksTaxi.BLL;

// демонстрационное положение машины назначенного водителя в текущей поездке.
// это чистая функция от статуса: она ничего не сохраняет и не меняет адрес водителя.
public static class DemoCarPosition
{
	// дорога до пассажира показывается коротко, а сама поездка — всё расчётное время
	private const int ApproachDurationMs = 60_000;
	private const int DefaultRideMinutes = 10;

	// origin — реальное местоположение водителя (его улица), from/to — точки подачи и назначения,
	// rideMinutes — расчётное время поездки; null — для этого статуса отдельной точки рисовать не нужно
	public static CarMotion? Resolve(string statusName, GeoPoint? origin, GeoPoint? from, GeoPoint? to,
		int? rideMinutes)
		=> statusName switch
		{
			// водитель назначен: машина стоит там, где водитель реально находится
			TripStatusNames.DriverAssigned => Stationary(origin),

			// водитель выехал: машина едет от своего места к точке подачи
			TripStatusNames.DriverArriving => from is null || origin is null
				? Stationary(origin ?? from)
				: new CarMotion(origin.Value, from, ApproachDurationMs, false),

			// пассажир в машине: машина у точки подачи
			TripStatusNames.PassengerPickedUp => Stationary(from),

			// поездка идёт: машина едет к точке назначения всё расчётное время
			TripStatusNames.InProgress => from is null || to is null
				? Stationary(from ?? to)
				: new CarMotion(from.Value, to, RideDurationMs(rideMinutes), true),

			// поездка завершена: машина у точки назначения
			TripStatusNames.Completed => Stationary(to),

			// Created/SearchingDriver/Cancelled: назначенный водитель на карте не рисуется
			_ => null,
		};

	private static CarMotion? Stationary(GeoPoint? point)
		=> point is null ? null : new CarMotion(point.Value, null, 0, false);

	private static int RideDurationMs(int? minutes)
		=> (minutes is > 0 ? minutes.Value : DefaultRideMinutes) * 60_000;
}
