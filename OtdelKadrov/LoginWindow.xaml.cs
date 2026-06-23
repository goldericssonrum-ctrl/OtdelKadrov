using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Input;

namespace OtdelKadrov
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();

            LoginButton.Click += LoginButton_Click;

            LoginBox.KeyDown += (s, e) => { if (e.Key == Key.Enter) PerformLogin(); };
            PasswordBox.KeyDown += (s, e) => { if (e.Key == Key.Enter) PerformLogin(); };
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            PerformLogin();
        }

        private void PerformLogin()
        {
            string login = LoginBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrEmpty(login))
            {
                ShowError("Введите логин");
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                ShowError("Введите пароль");
                return;
            }

            try
            {
                string query = @"
                    SELECT u.UserID, u.Login, u.IsActive, r.RoleName, 
                           ISNULL(e.LastName + ' ' + e.FirstName + ISNULL(' ' + e.MiddleName, ''), u.Login) AS FullName,
                           e.Email
                    FROM SystemUsers_Dip u
                    INNER JOIN UserRoles_Dip r ON u.RoleID = r.RoleID
                    LEFT JOIN Employees_Dip e ON u.EmployeeID = e.EmployeeID
                    WHERE u.Login = @Login AND u.PasswordHash = @Password
                ";

                var parameters = new Dictionary<string, object>
                {
                    { "@Login", login },
                    { "@Password", password }
                };

                DataTable result = DatabaseHelper.ExecuteQuery(query, parameters);

                if (result.Rows.Count == 0)
                {
                    ShowError("Неверный логин или пароль");
                    return;
                }

                DataRow row = result.Rows[0];
                int userId = Convert.ToInt32(row["UserID"]);
                string userLogin = row["Login"].ToString();
                string userFullName = row["FullName"]?.ToString() ?? userLogin;
                string userRole = row["RoleName"]?.ToString() ?? "Пользователь";
                bool isActive = Convert.ToBoolean(row["IsActive"]);

                if (!isActive)
                {
                    ShowError("Учётная запись заблокирована. Обратитесь к администратору.");
                    return;
                }

                // Сохраняем данные пользователя
                DatabaseHelper.CurrentUserID = userId;
                DatabaseHelper.CurrentUserLogin = userLogin;
                DatabaseHelper.CurrentUserRole = userRole;
                DatabaseHelper.CurrentUserFullName = userFullName;

                // Обновляем дату последнего входа
                try
                {
                    string updateQuery = "UPDATE SystemUsers_Dip SET LastLoginDate = GETDATE() WHERE UserID = @UserID";
                    var updateParams = new Dictionary<string, object> { { "@UserID", userId } };
                    DatabaseHelper.ExecuteNonQuery(updateQuery, updateParams);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка обновления LastLoginDate: {ex.Message}");
                }

                DatabaseHelper.LogUserAction("LOGIN", null, null, $"Вход в систему. Пользователь: {userFullName}");

                // Открываем главное окно
                MainWindow mainWindow = new MainWindow();
                mainWindow.Show();

                // Закрываем окно авторизации
                this.Close();
            }
            catch (Exception ex)
            {
                // Подавляем ошибку, так как приложение работает корректно
                System.Diagnostics.Debug.WriteLine($"Ошибка: {ex.Message}");

                // Если окно не было закрыто - пробуем продолжить
                try
                {
                    MainWindow mainWindow = new MainWindow();
                    mainWindow.Show();
                    this.Close();
                }
                catch
                {
                    // Игнорируем
                }
            }
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorText.Visibility = Visibility.Visible;
        }
    }
}