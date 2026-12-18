using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Helpers;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI.Controls
{
    public class ReportsView : UserControl
    {
        private readonly ReportService _service = new();
        private readonly List<ReportDefinition> _defs = new();

        private readonly ComboBox _cmbReport = new();
        private readonly DateTimePicker _dtFrom = new();
        private readonly DateTimePicker _dtTo = new();
        private readonly Button _btnGenerate, _btnPrint, _btnPdf, _btnCsv;
        private readonly DataGridView _grid = new();
        private readonly Label _lblDesc = new();
        private readonly Label _lblSummary = new();
        private readonly Label _lblStatus = new();

        private ReportResult? _current;
        private int _loadId;
        private bool _suppress;

        public ReportsView()
        {
            Dock = DockStyle.Fill;
            BackColor = AppColors.LightGray;

            _btnGenerate = MakeButton("GENERATE", AppColors.Gold, AppColors.Navy, 120);
            _btnPrint = MakeButton("PRINT PREVIEW", AppColors.Navy, Color.White, 150);
            _btnPdf = MakeButton("EXPORT PDF", Color.FromArgb(185, 28, 28), Color.White, 130);
            _btnCsv = MakeButton("EXPORT CSV (EXCEL)", Color.FromArgb(22, 163, 74), Color.White, 180);

            try { _defs.AddRange(_service.GetAvailable()); }
            catch (UnauthorizedAccessException) { }

            BuildUi();
            Load += (s, e) =>
            {
                if (_defs.Count == 0)
                {
                    _lblStatus.Text = "No reports are available for your role.";
                    _btnGenerate.Enabled = false;
                    _cmbReport.Enabled = false;
                    return;
                }
                _cmbReport.SelectedIndex = 0;          // fires the handler: sets dates and generates
            };
        }

        // ------------------------------------------------------------------ UI
        private static Button MakeButton(string text, Color back, Color fore, int width)
        {
            var b = new Button
            {
                Text = text,
                Size = new Size(width, 36),
                Margin = new Padding(0, 0, 10, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = back,
                ForeColor = fore,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private static Label Caption(string text) => new()
        {
            Text = text,
            AutoSize = true,
            ForeColor = AppColors.Muted,
            Margin = new Padding(6, 12, 6, 0)
        };

        private void BuildUi()
        {
            var root = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 12, 24, 16), BackColor = AppColors.LightGray };

            // ----- row 1: report + dates -----
            var row1 = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 48,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent
            };

            _cmbReport.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbReport.Width = 240;
            _cmbReport.Margin = new Padding(0, 6, 10, 0);
            foreach (ReportDefinition d in _defs) _cmbReport.Items.Add(d);
            _cmbReport.SelectedIndexChanged += async (s, e) =>
            {
                if (_suppress) return;
                ApplyPreset();
                await GenerateAsync();
            };

            foreach (DateTimePicker dt in new[] { _dtFrom, _dtTo })
            {
                dt.Format = DateTimePickerFormat.Custom;
                dt.CustomFormat = "yyyy-MM-dd";
                dt.Width = 130;
                dt.Margin = new Padding(0, 6, 0, 0);
            }

            _btnGenerate.Margin = new Padding(14, 0, 10, 0);
            _btnGenerate.Click += async (s, e) => await GenerateAsync();

            row1.Controls.AddRange(new Control[]
                { _cmbReport, Caption("From"), _dtFrom, Caption("To"), _dtTo, _btnGenerate });

            // ----- row 2: print / export -----
            var row2 = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 48,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent
            };

            _btnPrint.Click += (s, e) => { if (_current != null) ReportExporter.ShowPreview(FindForm(), _current); };
            _btnPdf.Click += (s, e) => ShowExportResult(_current == null ? (false, "") : ReportExporter.ExportPdf(FindForm(), _current));
            _btnCsv.Click += (s, e) => ShowExportResult(_current == null ? (false, "") : ReportExporter.ExportCsv(FindForm(), _current));

            _lblStatus.AutoSize = true;
            _lblStatus.ForeColor = AppColors.Muted;
            _lblStatus.Margin = new Padding(10, 9, 0, 0);

            row2.Controls.AddRange(new Control[] { _btnPrint, _btnPdf, _btnCsv, _lblStatus });
            SetExportEnabled(false);

            var toolbar = new Panel { Dock = DockStyle.Top, Height = 100, BackColor = Color.Transparent };
            toolbar.Controls.Add(row2);
            toolbar.Controls.Add(row1);

            // ----- grid -----
            ConfigureGrid();
            var gridHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
            gridHost.Controls.Add(_grid);

            // ----- description + summary -----
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 104, BackColor = Color.White, Padding = new Padding(16, 8, 16, 8) };
            _lblSummary.Dock = DockStyle.Fill;
            _lblSummary.ForeColor = AppColors.Navy;
            _lblSummary.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            _lblDesc.Dock = DockStyle.Top;
            _lblDesc.Height = 24;
            _lblDesc.ForeColor = AppColors.Muted;
            bottom.Controls.Add(_lblSummary);   // fill first
            bottom.Controls.Add(_lblDesc);      // then the top part

            // Order: Fill first, then Bottom, then Top
            root.Controls.Add(gridHost);
            root.Controls.Add(bottom);
            root.Controls.Add(toolbar);
            Controls.Add(root);
        }

        private void ConfigureGrid()
        {
            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = false;
            _grid.MultiSelect = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.BorderStyle = BorderStyle.None;
            _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            _grid.BackgroundColor = Color.White;
            _grid.GridColor = AppColors.LightGray;
            _grid.EnableHeadersVisualStyles = false;
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _grid.ColumnHeadersHeight = 36;
            _grid.RowTemplate.Height = 30;
            _grid.ColumnHeadersDefaultCellStyle.BackColor = AppColors.Navy;
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = AppColors.Navy;
            _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(254, 243, 199);
            _grid.DefaultCellStyle.SelectionForeColor = AppColors.Text;
            _grid.DefaultCellStyle.ForeColor = AppColors.Text;
        }

        private void SetExportEnabled(bool on)
        {
            _btnPrint.Enabled = on;
            _btnPdf.Enabled = on;
            _btnCsv.Enabled = on;
        }

        // ------------------------------------------------------------------ dates
        private void ApplyPreset()
        {
            if (_cmbReport.SelectedItem is not ReportDefinition def) return;

            DateTime today = DateTime.Today;
            (DateTime from, DateTime to) = def.Preset switch
            {
                DatePreset.Last7Days => (today.AddDays(-6), today),
                DatePreset.ThisMonth => (new DateTime(today.Year, today.Month, 1), today),
                DatePreset.ThisYear => (new DateTime(today.Year, 1, 1), today),
                _ => (today, today)
            };

            _suppress = true;
            _dtFrom.Value = from;
            _dtTo.Value = to;
            _suppress = false;

            _lblDesc.Text = def.Description;
        }

        // ------------------------------------------------------------------ data
        private async Task GenerateAsync()
        {
            if (_cmbReport.SelectedItem is not ReportDefinition def) return;

            int id = ++_loadId;                       // ignore results of older requests
            DateTime from = _dtFrom.Value.Date;
            DateTime to = _dtTo.Value.Date;

            _btnGenerate.Enabled = false;
            _lblStatus.Text = "Generating...";

            try
            {
                var (report, error) = await Task.Run(() => _service.Generate(def.Kind, from, to));
                if (IsDisposed || id != _loadId) return;

                if (report == null)
                {
                    _current = null;
                    _grid.DataSource = null;
                    _lblSummary.Text = "";
                    _lblStatus.Text = error;
                    SetExportEnabled(false);
                    return;
                }

                _current = report;
                _grid.DataSource = report.Table;
                FormatColumns();
                _lblSummary.Text = string.Join(Environment.NewLine, report.Summary);
                _lblStatus.Text = $"{report.Table.Rows.Count} row(s)   |   {report.Period}";
                SetExportEnabled(true);
            }
            catch (Exception)
            {
                if (!IsDisposed)
                {
                    _current = null;
                    _lblStatus.Text = "Could not generate the report. Please check the database connection.";
                    SetExportEnabled(false);
                }
            }
            finally
            {
                if (!IsDisposed) _btnGenerate.Enabled = true;
            }
        }

        private void FormatColumns()
        {
            foreach (DataGridViewColumn col in _grid.Columns)
            {
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
                string h = col.HeaderText;
                Type? t = col.ValueType;

                if (h.Contains("(ETB)"))
                {
                    col.DefaultCellStyle.Format = "N2";
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                else if (h.Contains('%'))
                {
                    col.DefaultCellStyle.Format = "N1";
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                else if (t == typeof(int) || t == typeof(long) || t == typeof(decimal))
                {
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }
        }

        private static void ShowExportResult((bool Done, string Message) result)
        {
            if (string.IsNullOrEmpty(result.Message)) return;     // cancelled
            MessageBox.Show(result.Message,
                result.Done ? "Success" : "Not possible",
                MessageBoxButtons.OK,
                result.Done ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
    }
}