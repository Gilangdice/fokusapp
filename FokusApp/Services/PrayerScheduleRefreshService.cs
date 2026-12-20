using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FokusApp.Views;

namespace FokusApp.Services
{
    public class WilayahKoordinat
    {
        public string ProvinceCode { get; set; } = string.Empty;
        public string ProvinceName { get; set; } = string.Empty;
        public string RegencyCode { get; set; } = string.Empty;
        public string RegencyName { get; set; } = string.Empty;
        public List<string> Districts { get; set; } = new List<string>();
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double TimeZoneOffset { get; set; }
    }

    public static class PrayerScheduleRefreshService
    {
        private static readonly List<WilayahKoordinat> PresetWilayah = new List<WilayahKoordinat>
        {
            new WilayahKoordinat
            {
                ProvinceCode = "31", ProvinceName = "DKI Jakarta",
                RegencyCode = "3171", RegencyName = "Kota Jakarta Pusat",
                Districts = new List<string> { "Menteng", "Tanah Abang", "Gambir", "Senen", "Kemayoran" },
                Latitude = -6.1862, Longitude = 106.8341, TimeZoneOffset = 7
            },
            new WilayahKoordinat
            {
                ProvinceCode = "31", ProvinceName = "DKI Jakarta",
                RegencyCode = "3172", RegencyName = "Kota Jakarta Utara",
                Districts = new List<string> { "Koja", "Tanjung Priok", "Kelapa Gading", "Penjaringan" },
                Latitude = -6.1214, Longitude = 106.9006, TimeZoneOffset = 7
            },
            new WilayahKoordinat
            {
                ProvinceCode = "31", ProvinceName = "DKI Jakarta",
                RegencyCode = "3173", RegencyName = "Kota Jakarta Barat",
                Districts = new List<string> { "Kebon Jeruk", "Cengkareng", "Grogol Petamburan", "Palmerah" },
                Latitude = -6.1683, Longitude = 106.7588, TimeZoneOffset = 7
            },
            new WilayahKoordinat
            {
                ProvinceCode = "31", ProvinceName = "DKI Jakarta",
                RegencyCode = "3174", RegencyName = "Kota Jakarta Selatan",
                Districts = new List<string> { "Kebayoran Baru", "Pasar Minggu", "Tebet", "Cilandak", "Pancoran" },
                Latitude = -6.2615, Longitude = 106.8106, TimeZoneOffset = 7
            },
            new WilayahKoordinat
            {
                ProvinceCode = "31", ProvinceName = "DKI Jakarta",
                RegencyCode = "3175", RegencyName = "Kota Jakarta Timur",
                Districts = new List<string> { "Cakung", "Matraman", "Jatinegara", "Duren Sawit", "Ciracas" },
                Latitude = -6.2250, Longitude = 106.9004, TimeZoneOffset = 7
            },
            new WilayahKoordinat
            {
                ProvinceCode = "32", ProvinceName = "Jawa Barat",
                RegencyCode = "3216", RegencyName = "Kabupaten Bekasi",
                Districts = new List<string> { "Babelan", "Cikarang Utara", "Cikarang Selatan", "Tambun Selatan", "Cibitung" },
                Latitude = -6.2646, Longitude = 107.1536, TimeZoneOffset = 7
            },
            new WilayahKoordinat
            {
                ProvinceCode = "32", ProvinceName = "Jawa Barat",
                RegencyCode = "3275", RegencyName = "Kota Bekasi",
                Districts = new List<string> { "Bekasi Barat", "Bekasi Timur", "Bekasi Selatan", "Bekasi Utara", "Jatiasih" },
                Latitude = -6.2383, Longitude = 106.9756, TimeZoneOffset = 7
            },
            new WilayahKoordinat
            {
                ProvinceCode = "32", ProvinceName = "Jawa Barat",
                RegencyCode = "3201", RegencyName = "Kabupaten Bogor",
                Districts = new List<string> { "Cibinong", "Cibungbulang", "Leuwisadeng", "Parung", "Cileungsi" },
                Latitude = -6.4797, Longitude = 106.8249, TimeZoneOffset = 7
            },
            new WilayahKoordinat
            {
                ProvinceCode = "32", ProvinceName = "Jawa Barat",
                RegencyCode = "3271", RegencyName = "Kota Bogor",
                Districts = new List<string> { "Bogor Tengah", "Bogor Utara", "Bogor Selatan", "Bogor Barat", "Tanah Sareal" },
                Latitude = -6.5971, Longitude = 106.8060, TimeZoneOffset = 7
            },
            new WilayahKoordinat
            {
                ProvinceCode = "32", ProvinceName = "Jawa Barat",
                RegencyCode = "3276", RegencyName = "Kota Depok",
                Districts = new List<string> { "Beji", "Pancoran Mas", "Sukmajaya", "Cinere", "Tapos" },
                Latitude = -6.4025, Longitude = 106.7942, TimeZoneOffset = 7
            },
            new WilayahKoordinat
            {
                ProvinceCode = "32", ProvinceName = "Jawa Barat",
                RegencyCode = "3273", RegencyName = "Kota Bandung",
                Districts = new List<string> { "Coblong", "Cicendo", "Bandung Wetan", "Buahbatu", "Sukajadi" },
                Latitude = -6.9175, Longitude = 107.6191, TimeZoneOffset = 7
            },
            new WilayahKoordinat
            {
                ProvinceCode = "33", ProvinceName = "Jawa Tengah",
                RegencyCode = "3374", RegencyName = "Kota Semarang",
                Districts = new List<string> { "Semarang Tengah", "Tembalang", "Banyumanik", "Pedurungan", "Semarang Barat" },
                Latitude = -6.9667, Longitude = 110.4167, TimeZoneOffset = 7
            },
            new WilayahKoordinat
            {
                ProvinceCode = "34", ProvinceName = "DI Yogyakarta",
                RegencyCode = "3471", RegencyName = "Kota Yogyakarta",
                Districts = new List<string> { "Gondokusuman", "Jetis", "Umbulharjo", "Danurejan", "Kotagede" },
                Latitude = -7.7956, Longitude = 110.3695, TimeZoneOffset = 7
            },
            new WilayahKoordinat
            {
                ProvinceCode = "35", ProvinceName = "Jawa Timur",
                RegencyCode = "3578", RegencyName = "Kota Surabaya",
                Districts = new List<string> { "Gubeng", "Wonokromo", "Sukolilo", "Rungkut", "Tegalsari" },
                Latitude = -7.2575, Longitude = 112.7521, TimeZoneOffset = 7
            },
            new WilayahKoordinat
            {
                ProvinceCode = "51", ProvinceName = "Bali",
                RegencyCode = "5171", RegencyName = "Kota Denpasar",
                Districts = new List<string> { "Denpasar Barat", "Denpasar Timur", "Denpasar Selatan", "Denpasar Utara" },
                Latitude = -8.6705, Longitude = 115.2126, TimeZoneOffset = 8
            },
            new WilayahKoordinat
            {
                ProvinceCode = "64", ProvinceName = "Kalimantan Timur",
                RegencyCode = "6471", RegencyName = "Kota Balikpapan",
                Districts = new List<string> { "Balikpapan Kota", "Balikpapan Selatan", "Balikpapan Utara", "Balikpapan Tengah" },
                Latitude = -1.2379, Longitude = 116.8529, TimeZoneOffset = 8
            },
            new WilayahKoordinat
            {
                ProvinceCode = "73", ProvinceName = "Sulawesi Selatan",
                RegencyCode = "7371", RegencyName = "Kota Makassar",
                Districts = new List<string> { "Panakkukang", "Tamalanrea", "Rappocini", "Biringkanaya", "Mamajang" },
                Latitude = -5.1477, Longitude = 119.4327, TimeZoneOffset = 8
            },
            new WilayahKoordinat
            {
                ProvinceCode = "81", ProvinceName = "Maluku",
                RegencyCode = "8171", RegencyName = "Kota Ambon",
                Districts = new List<string> { "Sirimau", "Teluk Ambon", "Baguala", "Nusaniwe" },
                Latitude = -3.6954, Longitude = 128.1814, TimeZoneOffset = 9
            },
            new WilayahKoordinat
            {
                ProvinceCode = "94", ProvinceName = "Papua",
                RegencyCode = "9471", RegencyName = "Kota Jayapura",
                Districts = new List<string> { "Jayapura Utara", "Jayapura Selatan", "Abepura", "Muara Tami" },
                Latitude = -2.5337, Longitude = 140.7181, TimeZoneOffset = 9
            }
        };

        public static List<WilayahItem> GetFallbackProvinces()
        {
            return PresetWilayah
                .GroupBy(w => new { w.ProvinceCode, w.ProvinceName })
                .Select(g => new WilayahItem { Code = g.Key.ProvinceCode, Name = g.Key.ProvinceName })
                .ToList();
        }

        public static List<WilayahItem> GetFallbackRegencies(string provinceCode)
        {
            return PresetWilayah
                .Where(w => w.ProvinceCode == provinceCode)
                .Select(w => new WilayahItem { Code = w.RegencyCode, Name = w.RegencyName })
                .ToList();
        }

        public static List<WilayahItem> GetFallbackDistricts(string regencyCode)
        {
            var loc = PresetWilayah.FirstOrDefault(w => w.RegencyCode == regencyCode)
                ?? PresetWilayah.First();

            return loc.Districts
                .Select((d, idx) => new WilayahItem { Code = $"{loc.RegencyCode}-{idx + 1:D2}", Name = d })
                .ToList();
        }

        private static WilayahKoordinat ResolveCoordinate(
            string provinceCode,
            string provinceName,
            string regencyCode,
            string regencyName)
        {
            var exact = PresetWilayah.FirstOrDefault(w =>
                w.RegencyCode == regencyCode ||
                (!string.IsNullOrWhiteSpace(regencyName) &&
                 w.RegencyName.Equals(regencyName, StringComparison.OrdinalIgnoreCase)));

            if (exact != null)
                return exact;

            var byProvince = PresetWilayah.FirstOrDefault(w =>
                w.ProvinceCode == provinceCode ||
                (!string.IsNullOrWhiteSpace(provinceName) &&
                 w.ProvinceName.Equals(provinceName, StringComparison.OrdinalIgnoreCase)));

            if (byProvince != null)
            {
                return new WilayahKoordinat
                {
                    ProvinceCode = provinceCode,
                    ProvinceName = provinceName,
                    RegencyCode = regencyCode,
                    RegencyName = regencyName,
                    Latitude = byProvince.Latitude,
                    Longitude = byProvince.Longitude,
                    TimeZoneOffset = InferTimeZoneFromProvinceCode(provinceCode)
                };
            }

            return new WilayahKoordinat
            {
                ProvinceCode = provinceCode,
                ProvinceName = provinceName,
                RegencyCode = regencyCode,
                RegencyName = regencyName,
                Latitude = -6.2088,
                Longitude = 106.8456,
                TimeZoneOffset = InferTimeZoneFromProvinceCode(provinceCode)
            };
        }

        private static double InferTimeZoneFromProvinceCode(string? provinceCode)
        {
            if (string.IsNullOrWhiteSpace(provinceCode))
                return 7.0;

            string prefix = provinceCode.Length >= 2 ? provinceCode.Substring(0, 2) : provinceCode;

            if (prefix is "81" or "82" or "91" or "92" or "93" or "94" or "95" or "96")
                return 9.0;

            if (prefix is "51" or "52" or "53" or "61" or "62" or "63" or "64" or "65" or "71" or "72" or "73" or "74" or "75" or "76")
                return 8.0;

            return 7.0;
        }

        public static PrayerScheduleData CalculateSchedule(
            DateTime date,
            string provinceCode,
            string provinceName,
            string regencyCode,
            string regencyName,
            string districtCode,
            string districtName)
        {
            var loc = ResolveCoordinate(provinceCode, provinceName, regencyCode, regencyName);

            int dayOfYear = date.DayOfYear;
            double lng = loc.Longitude;
            double lat = loc.Latitude;
            double tz = loc.TimeZoneOffset;

            double g = (2.0 * Math.PI / 365.0) * (dayOfYear - 1 + (12.0 - lng / 15.0) / 24.0);
            double eqTime = 229.18 * (0.000075
                + 0.001868 * Math.Cos(g)
                - 0.032077 * Math.Sin(g)
                - 0.014615 * Math.Cos(2 * g)
                - 0.040849 * Math.Sin(2 * g));

            double decl = 0.006918
                - 0.399912 * Math.Cos(g)
                + 0.070257 * Math.Sin(g)
                - 0.006758 * Math.Cos(2 * g)
                + 0.000907 * Math.Sin(2 * g)
                - 0.002697 * Math.Cos(3 * g)
                + 0.001480 * Math.Sin(3 * g);

            double latRad = lat * Math.PI / 180.0;
            double solarNoonHours = 12.0 + tz - (lng / 15.0) - (eqTime / 60.0);

            double HourAngle(double angleDeg)
            {
                double cosHa = -Math.Sin(latRad) * Math.Sin(decl) / (Math.Cos(latRad) * Math.Cos(decl));
                cosHa = Math.Clamp(cosHa, -1.0, 1.0);
                return Math.Acos(cosHa) * 180.0 / Math.PI / 15.0;
            }

            double shadowFactor = 1.0 + Math.Tan(Math.Abs(latRad - decl));
            double cotAsr = Math.Atan(1.0 / shadowFactor);
            double cosAsr = (Math.Sin(cotAsr) - Math.Sin(latRad) * Math.Sin(decl)) / (Math.Cos(latRad) * Math.Cos(decl));
            cosAsr = Math.Clamp(cosAsr, -1.0, 1.0);
            double asrHa = Math.Acos(cosAsr) * 180.0 / Math.PI / 15.0;

            double fajrHours = solarNoonHours - HourAngle(20.0) + (2.0 / 60.0);
            double dhuhrHours = solarNoonHours + (2.0 / 60.0);
            double asrHours = solarNoonHours + asrHa + (2.0 / 60.0);
            double maghribHours = solarNoonHours + HourAngle(0.833) + (2.0 / 60.0);
            double ishaHours = solarNoonHours + HourAngle(18.0) + (2.0 / 60.0);

            return new PrayerScheduleData
            {
                ProvinceCode = provinceCode,
                ProvinceName = provinceName,
                RegencyCode = regencyCode,
                RegencyName = regencyName,
                DistrictCode = districtCode,
                DistrictName = districtName,
                ScheduleDate = date.ToString("yyyy-MM-dd"),
                Fajr = FormatHours(fajrHours),
                Dhuhr = FormatHours(dhuhrHours),
                Asr = FormatHours(asrHours),
                Maghrib = FormatHours(maghribHours),
                Isha = FormatHours(ishaHours)
            };
        }

        private static string FormatHours(double hours)
        {
            double normalized = ((hours % 24.0) + 24.0) % 24.0;
            int totalMinutes = (int)Math.Round(normalized * 60.0);
            totalMinutes = ((totalMinutes % 1440) + 1440) % 1440;
            int hh = totalMinutes / 60;
            int mm = totalMinutes % 60;
            return $"{hh:D2}:{mm:D2}";
        }

        public static Task<PrayerScheduleData?> RefreshAsync()
        {
            PrayerScheduleData? saved = PrayerScheduleStore.Load();
            if (saved == null)
                return Task.FromResult<PrayerScheduleData?>(null);

            var updated = CalculateSchedule(
                DateTime.Now,
                saved.ProvinceCode,
                saved.ProvinceName,
                saved.RegencyCode,
                saved.RegencyName,
                saved.DistrictCode,
                saved.DistrictName);

            PrayerScheduleStore.Save(updated);
            return Task.FromResult<PrayerScheduleData?>(updated);
        }
    }
}