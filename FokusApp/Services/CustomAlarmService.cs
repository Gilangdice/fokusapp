using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Media;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Data.SqlClient;

namespace FokusApp.Services
{
    public class CustomAlarmItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Time { get; set; } = "07:00"; // Format HH:mm
        public string Label { get; set; } = "Alarm";
        public bool IsEnabled { get; set; } = true;
        public string LastTriggeredDate { get; set; } = "";
        public string SoundPath { get; set; } = ""; // Kosong = suara default Windows
    }

    public class CustomAlarmService
    {
        public static CustomAlarmService Instance { get; } = new();

        private static string ConnStr => Database.ConnectionString;

        private static int CurrentUserId =>
            UserSession.IsAuthenticated ? UserSession.CurrentUserId : 1;

        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
        private readonly MediaPlayer _player = new();

        public List<CustomAlarmItem> Alarms { get; private set; } = new();
        public event Action? AlarmsChanged;

        private CustomAlarmService()
        {
            LoadFromDb();

            UserSession.SessionChanged += OnSessionChanged;

            _timer.Tick += Timer_Tick;
            _timer.Start();
        }

        private void OnSessionChanged()
        {
            Application.Current?.Dispatcher.Invoke(() =>
            {
                _player.Stop();
                LoadFromDb();
                AlarmsChanged?.Invoke();
            });
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            var now = DateTime.Now;
            string currentTime = now.ToString("HH:mm");
            string today = now.ToString("yyyy-MM-dd");

            foreach (var alarm in Alarms.Where(a => a.IsEnabled))
            {
                if (alarm.Time == currentTime && alarm.LastTriggeredDate != today)
                {
                    alarm.LastTriggeredDate = today;
                    try { UpdateAlarmInDb(alarm, CurrentUserId); } catch { }

                    PlaySound(alarm.SoundPath);

                    MessageBox.Show(
                        $"Waktunya: {alarm.Label}\nPukul {alarm.Time}",
                        "Alarm FokusApp",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    // Stop audio begitu user klik OK
                    _player.Stop();
                }
            }
        }

        private void PlaySound(string soundPath)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(soundPath) && File.Exists(soundPath))
                {
                    _player.Stop();
                    _player.Open(new Uri(soundPath));
                    _player.Play();
                    return;
                }
            }
            catch { }

            // Fallback kalau file belum dipilih atau terhapus
            SystemSounds.Exclamation.Play();
        }

        public void AddAlarm(string time, string label)
        {
            int userId = CurrentUserId;

            var item = new CustomAlarmItem
            {
                Id = Guid.NewGuid().ToString("N"),
                Time = time.Trim(),
                Label = string.IsNullOrWhiteSpace(label) ? "Alarm" : label.Trim(),
                IsEnabled = true,
                LastTriggeredDate = "",
                SoundPath = ""
            };

            InsertAlarmToDb(item, userId);
            LoadFromDb();
            AlarmsChanged?.Invoke();
        }

        public void UpdateAlarmSound(string id, string soundPath)
        {
            var item = Alarms.FirstOrDefault(a => a.Id == id);
            if (item == null) return;

            item.SoundPath = soundPath ?? "";
            UpdateAlarmInDb(item, CurrentUserId);
            AlarmsChanged?.Invoke();
        }

        public void ToggleAlarm(string id, bool isEnabled)
        {
            var item = Alarms.FirstOrDefault(a => a.Id == id);
            if (item == null) return;

            item.IsEnabled = isEnabled;
            if (isEnabled) item.LastTriggeredDate = "";
            UpdateAlarmInDb(item, CurrentUserId);
        }

        public void DeleteAlarm(string id)
        {
            DeleteAlarmFromDb(id, CurrentUserId);
            Alarms.RemoveAll(a => a.Id == id);
            AlarmsChanged?.Invoke();
        }

        private void LoadFromDb()
        {
            try
            {
                var list = new List<CustomAlarmItem>();

                using var conn = new SqlConnection(ConnStr);
                conn.Open();

                using var cmd = new SqlCommand("dbo.usp_CustomAlarms_GetAll", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = CurrentUserId;

                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    list.Add(new CustomAlarmItem
                    {
                        Id = reader.GetString(reader.GetOrdinal("alarm_key")),
                        Time = reader.GetString(reader.GetOrdinal("alarm_time")),
                        Label = reader.GetString(reader.GetOrdinal("label")),
                        IsEnabled = reader.GetBoolean(reader.GetOrdinal("is_enabled")),
                        SoundPath = reader.IsDBNull(reader.GetOrdinal("sound_path"))
                            ? ""
                            : reader.GetString(reader.GetOrdinal("sound_path")),
                        LastTriggeredDate = reader.IsDBNull(reader.GetOrdinal("last_triggered_date"))
                            ? ""
                            : reader.GetString(reader.GetOrdinal("last_triggered_date"))
                    });
                }

                Alarms = list.OrderBy(a => a.Time).ToList();
            }
            catch
            {
                Alarms = new();
            }
        }

        private static void InsertAlarmToDb(CustomAlarmItem item, int userId)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();

            using var cmd = new SqlCommand("dbo.usp_CustomAlarms_Insert", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            cmd.Parameters.Add("@AlarmKey", SqlDbType.NVarChar, 64).Value = item.Id;
            cmd.Parameters.Add("@AlarmTime", SqlDbType.NVarChar, 10).Value = item.Time;
            cmd.Parameters.Add("@Label", SqlDbType.NVarChar, 100).Value = item.Label;
            cmd.Parameters.Add("@IsEnabled", SqlDbType.Bit).Value = item.IsEnabled;
            cmd.Parameters.Add("@SoundPath", SqlDbType.NVarChar, 500).Value = item.SoundPath ?? "";

            cmd.ExecuteNonQuery();
        }

        private static void UpdateAlarmInDb(CustomAlarmItem item, int userId)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();

            using var cmd = new SqlCommand("dbo.usp_CustomAlarms_Update", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            cmd.Parameters.Add("@AlarmKey", SqlDbType.NVarChar, 64).Value = item.Id;
            cmd.Parameters.Add("@AlarmTime", SqlDbType.NVarChar, 10).Value = item.Time;
            cmd.Parameters.Add("@Label", SqlDbType.NVarChar, 100).Value = item.Label;
            cmd.Parameters.Add("@IsEnabled", SqlDbType.Bit).Value = item.IsEnabled;
            cmd.Parameters.Add("@SoundPath", SqlDbType.NVarChar, 500).Value = item.SoundPath ?? "";
            cmd.Parameters.Add("@LastTriggeredDate", SqlDbType.NVarChar, 20).Value = item.LastTriggeredDate ?? "";

            cmd.ExecuteNonQuery();
        }

        private static void DeleteAlarmFromDb(string id, int userId)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();

            using var cmd = new SqlCommand("dbo.usp_CustomAlarms_Delete", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            cmd.Parameters.Add("@AlarmKey", SqlDbType.NVarChar, 64).Value = id;

            cmd.ExecuteNonQuery();
        }
    }
}