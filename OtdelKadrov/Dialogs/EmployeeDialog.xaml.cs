using System;
using System.Collections.Generic;
using System.Data;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace OtdelKadrov.Dialogs
{
    public partial class EmployeeDialog : Window
    {
        private int? _employeeId;
        public int? NewEmployeeId { get; private set; }
        public string LastName { get; private set; }
        public string FirstName { get; private set; }

        public EmployeeDialog(int? employeeId = null)
        {
            InitializeComponent();
            _employeeId = employeeId;

            LoadDepartments();
            LoadPositions();

            if (_employeeId.HasValue)
            {
                TitleText.Text = "Редактирование сотрудника";
                LoadEmployeeData();
            }

            SaveButton.Click += SaveButton_Click;
            CancelButton.Click += (s, e) => DialogResult = false;
        }

        // =====================================================
        // ЗАГРУЗКА СПРАВОЧНИКОВ
        // =====================================================

        private void LoadDepartments()
        {
            try
            {
                string query = "SELECT DepartmentID, DepartmentName FROM Departments_Dip ORDER BY DepartmentName";
                DataTable departments = DatabaseHelper.ExecuteQuery(query);
                DepartmentCombo.ItemsSource = departments.DefaultView;
                DepartmentCombo.DisplayMemberPath = "DepartmentName";
                DepartmentCombo.SelectedValuePath = "DepartmentID";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки подразделений: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadPositions()
        {
            try
            {
                string query = "SELECT PositionID, PositionName FROM Positions_Dip ORDER BY PositionName";
                DataTable positions = DatabaseHelper.ExecuteQuery(query);
                PositionCombo.ItemsSource = positions.DefaultView;
                PositionCombo.DisplayMemberPath = "PositionName";
                PositionCombo.SelectedValuePath = "PositionID";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки должностей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadEmployeeData()
        {
            try
            {
                string query = "SELECT * FROM Employees_Dip WHERE EmployeeID = @EmployeeID";
                var parameters = new Dictionary<string, object> { { "@EmployeeID", _employeeId.Value } };
                DataTable employee = DatabaseHelper.ExecuteQuery(query, parameters);

                if (employee.Rows.Count > 0)
                {
                    DataRow row = employee.Rows[0];

                    TabNumberBox.Text = row["TabNumber"].ToString();
                    LastNameBox.Text = row["LastName"].ToString();
                    FirstNameBox.Text = row["FirstName"].ToString();
                    MiddleNameBox.Text = row["MiddleName"]?.ToString() ?? "";

                    if (row["BirthDate"] != DBNull.Value)
                        BirthDatePicker.SelectedDate = Convert.ToDateTime(row["BirthDate"]);

                    PhoneBox.Text = row["Phone"].ToString();
                    EmailBox.Text = row["Email"]?.ToString() ?? "";
                    AddressBox.Text = row["Address"].ToString();

                    PassportSeriesBox.Text = row["PassportSeries"].ToString();
                    PassportNumberBox.Text = row["PassportNumber"].ToString();
                    PassportIssuedByBox.Text = row["PassportIssuedBy"].ToString();

                    if (row["PassportIssueDate"] != DBNull.Value)
                        PassportIssueDatePicker.SelectedDate = Convert.ToDateTime(row["PassportIssueDate"]);

                    if (row["HireDate"] != DBNull.Value)
                        HireDatePicker.SelectedDate = Convert.ToDateTime(row["HireDate"]);

                    INNBox.Text = row["INN"]?.ToString() ?? "";

                    if (row["DepartmentID"] != DBNull.Value)
                        DepartmentCombo.SelectedValue = row["DepartmentID"];

                    if (row["PositionID"] != DBNull.Value)
                        PositionCombo.SelectedValue = row["PositionID"];
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных сотрудника: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // =====================================================
        // ВАЛИДАЦИЯ ПОЛЕЙ
        // =====================================================

        private bool ValidateTabNumber(string tabNumber)
        {
            if (string.IsNullOrWhiteSpace(tabNumber))
            {
                ShowValidationError(TabNumberBox, "Табельный номер обязателен для заполнения");
                return false;
            }

            if (tabNumber.Length > 20)
            {
                ShowValidationError(TabNumberBox, "Табельный номер не должен превышать 20 символов");
                return false;
            }

            string checkQuery = @"
                SELECT COUNT(*) FROM Employees_Dip 
                WHERE TabNumber = @TabNumber 
                AND (@EmployeeID IS NULL OR EmployeeID != @EmployeeID)
            ";
            var parameters = new Dictionary<string, object>
            {
                { "@TabNumber", tabNumber },
                { "@EmployeeID", _employeeId.HasValue ? (object)_employeeId.Value : DBNull.Value }
            };
            int count = Convert.ToInt32(DatabaseHelper.ExecuteScalar(checkQuery, parameters));

            if (count > 0)
            {
                ShowValidationError(TabNumberBox, "Сотрудник с таким табельным номером уже существует");
                return false;
            }

            ClearValidationError(TabNumberBox);
            return true;
        }

        private bool ValidateLastName(string lastName)
        {
            if (string.IsNullOrWhiteSpace(lastName))
            {
                ShowValidationError(LastNameBox, "Фамилия обязательна для заполнения");
                return false;
            }

            if (lastName.Length > 50)
            {
                ShowValidationError(LastNameBox, "Фамилия не должна превышать 50 символов");
                return false;
            }

            if (!Regex.IsMatch(lastName, @"^[а-яА-Яa-zA-Z\-]+$"))
            {
                ShowValidationError(LastNameBox, "Фамилия должна содержать только буквы и дефис");
                return false;
            }

            ClearValidationError(LastNameBox);
            return true;
        }

        private bool ValidateFirstName(string firstName)
        {
            if (string.IsNullOrWhiteSpace(firstName))
            {
                ShowValidationError(FirstNameBox, "Имя обязательно для заполнения");
                return false;
            }

            if (firstName.Length > 50)
            {
                ShowValidationError(FirstNameBox, "Имя не должно превышать 50 символов");
                return false;
            }

            if (!Regex.IsMatch(firstName, @"^[а-яА-Яa-zA-Z\-]+$"))
            {
                ShowValidationError(FirstNameBox, "Имя должно содержать только буквы и дефис");
                return false;
            }

            ClearValidationError(FirstNameBox);
            return true;
        }

        private bool ValidateBirthDate(DateTime? birthDate)
        {
            if (!birthDate.HasValue)
            {
                ShowValidationError(BirthDatePicker, "Дата рождения обязательна для заполнения");
                return false;
            }

            var today = DateTime.Today;
            var age = today.Year - birthDate.Value.Year;
            if (birthDate.Value.Date > today.AddYears(-age)) age--;

            if (age < 14)
            {
                ShowValidationError(BirthDatePicker, "Возраст сотрудника должен быть не менее 14 лет");
                return false;
            }

            if (age > 100)
            {
                ShowValidationError(BirthDatePicker, "Некорректная дата рождения");
                return false;
            }

            ClearValidationError(BirthDatePicker);
            return true;
        }

        private bool ValidatePassportSeries(string series)
        {
            if (string.IsNullOrWhiteSpace(series))
            {
                ShowValidationError(PassportSeriesBox, "Серия паспорта обязательна для заполнения");
                return false;
            }

            if (!Regex.IsMatch(series, @"^\d{4}$"))
            {
                ShowValidationError(PassportSeriesBox, "Серия паспорта должна содержать 4 цифры");
                return false;
            }

            ClearValidationError(PassportSeriesBox);
            return true;
        }

        private bool ValidatePassportNumber(string number)
        {
            if (string.IsNullOrWhiteSpace(number))
            {
                ShowValidationError(PassportNumberBox, "Номер паспорта обязателен для заполнения");
                return false;
            }

            if (!Regex.IsMatch(number, @"^\d{6}$"))
            {
                ShowValidationError(PassportNumberBox, "Номер паспорта должен содержать 6 цифр");
                return false;
            }

            ClearValidationError(PassportNumberBox);
            return true;
        }

        private bool ValidatePassportIssueDate(DateTime? issueDate)
        {
            if (!issueDate.HasValue)
            {
                ShowValidationError(PassportIssueDatePicker, "Дата выдачи паспорта обязательна");
                return false;
            }

            if (issueDate.Value > DateTime.Today)
            {
                ShowValidationError(PassportIssueDatePicker, "Дата выдачи не может быть в будущем");
                return false;
            }

            if (issueDate.Value < new DateTime(1997, 1, 1))
            {
                ShowValidationError(PassportIssueDatePicker, "Дата выдачи паспорта указана некорректно (паспорта нового образца с 1997 года)");
                return false;
            }

            ClearValidationError(PassportIssueDatePicker);
            return true;
        }

        private bool ValidatePhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
            {
                ShowValidationError(PhoneBox, "Номер телефона обязателен для заполнения");
                return false;
            }

            string cleanPhone = Regex.Replace(phone, @"[^\d+]", "");

            if (!Regex.IsMatch(cleanPhone, @"^(\+7|8)\d{10}$"))
            {
                ShowValidationError(PhoneBox, "Введите корректный номер телефона (например: +79161234567 или 89161234567)");
                return false;
            }

            ClearValidationError(PhoneBox);
            return true;
        }

        private bool ValidateEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                ClearValidationError(EmailBox);
                return true;
            }

            if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                ShowValidationError(EmailBox, "Введите корректный адрес электронной почты");
                return false;
            }

            ClearValidationError(EmailBox);
            return true;
        }

        private bool ValidateAddress(string address)
        {
            if (string.IsNullOrWhiteSpace(address))
            {
                ShowValidationError(AddressBox, "Адрес обязателен для заполнения");
                return false;
            }

            if (address.Length > 200)
            {
                ShowValidationError(AddressBox, "Адрес не должен превышать 200 символов");
                return false;
            }

            ClearValidationError(AddressBox);
            return true;
        }

        private bool ValidateINN(string inn)
        {
            if (string.IsNullOrWhiteSpace(inn))
            {
                ClearValidationError(INNBox);
                return true;
            }

            if (!Regex.IsMatch(inn, @"^\d{12}$"))
            {
                ShowValidationError(INNBox, "ИНН должен содержать 12 цифр");
                return false;
            }

            ClearValidationError(INNBox);
            return true;
        }

        private bool ValidateHireDate(DateTime? hireDate)
        {
            if (!hireDate.HasValue)
            {
                ShowValidationError(HireDatePicker, "Дата приёма обязательна для заполнения");
                return false;
            }

            if (hireDate.Value > DateTime.Today)
            {
                ShowValidationError(HireDatePicker, "Дата приёма не может быть в будущем");
                return false;
            }

            ClearValidationError(HireDatePicker);
            return true;
        }

        private bool ValidateDepartment()
        {
            if (DepartmentCombo.SelectedValue == null)
            {
                ShowValidationError(DepartmentCombo, "Выберите подразделение");
                return false;
            }

            ClearValidationError(DepartmentCombo);
            return true;
        }

        private bool ValidatePosition()
        {
            if (PositionCombo.SelectedValue == null)
            {
                ShowValidationError(PositionCombo, "Выберите должность");
                return false;
            }

            ClearValidationError(PositionCombo);
            return true;
        }

        // =====================================================
        // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ
        // =====================================================

        private void ShowValidationError(Control control, string message)
        {
            control.BorderBrush = System.Windows.Media.Brushes.Red;
            control.BorderThickness = new Thickness(1);
            control.ToolTip = message;
        }

        private void ClearValidationError(Control control)
        {
            control.BorderBrush = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#BDC3C7");
            control.ToolTip = null;
        }

        private string FormatPhone(string phone)
        {
            string cleanPhone = Regex.Replace(phone, @"[^\d]", "");

            if (cleanPhone.Length == 11)
            {
                if (cleanPhone.StartsWith("8"))
                {
                    return "+7" + cleanPhone.Substring(1);
                }
                else if (cleanPhone.StartsWith("7"))
                {
                    return "+7" + cleanPhone.Substring(1);
                }
            }

            return phone;
        }

        private bool ValidateAll()
        {
            bool isValid = true;

            isValid &= ValidateTabNumber(TabNumberBox.Text.Trim());
            isValid &= ValidateLastName(LastNameBox.Text.Trim());
            isValid &= ValidateFirstName(FirstNameBox.Text.Trim());
            isValid &= ValidateBirthDate(BirthDatePicker.SelectedDate);
            isValid &= ValidatePassportSeries(PassportSeriesBox.Text.Trim());
            isValid &= ValidatePassportNumber(PassportNumberBox.Text.Trim());
            isValid &= ValidatePassportIssueDate(PassportIssueDatePicker.SelectedDate);
            isValid &= ValidatePhone(PhoneBox.Text.Trim());
            isValid &= ValidateEmail(EmailBox.Text.Trim());
            isValid &= ValidateAddress(AddressBox.Text.Trim());
            isValid &= ValidateINN(INNBox.Text.Trim());
            isValid &= ValidateHireDate(HireDatePicker.SelectedDate);
            isValid &= ValidateDepartment();
            isValid &= ValidatePosition();

            return isValid;
        }

        // =====================================================
        // ОБРАБОТЧИКИ СОБЫТИЙ ВАЛИДАЦИИ
        // =====================================================

        private void TabNumberBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ValidateTabNumber(TabNumberBox.Text.Trim());
        }

        private void LastNameBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ValidateLastName(LastNameBox.Text.Trim());
        }

        private void FirstNameBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ValidateFirstName(FirstNameBox.Text.Trim());
        }

        private void BirthDatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            ValidateBirthDate(BirthDatePicker.SelectedDate);
        }

        private void PassportIssueDatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            ValidatePassportIssueDate(PassportIssueDatePicker.SelectedDate);
        }

        private void HireDatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            ValidateHireDate(HireDatePicker.SelectedDate);
        }

        // =====================================================
        // СОХРАНЕНИЕ
        // =====================================================

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateAll())
            {
                MessageBox.Show("Пожалуйста, исправьте отмеченные ошибки в форме.",
                    "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                string formattedPhone = FormatPhone(PhoneBox.Text.Trim());

                if (_employeeId.HasValue)
                {
                    string query = @"
                        UPDATE Employees_Dip SET
                            TabNumber = @TabNumber,
                            LastName = @LastName,
                            FirstName = @FirstName,
                            MiddleName = @MiddleName,
                            BirthDate = @BirthDate,
                            PassportSeries = @PassportSeries,
                            PassportNumber = @PassportNumber,
                            PassportIssuedBy = @PassportIssuedBy,
                            PassportIssueDate = @PassportIssueDate,
                            INN = @INN,
                            Phone = @Phone,
                            Email = @Email,
                            Address = @Address,
                            DepartmentID = @DepartmentID,
                            PositionID = @PositionID,
                            HireDate = @HireDate,
                            UpdatedDate = GETDATE()
                        WHERE EmployeeID = @EmployeeID
                    ";

                    var parameters = GetParameters();
                    parameters.Add("@EmployeeID", _employeeId.Value);
                    parameters["@Phone"] = formattedPhone;

                    DatabaseHelper.ExecuteNonQuery(query, parameters);
                    NewEmployeeId = _employeeId;
                }
                else
                {
                    string query = @"
                        INSERT INTO Employees_Dip (
                            TabNumber, LastName, FirstName, MiddleName, BirthDate,
                            PassportSeries, PassportNumber, PassportIssuedBy, PassportIssueDate,
                            INN, Phone, Email, Address, DepartmentID, PositionID, HireDate, IsActive
                        ) VALUES (
                            @TabNumber, @LastName, @FirstName, @MiddleName, @BirthDate,
                            @PassportSeries, @PassportNumber, @PassportIssuedBy, @PassportIssueDate,
                            @INN, @Phone, @Email, @Address, @DepartmentID, @PositionID, @HireDate, 1
                        );
                        SELECT SCOPE_IDENTITY();
                    ";

                    var parameters = GetParameters();
                    parameters["@Phone"] = formattedPhone;

                    object result = DatabaseHelper.ExecuteScalar(query, parameters);
                    NewEmployeeId = Convert.ToInt32(result);

                    string historyQuery = @"
                        INSERT INTO EmployeeHistory_Dip (EmployeeID, NewPositionName, NewDepartmentName, ChangeType, ChangeReason)
                        SELECT 
                            @EmployeeID,
                            p.PositionName,
                            d.DepartmentName,
                            'Приём',
                            'Приказ о приёме на работу'
                        FROM Positions_Dip p, Departments_Dip d
                        WHERE p.PositionID = @PositionID AND d.DepartmentID = @DepartmentID
                    ";

                    var historyParams = new Dictionary<string, object>
                    {
                        { "@EmployeeID", NewEmployeeId.Value },
                        { "@PositionID", Convert.ToInt32(PositionCombo.SelectedValue) },
                        { "@DepartmentID", Convert.ToInt32(DepartmentCombo.SelectedValue) }
                    };
                    DatabaseHelper.ExecuteNonQuery(historyQuery, historyParams);
                }

                LastName = LastNameBox.Text.Trim();
                FirstName = FirstNameBox.Text.Trim();

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private Dictionary<string, object> GetParameters()
        {
            return new Dictionary<string, object>
            {
                { "@TabNumber", TabNumberBox.Text.Trim() },
                { "@LastName", LastNameBox.Text.Trim() },
                { "@FirstName", FirstNameBox.Text.Trim() },
                { "@MiddleName", string.IsNullOrWhiteSpace(MiddleNameBox.Text) ? null : MiddleNameBox.Text.Trim() },
                { "@BirthDate", BirthDatePicker.SelectedDate.Value },
                { "@PassportSeries", PassportSeriesBox.Text.Trim() },
                { "@PassportNumber", PassportNumberBox.Text.Trim() },
                { "@PassportIssuedBy", PassportIssuedByBox.Text.Trim() },
                { "@PassportIssueDate", PassportIssueDatePicker.SelectedDate.Value },
                { "@INN", string.IsNullOrWhiteSpace(INNBox.Text) ? null : INNBox.Text.Trim() },
                { "@Phone", PhoneBox.Text.Trim() },
                { "@Email", string.IsNullOrWhiteSpace(EmailBox.Text) ? null : EmailBox.Text.Trim() },
                { "@Address", AddressBox.Text.Trim() },
                { "@DepartmentID", Convert.ToInt32(DepartmentCombo.SelectedValue) },
                { "@PositionID", Convert.ToInt32(PositionCombo.SelectedValue) },
                { "@HireDate", HireDatePicker.SelectedDate.Value }
            };
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {

        }
    }
}