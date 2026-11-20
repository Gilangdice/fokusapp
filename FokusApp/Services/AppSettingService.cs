
using FokusApp.Models;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;

namespace FokusApp.Services
{
    public static class AppSettingService
    {
        private const string ConnectionString =
            @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=FokusDB;Integrated Security=True;TrustServerCertificate=True";

        // CREATE
        public static void Add(string name, string value)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();

            cmd.CommandText = @"
                INSERT INTO dbo.app_settings
                (setting_name, setting_value)
                VALUES (@name, @value)";

            cmd.Parameters.AddWithValue("@name", name.Trim());
            cmd.Parameters.AddWithValue("@value", value.Trim());

            cmd.ExecuteNonQuery();
        }

        // READ
        public static List<AppSetting> GetAll()
        {
            var settings = new List<AppSetting>();

            using var conn = new SqlConnection(ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();

            cmd.CommandText = @"
                SELECT id, setting_name, setting_value, updated_at
                FROM dbo.app_settings
                ORDER BY id";

            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                settings.Add(new AppSetting
                {
                    Id = reader.GetInt32(0),
                    SettingName = reader.GetString(1),
                    SettingValue = reader.GetString(2),
                    UpdatedAt = reader.GetDateTime(3)
                        .ToString("yyyy-MM-dd HH:mm:ss")
                });
            }

            return settings;
        }

        // UPDATE
        public static void Update(int id, string name, string value)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();

            cmd.CommandText = @"
                UPDATE dbo.app_settings
                SET setting_name = @name,
                    setting_value = @value,
                    updated_at = SYSDATETIME()
                WHERE id = @id";

            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@name", name.Trim());
            cmd.Parameters.AddWithValue("@value", value.Trim());

            cmd.ExecuteNonQuery();
        }

        // DELETE
        public static void Delete(int id)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();

            cmd.CommandText =
                "DELETE FROM dbo.app_settings WHERE id = @id";

            cmd.Parameters.AddWithValue("@id", id);

            cmd.ExecuteNonQuery();
        }
    }
}
