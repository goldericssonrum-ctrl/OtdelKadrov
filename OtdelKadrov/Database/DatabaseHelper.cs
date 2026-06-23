using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Windows;

namespace OtdelKadrov
{
    public static class DatabaseHelper
    {
        // ПАРАМЕТРЫ ПОДКЛЮЧЕНИЯ (используем существующую базу user212_db)
        private static string _server = "stud-mssql.sttec.yar.ru,38325";
        private static string _database = "user212_db";  // <- ИЗМЕНЕНО! База существует
        private static string _userId = "user212_db";
        private static string _password = "user212";

        // Строка подключения
        private static string _connectionString = $"Server={_server};Database={_database};User Id={_userId};Password={_password};TrustServerCertificate=True;Connection Timeout=30;";

        // Текущий пользователь системы
        public static int CurrentUserID { get; set; } = 1;
        public static string CurrentUserLogin { get; set; } = "";
        public static string CurrentUserRole { get; set; } = "";
        public static string CurrentUserFullName { get; set; } = "";

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(_connectionString);
        }

        // Проверка подключения
        public static bool TestConnection(out string errorMessage)
        {
            errorMessage = string.Empty;

            try
            {
                using (SqlConnection conn = GetConnection())
                {
                    conn.Open();
                    return true;
                }
            }
            catch (SqlException ex)
            {
                errorMessage = $"Ошибка SQL Server: {ex.Message}\nНомер ошибки: {ex.Number}";
                return false;
            }
            catch (Exception ex)
            {
                errorMessage = $"Ошибка: {ex.Message}";
                return false;
            }
        }

        public static bool TestConnection()
        {
            string message;
            return TestConnection(out message);
        }

        // Выполнение запроса с возвратом DataTable
        public static DataTable ExecuteQuery(string query, Dictionary<string, object> parameters = null)
        {
            DataTable dt = new DataTable();

            using (SqlConnection conn = GetConnection())
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    if (parameters != null)
                    {
                        foreach (var param in parameters)
                        {
                            cmd.Parameters.AddWithValue(param.Key, param.Value ?? DBNull.Value);
                        }
                    }
                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        adapter.Fill(dt);
                    }
                }
            }

            return dt;
        }

        // Выполнение запроса без возврата данных
        public static int ExecuteNonQuery(string query, Dictionary<string, object> parameters = null)
        {
            using (SqlConnection conn = GetConnection())
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    if (parameters != null)
                    {
                        foreach (var param in parameters)
                        {
                            cmd.Parameters.AddWithValue(param.Key, param.Value ?? DBNull.Value);
                        }
                    }
                    return cmd.ExecuteNonQuery();
                }
            }
        }

        // Выполнение запроса с возвратом одного значения
        public static object ExecuteScalar(string query, Dictionary<string, object> parameters = null)
        {
            using (SqlConnection conn = GetConnection())
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    if (parameters != null)
                    {
                        foreach (var param in parameters)
                        {
                            cmd.Parameters.AddWithValue(param.Key, param.Value ?? DBNull.Value);
                        }
                    }
                    return cmd.ExecuteScalar();
                }
            }
        }

        // Логирование действий
        public static void LogUserAction(string actionType, string tableName, int? recordId, string description)
        {
            try
            {
                string query = @"
                    INSERT INTO UserActionLog_Dip (UserID, ActionType, TableName, RecordID, ActionDescription, IPAddress)
                    VALUES (@UserID, @ActionType, @TableName, @RecordID, @ActionDescription, @IPAddress)
                ";

                var parameters = new Dictionary<string, object>
                {
                    { "@UserID", CurrentUserID },
                    { "@ActionType", actionType },
                    { "@TableName", tableName ?? (object)DBNull.Value },
                    { "@RecordID", recordId ?? (object)DBNull.Value },
                    { "@ActionDescription", description ?? (object)DBNull.Value },
                    { "@IPAddress", "localhost" }
                };

                ExecuteNonQuery(query, parameters);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка логирования: {ex.Message}");
            }
        }
    }
}