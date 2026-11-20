
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace FokusApp.Services
{
    public static class ThemeService
    {
        private static readonly string FolderPath =
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "FokusApp");

        private static readonly string FilePath =
            Path.Combine(FolderPath, "theme.txt");

        public static string CurrentTheme { get; private set; } = "Light";

        public static void LoadTheme()
        {
            string theme = "Light";

            try
            {
                if (File.Exists(FilePath))
                    theme = File.ReadAllText(FilePath).Trim();
            }
            catch
            {
                theme = "Light";
            }

            SetTheme(theme, false);
        }

        public static void SetTheme(string theme)
        {
            SetTheme(theme, true);
        }

        private static void SetTheme(string theme, bool save)
        {
            bool isDark = string.Equals(
                theme, "Dark",
                StringComparison.OrdinalIgnoreCase);

            CurrentTheme = isDark ? "Dark" : "Light";

            var resources = Application.Current.Resources;

            SetBrush(resources, "BgBrush",
                isDark ? "#20242C" : "#E6E9EE");

            SetBrush(resources, "ShBrush",
                isDark ? "#171A20" : "#C3C8D2");

            SetBrush(resources, "AccentBrush", "#FF4A3D");

            SetBrush(resources, "TextBrush",
                isDark ? "#F1F3F5" : "#3B4252");

            SetBrush(resources, "MutedBrush",
                isDark ? "#AAB2C0" : "#8B93A3");

            if (save)
            {
                try
                {
                    Directory.CreateDirectory(FolderPath);
                    File.WriteAllText(FilePath, CurrentTheme);
                }
                catch
                {
                    // Penyimpanan tema gagal tidak menghentikan aplikasi.
                }
            }
        }

        private static void SetBrush(
            ResourceDictionary resources,
            string key,
            string color)
        {
            var brush = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString(color));

            resources[key] = brush;
        }
    }
}
