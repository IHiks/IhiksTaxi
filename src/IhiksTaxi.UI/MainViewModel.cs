using System.Threading.Tasks;
using System.Windows.Input;
using IhiksTaxi.BLL;

namespace IhiksTaxi.UI;

public class MainViewModel : ObservableObject
{
	private enum Section
	{
		Order,
		Profile,
		Settings,
	}

	private readonly SessionService _session;
	private Section _section = Section.Order;

	public MainViewModel(TripService service, SessionService session, RouteMapPresenter map)
	{
		_session = session;
		Order = new OrderViewModel(service, session, map);
		Profile = new ProfileViewModel(service, session);
		Settings = new SettingsViewModel(service);

		ShowOrderCommand = new Command(() => Select(Section.Order));
		ShowProfileCommand = new Command(() => Select(Section.Profile));
		ShowSettingsCommand = new Command(() => Select(Section.Settings));
		LogoutCommand = new Command(() => _session.SignOut());

		MainThread.BeginInvokeOnMainThread(async () => await Order.ActivateAsync());
	}

	public OrderViewModel Order { get; }
	public ProfileViewModel Profile { get; }
	public SettingsViewModel Settings { get; }

	public ICommand ShowOrderCommand { get; }
	public ICommand ShowProfileCommand { get; }
	public ICommand ShowSettingsCommand { get; }
	public ICommand LogoutCommand { get; }

	private Thickness _contentMargin = new(24, 20);
	public Thickness ContentMargin
	{
		get => _contentMargin;
		private set => Set(ref _contentMargin, value);
	}

	private double _orderColumnSpacing = 12;
	public double OrderColumnSpacing
	{
		get => _orderColumnSpacing;
		private set => Set(ref _orderColumnSpacing, value);
	}

	private double _orderRowSpacing;
	public double OrderRowSpacing
	{
		get => _orderRowSpacing;
		private set => Set(ref _orderRowSpacing, value);
	}

	private double _stackSpacing = 12;
	public double StackSpacing
	{
		get => _stackSpacing;
		private set => Set(ref _stackSpacing, value);
	}

	private bool _isStacked;
	public bool IsStacked
	{
		get => _isStacked;
		private set
		{
			if (!Set(ref _isStacked, value))
				return;

			OnPropertyChanged(nameof(OrderMapRow));
			OnPropertyChanged(nameof(OrderMapRowSpan));
			OnPropertyChanged(nameof(OrderMapColumnSpan));
			OnPropertyChanged(nameof(OrderPanelColumn));
			OnPropertyChanged(nameof(OrderPanelRowSpan));
			OnPropertyChanged(nameof(OrderPanelColumnSpan));
			OnPropertyChanged(nameof(OrderPanelColumnWidth));
			OnPropertyChanged(nameof(OrderToRow));
			OnPropertyChanged(nameof(OrderToColumn));
			OnPropertyChanged(nameof(OrderAddressColumnSpan));
			OnPropertyChanged(nameof(AddressRowSpacing));
			OnPropertyChanged(nameof(AddressColumnSpacing));
			OnPropertyChanged(nameof(ActiveVehicleRow));
			OnPropertyChanged(nameof(ActiveVehicleColumn));
			OnPropertyChanged(nameof(ActiveDetailsColumnSpan));

			UpdatePanelHeight();
		}
	}

	public int OrderMapRow => IsStacked ? 1 : 0;
	public int OrderMapRowSpan => IsStacked ? 1 : 2;
	public int OrderMapColumnSpan => IsStacked ? 2 : 1;
	public int OrderPanelColumn => IsStacked ? 0 : 1;
	public int OrderPanelRowSpan => IsStacked ? 1 : 2;
	public int OrderPanelColumnSpan => IsStacked ? 2 : 1;

	// в широком режиме панель заказа занимает 420 DIP, а не половину окна, чтобы карта получала остаток
	public GridLength OrderPanelColumnWidth => IsStacked ? GridLength.Star : new GridLength(420);

	private double _orderHeight;
	private double _orderPanelHeight = double.PositiveInfinity;

	public double OrderPanelHeight
	{
		get => _orderPanelHeight;
		private set => Set(ref _orderPanelHeight, value);
	}

	// на узком окне адреса ставим в одну строку: панель занимает всю ширину,
	// и две плашки рядом помещаются
	public int OrderToRow => IsStacked ? 0 : 1;
	public int OrderToColumn => IsStacked ? 1 : 0;
	public int OrderAddressColumnSpan => IsStacked ? 1 : 2;
	public double AddressRowSpacing => IsStacked ? 0 : 8;
	public double AddressColumnSpacing => IsStacked ? 8 : 0;
	public int ActiveVehicleRow => IsStacked ? 0 : 1;
	public int ActiveVehicleColumn => IsStacked ? 1 : 0;
	public int ActiveDetailsColumnSpan => IsStacked ? 1 : 2;

	public void ApplySize(double width, double height)
	{
		if (width <= 0 || height <= 0)
			return;

		double aspectRatio = width / height;
		bool stacked = IsStacked
			? width < 940 || aspectRatio < 1.25
			: width < 860 || aspectRatio < 1.05;
		IsStacked = stacked;

		// в узком окне оставляем заметные поля по бокам, чтобы панель заказа
		// не растягивалась от края до края и карта не выходила слишком широкой
		double side = stacked
			? Math.Clamp(width * 0.06, 14, 120)
			: width < 620 ? 12 : Math.Max(24, (width - 1180) / 2);

		bool compact = height < 700 || width < 840;
		ContentMargin = new Thickness(side, compact ? 12 : 20);

		bool wide = width >= 1100;
		OrderColumnSpacing = stacked ? 0 : wide ? 20 : 14;
		OrderRowSpacing = stacked ? 18 : 0;
		StackSpacing = compact ? 8 : wide ? 14 : 12;
	}

	// высоту панели заказа знает только сетка: она уже без шапки, навигации
	// и отступов страницы, поэтому долю карте считаем от неё
	public void ApplyOrderHeight(double height)
	{
		if (height <= 0)
			return;

		_orderHeight = height;
		UpdatePanelHeight();
	}

	private void UpdatePanelHeight()
	{
		if (_orderHeight <= 0)
			return;

		if (!IsStacked)
		{
			// в широком окне высоту панели задаёт содержимое, ограничения нет
			OrderPanelHeight = double.PositiveInfinity;
			return;
		}

		OrderPanelHeight = Math.Max(0, _orderHeight - 120);
	}

	public bool ShowOrder => _section == Section.Order;
	public bool ShowProfile => _section == Section.Profile;
	public bool ShowSettings => _section == Section.Settings;

	private void Select(Section section)
	{
		_section = section;
		OnPropertyChanged(nameof(ShowOrder));
		OnPropertyChanged(nameof(ShowProfile));
		OnPropertyChanged(nameof(ShowSettings));

		if (section == Section.Profile)
			_ = Profile.RefreshAsync();
		else if (section == Section.Order)
			_ = Order.LoadActiveTripAsync();
	}
}
