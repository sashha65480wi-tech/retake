using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace AlarmClock.WPF;

/// <summary>Аналоговые часы, полностью отрисованные средствами WPF.</summary>
public sealed class AnalogClockControl : FrameworkElement
{
    public static readonly DependencyProperty TimeProperty = DependencyProperty.Register(
        nameof(Time), typeof(DateTime), typeof(AnalogClockControl),
        new FrameworkPropertyMetadata(DateTime.Now, FrameworkPropertyMetadataOptions.AffectsRender));

    public DateTime Time { get => (DateTime)GetValue(TimeProperty); set => SetValue(TimeProperty, value); }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        double side = Math.Min(ActualWidth, ActualHeight);
        if (side <= 0) return;
        double cx = ActualWidth / 2, cy = ActualHeight / 2, radius = side * .46;
        var center = new Point(cx, cy);
        dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(28, 20, 28, 50)), null,
            new Point(cx + 4, cy + 6), radius, radius);
        dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(255, 255, 255)),
            new Pen(new SolidColorBrush(Color.FromRgb(113, 128, 240)), Math.Max(3, side * .012)), center, radius, radius);

        for (int i = 0; i < 60; i++)
        {
            double angle = i * Math.PI / 30 - Math.PI / 2;
            double outer = radius * .88;
            double inner = radius * (i % 5 == 0 ? .77 : .83);
            var p1 = new Point(cx + Math.Cos(angle) * inner, cy + Math.Sin(angle) * inner);
            var p2 = new Point(cx + Math.Cos(angle) * outer, cy + Math.Sin(angle) * outer);
            var brush = i % 5 == 0 ? new SolidColorBrush(Color.FromRgb(55, 63, 88)) : new SolidColorBrush(Color.FromRgb(174, 181, 198));
            dc.DrawLine(new Pen(brush, i % 5 == 0 ? 2.4 : 1), p1, p2);
        }

        for (int h = 1; h <= 12; h++)
        {
            double angle = h * Math.PI / 6 - Math.PI / 2;
            double r = radius * .66;
            var text = new FormattedText(h.ToString(), CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, new Typeface("Segoe UI"), side * .055,
                new SolidColorBrush(Color.FromRgb(55, 63, 88)), VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(text, new Point(cx + Math.Cos(angle) * r - text.Width / 2,
                cy + Math.Sin(angle) * r - text.Height / 2));
        }

        double hour = ((Time.Hour % 12) + Time.Minute / 60d) * Math.PI / 6 - Math.PI / 2;
        double minute = (Time.Minute + Time.Second / 60d) * Math.PI / 30 - Math.PI / 2;
        double second = Time.Second * Math.PI / 30 - Math.PI / 2;
        DrawHand(dc, center, radius * .43, hour, Math.Max(5, side * .014), Color.FromRgb(55, 63, 88));
        DrawHand(dc, center, radius * .62, minute, Math.Max(3, side * .009), Color.FromRgb(113, 128, 240));
        DrawHand(dc, center, radius * .72, second, Math.Max(1.5, side * .004), Color.FromRgb(239, 112, 112));
        dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(113, 128, 240)), null, center, 6, 6);
    }

    private static void DrawHand(DrawingContext dc, Point center, double length, double angle, double thickness, Color color)
    {
        var end = new Point(center.X + Math.Cos(angle) * length, center.Y + Math.Sin(angle) * length);
        var pen = new Pen(new SolidColorBrush(color), thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        dc.DrawLine(pen, center, end);
    }
}
