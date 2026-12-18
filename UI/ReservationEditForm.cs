using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.UI.Theme;

namespace VictoryHotelManagementSystem.UI
{
    /// <summary>Dialog used to create a new reservation or edit an existing one.</summary>
    public class ReservationEditForm : Form
    {
        private sealed class Item<T>
        {
            public T Value { get; }
            private readonly string _text;
            public Item(T value, string text) { Value = value; _text = text; }
            public override string ToString() => _text;
        }

        private readonly ReservationService _service;
        private readonly Reservation? _existing;

        private readonly ComboBox _cmbGuest = new();
        private readonly DateTimePicker _dtIn = new();
        private readonly DateTimePicker _dtOut = new();
        private readonly ComboBox _cmbRoom = new();
        private readonly Label _lblSummary = new();
        private readonly ComboBox _cmbStatus = new();
        private readonly TextBox _txtNotes = new();
        private readonly Label _lblError = new();
        private readonly Button _btnSave = new();
        private readonly Button _btnCancel = new();

        private int _roomLoadId;

        /// <summary>Message to show after the dialog closes with OK.</summary>
        public string ResultMessage { get; private set; } = "";

        public ReservationEditForm(ReservationService service, Reservation? existing)
        {
            _service = service;
            _existing = existing;
            BuildUi();
            Shown += async (s, e) => await InitialLoadAsync();
        }

        // ------------------------------------------------------------------ UI
        private void BuildUi()
        {
            Text = _existing == null ? "New Reservation" : $"Edit Reservation #{_existing.ReservationId}";
            ClientSize = new Size(480, 556);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);

            Controls.Add(new Label
            {
                Text = _existing == null ? "Create a reservation" : "Edit reservation",
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = AppColors.Navy,
                AutoSize = true,
                Location = new Point(24, 18)
            });

            AddLabel("Guest * (type to search)", 24, 62);
            _cmbGuest.Location = new Point(24, 86);
            _cmbGuest.Width = 432;
            _cmbGuest.DropDownStyle = ComboBoxStyle.DropDown;
            _cmbGuest.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            _cmbGuest.AutoCompleteSource = AutoCompleteSource.ListItems;
            Controls.Add(_cmbGuest);

            AddLabel("Check-in *", 24, 130);
            AddLabel("Check-out *", 248, 130);

            DateTime today = DateTime.Today;
            DateTime minIn = _existing != null && _existing.CheckIn.Date < today ? _existing.CheckIn.Date : today;

            foreach (var dt in new[] { _dtIn, _dtOut })
            {
                dt.Format = DateTimePickerFormat.Custom;
                dt.CustomFormat = "yyyy-MM-dd";
                dt.Width = 208;
            }
            _dtIn.Location = new Point(24, 154);
            _dtOut.Location = new Point(248, 154);
            _dtIn.MinDate = minIn;
            _dtIn.Value = _existing?.CheckIn.Date ?? today;
            _dtOut.Value = _existing?.CheckOut.Date ?? today.AddDays(1);
            Controls.Add(_dtIn);
            Controls.Add(_dtOut);

            AddLabel("Room * (only available rooms are listed)", 24, 200);
            _cmbRoom.Location = new Point(24, 224);
            _cmbRoom.Width = 432;
            _cmbRoom.DropDownStyle = ComboBoxStyle.DropDownList;
            Controls.Add(_cmbRoom);

            _lblSummary.Location = new Point(24, 262);
            _lblSummary.Size = new Size(432, 24);
            _lblSummary.ForeColor = AppColors.Navy;
            _lblSummary.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            Controls.Add(_lblSummary);

            AddLabel("Status *", 24, 296);
            _cmbStatus.Location = new Point(24, 320);
            _cmbStatus.Width = 432;
            _cmbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbStatus.Items.AddRange(ReservationStatuses.Editable);
            _cmbStatus.SelectedItem = _existing?.Status ?? "Confirmed";
            if (_cmbStatus.SelectedIndex < 0) _cmbStatus.SelectedIndex = 1;
            Controls.Add(_cmbStatus);

            AddLabel("Notes (optional)", 24, 364);
            _txtNotes.Location = new Point(24, 388);
            _txtNotes.Size = new Size(432, 60);
            _txtNotes.Multiline = true;
            _txtNotes.MaxLength = 300;
            _txtNotes.Text = _existing?.Notes ?? "";
            Controls.Add(_txtNotes);

            _lblError.ForeColor = AppColors.Danger;
            _lblError.Location = new Point(24, 458);
            _lblError.Size = new Size(432, 36);
            Controls.Add(_lblError);

            _btnSave.Text = "SAVE";
            _btnSave.Location = new Point(24, 500);
            _btnSave.Size = new Size(210, 42);
            StyleButton(_btnSave, AppColors.Gold, AppColors.Navy);
            _btnSave.Click += async (s, e) => await SaveAsync();
            Controls.Add(_btnSave);

            _btnCancel.Text = "CANCEL";
            _btnCancel.Location = new Point(246, 500);
            _btnCancel.Size = new Size(210, 42);
            StyleButton(_btnCancel, AppColors.LightGray, AppColors.Navy);
            _btnCancel.DialogResult = DialogResult.Cancel;
            Controls.Add(_btnCancel);

            AcceptButton = _btnSave;
            CancelButton = _btnCancel;

            // Attach the handlers AFTER the initial values are set
            _dtIn.ValueChanged += async (s, e) =>
            {
                if (_dtOut.Value.Date <= _dtIn.Value.Date)
                    _dtOut.Value = _dtIn.Value.Date.AddDays(1);
                await RefreshRoomsAsync();
            };
            _dtOut.ValueChanged += async (s, e) => await RefreshRoomsAsync();
            _cmbRoom.SelectedIndexChanged += (s, e) => UpdateSummary();
        }

        private static void StyleButton(Button b, Color back, Color fore)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = back;
            b.ForeColor = fore;
            b.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
        }

        private void AddLabel(string text, int x, int y)
        {
            Controls.Add(new Label { Text = text, ForeColor = AppColors.Text, AutoSize = true, Location = new Point(x, y) });
        }

        // ------------------------------------------------------------------ data
        private async Task InitialLoadAsync()
        {
            try
            {
                List<Guest> guests = await Task.Run(() => _service.GetGuests());
                if (IsDisposed) return;

                _cmbGuest.BeginUpdate();
                foreach (Guest g in guests)
                    _cmbGuest.Items.Add(new Item<Guest>(g, $"{g.FullName}  ({g.Phone})"));
                _cmbGuest.EndUpdate();

                if (_existing != null)
                {
                    for (int i = 0; i < _cmbGuest.Items.Count; i++)
                    {
                        if (_cmbGuest.Items[i] is Item<Guest> it && it.Value.GuestId == _existing.GuestId)
                        {
                            _cmbGuest.SelectedIndex = i;
                            break;
                        }
                    }
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                if (!IsDisposed) _lblError.Text = ex.Message;
                return;
            }
            catch (Exception)
            {
                if (!IsDisposed) _lblError.Text = "Could not load guests. Please check the database connection.";
                return;
            }

            await RefreshRoomsAsync();
        }

        private async Task RefreshRoomsAsync()
        {
            int id = ++_roomLoadId;                    // ignore results of older requests
            DateTime ci = _dtIn.Value.Date;
            DateTime co = _dtOut.Value.Date;

            if (co <= ci)
            {
                _cmbRoom.Items.Clear();
                _lblSummary.Text = "Check-out must be later than check-in.";
                return;
            }

            int exclude = _existing?.ReservationId ?? 0;
            int? keepRoomId = (_cmbRoom.SelectedItem as Item<Room>)?.Value.RoomId ?? _existing?.RoomId;

            try
            {
                List<Room> rooms = await Task.Run(() => _service.GetAvailableRooms(ci, co, exclude));
                if (IsDisposed || id != _roomLoadId) return;

                _cmbRoom.BeginUpdate();
                _cmbRoom.Items.Clear();
                foreach (Room r in rooms)
                    _cmbRoom.Items.Add(new Item<Room>(r, $"Room {r.RoomNumber}  -  {r.RoomType}  -  {r.Price:N2} ETB / night"));

                for (int i = 0; i < _cmbRoom.Items.Count; i++)
                {
                    if (_cmbRoom.Items[i] is Item<Room> it && it.Value.RoomId == keepRoomId)
                    {
                        _cmbRoom.SelectedIndex = i;
                        break;
                    }
                }
                _cmbRoom.EndUpdate();

                UpdateSummary();
            }
            catch (UnauthorizedAccessException ex)
            {
                if (!IsDisposed) _lblError.Text = ex.Message;
            }
            catch (Exception)
            {
                if (!IsDisposed) _lblError.Text = "Could not load rooms. Please check the database connection.";
            }
        }

        private void UpdateSummary()
        {
            int nights = (_dtOut.Value.Date - _dtIn.Value.Date).Days;

            if (_cmbRoom.Items.Count == 0)
            {
                _lblSummary.Text = "No rooms are available for these dates.";
                return;
            }

            if (_cmbRoom.SelectedItem is not Item<Room> item)
            {
                _lblSummary.Text = $"{nights} night(s)   |   Please choose a room.";
                return;
            }

            // an existing reservation keeps its locked price if the room is not changed
            decimal rate = _existing != null && item.Value.RoomId == _existing.RoomId
                ? _existing.Rate
                : item.Value.Price;

            _lblSummary.Text = $"{nights} night(s)   |   {rate:N2} ETB / night   |   Estimated total: {rate * nights:N2} ETB";
        }

        // ------------------------------------------------------------------ save
        private async Task SaveAsync()
        {
            _lblError.Text = "";

            int guestIndex = _cmbGuest.FindStringExact(_cmbGuest.Text);
            if (guestIndex < 0 || _cmbGuest.Items[guestIndex] is not Item<Guest> guestItem)
            {
                _lblError.Text = "Please choose a guest from the list.";
                return;
            }

            if (_cmbRoom.SelectedItem is not Item<Room> roomItem)
            {
                _lblError.Text = "Please choose an available room.";
                return;
            }

            var res = new Reservation
            {
                ReservationId = _existing?.ReservationId ?? 0,
                GuestId = guestItem.Value.GuestId,
                RoomId = roomItem.Value.RoomId,
                CheckIn = _dtIn.Value.Date,
                CheckOut = _dtOut.Value.Date,
                Status = _cmbStatus.SelectedItem as string ?? "",
                Notes = _txtNotes.Text
            };

            _btnSave.Enabled = false;
            try
            {
                OperationResult result = await Task.Run(() =>
                    _existing == null ? _service.Create(res) : _service.Update(res));
                if (IsDisposed) return;

                if (result.Success)
                {
                    ResultMessage = result.Message;
                    DialogResult = DialogResult.OK;
                    return;
                }

                _lblError.Text = result.Message;
                await RefreshRoomsAsync();   // availability may have changed
            }
            catch (Exception)
            {
                if (!IsDisposed) _lblError.Text = "An unexpected error occurred. Please try again.";
            }
            finally
            {
                if (!IsDisposed) _btnSave.Enabled = true;
            }
        }
    }
}