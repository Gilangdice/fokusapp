using System.Collections.Generic;
using System.Data;
using FokusApp.Models;
using Microsoft.Data.SqlClient;

namespace FokusApp.Services
{
    public static class AppSettingService
    {
        private static string ConnectionString => Database.ConnectionString;

        private static int CurrentUserId =>
            UserSession.IsAuthenticated ? UserSession.CurrentUserId : 1;

        // CREATE / UPSERT -> dbo.usp_AppSettings_Upsert
        public static void Add(string name, string value)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();

            using var cmd = new SqlCommand("dbo.usp_AppSettings_Upsert", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = CurrentUserId;
            cmd.Parameters.Add("@SettingName", SqlDbType.NVarChar, 100).Value = name.Trim();
            cmd.Parameters.Add("@SettingValue", SqlDbType.NVarChar, 500).Value = value.Trim();

            cmd.ExecuteNonQuery();
        }

        // READ ALL -> dbo.usp_AppSettings_GetAll
        public static List<AppSetting> GetAll()
        {
            var settings = new List<AppSetting>();

            using var conn = new SqlConnection(ConnectionString);
            conn.Open();

            using var cmd = new SqlCommand("dbo.usp_AppSettings_GetAll", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = CurrentUserId;

            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                settings.Add(new AppSetting
                {
                    Id = reader.GetInt32(reader.GetOrdinal("id")),
                    SettingName = reader.GetString(reader.GetOrdinal("setting_name")),
                    SettingValue = reader.GetString(reader.GetOrdinal("setting_value")),
                    UpdatedAt = reader.GetDateTime(reader.GetOrdinal("updated_at"))
                        .ToString("yyyy-MM-dd HH:mm:ss")
                });
            }

            return settings;
        }

        // READ BY NAME -> dbo.usp_AppSettings_GetByName
        public static AppSetting? GetByName(string name)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();

            using var cmd = new SqlCommand("dbo.usp_AppSettings_GetByName", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = CurrentUserId;
            cmd.Parameters.Add("@SettingName", SqlDbType.NVarChar, 100).Value = name.Trim();

            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;

            return new AppSetting
            {
                Id = reader.GetInt32(reader.GetOrdinal("id")),
                SettingName = reader.GetString(reader.GetOrdinal("setting_name")),
                SettingValue = reader.GetString(reader.GetOrdinal("setting_value")),
                UpdatedAt = reader.GetDateTime(reader.GetOrdinal("updated_at"))
                    .ToString("yyyy-MM-dd HH:mm:ss")
            };
        }

        // UPDATE (3 argumen: cocok dengan SettingsView.xaml.cs) -> dbo.usp_AppSettings_Upsert
        public static void Update(int id, string name, string value)
        {
            Add(name, value);
        }

        // UPDATE (2 argumen) -> dbo.usp_AppSettings_Upsert
        public static void Update(string name, string value)
        {
            Add(name, value);
        }

        // DELETE by id (cocok dengan SettingsView.xaml.cs) -> dbo.usp_AppSettings_Delete
        public static void Delete(int id)
        {
            string? settingName = null;

            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();

                using var getCmd = new SqlCommand("dbo.usp_AppSettings_GetAll", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                getCmd.Parameters.Add("@UserId", SqlDbType.Int).Value = CurrentUserId;

                using var reader = getCmd.ExecuteReader();
                while (reader.Read())
                {
                    if (reader.GetInt32(reader.GetOrdinal("id")) == id)
                    {
                        settingName = reader.GetString(reader.GetOrdinal("setting_name"));
                        break;
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(settingName))
            {
                Delete(settingName);
            }
        }

        // DELETE by name -> dbo.usp_AppSettings_Delete
        public static void Delete(string name)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();

            using var cmd = new SqlCommand("dbo.usp_AppSettings_Delete", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = CurrentUserId;
            cmd.Parameters.Add("@SettingName", SqlDbType.NVarChar, 100).Value = name.Trim();

            cmd.ExecuteNonQuery();
        }
    }
}