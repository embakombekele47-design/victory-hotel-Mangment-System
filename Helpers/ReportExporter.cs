using System.Data;
using System.Drawing.Printing;
using System.Globalization;
using System.Text;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.Helpers
{
    /// <summary>Print preview, PDF export (Microsoft Print to PDF) and CSV export of a report.</summary>
    public static class ReportExporter
    {
        // ------------------------------------------------------------------ public
        public static void ShowPreview(IWin32Window? owner, ReportResult report)
        {
            using PrintDocument doc = CreateDocument(report, null);
            using var preview = new PrintPreviewDialog
            {
                Document = doc,
                Width = 1100,
                Height = 780,
                StartPosition = FormStartPosition.CenterParent
            };
            preview.ShowDialog(owner);
        }

        /// <summary>Done = false with an empty message means the user cancelled.</summary>
        public static (bool Done, string Message) ExportPdf(IWin32Window? owner, ReportResult report)
        {
            const string pdfPrinter = "Microsoft Print to PDF";

            bool installed = PrinterSettings.InstalledPrinters.Cast<string>()
                .Any(p => string.Equals(p, pdfPrinter, StringComparison.OrdinalIgnoreCase));
            if (!installed)
                return (false, "The 'Microsoft Print to PDF' printer is not installed on this computer.\n" +
                               "Use PRINT PREVIEW and choose another PDF printer, or use EXPORT CSV.");

            using var dlg = new SaveFileDialog
            {
                Filter = "PDF file (*.pdf)|*.pdf",
                FileName = SafeName(report.Title) + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".pdf",
                OverwritePrompt = true
            };
            if (dlg.ShowDialog(owner) != DialogResult.OK) return (false, "");

            try
            {
                var settings = new PrinterSettings
                {
                    PrinterName = pdfPrinter,
                    PrintToFile = true,
                    PrintFileName = dlg.FileName
                };
                using PrintDocument doc = CreateDocument(report, settings);
                doc.Print();
                return (true, "PDF saved:\n" + dlg.FileName);
            }
            catch (Exception)
            {
                return (false, "Could not create the PDF file. Try PRINT PREVIEW, or EXPORT CSV.");
            }
        }

        public static (bool Done, string Message) ExportCsv(IWin32Window? owner, ReportResult report)
        {
            using var dlg = new SaveFileDialog
            {
                Filter = "CSV file (*.csv)|*.csv",
                FileName = SafeName(report.Title) + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv",
                OverwritePrompt = true
            };
            if (dlg.ShowDialog(owner) != DialogResult.OK) return (false, "");

            try
            {
                var sb = new StringBuilder();
                sb.AppendLine(string.Join(",", report.Table.Columns.Cast<DataColumn>().Select(c => Csv(c.ColumnName))));

                foreach (DataRow row in report.Table.Rows)
                {
                    var cells = new List<string>();
                    foreach (DataColumn col in report.Table.Columns)
                    {
                        object v = row[col];
                        cells.Add(v switch
                        {
                            DBNull => "",
                            decimal d => d.ToString("0.00", CultureInfo.InvariantCulture),
                            string s => Csv(s),
                            _ => Csv(Convert.ToString(v, CultureInfo.InvariantCulture) ?? "")
                        });
                    }
                    sb.AppendLine(string.Join(",", cells));
                }

                File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));   // BOM so Excel reads UTF-8
                return (true, "CSV saved:\n" + dlg.FileName);
            }
            catch (Exception)
            {
                return (false, "Could not save the file. Make sure it is not open in another program.");
            }
        }

        // ------------------------------------------------------------------ helpers
        private static string SafeName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return name.Replace(' ', '_');
        }

        /// <summary>Quotes a text cell and neutralizes spreadsheet formulas (CSV injection).</summary>
        private static string Csv(string s)
        {
            if (s.Length > 0 && "=+-@\t\r".Contains(s[0])) s = "'" + s;
            if (s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0)
                s = "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        private static bool IsNumeric(Type t) =>
            t == typeof(decimal) || t == typeof(int) || t == typeof(long) ||
            t == typeof(double) || t == typeof(short) || t == typeof(float);

        private static string FormatCell(DataColumn col, object value)
        {
            if (value is DBNull) return "";
            if (value is decimal d)
                return col.ColumnName.Contains('%') ? d.ToString("N1") : d.ToString("N2");
            return Convert.ToString(value, CultureInfo.CurrentCulture) ?? "";
        }

        // ------------------------------------------------------------------ the printed page
        private static PrintDocument CreateDocument(ReportResult report, PrinterSettings? settings)
        {
            var doc = new PrintDocument { DocumentName = report.Title };
            if (settings != null) doc.PrinterSettings = settings;
            doc.DefaultPageSettings.Landscape = true;
            doc.DefaultPageSettings.Margins = new Margins(40, 40, 40, 50);

            DataTable table = report.Table;
            int colCount = table.Columns.Count;

            string[][] cells = table.Rows.Cast<DataRow>()
                .Select(r => table.Columns.Cast<DataColumn>().Select(c => FormatCell(c, r[c])).ToArray())
                .ToArray();
            bool[] rightAlign = table.Columns.Cast<DataColumn>().Select(c => IsNumeric(c.DataType)).ToArray();

            float[] natural = new float[colCount];
            int rowIndex = 0, summaryIndex = 0, page = 1;

            doc.BeginPrint += (s, e) =>
            {
                rowIndex = 0; summaryIndex = 0; page = 1;

                using var bmp = new Bitmap(1, 1);
                using Graphics g = Graphics.FromImage(bmp);
                using var f = new Font("Segoe UI", 8.5f);
                using var fb = new Font("Segoe UI", 8.5f, FontStyle.Bold);

                for (int i = 0; i < colCount; i++)
                {
                    float w = g.MeasureString(table.Columns[i].ColumnName, fb).Width;
                    foreach (string[] row in cells.Take(500))
                        w = Math.Max(w, g.MeasureString(row[i], f).Width);
                    natural[i] = Math.Min(w + 14, 260f);
                }
            };

            doc.PrintPage += (s, e) =>
            {
                Graphics? g = e.Graphics;
                if (g == null) return;

                Rectangle b = e.MarginBounds;
                float y = b.Top;

                using var titleFont = new Font("Segoe UI", 16f, FontStyle.Bold);
                using var subFont = new Font("Segoe UI", 10f);
                using var font = new Font("Segoe UI", 8.5f);
                using var fontBold = new Font("Segoe UI", 8.5f, FontStyle.Bold);
                using var navy = new SolidBrush(AppColors.Navy);
                using var gold = new SolidBrush(AppColors.Gold);
                using var muted = new SolidBrush(AppColors.Muted);
                using var stripe = new SolidBrush(Color.FromArgb(245, 246, 248));
                using var white = new SolidBrush(Color.White);
                using var black = new SolidBrush(Color.Black);

                using var leftFmt = new StringFormat(StringFormatFlags.NoWrap)
                { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
                using var rightFmt = new StringFormat(StringFormatFlags.NoWrap)
                { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };

                // ----- page title -----
                if (page == 1)
                {
                    g.DrawString("Victory Hotel - Hossana, Ethiopia", titleFont, gold, b.Left, y);
                    y += titleFont.GetHeight(g) + 2;
                    g.DrawString(report.Title, titleFont, navy, b.Left, y);
                    y += titleFont.GetHeight(g) + 2;
                    g.DrawString($"Period: {report.Period}", subFont, black, b.Left, y);
                    y += subFont.GetHeight(g) + 10;
                }
                else
                {
                    g.DrawString($"{report.Title}  ({report.Period})", fontBold, navy, b.Left, y);
                    y += fontBold.GetHeight(g) + 8;
                }

                // ----- column widths scaled to the page -----
                float totalNatural = Math.Max(1f, natural.Sum());
                float scale = b.Width / totalNatural;
                float[] widths = natural.Select(w => w * scale).ToArray();
                float rowH = font.GetHeight(g) + 8;

                // ----- header row -----
                g.FillRectangle(navy, b.Left, y, b.Width, rowH);
                float x = b.Left;
                for (int i = 0; i < colCount; i++)
                {
                    var rect = new RectangleF(x + 4, y, widths[i] - 8, rowH);
                    g.DrawString(table.Columns[i].ColumnName, fontBold, white, rect, rightAlign[i] ? rightFmt : leftFmt);
                    x += widths[i];
                }
                y += rowH;

                // ----- data rows -----
                bool more = false;
                while (rowIndex < cells.Length)
                {
                    if (y + rowH > b.Bottom) { more = true; break; }

                    if (rowIndex % 2 == 1) g.FillRectangle(stripe, b.Left, y, b.Width, rowH);

                    x = b.Left;
                    for (int i = 0; i < colCount; i++)
                    {
                        var rect = new RectangleF(x + 4, y, widths[i] - 8, rowH);
                        g.DrawString(cells[rowIndex][i], font, black, rect, rightAlign[i] ? rightFmt : leftFmt);
                        x += widths[i];
                    }
                    y += rowH;
                    rowIndex++;
                }

                // ----- summary (after the last row) -----
                if (!more)
                {
                    if (cells.Length == 0)
                    {
                        g.DrawString("No data for this period.", font, muted, b.Left + 4, y + 6);
                        y += rowH + 6;
                    }

                    y += 10;
                    float lineH = fontBold.GetHeight(g) + 4;
                    while (summaryIndex < report.Summary.Count)
                    {
                        if (y + lineH > b.Bottom) { more = true; break; }
                        g.DrawString(report.Summary[summaryIndex], fontBold, navy, b.Left, y);
                        y += lineH;
                        summaryIndex++;
                    }
                }

                // ----- footer -----
                g.DrawString(
                    $"Page {page}   |   Generated {report.GeneratedAt:yyyy-MM-dd HH:mm} by {report.GeneratedBy}",
                    font, muted, b.Left, b.Bottom + 12);

                page++;
                e.HasMorePages = more;
            };

            return doc;
        }
    }
}