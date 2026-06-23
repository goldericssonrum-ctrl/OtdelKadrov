using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;

namespace OtdelKadrov.Dialogs
{
    public partial class DepartmentDialog : Window
    {
        private int? _departmentId;
        public int? NewDepartmentId { get; private set; }
        public string DepartmentName { get; private set; }

        public DepartmentDialog(int? departmentId = null)
        {
            InitializeComponent();

            // Копируем стили из главного окна
            Resources.MergedDictionaries.Add(Application.Current.Resources);

            _departmentId = departmentId;

            LoadManagers();

            if (_departmentId.HasValue)
            {
                TitleText.Text = "Редактирование подразделения";
                LoadDepartmentData();
            }

            SaveButton.Click += SaveButton_Click;
            CancelButton.Click += (s, e) => DialogResult = false;
        }

        private void LoadManagers()
        {
            try
            {
                string query = @"
                    SELECT EmployeeID, LastName + ' ' + FirstName + ISNULL(' ' + MiddleName, '') AS FullName
                    FROM Employees_Dip
                    WHERE IsActive = 1
                    ORDER BY LastName, FirstName
                ";
                DataTable managers = DatabaseHelper.ExecuteQuery(query);

                // Добавляем пустую строку для выбора "Без руководителя"
                DataRow emptyRow = managers.NewRow();
                emptyRow["EmployeeID"] = DBNull.Value;
                emptyRow["FullName"] = "(Не выбран)";
                managers.Rows.InsertAt(emptyRow, 0);

                ManagerCombo.ItemsSource = managers.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки руководителей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadDepartmentData()
        {
            try
            {
                string query = "SELECT * FROM Departments_Dip WHERE DepartmentID = @DepartmentID";
                var parameters = new Dictionary<string, object> { { "@DepartmentID", _departmentId.Value } };
                DataTable department = DatabaseHelper.ExecuteQuery(query, parameters);

                if (department.Rows.Count > 0)
                {
                    DataRow row = department.Rows[0];
                    DepartmentNameBox.Text = row["DepartmentName"].ToString();
                    LocationBox.Text = row["Location"]?.ToString() ?? "";
                    PhoneBox.Text = row["Phone"]?.ToString() ?? "";

                    if (row["ManagerID"] != DBNull.Value)
                        ManagerCombo.SelectedValue = row["ManagerID"];
                    else
                        ManagerCombo.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(DepartmentNameBox.Text))
            {
                MessageBox.Show("Введите наименование подразделения", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                DepartmentNameBox.Focus();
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
                int? managerId = null;
                if (ManagerCombo.SelectedValue != null && ManagerCombo.SelectedValue is int)
                {
                    managerId = (int)ManagerCombo.SelectedValue;
                }

                if (_departmentId.HasValue)
                {
                    // Обновление
                    string query = @"
                        UPDATE Departments_Dip SET
                            DepartmentName = @DepartmentName,
                            Location = @Location,
                            Phone = @Phone,
                            ManagerID = @ManagerID
                        WHERE DepartmentID = @DepartmentID
                    ";

                    var parameters = new Dictionary<string, object>
                    {
                        { "@DepartmentName", DepartmentNameBox.Text.Trim() },
                        { "@Location", string.IsNullOrWhiteSpace(LocationBox.Text) ? null : LocationBox.Text.Trim() },
                        { "@Phone", string.IsNullOrWhiteSpace(PhoneBox.Text) ? null : PhoneBox.Text.Trim() },
                        { "@ManagerID", managerId.HasValue ? (object)managerId.Value : DBNull.Value },
                        { "@DepartmentID", _departmentId.Value }
                    };

                    DatabaseHelper.ExecuteNonQuery(query, parameters);
                    NewDepartmentId = _departmentId;
                }
                else
                {
                    // Добавление
                    string query = @"
                        INSERT INTO Departments_Dip (DepartmentName, Location, Phone, ManagerID)
                        VALUES (@DepartmentName, @Location, @Phone, @ManagerID);
                        SELECT SCOPE_IDENTITY();
                    ";

                    var parameters = new Dictionary<string, object>
                    {
                        { "@DepartmentName", DepartmentNameBox.Text.Trim() },
                        { "@Location", string.IsNullOrWhiteSpace(LocationBox.Text) ? null : LocationBox.Text.Trim() },
                        { "@Phone", string.IsNullOrWhiteSpace(PhoneBox.Text) ? null : PhoneBox.Text.Trim() },
                        { "@ManagerID", managerId.HasValue ? (object)managerId.Value : DBNull.Value }
                    };

                    object result = DatabaseHelper.ExecuteScalar(query, parameters);
                    NewDepartmentId = Convert.ToInt32(result);
                }

                DepartmentName = DepartmentNameBox.Text.Trim();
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