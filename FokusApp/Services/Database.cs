using System;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using FokusApp.Models;
using Microsoft.Data.SqlClient;

namespace FokusApp.Services
{
    public static class Database
    {
        private const string Server = @"(localdb)\MSSQLLocalDB";
        private const string DbName = "FokusDB";

        internal static string ConnectionString => ConnStr;

        private static string ConnStr => new SqlConnectionStringBuilder
        {
            DataSource = Server,
            InitialCatalog = DbName,
            IntegratedSecurity = true,
            TrustServerCertificate = true,
            ConnectTimeout = 10
        }.ConnectionString;

        public static string Description => $"SQL Server {Server} / {DbName}";

        public static void Init()
        {
            bool localDbReady = EnsureLocalDbInstanceReady();

            string masterConn = new SqlConnectionStringBuilder(ConnStr)
            {
                InitialCatalog = "master",
                ConnectTimeout = localDbReady ? 30 : 10
            }.ConnectionString;

            using (var conn = new SqlConnection(masterConn))
            {
                conn.Open();

                using var cmd = conn.CreateCommand();
                cmd.CommandText =
                    $"IF DB_ID('{DbName}') IS NULL CREATE DATABASE [{DbName}]";

                cmd.ExecuteNonQuery();
            }

            int count;

            using (var conn = new SqlConnection(ConnStr))
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        IF OBJECT_ID('dbo.users', 'U') IS NULL
                        CREATE TABLE dbo.users (
                            id INT IDENTITY(1,1) PRIMARY KEY,
                            username NVARCHAR(50) NOT NULL UNIQUE,
                            email NVARCHAR(150) NOT NULL UNIQUE,
                            password_hash NVARCHAR(200) NULL,
                            display_name NVARCHAR(100) NOT NULL,
                            login_method NVARCHAR(20) NOT NULL DEFAULT 'lokal',
                            created_at DATETIME2 NOT NULL DEFAULT SYSDATETIME()
                        );

                        IF OBJECT_ID('dbo.app_settings', 'U') IS NULL
                        CREATE TABLE dbo.app_settings (
                            id INT IDENTITY(1,1) PRIMARY KEY,
                            user_id INT NOT NULL DEFAULT 1,
                            setting_name NVARCHAR(100) NOT NULL,
                            setting_value NVARCHAR(500) NOT NULL,
                            updated_at DATETIME2 NOT NULL DEFAULT SYSDATETIME()
                        );

                        IF OBJECT_ID('dbo.custom_alarms', 'U') IS NULL
                        CREATE TABLE dbo.custom_alarms (
                            id INT IDENTITY(1,1) PRIMARY KEY,
                            user_id INT NOT NULL DEFAULT 1,
                            alarm_key NVARCHAR(64) NOT NULL,
                            alarm_time NVARCHAR(10) NOT NULL,
                            label NVARCHAR(100) NOT NULL,
                            is_enabled BIT NOT NULL DEFAULT 1,
                            sound_path NVARCHAR(500) NOT NULL DEFAULT '',
                            last_triggered_date NVARCHAR(20) NOT NULL DEFAULT '',
                            created_at DATETIME2 NOT NULL DEFAULT SYSDATETIME()
                        );";
                    cmd.ExecuteNonQuery();
                }

                // Migrasi aman untuk database lama yang belum punya user_id / composite unique
                EnsureUserIsolationSchema(conn);

                // Pastikan semua Stored Procedure otomatis dibuat jika belum ada
                EnsureStoredProcedures(conn);

                using (var countCmd = conn.CreateCommand())
                {
                    countCmd.CommandText = "SELECT COUNT(*) FROM dbo.users";
                    count = (int)countCmd.ExecuteScalar()!;
                }
            }

            if (count == 0)
                Register("admin", "admin@fokus.local", "admin123", "Administrator");
        }

        private static bool EnsureLocalDbInstanceReady()
        {
            string? exePath = FindSqlLocalDbExecutable();
            if (string.IsNullOrEmpty(exePath))
                return false;

            if (RunLocalDbCommand(exePath, "info MSSQLLocalDB", 10_000) != 0)
            {
                RunLocalDbCommand(exePath, "create MSSQLLocalDB", 30_000);
            }

            return RunLocalDbCommand(exePath, "start MSSQLLocalDB", 30_000) == 0;
        }

        private static string? FindSqlLocalDbExecutable()
        {
            string[] roots =
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            };

            foreach (string root in roots)
            {
                if (string.IsNullOrWhiteSpace(root))
                    continue;

                string sqlRoot = Path.Combine(root, "Microsoft SQL Server");
                if (!Directory.Exists(sqlRoot))
                    continue;

                try
                {
                    var candidates = Directory
                        .GetDirectories(sqlRoot)
                        .Select(dir => new
                        {
                            Folder = Path.GetFileName(dir),
                            Exe = Path.Combine(dir, "Tools", "Binn", "SqlLocalDB.exe")
                        })
                        .Where(x => File.Exists(x.Exe))
                        .OrderByDescending(x => int.TryParse(x.Folder, out int v) ? v : -1)
                        .ThenByDescending(x => x.Folder, StringComparer.OrdinalIgnoreCase);

                    var match = candidates.FirstOrDefault();
                    if (match != null)
                        return match.Exe;
                }
                catch
                {
                    // Abaikan error akses direktori dan lanjutkan ke fallback
                }
            }

            string? pathEnv = Environment.GetEnvironmentVariable("PATH");
            if (!string.IsNullOrWhiteSpace(pathEnv))
            {
                foreach (string dir in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
                {
                    try
                    {
                        string candidate = Path.Combine(dir.Trim(), "SqlLocalDB.exe");
                        if (File.Exists(candidate))
                            return candidate;
                    }
                    catch
                    {
                        // Abaikan path tidak valid
                    }
                }
            }

            return null;
        }

        private static int RunLocalDbCommand(string exePath, string arguments, int timeoutMs)
        {
            try
            {
                using var proc = Process.Start(new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                });

                if (proc == null)
                    return -1;

                if (!proc.WaitForExit(timeoutMs))
                {
                    try { proc.Kill(entireProcessTree: true); } catch { }
                    return -1;
                }

                return proc.ExitCode;
            }
            catch
            {
                return -1;
            }
        }

        private static void EnsureUserIsolationSchema(SqlConnection conn)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                IF COL_LENGTH('dbo.app_settings', 'user_id') IS NULL
                    ALTER TABLE dbo.app_settings ADD user_id INT NOT NULL CONSTRAINT DF_app_settings_user_id DEFAULT 1;

                IF COL_LENGTH('dbo.custom_alarms', 'user_id') IS NULL
                    ALTER TABLE dbo.custom_alarms ADD user_id INT NOT NULL CONSTRAINT DF_custom_alarms_user_id DEFAULT 1;

                DECLARE @uqSettings NVARCHAR(128);
                SELECT TOP 1 @uqSettings = kc.name
                FROM sys.key_constraints kc
                JOIN sys.index_columns ic ON kc.parent_object_id = ic.object_id AND kc.unique_index_id = ic.index_id
                JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
                WHERE kc.parent_object_id = OBJECT_ID('dbo.app_settings')
                  AND kc.type = 'UQ'
                  AND c.name = 'setting_name';

                IF @uqSettings IS NOT NULL
                    EXEC('ALTER TABLE dbo.app_settings DROP CONSTRAINT [' + @uqSettings + ']');

                DECLARE @uqAlarms NVARCHAR(128);
                SELECT TOP 1 @uqAlarms = kc.name
                FROM sys.key_constraints kc
                JOIN sys.index_columns ic ON kc.parent_object_id = ic.object_id AND kc.unique_index_id = ic.index_id
                JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
                WHERE kc.parent_object_id = OBJECT_ID('dbo.custom_alarms')
                  AND kc.type = 'UQ'
                  AND c.name = 'alarm_key';

                IF @uqAlarms IS NOT NULL
                    EXEC('ALTER TABLE dbo.custom_alarms DROP CONSTRAINT [' + @uqAlarms + ']');

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_app_settings_user_name' AND object_id = OBJECT_ID('dbo.app_settings'))
                    CREATE UNIQUE INDEX UQ_app_settings_user_name ON dbo.app_settings(user_id, setting_name);

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_custom_alarms_user_key' AND object_id = OBJECT_ID('dbo.custom_alarms'))
                    CREATE UNIQUE INDEX UQ_custom_alarms_user_key ON dbo.custom_alarms(user_id, alarm_key);";
            cmd.ExecuteNonQuery();
        }

        private static void EnsureStoredProcedures(SqlConnection conn)
        {
            string[] procedures =
            {
                @"CREATE OR ALTER PROCEDURE dbo.usp_Users_Register
                    @Username NVARCHAR(50),
                    @Email NVARCHAR(150),
                    @PasswordHash NVARCHAR(200) = NULL,
                    @DisplayName NVARCHAR(100),
                    @LoginMethod NVARCHAR(20) = 'lokal'
                AS
                BEGIN
                    SET NOCOUNT ON;
                    INSERT INTO dbo.users (username, email, password_hash, display_name, login_method)
                    VALUES (@Username, @Email, @PasswordHash, @DisplayName, @LoginMethod);

                    SELECT id, username, email, display_name, login_method, created_at
                    FROM dbo.users
                    WHERE id = SCOPE_IDENTITY();
                END",

                @"CREATE OR ALTER PROCEDURE dbo.usp_Users_Login
                    @Identity NVARCHAR(150)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SELECT id, username, email, display_name, login_method, created_at, password_hash
                    FROM dbo.users
                    WHERE username = @Identity OR email = LOWER(@Identity);
                END",

                @"CREATE OR ALTER PROCEDURE dbo.usp_Users_GetByEmail
                    @Email NVARCHAR(150)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SELECT id, username, email, display_name, login_method, created_at
                    FROM dbo.users
                    WHERE email = LOWER(@Email);
                END",

                @"CREATE OR ALTER PROCEDURE dbo.usp_Users_UsernameExists
                    @Username NVARCHAR(50)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SELECT COUNT(*) FROM dbo.users WHERE username = @Username;
                END",

                @"CREATE OR ALTER PROCEDURE dbo.usp_AppSettings_Upsert
                    @UserId INT,
                    @SettingName NVARCHAR(100),
                    @SettingValue NVARCHAR(500)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM dbo.app_settings WHERE user_id = @UserId AND setting_name = @SettingName)
                    BEGIN
                        UPDATE dbo.app_settings
                        SET setting_value = @SettingValue,
                            updated_at = SYSDATETIME()
                        WHERE user_id = @UserId AND setting_name = @SettingName;
                    END
                    ELSE
                    BEGIN
                        INSERT INTO dbo.app_settings (user_id, setting_name, setting_value, updated_at)
                        VALUES (@UserId, @SettingName, @SettingValue, SYSDATETIME());
                    END
                END",

                @"CREATE OR ALTER PROCEDURE dbo.usp_AppSettings_GetAll
                    @UserId INT
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SELECT id, setting_name, setting_value, updated_at
                    FROM dbo.app_settings
                    WHERE user_id = @UserId
                    ORDER BY setting_name ASC;
                END",

                @"CREATE OR ALTER PROCEDURE dbo.usp_AppSettings_GetByName
                    @UserId INT,
                    @SettingName NVARCHAR(100)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SELECT id, setting_name, setting_value, updated_at
                    FROM dbo.app_settings
                    WHERE user_id = @UserId AND setting_name = @SettingName;
                END",

                @"CREATE OR ALTER PROCEDURE dbo.usp_AppSettings_Delete
                    @UserId INT,
                    @SettingName NVARCHAR(100)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    DELETE FROM dbo.app_settings
                    WHERE user_id = @UserId AND setting_name = @SettingName;
                END",

                @"CREATE OR ALTER PROCEDURE dbo.usp_CustomAlarms_GetAll
                    @UserId INT
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SELECT alarm_key, alarm_time, label, is_enabled, sound_path, last_triggered_date
                    FROM dbo.custom_alarms
                    WHERE user_id = @UserId
                    ORDER BY alarm_time ASC;
                END",

                @"CREATE OR ALTER PROCEDURE dbo.usp_CustomAlarms_Insert
                    @UserId INT,
                    @AlarmKey NVARCHAR(64),
                    @AlarmTime NVARCHAR(10),
                    @Label NVARCHAR(100),
                    @IsEnabled BIT,
                    @SoundPath NVARCHAR(500) = ''
                AS
                BEGIN
                    SET NOCOUNT ON;
                    INSERT INTO dbo.custom_alarms (user_id, alarm_key, alarm_time, label, is_enabled, sound_path)
                    VALUES (@UserId, @AlarmKey, @AlarmTime, @Label, @IsEnabled, ISNULL(@SoundPath, ''));
                END",

                @"CREATE OR ALTER PROCEDURE dbo.usp_CustomAlarms_Update
                    @UserId INT,
                    @AlarmKey NVARCHAR(64),
                    @AlarmTime NVARCHAR(10),
                    @Label NVARCHAR(100),
                    @IsEnabled BIT,
                    @SoundPath NVARCHAR(500) = '',
                    @LastTriggeredDate NVARCHAR(20) = ''
                AS
                BEGIN
                    SET NOCOUNT ON;
                    UPDATE dbo.custom_alarms
                    SET alarm_time = @AlarmTime,
                        label = @Label,
                        is_enabled = @IsEnabled,
                        sound_path = ISNULL(@SoundPath, ''),
                        last_triggered_date = ISNULL(@LastTriggeredDate, '')
                    WHERE user_id = @UserId AND alarm_key = @AlarmKey;
                END",

                @"CREATE OR ALTER PROCEDURE dbo.usp_CustomAlarms_Delete
                    @UserId INT,
                    @AlarmKey NVARCHAR(64)
                AS
                BEGIN
                    SET NOCOUNT ON;
                    DELETE FROM dbo.custom_alarms
                    WHERE user_id = @UserId AND alarm_key = @AlarmKey;
                END"
            };

            foreach (var sql in procedures)
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;
                cmd.ExecuteNonQuery();
            }
        }

        public static (bool Ok, string Message) Register(
            string username,
            string email,
            string password,
            string? displayName = null)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();

            using var cmd = new SqlCommand("dbo.usp_Users_Register", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            string resolvedDisplay = string.IsNullOrWhiteSpace(displayName)
                ? username.Trim()
                : displayName.Trim();

            cmd.Parameters.Add("@Username", SqlDbType.NVarChar, 50).Value = username.Trim();
            cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = email.Trim().ToLowerInvariant();
            cmd.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 200).Value = PasswordHasher.Hash(password);
            cmd.Parameters.Add("@DisplayName", SqlDbType.NVarChar, 100).Value = resolvedDisplay;
            cmd.Parameters.Add("@LoginMethod", SqlDbType.NVarChar, 20).Value = "lokal";

            try
            {
                using var reader = cmd.ExecuteReader();
                return (true, "Pendaftaran berhasil.");
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                return (false, "Username atau email sudah terdaftar.");
            }
        }

        public static User? Login(string identity, string password)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();

            using var cmd = new SqlCommand("dbo.usp_Users_Login", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.Add("@Identity", SqlDbType.NVarChar, 150).Value = identity.Trim();

            using var r = cmd.ExecuteReader();

            if (!r.Read()) return null;
            if (r.IsDBNull(6)) return null;
            if (!PasswordHasher.Verify(password, r.GetString(6))) return null;

            return ReadUser(r);
        }

        public static User LoginWithGoogle(string email, string name)
        {
            email = email.Trim().ToLowerInvariant();

            using var conn = new SqlConnection(ConnStr);
            conn.Open();

            using (var findCmd = new SqlCommand("dbo.usp_Users_GetByEmail", conn)
            {
                CommandType = CommandType.StoredProcedure
            })
            {
                findCmd.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = email;

                using var r = findCmd.ExecuteReader();
                if (r.Read()) return ReadUser(r);
            }

            string baseName = email.Split('@')[0];

            if (baseName.Length > 40)
                baseName = baseName.Substring(0, 40);

            string username = baseName;
            int n = 1;

            while (UsernameExists(conn, username))
                username = baseName + (++n);

            string display = string.IsNullOrWhiteSpace(name)
                ? username
                : name.Trim();

            using var insCmd = new SqlCommand("dbo.usp_Users_Register", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            insCmd.Parameters.Add("@Username", SqlDbType.NVarChar, 50).Value = username;
            insCmd.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = email;
            insCmd.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 200).Value = DBNull.Value;
            insCmd.Parameters.Add("@DisplayName", SqlDbType.NVarChar, 100).Value = display;
            insCmd.Parameters.Add("@LoginMethod", SqlDbType.NVarChar, 20).Value = "google";

            using var created = insCmd.ExecuteReader();
            created.Read();

            return ReadUser(created);
        }

        private static bool UsernameExists(SqlConnection conn, string username)
        {
            using var cmd = new SqlCommand("dbo.usp_Users_UsernameExists", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.Add("@Username", SqlDbType.NVarChar, 50).Value = username;

            return (int)cmd.ExecuteScalar()! > 0;
        }

        private static User ReadUser(SqlDataReader r) => new()
        {
            Id = r.GetInt32(0),
            Username = r.GetString(1),
            Email = r.GetString(2),
            DisplayName = r.GetString(3),
            LoginMethod = r.GetString(4),
            CreatedAt = r.GetDateTime(5).ToString("yyyy-MM-dd HH:mm:ss")
        };
    }
}