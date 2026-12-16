
using System;
using System.Windows;
using System.Windows.Controls;
using FokusApp.Models;
using FokusApp.Services;

namespace FokusApp.Views
{
    public partial class SettingsView : UserControl
    {
        private int selectedSettingId = 0;

        public SettingsView()
        {
            InitializeComponent();

            DbText.Text = Database.Description;

            ThemeStatus.Text =
                "Tema aktif: " + ThemeService.CurrentTheme + " Mode";

            LoadSettings();
        }

        // MEMBACA DATA
        private void LoadSettings()
        {
            SettingsGrid.ItemsSource = null;

            try
            {
                SettingsGrid.ItemsSource = AppSettingService.GetAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Gagal memuat data pengaturan dari database:\n" + ex.Message,
                    "FokusApp - Database",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        // LIGHT MODE
        private void LightMode_Click(object sender, RoutedEventArgs e)
        {
            ThemeService.SetTheme("Light");
            ThemeStatus.Text = "Tema aktif: Light Mode";
        }

        // DARK MODE
        private void DarkMode_Click(object sender, RoutedEventArgs e)
        {
            ThemeService.SetTheme("Dark");
            ThemeStatus.Text = "Tema aktif: Dark Mode";
        }

        // CREATE
        private void AddSetting_Click(object sender, RoutedEventArgs e)
        {
            string name = SettingNameBox.Text.Trim();
            string value = SettingValueBox.Text.Trim();

            if (name == "" || value == "")
            {
                MessageBox.Show("Nama dan nilai pengaturan wajib diisi.");
                return;
            }

            try
            {
                AppSettingService.Add(name, value);

                MessageBox.Show("Data pengaturan berhasil ditambahkan.");

                ClearForm();
                LoadSettings();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Gagal menambahkan data: " + ex.Message);
            }
        }

        // UPDATE
        private void UpdateSetting_Click(object sender, RoutedEventArgs e)
        {
            if (selectedSettingId == 0)
            {
                MessageBox.Show("Pilih data yang ingin diubah terlebih dahulu.");
                return;
            }

            string name = SettingNameBox.Text.Trim();
            string value = SettingValueBox.Text.Trim();

            if (name == "" || value == "")
            {
                MessageBox.Show("Nama dan nilai pengaturan wajib diisi.");
                return;
            }

            try
            {
                AppSettingService.Update(selectedSettingId, name, value);

                MessageBox.Show("Data pengaturan berhasil diubah.");

                ClearForm();
                LoadSettings();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Gagal mengubah data: " + ex.Message);
            }
        }

        // DELETE
        private void DeleteSetting_Click(object sender, RoutedEventArgs e)
        {
            if (selectedSettingId == 0)
            {
                MessageBox.Show("Pilih data yang ingin dihapus terlebih dahulu.");
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                "Apakah kamu yakin ingin menghapus data ini?",
                "Konfirmasi Hapus",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    AppSettingService.Delete(selectedSettingId);

                    MessageBox.Show("Data pengaturan berhasil dihapus.");

                    ClearForm();
                    LoadSettings();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "Gagal menghapus data: " + ex.Message);
                }
            }
        }

        // MEMILIH DATA DARI TABEL
        private void SettingsGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (SettingsGrid.SelectedItem is AppSetting setting)
            {
                selectedSettingId = setting.Id;
                SettingNameBox.Text = setting.SettingName;
                SettingValueBox.Text = setting.SettingValue;
            }
        }

        // MEMBERSIHKAN FORM
        private void ClearSetting_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
        }

        private void ClearForm()
        {
            selectedSettingId = 0;
            SettingNameBox.Clear();
            SettingValueBox.Clear();
            SettingsGrid.SelectedItem = null;
        }
    }
}
