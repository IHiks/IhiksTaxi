using IhiksTaxi.DAL;
using IhiksTaxi.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http;

namespace IhiksTaxi.BLL;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddTaxiDatabase(this IServiceCollection services)
	{
		services.AddDbContextFactory<IhiksTaxiDbContext>(options =>
			options.UseNpgsql(LocalSettings.GetConnectionString()));

		services.AddSingleton<ITaxiUnitOfWorkFactory, TaxiUnitOfWorkFactory>();

		var settings = LocalSettings.Load();
		var root = OfflineData.Root(settings);

		if (string.Equals(settings.RoutingMode, "online", StringComparison.OrdinalIgnoreCase))
		{
			var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
			httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("IHIKS-Taxi/1.0 (educational project)");
			services.AddSingleton(httpClient);
			services.AddSingleton<IRouteService, OsrmRouteService>();
			services.AddSingleton<IGeocoder, PhotonGeocoder>();
		}
		else
		{
			services.AddSingleton<IRouteService>(_ => new LocalRouteService(OfflineData.RoadGraph(root)));
			services.AddSingleton<IGeocoder>(_ => new LocalGeocoder(OfflineData.AddressIndex(root)));
		}

		return services;
	}

	public static IServiceCollection AddTaxiServices(this IServiceCollection services)
	{
		services.AddSingleton<TripService>();
		services.AddSingleton<AuthService>();
		return services;
	}
}
