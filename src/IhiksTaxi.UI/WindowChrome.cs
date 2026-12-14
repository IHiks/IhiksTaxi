using System;
using System.Collections.Generic;
using MauiApplication = Microsoft.Maui.Controls.Application;

#if WINDOWS
using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;
using WinRT.Interop;
using WinUIWindow = Microsoft.UI.Xaml.Window;
#endif

namespace IhiksTaxi.UI;

// Системная плашка Windows убрана: шапку рисует сама страница. Здесь собраны
// операции над окном — свернуть, развернуть, закрыть, потянуть за шапку,
// перекрасить системную рамку под тему и подсветить кнопки окна.
public static class WindowChrome
{
	// ширина блока кнопок окна: три кнопки по 40 плюс отступы.
	// страница по ней понимает, где по шапке можно тянуть, а где кнопки
	public const double ButtonsWidth = 148;

#if WINDOWS
	private const uint WmClose = 0x0010;
	private const uint WmGetMinMaxInfo = 0x0024;
	private const uint WmNcHitTest = 0x0084;
	private const uint MonitorDefaultToNearest = 2;

	// полоса у края окна, за которую оно тянется мышью, и коды кромок для NCHITTEST
	private const int ResizeBorder = 7;
	private const int HtLeft = 10;
	private const int HtRight = 11;
	private const int HtTop = 12;
	private const int HtTopLeft = 13;
	private const int HtTopRight = 14;
	private const int HtBottom = 15;
	private const int HtBottomLeft = 16;
	private const int HtBottomRight = 17;

	// оформление рамки окна (Windows 11): без этих атрибутов система рисует
	// вокруг окна светлую полосу, которая в тёмной теме выдаёт себя полосой над шапкой
	private const int DwmwaUseImmersiveDarkMode = 20;
	private const int DwmwaUseImmersiveDarkModeLegacy = 19;
	private const int DwmwaCaptionColor = 35;
	private const int DwmwaBorderColor = 34;

	// стиль окна: рамка изменения размера невидима, но по ней окно тянется
	// мышью и работает прилипание к краям экрана
	private const int GwlStyle = -16;
	private const int WsCaption = 0x00C00000;
	private const uint SwpNoZOrder = 0x0004;
	private const uint SwpNoMove = 0x0002;
	private const uint SwpNoSize = 0x0001;
	private const uint SwpFrameChanged = 0x0020;

	[DllImport("user32.dll")]
	private static extern int GetWindowLong(IntPtr hWnd, int index);

	[DllImport("user32.dll")]
	private static extern int SetWindowLong(IntPtr hWnd, int index, int value);

	[DllImport("user32.dll")]
	private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int width, int height, uint flags);

	[DllImport("user32.dll")]
	private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

	[DllImport("user32.dll")]
	private static extern bool GetWindowRect(IntPtr hWnd, out NativeRect rect);

	[DllImport("user32.dll")]
	private static extern bool GetClientRect(IntPtr hWnd, out NativeRect rect);

	[DllImport("user32.dll")]
	private static extern bool GetCursorPos(out NativePoint point);

	[DllImport("user32.dll")]
	private static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint flags);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

	[DllImport("comctl32.dll", SetLastError = true)]
	private static extern bool SetWindowSubclass(IntPtr hWnd, SubclassProc proc, UIntPtr id, IntPtr data);

	[DllImport("comctl32.dll")]
	private static extern IntPtr DefSubclassProc(IntPtr hWnd, uint message, IntPtr wParam, IntPtr lParam);

	[DllImport("dwmapi.dll", PreserveSig = true)]
	private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

	[DllImport("dwmapi.dll", PreserveSig = true)]
	private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref uint value, int size);

	[StructLayout(LayoutKind.Sequential)]
	private struct NativePoint
	{
		public int X;
		public int Y;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct MinMaxInfo
	{
		public NativePoint Reserved;
		public NativePoint MaxSize;
		public NativePoint MaxPosition;
		public NativePoint MinTrackSize;
		public NativePoint MaxTrackSize;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct NativeRect
	{
		public int Left;
		public int Top;
		public int Right;
		public int Bottom;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct MonitorInfo
	{
		public int Size;
		public NativeRect Monitor;
		public NativeRect Work;
		public uint Flags;
	}

	private delegate IntPtr SubclassProc(IntPtr hWnd, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id, IntPtr data);

	private static readonly SubclassProc _chromeProc = OnWindowMessage;

	private static AppWindow? _appWindow;
	private static IntPtr _subclassed;
	private static int _grabX;
	private static int _grabY;
	private static bool _dragging;

#endif
	private static VisualElement? _region;
	private static Action<bool>? _maximizedChanged;

	private enum ButtonState
	{
		Normal,
		Hover,
		Pressed,
	}

	// Делает элемент шапкой окна: убирает системную плашку и следит за разворотом.
	public static void Attach(VisualElement header, Action<bool>? maximizedChanged = null)
	{
		Detach();
		_region = header;
		_maximizedChanged = maximizedChanged;
		header.HandlerChanged += OnHeaderChanged;
		header.SizeChanged += OnHeaderChanged;
		TryApply();
	}

	public static void Minimize()
	{
#if WINDOWS
		if (Presenter() is { } presenter)
			presenter.Minimize();
#endif
	}

	// Развернуть окно на весь экран и вернуть обратно. Разворот делает сама
	// система: она же запоминает прежний размер и место, поэтому возврат
	// получается ровно таким, каким был.
	public static void ToggleMaximize()
	{
#if WINDOWS
		var presenter = Presenter();
		if (presenter is null)
			return;

		try
		{
			if (presenter.State == OverlappedPresenterState.Maximized)
				presenter.Restore();
			else
				presenter.Maximize();

			NotifyMaximized();
		}
		catch (Exception ex)
		{
			AppLog.Error("Не удалось развернуть окно", ex);
		}
#endif
	}

#if WINDOWS
	// Убирает у окна стиль заголовка: система перестаёт рисовать верхнюю плашку
	// с названием и кнопками, и клиентская область начинается от самого верха.
	// Рамку изменения размера не трогаем: она невидима, но по ней окно тянется
	// мышью.
	private static void RemoveSystemCaption(IntPtr hwnd)
	{
		try
		{
			int style = GetWindowLong(hwnd, GwlStyle);
			int wanted = style & ~WsCaption;
			if (wanted == style)
				return;

			SetWindowLong(hwnd, GwlStyle, wanted);
			SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,
				SwpNoMove | SwpNoSize | SwpNoZOrder | SwpFrameChanged);
		}
		catch (Exception ex)
		{
			AppLog.Error("Не удалось убрать системный заголовок окна", ex);
		}
	}
#endif

	public static void Close()
	{
#if WINDOWS
		var hwnd = MainHandle();
		if (hwnd != IntPtr.Zero)
			PostMessageW(hwnd, WmClose, IntPtr.Zero, IntPtr.Zero);
		else
			Microsoft.Maui.Controls.Application.Current?.Quit();
#endif
	}

	// Потянуть окно за шапку. Начало и продолжение — двумя вызовами, потому что
	// смещение считаем не по пальцу/мыши в координатах элементов (они ездят
	// вместе с окном), а по курсору на экране — так окно не «убегает» от мыши.
	public static void DragStart()
	{
#if WINDOWS
		_dragging = false;

		if (_appWindow is null || !GetCursorPos(out var cursor))
			return;

		// развёрнутое окно не тянем: сначала пользователь возвращает его
		// кнопкой, иначе окно уезжает вместе с экраном
		if (IsMaximized)
			return;

		var position = _appWindow.Position;
		_grabX = cursor.X - position.X;
		_grabY = cursor.Y - position.Y;
		_dragging = true;
#endif
	}

	public static void DragMove()
	{
#if WINDOWS
		if (!_dragging || _appWindow is null)
			return;

		if (!GetCursorPos(out var cursor))
			return;

		try
		{
			_appWindow.Move(new PointInt32(cursor.X - _grabX, cursor.Y - _grabY));
		}
		catch (Exception ex)
		{
			AppLog.Error("Не удалось перетащить окно", ex);
		}
#endif
	}

	// Цвет рамки системы не подчиняется теме приложения: перекрашиваем её сами.
	// Рамка видна по краям окна, поэтому берём цвет страницы, а верхнюю полосу
	// (её система красит цветом заголовка) — в тон шапке. Иначе по краям
	// остаются полосы чужого цвета, похожие на пустоту.
	public static void ApplyFrameTheme()
	{
#if WINDOWS
		var hwnd = MainHandle();
		if (hwnd == IntPtr.Zero)
			return;

		try
		{
			int dark = ThemeService.IsDark ? 1 : 0;
			if (DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref dark, sizeof(int)) != 0)
				DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkModeLegacy, ref dark, sizeof(int));

			uint border = ToColorRef(ThemeColor("WindowBorder"));
			DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref border, sizeof(uint));

			uint caption = ToColorRef(ThemeColor("HeaderBackground"));
			DwmSetWindowAttribute(hwnd, DwmwaCaptionColor, ref caption, sizeof(uint));
		}
		catch (Exception ex)
		{
			AppLog.Error("Не удалось перекрасить рамку окна", ex);
		}
#endif
	}

	// Windows ждёт цвет в порядке BGR, а не RGB
	private static uint ToColorRef(Color color)
		=> (uint)(((int)Math.Round(color.Blue * 255) << 16)
			| ((int)Math.Round(color.Green * 255) << 8)
			| (int)Math.Round(color.Red * 255));

	// Кнопки шапки ведут себя как системные: наведение, нажатие и возврат красим
	// здесь, по событиям указателя. В стиле это не работает: MAUI оставлял на
	// кнопке цвет нажатия навсегда, и кнопка становилась оранжевой. Цвета берём
	// из палитры в момент события, поэтому смена темы тоже ничего не оставляет
	// «залипшим».
	public static void TieWindowButtons(VisualElement owner, Button minimize, Button maximize, Button close)
	{
		UntieWindowButtons(owner);

		TieButton(owner, minimize, false);
		TieButton(owner, maximize, false);
		TieButton(owner, close, true);

		EnsureThemeHook();
		HookWindowState();
	}

	private static void TieButton(VisualElement owner, Button button, bool isClose)
	{
		// у кнопки нет своих событий указателя: их даёт распознаватель жестов
		var pointer = new PointerGestureRecognizer();
		var state = new WindowButtonState(owner, button, pointer, isClose);

		state.PointerEntered = (_, _) => Enter(state);
		state.PointerExited = (_, _) => Exit(state);
		state.PointerPressed = (_, _) => Press(state, true);
		state.PointerReleased = (_, _) => Press(state, false);
		state.Clicked = (_, _) => Press(state, false);

		pointer.PointerEntered += state.PointerEntered;
		pointer.PointerExited += state.PointerExited;
		pointer.PointerPressed += state.PointerPressed;
		pointer.PointerReleased += state.PointerReleased;
		button.Clicked += state.Clicked;

		button.GestureRecognizers.Add(pointer);
		_buttons.Add(state);
	}

	public static void UntieWindowButtons(VisualElement owner)
	{
		foreach (var state in _buttons.FindAll(item => ReferenceEquals(item.Owner, owner)))
		{
			// обработчики снимаем явно: иначе закрытые страницы остаются
			// жить в своих кнопках и щёлкают цветами невидимых кнопок
			state.Pointer.PointerEntered -= state.PointerEntered;
			state.Pointer.PointerExited -= state.PointerExited;
			state.Pointer.PointerPressed -= state.PointerPressed;
			state.Pointer.PointerReleased -= state.PointerReleased;
			state.Button.Clicked -= state.Clicked;

			state.Button.GestureRecognizers.Remove(state.Pointer);
			_buttons.Remove(state);
		}
	}

	// состояние одной кнопки окна
	private sealed class WindowButtonState
	{
		public WindowButtonState(VisualElement owner, Button button, PointerGestureRecognizer pointer, bool isClose)
		{
			Owner = owner;
			Button = button;
			Pointer = pointer;
			IsClose = isClose;
		}

		public VisualElement Owner { get; }
		public Button Button { get; }
		public PointerGestureRecognizer Pointer { get; }
		public bool IsClose { get; }
		public bool Hovered { get; set; }
		public bool Pressed { get; set; }

		// обработчики храним, чтобы их можно было отцепить
		public EventHandler<PointerEventArgs> PointerEntered { get; set; } = null!;
		public EventHandler<PointerEventArgs> PointerExited { get; set; } = null!;
		public EventHandler<PointerEventArgs> PointerPressed { get; set; } = null!;
		public EventHandler<PointerEventArgs> PointerReleased { get; set; } = null!;
		public EventHandler Clicked { get; set; } = null!;
	}

	private static readonly List<WindowButtonState> _buttons = new();

	private static void Enter(WindowButtonState state)
	{
		state.Hovered = true;
		Paint(state);
	}

	private static void Exit(WindowButtonState state)
	{
		state.Hovered = false;
		state.Pressed = false;
		Paint(state);
	}

	private static void Press(WindowButtonState state, bool pressed)
	{
		state.Pressed = pressed;
		Paint(state);
	}

	// смена темы во время наведения не должна оставить цвет прошлой темы
	private static bool _themeHooked;

	private static void EnsureThemeHook()
	{
		if (_themeHooked)
			return;

		ThemeService.Changed += RepaintButtons;
		_themeHooked = true;
	}

	private static void RepaintButtons()
	{
		AppLog.Info($"Шапка: перекраска при смене темы (тёмная={ThemeService.IsDark}, кнопок={_buttons.Count})");
		foreach (var state in _buttons)
			Paint(state);
	}

	// Окно свернули или увели с экрана — указатель ушёл вместе с ним, но
	// сообщения об уходе мыши не будет. Сбрасываем подсветку сами.
	private static Microsoft.Maui.Controls.Window? _hookedWindow;

	private static void HookWindowState()
	{
		var windows = MauiApplication.Current?.Windows;
		if (windows is null || windows.Count == 0)
			return;

		var window = windows[0];
		if (ReferenceEquals(window, _hookedWindow))
			return;

		if (_hookedWindow is not null)
		{
			_hookedWindow.Deactivated -= OnWindowStateChanged;
			_hookedWindow.Activated -= OnWindowStateChanged;
		}

		_hookedWindow = window;
		window.Deactivated += OnWindowStateChanged;
		window.Activated += OnWindowStateChanged;
	}

	private static void OnWindowStateChanged(object? sender, EventArgs e)
	{
		foreach (var state in _buttons)
		{
			state.Hovered = false;
			state.Pressed = false;
			Paint(state);
		}
	}

	// Красит кнопку окна под текущее состояние указателя.
	private static void Paint(WindowButtonState state)
	{
		var button = state.Button;
		var value = !state.Hovered
			? ButtonState.Normal
			: state.Pressed ? ButtonState.Pressed : ButtonState.Hover;

		if (state.IsClose)
		{
			button.BackgroundColor = value switch
			{
				ButtonState.Hover => ThemeColor("WindowCloseHover"),
				ButtonState.Pressed => ThemeColor("WindowClosePressed"),
				_ => ThemeColor("HeaderBackground"),
			};

			button.TextColor = value == ButtonState.Normal
				? ThemeColor("MutedText")
				: ThemeColor("WindowCloseForeground");
			return;
		}

		button.BackgroundColor = value switch
		{
			ButtonState.Hover => ThemeColor("WindowButtonHover"),
			ButtonState.Pressed => ThemeColor("WindowButtonPressed"),
			_ => ThemeColor("HeaderBackground"),
		};

		button.TextColor = value == ButtonState.Normal
			? ThemeColor("MutedText")
			: ThemeColor("WindowButtonHoverForeground");
	}

	// цвет из палитры по текущей теме
	private static Color ThemeColor(string key)
	{
		var name = ThemeService.IsDark ? key + "Dark" : key;
		if (MauiApplication.Current?.Resources.TryGetValue(name, out var value) == true && value is Color color)
			return color;

		AppLog.Info($"Шапка: в палитре нет цвета {name}");
		return Colors.Transparent;
	}

	private static void Detach()
	{
		if (_region is not null)
		{
			_region.HandlerChanged -= OnHeaderChanged;
			_region.SizeChanged -= OnHeaderChanged;
			_region = null;
		}
	}

	private static void OnHeaderChanged(object? sender, EventArgs e) => TryApply();

	private static void TryApply()
	{
#if WINDOWS
		try
		{
			if (_region?.Handler?.PlatformView is not FrameworkElement)
				return;

			var native = NativeWindow();
			if (native is null)
				return;

			var hwnd = WindowNative.GetWindowHandle(native);
			var windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd);
			var appWindow = AppWindow.GetFromWindowId(windowId);

			if (!ReferenceEquals(appWindow, _appWindow))
			{
				if (_appWindow is not null)
					_appWindow.Changed -= OnWindowChanged;

				_appWindow = appWindow;
				appWindow.Changed += OnWindowChanged;
			}

			// системную плашку убираем через стиль окна: WinUI возвращает свою
			// шапку при активации, а стиль держится до явного изменения
			RemoveSystemCaption(hwnd);

			HookWindow(hwnd);
			ApplyFrameTheme();
			NotifyMaximized();
		}
		catch (Exception ex)
		{
			AppLog.Error("Не удалось включить свою шапку окна", ex);
		}
#endif
	}

#if WINDOWS
	private static void HookWindow(IntPtr hwnd)
	{
		if (_subclassed == hwnd)
			return;

		try
		{
			_subclassed = hwnd;
			SetWindowSubclass(hwnd, _chromeProc, UIntPtr.Zero, IntPtr.Zero);
		}
		catch (Exception ex)
		{
			AppLog.Error("Не удалось подписаться на сообщения окна", ex);
		}
	}

	private static IntPtr OnWindowMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id, IntPtr data)
	{
		try
		{
			// без этого окно без системного заголовка разворачивается на весь
			// монитор и закрывает панель задач. Задаём рабочую область.
			if (message == WmGetMinMaxInfo && lParam != IntPtr.Zero)
				ClampMaximizedBounds(hwnd, lParam);

			// у окна со своей шапкой видимая кромка не совпадает с системной
			// рамкой: тянуть за неё мышью не получается. Считаем кромку сами.
			// Развёрнутое окно не тянется — там кромок нет.
			if (message == WmNcHitTest && lParam != IntPtr.Zero && !IsMaximized)
			{
				var edge = ResizeEdge(hwnd, lParam);
				if (edge != 0)
					return (IntPtr)edge;
			}
		}
		catch (Exception ex)
		{
			AppLog.Error("Ошибка обработки сообщения окна", ex);
		}

		return DefSubclassProc(hwnd, message, wParam, lParam);
	}

	// Кромка окна по координатам курсора: возвращает код кромки для NCHITTEST
	// или 0, если курсор не у края.
	private static int ResizeEdge(IntPtr hwnd, IntPtr lParam)
	{
		if (!GetWindowRect(hwnd, out var rect))
			return 0;

		int screenX = unchecked((short)(long)lParam);
		int screenY = unchecked((short)((long)lParam >> 16));

		int left = screenX - rect.Left;
		int top = screenY - rect.Top;
		int right = rect.Right - screenX;
		int bottom = rect.Bottom - screenY;

		// курсор далеко за окном — не наша кромка
		if (left < -ResizeBorder || top < -ResizeBorder
			|| right < -ResizeBorder || bottom < -ResizeBorder)
			return 0;

		bool nearLeft = left < ResizeBorder;
		bool nearRight = right < ResizeBorder;
		bool nearTop = top < ResizeBorder;
		bool nearBottom = bottom < ResizeBorder;

		if (nearTop && nearLeft)
			return HtTopLeft;
		if (nearTop && nearRight)
			return HtTopRight;
		if (nearBottom && nearLeft)
			return HtBottomLeft;
		if (nearBottom && nearRight)
			return HtBottomRight;
		if (nearLeft)
			return HtLeft;
		if (nearRight)
			return HtRight;
		if (nearTop)
			return HtTop;
		if (nearBottom)
			return HtBottom;

		return 0;
	}

	// толщина невидимой рамки изменения размера, снятая с обычного окна.
	// В развёрнутом окне она выходит за рабочую область, поэтому клиентская
	// часть ровно совпадает с ней и ничего не обрезается.
	private static int _frameX = 8;
	private static int _frameY = 8;

	private static void ClampMaximizedBounds(IntPtr hwnd, IntPtr lParam)
	{
		var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
		var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
		if (!GetMonitorInfo(monitor, ref info))
			return;

		MeasureFrame(hwnd);

		var minMax = Marshal.PtrToStructure<MinMaxInfo>(lParam);
		minMax.MaxPosition.X = info.Work.Left - info.Monitor.Left - _frameX;
		minMax.MaxPosition.Y = info.Work.Top - info.Monitor.Top - _frameY;
		minMax.MaxSize.X = info.Work.Right - info.Work.Left + _frameX * 2;
		minMax.MaxSize.Y = info.Work.Bottom - info.Work.Top + _frameY * 2;
		Marshal.StructureToPtr(minMax, lParam, false);
	}

	// рамка = разница между окном и его клиентской частью, пополам
	private static void MeasureFrame(IntPtr hwnd)
	{
		if (!GetWindowRect(hwnd, out var window) || !GetClientRect(hwnd, out var client))
			return;

		int clientWidth = client.Right - client.Left;
		int clientHeight = client.Bottom - client.Top;

		// у свёрнутого окна клиентской части нет: тогда разница — размер значка
		// на панели задач, и мерить по ней рамку нельзя
		if (clientWidth <= 0 || clientHeight <= 0)
			return;

		int frameX = ((window.Right - window.Left) - clientWidth) / 2;
		int frameY = ((window.Bottom - window.Top) - clientHeight) / 2;

		if (frameX <= 0 || frameY <= 0)
			return;

		_frameX = frameX;
		_frameY = frameY;
	}

	private static void OnWindowChanged(AppWindow sender, AppWindowChangedEventArgs args)
	{
		// WinUI может вернуть системную плашку при перестройке окна — снимаем её
		var hwnd = MainHandle();
		if (hwnd != IntPtr.Zero)
			RemoveSystemCaption(hwnd);

		// состояние разворота меняет сама система: по этому событию обновляем
		// значок кнопки, в том числе когда окно развернули двойным щелчком
		NotifyMaximized();
	}

	private static void NotifyMaximized() => _maximizedChanged?.Invoke(IsMaximized);

	private static bool IsMaximized => Presenter()?.State == OverlappedPresenterState.Maximized;

	private static OverlappedPresenter? Presenter() => _appWindow?.Presenter as OverlappedPresenter;

	private static IntPtr MainHandle()
	{
		var native = NativeWindow();
		return native is null ? IntPtr.Zero : WindowNative.GetWindowHandle(native);
	}

	private static WinUIWindow? NativeWindow()
	{
		var windows = Microsoft.Maui.Controls.Application.Current?.Windows;
		if (windows is null || windows.Count == 0)
			return null;

		return windows[0].Handler?.PlatformView as WinUIWindow;
	}
#endif
}
