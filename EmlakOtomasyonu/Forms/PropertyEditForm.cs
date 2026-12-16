using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using EmlakOtomasyonu.Business;
using EmlakOtomasyonu.Entities;
using EmlakOtomasyonu.Services;

namespace EmlakOtomasyonu.Forms
{
    /// <summary>
    /// Gayrimenkul ilanı ekleme ve düzenleme formu.
    /// </summary>
    public class PropertyEditForm : XtraForm
    {
        private readonly PropertyService _propertyService;
        private readonly CustomerService _customerService;
        private readonly AiAssistantService _aiAssistantService = new();
        private readonly Property? _existingProperty;

        private TextEdit _txtTitle = null!;
        private ComboBoxEdit _cmbPropertyType = null!;
        private ComboBoxEdit _cmbListingType = null!;
        private SpinEdit _spnPrice = null!;
        private SpinEdit _spnAreaSqm = null!;
        private TextEdit _txtRoomCount = null!;
        private TextEdit _txtCity = null!;
        private TextEdit _txtDistrict = null!;
        private TextEdit _txtAddress = null!;
        private ComboBoxEdit _cmbStatus = null!;
        private LookUpEdit _lkpOwner = null!;
        private MemoEdit _memoDescription = null!;
        private SimpleButton _btnGenerateAiDescription = null!;
        private LabelControl _lblAiStatus = null!;
        private SimpleButton _btnSave = null!;
        private SimpleButton _btnCancel = null!;

        public PropertyEditForm(
            PropertyService propertyService,
            CustomerService customerService,
            Property? existingProperty = null)
        {
            _propertyService = propertyService;
            _customerService = customerService;
            _existingProperty = existingProperty;

            InitializeForm();
            LoadLookupData();
            BindExistingData();
        }

        private void InitializeForm()
        {
            Text = _existingProperty == null ? "Yeni Gayrimenkul İlanı" : "Gayrimenkul İlanını Düzenle";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(660, 670);
            Padding = new Padding(16);

            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 13,
                Padding = new Padding(4)
            };
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            for (int i = 0; i < 11; i++)
            {
                mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            }
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Açıklama
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));  // Butonlar

            _txtTitle = CreateTextEdit("Örn. Kadıköy Moda'da Deniz Manzaralı 3+1 Daire", 200);
            _cmbPropertyType = CreateComboBox();
            _cmbListingType = CreateComboBox();

            _spnPrice = new SpinEdit { Dock = DockStyle.Fill };
            _spnPrice.Properties.MinValue = 0;
            _spnPrice.Properties.MaxValue = 1_000_000_000m;
            _spnPrice.Properties.IsFloatValue = false;
            _spnPrice.Properties.Increment = 50_000m;
            _spnPrice.Properties.DisplayFormat.FormatType = FormatType.Numeric;
            _spnPrice.Properties.DisplayFormat.FormatString = "N0";
            _spnPrice.Properties.EditFormat.FormatType = FormatType.Numeric;
            _spnPrice.Properties.EditFormat.FormatString = "N0";
            _spnPrice.Properties.EditMask = "N0";

            _spnAreaSqm = new SpinEdit { Dock = DockStyle.Fill };
            _spnAreaSqm.Properties.MinValue = 1;
            _spnAreaSqm.Properties.MaxValue = 1_000_000m;
            _spnAreaSqm.Properties.IsFloatValue = true;
            _spnAreaSqm.Properties.Increment = 5m;
            _spnAreaSqm.Properties.DisplayFormat.FormatType = FormatType.Numeric;
            _spnAreaSqm.Properties.DisplayFormat.FormatString = "N0";
            _spnAreaSqm.Properties.EditFormat.FormatType = FormatType.Numeric;
            _spnAreaSqm.Properties.EditFormat.FormatString = "N0";
            _spnAreaSqm.Value = 100;

            _txtRoomCount = CreateTextEdit("Örn. 3+1, 2+1, İmarlı", 30);
            _txtCity = CreateTextEdit("Örn. İstanbul", 80);
            _txtDistrict = CreateTextEdit("Örn. Kadıköy", 80);
            _txtAddress = CreateTextEdit("Mahalle, cadde, sokak ve bina no", 400);
            _cmbStatus = CreateComboBox();

            _lkpOwner = new LookUpEdit { Dock = DockStyle.Fill };
            _lkpOwner.Properties.NullText = "Mülk sahibi seçiniz (isteğe bağlı)";
            _lkpOwner.Properties.AllowNullInput = DefaultBoolean.True;
            _lkpOwner.Properties.ShowHeader = true;
            _lkpOwner.Properties.BestFitMode = BestFitMode.BestFitResizePopup;
            _lkpOwner.Properties.SearchMode = SearchMode.AutoFilter;
            _lkpOwner.Properties.Buttons.Add(new EditorButton(ButtonPredefines.Clear, "Seçimi Temizle"));
            _lkpOwner.ButtonClick += (_, e) =>
            {
                if (e.Button.Kind == ButtonPredefines.Clear)
                {
                    _lkpOwner.EditValue = null;
                }
            };

            _memoDescription = new MemoEdit
            {
                Dock = DockStyle.Fill
            };
            _memoDescription.Properties.MaxLength = 2000;
            _memoDescription.Properties.ScrollBars = ScrollBars.Vertical;
            _memoDescription.Properties.NullValuePrompt = "İlan detayları, cephe, ulaşım ve öne çıkan özellikler...";

            _btnGenerateAiDescription = new SimpleButton
            {
                Text = "AI ile Açıklama Üret",
                Width = 175,
                Height = 30,
                Dock = DockStyle.Left
            };
            _btnGenerateAiDescription.Appearance.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _btnGenerateAiDescription.Appearance.Options.UseFont = true;
            _btnGenerateAiDescription.Click += BtnGenerateAiDescription_Click;

            _lblAiStatus = new LabelControl
            {
                Text = string.Empty,
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                Padding = new Padding(10, 0, 0, 0),
                Appearance =
                {
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
                    ForeColor = Color.DimGray,
                    TextOptions = { VAlignment = VertAlignment.Center }
                }
            };

            var aiBarPanel = new PanelControl
            {
                Dock = DockStyle.Top,
                Height = 36,
                BorderStyle = BorderStyles.NoBorder,
                Padding = new Padding(0, 2, 0, 4)
            };
            aiBarPanel.Controls.Add(_lblAiStatus);
            aiBarPanel.Controls.Add(_btnGenerateAiDescription);

            var descriptionContainer = new PanelControl
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyles.NoBorder,
                Margin = new Padding(0, 4, 0, 8)
            };
            descriptionContainer.Controls.Add(_memoDescription);
            descriptionContainer.Controls.Add(aiBarPanel);

            AddRow(mainLayout, 0, "İlan Başlığı *", _txtTitle);
            AddRow(mainLayout, 1, "Emlak Türü *", _cmbPropertyType);
            AddRow(mainLayout, 2, "İlan Türü *", _cmbListingType);
            AddRow(mainLayout, 3, "Fiyat (₺) *", _spnPrice);
            AddRow(mainLayout, 4, "Metrekare (m²) *", _spnAreaSqm);
            AddRow(mainLayout, 5, "Oda Sayısı", _txtRoomCount);
            AddRow(mainLayout, 6, "Şehir *", _txtCity);
            AddRow(mainLayout, 7, "İlçe *", _txtDistrict);
            AddRow(mainLayout, 8, "Açık Adres", _txtAddress);
            AddRow(mainLayout, 9, "İlan Durumu *", _cmbStatus);
            AddRow(mainLayout, 10, "Mülk Sahibi", _lkpOwner);
            AddRow(mainLayout, 11, "Açıklama", descriptionContainer);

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
                Text = _existingProperty == null ? "İlanı Kaydet" : "Değişiklikleri Kaydet",
                Width = 180,
                Height = 34
            };
            _btnSave.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _btnSave.Appearance.Options.UseFont = true;
            _btnSave.Click += BtnSave_Click;

            buttonPanel.Controls.Add(_btnCancel);
            buttonPanel.Controls.Add(_btnSave);

            mainLayout.Controls.Add(buttonPanel, 0, 12);
            mainLayout.SetColumnSpan(buttonPanel, 2);

            Controls.Add(mainLayout);

            AcceptButton = _btnSave;
            CancelButton = _btnCancel;
        }

        private void LoadLookupData()
        {
            UiHelpers.PopulateComboBox(_cmbPropertyType, Enum.GetValues<PropertyType>()
                .Select(x => new LookupItem<PropertyType>(x, x.ToTurkish())));

            UiHelpers.PopulateComboBox(_cmbListingType, Enum.GetValues<ListingType>()
                .Select(x => new LookupItem<ListingType>(x, x.ToTurkish())));

            UiHelpers.PopulateComboBox(_cmbStatus, Enum.GetValues<PropertyStatus>()
                .Select(x => new LookupItem<PropertyStatus>(x, x.ToTurkish())));

            var customersResult = _customerService.GetAll();
            if (customersResult.IsSuccess && customersResult.Data != null)
            {
                var ownerItems = customersResult.Data
                    .Select(c => new
                    {
                        c.Id,
                        c.FullName,
                        CustomerTypeText = c.CustomerType.ToTurkish(),
                        c.Phone
                    })
                    .ToList();

                _lkpOwner.Properties.DataSource = ownerItems;
                _lkpOwner.Properties.ValueMember = "Id";
                _lkpOwner.Properties.DisplayMember = "FullName";
                _lkpOwner.Properties.Columns.Clear();
                _lkpOwner.Properties.Columns.Add(new LookUpColumnInfo("FullName", "Ad Soyad"));
                _lkpOwner.Properties.Columns.Add(new LookUpColumnInfo("CustomerTypeText", "Tür"));
                _lkpOwner.Properties.Columns.Add(new LookUpColumnInfo("Phone", "Telefon"));
            }
        }

        private void BindExistingData()
        {
            if (_existingProperty == null)
            {
                return;
            }

            _txtTitle.Text = _existingProperty.Title;
            UiHelpers.SelectComboValue(_cmbPropertyType, _existingProperty.PropertyType);
            UiHelpers.SelectComboValue(_cmbListingType, _existingProperty.ListingType);
            _spnPrice.Value = _existingProperty.Price;
            _spnAreaSqm.Value = Convert.ToDecimal(_existingProperty.AreaSqm);
            _txtRoomCount.Text = _existingProperty.RoomCount;
            _txtCity.Text = _existingProperty.City;
            _txtDistrict.Text = _existingProperty.District;
            _txtAddress.Text = _existingProperty.Address;
            UiHelpers.SelectComboValue(_cmbStatus, _existingProperty.Status);
            _lkpOwner.EditValue = _existingProperty.OwnerId;
            _memoDescription.Text = _existingProperty.Description;
        }

        private async void BtnGenerateAiDescription_Click(object? sender, EventArgs e)
        {
            _btnGenerateAiDescription.Enabled = false;
            _btnGenerateAiDescription.Text = "Üretiliyor...";
            _lblAiStatus.Text = "Açıklama hazırlanıyor...";
            Cursor = Cursors.WaitCursor;

            try
            {
                var snapshot = new Property
                {
                    Title = _txtTitle.Text?.Trim() ?? string.Empty,
                    PropertyType = UiHelpers.GetSelectedValue<PropertyType>(_cmbPropertyType),
                    ListingType = UiHelpers.GetSelectedValue<ListingType>(_cmbListingType),
                    Price = _spnPrice.Value >= 0 ? _spnPrice.Value : 0,
                    AreaSqm = _spnAreaSqm.Value > 0 ? Convert.ToDouble(_spnAreaSqm.Value) : 1,
                    RoomCount = _txtRoomCount.Text?.Trim() ?? string.Empty,
                    City = _txtCity.Text?.Trim() ?? string.Empty,
                    District = _txtDistrict.Text?.Trim() ?? string.Empty,
                    Address = _txtAddress.Text?.Trim() ?? string.Empty,
                    Status = UiHelpers.GetSelectedValue<PropertyStatus>(_cmbStatus)
                };

                var result = await _aiAssistantService.GeneratePropertyDescriptionAsync(snapshot);

                if (IsDisposed)
                {
                    return;
                }

                if (!result.IsSuccess)
                {
                    _lblAiStatus.Text = string.Empty;
                    XtraMessageBox.Show(this, result.InfoMessage, "AI Açıklama Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _memoDescription.Text = result.Description;
                _lblAiStatus.Text = $"Kaynak: {result.SourceLabel}";

                if (result.UsedFallback)
                {
                    XtraMessageBox.Show(
                        this,
                        $"{result.InfoMessage}\n\nAçıklama başarıyla oluşturuldu ve alana aktarıldı.",
                        "Yerel Akıllı Asistan",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    _lblAiStatus.Text = string.Empty;
                    XtraMessageBox.Show(
                        this,
                        $"AI açıklama üretimi sırasında bir hata oluştu:\n{ex.Message}",
                        "Hata",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
            finally
            {
                if (!IsDisposed)
                {
                    _btnGenerateAiDescription.Enabled = true;
                    _btnGenerateAiDescription.Text = "AI ile Açıklama Üret";
                    Cursor = Cursors.Default;
                }
            }
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            try
            {
                var property = new Property
                {
                    Id = _existingProperty?.Id ?? 0,
                    Title = _txtTitle.Text,
                    PropertyType = UiHelpers.GetSelectedValue<PropertyType>(_cmbPropertyType),
                    ListingType = UiHelpers.GetSelectedValue<ListingType>(_cmbListingType),
                    Price = _spnPrice.Value,
                    AreaSqm = Convert.ToDouble(_spnAreaSqm.Value),
                    RoomCount = _txtRoomCount.Text,
                    City = _txtCity.Text,
                    District = _txtDistrict.Text,
                    Address = _txtAddress.Text,
                    Status = UiHelpers.GetSelectedValue<PropertyStatus>(_cmbStatus),
                    OwnerId = _lkpOwner.EditValue is int ownerId ? ownerId : null,
                    Description = _memoDescription.Text
                };

                var result = _existingProperty == null
                    ? _propertyService.Add(property)
                    : _propertyService.Update(property);

                if (!result.IsSuccess)
                {
                    XtraMessageBox.Show(this, result.Message, "Doğrulama / Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                XtraMessageBox.Show(this, result.Message, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (ArgumentOutOfRangeException ex)
            {
                XtraMessageBox.Show(this, ex.Message, "Geçersiz Değer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(this, $"İşlem sırasında bir hata oluştu:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static TextEdit CreateTextEdit(string placeholder, int maxLength)
        {
            var edit = new TextEdit { Dock = DockStyle.Fill };
            edit.Properties.NullValuePrompt = placeholder;
            edit.Properties.MaxLength = maxLength;
            return edit;
        }

        private static ComboBoxEdit CreateComboBox()
        {
            var combo = new ComboBoxEdit { Dock = DockStyle.Fill };
            combo.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            return combo;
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
