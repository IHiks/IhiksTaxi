namespace IhiksTaxi.Interfaces;

public sealed class MapCar
{
	// стабильный id водителя: по нему JS обновляет маркер, а не создаёт заново
	public int DriverId { get; init; }
	public string Name { get; init; } = null!;
	public string Vehicle { get; init; } = null!;
	public GeoPoint Point { get; init; }

	// true — это машина, назначенная на текущий заказ; false — свободный водитель
	public bool IsAssigned { get; init; }

	// куда едет машина; null — машина стоит на месте Point
	public GeoPoint? Target { get; init; }

	// сколько миллисекунд длится движение до Target (0 — без анимации, машина сразу в Point)
	public int DurationMs { get; init; }

	// true — ехать по линии маршрута поездки, false — по прямой от Point к Target
	public bool AlongRoute { get; init; }

	// true — ехать по линии подъезда водителя к точке подачи (маршрут ApproachGeometry)
	public bool AlongApproach { get; init; }
}
