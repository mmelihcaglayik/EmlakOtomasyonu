using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using EmlakOtomasyonu.Business;
using EmlakOtomasyonu.Entities;
using EmlakOtomasyonu.Forms;
using EmlakOtomasyonu.Services;

namespace EmlakOtomasyonu
{
    public partial class Form1 : XtraForm
    {
        private readonly PropertyService _propertyService = new();
        private readonly CustomerService _customerService = new();
        private readonly AppointmentService _appointmentService = new();
        private readonly AiAssistantService _aiAssistantService = new();

        // Navigasyon ve Üst Başlık
        private AccordionControl _navMenu = null!;
        private NavigationFrame _navigationFrame = null!;
        private NavigationPage _pageDashboard = null!;
        private NavigationPage _pageProperties = null!;
        private NavigationPage _pageCustomers = null!;
        private NavigationPage _pageAppointments = null!;
        private NavigationPage _pageAiAssistant = null!;
        private LabelControl _lblHeaderTitle = null!;
        private LabelControl _lblHeaderSubtitle = null!;

        // Dashboard kontrolleri
        private LabelControl _lblTotalPropertiesValue = null!;
        private LabelControl _lblTotalPropertiesSub = null!;
        private LabelControl _lblActivePropertiesValue = null!;
        private LabelControl _lblActivePropertiesSub = null!;
        private LabelControl _lblTotalCustomersValue = null!;
        private LabelControl _lblTotalCustomersSub = null!;
        private LabelControl _lblUpcomingAppointmentsValue = null!;
        private LabelControl _lblUpcomingAppointmentsSub = null!;
        private GridControl _gcRecentProperties = null!;
        private GridView _gvRecentProperties = null!;

        // İlan Yönetimi kontrolleri
        private TextEdit _txtPropertySearch = null!;
        private ComboBoxEdit _cmbPropertyCityFilter = null!;
        private ComboBoxEdit _cmbPropertyListingFilter = null!;
        private ComboBoxEdit _cmbPropertyStatusFilter = null!;
        private GridControl _gcProperties = null!;
        private GridView _gvProperties = null!;

        // Müşteri Yönetimi kontrolleri
        private TextEdit _txtCustomerSearch = null!;
        private ComboBoxEdit _cmbCustomerTypeFilter = null!;
        private GridControl _gcCustomers = null!;
        private GridView _gvCustomers = null!;

        // Randevu Yönetimi kontrolleri
        private TextEdit _txtAppointmentSearch = null!;
        private ComboBoxEdit _cmbAppointmentStatusFilter = null!;
        private DateEdit _dtAppointmentStart = null!;
        private DateEdit _dtAppointmentEnd = null!;
        private GridControl _gcAppointments = null!;
        private GridView _gvAppointments = null!;

        // Yapay Zeka Asistanı kontrolleri
        private MemoEdit _memoAiQuery = null!;
        private SimpleButton _btnGetAiRecommendations = null!;
        private LabelControl _lblAiSourceBadge = null!;
        private MemoEdit _memoAiSummary = null!;
        private GridControl _gcAiRecommendations = null!;
        private GridView _gvAiRecommendations = null!;

        public Form1()
        {
            InitializeComponent();
            BuildUserInterface();
            Load += (_, _) => RefreshAllData();
        }

        private void BuildUserInterface()
        {
            Text = "Emlak Otomasyonu — Portföy, Müşteri ve Randevu Yönetimi";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1120, 680);
            ClientSize = new Size(1320, 780);

            // Sol Navigasyon Menüsü
            var leftSidebar = new PanelControl
            {
                Dock = DockStyle.Left,
                Width = 230,
                BorderStyle = BorderStyles.NoBorder,
                Padding = new Padding(0)
            };

            var brandPanel = new PanelControl
            {
                Dock = DockStyle.Top,
                Height = 76,
                BorderStyle = BorderStyles.NoBorder,
                Padding = new Padding(16, 14, 12, 10)
            };

            var lblBrand = new LabelControl
            {
                Text = "EMLAK OTOMASYONU",
                Dock = DockStyle.Top,
                Height = 26,
                AutoSizeMode = LabelAutoSizeMode.None,
                Appearance =
                {
                    Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                    ForeColor = Color.FromArgb(30, 82, 160)
                }
            };

            var lblBrandSub = new LabelControl
            {
                Text = "Gayrimenkul Yönetim Sistemi",
                Dock = DockStyle.Top,
                Height = 20,
                AutoSizeMode = LabelAutoSizeMode.None,
                Appearance =
                {
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                    ForeColor = Color.Gray
                }
            };

            brandPanel.Controls.Add(lblBrandSub);
            brandPanel.Controls.Add(lblBrand);

            _navMenu = new AccordionControl
            {
                Dock = DockStyle.Fill,
                ViewType = AccordionControlViewType.HamburgerMenu,
                OptionsHamburgerMenu = { DisplayMode = AccordionControlDisplayMode.Inline },
                AllowItemSelection = true,
                ScrollBarMode = ScrollBarMode.Auto
            };
            _navMenu.Appearance.Item.Normal.Font = new Font("Segoe UI", 10f, FontStyle.Regular);
            _navMenu.Appearance.Item.Normal.Options.UseFont = true;
            _navMenu.Appearance.Item.Pressed.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            _navMenu.Appearance.Item.Pressed.Options.UseFont = true;
            _navMenu.Appearance.Group.Normal.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _navMenu.Appearance.Group.Normal.Options.UseFont = true;

            var navGroup = new AccordionControlElement(ElementStyle.Group)
            {
                Text = "YÖNETİM MODÜLLERİ",
                Expanded = true
            };

            var navDashboard = CreateNavItem("Özet (Dashboard)", "dashboard");
            var navProperties = CreateNavItem("İlan Yönetimi", "properties");
            var navCustomers = CreateNavItem("Müşteri Yönetimi", "customers");
            var navAppointments = CreateNavItem("Randevu Yönetimi", "appointments");
            var navAiAssistant = CreateNavItem("Yapay Zeka Asistanı", "ai");

            navGroup.Elements.AddRange(new[] { navDashboard, navProperties, navCustomers, navAppointments, navAiAssistant });
            _navMenu.Elements.Add(navGroup);
            _navMenu.ElementClick += NavMenu_ElementClick;

            leftSidebar.Controls.Add(_navMenu);
            leftSidebar.Controls.Add(brandPanel);

            // Sağ Ana İçerik Alanı
            var rightContainer = new PanelControl
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyles.NoBorder,
                Padding = new Padding(16, 12, 16, 16)
            };

            // Üst Başlık Çubuğu
            var headerPanel = new PanelControl
            {
                Dock = DockStyle.Top,
                Height = 64,
                BorderStyle = BorderStyles.NoBorder,
                Padding = new Padding(4, 4, 4, 10)
            };

            var headerTextPanel = new PanelControl
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyles.NoBorder
            };

            _lblHeaderTitle = new LabelControl
            {
                Text = "Özet (Dashboard)",
                Dock = DockStyle.Top,
                Height = 28,
                AutoSizeMode = LabelAutoSizeMode.None,
                Appearance =
                {
                    Font = new Font("Segoe UI", 15f, FontStyle.Bold)
                }
            };

            _lblHeaderSubtitle = new LabelControl
            {
                Text = "Portföy, müşteri ve randevu durumunuza genel bakış",
                Dock = DockStyle.Top,
                Height = 20,
                AutoSizeMode = LabelAutoSizeMode.None,
                Appearance =
                {
                    Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                    ForeColor = Color.DimGray
                }
            };

            headerTextPanel.Controls.Add(_lblHeaderSubtitle);
            headerTextPanel.Controls.Add(_lblHeaderTitle);

            var btnRefreshAll = new SimpleButton
            {
                Text = "Yenile",
                Dock = DockStyle.Right,
                Width = 96,
                Height = 34
            };
            btnRefreshAll.Click += (_, _) => RefreshAllData();

            var btnRefreshWrapper = new PanelControl
            {
                Dock = DockStyle.Right,
                Width = 104,
                BorderStyle = BorderStyles.NoBorder,
                Padding = new Padding(4, 8, 0, 8)
            };
            btnRefreshWrapper.Controls.Add(btnRefreshAll);

            headerPanel.Controls.Add(headerTextPanel);
            headerPanel.Controls.Add(btnRefreshWrapper);

            // NavigationFrame ve 5 Sayfa
            _navigationFrame = new NavigationFrame
            {
                Dock = DockStyle.Fill
            };

            _pageDashboard = new NavigationPage();
            _pageProperties = new NavigationPage();
            _pageCustomers = new NavigationPage();
            _pageAppointments = new NavigationPage();
            _pageAiAssistant = new NavigationPage();

            BuildDashboardPage(_pageDashboard);
            BuildPropertiesPage(_pageProperties);
            BuildCustomersPage(_pageCustomers);
            BuildAppointmentsPage(_pageAppointments);
            BuildAiAssistantPage(_pageAiAssistant);

            _navigationFrame.Pages.AddRange(new[]
            {
                _pageDashboard,
                _pageProperties,
                _pageCustomers,
                _pageAppointments,
                _pageAiAssistant
            });
            _navigationFrame.SelectedPage = _pageDashboard;

            rightContainer.Controls.Add(_navigationFrame);
            rightContainer.Controls.Add(headerPanel);

            Controls.Add(rightContainer);
            Controls.Add(leftSidebar);

            _navMenu.SelectedElement = navDashboard;
        }

        private static AccordionControlElement CreateNavItem(string text, string tag)
        {
            return new AccordionControlElement(ElementStyle.Item)
            {
                Text = text,
                Tag = tag
            };
        }

        private void NavMenu_ElementClick(object? sender, ElementClickEventArgs e)
        {
            if (e.Element.Style != ElementStyle.Item)
            {
                return;
            }

            switch (e.Element.Tag as string)
            {
                case "dashboard":
                    _navigationFrame.SelectedPage = _pageDashboard;
                    _lblHeaderTitle.Text = "Özet (Dashboard)";
                    _lblHeaderSubtitle.Text = "Portföy, müşteri ve randevu durumunuza genel bakış";
                    LoadDashboardData();
                    break;

                case "properties":
                    _navigationFrame.SelectedPage = _pageProperties;
                    _lblHeaderTitle.Text = "İlan Yönetimi";
                    _lblHeaderSubtitle.Text = "Gayrimenkul ilanlarını filtreleyin, düzenleyin ve Excel/PDF olarak dışa aktarın";
                    LoadPropertiesData();
                    break;

                case "customers":
                    _navigationFrame.SelectedPage = _pageCustomers;
                    _lblHeaderTitle.Text = "Müşteri Yönetimi";
                    _lblHeaderSubtitle.Text = "Alıcı, satıcı ve kiracı portföyünüzü yönetin";
                    LoadCustomersData();
                    break;

                case "appointments":
                    _navigationFrame.SelectedPage = _pageAppointments;
                    _lblHeaderTitle.Text = "Randevu Yönetimi";
                    _lblHeaderSubtitle.Text = "Müşteri ve gayrimenkul gösterim randevularını takip edin";
                    LoadAppointmentsData();
                    break;

                case "ai":
                    _navigationFrame.SelectedPage = _pageAiAssistant;
                    _lblHeaderTitle.Text = "Yapay Zeka Asistanı";
                    _lblHeaderSubtitle.Text = "Müşteri kriterlerine göre aktif portföyden akıllı gayrimenkul eşleştirmesi ve öneri";
                    break;
            }
        }

        #region Dashboard Sayfası

        private void BuildDashboardPage(NavigationPage page)
        {
            var container = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(0)
            };
            container.RowStyles.Add(new RowStyle(SizeType.Absolute, 130)); // KPI Kartları
            container.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));  // Hızlı İşlemler
            container.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // Son Eklenen İlanlar

            var kpiPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 10)
            };
            for (int i = 0; i < 4; i++)
            {
                kpiPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            }

            kpiPanel.Controls.Add(
                CreateKpiCard("TOPLAM İLAN", Color.FromArgb(37, 99, 235), out _lblTotalPropertiesValue, out _lblTotalPropertiesSub),
                0, 0);
            kpiPanel.Controls.Add(
                CreateKpiCard("AKTİF İLAN", Color.FromArgb(16, 185, 129), out _lblActivePropertiesValue, out _lblActivePropertiesSub),
                1, 0);
            kpiPanel.Controls.Add(
                CreateKpiCard("TOPLAM MÜŞTERİ", Color.FromArgb(139, 92, 246), out _lblTotalCustomersValue, out _lblTotalCustomersSub),
                2, 0);
            kpiPanel.Controls.Add(
                CreateKpiCard("YAKLAŞAN RANDEVU", Color.FromArgb(245, 158, 11), out _lblUpcomingAppointmentsValue, out _lblUpcomingAppointmentsSub),
                3, 0);

            var quickActionsPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 4, 0, 4)
            };

            var btnQuickAddProperty = CreateActionButton("+ Yeni İlan", isPrimary: true);
            btnQuickAddProperty.Click += (_, _) => OpenAddPropertyDialog();

            var btnQuickAddCustomer = CreateActionButton("+ Yeni Müşteri");
            btnQuickAddCustomer.Click += (_, _) => OpenAddCustomerDialog();

            var btnQuickAddAppointment = CreateActionButton("+ Yeni Randevu");
            btnQuickAddAppointment.Click += (_, _) => OpenAddAppointmentDialog();

            quickActionsPanel.Controls.AddRange(new Control[]
            {
                btnQuickAddProperty,
                btnQuickAddCustomer,
                btnQuickAddAppointment
            });

            var recentGroup = new GroupControl
            {
                Text = "Son Eklenen İlanlar",
                Dock = DockStyle.Fill,
                Padding = new Padding(8)
            };
            recentGroup.AppearanceCaption.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            recentGroup.AppearanceCaption.Options.UseFont = true;

            _gcRecentProperties = new GridControl { Dock = DockStyle.Fill };
            _gvRecentProperties = new GridView(_gcRecentProperties);
            _gcRecentProperties.MainView = _gvRecentProperties;
            UiHelpers.ConfigureReadOnlyGridView(_gvRecentProperties);
            _gvRecentProperties.OptionsView.ShowFooter = false;
            ConfigurePropertyGridColumns(_gvRecentProperties, includeSummary: false);
            _gvRecentProperties.DoubleClick += (_, _) => EditSelectedPropertyFromView(_gvRecentProperties, fromDoubleClick: true);

            recentGroup.Controls.Add(_gcRecentProperties);

            container.Controls.Add(kpiPanel, 0, 0);
            container.Controls.Add(quickActionsPanel, 0, 1);
            container.Controls.Add(recentGroup, 0, 2);

            page.Controls.Add(container);
        }

        private static PanelControl CreateKpiCard(
            string title,
            Color accentColor,
            out LabelControl valueLabel,
            out LabelControl subtitleLabel)
        {
            var card = new PanelControl
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(4, 0, 8, 0),
                Padding = new Padding(0)
            };

            var accentBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 5,
                BackColor = accentColor
            };

            var body = new PanelControl
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyles.NoBorder,
                Padding = new Padding(14, 10, 12, 10)
            };

            var lblTitle = new LabelControl
            {
                Text = title,
                Dock = DockStyle.Top,
                Height = 20,
                AutoSizeMode = LabelAutoSizeMode.None,
                Appearance =
                {
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    ForeColor = Color.DimGray
                }
            };

            valueLabel = new LabelControl
            {
                Text = "0",
                Dock = DockStyle.Top,
                Height = 42,
                AutoSizeMode = LabelAutoSizeMode.None,
                Appearance =
                {
                    Font = new Font("Segoe UI", 24f, FontStyle.Bold),
                    ForeColor = accentColor
                }
            };

            subtitleLabel = new LabelControl
            {
                Text = "-",
                Dock = DockStyle.Bottom,
                Height = 20,
                AutoSizeMode = LabelAutoSizeMode.None,
                Appearance =
                {
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                    ForeColor = Color.Gray
                }
            };

            body.Controls.Add(subtitleLabel);
            body.Controls.Add(valueLabel);
            body.Controls.Add(lblTitle);

            card.Controls.Add(body);
            card.Controls.Add(accentBar);
            return card;
        }

        private void LoadDashboardData()
        {
            var propertiesResult = _propertyService.GetAll();
            var customersResult = _customerService.GetAll();
            var upcomingResult = _appointmentService.GetUpcoming();

            if (propertiesResult.IsSuccess && propertiesResult.Data != null)
            {
                var properties = propertiesResult.Data;
                int totalCount = properties.Count;
                int activeCount = properties.Count(p => p.Status == PropertyStatus.Aktif);
                int forSaleCount = properties.Count(p => p.ListingType == ListingType.Satilik);
                int forRentCount = properties.Count(p => p.ListingType == ListingType.Kiralik);
                int closedCount = properties.Count(p => p.Status != PropertyStatus.Aktif);

                _lblTotalPropertiesValue.Text = totalCount.ToString("N0");
                _lblTotalPropertiesSub.Text = $"{forSaleCount} Satılık • {forRentCount} Kiralık";

                _lblActivePropertiesValue.Text = activeCount.ToString("N0");
                _lblActivePropertiesSub.Text = $"{closedCount} Satıldı / Kiralandı";

                _gcRecentProperties.DataSource = properties
                    .Take(8)
                    .Select(ToPropertyGridRow)
                    .ToList();
            }

            if (customersResult.IsSuccess && customersResult.Data != null)
            {
                var customers = customersResult.Data;
                int buyers = customers.Count(c => c.CustomerType == CustomerType.Alici);
                int sellers = customers.Count(c => c.CustomerType == CustomerType.Satici);
                int tenants = customers.Count(c => c.CustomerType == CustomerType.Kiraci);

                _lblTotalCustomersValue.Text = customers.Count.ToString("N0");
                _lblTotalCustomersSub.Text = $"{buyers} Alıcı • {sellers} Satıcı • {tenants} Kiracı";
            }

            if (upcomingResult.IsSuccess && upcomingResult.Data != null)
            {
                var upcoming = upcomingResult.Data;
                _lblUpcomingAppointmentsValue.Text = upcoming.Count.ToString("N0");
                _lblUpcomingAppointmentsSub.Text = upcoming.Count > 0
                    ? $"En yakın: {upcoming[0].AppointmentDate:dd.MM HH:mm}"
                    : "Planlı randevu yok";
            }
        }

        #endregion

        #region İlan Yönetimi Sayfası

        private void BuildPropertiesPage(NavigationPage page)
        {
            var container = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(0)
            };
            container.RowStyles.Add(new RowStyle(SizeType.Absolute, 58)); // Filtre çubuğu
            container.RowStyles.Add(new RowStyle(SizeType.Absolute, 50)); // Aksiyon butonları
            container.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Grid

            // Filtre Çubuğu
            var filterPanel = new PanelControl
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(8, 10, 8, 8),
                Margin = new Padding(0, 0, 0, 8)
            };

            var filterFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };

            _txtPropertySearch = new TextEdit { Width = 250, Height = 30 };
            _txtPropertySearch.Properties.NullValuePrompt = "Başlık, ilçe, adres veya sahip ara...";
            _txtPropertySearch.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    LoadPropertiesData();
                }
            };

            _cmbPropertyCityFilter = new ComboBoxEdit { Width = 140, Height = 30 };
            _cmbPropertyCityFilter.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _cmbPropertyCityFilter.SelectedIndexChanged += PropertyCityFilter_Changed;

            _cmbPropertyListingFilter = new ComboBoxEdit { Width = 130, Height = 30 };
            UiHelpers.PopulateComboBox(_cmbPropertyListingFilter, new[]
            {
                new LookupItem<ListingType?>(null, "Tüm İlan Türleri"),
                new LookupItem<ListingType?>(ListingType.Satilik, ListingType.Satilik.ToTurkish()),
                new LookupItem<ListingType?>(ListingType.Kiralik, ListingType.Kiralik.ToTurkish())
            });
            _cmbPropertyListingFilter.SelectedIndexChanged += (_, _) => LoadPropertiesData();

            _cmbPropertyStatusFilter = new ComboBoxEdit { Width = 135, Height = 30 };
            UiHelpers.PopulateComboBox(_cmbPropertyStatusFilter, new[]
            {
                new LookupItem<PropertyStatus?>(null, "Tüm Durumlar"),
                new LookupItem<PropertyStatus?>(PropertyStatus.Aktif, PropertyStatus.Aktif.ToTurkish()),
                new LookupItem<PropertyStatus?>(PropertyStatus.Satildi, PropertyStatus.Satildi.ToTurkish()),
                new LookupItem<PropertyStatus?>(PropertyStatus.Kiralandi, PropertyStatus.Kiralandi.ToTurkish())
            });
            _cmbPropertyStatusFilter.SelectedIndexChanged += (_, _) => LoadPropertiesData();

            var btnFilter = new SimpleButton { Text = "Filtrele", Width = 86, Height = 30 };
            btnFilter.Click += (_, _) => LoadPropertiesData();

            var btnClear = new SimpleButton { Text = "Temizle", Width = 86, Height = 30 };
            btnClear.Click += (_, _) =>
            {
                _txtPropertySearch.Text = string.Empty;
                if (_cmbPropertyCityFilter.Properties.Items.Count > 0) _cmbPropertyCityFilter.SelectedIndex = 0;
                _cmbPropertyListingFilter.SelectedIndex = 0;
                _cmbPropertyStatusFilter.SelectedIndex = 0;
                LoadPropertiesData();
            };

            filterFlow.Controls.AddRange(new Control[]
            {
                CreateInlineLabel("Ara:"), _txtPropertySearch,
                CreateInlineLabel("Şehir:"), _cmbPropertyCityFilter,
                CreateInlineLabel("Tür:"), _cmbPropertyListingFilter,
                CreateInlineLabel("Durum:"), _cmbPropertyStatusFilter,
                btnFilter, btnClear
            });
            filterPanel.Controls.Add(filterFlow);

            // Aksiyon Çubuğu
            var actionFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 4, 0, 4)
            };

            var btnAdd = CreateActionButton("+ Yeni İlan", isPrimary: true);
            btnAdd.Click += (_, _) => OpenAddPropertyDialog();

            var btnEdit = CreateActionButton("Düzenle");
            btnEdit.Click += (_, _) => EditSelectedPropertyFromView(_gvProperties);

            var btnDelete = CreateActionButton("Sil");
            btnDelete.Click += (_, _) => DeleteSelectedProperty();

            var btnExportExcel = CreateActionButton("Excel'e Aktar (.xlsx)", width: 155);
            btnExportExcel.Click += (_, _) => ExportPropertiesToExcel();

            var btnExportPdf = CreateActionButton("PDF'e Aktar (.pdf)", width: 145);
            btnExportPdf.Click += (_, _) => ExportPropertiesToPdf();

            actionFlow.Controls.AddRange(new Control[]
            {
                btnAdd, btnEdit, btnDelete, btnExportExcel, btnExportPdf
            });

            // GridControl
            _gcProperties = new GridControl { Dock = DockStyle.Fill };
            _gvProperties = new GridView(_gcProperties);
            _gcProperties.MainView = _gvProperties;
            UiHelpers.ConfigureReadOnlyGridView(_gvProperties);
            ConfigurePropertyGridColumns(_gvProperties, includeSummary: true);
            _gvProperties.DoubleClick += (_, _) => EditSelectedPropertyFromView(_gvProperties, fromDoubleClick: true);

            container.Controls.Add(filterPanel, 0, 0);
            container.Controls.Add(actionFlow, 0, 1);
            container.Controls.Add(_gcProperties, 0, 2);

            page.Controls.Add(container);
        }

        private static void ConfigurePropertyGridColumns(GridView view, bool includeSummary)
        {
            view.Columns.Clear();

            AddColumn(view, nameof(PropertyGridRow.Id), "No", 50, visibleIndex: 0, alignment: HorzAlignment.Center);
            var titleCol = AddColumn(view, nameof(PropertyGridRow.Title), "Başlık", 240, visibleIndex: 1);
            AddColumn(view, nameof(PropertyGridRow.PropertyTypeText), "Emlak Türü", 85, visibleIndex: 2);
            AddColumn(view, nameof(PropertyGridRow.ListingTypeText), "İlan Türü", 80, visibleIndex: 3);
            var priceCol = AddColumn(view, nameof(PropertyGridRow.Price), "Fiyat (₺)", 115, visibleIndex: 4, alignment: HorzAlignment.Far);
            priceCol.DisplayFormat.FormatType = FormatType.Numeric;
            priceCol.DisplayFormat.FormatString = "N0";

            var areaCol = AddColumn(view, nameof(PropertyGridRow.AreaSqm), "Metrekare", 85, visibleIndex: 5, alignment: HorzAlignment.Far);
            areaCol.DisplayFormat.FormatType = FormatType.Numeric;
            areaCol.DisplayFormat.FormatString = "N0";

            AddColumn(view, nameof(PropertyGridRow.RoomCount), "Oda", 70, visibleIndex: 6, alignment: HorzAlignment.Center);
            AddColumn(view, nameof(PropertyGridRow.City), "Şehir", 95, visibleIndex: 7);
            AddColumn(view, nameof(PropertyGridRow.District), "İlçe", 95, visibleIndex: 8);
            AddColumn(view, nameof(PropertyGridRow.StatusText), "Durum", 85, visibleIndex: 9, alignment: HorzAlignment.Center);
            AddColumn(view, nameof(PropertyGridRow.OwnerName), "Mülk Sahibi", 130, visibleIndex: 10);

            if (includeSummary)
            {
                titleCol.Summary.Add(SummaryItemType.Count, nameof(PropertyGridRow.Title), "Toplam: {0} ilan");
            }
        }

        private void RefreshCityFilterOptions()
        {
            string? selectedCity = UiHelpers.GetSelectedValue<string?>(_cmbPropertyCityFilter);
            var result = _propertyService.GetAll();
            var items = new List<LookupItem<string?>> { new(null, "Tüm Şehirler") };

            if (result.IsSuccess && result.Data != null)
            {
                var cities = result.Data
                    .Select(p => p.City)
                    .Where(c => !string.IsNullOrWhiteSpace(c))
                    .Distinct(StringComparer.CurrentCultureIgnoreCase)
                    .OrderBy(c => c)
                    .ToList();

                items.AddRange(cities.Select(c => new LookupItem<string?>(c, c)));
            }

            _cmbPropertyCityFilter.SelectedIndexChanged -= PropertyCityFilter_Changed;
            UiHelpers.PopulateComboBox(_cmbPropertyCityFilter, items);
            if (!string.IsNullOrWhiteSpace(selectedCity))
            {
                UiHelpers.SelectComboValue(_cmbPropertyCityFilter, selectedCity);
            }
            _cmbPropertyCityFilter.SelectedIndexChanged += PropertyCityFilter_Changed;
        }

        private void PropertyCityFilter_Changed(object? sender, EventArgs e)
        {
            LoadPropertiesData();
        }

        private void LoadPropertiesData()
        {
            string? searchText = _txtPropertySearch.Text;
            string? city = UiHelpers.GetSelectedValue<string?>(_cmbPropertyCityFilter);
            ListingType? listingType = UiHelpers.GetSelectedValue<ListingType?>(_cmbPropertyListingFilter);
            PropertyStatus? status = UiHelpers.GetSelectedValue<PropertyStatus?>(_cmbPropertyStatusFilter);

            var result = _propertyService.Search(
                searchText: searchText,
                listingType: listingType,
                status: status,
                city: city);

            if (!result.IsSuccess)
            {
                XtraMessageBox.Show(this, result.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _gcProperties.DataSource = (result.Data ?? new List<Property>())
                .Select(ToPropertyGridRow)
                .ToList();
        }

        private void OpenAddPropertyDialog()
        {
            using var form = new PropertyEditForm(_propertyService, _customerService);
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                RefreshAllData();
            }
        }

        private void EditSelectedPropertyFromView(GridView view, bool fromDoubleClick = false)
        {
            if (fromDoubleClick)
            {
                var hitInfo = view.CalcHitInfo(view.GridControl.PointToClient(MousePosition));
                if (!hitInfo.InRow && !hitInfo.InRowCell)
                {
                    return;
                }
            }

            if (view.GetFocusedRow() is not PropertyGridRow row)
            {
                XtraMessageBox.Show(this, "Lütfen düzenlemek istediğiniz ilanı seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var propertyResult = _propertyService.GetById(row.Id);
            if (!propertyResult.IsSuccess || propertyResult.Data == null)
            {
                XtraMessageBox.Show(this, propertyResult.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using var form = new PropertyEditForm(_propertyService, _customerService, propertyResult.Data);
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                RefreshAllData();
            }
        }

        private void DeleteSelectedProperty()
        {
            if (_gvProperties.GetFocusedRow() is not PropertyGridRow row)
            {
                XtraMessageBox.Show(this, "Lütfen silmek istediğiniz ilanı seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var confirm = XtraMessageBox.Show(
                this,
                $"\"{row.Title}\" ilanını silmek istediğinize emin misiniz?\nBu işlem geri alınamaz.",
                "Silme Onayı",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes)
            {
                return;
            }

            var result = _propertyService.Delete(row.Id);
            if (!result.IsSuccess)
            {
                XtraMessageBox.Show(this, result.Message, "Silme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            XtraMessageBox.Show(this, result.Message, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            RefreshAllData();
        }

        private void ExportPropertiesToExcel()
        {
            try
            {
                if (_gvProperties.DataRowCount == 0)
                {
                    XtraMessageBox.Show(this, "Dışa aktarılacak ilan bulunamadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using var dialog = new SaveFileDialog
                {
                    Title = "İlan Listesini Excel'e Aktar",
                    Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
                    FileName = $"Emlak_Ilanlari_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
                };

                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                _gvProperties.ExportToXlsx(dialog.FileName);
                XtraMessageBox.Show(
                    this,
                    $"İlan listesi Excel dosyasına başarıyla aktarıldı:\n{dialog.FileName}",
                    "Excel Dışa Aktarma",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(
                    this,
                    $"Excel'e aktarılırken bir hata oluştu:\n{ex.Message}",
                    "Dışa Aktarma Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void ExportPropertiesToPdf()
        {
            try
            {
                if (_gvProperties.DataRowCount == 0)
                {
                    XtraMessageBox.Show(this, "Dışa aktarılacak ilan bulunamadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using var dialog = new SaveFileDialog
                {
                    Title = "İlan Listesini PDF'e Aktar",
                    Filter = "PDF Dosyası (*.pdf)|*.pdf",
                    FileName = $"Emlak_Ilanlari_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
                };

                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                _gvProperties.ExportToPdf(dialog.FileName);
                XtraMessageBox.Show(
                    this,
                    $"İlan listesi PDF dosyasına başarıyla aktarıldı:\n{dialog.FileName}",
                    "PDF Dışa Aktarma",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(
                    this,
                    $"PDF'e aktarılırken bir hata oluştu:\n{ex.Message}",
                    "Dışa Aktarma Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        #endregion

        #region Müşteri Yönetimi Sayfası

        private void BuildCustomersPage(NavigationPage page)
        {
            var container = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(0)
            };
            container.RowStyles.Add(new RowStyle(SizeType.Absolute, 58)); // Filtre
            container.RowStyles.Add(new RowStyle(SizeType.Absolute, 50)); // Butonlar
            container.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Grid

            var filterPanel = new PanelControl
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(8, 10, 8, 8),
                Margin = new Padding(0, 0, 0, 8)
            };

            var filterFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };

            _txtCustomerSearch = new TextEdit { Width = 300, Height = 30 };
            _txtCustomerSearch.Properties.NullValuePrompt = "Ad soyad, telefon, e-posta veya not ara...";
            _txtCustomerSearch.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    LoadCustomersData();
                }
            };

            _cmbCustomerTypeFilter = new ComboBoxEdit { Width = 150, Height = 30 };
            UiHelpers.PopulateComboBox(_cmbCustomerTypeFilter, new[]
            {
                new LookupItem<CustomerType?>(null, "Tüm Müşteri Türleri"),
                new LookupItem<CustomerType?>(CustomerType.Alici, CustomerType.Alici.ToTurkish()),
                new LookupItem<CustomerType?>(CustomerType.Satici, CustomerType.Satici.ToTurkish()),
                new LookupItem<CustomerType?>(CustomerType.Kiraci, CustomerType.Kiraci.ToTurkish())
            });
            _cmbCustomerTypeFilter.SelectedIndexChanged += (_, _) => LoadCustomersData();

            var btnSearch = new SimpleButton { Text = "Ara", Width = 86, Height = 30 };
            btnSearch.Click += (_, _) => LoadCustomersData();

            var btnClear = new SimpleButton { Text = "Temizle", Width = 86, Height = 30 };
            btnClear.Click += (_, _) =>
            {
                _txtCustomerSearch.Text = string.Empty;
                _cmbCustomerTypeFilter.SelectedIndex = 0;
                LoadCustomersData();
            };

            filterFlow.Controls.AddRange(new Control[]
            {
                CreateInlineLabel("Ara:"), _txtCustomerSearch,
                CreateInlineLabel("Müşteri Türü:"), _cmbCustomerTypeFilter,
                btnSearch, btnClear
            });
            filterPanel.Controls.Add(filterFlow);

            var actionFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 4, 0, 4)
            };

            var btnAdd = CreateActionButton("+ Yeni Müşteri", isPrimary: true);
            btnAdd.Click += (_, _) => OpenAddCustomerDialog();

            var btnEdit = CreateActionButton("Düzenle");
            btnEdit.Click += (_, _) => EditSelectedCustomer();

            var btnDelete = CreateActionButton("Sil");
            btnDelete.Click += (_, _) => DeleteSelectedCustomer();

            actionFlow.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnDelete });

            _gcCustomers = new GridControl { Dock = DockStyle.Fill };
            _gvCustomers = new GridView(_gcCustomers);
            _gcCustomers.MainView = _gvCustomers;
            UiHelpers.ConfigureReadOnlyGridView(_gvCustomers);

            AddColumn(_gvCustomers, nameof(CustomerGridRow.Id), "No", 50, visibleIndex: 0, alignment: HorzAlignment.Center);
            var nameCol = AddColumn(_gvCustomers, nameof(CustomerGridRow.FullName), "Ad Soyad", 180, visibleIndex: 1);
            AddColumn(_gvCustomers, nameof(CustomerGridRow.CustomerTypeText), "Müşteri Türü", 100, visibleIndex: 2, alignment: HorzAlignment.Center);
            AddColumn(_gvCustomers, nameof(CustomerGridRow.Phone), "Telefon", 130, visibleIndex: 3);
            AddColumn(_gvCustomers, nameof(CustomerGridRow.Email), "E-posta", 180, visibleIndex: 4);
            AddColumn(_gvCustomers, nameof(CustomerGridRow.PropertyCount), "İlan Sayısı", 85, visibleIndex: 5, alignment: HorzAlignment.Center);
            AddColumn(_gvCustomers, nameof(CustomerGridRow.Notes), "Notlar", 260, visibleIndex: 6);
            var createdCol = AddColumn(_gvCustomers, nameof(CustomerGridRow.CreatedAt), "Kayıt Tarihi", 105, visibleIndex: 7, alignment: HorzAlignment.Center);
            createdCol.DisplayFormat.FormatType = FormatType.DateTime;
            createdCol.DisplayFormat.FormatString = "dd.MM.yyyy";

            nameCol.Summary.Add(SummaryItemType.Count, nameof(CustomerGridRow.FullName), "Toplam: {0} müşteri");
            _gvCustomers.DoubleClick += (_, _) => EditSelectedCustomer(fromDoubleClick: true);

            container.Controls.Add(filterPanel, 0, 0);
            container.Controls.Add(actionFlow, 0, 1);
            container.Controls.Add(_gcCustomers, 0, 2);

            page.Controls.Add(container);
        }

        private void LoadCustomersData()
        {
            string? searchText = _txtCustomerSearch.Text;
            CustomerType? customerType = UiHelpers.GetSelectedValue<CustomerType?>(_cmbCustomerTypeFilter);

            var result = _customerService.Search(searchText, customerType);
            if (!result.IsSuccess)
            {
                XtraMessageBox.Show(this, result.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _gcCustomers.DataSource = (result.Data ?? new List<Customer>())
                .Select(c => new CustomerGridRow
                {
                    Id = c.Id,
                    FullName = c.FullName,
                    CustomerTypeText = c.CustomerType.ToTurkish(),
                    Phone = c.Phone,
                    Email = string.IsNullOrWhiteSpace(c.Email) ? "-" : c.Email,
                    PropertyCount = c.Properties?.Count ?? 0,
                    Notes = c.Notes,
                    CreatedAt = c.CreatedAt
                })
                .ToList();
        }

        private void OpenAddCustomerDialog()
        {
            using var form = new CustomerEditForm(_customerService);
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                RefreshAllData();
            }
        }

        private void EditSelectedCustomer(bool fromDoubleClick = false)
        {
            if (fromDoubleClick)
            {
                var hitInfo = _gvCustomers.CalcHitInfo(_gcCustomers.PointToClient(MousePosition));
                if (!hitInfo.InRow && !hitInfo.InRowCell)
                {
                    return;
                }
            }

            if (_gvCustomers.GetFocusedRow() is not CustomerGridRow row)
            {
                XtraMessageBox.Show(this, "Lütfen düzenlemek istediğiniz müşteriyi seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var customerResult = _customerService.GetById(row.Id);
            if (!customerResult.IsSuccess || customerResult.Data == null)
            {
                XtraMessageBox.Show(this, customerResult.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using var form = new CustomerEditForm(_customerService, customerResult.Data);
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                RefreshAllData();
            }
        }

        private void DeleteSelectedCustomer()
        {
            if (_gvCustomers.GetFocusedRow() is not CustomerGridRow row)
            {
                XtraMessageBox.Show(this, "Lütfen silmek istediğiniz müşteriyi seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var confirm = XtraMessageBox.Show(
                this,
                $"\"{row.FullName}\" adlı müşteriyi silmek istediğinize emin misiniz?\nBu işlem geri alınamaz.",
                "Silme Onayı",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes)
            {
                return;
            }

            var result = _customerService.Delete(row.Id);
            if (!result.IsSuccess)
            {
                XtraMessageBox.Show(this, result.Message, "Silme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            XtraMessageBox.Show(this, result.Message, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            RefreshAllData();
        }

        #endregion

        #region Randevu Yönetimi Sayfası

        private void BuildAppointmentsPage(NavigationPage page)
        {
            var container = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(0)
            };
            container.RowStyles.Add(new RowStyle(SizeType.Absolute, 58)); // Filtre
            container.RowStyles.Add(new RowStyle(SizeType.Absolute, 50)); // Butonlar
            container.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Grid

            var filterPanel = new PanelControl
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(8, 10, 8, 8),
                Margin = new Padding(0, 0, 0, 8)
            };

            var filterFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };

            _txtAppointmentSearch = new TextEdit { Width = 220, Height = 30 };
            _txtAppointmentSearch.Properties.NullValuePrompt = "Müşteri, ilan veya not ara...";
            _txtAppointmentSearch.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    LoadAppointmentsData();
                }
            };

            _cmbAppointmentStatusFilter = new ComboBoxEdit { Width = 140, Height = 30 };
            UiHelpers.PopulateComboBox(_cmbAppointmentStatusFilter, new[]
            {
                new LookupItem<AppointmentStatus?>(null, "Tüm Durumlar"),
                new LookupItem<AppointmentStatus?>(AppointmentStatus.Planlandi, AppointmentStatus.Planlandi.ToTurkish()),
                new LookupItem<AppointmentStatus?>(AppointmentStatus.Tamamlandi, AppointmentStatus.Tamamlandi.ToTurkish()),
                new LookupItem<AppointmentStatus?>(AppointmentStatus.Iptal, AppointmentStatus.Iptal.ToTurkish())
            });
            _cmbAppointmentStatusFilter.SelectedIndexChanged += (_, _) => LoadAppointmentsData();

            _dtAppointmentStart = CreateNullableDateEdit("Başlangıç", LoadAppointmentsData);
            _dtAppointmentEnd = CreateNullableDateEdit("Bitiş", LoadAppointmentsData);

            var btnFilter = new SimpleButton { Text = "Filtrele", Width = 84, Height = 30 };
            btnFilter.Click += (_, _) => LoadAppointmentsData();

            var btnClear = new SimpleButton { Text = "Temizle", Width = 84, Height = 30 };
            btnClear.Click += (_, _) =>
            {
                _txtAppointmentSearch.Text = string.Empty;
                _cmbAppointmentStatusFilter.SelectedIndex = 0;
                _dtAppointmentStart.EditValue = null;
                _dtAppointmentEnd.EditValue = null;
                LoadAppointmentsData();
            };

            filterFlow.Controls.AddRange(new Control[]
            {
                CreateInlineLabel("Ara:"), _txtAppointmentSearch,
                CreateInlineLabel("Durum:"), _cmbAppointmentStatusFilter,
                CreateInlineLabel("Tarih:"), _dtAppointmentStart,
                CreateInlineLabel("-"), _dtAppointmentEnd,
                btnFilter, btnClear
            });
            filterPanel.Controls.Add(filterFlow);

            var actionFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 4, 0, 4)
            };

            var btnAdd = CreateActionButton("+ Yeni Randevu", isPrimary: true);
            btnAdd.Click += (_, _) => OpenAddAppointmentDialog();

            var btnEdit = CreateActionButton("Düzenle");
            btnEdit.Click += (_, _) => EditSelectedAppointment();

            var btnDelete = CreateActionButton("Sil");
            btnDelete.Click += (_, _) => DeleteSelectedAppointment();

            actionFlow.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnDelete });

            _gcAppointments = new GridControl { Dock = DockStyle.Fill };
            _gvAppointments = new GridView(_gcAppointments);
            _gcAppointments.MainView = _gvAppointments;
            UiHelpers.ConfigureReadOnlyGridView(_gvAppointments);

            AddColumn(_gvAppointments, nameof(AppointmentGridRow.Id), "No", 50, visibleIndex: 0, alignment: HorzAlignment.Center);
            var dateCol = AddColumn(_gvAppointments, nameof(AppointmentGridRow.AppointmentDate), "Tarih / Saat", 130, visibleIndex: 1, alignment: HorzAlignment.Center);
            dateCol.DisplayFormat.FormatType = FormatType.DateTime;
            dateCol.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";

            var customerCol = AddColumn(_gvAppointments, nameof(AppointmentGridRow.CustomerName), "Müşteri", 160, visibleIndex: 2);
            AddColumn(_gvAppointments, nameof(AppointmentGridRow.PropertyTitle), "İlan Başlığı", 240, visibleIndex: 3);
            AddColumn(_gvAppointments, nameof(AppointmentGridRow.StatusText), "Durum", 100, visibleIndex: 4, alignment: HorzAlignment.Center);
            AddColumn(_gvAppointments, nameof(AppointmentGridRow.Notes), "Notlar", 280, visibleIndex: 5);

            customerCol.Summary.Add(SummaryItemType.Count, nameof(AppointmentGridRow.CustomerName), "Toplam: {0} randevu");
            _gvAppointments.DoubleClick += (_, _) => EditSelectedAppointment(fromDoubleClick: true);

            container.Controls.Add(filterPanel, 0, 0);
            container.Controls.Add(actionFlow, 0, 1);
            container.Controls.Add(_gcAppointments, 0, 2);

            page.Controls.Add(container);
        }

        private void LoadAppointmentsData()
        {
            string? searchText = _txtAppointmentSearch.Text;
            AppointmentStatus? status = UiHelpers.GetSelectedValue<AppointmentStatus?>(_cmbAppointmentStatusFilter);
            DateTime? startDate = _dtAppointmentStart.EditValue is DateTime s && s > DateTime.MinValue ? s.Date : null;
            DateTime? endDate = _dtAppointmentEnd.EditValue is DateTime e && e > DateTime.MinValue ? e.Date : null;

            var result = _appointmentService.Search(searchText, status, startDate, endDate);
            if (!result.IsSuccess)
            {
                XtraMessageBox.Show(this, result.Message, "Filtre Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _gcAppointments.DataSource = (result.Data ?? new List<Appointment>())
                .Select(a => new AppointmentGridRow
                {
                    Id = a.Id,
                    AppointmentDate = a.AppointmentDate,
                    CustomerName = a.Customer?.FullName ?? $"Müşteri #{a.CustomerId}",
                    PropertyTitle = a.Property?.Title ?? $"İlan #{a.PropertyId}",
                    StatusText = a.Status.ToTurkish(),
                    Notes = a.Notes
                })
                .ToList();
        }

        private void OpenAddAppointmentDialog()
        {
            using var form = new AppointmentEditForm(_appointmentService, _propertyService, _customerService);
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                RefreshAllData();
            }
        }

        private void EditSelectedAppointment(bool fromDoubleClick = false)
        {
            if (fromDoubleClick)
            {
                var hitInfo = _gvAppointments.CalcHitInfo(_gcAppointments.PointToClient(MousePosition));
                if (!hitInfo.InRow && !hitInfo.InRowCell)
                {
                    return;
                }
            }

            if (_gvAppointments.GetFocusedRow() is not AppointmentGridRow row)
            {
                XtraMessageBox.Show(this, "Lütfen düzenlemek istediğiniz randevuyu seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var appointmentResult = _appointmentService.GetById(row.Id);
            if (!appointmentResult.IsSuccess || appointmentResult.Data == null)
            {
                XtraMessageBox.Show(this, appointmentResult.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using var form = new AppointmentEditForm(_appointmentService, _propertyService, _customerService, appointmentResult.Data);
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                RefreshAllData();
            }
        }

        private void DeleteSelectedAppointment()
        {
            if (_gvAppointments.GetFocusedRow() is not AppointmentGridRow row)
            {
                XtraMessageBox.Show(this, "Lütfen silmek istediğiniz randevuyu seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var confirm = XtraMessageBox.Show(
                this,
                $"{row.AppointmentDate:dd.MM.yyyy HH:mm} tarihli ({row.CustomerName}) randevuyu silmek istediğinize emin misiniz?",
                "Silme Onayı",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes)
            {
                return;
            }

            var result = _appointmentService.Delete(row.Id);
            if (!result.IsSuccess)
            {
                XtraMessageBox.Show(this, result.Message, "Silme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            XtraMessageBox.Show(this, result.Message, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            RefreshAllData();
        }

        #endregion

        #region Yapay Zeka Asistanı Sayfası

        private void BuildAiAssistantPage(NavigationPage page)
        {
            var container = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(0)
            };
            container.RowStyles.Add(new RowStyle(SizeType.Absolute, 165)); // Kriter Girişi
            container.RowStyles.Add(new RowStyle(SizeType.Absolute, 125)); // AI Değerlendirmesi
            container.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // Önerilen İlanlar Tablosu

            // 1. Kriter Girişi Grubu
            var inputGroup = new GroupControl
            {
                Text = "Müşteri Talebi ve Kriter Girişi",
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                Margin = new Padding(0, 0, 0, 10)
            };
            inputGroup.AppearanceCaption.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            inputGroup.AppearanceCaption.Options.UseFont = true;

            var inputLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            inputLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            inputLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

            _memoAiQuery = new MemoEdit
            {
                Dock = DockStyle.Fill
            };
            _memoAiQuery.Properties.MaxLength = 1000;
            _memoAiQuery.Properties.ScrollBars = ScrollBars.Vertical;
            _memoAiQuery.Properties.NullValuePrompt = "Örn. İstanbul'da 8 milyon TL altı, deniz manzaralı 3+1 satılık daire arıyorum...";
            _memoAiQuery.Properties.Appearance.Font = new Font("Segoe UI", 10f, FontStyle.Regular);
            _memoAiQuery.Properties.Appearance.Options.UseFont = true;

            var inputActionPanel = new PanelControl
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyles.NoBorder,
                Padding = new Padding(0, 6, 0, 0)
            };

            var actionFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };

            _btnGetAiRecommendations = CreateActionButton("Akıllı Öneri Getir", isPrimary: true, width: 165);
            _btnGetAiRecommendations.Click += BtnGetAiRecommendations_Click;

            var btnClearAi = CreateActionButton("Temizle", width: 95);
            btnClearAi.Click += (_, _) =>
            {
                _memoAiQuery.Text = string.Empty;
                _memoAiSummary.Text = string.Empty;
                _lblAiSourceBadge.Text = string.Empty;
                _gcAiRecommendations.DataSource = null;
            };

            var btnSample1 = new SimpleButton { Text = "Örnek: İstanbul 3+1", Width = 140, Height = 34, Margin = new Padding(8, 0, 6, 0) };
            btnSample1.Click += (_, _) => _memoAiQuery.Text = "İstanbul'da 8 milyon TL altı, 3+1 satılık daire arıyorum.";

            var btnSample2 = new SimpleButton { Text = "Örnek: Kiralık 2+1", Width = 135, Height = 34, Margin = new Padding(0, 0, 6, 0) };
            btnSample2.Click += (_, _) => _memoAiQuery.Text = "50 bin TL altı, merkezi konumda 2+1 kiralık daire arıyorum.";

            var btnSample3 = new SimpleButton { Text = "Örnek: Yatırımlık Arsa/Villa", Width = 175, Height = 34, Margin = new Padding(0, 0, 6, 0) };
            btnSample3.Click += (_, _) => _memoAiQuery.Text = "Ankara'da 7 milyon TL altı imarlı satılık arsa veya İzmir'de havuzlu villa arıyorum.";

            actionFlow.Controls.AddRange(new Control[]
            {
                _btnGetAiRecommendations,
                btnClearAi,
                btnSample1,
                btnSample2,
                btnSample3
            });

            _lblAiSourceBadge = new LabelControl
            {
                Text = string.Empty,
                Dock = DockStyle.Right,
                AutoSizeMode = LabelAutoSizeMode.Horizontal,
                Padding = new Padding(8, 8, 4, 0),
                Appearance =
                {
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
                    ForeColor = Color.FromArgb(30, 82, 160)
                }
            };

            inputActionPanel.Controls.Add(_lblAiSourceBadge);
            inputActionPanel.Controls.Add(actionFlow);

            inputLayout.Controls.Add(_memoAiQuery, 0, 0);
            inputLayout.Controls.Add(inputActionPanel, 0, 1);
            inputGroup.Controls.Add(inputLayout);

            // 2. AI Değerlendirmesi Grubu
            var summaryGroup = new GroupControl
            {
                Text = "Yapay Zeka Değerlendirmesi",
                Dock = DockStyle.Fill,
                Padding = new Padding(8),
                Margin = new Padding(0, 0, 0, 10)
            };
            summaryGroup.AppearanceCaption.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            summaryGroup.AppearanceCaption.Options.UseFont = true;

            _memoAiSummary = new MemoEdit
            {
                Dock = DockStyle.Fill
            };
            _memoAiSummary.Properties.ReadOnly = true;
            _memoAiSummary.Properties.ScrollBars = ScrollBars.Vertical;
            _memoAiSummary.Properties.NullValuePrompt = "Müşteri talebini yazıp \"Akıllı Öneri Getir\" butonuna bastığınızda yapay zeka değerlendirmesi burada görüntülenecektir.";
            _memoAiSummary.Properties.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            _memoAiSummary.Properties.Appearance.Options.UseFont = true;
            summaryGroup.Controls.Add(_memoAiSummary);

            // 3. Önerilen İlanlar Tablosu
            var recGroup = new GroupControl
            {
                Text = "Önerilen Aktif İlanlar (Detay için satıra çift tıklayın)",
                Dock = DockStyle.Fill,
                Padding = new Padding(8)
            };
            recGroup.AppearanceCaption.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            recGroup.AppearanceCaption.Options.UseFont = true;

            _gcAiRecommendations = new GridControl { Dock = DockStyle.Fill };
            _gvAiRecommendations = new GridView(_gcAiRecommendations);
            _gcAiRecommendations.MainView = _gvAiRecommendations;
            UiHelpers.ConfigureReadOnlyGridView(_gvAiRecommendations);
            _gvAiRecommendations.OptionsView.RowAutoHeight = true;

            var scoreCol = AddColumn(_gvAiRecommendations, nameof(AiRecommendationGridRow.MatchScoreText), "Uyum", 70, visibleIndex: 0, alignment: HorzAlignment.Center);
            scoreCol.AppearanceCell.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            scoreCol.AppearanceCell.ForeColor = Color.FromArgb(16, 130, 85);
            scoreCol.AppearanceCell.Options.UseFont = true;
            scoreCol.AppearanceCell.Options.UseForeColor = true;

            var titleCol = AddColumn(_gvAiRecommendations, nameof(AiRecommendationGridRow.Title), "İlan Başlığı", 210, visibleIndex: 1);
            AddColumn(_gvAiRecommendations, nameof(AiRecommendationGridRow.PropertyTypeText), "Emlak Türü", 85, visibleIndex: 2);
            AddColumn(_gvAiRecommendations, nameof(AiRecommendationGridRow.ListingTypeText), "İlan Türü", 75, visibleIndex: 3);

            var priceCol = AddColumn(_gvAiRecommendations, nameof(AiRecommendationGridRow.Price), "Fiyat (₺)", 110, visibleIndex: 4, alignment: HorzAlignment.Far);
            priceCol.DisplayFormat.FormatType = FormatType.Numeric;
            priceCol.DisplayFormat.FormatString = "N0";

            var areaCol = AddColumn(_gvAiRecommendations, nameof(AiRecommendationGridRow.AreaSqm), "Metrekare", 80, visibleIndex: 5, alignment: HorzAlignment.Far);
            areaCol.DisplayFormat.FormatType = FormatType.Numeric;
            areaCol.DisplayFormat.FormatString = "N0";

            AddColumn(_gvAiRecommendations, nameof(AiRecommendationGridRow.RoomCount), "Oda", 65, visibleIndex: 6, alignment: HorzAlignment.Center);
            AddColumn(_gvAiRecommendations, nameof(AiRecommendationGridRow.Location), "Şehir / İlçe", 130, visibleIndex: 7);

            var reasonCol = AddColumn(_gvAiRecommendations, nameof(AiRecommendationGridRow.Reason), "Öneri Gerekçesi", 290, visibleIndex: 8);
            var memoRepo = new RepositoryItemMemoEdit();
            _gcAiRecommendations.RepositoryItems.Add(memoRepo);
            reasonCol.ColumnEdit = memoRepo;

            titleCol.Summary.Add(SummaryItemType.Count, nameof(AiRecommendationGridRow.Title), "Önerilen: {0} ilan");
            _gvAiRecommendations.DoubleClick += (_, _) => EditRecommendedProperty();

            recGroup.Controls.Add(_gcAiRecommendations);

            container.Controls.Add(inputGroup, 0, 0);
            container.Controls.Add(summaryGroup, 0, 1);
            container.Controls.Add(recGroup, 0, 2);

            page.Controls.Add(container);
        }

        private async void BtnGetAiRecommendations_Click(object? sender, EventArgs e)
        {
            string query = _memoAiQuery.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(query))
            {
                XtraMessageBox.Show(
                    this,
                    "Lütfen müşteri kriterini (ör. şehir, bütçe, oda sayısı) giriniz.",
                    "Eksik Kriter",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                _memoAiQuery.Focus();
                return;
            }

            _btnGetAiRecommendations.Enabled = false;
            _btnGetAiRecommendations.Text = "Analiz Ediliyor...";
            _lblAiSourceBadge.Text = "Portföy analiz ediliyor...";
            Cursor = Cursors.WaitCursor;

            try
            {
                var activePropertiesResult = _propertyService.Search(status: PropertyStatus.Aktif);
                if (!activePropertiesResult.IsSuccess || activePropertiesResult.Data == null)
                {
                    XtraMessageBox.Show(
                        this,
                        activePropertiesResult.Message,
                        "Veri Hatası",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return;
                }

                if (activePropertiesResult.Data.Count == 0)
                {
                    XtraMessageBox.Show(
                        this,
                        "Sistemde şu anda aktif ilan bulunmadığı için öneri oluşturulamadı.",
                        "Bilgi",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                var aiResult = await _aiAssistantService.RecommendPropertiesAsync(query, activePropertiesResult.Data);
                if (IsDisposed)
                {
                    return;
                }

                if (!aiResult.IsSuccess)
                {
                    XtraMessageBox.Show(this, aiResult.InfoMessage, "AI Öneri Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _lblAiSourceBadge.Text = $"Kaynak: {aiResult.SourceLabel}";
                _memoAiSummary.Text = aiResult.UsedFallback
                    ? $"{aiResult.SummaryText}\r\n\r\nNot: {aiResult.InfoMessage}"
                    : aiResult.SummaryText;

                _gcAiRecommendations.DataSource = aiResult.Recommendations
                    .Select(r => new AiRecommendationGridRow
                    {
                        PropertyId = r.Property.Id,
                        MatchScoreText = $"%{r.MatchScore}",
                        Title = r.Property.Title,
                        PropertyTypeText = r.Property.PropertyType.ToTurkish(),
                        ListingTypeText = r.Property.ListingType.ToTurkish(),
                        Price = r.Property.Price,
                        AreaSqm = r.Property.AreaSqm,
                        RoomCount = string.IsNullOrWhiteSpace(r.Property.RoomCount) ? "-" : r.Property.RoomCount,
                        Location = $"{r.Property.City} / {r.Property.District}",
                        Reason = r.Reason
                    })
                    .ToList();

                if (aiResult.UsedFallback)
                {
                    XtraMessageBox.Show(
                        this,
                        $"{aiResult.InfoMessage}\n\nYerel akıllı puanlama motoru ile en uygun ilanlar başarıyla listelendi.",
                        "Yerel Akıllı Asistan",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    XtraMessageBox.Show(
                        this,
                        $"Yapay zeka önerisi oluşturulurken bir hata oluştu:\n{ex.Message}",
                        "Hata",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
            finally
            {
                if (!IsDisposed)
                {
                    _btnGetAiRecommendations.Enabled = true;
                    _btnGetAiRecommendations.Text = "Akıllı Öneri Getir";
                    Cursor = Cursors.Default;
                }
            }
        }

        private void EditRecommendedProperty()
        {
            var hitInfo = _gvAiRecommendations.CalcHitInfo(_gcAiRecommendations.PointToClient(MousePosition));
            if (!hitInfo.InRow && !hitInfo.InRowCell)
            {
                return;
            }

            if (_gvAiRecommendations.GetFocusedRow() is not AiRecommendationGridRow row)
            {
                return;
            }

            var propertyResult = _propertyService.GetById(row.PropertyId);
            if (!propertyResult.IsSuccess || propertyResult.Data == null)
            {
                XtraMessageBox.Show(this, propertyResult.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using var form = new PropertyEditForm(_propertyService, _customerService, propertyResult.Data);
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                RefreshAllData();
            }
        }

        #endregion

        #region Ortak Yardımcılar ve Grid Satır Modelleri

        private void RefreshAllData()
        {
            RefreshCityFilterOptions();
            LoadDashboardData();
            LoadPropertiesData();
            LoadCustomersData();
            LoadAppointmentsData();
        }

        private static PropertyGridRow ToPropertyGridRow(Property p)
        {
            return new PropertyGridRow
            {
                Id = p.Id,
                Title = p.Title,
                PropertyTypeText = p.PropertyType.ToTurkish(),
                ListingTypeText = p.ListingType.ToTurkish(),
                Price = p.Price,
                AreaSqm = p.AreaSqm,
                RoomCount = string.IsNullOrWhiteSpace(p.RoomCount) ? "-" : p.RoomCount,
                City = p.City,
                District = p.District,
                StatusText = p.Status.ToTurkish(),
                OwnerName = p.Owner?.FullName ?? "Belirtilmedi"
            };
        }

        private static GridColumn AddColumn(
            GridView view,
            string fieldName,
            string caption,
            int width,
            int visibleIndex,
            HorzAlignment alignment = HorzAlignment.Default)
        {
            var col = view.Columns.AddVisible(fieldName, caption);
            col.VisibleIndex = visibleIndex;
            col.Width = width;
            col.OptionsColumn.AllowEdit = false;
            if (alignment != HorzAlignment.Default)
            {
                col.AppearanceCell.TextOptions.HAlignment = alignment;
                col.AppearanceCell.Options.UseTextOptions = true;
            }
            return col;
        }

        private static SimpleButton CreateActionButton(string text, bool isPrimary = false, int width = 128)
        {
            var btn = new SimpleButton
            {
                Text = text,
                Width = width,
                Height = 34,
                Margin = new Padding(0, 0, 8, 0)
            };

            if (isPrimary)
            {
                btn.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                btn.Appearance.Options.UseFont = true;
            }

            return btn;
        }

        private static LabelControl CreateInlineLabel(string text)
        {
            return new LabelControl
            {
                Text = text,
                AutoSizeMode = LabelAutoSizeMode.Horizontal,
                Padding = new Padding(6, 7, 4, 0),
                Appearance =
                {
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold)
                }
            };
        }

        private static DateEdit CreateNullableDateEdit(string placeholder, Action? onCleared = null)
        {
            var dateEdit = new DateEdit { Width = 130, Height = 30 };
            dateEdit.Properties.NullDate = DateTime.MinValue;
            dateEdit.Properties.NullText = string.Empty;
            dateEdit.Properties.NullValuePrompt = placeholder;
            dateEdit.Properties.NullValuePromptShowForEmptyValue = true;
            dateEdit.Properties.AllowNullInput = DefaultBoolean.True;
            dateEdit.Properties.DisplayFormat.FormatType = FormatType.DateTime;
            dateEdit.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
            dateEdit.Properties.EditFormat.FormatType = FormatType.DateTime;
            dateEdit.Properties.EditFormat.FormatString = "dd.MM.yyyy";
            dateEdit.Properties.EditMask = "dd.MM.yyyy";
            dateEdit.EditValue = null;
            dateEdit.Properties.Buttons.Add(new EditorButton(ButtonPredefines.Clear, "Temizle"));
            dateEdit.ButtonClick += (_, e) =>
            {
                if (e.Button.Kind == ButtonPredefines.Clear)
                {
                    dateEdit.EditValue = null;
                    onCleared?.Invoke();
                }
            };
            return dateEdit;
        }

        private sealed class PropertyGridRow
        {
            public int Id { get; set; }
            public string Title { get; set; } = string.Empty;
            public string PropertyTypeText { get; set; } = string.Empty;
            public string ListingTypeText { get; set; } = string.Empty;
            public decimal Price { get; set; }
            public double AreaSqm { get; set; }
            public string RoomCount { get; set; } = string.Empty;
            public string City { get; set; } = string.Empty;
            public string District { get; set; } = string.Empty;
            public string StatusText { get; set; } = string.Empty;
            public string OwnerName { get; set; } = string.Empty;
        }

        private sealed class CustomerGridRow
        {
            public int Id { get; set; }
            public string FullName { get; set; } = string.Empty;
            public string CustomerTypeText { get; set; } = string.Empty;
            public string Phone { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public int PropertyCount { get; set; }
            public string Notes { get; set; } = string.Empty;
            public DateTime CreatedAt { get; set; }
        }

        private sealed class AppointmentGridRow
        {
            public int Id { get; set; }
            public DateTime AppointmentDate { get; set; }
            public string CustomerName { get; set; } = string.Empty;
            public string PropertyTitle { get; set; } = string.Empty;
            public string StatusText { get; set; } = string.Empty;
            public string Notes { get; set; } = string.Empty;
        }

        private sealed class AiRecommendationGridRow
        {
            public int PropertyId { get; set; }
            public string MatchScoreText { get; set; } = string.Empty;
            public string Title { get; set; } = string.Empty;
            public string PropertyTypeText { get; set; } = string.Empty;
            public string ListingTypeText { get; set; } = string.Empty;
            public decimal Price { get; set; }
            public double AreaSqm { get; set; }
            public string RoomCount { get; set; } = string.Empty;
            public string Location { get; set; } = string.Empty;
            public string Reason { get; set; } = string.Empty;
        }

        #endregion
    }
}
