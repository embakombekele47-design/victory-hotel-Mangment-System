using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Security;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI
{
    /// <summary>Dialog to change one's own password, or for an administrator to reset another user's.</summary>
    public class PasswordForm : Form
    {
        private readonly Func<string, string, Task<OperationResult>> _save;   // (current, new)
        private readonly bool _askCurrent;

        private readonly TextBox _txtCurrent = new();
        private readonly TextBox _txtNew = new();
        private readonly TextBox _txtConfirm = new();
        private readonly CheckBox _chkShow = new();
        private readonly Button _btnGenerate = new();
        private readonly Label _lblError = new();
        private readonly Button _btnSave = new();
        private readonly Button _btnCancel = new();

        public string ResultMessage { get; private set; } = "";

        public PasswordForm(string title, string subtitle, bool askCurrent, bool allowGenerate,
                            Func<string, string, Task<OperationResult>> save)
        {
            _save = save;
            _askCurrent = askCurrent;

            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);

            Controls.Add(new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = AppColors.Navy,
                AutoSize = true,
                Location = new Point(24, 18)
            });
            Controls.Add(new Label
            {
                Text = subtitle,
                ForeColor = AppColors.Muted,
                Location = new Point(24, 56),
                Size = new Size(412, 24)
            });

            int y = 92;

            if (askCurrent)
            {
                AddLabel("Current password *", y);
                _txtCurrent.Location = new Point(24, y + 24);
                _txtCurrent.Width = 412;
                _txtCurrent.MaxLength = 100;
                _txtCurrent.UseSystemPasswordChar = true;
                Controls.Add(_txtCurrent);
                y += 60;
            }

            AddLabel("New password *", y);
            _txtNew.Location = new Point(24, y + 24);
            _txtNew.Width = 412;
            _txtNew.MaxLength = 100;
            _txtNew.UseSystemPasswordChar = true;
            Controls.Add(_txtNew);
            y += 60;

            AddLabel("Confirm new password *", y);
            _txtConfirm.Location = new Point(24, y + 24);
            _txtConfirm.Width = 412;
            _txtConfirm.MaxLength = 100;
            _txtConfirm.UseSystemPasswordChar = true;
            Controls.Add(_txtConfirm);
            y += 60;

            _chkShow.Text = "Show password";
            _chkShow.AutoSize = true;
            _chkShow.ForeColor = AppColors.Muted;
            _chkShow.Location = new Point(24, y);
            _chkShow.CheckedChanged += (s, e) =>
            {
                bool hide = !_chkShow.Checked;
                _txtCurrent.UseSystemPasswordChar = hide;
                _txtNew.UseSystemPasswordChar = hide;
                _txtConfirm.UseSystemPasswordChar = hide;
            };
            Controls.Add(_chkShow);

            if (allowGenerate)
            {
                _btnGenerate.Text = "GENERATE";
                _btnGenerate.Location = new Point(316, y - 6);
                _btnGenerate.Size = new Size(120, 30);
                Style(_btnGenerate, AppColors.Navy, Color.White);
                _btnGenerate.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                _btnGenerate.Click += (s, e) =>
                {
                    string p = PasswordPolicy.Generate();
                    _txtNew.Text = p;
                    _txtConfirm.Text = p;
                    _chkShow.Checked = true;
                };
                Controls.Add(_btnGenerate);
            }
            y += 30;

            Controls.Add(new Label
            {
                Text = PasswordPolicy.Hint,
                ForeColor = AppColors.Muted,
                Font = new Font("Segoe UI", 8.5F),
                Location = new Point(24, y),
                Size = new Size(412, 34)
            });
            y += 38;

            _lblError.ForeColor = AppColors.Danger;
            _lblError.Location = new Point(24, y);
            _lblError.Size = new Size(412, 36);
            Controls.Add(_lblError);
            y += 42;

            _btnSave.Text = askCurrent ? "CHANGE PASSWORD" : "RESET PASSWORD";
            _btnSave.Location = new Point(24, y);
            _btnSave.Size = new Size(220, 42);
            Style(_btnSave, AppColors.Gold, AppColors.Navy);
            _btnSave.Click += async (s, e) => await SaveAsync();
            Controls.Add(_btnSave);

            _btnCancel.Text = "CANCEL";
            _btnCancel.Location = new Point(256, y);
            _btnCancel.Size = new Size(180, 42);
            Style(_btnCancel, AppColors.LightGray, AppColors.Navy);
            _btnCancel.DialogResult = DialogResult.Cancel;
            Controls.Add(_btnCancel);

            ClientSize = new Size(460, y + 66);
            AcceptButton = _btnSave;
            CancelButton = _btnCancel;
        }

        private void AddLabel(string text, int y) =>
            Controls.Add(new Label { Text = text, ForeColor = AppColors.Text, AutoSize = true, Location = new Point(24, y) });

        private static void Style(Button b, Color back, Color fore)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = back;
            b.ForeColor = fore;
            b.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
        }

        private async Task SaveAsync()
        {
            _lblError.Text = "";

            if (_askCurrent && _txtCurrent.Text.Length == 0)
            {
                _lblError.Text = "Please enter your current password.";
                return;
            }
            if (_txtNew.Text != _txtConfirm.Text)
            {
                _lblError.Text = "The two new passwords do not match.";
                return;
            }

            string current = _txtCurrent.Text;
            string newPwd = _txtNew.Text;

            _btnSave.Enabled = false;
            UseWaitCursor = true;
            try
            {
                OperationResult result = await _save(current, newPwd);
                if (IsDisposed) return;

                if (result.Success)
                {
                    ResultMessage = result.Message;
                    DialogResult = DialogResult.OK;
                    return;
                }
                _lblError.Text = result.Message;
            }
            catch (Exception)
            {
                if (!IsDisposed) _lblError.Text = "An unexpected error occurred. Please try again.";
            }
            finally
            {
                if (!IsDisposed)
                {
                    UseWaitCursor = false;
                    _btnSave.Enabled = true;
                }
            }
        }
    }
}