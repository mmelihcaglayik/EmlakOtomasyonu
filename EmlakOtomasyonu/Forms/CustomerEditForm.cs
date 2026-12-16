using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using EmlakOtomasyonu.Business;
using EmlakOtomasyonu.Entities;

namespace EmlakOtomasyonu.Forms
{
    /// <summary>
    /// Müşteri ekleme ve düzenleme formu.
    /// </summary>
    public class CustomerEditForm : XtraForm
    {
        private readonly CustomerService _customerService;
        private readonly Customer? _existingCustomer;

        private TextEdit _txtFullName = null!;
        private TextEdit _txtPhone = null!;
        private TextEdit _txtEmail = null!;
        private ComboBoxEdit _cmbCustomerType = null!;
        private MemoEdit _memoNotes = null!;
        private SimpleButton _btnSave = null!;
        private SimpleButton _btnCancel = null!;

        public CustomerEditForm(CustomerService customerService, Customer? existingCustomer = null)
        {
            _customerService = customerService;
            _existingCustomer = existingCustomer;

            InitializeForm();
            LoadLookupData();
            BindExistingData();
        }

        private void InitializeForm()
        {
            Text = _existingCustomer == null ? "Yeni Müşteri Ekle" : "Müşteri Bilgilerini Düzenle";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(540, 410);
            Padding = new Padding(16);

            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 6,
                Padding = new Padding(4)
            };
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            for (int i = 0; i < 4; i++)
            {
                mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            }
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Notlar
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));  // Butonlar

            _txtFullName = new TextEdit { Dock = DockStyle.Fill };
            _txtFullName.Properties.MaxLength = 150;
            _txtFullName.Properties.NullValuePrompt = "Örn. Ahmet Yılmaz";

            _txtPhone = new TextEdit { Dock = DockStyle.Fill };
            _txtPhone.Properties.MaxLength = 30;
            _txtPhone.Properties.NullValuePrompt = "Örn. 0532 123 45 67";

            _txtEmail = new TextEdit { Dock = DockStyle.Fill };
            _txtEmail.Properties.MaxLength = 150;
            _txtEmail.Properties.NullValuePrompt = "Örn. ad.soyad@example.com (isteğe bağlı)";

            _cmbCustomerType = new ComboBoxEdit { Dock = DockStyle.Fill };
            _cmbCustomerType.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;

            _memoNotes = new MemoEdit
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 4, 0, 8)
            };
            _memoNotes.Properties.MaxLength = 1000;
            _memoNotes.Properties.ScrollBars = ScrollBars.Vertical;
            _memoNotes.Properties.NullValuePrompt = "Müşteri bütçesi, tercih edilen bölgeler, iletişim notları...";

            AddRow(mainLayout, 0, "Ad Soyad *", _txtFullName);
            AddRow(mainLayout, 1, "Telefon *", _txtPhone);
            AddRow(mainLayout, 2, "E-posta", _txtEmail);
            AddRow(mainLayout, 3, "Müşteri Türü *", _cmbCustomerType);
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
                Text = _existingCustomer == null ? "Müşteriyi Kaydet" : "Değişiklikleri Kaydet",
                Width = 160,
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
            UiHelpers.PopulateComboBox(_cmbCustomerType, Enum.GetValues<CustomerType>()
                .Select(x => new LookupItem<CustomerType>(x, x.ToTurkish())));
        }

        private void BindExistingData()
        {
            if (_existingCustomer == null)
            {
                return;
            }

            _txtFullName.Text = _existingCustomer.FullName;
            _txtPhone.Text = _existingCustomer.Phone;
            _txtEmail.Text = _existingCustomer.Email;
            UiHelpers.SelectComboValue(_cmbCustomerType, _existingCustomer.CustomerType);
            _memoNotes.Text = _existingCustomer.Notes;
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            try
            {
                var customer = new Customer
                {
                    Id = _existingCustomer?.Id ?? 0,
                    FullName = _txtFullName.Text,
                    Phone = _txtPhone.Text,
                    Email = _txtEmail.Text,
                    CustomerType = UiHelpers.GetSelectedValue<CustomerType>(_cmbCustomerType),
                    Notes = _memoNotes.Text
                };

                var result = _existingCustomer == null
                    ? _customerService.Add(customer)
                    : _customerService.Update(customer);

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
