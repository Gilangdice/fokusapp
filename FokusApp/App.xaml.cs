using System;
using System.Windows;
using FokusApp.Services;
using FokusApp.Views;

namespace FokusApp
{
    public partial class App : Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            DispatcherUnhandledException += (_, args) =>
            {
                MessageBox.Show(
                    "Terjadi error tak terduga saat menjalankan FokusApp:\n\n" +
                    args.Exception.Message,
                    "FokusApp - Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                args.Handled = true;
            };

            ShutdownMode = ShutdownMode.OnMainWindowClose;

            // Jalankan notifikasi alarm salat
            if (e.Args.Length >= 2 &&
                e.Args[0].Equals("--alarm", StringComparison.OrdinalIgnoreCase))
            {
                string prayerName = e.Args[1];

                var alarmWindow = new AlarmNotificationWindow(prayerName);

                MainWindow = alarmWindow;
                alarmWindow.ShowDialog();

                return;
            }

            // Perbarui jadwal salat secara otomatis
            if (e.Args.Length >= 1 &&
                e.Args[0].Equals("--refresh", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var schedule =
                        await PrayerScheduleRefreshService.RefreshAsync();

                    if (schedule != null)
                    {
                        var settings = PrayerAlarmSettingsStore.Load();

                        PrayerAlarmScheduler.SyncPrayerAlarms(
                            schedule,
                            settings);

                        PrayerAlarmScheduler.RegisterDailyRefresh();
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(
                        "Gagal memperbarui jadwal salat: " + ex.Message);
                }

                Shutdown();
                return;
            }

            // Jalankan aplikasi seperti biasa
            try
            {
                ThemeService.LoadTheme();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Gagal memuat tema: " + ex.Message);
            }

            try
            {
                Database.Init();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Koneksi ke database SQL Server LocalDB gagal.\n" +
                    "Pastikan SQL Server Express LocalDB terpasang di komputer ini.\n\n" +
                    "Detail error:\n" + ex.Message,
                    "FokusApp - Koneksi Database Gagal",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }

            var splashWindow = new SplashWindow();
            MainWindow = splashWindow;
            splashWindow.Show();
        }
    }
}