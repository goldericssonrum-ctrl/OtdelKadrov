using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace OtdelKadrov.Pages
{
    public partial class ReportsPage : Page
    {
        public ReportsPage()
        {
            InitializeComponent();

            LoadDepartments();
            LoadMonths();

            GenerateReportButton.Click += GenerateReportButton_Click;
            PrintReportButton.Click += PrintReportButton_Click;
            ExportExcelButton.Click += ExportExcelButton_Click;

            // Обработчики для показа/скрытия параметров в зависимости от выбранного отчета
            EmployeesListReport.Checked += (s, e) => ShowParameters();
            ActiveEmployeesReport.Checked += (s, e) => ShowParameters();
            StaffingReport.Checked += (s, e) => ShowParameters();
            DepartmentReport.Checked += (s, e) => ShowParameters();
            BirthdayReport.Checked += (s, e) => ShowParameters();
            VacancyReport.Checked += (s, e) => ShowParameters();

            // Загружаем отчет по умолчанию
            EmployeesListReport.IsChecked = true;
            GenerateReport();
        }

        private void LoadDepartments()
        {
            try
            {
                string query = "SELECT DepartmentID, DepartmentName FROM Departments_Dip ORDER BY DepartmentName";
                DataTable departments = DatabaseHelper.ExecuteQuery(query);
                DepartmentCombo.ItemsSource = departments.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки подразделений: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadMonths()
        {
            var months = new[]
            {
                new { Id = 1, Name = "Январь" },
                new { Id = 2, Name = "Февраль" },
                new { Id = 3, Name = "Март" },
                new { Id = 4, Name = "Апрель" },
                new { Id = 5, Name = "Май" },
                new { Id = 6, Name = "Июнь" },
                new { Id = 7, Name = "Июль" },
                new { Id = 8, Name = "Август" },
                new { Id = 9, Name = "Сентябрь" },
                new { Id = 10, Name = "Октябрь" },
                new { Id = 11, Name = "Ноябрь" },
                new { Id = 12, Name = "Декабрь" }
            };
            MonthCombo.ItemsSource = months;
            MonthCombo.DisplayMemberPath = "Name";
            MonthCombo.SelectedValuePath = "Id";
            MonthCombo.SelectedValue = DateTime.Now.Month;
        }

        private void ShowParameters()
        {
            // Скрываем все панели
            DepartmentParamPanel.Visibility = Visibility.Collapsed;
            BirthdayParamPanel.Visibility = Visibility.Collapsed;

            if (DepartmentReport.IsChecked == true)
            {
                DepartmentParamPanel.Visibility = Visibility.Visible;
            }
            else if (BirthdayReport.IsChecked == true)
            {
                BirthdayParamPanel.Visibility = Visibility.Visible;
            }
        }

        private void GenerateReport()
        {
            try
            {
                string query = "";
                DataTable reportData = null;

                if (EmployeesListReport.IsChecked == true)
                {
                    query = @"
                        SELECT 
                            e.TabNumber,
                            e.LastName,
                            e.FirstName,
                            e.MiddleName,
                            p.PositionName,
                            d.DepartmentName,
                            e.Phone,
                            e.Email,
                            e.HireDate,
                            CASE WHEN e.IsActive = 1 THEN 'Да' ELSE 'Нет' END AS IsActive
                        FROM Employees_Dip e
                        INNER JOIN Positions_Dip p ON e.PositionID = p.PositionID
                        INNER JOIN Departments_Dip d ON e.DepartmentID = d.DepartmentID
                        ORDER BY e.LastName, e.FirstName
                    ";
                }
                else if (ActiveEmployeesReport.IsChecked == true)
                {
                    query = @"
                        SELECT 
                            e.TabNumber,
                            e.LastName,
                            e.FirstName,
                            e.MiddleName,
                            p.PositionName,
                            d.DepartmentName,
                            e.Phone,
                            e.Email,
                            e.HireDate
                        FROM Employees_Dip e
                        INNER JOIN Positions_Dip p ON e.PositionID = p.PositionID
                        INNER JOIN Departments_Dip d ON e.DepartmentID = d.DepartmentID
                        WHERE e.IsActive = 1
                        ORDER BY e.LastName, e.FirstName
                    ";
                }
                else if (StaffingReport.IsChecked == true)
                {
                    query = @"
                        SELECT 
                            d.DepartmentName,
                            p.PositionName,
                            COUNT(e.EmployeeID) AS EmployeeCount,
                            p.Salary,
                            COUNT(e.EmployeeID) * p.Salary AS TotalSalary
                        FROM Positions_Dip p
                        CROSS JOIN Departments_Dip d
                        LEFT JOIN Employees_Dip e ON e.PositionID = p.PositionID AND e.DepartmentID = d.DepartmentID AND e.IsActive = 1
                        GROUP BY d.DepartmentName, p.PositionName, p.Salary
                        ORDER BY d.DepartmentName, p.PositionName
                    ";
                }
                else if (DepartmentReport.IsChecked == true)
                {
                    int? departmentId = DepartmentCombo.SelectedValue as int?;
                    if (!departmentId.HasValue)
                    {
                        MessageBox.Show("Выберите подразделение", "Предупреждение",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    query = @"
                        SELECT 
                            e.TabNumber,
                            e.LastName,
                            e.FirstName,
                            e.MiddleName,
                            p.PositionName,
                            e.Phone,
                            e.Email,
                            e.HireDate
                        FROM Employees_Dip e
                        INNER JOIN Positions_Dip p ON e.PositionID = p.PositionID
                        WHERE e.DepartmentID = @DepartmentID AND e.IsActive = 1
                        ORDER BY e.LastName, e.FirstName
                    ";

                    var parameters = new Dictionary<string, object> { { "@DepartmentID", departmentId.Value } };
                    reportData = DatabaseHelper.ExecuteQuery(query, parameters);
                    ReportGrid.ItemsSource = reportData.DefaultView;
                    DatabaseHelper.LogUserAction("REPORT", null, null, "Сформирован отчёт по подразделению");
                    return;
                }
                else if (BirthdayReport.IsChecked == true)
                {
                    int month = Convert.ToInt32(MonthCombo.SelectedValue);
                    query = @"
                        SELECT 
                            e.LastName,
                            e.FirstName,
                            e.MiddleName,
                            e.BirthDate,
                            p.PositionName,
                            d.DepartmentName
                        FROM Employees_Dip e
                        INNER JOIN Positions_Dip p ON e.PositionID = p.PositionID
                        INNER JOIN Departments_Dip d ON e.DepartmentID = d.DepartmentID
                        WHERE MONTH(e.BirthDate) = @Month
                        ORDER BY DAY(e.BirthDate), e.LastName
                    ";

                    var parameters = new Dictionary<string, object> { { "@Month", month } };
                    reportData = DatabaseHelper.ExecuteQuery(query, parameters);
                    ReportGrid.ItemsSource = reportData.DefaultView;
                    DatabaseHelper.LogUserAction("REPORT", null, null, "Сформирован отчёт по дням рождения");
                    return;
                }
                else if (VacancyReport.IsChecked == true)
                {
                    query = @"
                        SELECT 
                            d.DepartmentName,
                            p.PositionName,
                            p.Salary,
                            CASE 
                                WHEN COUNT(e.EmployeeID) = 0 THEN 'Вакансия'
                                ELSE 'Занято'
                            END AS Status
                        FROM Positions_Dip p
                        CROSS JOIN Departments_Dip d
                        LEFT JOIN Employees_Dip e ON e.PositionID = p.PositionID AND e.DepartmentID = d.DepartmentID AND e.IsActive = 1
                        GROUP BY d.DepartmentName, p.PositionName, p.Salary
                        HAVING COUNT(e.EmployeeID) = 0
                        ORDER BY d.DepartmentName, p.PositionName
                    ";
                }

                if (!string.IsNullOrEmpty(query))
                {
                    reportData = DatabaseHelper.ExecuteQuery(query);
                    ReportGrid.ItemsSource = reportData.DefaultView;
                    DatabaseHelper.LogUserAction("REPORT", null, null, "Сформирован отчёт");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при формировании отчёта: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GenerateReportButton_Click(object sender, RoutedEventArgs e)
        {
            GenerateReport();
        }

        private void PrintReportButton_Click(object sender, RoutedEventArgs e)
        {
            if (ReportGrid.ItemsSource == null || ReportGrid.Items.Count == 0)
            {
                MessageBox.Show("Нет данных для печати", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBox.Show("Функция печати будет реализована в следующей версии", "Информация",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ExportExcelButton_Click(object sender, RoutedEventArgs e)
        {
            if (ReportGrid.ItemsSource == null || ReportGrid.Items.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBox.Show("Функция экспорта в Excel будет реализована в следующей версии", "Информация",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}