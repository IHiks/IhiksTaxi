using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using MauiApplication = Microsoft.Maui.Controls.Application;

#if WINDOWS
using Windows.Storage.Pickers;
using WinRT.Interop;
using WinUIWindow = Microsoft.UI.Xaml.Window;
#endif

namespace IhiksTaxi.UI;

public static class ReportFile
{
	public static async Task<string?> SaveAsync(string fileName, string content)
	{
#if WINDOWS
		var window = MauiApplication.Current?.Windows.Count > 0
			? MauiApplication.Current.Windows[0].Handler?.PlatformView as WinUIWindow
			: null;

		if (window is null)
			throw new InvalidOperationException("Окно приложения недоступно для сохранения отчёта.");

		var picker = new FolderPicker
		{
			SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
		};
		picker.FileTypeFilter.Add("*");
		InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(window));

		var folder = await picker.PickSingleFolderAsync();
		if (folder is null)
			return null;

		var file = await folder.CreateFileAsync(fileName, Windows.Storage.CreationCollisionOption.GenerateUniqueName);
		await File.WriteAllTextAsync(file.Path, content, new UTF8Encoding(true));
		return file.Path;
#else
		await Task.CompletedTask;
		return null;
#endif
	}
}
