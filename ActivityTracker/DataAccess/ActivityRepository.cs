using System;
using System.Collections.Generic;
using System.Data.SQLite;
using ActivityTracker.Helpers;
using ActivityTracker.Models;

namespace ActivityTracker.DataAccess
{
    public class ActivityRepository
    {

        /// Kullanıcı varsa Id'sini döndürür, yoksa oluşturur.
        public int GetOrCreateUser(string username, string computerName)
        {
            using (SQLiteConnection connection = new SQLiteConnection(DatabaseHelper.GetConnectionString()))
            {
                connection.Open();

                string selectQuery = "SELECT Id FROM Users WHERE Username=@Username AND ComputerName = @ComputerName";

                using (SQLiteCommand command = new SQLiteCommand(selectQuery, connection))
                {
                    command.Parameters.AddWithValue("@Username", username);
                    command.Parameters.AddWithValue("@ComputerName", computerName);

                    object result = command.ExecuteScalar();
                    if (result != null)
                        return Convert.ToInt32(result);
                }

                string insertQuery =
                    @"INSERT INTO Users (Username, ComputerName)
                      VALUES (@Username,@ComputerName);
                      SELECT last_insert_rowid();";

                using (SQLiteCommand command = new SQLiteCommand(insertQuery, connection))
                {
                    command.Parameters.AddWithValue("@Username", username);
                    command.Parameters.AddWithValue("@ComputerName", computerName);
                    return Convert.ToInt32(command.ExecuteScalar());
                }
            }
        }


        /// ActivityLogs tablosuna kayıt ekler.
        /// Aynı olay tipi çok kısa süre içinde (varsayılan 3 sn) tekrar geliyorsa mükerrer kayıt eklenmez (ör. uygulama açılışı + Windows SessionLogon
        /// olayının neredeyse aynı anda tetiklenip iki LOGIN yazması gibi durumlar için).

        public void AddActivity(int userId, string eventType)
        {
            using (SQLiteConnection connection = new SQLiteConnection(DatabaseHelper.GetConnectionString()))
            {
                connection.Open();

                string lastQuery =
                    @"SELECT EventType, EventTime
                      FROM ActivityLogs
                      WHERE UserId=@UserId
                      ORDER BY EventTime DESC, Id DESC
                      LIMIT 1";

                using (SQLiteCommand checkCommand = new SQLiteCommand(lastQuery, connection))
                {
                    checkCommand.Parameters.AddWithValue("@UserId", userId);

                    using (SQLiteDataReader reader = checkCommand.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            string lastType = reader["EventType"].ToString();
                            DateTime lastTime = Convert.ToDateTime(reader["EventTime"]);

                            if (lastType == eventType && (DateTime.Now - lastTime) < TimeSpan.FromSeconds(3))
                            {                            
                                return;
                            }
                        }
                    }
                }

                string query =
                    @"INSERT INTO ActivityLogs (UserId, EventType, EventTime)
                      VALUES (@UserId,@EventType,@EventTime)";

                using (SQLiteCommand command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@UserId", userId);
                    command.Parameters.AddWithValue("@EventType", eventType);
                    command.Parameters.AddWithValue("@EventTime", DateTime.Now);
                    command.ExecuteNonQuery();
                }
            }
        }

        /// Bugünkü tüm logları getirir. (Geriye dönük uyumluluk için tutuldu.)
        public List<ActivityLog> GetTodayLogs(int userId)
        {
            return GetLogsForDate(userId, DateTime.Today);
        }

        /// Belirtilen tarihe ait tüm ham logları getirir (herhangi bir gün için).
        public List<ActivityLog> GetLogsForDate(int userId, DateTime date)
        {
            List<ActivityLog> logs = new List<ActivityLog>();

            using (SQLiteConnection connection = new SQLiteConnection(DatabaseHelper.GetConnectionString())) ///Bu satır veritabanına bağlanmak için bir bağlantı oluşturuyor.
            {
                connection.Open();

                string query =
                    @"SELECT *
                      FROM ActivityLogs
                      WHERE UserId=@UserId
                      AND DATE(EventTime)=DATE(@Date)
                      ORDER BY EventTime ASC";

                using (SQLiteCommand command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@UserId", userId);
                    command.Parameters.AddWithValue("@Date", date.ToString("yyyy-MM-dd"));

                    using (SQLiteDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            logs.Add(new ActivityLog
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                UserId = Convert.ToInt32(reader["UserId"]),
                                EventType = reader["EventType"].ToString(),
                                EventTime = Convert.ToDateTime(reader["EventTime"])
                            });
                        }
                    }
                }
            }

            return logs;
        }

        /// Günlük raporu kaydeder (bugün için). Geriye dönük uyumluluk için tutuldu.
        public void SaveDailyReport(int userId, int activeMinutes, int passiveMinutes, int lockedMinutes)
        {
            SaveReportForDate(userId, DateTime.Today, activeMinutes, passiveMinutes, lockedMinutes, null);
            SaveReportForDate(userId, DateTime.Today, activeMinutes, passiveMinutes, lockedMinutes, null);
        }

        /// Belirtilen tarih için raporu kaydeder (varsa siler, yeniden ekler).
        public void SaveReportForDate(int userId, DateTime date, int activeMinutes, int passiveMinutes, int lockedMinutes, DateTime? lastActiveTime)
        {
            using (SQLiteConnection connection = new SQLiteConnection(DatabaseHelper.GetConnectionString()))
            {
                connection.Open();

                string deleteQuery = @"DELETE FROM DailyReports WHERE UserId=@UserId AND Date=@Date";
                using (SQLiteCommand command = new SQLiteCommand(deleteQuery, connection))
                {
                    command.Parameters.AddWithValue("@UserId", userId);
                    command.Parameters.AddWithValue("@Date", date.ToString("yyyy-MM-dd"));
                    command.ExecuteNonQuery();
                }

                string insertQuery =
                    @"INSERT INTO DailyReports (UserId, Date, ActiveMinutes, PassiveMinutes, LockedMinutes, LastActiveTime)
                      VALUES (@UserId, @Date, @ActiveMinutes, @PassiveMinutes, @LockedMinutes, @LastActiveTime)";

                using (SQLiteCommand command = new SQLiteCommand(insertQuery, connection))
                {
                    command.Parameters.AddWithValue("@UserId", userId);
                    command.Parameters.AddWithValue("@Date", date.ToString("yyyy-MM-dd"));
                    command.Parameters.AddWithValue("@ActiveMinutes", activeMinutes);
                    command.Parameters.AddWithValue("@PassiveMinutes", passiveMinutes);
                    command.Parameters.AddWithValue("@LockedMinutes", lockedMinutes);
                    command.Parameters.AddWithValue("@LastActiveTime", (object)lastActiveTime ?? DBNull.Value);
                    command.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// Bugünkü raporu getirir. Geriye dönük uyumluluk için tutuldu.
        /// </summary>
        public DailyReport GetTodayReport(int userId)
        {
            return GetReportForDate(userId, DateTime.Today);
        }

        /// <summary>
        /// Belirtilen tarihe ait kaydedilmiş raporu getirir (yoksa null döner).
        /// </summary>
        public DailyReport GetReportForDate(int userId, DateTime date)
        {
            using (SQLiteConnection connection = new SQLiteConnection(DatabaseHelper.GetConnectionString()))
            {
                connection.Open();

                string query =
                    @"SELECT *
                      FROM DailyReports
                      WHERE UserId=@UserId
                      AND Date=@Date
                      LIMIT 1";

                using (SQLiteCommand command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@UserId", userId);
                    command.Parameters.AddWithValue("@Date", date.ToString("yyyy-MM-dd"));

                    using (SQLiteDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new DailyReport
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                UserId = Convert.ToInt32(reader["UserId"]),
                                Date = Convert.ToDateTime(reader["Date"]),
                                ActiveMinutes = Convert.ToInt32(reader["ActiveMinutes"]),
                                PassiveMinutes = Convert.ToInt32(reader["PassiveMinutes"]),
                                LockedMinutes = Convert.ToInt32(reader["LockedMinutes"]),
                                LastActiveTime = reader["LastActiveTime"] == DBNull.Value
                                    ? (DateTime?)null
                                    : Convert.ToDateTime(reader["LastActiveTime"])
                            };
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// [startDate, endDate] aralığındaki (dahil) tüm kayıtlı raporları getirir.
        /// Aralıkta raporu olmayan günler dönen listede yer almaz;
        /// eksik günleri doldurmak çağıran tarafın (ReportService) işidir.
        /// </summary>
        public List<DailyReport> GetReportsForRange(int userId, DateTime startDate, DateTime endDate)
        {
            var result = new List<DailyReport>();

            using (SQLiteConnection connection = new SQLiteConnection(DatabaseHelper.GetConnectionString()))
            {
                connection.Open();

                string query =
                    @"SELECT *
                      FROM DailyReports
                      WHERE UserId=@UserId
                      AND Date BETWEEN @StartDate AND @EndDate
                      ORDER BY Date ASC";

                using (SQLiteCommand command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@UserId", userId);
                    command.Parameters.AddWithValue("@StartDate", startDate.ToString("yyyy-MM-dd"));
                    command.Parameters.AddWithValue("@EndDate", endDate.ToString("yyyy-MM-dd"));

                    using (SQLiteDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            result.Add(new DailyReport
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                UserId = Convert.ToInt32(reader["UserId"]),
                                Date = Convert.ToDateTime(reader["Date"]),
                                ActiveMinutes = Convert.ToInt32(reader["ActiveMinutes"]),
                                PassiveMinutes = Convert.ToInt32(reader["PassiveMinutes"]),
                                LockedMinutes = Convert.ToInt32(reader["LockedMinutes"]),
                                LastActiveTime = reader["LastActiveTime"] == DBNull.Value
                                    ? (DateTime?)null
                                    : Convert.ToDateTime(reader["LastActiveTime"])
                            });
                        }
                    }
                }
            }

            return result;
        }
    }
}