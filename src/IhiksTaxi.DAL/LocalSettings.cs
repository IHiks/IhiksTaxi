using System.Text;
using System.Text.Json;

namespace IhiksTaxi.DAL;

public sealed class LocalSettings
{
	public string Host { get; set; } = "localhost";
	public int Port { get; set; } = 5432;
	public string Database { get; set; } = "IhiksTaxiCourse";
	public string Username { get; set; } = "postgres";
	public string Password { get; set; } = string.Empty;

	public string RoutingMode { get; set; } = "offline";

	public string OfflineDataPath { get; set; } = string.Empty;

	public string BuildConnectionString() =>
		$"Host={Host};Port={Port};Database={Database};Username={Username};Password={Password}";

	public static LocalSettings Load()
	{
		var path = Path.Combine(AppContext.BaseDirectory, "taxi.settings.json");
		if (!File.Exists(path))
			return new LocalSettings();

		var json = File.ReadAllText(path, Encoding.UTF8);
		var settings = JsonSerializer.Deserialize<LocalSettings>(json,
			new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

		return settings ?? new LocalSettings();
	}

	public static string GetConnectionString()
	{
		var fromEnvironment = Environment.GetEnvironmentVariable("IHIKSTAXI_CONNECTION");
		if (!string.IsNullOrWhiteSpace(fromEnvironment))
			return fromEnvironment;

		return Load().BuildConnectionString();
	}
}
