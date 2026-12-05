using System.Drawing.Drawing2D;

namespace AlarmClock.WinForms;

/// <summary>Аналоговый циферблат с часовыми и минутными делениями и тремя стрелками.</summary>
public sealed class AnalogClockControl : Control
{
    private DateTime _time = DateTime.Now;

    public DateTime Time
    {
        get => _time;
        set { _time = value; Invalidate(); }
    }

    public AnalogClockControl()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        MinimumSize = new Size(280, 280);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        float side = Math.Min(ClientSize.Width, ClientSize.Height) - 24;
        if (side <= 0) return;
        float cx = ClientSize.Width / 2f;
        float cy = ClientSize.Height / 2f;
        float radius = side / 2f;
        var face = new RectangleF(cx - radius, cy - radius, side, side);

        using (var shadow = new SolidBrush(Color.FromArgb(35, 0, 0, 0)))
            e.Graphics.FillEllipse(shadow, face.X + 5, face.Y + 7, face.Width, face.Height);
        using (var fill = new SolidBrush(BackColor == Color.FromArgb(25, 27, 38) ? Color.FromArgb(35, 39, 55) : Color.White))
            e.Graphics.FillEllipse(fill, face);
        using (var rim = new Pen(Color.FromArgb(112, 126, 235), Math.Max(3, side * .018f)))
            e.Graphics.DrawEllipse(rim, face);

        for (int i = 0; i < 60; i++)
        {
            double a = i * Math.PI / 30 - Math.PI / 2;
            float outer = radius * .88f;
            float inner = radius * (i % 5 == 0 ? .77f : .83f);
            using var pen = new Pen(i % 5 == 0 ? ForeColor : Color.FromArgb(125, 145, 165), i % 5 == 0 ? 2.4f : 1f);
            e.Graphics.DrawLine(pen, cx + (float)Math.Cos(a) * inner, cy + (float)Math.Sin(a) * inner,
                cx + (float)Math.Cos(a) * outer, cy + (float)Math.Sin(a) * outer);
        }

        using (var numberFont = new Font("Segoe UI", Math.Max(11, side * .075f), FontStyle.Bold))
        using (var brush = new SolidBrush(ForeColor))
        using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            for (int h = 1; h <= 12; h++)
            {
                double a = h * Math.PI / 6 - Math.PI / 2;
                float r = radius * .66f;
                var rect = new RectangleF(cx + (float)Math.Cos(a) * r - 18, cy + (float)Math.Sin(a) * r - 18, 36, 36);
                e.Graphics.DrawString(h.ToString(), numberFont, brush, rect, format);
            }
        }

        double hourAngle = ((_time.Hour % 12) + _time.Minute / 60d) * Math.PI / 6 - Math.PI / 2;
        double minuteAngle = (_time.Minute + _time.Second / 60d) * Math.PI / 30 - Math.PI / 2;
        double secondAngle = _time.Second * Math.PI / 30 - Math.PI / 2;
        DrawHand(e.Graphics, cx, cy, radius * .43f, hourAngle, Math.Max(5, side * .025f), ForeColor);
        DrawHand(e.Graphics, cx, cy, radius * .62f, minuteAngle, Math.Max(3, side * .015f), Color.FromArgb(112, 126, 235));
        DrawHand(e.Graphics, cx, cy, radius * .72f, secondAngle, Math.Max(1, side * .006f), Color.FromArgb(239, 112, 112));
        using (var center = new SolidBrush(Color.FromArgb(112, 126, 235)))
            e.Graphics.FillEllipse(center, cx - 6, cy - 6, 12, 12);
    }

    private static void DrawHand(Graphics g, float cx, float cy, float length, double angle, float width, Color color)
    {
        using var pen = new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(pen, cx, cy, cx + (float)Math.Cos(angle) * length, cy + (float)Math.Sin(angle) * length);
    }
}
