using System.Collections.ObjectModel;
using System.Threading.Tasks;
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
	}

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
}
