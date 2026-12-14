using Microsoft.Maui.Graphics;

namespace IhiksTaxi.UI;

// Оранжевый декор фона. Оставлены только две диагональные полосы в правом
// верхнем углу — остальные фигуры убраны, чтобы фон не спорил с содержимым.
public sealed class BackgroundDecorDrawable : IDrawable
{
	private static readonly Color Orange = Color.FromArgb("#FF911F");

	public void Draw(ICanvas canvas, RectF rect)
	{
		float w = rect.Width;
		float h = rect.Height;
		if (w < 80 || h < 80)
			return;

		canvas.SaveState();
		canvas.StrokeLineCap = LineCap.Round;
		canvas.StrokeLineJoin = LineJoin.Round;

		// две диагональные полосы на всю высоту страницы. Сдвиг по горизонтали
		// у обеих одинаковый (0.27w), поэтому они параллельны и не сходятся.
		canvas.StrokeColor = Orange;
		canvas.Alpha = 0.12f;
		canvas.StrokeSize = 52;
		canvas.DrawLine(w * 0.60f, -80f, w * 0.87f, h + 80f);
		canvas.DrawLine(w * 0.72f, -80f, w * 0.99f, h + 80f);

		canvas.RestoreState();
	}
}
