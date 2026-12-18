using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI
{
    /// <summary>Shows the bill before check-out and asks where the room goes afterwards.</summary>
    public class CheckOutConfirmForm : Form
    {
        private readonly CheckBox _chkMaintenance = new();

        public bool SendToMaintenance => _chkMaintenance.Checked;

        public CheckOutConfirmForm(StayItem item)
        {
            Text = "Confirm Check-Out";
            ClientSize = new Size(460, 400);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);

            Controls.Add(new Label
            {
                Text = "Check out guest",
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = AppColors.Navy,
                AutoSize = true,
                Location = new Point(24, 18)
            });

            Controls.Add(new Label
            {
                Text = $"{item.GuestName}   |   Room {item.RoomNumber} ({item.RoomType})\n" +
                       $"Checked in: {item.ActualCheckIn:yyyy-MM-dd HH:mm}\n" +
                       $"Planned check-out: {item.PlannedCheckOut:yyyy-MM-dd}",
                ForeColor = AppColors.Text,
                Location = new Point(24, 62),
                Size = new Size(412, 70)
            });

            Controls.Add(new Label
            {
                Text = $"Total bill:  {item.BillTotal:N2} ETB\n" +
                       $"Paid:  {item.AmountPaid:N2} ETB\n" +
                       $"Balance:  {item.Balance:N2} ETB",
                Font = new Font("Consolas", 11F, FontStyle.Bold),
                ForeColor = AppColors.Navy,
                Location = new Point(24, 140),
                Size = new Size(412, 66)
            });

            var lblWarn = new Label
            {
                Location = new Point(24, 212),
                Size = new Size(412, 44),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            if (item.Balance > 0)
            {
                lblWarn.Text = "Warning: this guest still has an unpaid balance. " +
                               "The accountant can record the payment in Payments.";
                lblWarn.ForeColor = AppColors.Danger;
            }
            else
            {
                lblWarn.Text = "The bill is fully paid.";
                lblWarn.ForeColor = Color.FromArgb(22, 163, 74);
            }
            Controls.Add(lblWarn);

            _chkMaintenance.Text = "Send the room to maintenance (cleaning / repair)";
            _chkMaintenance.AutoSize = true;
            _chkMaintenance.Location = new Point(24, 270);
            Controls.Add(_chkMaintenance);

            var btnOk = new Button
            {
                Text = "CONFIRM CHECK-OUT",
                Location = new Point(24, 322),
                Size = new Size(240, 44),
                FlatStyle = FlatStyle.Flat,
                BackColor = AppColors.Gold,
                ForeColor = AppColors.Navy,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.OK
            };
            btnOk.FlatAppearance.BorderSize = 0;

            var btnCancel = new Button
            {
                Text = "CANCEL",
                Location = new Point(276, 322),
                Size = new Size(160, 44),
                FlatStyle = FlatStyle.Flat,
                BackColor = AppColors.LightGray,
                ForeColor = AppColors.Navy,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.Cancel
            };
            btnCancel.FlatAppearance.BorderSize = 0;

            Controls.Add(btnOk);
            Controls.Add(btnCancel);
            AcceptButton = btnOk;
            CancelButton = btnCancel;
        }
    }
}