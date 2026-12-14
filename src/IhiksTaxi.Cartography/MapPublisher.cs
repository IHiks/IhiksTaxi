using System.Text.Json;

namespace IhiksTaxi.Cartography;

// Публичная часть библиотеки: принимает сцену и передаёт её странице карты.
// Как устроены HTML, JavaScript и Leaflet внутри, наружу не выходит.
public sealed class MapPublisher : IDisposable
{
	private readonly MapServer _server;

	public MapPublisher(string dataRoot) => _server = new MapServer(dataRoot);

	public bool IsReady => _server.HasMapPage && _server.IndexUrl is not null;

	public string? PageUrl => IsReady ? _server.IndexUrl : null;

	public void Show(MapScene scene)
	{
		if (!_server.HasMapPage)
			return;

		_server.SetRoute(JsonSerializer.Serialize(new
		{
			from = ToArray(scene.From),
			to = ToArray(scene.To),
			fromName = scene.FromName,
			toName = scene.ToName,
			approximate = scene.Approximate,
			geometry = ParseGeometry(scene.Geometry),
			approachGeometry = ParseGeometry(scene.ApproachGeometry),
			status = scene.Status,
			cars = scene.Vehicles.Select(vehicle => new
			{
				id = vehicle.Id,
				name = vehicle.Name,
				vehicle = vehicle.Vehicle,
				lat = vehicle.Point.Latitude,
				lng = vehicle.Point.Longitude,
				assigned = vehicle.Assigned,
				target = ToArray(vehicle.Target),
				durationMs = vehicle.DurationMs,
				alongRoute = vehicle.AlongRoute,
				approach = vehicle.AlongApproach,
			}).ToList(),
		}));
	}

	private static double[]? ToArray(MapPoint? point)
		=> point is null ? null : new[] { point.Value.Latitude, point.Value.Longitude };

	private static JsonElement? ParseGeometry(string? json)
	{
		if (string.IsNullOrWhiteSpace(json))
			return null;

		using var document = JsonDocument.Parse(json);
		return document.RootElement.Clone();
	}

	public void Dispose() => _server.Dispose();
}
