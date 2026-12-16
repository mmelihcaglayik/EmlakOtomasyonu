using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using EmlakOtomasyonu.DataAccess;

namespace EmlakOtomasyonu
{
    internal static class Program
    {
        /// <summary>
        /// Uygulamanın ana giriş noktası.
        /// </summary>
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            ApplyModernTheme();
            InitializeDatabase();

            Application.Run(new Form1());
        }

        private static void ApplyModernTheme()
        {
            try
            {
                WindowsFormsSettings.LoadApplicationSettings();
                UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);
            }
            catch
            {
                try
                {
                    UserLookAndFeel.Default.SetSkinStyle("The Bezier");
                }
                catch
                {
                    // Tema yüklenemezse varsayılan tema ile devam et.
                }
            }
        }

        private static void InitializeDatabase()
        {
            try
            {
                DbInitializer.Initialize();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(
                    $"Veritabanı başlatılırken bir hata oluştu:\n{ex.Message}",
                    "Veritabanı Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
