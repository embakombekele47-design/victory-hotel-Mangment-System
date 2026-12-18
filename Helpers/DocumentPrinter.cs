using System.Drawing.Printing;
using VictoryHotelManagementSystem.Models;

namespace VictoryHotelManagementSystem.Helpers
{
    /// <summary>Builds and shows printable invoices and receipts (print preview, then print / PDF).</summary>
    public static class DocumentPrinter
    {
        private sealed record PrintLine(
            string Left, string Right = "", float Size = 10f,
            bool Bold = false, bool Center = false, bool Rule = false);

        private static string Setting(Dictionary<string, string> s, string key, string fallback) =>
            s.TryGetValue(key, out string? v) && !string.IsNullOrWhiteSpace(v) ? v : fallback;

        private static PrintLine Kv(string key, string value, bool bold = false, float size = 10f) =>
            new(key, value, size, bold);

        private static PrintLine Spacer() => new("");
        private static PrintLine Rule() => new("", Rule: true);

        private static void AddHeader(List<PrintLine> rows, Dictionary<string, string> settings, string title)
        {
            rows.Add(new PrintLine(Setting(settings, "HotelName", "Victory Hotel"), Size: 20f, Bold: true, Center: true));
            rows.Add(new PrintLine(Setting(settings, "HotelAddress", "Hossana, Ethiopia"), Size: 10f, Center: true));
            rows.Add(Spacer());
            rows.Add(new PrintLine(title, Size: 15f, Bold: true, Center: true));
            rows.Add(Rule());
        }

        // ------------------------------------------------------------------ invoice
        public static void ShowInvoice(IWin32Window? owner, Bill b, List<BillLine> lines,
                                       List<PaymentRecord> payments, Dictionary<string, string> settings)
        {
            string cur = Setting(settings, "Currency", "ETB");
            var rows = new List<PrintLine>();
            AddHeader(rows, settings, "INVOICE");

            rows.Add(Kv("Invoice no:", $"INV-{b.BillId:D5}"));
            rows.Add(Kv("Invoice date:", b.BillDate.ToString("yyyy-MM-dd")));
            rows.Add(Kv("Reservation:", $"#{b.ReservationId}"));
            rows.Add(Kv("Guest:", b.GuestName));
            rows.Add(Kv("Phone:", b.GuestPhone));
            rows.Add(Kv("Room:", $"{b.RoomNumber} ({b.RoomType})"));
            rows.Add(Kv("Stay:", $"{b.CheckIn:yyyy-MM-dd} to {b.CheckOut:yyyy-MM-dd} ({b.Nights} night(s))"));
            rows.Add(Rule());

            rows.Add(Kv("Description", $"Amount ({cur})", bold: true));
            rows.Add(Kv($"Room charges: {b.Nights} x {b.Rate:N2}", b.RoomCharges.ToString("N2")));
            foreach (BillLine l in lines)
                rows.Add(Kv($"{l.ServiceName}  x{l.Quantity} @ {l.UnitPrice:N2}", l.LineTotal.ToString("N2")));
            if (b.Tax > 0)
                rows.Add(Kv("Tax", b.Tax.ToString("N2")));
            rows.Add(Rule());

            rows.Add(Kv("TOTAL", b.Total.ToString("N2"), bold: true, size: 12f));
            rows.Add(Kv("Paid", b.Paid.ToString("N2")));
            rows.Add(Kv("BALANCE DUE", b.Balance.ToString("N2"), bold: true, size: 12f));
            rows.Add(Kv("Payment status:", b.Status));

            if (payments.Count > 0)
            {
                rows.Add(Spacer());
                rows.Add(Kv("Payments received", "", bold: true));
                foreach (PaymentRecord p in payments.OrderBy(x => x.PaidOn).ThenBy(x => x.PaymentId))
                    rows.Add(Kv($"{p.PaidOn:yyyy-MM-dd HH:mm}   {p.Method}", p.Amount.ToString("N2")));
            }

            rows.Add(Spacer());
            rows.Add(new PrintLine($"Thank you for staying at {Setting(settings, "HotelName", "Victory Hotel")}.", Center: true));

            Show(owner, $"Invoice INV-{b.BillId:D5}", rows);
        }

        // ------------------------------------------------------------------ receipt
        public static void ShowReceipt(IWin32Window? owner, Bill b, PaymentRecord p, Dictionary<string, string> settings)
        {
            string cur = Setting(settings, "Currency", "ETB");
            var rows = new List<PrintLine>();
            AddHeader(rows, settings, "PAYMENT RECEIPT");

            rows.Add(Kv("Receipt no:", $"RCT-{p.PaymentId:D5}"));
            rows.Add(Kv("Date:", p.PaidOn.ToString("yyyy-MM-dd HH:mm")));
            rows.Add(Kv("Invoice no:", $"INV-{b.BillId:D5}"));
            rows.Add(Kv("Guest:", b.GuestName));
            rows.Add(Kv("Room:", $"{b.RoomNumber} ({b.RoomType})"));
            rows.Add(Rule());

            rows.Add(Kv($"AMOUNT RECEIVED ({cur})", p.Amount.ToString("N2"), bold: true, size: 13f));
            rows.Add(Kv("Payment method:", p.Method));
            if (!string.IsNullOrWhiteSpace(p.Reference))
                rows.Add(Kv("Reference:", p.Reference!));
            rows.Add(Kv("Received by:", p.EmployeeName));
            rows.Add(Rule());

            rows.Add(Kv("Invoice total:", b.Total.ToString("N2")));
            rows.Add(Kv("Total paid to date:", b.Paid.ToString("N2")));
            rows.Add(Kv("Balance:", b.Balance.ToString("N2"), bold: true));
            rows.Add(Kv("Payment status:", b.Status));

            rows.Add(Spacer());
            rows.Add(new PrintLine($"Thank you for staying at {Setting(settings, "HotelName", "Victory Hotel")}.", Center: true));

            Show(owner, $"Receipt RCT-{p.PaymentId:D5}", rows);
        }

        // ------------------------------------------------------------------ printing
        private static void Show(IWin32Window? owner, string title, List<PrintLine> rows)
        {
            int index = 0;

            using var doc = new PrintDocument { DocumentName = title };
            doc.DefaultPageSettings.Margins = new Margins(70, 70, 70, 70);
            doc.BeginPrint += (s, e) => index = 0;

            doc.PrintPage += (s, e) =>
            {
                Graphics? g = e.Graphics;
                if (g == null) return;

                using var leftFmt = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Near };
                using var rightFmt = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Far };
                using var centerFmt = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center };

                float x = e.MarginBounds.Left;
                float y = e.MarginBounds.Top;
                float w = e.MarginBounds.Width;

                while (index < rows.Count)
                {
                    PrintLine row = rows[index];
                    using var font = new Font("Segoe UI", row.Size, row.Bold ? FontStyle.Bold : FontStyle.Regular);
                    float h = font.GetHeight(g) + 4;

                    if (y + h > e.MarginBounds.Bottom)
                    {
                        e.HasMorePages = true;
                        return;
                    }

                    var rect = new RectangleF(x, y, w, h);
                    if (row.Rule)
                    {
                        g.DrawLine(Pens.Gray, x, y + h / 2, x + w, y + h / 2);
                    }
                    else if (row.Center)
                    {
                        g.DrawString(row.Left, font, Brushes.Black, rect, centerFmt);
                    }
                    else
                    {
                        g.DrawString(row.Left, font, Brushes.Black, rect, leftFmt);
                        if (row.Right.Length > 0)
                            g.DrawString(row.Right, font, Brushes.Black, rect, rightFmt);
                    }

                    y += h;
                    index++;
                }
                e.HasMorePages = false;
            };

            using var preview = new PrintPreviewDialog
            {
                Document = doc,
                Width = 900,
                Height = 760,
                StartPosition = FormStartPosition.CenterParent
            };
            preview.ShowDialog(owner);
        }
    }
}