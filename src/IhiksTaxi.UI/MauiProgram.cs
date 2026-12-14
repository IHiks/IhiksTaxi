using IhiksTaxi.BLL;
using IhiksTaxi.Cartography;
using IhiksTaxi.DAL;
using Microsoft.Extensions.Logging;

namespace IhiksTaxi.UI;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

#if DEBUG
		builder.Logging.AddDebug();
#endif

		builder.Services.AddTaxiDatabase();
		builder.Services.AddTaxiServices();
		builder.Services.AddSingleton(_ => new MapPublisher(OfflineData.Root(LocalSettings.Load())));
		builder.Services.AddSingleton<RouteMapPresenter>();
		builder.Services.AddSingleton<SessionService>();
		builder.Services.AddTransient<AuthViewModel>();
		builder.Services.AddTransient<LoginPage>();
		builder.Services.AddTransient<MainViewModel>();
		builder.Services.AddTransient<MainPage>();

		return builder.Build();
	}
}
