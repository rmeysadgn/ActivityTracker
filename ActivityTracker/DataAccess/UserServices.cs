using System;
using System.Data.SQLite;
using ActivityTracker.Helpers;

namespace ActivityTracker.DataAccess
{
    // Not: Bu sınıf şu an projenin hiçbir yerinde kullanılmıyor.
    // ActivityRepository.GetOrCreateUser zaten aynı işi (Username + ComputerName ile)
    // doğru yapıyor. İkisini birden tutmak karışıklığa yol açar; tek bir kaynaktan
    // (ActivityRepository) devam etmenizi öneririm. Yine de referans olması için
    // düzelttim.
    public class UserServices
    {
        public int GetUserId()
        {
            var username = Environment.UserName;
            var computerName = Environment.MachineName;

            using (SQLiteConnection connection = new SQLiteConnection(DatabaseHelper.GetConnectionString()))
            {
                connection.Open();
                string selectQuery = "SELECT Id FROM Users WHERE Username=@Username AND ComputerName=@ComputerName";
                using (SQLiteCommand command = new SQLiteCommand(selectQuery, connection))
                {
                    command.Parameters.AddWithValue("@Username", username);
                    command.Parameters.AddWithValue("@ComputerName", computerName);
                    object result = command.ExecuteScalar();
                    if (result != null)
                        return Convert.ToInt32(result);
                }
            }
            return 0;
        }

        public int CreateUser()
        {
            var username = Environment.UserName;
            var computerName = Environment.MachineName;

            using (SQLiteConnection connection = new SQLiteConnection(DatabaseHelper.GetConnectionString()))
            {
                connection.Open();

                string insertQuery = @"INSERT INTO Users (Username, ComputerName)
                                        VALUES (@Username, @ComputerName);
                                        SELECT last_insert_rowid();";

                using (SQLiteCommand command = new SQLiteCommand(insertQuery, connection))
                {
                    command.Parameters.AddWithValue("@Username", username);
                    command.Parameters.AddWithValue("@ComputerName", computerName);
                    return Convert.ToInt32(command.ExecuteScalar());
                }
            }
        }
    }
}