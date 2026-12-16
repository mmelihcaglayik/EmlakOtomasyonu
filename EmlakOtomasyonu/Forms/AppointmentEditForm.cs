using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using EmlakOtomasyonu.Business;
using EmlakOtomasyonu.Entities;

namespace EmlakOtomasyonu.Forms
{
    /// <summary>
    /// Müşteri-ilan gösterim randevusu ekleme ve düzenleme formu.
    /// </summary>
    public class AppointmentEditForm : XtraForm
    {
        private readonly AppointmentService _appointmentService;
        private readonly PropertyService _propertyService;
        private readonly CustomerService _customerService;
        private readonly Appointment? _existingAppointment;

        private LookUpEdit _lkpProperty = null!;
        private LookUpEdit _lkpCustomer = null!;
        private DateEdit _dtAppointmentDate = null!;
        private ComboBoxEdit _cmbStatus = null!;
        private MemoEdit _memoNotes = null!;
        private SimpleButton _btnSave = null!;
        private SimpleButton _btnCancel = null!;

        public AppointmentEditForm(
            AppointmentService appointmentService,
            PropertyService propertyService,
            CustomerService customerService,
            Appointment? existingAppointment = null)
        {
            _appointmentService = appointmentService;
            _propertyService = propertyService;
            _customerService = customerService;
            _existingAppointment = existingAppointment;

            InitializeForm();
            LoadLookupData();
            BindExistingData();
        }

        private void InitializeForm()
        {
            Text = _existingAppointment == null ? "Yeni Randevu Oluştur" : "Randevu Bilgilerini Düzenle";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(580, 420);
            Padding = new Padding(16);

            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 6,
                Padding = new Padding(4)
            };
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            for (int i = 0; i < 4; i++)
            {
                mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            }
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Notlar
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));  // Butonlar

            _lkpProperty = new LookUpEdit { Dock = DockStyle.Fill };
            _lkpProperty.Properties.NullText = "Gayrimenkul ilanı seçiniz...";
            _lkpProperty.Properties.ShowHeader = true;
            _lkpProperty.Properties.BestFitMode = BestFitMode.BestFitResizePopup;
            _lkpProperty.Properties.SearchMode = SearchMode.AutoFilter;

            _lkpCustomer = new LookUpEdit { Dock = DockStyle.Fill };
            _lkpCustomer.Properties.NullText = "Müşteri seçiniz...";
            _lkpCustomer.Properties.ShowHeader = true;
            _lkpCustomer.Properties.BestFitMode = BestFitMode.BestFitResizePopup;
            _lkpCustomer.Properties.SearchMode = SearchMode.AutoFilter;

            _dtAppointmentDate = new DateEdit { Dock = DockStyle.Fill };
            _dtAppointmentDate.Properties.CalendarTimeEditing = DefaultBoolean.True;
            _dtAppointmentDate.Properties.DisplayFormat.FormatType = FormatType.DateTime;
            _dtAppointmentDate.Properties.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
            _dtAppointmentDate.Properties.EditFormat.FormatType = FormatType.DateTime;
            _dtAppointmentDate.Properties.EditFormat.FormatString = "dd.MM.yyyy HH:mm";
            _dtAppointmentDate.Properties.EditMask = "dd.MM.yyyy HH:mm";
            _dtAppointmentDate.DateTime = DateTime.Today.AddDays(1).AddHours(11);

            _cmbStatus = new ComboBoxEdit { Dock = DockStyle.Fill };
            _cmbStatus.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;

            _memoNotes = new MemoEdit
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 4, 0, 8)
            };
            _memoNotes.Properties.MaxLength = 1000;
            _memoNotes.Properties.ScrollBars = ScrollBars.Vertical;
            _memoNotes.Properties.NullValuePrompt = "Görüşme gündemi, müşteri talepleri veya özel notlar...";

            AddRow(mainLayout, 0, "Gayrimenkul *", _lkpProperty);
            AddRow(mainLayout, 1, "Müşteri *", _lkpCustomer);
            AddRow(mainLayout, 2, "Tarih ve Saat *", _dtAppointmentDate);
            AddRow(mainLayout, 3, "Randevu Durumu *", _cmbStatus);
            AddRow(mainLayout, 4, "Notlar", _memoNotes);

            var buttonPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 8, 0, 0)
            };

            _btnCancel = new SimpleButton
            {
                Text = "Vazgeç",
                Width = 110,
                Height = 34,
                DialogResult = DialogResult.Cancel
            };

            _btnSave = new SimpleButton
            {
                Text = _existingAppointment == null ? "Randevuyu Kaydet" : "Değişiklikleri Kaydet",
                Width = 165,
                Height = 34
            };
            _btnSave.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _btnSave.Appearance.Options.UseFont = true;
            _btnSave.Click += BtnSave_Click;

            buttonPanel.Controls.Add(_btnCancel);
            buttonPanel.Controls.Add(_btnSave);

            mainLayout.Controls.Add(buttonPanel, 0, 5);
            mainLayout.SetColumnSpan(buttonPanel, 2);

            Controls.Add(mainLayout);

            AcceptButton = _btnSave;
            CancelButton = _btnCancel;
        }

        private void LoadLookupData()
        {
            UiHelpers.PopulateComboBox(_cmbStatus, Enum.GetValues<AppointmentStatus>()
                .Select(x => new LookupItem<AppointmentStatus>(x, x.ToTurkish())));

            var propertiesResult = _propertyService.GetAll();
            if (propertiesResult.IsSuccess && propertiesResult.Data != null)
            {
                var propertyItems = propertiesResult.Data
                    .Select(p => new
                    {
                        p.Id,
                        p.Title,
                        Location = $"{p.City}/{p.District}",
                        ListingTypeText = p.ListingType.ToTurkish(),
                        StatusText = p.Status.ToTurkish()
                    })
                    .ToList();

                _lkpProperty.Properties.DataSource = propertyItems;
                _lkpProperty.Properties.ValueMember = "Id";
                _lkpProperty.Properties.DisplayMember = "Title";
                _lkpProperty.Properties.Columns.Clear();
                _lkpProperty.Properties.Columns.Add(new LookUpColumnInfo("Title", "İlan Başlığı", 240));
                _lkpProperty.Properties.Columns.Add(new LookUpColumnInfo("Location", "Konum", 120));
                _lkpProperty.Properties.Columns.Add(new LookUpColumnInfo("ListingTypeText", "İlan Türü", 80));
                _lkpProperty.Properties.Columns.Add(new LookUpColumnInfo("StatusText", "Durum", 80));
            }

            var customersResult = _customerService.GetAll();
            if (customersResult.IsSuccess && customersResult.Data != null)
            {
                var customerItems = customersResult.Data
                    .Select(c => new
                    {
                        c.Id,
                        c.FullName,
                        CustomerTypeText = c.CustomerType.ToTurkish(),
                        c.Phone
                    })
                    .ToList();

                _lkpCustomer.Properties.DataSource = customerItems;
                _lkpCustomer.Properties.ValueMember = "Id";
                _lkpCustomer.Properties.DisplayMember = "FullName";
                _lkpCustomer.Properties.Columns.Clear();
                _lkpCustomer.Properties.Columns.Add(new LookUpColumnInfo("FullName", "Ad Soyad", 180));
                _lkpCustomer.Properties.Columns.Add(new LookUpColumnInfo("CustomerTypeText", "Tür", 80));
                _lkpCustomer.Properties.Columns.Add(new LookUpColumnInfo("Phone", "Telefon", 120));
            }
        }

        private void BindExistingData()
        {
            if (_existingAppointment == null)
            {
                return;
            }

            _lkpProperty.EditValue = _existingAppointment.PropertyId;
            _lkpCustomer.EditValue = _existingAppointment.CustomerId;
            _dtAppointmentDate.DateTime = _existingAppointment.AppointmentDate;
            UiHelpers.SelectComboValue(_cmbStatus, _existingAppointment.Status);
            _memoNotes.Text = _existingAppointment.Notes;
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            try
            {
                int propertyId = _lkpProperty.EditValue is int pId ? pId : 0;
                int customerId = _lkpCustomer.EditValue is int cId ? cId : 0;

                var appointment = new Appointment
                {
                    Id = _existingAppointment?.Id ?? 0,
                    PropertyId = propertyId,
                    CustomerId = customerId,
                    AppointmentDate = _dtAppointmentDate.DateTime,
                    Status = UiHelpers.GetSelectedValue<AppointmentStatus>(_cmbStatus),
                    Notes = _memoNotes.Text
                };

                var result = _existingAppointment == null
                    ? _appointmentService.Add(appointment)
                    : _appointmentService.Update(appointment);

                if (!result.IsSuccess)
                {
                    XtraMessageBox.Show(this, result.Message, "Doğrulama / Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                XtraMessageBox.Show(this, result.Message, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(this, $"İşlem sırasında bir hata oluştu:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void AddRow(TableLayoutPanel layout, int rowIndex, string labelText, Control editor)
        {
            var label = UiHelpers.CreateFieldLabel(labelText);
            editor.Margin = new Padding(0, 4, 0, 4);
            layout.Controls.Add(label, 0, rowIndex);
            layout.Controls.Add(editor, 1, rowIndex);
        }
    }
}
