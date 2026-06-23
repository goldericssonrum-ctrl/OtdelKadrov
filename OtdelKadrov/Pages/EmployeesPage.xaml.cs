using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace OtdelKadrov.Pages
{
    public partial class EmployeesPage : Page
    {
        private DataView _employeesView;
        private bool _isSearchMode = false;

        public EmployeesPage()
        {
            InitializeComponent();
            LoadEmployees();

            // Подписка на события
            AddButton.Click += AddButton_Click;
            EditButton.Click += EditButton_Click;
            DeleteButton.Click += DeleteButton_Click;
            ViewHistoryButton.Click += ViewHistoryButton_Click;
            RefreshButton.Click += RefreshButton_Click;
            SearchButton.Click += SearchButton_Click;
            ClearSearchButton.Click += ClearSearchButton_Click;

            // Двойной клик для редактирования
            EmployeesGrid.MouseDoubleClick += (s, e) => EditButton_Click(s, e);

            // Поиск при вводе (опционально)
            SearchTextBox.KeyDown += (s, e) => { if (e.Key == Key.Enter) SearchButton_Click(s, e); };
        }

        private void LoadEmployees()
        {
            try
            {
                string query = @"
                    SELECT 
                        e.EmployeeID,
                        e.TabNumber,
                        e.LastName,
                        e.FirstName,
                        e.MiddleName,
                        p.PositionName,
                        d.DepartmentName,
                        e.Phone,
                        e.Email,
                        e.HireDate,
                        e.IsActive
                    FROM Employees_Dip e
                    INNER JOIN Positions_Dip p ON e.PositionID = p.PositionID
                    INNER JOIN Departments_Dip d ON e.DepartmentID = d.DepartmentID
                    ORDER BY e.LastName, e.FirstName
                ";

                DataTable employees = DatabaseHelper.ExecuteQuery(query);
                _employeesView = employees.DefaultView;
                EmployeesGrid.ItemsSource = _employeesView;

                DatabaseHelper.LogUserAction("SELECT", "Employees_Dip", null, "Загрузка списка сотрудников");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке сотрудников: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            string searchText = SearchTextBox.Text.Trim();
            if (string.IsNullOrEmpty(searchText))
            {
                ClearSearch();
                return;
            }

            _isSearchMode = true;
            _employeesView.RowFilter = $"LastName LIKE '%{searchText}%' OR TabNumber LIKE '%{searchText}%' OR FirstName LIKE '%{searchText}%'";
            EmployeesGrid.ItemsSource = _employeesView;
        }

        private void ClearSearchButton_Click(object sender, RoutedEventArgs e)
        {
            ClearSearch();
        }

        private void ClearSearch()
        {
            SearchTextBox.Text = "";
            _isSearchMode = false;
            _employeesView.RowFilter = "";
            EmployeesGrid.ItemsSource = _employeesView;
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Dialogs.EmployeeDialog();
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true)
            {
                LoadEmployees();
                ClearSearch();
                DatabaseHelper.LogUserAction("INSERT", "Employees_Dip", dialog.NewEmployeeId,
                    $"Добавлен сотрудник: {dialog.LastName} {dialog.FirstName}");

                MessageBox.Show("Сотрудник успешно добавлен!", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (EmployeesGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите сотрудника для редактирования", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView selectedRow = (DataRowView)EmployeesGrid.SelectedItem;
            int employeeId = Convert.ToInt32(selectedRow["EmployeeID"]);
            string lastName = selectedRow["LastName"].ToString();
            string firstName = selectedRow["FirstName"].ToString();

            var dialog = new Dialogs.EmployeeDialog(employeeId);
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true)
            {
                LoadEmployees();
                ClearSearch();
                DatabaseHelper.LogUserAction("UPDATE", "Employees_Dip", employeeId,
                    $"Отредактирован сотрудник: {lastName} {firstName}");

                MessageBox.Show("Данные сотрудника успешно обновлены!", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (EmployeesGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите сотрудника для увольнения", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView selectedRow = (DataRowView)EmployeesGrid.SelectedItem;
            int employeeId = Convert.ToInt32(selectedRow["EmployeeID"]);
            string fullName = $"{selectedRow["LastName"]} {selectedRow["FirstName"]} {selectedRow["MiddleName"]}".Trim();
            bool isActive = Convert.ToBoolean(selectedRow["IsActive"]);

            if (!isActive)
            {
                MessageBox.Show("Сотрудник уже уволен", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Вы уверены, что хотите уволить сотрудника {fullName}?",
                "Подтверждение увольнения", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    string query = @"
                        UPDATE Employees_Dip 
                        SET DismissalDate = @DismissalDate, IsActive = 0, UpdatedDate = GETDATE()
                        WHERE EmployeeID = @EmployeeID
                    ";

                    var parameters = new Dictionary<string, object>
                    {
                        { "@EmployeeID", employeeId },
                        { "@DismissalDate", DateTime.Now.Date }
                    };

                    DatabaseHelper.ExecuteNonQuery(query, parameters);

                    // Запись в историю
                    string historyQuery = @"
                        INSERT INTO EmployeeHistory_Dip (EmployeeID, NewPositionName, NewDepartmentName, ChangeType, ChangeReason)
                        SELECT 
                            e.EmployeeID,
                            p.PositionName,
                            d.DepartmentName,
                            'Увольнение',
                            'Приказ об увольнении'
                        FROM Employees_Dip e
                        INNER JOIN Positions_Dip p ON e.PositionID = p.PositionID
                        INNER JOIN Departments_Dip d ON e.DepartmentID = d.DepartmentID
                        WHERE e.EmployeeID = @EmployeeID
                    ";

                    var historyParams = new Dictionary<string, object> { { "@EmployeeID", employeeId } };
                    DatabaseHelper.ExecuteNonQuery(historyQuery, historyParams);

                    DatabaseHelper.LogUserAction("DELETE", "Employees_Dip", employeeId,
                        $"Уволен сотрудник: {fullName}");

                    LoadEmployees();
                    ClearSearch();

                    MessageBox.Show("Сотрудник успешно уволен!", "Информация",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при увольнении: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ViewHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            if (EmployeesGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите сотрудника для просмотра истории", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView selectedRow = (DataRowView)EmployeesGrid.SelectedItem;
            int employeeId = Convert.ToInt32(selectedRow["EmployeeID"]);
            string lastName = selectedRow["LastName"].ToString();
            string firstName = selectedRow["FirstName"].ToString();
            string middleName = selectedRow["MiddleName"]?.ToString() ?? "";
            string tabNumber = selectedRow["TabNumber"].ToString();
            string positionName = selectedRow["PositionName"].ToString();
            string departmentName = selectedRow["DepartmentName"].ToString();

            var historyWindow = new Dialogs.EmployeeHistoryWindow(employeeId, lastName, firstName,
                middleName, tabNumber, positionName, departmentName);
            historyWindow.Owner = Window.GetWindow(this);
            historyWindow.ShowDialog();
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadEmployees();
            ClearSearch();
            DatabaseHelper.LogUserAction("REFRESH", "Employees_Dip", null, "Обновление списка сотрудников");
        }
    }
}