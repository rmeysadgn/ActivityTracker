using System;
using System.Data.SQLite;
using System.IO;
using System.Windows.Forms;

namespace ActivityTracker.Helpers
{
    public static class DatabaseHelper
    {
        // Veritabanı dosyasının yolu (Projenin Database klasöründe oluşturulacak)
        private static readonly string DbFile =
            Path.Combine(Application.StartupPath, "Database", "ActivityTracker.db");

        // SQLite bağlantı cümlesi
        private static readonly string ConnectionString =
            $"Data Source={DbFile};Version=3;";

        public static string GetConnectionString()
        {
            return ConnectionString;
        }

        public static void InitializeDatabase()
        {
            string databaseFolder = Path.GetDirectoryName(DbFile);
            if (!Directory.Exists(databaseFolder))
            {
                Directory.CreateDirectory(databaseFolder);
            }

            if (!File.Exists(DbFile))
            {
                SQLiteConnection.CreateFile(DbFile);
            }

            using (SQLiteConnection connection = new SQLiteConnection(ConnectionString))
            {
                connection.Open();
                CreateTables(connection);
                RunMigrations(connection);
                connection.Close();
            }
        }

        private static void CreateTables(SQLiteConnection connection)
        {
            string usersTable = @"
                CREATE TABLE IF NOT EXISTS Users
                (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Username TEXT NOT NULL,
                    ComputerName TEXT NOT NULL
                );";

            string activityLogsTable = @"
                CREATE TABLE IF NOT EXISTS ActivityLogs
                (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    UserId INTEGER NOT NULL,
                    EventType TEXT NOT NULL,
                    EventTime DATETIME NOT NULL
                );";

            // Yeni kurulumlarda LastActiveTime kolonu doğrudan burada oluşur.
            // Mevcut (eski) veritabanlarında bu kolon RunMigrations ile sonradan eklenir.
            string dailyReportsTable = @"
                CREATE TABLE IF NOT EXISTS DailyReports
                (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    UserId INTEGER NOT NULL,
                    Date DATE NOT NULL,
                    ActiveMinutes INTEGER DEFAULT 0,
                    PassiveMinutes INTEGER DEFAULT 0,
                    LockedMinutes INTEGER DEFAULT 0,
                    LastActiveTime DATETIME NULL
                );";

            ExecuteQuery(connection, usersTable);
            ExecuteQuery(connection, activityLogsTable);
            ExecuteQuery(connection, dailyReportsTable);
        }

        /// <summary>
        /// Daha önce oluşturulmuş (eski şemalı) veritabanlarını yeni kolonlarla
        /// uyumlu hale getirir. Kolon zaten varsa hiçbir şey yapmaz.
        /// </summary>
        private static void RunMigrations(SQLiteConnection connection)
        {
            EnsureColumnExists(connection, "DailyReports", "LastActiveTime", "DATETIME");
        }

        private static void EnsureColumnExists(SQLiteConnection connection, string table, string column, string sqlType)
        {
            bool exists = false;

            using (SQLiteCommand command = new SQLiteCommand($"PRAGMA table_info({table})", connection))
            using (SQLiteDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    if (string.Equals(reader["name"].ToString(), column, StringComparison.OrdinalIgnoreCase))
                    {
                        exists = true;
                        break;
                    }
                }
            }

            if (!exists)
            {
                ExecuteQuery(connection, $"ALTER TABLE {table} ADD COLUMN {column} {sqlType}");
            }
        }

        private static void ExecuteQuery(SQLiteConnection connection, string query)
        {
            using (SQLiteCommand command = new SQLiteCommand(query, connection))
            {
                command.ExecuteNonQuery();
            }
        }
    }
}