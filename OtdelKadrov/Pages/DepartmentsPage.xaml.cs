using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace OtdelKadrov.Pages
{
    public partial class DepartmentsPage : Page
    {
        public DepartmentsPage()
        {
            InitializeComponent();
            LoadDepartments();

            AddButton.Click += AddButton_Click;
            EditButton.Click += EditButton_Click;
            DeleteButton.Click += DeleteButton_Click;
            RefreshButton.Click += RefreshButton_Click;

            DepartmentsGrid.MouseDoubleClick += (s, e) => EditButton_Click(s, e);
        }

        private void LoadDepartments()
        {
            try
            {
                string query = @"
                    SELECT 
                        d.DepartmentID,
                        d.DepartmentName,
                        d.Location,
                        d.Phone,
                        ISNULL(e.LastName + ' ' + e.FirstName, '') AS ManagerName
                    FROM Departments_Dip d
                    LEFT JOIN Employees_Dip e ON d.ManagerID = e.EmployeeID
                    ORDER BY d.DepartmentName
                ";

                DataTable departments = DatabaseHelper.ExecuteQuery(query);
                DepartmentsGrid.ItemsSource = departments.DefaultView;

                DatabaseHelper.LogUserAction("SELECT", "Departments_Dip", null, "Загрузка списка подразделений");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке подразделений: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Dialogs.DepartmentDialog();
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true)
            {
                LoadDepartments();
                DatabaseHelper.LogUserAction("INSERT", "Departments_Dip", dialog.NewDepartmentId,
                    $"Добавлено подразделение: {dialog.DepartmentName}");

                MessageBox.Show("Подразделение успешно добавлено!", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (DepartmentsGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите подразделение для редактирования", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView selectedRow = (DataRowView)DepartmentsGrid.SelectedItem;
            int departmentId = Convert.ToInt32(selectedRow["DepartmentID"]);
            string departmentName = selectedRow["DepartmentName"].ToString();

            var dialog = new Dialogs.DepartmentDialog(departmentId);
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true)
            {
                LoadDepartments();
                DatabaseHelper.LogUserAction("UPDATE", "Departments_Dip", departmentId,
                    $"Отредактировано подразделение: {departmentName}");

                MessageBox.Show("Подразделение успешно обновлено!", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (DepartmentsGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите подразделение для удаления", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView selectedRow = (DataRowView)DepartmentsGrid.SelectedItem;
            int departmentId = Convert.ToInt32(selectedRow["DepartmentID"]);
            string departmentName = selectedRow["DepartmentName"].ToString();

            // Проверка наличия сотрудников в подразделении
            string checkQuery = "SELECT COUNT(*) FROM Employees_Dip WHERE DepartmentID = @DepartmentID AND IsActive = 1";
            var checkParams = new Dictionary<string, object> { { "@DepartmentID", departmentId } };
            int employeeCount = Convert.ToInt32(DatabaseHelper.ExecuteScalar(checkQuery, checkParams));

            if (employeeCount > 0)
            {
                MessageBox.Show($"Невозможно удалить подразделение \"{departmentName}\". В нём числятся активные сотрудники ({employeeCount} чел.).",
                    "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Вы уверены, что хотите удалить подразделение \"{departmentName}\"?",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    string query = "DELETE FROM Departments_Dip WHERE DepartmentID = @DepartmentID";
                    var parameters = new Dictionary<string, object> { { "@DepartmentID", departmentId } };
                    DatabaseHelper.ExecuteNonQuery(query, parameters);

                    DatabaseHelper.LogUserAction("DELETE", "Departments_Dip", departmentId,
                        $"Удалено подразделение: {departmentName}");

                    LoadDepartments();

                    MessageBox.Show("Подразделение успешно удалено!", "Информация",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadDepartments();
            DatabaseHelper.LogUserAction("REFRESH", "Departments_Dip", null, "Обновление списка подразделений");
        }
    }
}