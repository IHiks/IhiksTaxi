using System.Threading.Tasks;
using System.Windows.Input;
using IhiksTaxi.BLL;
using Microsoft.Maui.Graphics;

namespace IhiksTaxi.UI;

public class SettingsViewModel : ObservableObject
{
	private readonly TripService _service;

	public SettingsViewModel(TripService service)
	{
		_service = service;
		CheckConnectionCommand = new Command(async () => await CheckConnectionAsync());
		UseLightThemeCommand = new Command(() => SetTheme(false));
		UseDarkThemeCommand = new Command(() => SetTheme(true));
	}

	public ICommand CheckConnectionCommand { get; }
	public ICommand UseLightThemeCommand { get; }
	public ICommand UseDarkThemeCommand { get; }

	public bool UseLightTheme => !ThemeService.IsDark;
	public bool UseDarkTheme => ThemeService.IsDark;

	private void SetTheme(bool dark)
	{
		ThemeService.SetDark(dark);
		OnPropertyChanged(nameof(UseLightTheme));
		OnPropertyChanged(nameof(UseDarkTheme));
	}

	public string ApplicationName => "IHIKS Taxi";
	public string Description => "Учебный проект: система заказа такси.";
	public string Version => "Версия 1.0";

	private string _connectionStatus = "";
	public string ConnectionStatus
	{
		get => _connectionStatus;
		set
		{
			if (Set(ref _connectionStatus, value))
				OnPropertyChanged(nameof(HasStatus));
		}
	}

	// строка результата появляется только после проверки, а не висит постоянно
	public bool HasStatus => !string.IsNullOrWhiteSpace(_connectionStatus);

	private bool _isBusy;
	public bool IsBusy
	{
		get => _isBusy;
		private set
		{
			if (Set(ref _isBusy, value))
				OnPropertyChanged(nameof(CanCheck));
		}
	}

	public bool CanCheck => !IsBusy;

	public Color StatusColor => _statusState switch
	{
		StatusState.Ok => Color.FromArgb("#1F7A4C"),
		StatusState.Failed => Color.FromArgb("#B42318"),
		_ => Color.FromArgb("#486581"),
	};

	private enum StatusState
	{
		Unknown,
		Ok,
		Failed,
	}

	private StatusState _statusState = StatusState.Unknown;

	private async Task CheckConnectionAsync()
	{
		if (IsBusy)
			return;

		IsBusy = true;
		try
		{
			var tariffs = await _service.GetTariffsAsync();
			ConnectionStatus = $"Подключение есть. Доступно тарифов: {tariffs.Count}.";
			_statusState = StatusState.Ok;
		}
		catch (Exception ex)
		{
			ConnectionStatus = "Не удалось подключиться. " + ErrorText.Describe(ex);
			_statusState = StatusState.Failed;
		}
		finally
		{
			OnPropertyChanged(nameof(StatusColor));
			IsBusy = false;
		}
	}
}
