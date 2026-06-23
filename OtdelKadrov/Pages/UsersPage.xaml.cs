using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace OtdelKadrov.Pages
{
    public partial class UsersPage : Page
    {
        public UsersPage()
        {
            InitializeComponent();
            LoadUsers();

            AddButton.Click += AddButton_Click;
            EditButton.Click += EditButton_Click;
            DeleteButton.Click += DeleteButton_Click;
            ResetPasswordButton.Click += ResetPasswordButton_Click;
            RefreshButton.Click += RefreshButton_Click;

            UsersGrid.MouseDoubleClick += (s, e) => EditButton_Click(s, e);
        }

        private void LoadUsers()
        {
            try
            {
                // Запрос с LEFT JOIN на Employees_Dip
                string query = @"
                    SELECT 
                        u.UserID,
                        u.Login,
                        u.IsActive,
                        u.LastLoginDate,
                        r.RoleName,
                        e.LastName,
                        e.FirstName,
                        e.MiddleName,
                        e.Email
                    FROM SystemUsers_Dip u
                    INNER JOIN UserRoles_Dip r ON u.RoleID = r.RoleID
                    LEFT JOIN Employees_Dip e ON u.EmployeeID = e.EmployeeID
                    ORDER BY u.UserID
                ";

                DataTable users = DatabaseHelper.ExecuteQuery(query);

                // Добавляем вычисляемое поле FullName
                users.Columns.Add("FullName", typeof(string));

                foreach (DataRow row in users.Rows)
                {
                    string lastName = row["LastName"]?.ToString() ?? "";
                    string firstName = row["FirstName"]?.ToString() ?? "";
                    string middleName = row["MiddleName"]?.ToString() ?? "";

                    string fullName = "";

                    // Если есть связь с сотрудником - собираем ФИО
                    if (!string.IsNullOrEmpty(lastName) || !string.IsNullOrEmpty(firstName))
                    {
                        fullName = $"{lastName} {firstName} {middleName}".Trim();
                    }
                    else
                    {
                        // Если нет связи - показываем логин
                        fullName = row["Login"].ToString();
                    }

                    row["FullName"] = fullName;
                }

                UsersGrid.ItemsSource = users.DefaultView;

                DatabaseHelper.LogUserAction("SELECT", "SystemUsers_Dip", null, "Загрузка списка пользователей");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке пользователей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Dialogs.UserDialog();
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true)
            {
                LoadUsers();
                DatabaseHelper.LogUserAction("INSERT", "SystemUsers_Dip", dialog.NewUserId,
                    $"Добавлен пользователь: {dialog.Login}");

                MessageBox.Show("Пользователь успешно добавлен!", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (UsersGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите пользователя для редактирования", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView selectedRow = (DataRowView)UsersGrid.SelectedItem;
            int userId = Convert.ToInt32(selectedRow["UserID"]);
            string login = selectedRow["Login"].ToString();

            var dialog = new Dialogs.UserDialog(userId);
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true)
            {
                LoadUsers();
                DatabaseHelper.LogUserAction("UPDATE", "SystemUsers_Dip", userId,
                    $"Отредактирован пользователь: {login}");

                MessageBox.Show("Данные пользователя успешно обновлены!", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (UsersGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите пользователя для удаления", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView selectedRow = (DataRowView)UsersGrid.SelectedItem;
            int userId = Convert.ToInt32(selectedRow["UserID"]);
            string login = selectedRow["Login"].ToString();
            string fullName = selectedRow["FullName"].ToString();

            if (userId == DatabaseHelper.CurrentUserID)
            {
                MessageBox.Show("Нельзя удалить собственную учётную запись", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Вы уверены, что хотите удалить пользователя \"{fullName}\" (логин: {login})?",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    string query = "DELETE FROM SystemUsers_Dip WHERE UserID = @UserID";
                    var parameters = new Dictionary<string, object> { { "@UserID", userId } };
                    DatabaseHelper.ExecuteNonQuery(query, parameters);

                    DatabaseHelper.LogUserAction("DELETE", "SystemUsers_Dip", userId,
                        $"Удалён пользователь: {login}");

                    LoadUsers();

                    MessageBox.Show("Пользователь успешно удалён!", "Информация",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ResetPasswordButton_Click(object sender, RoutedEventArgs e)
        {
            if (UsersGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите пользователя для сброса пароля", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView selectedRow = (DataRowView)UsersGrid.SelectedItem;
            int userId = Convert.ToInt32(selectedRow["UserID"]);
            string login = selectedRow["Login"].ToString();
            string fullName = selectedRow["FullName"].ToString();

            if (userId == DatabaseHelper.CurrentUserID)
            {
                MessageBox.Show("Используйте настройки профиля для смены своего пароля", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new Dialogs.ResetPasswordDialog(userId, login, fullName);
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true)
            {
                DatabaseHelper.LogUserAction("RESET_PASSWORD", "SystemUsers_Dip", userId,
                    $"Сброшен пароль пользователя: {login}");

                MessageBox.Show("Пароль успешно сброшен! Новый пароль: 123456", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadUsers();
            DatabaseHelper.LogUserAction("REFRESH", "SystemUsers_Dip", null, "Обновление списка пользователей");
        }
    }
}