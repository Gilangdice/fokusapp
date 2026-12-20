using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace FokusApp.Services
{
    public static class PrayerAlarmSettingsStore
    {
        private static readonly string RootFolderPath =
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "FokusApp",
                "users");

        private static string GetFilePath()
        {
            int userId = UserSession.IsAuthenticated ? UserSession.CurrentUserId : 1;
            string userFolder = Path.Combine(RootFolderPath, $"user_{userId}");
            return Path.Combine(userFolder, "prayer-alarm-settings.json");
        }

        public static Dictionary<string, bool> Load()
        {
            try
            {
                string filePath = GetFilePath();
                if (!File.Exists(filePath))
                    return CreateDefaultSettings();

                string json = File.ReadAllText(filePath);

                return JsonSerializer.Deserialize<Dictionary<string, bool>>(json)
                       ?? CreateDefaultSettings();
            }
            catch
            {
                return CreateDefaultSettings();
            }
        }

        public static void Save(Dictionary<string, bool> settings)
        {
            string filePath = GetFilePath();
            string? dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            string json = JsonSerializer.Serialize(
                settings,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            File.WriteAllText(filePath, json);
        }

        private static Dictionary<string, bool> CreateDefaultSettings()
        {
            return new Dictionary<string, bool>
            {
                ["Subuh"] = false,
                ["Dzuhur"] = false,
                ["Ashar"] = false,
                ["Maghrib"] = false,
                ["Isya"] = false
            };
        }
    }
}