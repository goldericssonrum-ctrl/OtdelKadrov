using System;
using System.Collections.Generic;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Windows;

namespace OtdelKadrov.Dialogs
{
    public partial class ResetPasswordDialog : Window
    {
        private int _userId;
        private string _login;
        private string _fullName;

        public ResetPasswordDialog(int userId, string login, string fullName)
        {
            InitializeComponent();

            _userId = userId;
            _login = login;
            _fullName = fullName;

            UserInfoText.Text = $"Пользователь: {_fullName} (логин: {_login})";

            SaveButton.Click += SaveButton_Click;
            CancelButton.Click += (s, e) => DialogResult = false;
        }

        // Метод для хэширования (если используется хэширование)
        private string ComputeSha256Hash(string rawData)
        {
            using (SHA256 sha256Hash = SHA256.Create())
            {
                byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(rawData));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        private bool VerifyAdminPassword(string password)
        {
            try
            {
                // Проверяем пароль администратора (в открытом виде)
                string query = @"
                    SELECT COUNT(*) FROM SystemUsers_Dip 
                    WHERE UserID = @UserID AND PasswordHash = @Password
                ";

                var parameters = new Dictionary<string, object>
                {
                    { "@UserID", DatabaseHelper.CurrentUserID },
                    { "@Password", password } // Пароль в открытом виде
                };

                int count = Convert.ToInt32(DatabaseHelper.ExecuteScalar(query, parameters));
                return count > 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка проверки пароля: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string adminPassword = AdminPasswordBox.Password;

            if (string.IsNullOrEmpty(adminPassword))
            {
                MessageBox.Show("Введите пароль администратора для подтверждения", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                AdminPasswordBox.Focus();
                return;
            }

            if (!VerifyAdminPassword(adminPassword))
            {
                MessageBox.Show("Неверный пароль администратора", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                AdminPasswordBox.Clear();
                return;
            }

            try
            {
                // Устанавливаем новый пароль (123456) в открытом виде
                string query = @"
                    UPDATE SystemUsers_Dip 
                    SET PasswordHash = @Password
                    WHERE UserID = @UserID
                ";

                var parameters = new Dictionary<string, object>
                {
                    { "@Password", "123456" }, // Пароль в открытом виде
                    { "@UserID", _userId }
                };

                DatabaseHelper.ExecuteNonQuery(query, parameters);

                DatabaseHelper.LogUserAction("RESET_PASSWORD", "SystemUsers_Dip", _userId,
                    $"Сброшен пароль пользователя: {_login}");

                MessageBox.Show($"Пароль успешно сброшен! Новый пароль: 123456", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сбросе пароля: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}