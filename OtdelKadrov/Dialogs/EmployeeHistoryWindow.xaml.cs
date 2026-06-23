using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;

namespace OtdelKadrov.Dialogs
{
    public partial class EmployeeHistoryWindow : Window
    {
        private int _employeeId;

        public EmployeeHistoryWindow(int employeeId, string lastName, string firstName, string middleName,
                                      string tabNumber, string positionName, string departmentName)
        {
            InitializeComponent();

            _employeeId = employeeId;
            string fullName = $"{lastName} {firstName} {middleName}".Trim();

            EmployeeNameText.Text = fullName;
            EmployeeInfoText.Text = $"Табельный номер: {tabNumber} | Должность: {positionName} | Подразделение: {departmentName}";

            FilterButton.Click += FilterButton_Click;
            PrintButton.Click += PrintButton_Click;
            CloseButton.Click += (s, e) => Close();

            LoadHistory();
        }

        private void LoadHistory()
        {
            try
            {
                string query = @"
                    SELECT 
                        ChangeDate,
                        ChangeType,
                        ISNULL(OldPositionName, '') AS OldPositionName,
                        NewPositionName,
                        ISNULL(OldDepartmentName, '') AS OldDepartmentName,
                        NewDepartmentName,
                        ISNULL(OldSalary, 0) AS OldSalary,
                        ISNULL(NewSalary, 0) AS NewSalary,
                        ISNULL(ChangeReason, '') AS ChangeReason,
                        ISNULL(OrderNumber, '') AS OrderNumber
                    FROM EmployeeHistory_Dip
                    WHERE EmployeeID = @EmployeeID
                    ORDER BY ChangeDate DESC
                ";

                var parameters = new Dictionary<string, object> { { "@EmployeeID", _employeeId } };
                DataTable data = DatabaseHelper.ExecuteQuery(query, parameters);
                HistoryGrid.ItemsSource = data.DefaultView;
                StatusText.Text = $"Найдено записей: {data.Rows.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке истории: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                StatusText.Text = "Ошибка загрузки данных";
            }
        }

        private void ApplyFilter()
        {
            try
            {
                string query = @"
                    SELECT 
                        ChangeDate,
                        ChangeType,
                        ISNULL(OldPositionName, '') AS OldPositionName,
                        NewPositionName,
                        ISNULL(OldDepartmentName, '') AS OldDepartmentName,
                        NewDepartmentName,
                        ISNULL(OldSalary, 0) AS OldSalary,
                        ISNULL(NewSalary, 0) AS NewSalary,
                        ISNULL(ChangeReason, '') AS ChangeReason,
                        ISNULL(OrderNumber, '') AS OrderNumber
                    FROM EmployeeHistory_Dip
                    WHERE EmployeeID = @EmployeeID
                ";

                var parameters = new Dictionary<string, object> { { "@EmployeeID", _employeeId } };

                if (StartDatePicker.SelectedDate.HasValue)
                {
                    query += " AND ChangeDate >= @StartDate";
                    parameters.Add("@StartDate", StartDatePicker.SelectedDate.Value);
                }

                if (EndDatePicker.SelectedDate.HasValue)
                {
                    query += " AND ChangeDate <= @EndDate";
                    parameters.Add("@EndDate", EndDatePicker.SelectedDate.Value.AddDays(1));
                }

                query += " ORDER BY ChangeDate DESC";

                DataTable data = DatabaseHelper.ExecuteQuery(query, parameters);
                HistoryGrid.ItemsSource = data.DefaultView;
                StatusText.Text = $"Найдено записей: {data.Rows.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при фильтрации: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FilterButton_Click(object sender, RoutedEventArgs e)
        {
            ApplyFilter();
        }

        private void PrintButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функция печати будет реализована позже", "Информация",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}