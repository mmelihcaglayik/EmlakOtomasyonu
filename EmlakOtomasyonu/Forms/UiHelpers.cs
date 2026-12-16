using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Views.Grid;
using EmlakOtomasyonu.Entities;

namespace EmlakOtomasyonu.Forms
{
    /// <summary>
    /// ComboBox ve LookUp kontrolleri için değer + Türkçe görünen metin çifti.
    /// </summary>
    public sealed class LookupItem<T>
    {
        public T Value { get; }
        public string DisplayText { get; }

        public LookupItem(T value, string displayText)
        {
            Value = value;
            DisplayText = displayText;
        }

        public override string ToString() => DisplayText;
    }

    /// <summary>
    /// Enum değerlerini Türkçe metinlere çeviren ve DevExpress kontrollerini standartlaştıran yardımcı sınıf.
    /// </summary>
    public static class UiHelpers
    {
        public static string ToTurkish(this PropertyType type) => type switch
        {
            PropertyType.Daire => "Daire",
            PropertyType.Villa => "Villa",
            PropertyType.Arsa => "Arsa",
            PropertyType.Isyeri => "İşyeri",
            _ => type.ToString()
        };

        public static string ToTurkish(this ListingType type) => type switch
        {
            ListingType.Satilik => "Satılık",
            ListingType.Kiralik => "Kiralık",
            _ => type.ToString()
        };

        public static string ToTurkish(this PropertyStatus status) => status switch
        {
            PropertyStatus.Aktif => "Aktif",
            PropertyStatus.Satildi => "Satıldı",
            PropertyStatus.Kiralandi => "Kiralandı",
            _ => status.ToString()
        };

        public static string ToTurkish(this CustomerType type) => type switch
        {
            CustomerType.Alici => "Alıcı",
            CustomerType.Satici => "Satıcı",
            CustomerType.Kiraci => "Kiracı",
            _ => type.ToString()
        };

        public static string ToTurkish(this AppointmentStatus status) => status switch
        {
            AppointmentStatus.Planlandi => "Planlandı",
            AppointmentStatus.Tamamlandi => "Tamamlandı",
            AppointmentStatus.Iptal => "İptal",
            _ => status.ToString()
        };

        public static void PopulateComboBox<T>(ComboBoxEdit comboBox, IEnumerable<LookupItem<T>> items, int selectedIndex = 0)
        {
            comboBox.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            comboBox.Properties.Items.BeginUpdate();
            try
            {
                comboBox.Properties.Items.Clear();
                foreach (var item in items)
                {
                    comboBox.Properties.Items.Add(item);
                }
            }
            finally
            {
                comboBox.Properties.Items.EndUpdate();
            }

            if (comboBox.Properties.Items.Count > 0 && selectedIndex >= 0 && selectedIndex < comboBox.Properties.Items.Count)
            {
                comboBox.SelectedIndex = selectedIndex;
            }
        }

        public static T? GetSelectedValue<T>(ComboBoxEdit comboBox)
        {
            if (comboBox.SelectedItem is LookupItem<T> item)
            {
                return item.Value;
            }

            return default;
        }

        public static void SelectComboValue<T>(ComboBoxEdit comboBox, T value)
        {
            for (int i = 0; i < comboBox.Properties.Items.Count; i++)
            {
                if (comboBox.Properties.Items[i] is LookupItem<T> item &&
                    EqualityComparer<T>.Default.Equals(item.Value, value))
                {
                    comboBox.SelectedIndex = i;
                    return;
                }
            }
        }

        public static void ConfigureReadOnlyGridView(GridView view)
        {
            view.OptionsBehavior.Editable = false;
            view.OptionsBehavior.ReadOnly = true;
            view.OptionsView.ShowGroupPanel = false;
            view.OptionsView.ShowIndicator = false;
            view.OptionsView.EnableAppearanceEvenRow = true;
            view.OptionsView.ColumnAutoWidth = true;
            view.OptionsSelection.EnableAppearanceFocusedCell = false;
            view.FocusRectStyle = DrawFocusRectStyle.RowFocus;
            view.RowHeight = 30;
            view.ColumnPanelRowHeight = 34;
            view.Appearance.HeaderPanel.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            view.Appearance.HeaderPanel.Options.UseFont = true;
            view.Appearance.Row.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            view.Appearance.Row.Options.UseFont = true;
            view.OptionsView.ShowFooter = true;
            view.OptionsFind.AlwaysVisible = false;
        }

        public static LabelControl CreateFieldLabel(string text)
        {
            return new LabelControl
            {
                Text = text,
                Appearance =
                {
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    TextOptions = { VAlignment = VertAlignment.Center }
                },
                AutoSizeMode = LabelAutoSizeMode.None,
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 0, 8, 0)
            };
        }
    }
}
