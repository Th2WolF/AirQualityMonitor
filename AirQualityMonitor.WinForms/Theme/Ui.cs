namespace AirQualityMonitor.WinForms.Theme;

internal static class Ui
{
    public static readonly Color AppBg = Color.FromArgb(18, 18, 28);
    public static readonly Color PanelBg = Color.FromArgb(25, 25, 38);
    public static readonly Color CardBg = Color.FromArgb(30, 30, 45);
    public static readonly Color Text = Color.Gainsboro;
    public static readonly Color TextDim = Color.FromArgb(160, 160, 180);
    public static readonly Color Accent = Color.FromArgb(60, 130, 255);

    public static Button NavButton(string text)
    {
        return new Button
        {
            Text = text,
            Dock = DockStyle.Top,
            Height = 44,
            FlatStyle = FlatStyle.Flat,
            BackColor = PanelBg,
            ForeColor = Text,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 0, 0)
        };
    }



    public static Button ActionButton(string text, int width = 100)
    {
        var button = new Button
        {
            Text = text,
            Width = width,
            Height = 30,
            MinimumSize = new Size(width, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = CardBg,
            ForeColor = Text,
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = new Padding(4, 3, 4, 3)
        };
        button.FlatAppearance.BorderColor = TextDim;
        return button;
    }

    public static Label Title(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = false,
            Height = 34,
            Dock = DockStyle.Top,
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            ForeColor = Text
        };
    }


    public static void ApplyGridTheme(DataGridView grid)
    {
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;
        grid.EnableHeadersVisualStyles = false;
        grid.RowHeadersVisible = false;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.MultiSelect = false;
        grid.GridColor = Color.FromArgb(220, 220, 220);

        grid.DefaultCellStyle.BackColor = Color.White;
        grid.DefaultCellStyle.ForeColor = Color.FromArgb(25, 25, 25);
        grid.DefaultCellStyle.SelectionBackColor = Accent;
        grid.DefaultCellStyle.SelectionForeColor = Color.White;
        grid.DefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Regular);

        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 247, 250);
        grid.AlternatingRowsDefaultCellStyle.ForeColor = Color.FromArgb(25, 25, 25);
        grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = Accent;
        grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = Color.White;

        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(235, 238, 245);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(20, 20, 20);
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(235, 238, 245);
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.FromArgb(20, 20, 20);
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);

        grid.RowsDefaultCellStyle.ForeColor = Color.FromArgb(25, 25, 25);
        grid.RowsDefaultCellStyle.BackColor = Color.White;
        grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
        grid.RowTemplate.Height = 26;
    }

    public static Label SectionHeader(string text)
    {
        return new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Text = text,
            ForeColor = Text,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            BackColor = CardBg,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 0, 0)
        };
    }


    public static void ApplyEventRowColors(DataGridView grid)
    {
        grid.DataBindingComplete += (_, _) => ColorEventRows(grid);
    }

    public static void ColorEventRows(DataGridView grid)
    {
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.IsNewRow) continue;

            var severity = GetCellText(row, "Severity");
            var type = GetCellText(row, "Type");

            var (back, fore) = GetEventColors(severity, type);
            row.DefaultCellStyle.BackColor = back;
            row.DefaultCellStyle.ForeColor = fore;
            row.DefaultCellStyle.SelectionBackColor = Accent;
            row.DefaultCellStyle.SelectionForeColor = Color.White;

            if (row.DataGridView?.Columns.Contains("Severity") == true)
            {
                row.Cells["Severity"].Style.BackColor = Darken(back);
                row.Cells["Severity"].Style.ForeColor = fore;
                row.Cells["Severity"].Style.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            }

            if (row.DataGridView?.Columns.Contains("Type") == true)
            {
                row.Cells["Type"].Style.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            }
        }
    }

    public static void ColorStatusRows(DataGridView grid)
    {
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.IsNewRow) continue;
            var status = GetCellText(row, "Status");
            if (string.IsNullOrWhiteSpace(status)) continue;

            var (back, fore) = status switch
            {
                "Critical" or "Sensor Error" => (Color.FromArgb(255, 235, 238), Color.FromArgb(120, 0, 0)),
                "Warning" => (Color.FromArgb(255, 248, 225), Color.FromArgb(105, 70, 0)),
                "Offline" => (Color.FromArgb(238, 238, 238), Color.FromArgb(60, 60, 60)),
                "Good" => (Color.FromArgb(232, 245, 233), Color.FromArgb(0, 90, 40)),
                _ => (Color.White, Color.FromArgb(25, 25, 25))
            };

            row.DefaultCellStyle.BackColor = back;
            row.DefaultCellStyle.ForeColor = fore;
            row.DefaultCellStyle.SelectionBackColor = Accent;
            row.DefaultCellStyle.SelectionForeColor = Color.White;

            if (row.DataGridView?.Columns.Contains("Status") == true)
            {
                row.Cells["Status"].Style.BackColor = Darken(back);
                row.Cells["Status"].Style.ForeColor = fore;
                row.Cells["Status"].Style.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            }
        }
    }

    private static string GetCellText(DataGridViewRow row, string columnName)
    {
        return row.DataGridView?.Columns.Contains(columnName) == true
            ? row.Cells[columnName].Value?.ToString() ?? string.Empty
            : string.Empty;
    }

    private static (Color Back, Color Fore) GetEventColors(string severity, string type)
    {
        if (string.Equals(type, "Recovered", StringComparison.OrdinalIgnoreCase))
            return (Color.FromArgb(232, 245, 233), Color.FromArgb(0, 90, 40));

        if (string.Equals(type, "DeviceOffline", StringComparison.OrdinalIgnoreCase))
            return (Color.FromArgb(255, 243, 224), Color.FromArgb(120, 70, 0));

        if (string.Equals(type, "SensorError", StringComparison.OrdinalIgnoreCase))
            return (Color.FromArgb(255, 235, 238), Color.FromArgb(120, 0, 0));

        return severity switch
        {
            "Critical" => (Color.FromArgb(255, 235, 238), Color.FromArgb(120, 0, 0)),
            "Warning" => (Color.FromArgb(255, 248, 225), Color.FromArgb(105, 70, 0)),
            "Info" => (Color.FromArgb(232, 245, 233), Color.FromArgb(0, 90, 40)),
            _ => (Color.White, Color.FromArgb(25, 25, 25))
        };
    }

    private static Color Darken(Color color)
    {
        return Color.FromArgb(
            Math.Max(0, color.R - 18),
            Math.Max(0, color.G - 18),
            Math.Max(0, color.B - 18));
    }

}
