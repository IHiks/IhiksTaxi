namespace IhiksTaxi.UI;

public static class ErrorText
{
	public static string Describe(Exception ex) =>
		ex is InvalidOperationException or ArgumentException && ex.InnerException is null
			? ex.Message
			: "Не удалось выполнить операцию. Проверьте подключение к базе данных.";
}
