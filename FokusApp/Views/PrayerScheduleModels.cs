using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FokusApp.Views
{
    // Penyimpanan jadwal salat
    public static class PrayerScheduleStore
    {
        private static readonly string FolderPath =
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "FokusApp");

        private static readonly string FilePath =
            Path.Combine(FolderPath, "prayer-schedule.json");

        public static void Save(PrayerScheduleData data)
        {
            Directory.CreateDirectory(FolderPath);

            string json = JsonSerializer.Serialize(
                data,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            File.WriteAllText(FilePath, json);
        }

        public static PrayerScheduleData? Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                    return null;

                string json = File.ReadAllText(FilePath);

                return JsonSerializer.Deserialize<PrayerScheduleData>(json);
            }
            catch
            {
                return null;
            }
        }
    }

    // Model jadwal salat
    public class PrayerScheduleData
    {
        public string ProvinceCode { get; set; } = string.Empty;
        public string ProvinceName { get; set; } = string.Empty;

        public string RegencyCode { get; set; } = string.Empty;
        public string RegencyName { get; set; } = string.Empty;

        public string DistrictCode { get; set; } = string.Empty;
        public string DistrictName { get; set; } = string.Empty;

        public string ScheduleDate { get; set; } = string.Empty;

        public string Fajr { get; set; } = "--:--";
        public string Dhuhr { get; set; } = "--:--";
        public string Asr { get; set; } = "--:--";
        public string Maghrib { get; set; } = "--:--";
        public string Isha { get; set; } = "--:--";
    }

    public class WilayahItem
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }

    public class EquranListResponse
    {
        [JsonPropertyName("code")]
        public int Code { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        [JsonPropertyName("data")]
        public List<string> Data { get; set; } = new List<string>();
    }

    public class EquranScheduleResponse
    {
        [JsonPropertyName("code")]
        public int Code { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        [JsonPropertyName("data")]
        public EquranScheduleData? Data { get; set; }
    }

    public class EquranScheduleData
    {
        [JsonPropertyName("provinsi")]
        public string Provinsi { get; set; } = string.Empty;

        [JsonPropertyName("kabkota")]
        public string KabKota { get; set; } = string.Empty;

        [JsonPropertyName("bulan")]
        public int Bulan { get; set; }

        [JsonPropertyName("tahun")]
        public int Tahun { get; set; }

        [JsonPropertyName("jadwal")]
        public List<EquranDailyJadwal> Jadwal { get; set; } = new List<EquranDailyJadwal>();
    }

    public class EquranDailyJadwal
    {
        [JsonPropertyName("tanggal")]
        public int Tanggal { get; set; }

        [JsonPropertyName("subuh")]
        public string Subuh { get; set; } = string.Empty;

        [JsonPropertyName("dzuhur")]
        public string Dzuhur { get; set; } = string.Empty;

        [JsonPropertyName("ashar")]
        public string Ashar { get; set; } = string.Empty;

        [JsonPropertyName("maghrib")]
        public string Maghrib { get; set; } = string.Empty;

        [JsonPropertyName("isya")]
        public string Isya { get; set; } = string.Empty;
    }
}