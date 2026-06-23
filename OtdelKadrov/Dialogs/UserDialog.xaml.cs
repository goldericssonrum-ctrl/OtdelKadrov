using System;
using System.Collections.Generic;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace OtdelKadrov.Dialogs
{
    public partial class UserDialog : Window
    {
        private int? _userId;
        public int? NewUserId { get; private set; }
        public string Login { get; private set; }

        public UserDialog(int? userId = null)
        {
            InitializeComponent();

            _userId = userId;

            LoadRoles();
            LoadEmployees();

            if (_userId.HasValue)
            {
                TitleText.Text = "Редактирование пользователя";
                PasswordLabel.Visibility = Visibility.Collapsed;
                ConfirmLabel.Visibility = Visibility.Collapsed;
                PasswordBox.Visibility = Visibility.Collapsed;
                ConfirmPasswordBox.Visibility = Visibility.Collapsed;
                InfoText.Visibility = Visibility.Collapsed;
                LoadUserData();
            }
            else
            {
                TitleText.Text = "Добавление пользователя";
                InfoText.Text = "Для нового пользователя пароль будет установлен: 123456";
            }

            SaveButton.Click += SaveButton_Click;
            CancelButton.Click += (s, e) => DialogResult = false;
        }

        private void LoadRoles()
        {
            try
            {
                string query = "SELECT RoleID, RoleName FROM UserRoles_Dip ORDER BY RoleID";
                DataTable roles = DatabaseHelper.ExecuteQuery(query);
                RoleCombo.ItemsSource = roles.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки ролей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadEmployees()
        {
            try
            {
                string query = @"
                    SELECT EmployeeID, 
                           LastName + ' ' + FirstName + ISNULL(' ' + MiddleName, '') AS FullName,
                           Email
                    FROM Employees_Dip
                    WHERE IsActive = 1
                    ORDER BY LastName, FirstName
                ";
                DataTable employees = DatabaseHelper.ExecuteQuery(query);

                // Добавляем пустую строку для выбора
                DataRow emptyRow = employees.NewRow();
                emptyRow["EmployeeID"] = DBNull.Value;
                emptyRow["FullName"] = "(Не привязан к сотруднику)";
                emptyRow["Email"] = DBNull.Value;
                employees.Rows.InsertAt(emptyRow, 0);

                EmployeeCombo.ItemsSource = employees.DefaultView;
                EmployeeCombo.DisplayMemberPath = "FullName";
                EmployeeCombo.SelectedValuePath = "EmployeeID";

                // По умолчанию выбираем пустую строку
                EmployeeCombo.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки сотрудников: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadUserData()
        {
            try
            {
                string query = "SELECT * FROM SystemUsers_Dip WHERE UserID = @UserID";
                var parameters = new Dictionary<string, object> { { "@UserID", _userId.Value } };
                DataTable user = DatabaseHelper.ExecuteQuery(query, parameters);

                if (user.Rows.Count > 0)
                {
                    DataRow row = user.Rows[0];
                    LoginBox.Text = row["Login"].ToString();

                    if (row["RoleID"] != DBNull.Value)
                        RoleCombo.SelectedValue = row["RoleID"];

                    if (row["EmployeeID"] != DBNull.Value)
                    {
                        EmployeeCombo.SelectedValue = row["EmployeeID"];
                        // Заполняем ФИО и Email из выбранного сотрудника
                        UpdateEmployeeInfo();
                    }
                    else
                    {
                        EmployeeCombo.SelectedIndex = 0;
                        FullNameBox.Text = "";
                        EmailBox.Text = "";
                    }

                    IsActiveCheckBox.IsChecked = Convert.ToBoolean(row["IsActive"]);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Обновление ФИО и Email при выборе сотрудника
        private void UpdateEmployeeInfo()
        {
            if (EmployeeCombo.SelectedItem != null && EmployeeCombo.SelectedValue != null && (int)EmployeeCombo.SelectedValue > 0)
            {
                DataRowView selectedRow = (DataRowView)EmployeeCombo.SelectedItem;
                if (selectedRow != null)
                {
                    FullNameBox.Text = selectedRow["FullName"]?.ToString() ?? "";
                    EmailBox.Text = selectedRow["Email"] != DBNull.Value ? selectedRow["Email"].ToString() : "";
                }
            }
            else
            {
                FullNameBox.Text = "";
                EmailBox.Text = "";
            }
        }

        private void EmployeeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateEmployeeInfo();
        }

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

        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(LoginBox.Text))
            {
                MessageBox.Show("Введите логин", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                LoginBox.Focus();
                return false;
            }

            if (!_userId.HasValue)
            {
                if (PasswordBox.Password.Length < 6)
                {
                    MessageBox.Show("Пароль должен содержать не менее 6 символов", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    PasswordBox.Focus();
                    return false;
                }

                if (PasswordBox.Password != ConfirmPasswordBox.Password)
                {
                    MessageBox.Show("Пароли не совпадают", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    ConfirmPasswordBox.Focus();
                    return false;
                }
            }

            if (RoleCombo.SelectedValue == null)
            {
                MessageBox.Show("Выберите роль пользователя", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInput())
                return;

            try
            {
                int? employeeId = null;
                if (EmployeeCombo.SelectedValue != null && EmployeeCombo.SelectedValue is int && (int)EmployeeCombo.SelectedValue > 0)
                {
                    employeeId = (int)EmployeeCombo.SelectedValue;
                }

                if (_userId.HasValue)
                {
                    string query = @"
                        UPDATE SystemUsers_Dip SET
                            Login = @Login,
                            EmployeeID = @EmployeeID,
                            RoleID = @RoleID,
                            IsActive = @IsActive
                        WHERE UserID = @UserID
                    ";

                    var parameters = new Dictionary<string, object>
                    {
                        { "@Login", LoginBox.Text.Trim() },
                        { "@EmployeeID", employeeId.HasValue ? (object)employeeId.Value : DBNull.Value },
                        { "@RoleID", Convert.ToInt32(RoleCombo.SelectedValue) },
                        { "@IsActive", IsActiveCheckBox.IsChecked ?? true },
                        { "@UserID", _userId.Value }
                    };

                    DatabaseHelper.ExecuteNonQuery(query, parameters);
                    NewUserId = _userId;
                }
                else
                {
                    string checkQuery = "SELECT COUNT(*) FROM SystemUsers_Dip WHERE Login = @Login";
                    var checkParams = new Dictionary<string, object> { { "@Login", LoginBox.Text.Trim() } };
                    int count = Convert.ToInt32(DatabaseHelper.ExecuteScalar(checkQuery, checkParams));

                    if (count > 0)
                    {
                        MessageBox.Show("Пользователь с таким логином уже существует", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    string query = @"
                        INSERT INTO SystemUsers_Dip (Login, PasswordHash, EmployeeID, RoleID, IsActive, CreatedDate)
                        VALUES (@Login, @PasswordHash, @EmployeeID, @RoleID, @IsActive, GETDATE());
                        SELECT SCOPE_IDENTITY();
                    ";

                    string defaultPasswordHash = ComputeSha256Hash("123456");

                    var parameters = new Dictionary<string, object>
                    {
                        { "@Login", LoginBox.Text.Trim() },
                        { "@PasswordHash", defaultPasswordHash },
                        { "@EmployeeID", employeeId.HasValue ? (object)employeeId.Value : DBNull.Value },
                        { "@RoleID", Convert.ToInt32(RoleCombo.SelectedValue) },
                        { "@IsActive", IsActiveCheckBox.IsChecked ?? true }
                    };

                    object result = DatabaseHelper.ExecuteScalar(query, parameters);
                    NewUserId = Convert.ToInt32(result);
                }

                Login = LoginBox.Text.Trim();
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}