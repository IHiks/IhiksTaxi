namespace IhiksTaxi.Cartography;

// всё, что карта показывает в данный момент: точки подачи и назначения,
// линия маршрута и машины. Снаружи библиотеки этой модели достаточно.
public sealed class MapScene
{
	public MapPoint? From { get; init; }
	public string? FromName { get; init; }
	public MapPoint? To { get; init; }
	public string? ToName { get; init; }

	// линия маршрута в формате GeoJSON; null — дорожного пути нет
	public string? Geometry { get; init; }

	// линия подъезда водителя к точке подачи; null — машина поедет по прямой
	public string? ApproachGeometry { get; init; }

	// true — путь не найден, расстояние посчитано по прямой
	public bool Approximate { get; init; }

	public string? Status { get; init; }

	public IReadOnlyList<MapVehicle> Vehicles { get; init; } = Array.Empty<MapVehicle>();
}

// точка на карте: широта и долгота в градусах
public readonly record struct MapPoint(double Latitude, double Longitude);

// одна машина на карте
public sealed class MapVehicle
{
	public string Id { get; init; } = "";
	public string Name { get; init; } = "";
	public string Vehicle { get; init; } = "";
	public MapPoint Point { get; init; }

	// true — машина назначена на текущий заказ, false — свободный водитель
	public bool Assigned { get; init; }

	// куда едет машина; null — стоит на месте Point
	public MapPoint? Target { get; init; }

	// длительность движения в миллисекундах; 0 — без анимации
	public int DurationMs { get; init; }

	public bool AlongRoute { get; init; }
	public bool AlongApproach { get; init; }
}
