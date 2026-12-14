using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using IhiksTaxi.BLL;
using IhiksTaxi.Interfaces;

namespace IhiksTaxi.UI;

public class ProfileViewModel : ObservableObject
{
	private readonly TripService _service;
	private readonly SessionService _session;

	public ProfileViewModel(TripService service, SessionService session)
	{
		_service = service;
		_session = session;

		ReportCommand = new Command(async () => await BuildReportAsync());
	}

	public ICommand ReportCommand { get; }

	public ObservableCollection<HistoryItem> History { get; } = new();

	private int PassengerId => _session.PassengerId ?? 0;

	private PassengerInfo? _passenger;
	public PassengerInfo? Passenger
	{
		get => _passenger;
		set
		{
			if (Set(ref _passenger, value))
				OnPropertyChanged(nameof(PhoneText));
		}
	}

	public string PhoneText => PhoneNumber.Format(Passenger?.Phone);

	public bool HasHistory => History.Count > 0;

	private bool _isBusy;
	public bool IsBusy
	{
		get => _isBusy;
		private set => Set(ref _isBusy, value);
	}

	public bool HasError => !string.IsNullOrWhiteSpace(StatusMessage);

	private string? _statusMessage;
	public string? StatusMessage
	{
		get => _statusMessage;
		set
		{
			if (Set(ref _statusMessage, value))
				OnPropertyChanged(nameof(HasError));
		}
	}

	public async Task RefreshAsync()
	{
		if (IsBusy)
			return;

		IsBusy = true;
		try
		{
			Passenger = await _service.GetPassengerAsync(PassengerId);

			var history = await _service.GetHistoryAsync(PassengerId);
			History.Clear();
			foreach (var trip in history)
				History.Add(new HistoryItem(trip));

			OnPropertyChanged(nameof(HasHistory));
			StatusMessage = null;
		}
		catch (Exception ex)
		{
			StatusMessage = "Не удалось загрузить профиль. " + ErrorText.Describe(ex);
		}
		finally
		{
			IsBusy = false;
		}
	}

	private bool _isReportBusy;

	private string? _reportMessage;
	public string? ReportMessage
	{
		get => _reportMessage;
		private set
		{
			if (Set(ref _reportMessage, value))
				OnPropertyChanged(nameof(HasReportMessage));
		}
	}

	public bool HasReportMessage => !string.IsNullOrWhiteSpace(_reportMessage);

	// отчёт собираем заново из базы: в истории на экране может не быть
	// самой свежей поездки, если профиль открыли давно
	private async Task BuildReportAsync()
	{
		if (_isReportBusy)
			return;

		_isReportBusy = true;
		ReportMessage = null;
		try
		{
			var trips = await _service.GetHistoryAsync(PassengerId);
			if (trips.Count == 0)
			{
				ReportMessage = "Пока нет завершённых поездок для отчёта.";
				return;
			}

			var fileName = $"поездки-{DateTime.Now:yyyy-MM-dd}.csv";
			var path = await ReportFile.SaveAsync(fileName, TripReport.ToCsv(trips));

			if (path is not null)
				ReportMessage = $"Отчёт сохранён: {path}";
		}
		catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException
			or System.Runtime.InteropServices.COMException)
		{
			AppLog.Error("Не удалось сохранить отчёт", ex);
			ReportMessage = "Не удалось сохранить отчёт. Выберите папку, доступную для записи.";
		}
		catch (Exception ex)
		{
			AppLog.Error("Не удалось сформировать отчёт", ex);
			ReportMessage = "Не удалось сформировать отчёт. " + ErrorText.Describe(ex);
		}
		finally
		{
			_isReportBusy = false;
		}
	}
}
