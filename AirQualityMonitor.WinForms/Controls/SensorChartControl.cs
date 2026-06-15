using AirQualityMonitor.Application.Models;
using AirQualityMonitor.WinForms.Theme;

namespace AirQualityMonitor.WinForms.Controls;

internal enum SensorChartMetric
{
    Co2,
    Temperature,
    Humidity
}

internal sealed class SensorChartControl : UserControl
{
    private readonly List<MeasurementRecord> _rows = [];
    private readonly ToolTip _tooltip = new()
    {
        AutomaticDelay = 100,
        InitialDelay = 150,
        ReshowDelay = 50,
        AutoPopDelay = 6000,
        ShowAlways = true
    };
    private int _lastTooltipIndex = -1;

    public SensorChartMetric Metric { get; set; } = SensorChartMetric.Co2;
    public int WarningThresholdPpm { get; set; } = 1000;
    public int CriticalThresholdPpm { get; set; } = 1400;

    public SensorChartControl()
    {
        DoubleBuffered = true;
        BackColor = Ui.AppBg;
        ForeColor = Ui.Text;
        MinimumSize = new Size(280, 180);
        MouseLeave += (_, _) => HideChartTooltip();
    }

    public void SetRows(IEnumerable<MeasurementRecord> rows)
    {
        _rows.Clear();
        _rows.AddRange(rows.OrderBy(r => r.TimestampUtc));
        _lastTooltipIndex = -1;
        _tooltip.Hide(this);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(Ui.AppBg);

        var bounds = ClientRectangle;
        if (bounds.Width < 120 || bounds.Height < 100) return;

        var plot = GetPlotRectangle(bounds);
        using var borderPen = new Pen(Color.FromArgb(70, 70, 90));
        using var gridPen = new Pen(Color.FromArgb(40, 40, 58));
        using var axisPen = new Pen(Color.FromArgb(95, 95, 120));
        using var textBrush = new SolidBrush(Ui.Text);
        using var dimBrush = new SolidBrush(Ui.TextDim);
        using var titleFont = new Font("Segoe UI", 10, FontStyle.Bold);
        using var axisFont = new Font("Segoe UI", 8, FontStyle.Regular);

        var title = Metric switch
        {
            SensorChartMetric.Co2 => "CO₂ trend (ppm)",
            SensorChartMetric.Temperature => "Temperature trend (°C)",
            SensorChartMetric.Humidity => "Humidity trend (%)",
            _ => "Sensor trend"
        };
        g.DrawString(title, titleFont, textBrush, bounds.Left + 8, bounds.Top + 6);

        using var bgBrush = new SolidBrush(Ui.CardBg);
        g.FillRectangle(bgBrush, plot);
        g.DrawRectangle(borderPen, plot);

        for (var i = 1; i <= 4; i++)
        {
            var y = plot.Top + (plot.Height * i / 5);
            g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
        }

        for (var i = 1; i <= 5; i++)
        {
            var x = plot.Left + (plot.Width * i / 6);
            g.DrawLine(gridPen, x, plot.Top, x, plot.Bottom);
        }

        if (_rows.Count == 0)
        {
            g.DrawString("No measurements in the selected period.", titleFont, dimBrush, plot.Left + 18, plot.Top + 26);
            return;
        }

        var values = _rows.Select(GetValue).ToList();
        var (min, max) = GetValueRange(values);

        DrawYAxis(g, plot, min, max, axisFont, dimBrush, gridPen);

        if (Metric == SensorChartMetric.Co2)
        {
            DrawThreshold(g, plot, WarningThresholdPpm, min, max, "Warning", Color.Goldenrod);
            DrawThreshold(g, plot, CriticalThresholdPpm, min, max, "Critical", Color.IndianRed);
        }

        var start = _rows.First().TimestampUtc;
        var end = _rows.Last().TimestampUtc;
        var totalSeconds = Math.Max(1, (end - start).TotalSeconds);

        PointF MapPoint(MeasurementRecord row)
        {
            var x = plot.Left + (float)((row.TimestampUtc - start).TotalSeconds / totalSeconds * plot.Width);
            var value = GetValue(row);
            var y = plot.Bottom - (float)((value - min) / (max - min) * plot.Height);
            return new PointF(x, y);
        }

        using var linePen = new Pen(GetMetricColor(), 2.2f);
        using var pointBrush = new SolidBrush(GetMetricColor());

        if (_rows.Count == 1)
        {
            var p = MapPoint(_rows[0]);
            g.FillEllipse(pointBrush, p.X - 3, p.Y - 3, 6, 6);
        }
        else
        {
            var points = _rows.Select(MapPoint).ToArray();
            g.DrawLines(linePen, points);
            foreach (var p in points.Where((_, idx) => idx % Math.Max(1, points.Length / 24) == 0))
            {
                g.FillEllipse(pointBrush, p.X - 2.5f, p.Y - 2.5f, 5, 5);
            }
        }

        g.DrawLine(axisPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom);
        g.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom);

        var firstLabel = start.ToLocalTime().ToString("MM-dd HH:mm");
        var lastLabel = end.ToLocalTime().ToString("MM-dd HH:mm");
        g.DrawString(firstLabel, axisFont, dimBrush, plot.Left, plot.Bottom + 8);
        var lastSize = g.MeasureString(lastLabel, axisFont);
        g.DrawString(lastLabel, axisFont, dimBrush, plot.Right - lastSize.Width, plot.Bottom + 8);

        var latest = _rows.Last();
        var latestText = Metric switch
        {
            SensorChartMetric.Co2 => $"Latest: {latest.Co2Ppm} ppm",
            SensorChartMetric.Temperature => $"Latest: {latest.TempC:0.0} °C",
            SensorChartMetric.Humidity => $"Latest: {latest.HumidityRh:0.0}%",
            _ => string.Empty
        };
        var latestSize = g.MeasureString(latestText, axisFont);
        g.DrawString(latestText, axisFont, textBrush, plot.Right - latestSize.Width - 4, plot.Top + 4);
    }


    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (_rows.Count == 0 || ClientRectangle.Width < 120 || ClientRectangle.Height < 100)
        {
            HideChartTooltip();
            return;
        }

        var plot = GetPlotRectangle(ClientRectangle);
        if (!plot.Contains(e.Location))
        {
            HideChartTooltip();
            return;
        }

        var values = _rows.Select(GetValue).ToList();
        var (min, max) = GetValueRange(values);
        var start = _rows.First().TimestampUtc;
        var end = _rows.Last().TimestampUtc;
        var totalSeconds = Math.Max(1, (end - start).TotalSeconds);

        var bestIndex = -1;
        var bestDistance = double.MaxValue;

        for (var i = 0; i < _rows.Count; i++)
        {
            var point = MapPoint(_rows[i], plot, start, totalSeconds, min, max);
            var dx = point.X - e.X;
            var dy = point.Y - e.Y;
            var distance = Math.Sqrt(dx * dx + dy * dy);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = i;
            }
        }

        if (bestIndex < 0 || bestDistance > 18)
        {
            HideChartTooltip();
            return;
        }

        if (bestIndex == _lastTooltipIndex) return;

        _lastTooltipIndex = bestIndex;
        var row = _rows[bestIndex];
        var valueText = Metric switch
        {
            SensorChartMetric.Co2 => $"CO₂: {row.Co2Ppm} ppm",
            SensorChartMetric.Temperature => $"Temperature: {row.TempC:0.0} °C",
            SensorChartMetric.Humidity => $"Humidity: {row.HumidityRh:0.0}%",
            _ => string.Empty
        };

        var text = $"{row.TimestampUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss}\n{valueText}\nCO₂: {row.Co2Ppm} ppm | Temp: {row.TempC:0.0} °C | RH: {row.HumidityRh:0.0}%";
        _tooltip.Show(text, this, e.X + 14, e.Y + 14, 5000);
    }

    private void HideChartTooltip()
    {
        if (_lastTooltipIndex == -1) return;
        _lastTooltipIndex = -1;
        _tooltip.Hide(this);
    }

    private Rectangle GetPlotRectangle(Rectangle bounds)
    {
        return new Rectangle(bounds.Left + 58, bounds.Top + 30, bounds.Width - 88, bounds.Height - 76);
    }

    private (double Min, double Max) GetValueRange(IReadOnlyList<double> values)
    {
        var min = values.Min();
        var max = values.Max();

        if (Metric == SensorChartMetric.Co2)
        {
            min = Math.Min(min, 400);
            max = Math.Max(max, CriticalThresholdPpm + 100);
        }
        else if (Metric == SensorChartMetric.Temperature)
        {
            min = Math.Floor(min - 1);
            max = Math.Ceiling(max + 1);
        }
        else
        {
            min = Math.Max(0, Math.Floor(min - 5));
            max = Math.Min(100, Math.Ceiling(max + 5));
        }

        if (Math.Abs(max - min) < 0.001)
        {
            min -= 1;
            max += 1;
        }

        return (min, max);
    }

    private PointF MapPoint(MeasurementRecord row, Rectangle plot, DateTime start, double totalSeconds, double min, double max)
    {
        var x = plot.Left + (float)((row.TimestampUtc - start).TotalSeconds / totalSeconds * plot.Width);
        var value = GetValue(row);
        var y = plot.Bottom - (float)((value - min) / (max - min) * plot.Height);
        return new PointF(x, y);
    }

    private static void DrawYAxis(Graphics g, Rectangle plot, double min, double max, Font font, Brush brush, Pen gridPen)
    {
        for (var i = 0; i <= 5; i++)
        {
            var value = max - ((max - min) * i / 5.0);
            var y = plot.Top + (plot.Height * i / 5);
            var text = value >= 100 ? value.ToString("0") : value.ToString("0.0");
            var size = g.MeasureString(text, font);
            g.DrawString(text, font, brush, plot.Left - size.Width - 6, y - size.Height / 2);
            if (i != 0 && i != 5) g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
        }
    }

    private static void DrawThreshold(Graphics g, Rectangle plot, double threshold, double min, double max, string label, Color color)
    {
        if (threshold < min || threshold > max) return;

        var y = plot.Bottom - (float)((threshold - min) / (max - min) * plot.Height);
        using var pen = new Pen(color, 1.4f) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
        using var brush = new SolidBrush(color);
        using var font = new Font("Segoe UI", 8, FontStyle.Bold);
        g.DrawLine(pen, plot.Left, y, plot.Right, y);
        g.DrawString($"{label} {threshold:0}", font, brush, plot.Left + 6, y - 18);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tooltip.Dispose();
        }
        base.Dispose(disposing);
    }

    private double GetValue(MeasurementRecord row)
    {
        return Metric switch
        {
            SensorChartMetric.Co2 => row.Co2Ppm,
            SensorChartMetric.Temperature => row.TempC,
            SensorChartMetric.Humidity => row.HumidityRh,
            _ => row.Co2Ppm
        };
    }

    private Color GetMetricColor()
    {
        return Metric switch
        {
            SensorChartMetric.Co2 => Ui.Accent,
            SensorChartMetric.Temperature => Color.Orange,
            SensorChartMetric.Humidity => Color.DeepSkyBlue,
            _ => Ui.Accent
        };
    }
}
