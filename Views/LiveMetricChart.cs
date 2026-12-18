using System.Drawing.Drawing2D;
using TienIchCaiWinAdminLTE.Theme;

namespace TienIchCaiWinAdminLTE.Views;

public sealed class LiveMetricChart : Panel
{
    private readonly string _title;
    private readonly Color _lineColor;
    private readonly Color _gridColor;
    private readonly Color _textColor;
    private readonly Color _secondaryTextColor;
    private readonly double? _fixedMaximum;
    private readonly List<double> _samples = [];
    private string _currentText = "Đang lấy mẫu...";

    public LiveMetricChart(
        AdminLtePalette palette,
        string title,
        Color lineColor,
        double? fixedMaximum = 100)
    {
        _title = title;
        _lineColor = lineColor;
        _gridColor = palette.CardBorder;
        _textColor = palette.TextPrimary;
        _secondaryTextColor = palette.TextSecondary;
        _fixedMaximum = fixedMaximum;
        Dock = DockStyle.Fill;
        BackColor = palette.CardBg;
        MinimumSize = new Size(220, 150);
        Margin = new Padding(5);
        SetStyle(
            ControlStyles.UserPaint
            | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw,
            true);
    }

    public void AddSample(double? value, string currentText)
    {
        _currentText = currentText;
        if (value is double sample && double.IsFinite(sample))
        {
            _samples.Add(Math.Max(0, sample));
            if (_samples.Count > 60)
                _samples.RemoveAt(0);
        }

        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(BackColor);

        using var borderPen = new Pen(_gridColor);
        graphics.DrawRectangle(borderPen, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1));

        using var titleFont = new Font(Font.FontFamily, 9f, FontStyle.Regular);
        using var valueFont = new Font(Font.FontFamily, 10f, FontStyle.Bold);
        using var titleBrush = new SolidBrush(_textColor);
        using var valueBrush = new SolidBrush(_lineColor);
        using var secondaryBrush = new SolidBrush(_secondaryTextColor);
        using var valueFormat = new StringFormat { Alignment = StringAlignment.Far, Trimming = StringTrimming.EllipsisCharacter };

        graphics.DrawString(_title, titleFont, titleBrush, new RectangleF(12, 9, Width * 0.42f, 20));
        graphics.DrawString(_currentText, valueFont, valueBrush, new RectangleF(Width * 0.43f, 8, Width * 0.53f, 22), valueFormat);

        var plot = new RectangleF(34, 39, Math.Max(1, Width - 48), Math.Max(1, Height - 55));
        using var gridPen = new Pen(_gridColor, 1f);
        for (int line = 0; line <= 4; line++)
        {
            float y = plot.Top + plot.Height * line / 4f;
            graphics.DrawLine(gridPen, plot.Left, y, plot.Right, y);
        }

        if (_samples.Count < 2)
        {
            graphics.DrawString("Đang thu thập dữ liệu...", titleFont, secondaryBrush, plot.Left + 8, plot.Top + 8);
            return;
        }

        double maximum = _fixedMaximum ?? Math.Max(1d, _samples.Max() * 1.15d);
        using var chartPen = new Pen(_lineColor, 2f);
        var points = new PointF[_samples.Count];
        for (int i = 0; i < _samples.Count; i++)
        {
            float x = plot.Left + plot.Width * i / Math.Max(1, _samples.Count - 1);
            float y = plot.Bottom - (float)(_samples[i] / maximum * plot.Height);
            points[i] = new PointF(x, Math.Clamp(y, plot.Top, plot.Bottom));
        }

        graphics.DrawLines(chartPen, points);
        graphics.DrawString(
            $"{maximum:0.#}",
            titleFont,
            secondaryBrush,
            4,
            plot.Top - 5);
    }
}
