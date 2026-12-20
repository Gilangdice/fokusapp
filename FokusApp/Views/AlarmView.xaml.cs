using FokusApp.Services;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace FokusApp.Views
{
    public partial class AlarmView : UserControl
    {
        private static readonly HttpClient client = CreateHttpClient();

        private bool _isRestoring = false;
        private string _draftSoundPath = "";

        public AlarmView()
        {
            InitializeComponent();

            Loaded += AlarmView_Loaded;

            ProvinceComboBox.SelectionChanged += ProvinceComboBox_SelectionChanged;
            RegencyComboBox.SelectionChanged += RegencyComboBox_SelectionChanged;
            DistrictComboBox.SelectionChanged += DistrictComboBox_SelectionChanged;

            LoadPrayerTimesButton.Click += LoadPrayerTimesButton_Click;
            SaveAlarmSettingsButton.Click += SaveAlarmSettingsButton_Click;
        }

        private static HttpClient CreateHttpClient()
        {
            var httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(10)
            };
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) FokusApp/1.0");
            httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            return httpClient;
        }

        private async void AlarmView_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadProvinces();
            await RestoreSavedLocation();
            LoadAlarmSettings();
            RefreshCustomAlarmList();
        }

        private sealed class WilayahPagedResponse
        {
            [JsonPropertyName("status")]
            public string Status { get; set; } = string.Empty;

            [JsonPropertyName("message")]
            public string Message { get; set; } = string.Empty;

            [JsonPropertyName("data")]
            public List<WilayahItem> Data { get; set; } = new List<WilayahItem>();

            [JsonPropertyName("meta")]
            public WilayahMeta? Meta { get; set; }
        }

        private sealed class WilayahMeta
        {
            [JsonPropertyName("page")]
            public int Page { get; set; }

            [JsonPropertyName("limit")]
            public int Limit { get; set; }

            [JsonPropertyName("total")]
            public int Total { get; set; }

            [JsonPropertyName("totalPages")]
            public int TotalPages { get; set; }
        }

        private async Task<List<WilayahItem>> TryFetchAllPagesAsync(string baseEndpoint)
        {
            try
            {
                var allItems = new List<WilayahItem>();
                int page = 1;
                int totalPages = 1;

                do
                {
                    string separator = baseEndpoint.Contains('?') ? "&" : "?";
                    string url = $"{baseEndpoint}{separator}page={page}&limit=100";

                    string response = await client.GetStringAsync(url);
                    var parsed = JsonSerializer.Deserialize<WilayahPagedResponse>(
                        response,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    if (parsed?.Data != null && parsed.Data.Count > 0)
                    {
                        allItems.AddRange(parsed.Data);
                    }

                    if (parsed?.Meta != null && parsed.Meta.TotalPages > 0)
                    {
                        totalPages = parsed.Meta.TotalPages;
                    }
                    else
                    {
                        break;
                    }

                    page++;
                } while (page <= totalPages);

                return allItems
                    .Where(x => !string.IsNullOrWhiteSpace(x.Code) && !string.IsNullOrWhiteSpace(x.Name))
                    .GroupBy(x => x.Code)
                    .Select(g => g.First())
                    .ToList();
            }
            catch
            {
                return new List<WilayahItem>();
            }
        }

        private async Task LoadProvinces()
        {
            ProvinceComboBox.IsEnabled = false;
            RegencyComboBox.IsEnabled = false;
            DistrictComboBox.IsEnabled = false;
            LoadPrayerTimesButton.IsEnabled = false;

            var items = await TryFetchAllPagesAsync("https://wilayah.web.id/api/provinces");
            if (items.Count == 0)
            {
                items = PrayerScheduleRefreshService.GetFallbackProvinces();
            }

            ProvinceComboBox.ItemsSource = items;
            ProvinceComboBox.DisplayMemberPath = nameof(WilayahItem.Name);
            ProvinceComboBox.SelectedValuePath = nameof(WilayahItem.Code);
            ProvinceComboBox.IsEnabled = items.Count > 0;
        }

        private async Task<bool> LoadRegencies(string provinceCode)
        {
            var items = await TryFetchAllPagesAsync($"https://wilayah.web.id/api/regencies/{provinceCode}");
            if (items.Count == 0)
            {
                items = PrayerScheduleRefreshService.GetFallbackRegencies(provinceCode);
            }

            if (items.Count == 0)
                return false;

            RegencyComboBox.ItemsSource = items;
            RegencyComboBox.DisplayMemberPath = nameof(WilayahItem.Name);
            RegencyComboBox.SelectedValuePath = nameof(WilayahItem.Code);
            RegencyComboBox.IsEnabled = true;

            return true;
        }

        private async Task<bool> LoadDistricts(string regencyCode)
        {
            var items = await TryFetchAllPagesAsync($"https://wilayah.web.id/api/districts/{regencyCode}");
            if (items.Count == 0)
            {
                items = PrayerScheduleRefreshService.GetFallbackDistricts(regencyCode);
            }

            if (items.Count == 0)
                return false;

            DistrictComboBox.ItemsSource = items;
            DistrictComboBox.DisplayMemberPath = nameof(WilayahItem.Name);
            DistrictComboBox.SelectedValuePath = nameof(WilayahItem.Code);
            DistrictComboBox.IsEnabled = true;

            return true;
        }

        private async void ProvinceComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isRestoring || ProvinceComboBox.SelectedValue == null)
                return;

            string provinceCode = ProvinceComboBox.SelectedValue.ToString()!;

            RegencyComboBox.ItemsSource = null;
            DistrictComboBox.ItemsSource = null;
            RegencyComboBox.IsEnabled = false;
            DistrictComboBox.IsEnabled = false;
            LoadPrayerTimesButton.IsEnabled = false;

            await LoadRegencies(provinceCode);
        }

        private async void RegencyComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isRestoring || RegencyComboBox.SelectedValue == null)
                return;

            string regencyCode = RegencyComboBox.SelectedValue.ToString()!;

            DistrictComboBox.ItemsSource = null;
            DistrictComboBox.IsEnabled = false;
            LoadPrayerTimesButton.IsEnabled = false;

            await LoadDistricts(regencyCode);
        }

        private void DistrictComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isRestoring)
                return;

            LoadPrayerTimesButton.IsEnabled = DistrictComboBox.SelectedValue != null;
        }

        private async Task RestoreSavedLocation()
        {
            var saved = PrayerScheduleStore.Load();
            if (saved == null || string.IsNullOrEmpty(saved.ProvinceCode))
                return;

            try
            {
                _isRestoring = true;

                ProvinceComboBox.SelectedValue = saved.ProvinceCode;
                if (!await LoadRegencies(saved.ProvinceCode))
                    return;

                RegencyComboBox.SelectedValue = saved.RegencyCode;
                if (!await LoadDistricts(saved.RegencyCode))
                    return;

                DistrictComboBox.SelectedValue = saved.DistrictCode;
                LoadPrayerTimesButton.IsEnabled = DistrictComboBox.SelectedValue != null;

                if (ProvinceComboBox.SelectedItem is WilayahItem province &&
                    RegencyComboBox.SelectedItem is WilayahItem regency &&
                    DistrictComboBox.SelectedItem is WilayahItem district)
                {
                    SelectedLocationText.Text = $"{district.Name}, {regency.Name}, {province.Name}";
                }

                ShowSavedTimings(saved);

                if (saved.ScheduleDate != DateTime.Now.ToString("yyyy-MM-dd"))
                {
                    var refreshed = await PrayerScheduleRefreshService.RefreshAsync();
                    if (refreshed != null)
                        ShowSavedTimings(refreshed);
                }
            }
            catch
            {
                // Abaikan jika gagal restore lokasi lama
            }
            finally
            {
                _isRestoring = false;
            }
        }

        private void ShowSavedTimings(PrayerScheduleData saved)
        {
            FajrText.Text = FormatTime(saved.Fajr);
            DhuhrText.Text = FormatTime(saved.Dhuhr);
            AsrText.Text = FormatTime(saved.Asr);
            MaghribText.Text = FormatTime(saved.Maghrib);
            IshaText.Text = FormatTime(saved.Isha);
        }

        private async void LoadPrayerTimesButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadPrayerTimesAsync();
        }

        private Task LoadPrayerTimesAsync()
        {
            var province = ProvinceComboBox.SelectedItem as WilayahItem;
            var regency = RegencyComboBox.SelectedItem as WilayahItem;
            var district = DistrictComboBox.SelectedItem as WilayahItem;

            if (province == null || regency == null || district == null)
                return Task.CompletedTask;

            try
            {
                LoadPrayerTimesButton.IsEnabled = false;
                LoadPrayerTimesButton.Content = "Memuat...";

                var schedule = PrayerScheduleRefreshService.CalculateSchedule(
                    DateTime.Now,
                    province.Code,
                    province.Name,
                    regency.Code,
                    regency.Name,
                    district.Code,
                    district.Name);

                PrayerScheduleStore.Save(schedule);
                ShowSavedTimings(schedule);

                SelectedLocationText.Text = $"{district.Name}, {regency.Name}, {province.Name}";

                MessageBox.Show(
                    "Jadwal salat berhasil diperbarui dan disimpan.",
                    "Berhasil",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Gagal menghitung jadwal salat.\n\n" + ex.Message,
                    "Kesalahan",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                LoadPrayerTimesButton.Content = "Tampilkan Jadwal";
                LoadPrayerTimesButton.IsEnabled = DistrictComboBox.SelectedValue != null;
            }

            return Task.CompletedTask;
        }

        private void LoadAlarmSettings()
        {
            var settings = PrayerAlarmSettingsStore.Load();

            FajrAlarmCheckBox.IsChecked = settings.GetValueOrDefault("Subuh", false);
            DhuhrAlarmCheckBox.IsChecked = settings.GetValueOrDefault("Dzuhur", false);
            AsrAlarmCheckBox.IsChecked = settings.GetValueOrDefault("Ashar", false);
            MaghribAlarmCheckBox.IsChecked = settings.GetValueOrDefault("Maghrib", false);
            IshaAlarmCheckBox.IsChecked = settings.GetValueOrDefault("Isya", false);
        }

        private Dictionary<string, bool> GetEnabledAlarms()
        {
            return new Dictionary<string, bool>
            {
                ["Subuh"] = FajrAlarmCheckBox.IsChecked == true,
                ["Dzuhur"] = DhuhrAlarmCheckBox.IsChecked == true,
                ["Ashar"] = AsrAlarmCheckBox.IsChecked == true,
                ["Maghrib"] = MaghribAlarmCheckBox.IsChecked == true,
                ["Isya"] = IshaAlarmCheckBox.IsChecked == true
            };
        }

        private void SaveAlarmSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            var settings = GetEnabledAlarms();

            try
            {
                PrayerAlarmSettingsStore.Save(settings);

                PrayerScheduleData? schedule = PrayerScheduleStore.Load();

                if (schedule == null)
                {
                    MessageBox.Show(
                        "Pilihan alarm berhasil disimpan, tetapi jadwal salat belum tersedia.\n\nSilakan tampilkan jadwal salat terlebih dahulu.",
                        "Jadwal Belum Tersedia",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                PrayerAlarmScheduler.SyncPrayerAlarms(schedule, settings);
                PrayerAlarmScheduler.RegisterDailyRefresh();

                MessageBox.Show(
                    "Pengaturan alarm berhasil disimpan!\n\n" +
                    "Alarm yang dipilih sudah didaftarkan ke Windows.\n" +
                    "Jadwal salat akan diperbarui otomatis setiap hari pukul 00.05.",
                    "Berhasil",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Pengaturan tersimpan, tetapi pendaftaran alarm mengalami kendala.\n\n" + ex.Message,
                    "Kesalahan Alarm",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private string FormatTime(string time)
        {
            if (string.IsNullOrWhiteSpace(time))
                return "--:--";

            return time.Trim().Split(' ')[0];
        }

        // --- Fitur Alarm Kustom (Pilih Audio Dulu -> Set Alarm) ---

        private void PickDraftSoundButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Pilih Suara Alarm",
                Filter = "File Audio (*.mp3;*.wav)|*.mp3;*.wav"
            };

            if (dialog.ShowDialog() == true)
            {
                _draftSoundPath = dialog.FileName;
                SelectedDraftSoundText.Text = $"Suara: {Path.GetFileName(_draftSoundPath)}";
                SelectedDraftSoundText.ToolTip = _draftSoundPath;
            }
        }

        private void AddCustomAlarmButton_Click(object sender, RoutedEventArgs e)
        {
            string rawTime = CustomTimeInput.Text.Trim();
            string label = CustomLabelInput.Text.Trim();

            if (!TimeSpan.TryParseExact(rawTime, @"hh\:mm", null, out _))
            {
                MessageBox.Show(
                    "Format jam harus HH:mm (contoh: 07:30 atau 21:05).",
                    "Format Salah",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                CustomAlarmService.Instance.AddAlarm(rawTime, label);

                if (!string.IsNullOrWhiteSpace(_draftSoundPath))
                {
                    var newlyAdded = CustomAlarmService.Instance.Alarms
                        .FindLast(a => a.Time == rawTime);
                    if (newlyAdded != null)
                    {
                        CustomAlarmService.Instance.UpdateAlarmSound(newlyAdded.Id, _draftSoundPath);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Gagal menyimpan alarm ke database:\n" + ex.Message,
                    "FokusApp - Database",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            _draftSoundPath = "";
            SelectedDraftSoundText.Text = "Suara: Default";
            SelectedDraftSoundText.ToolTip = null;
            CustomLabelInput.Clear();

            RefreshCustomAlarmList();
        }

        private void RefreshCustomAlarmList()
        {
            CustomAlarmListPanel.Children.Clear();

            var alarms = CustomAlarmService.Instance.Alarms;
            if (alarms.Count == 0)
            {
                CustomAlarmListPanel.Children.Add(new TextBlock
                {
                    Text = "Belum ada alarm kustom.",
                    FontSize = 13,
                    Opacity = 0.6,
                    Margin = new Thickness(0, 6, 0, 0)
                });
                return;
            }

            foreach (var alarm in alarms)
            {
                var row = new Grid { Margin = new Thickness(0, 0, 0, 8) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                string soundName = string.IsNullOrWhiteSpace(alarm.SoundPath)
                    ? "Default"
                    : Path.GetFileName(alarm.SoundPath);

                var cb = new CheckBox
                {
                    Content = $"{alarm.Time}  —  {alarm.Label} ({soundName})",
                    IsChecked = alarm.IsEnabled,
                    FontSize = 14,
                    VerticalAlignment = VerticalAlignment.Center
                };
                cb.Checked += (_, _) => SafeUpdateAlarm(() => CustomAlarmService.Instance.ToggleAlarm(alarm.Id, true));
                cb.Unchecked += (_, _) => SafeUpdateAlarm(() => CustomAlarmService.Instance.ToggleAlarm(alarm.Id, false));

                var soundBtn = new Button
                {
                    Content = "🎵",
                    Width = 30,
                    Height = 28,
                    Margin = new Thickness(8, 0, 0, 0),
                    ToolTip = $"Ganti suara alarm (Saat ini: {soundName})"
                };
                soundBtn.Click += (_, _) =>
                {
                    var dialog = new OpenFileDialog
                    {
                        Title = "Pilih Suara Alarm",
                        Filter = "File Audio (*.mp3;*.wav)|*.mp3;*.wav"
                    };

                    if (dialog.ShowDialog() == true)
                    {
                        SafeUpdateAlarm(() => CustomAlarmService.Instance.UpdateAlarmSound(alarm.Id, dialog.FileName));
                        RefreshCustomAlarmList();
                    }
                };

                var deleteBtn = new Button
                {
                    Content = "✕",
                    Width = 28,
                    Height = 28,
                    Margin = new Thickness(6, 0, 0, 0),
                    ToolTip = "Hapus alarm"
                };
                deleteBtn.Click += (_, _) =>
                {
                    SafeUpdateAlarm(() => CustomAlarmService.Instance.DeleteAlarm(alarm.Id));
                    RefreshCustomAlarmList();
                };

                Grid.SetColumn(cb, 0);
                Grid.SetColumn(soundBtn, 1);
                Grid.SetColumn(deleteBtn, 2);

                row.Children.Add(cb);
                row.Children.Add(soundBtn);
                row.Children.Add(deleteBtn);

                CustomAlarmListPanel.Children.Add(row);
            }
        }

        private static void SafeUpdateAlarm(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Gagal memperbarui alarm di database:\n" + ex.Message,
                    "FokusApp - Database",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }
    }
}