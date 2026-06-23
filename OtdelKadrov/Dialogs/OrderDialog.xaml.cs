using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace OtdelKadrov.Dialogs
{
    public partial class OrderDialog : Window
    {
        private int? _orderId;
        private bool _isReadOnly = false;
        public int? NewOrderId { get; private set; }
        public string OrderNumber { get; private set; }

        public OrderDialog(int? orderId = null, bool isReadOnly = false)
        {
            InitializeComponent();

            _orderId = orderId;
            _isReadOnly = isReadOnly;

            // Загружаем только должности и подразделения (сотрудников не грузим)
            LoadPositions();
            LoadDepartments();

            if (!_orderId.HasValue)
            {
                OrderNumberBox.Text = GenerateOrderNumber();
                OrderDatePicker.SelectedDate = DateTime.Now;
                EffectiveDatePicker.SelectedDate = DateTime.Now;
            }

            OrderTypeCombo.SelectionChanged += OrderTypeCombo_SelectionChanged;

            if (_orderId.HasValue)
            {
                TitleText.Text = _isReadOnly ? "Просмотр приказа" : "Редактирование приказа";
                LoadOrderData();

                if (_isReadOnly)
                {
                    MakeReadOnly();
                }
            }

            SaveButton.Click += SaveButton_Click;
            CancelButton.Click += (s, e) => DialogResult = false;
        }

        private void LoadPositions()
        {
            try
            {
                string query = "SELECT PositionID, PositionName FROM Positions_Dip ORDER BY PositionName";
                DataTable positions = DatabaseHelper.ExecuteQuery(query);

                DataRow emptyRow = positions.NewRow();
                emptyRow["PositionID"] = DBNull.Value;
                emptyRow["PositionName"] = "(Выберите должность)";
                positions.Rows.InsertAt(emptyRow, 0);

                NewPositionCombo.ItemsSource = positions.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки должностей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadDepartments()
        {
            try
            {
                string query = "SELECT DepartmentID, DepartmentName FROM Departments_Dip ORDER BY DepartmentName";
                DataTable departments = DatabaseHelper.ExecuteQuery(query);

                DataRow emptyRow = departments.NewRow();
                emptyRow["DepartmentID"] = DBNull.Value;
                emptyRow["DepartmentName"] = "(Выберите подразделение)";
                departments.Rows.InsertAt(emptyRow, 0);

                NewDepartmentCombo.ItemsSource = departments.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки подразделений: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GenerateOrderNumber()
        {
            string year = DateTime.Now.Year.ToString();
            string month = DateTime.Now.Month.ToString("D2");

            try
            {
                string query = @"
                    SELECT COUNT(*) + 1 FROM Orders_Dip 
                    WHERE YEAR(OrderDate) = @Year
                ";
                var parameters = new Dictionary<string, object> { { "@Year", DateTime.Now.Year } };
                int count = Convert.ToInt32(DatabaseHelper.ExecuteScalar(query, parameters));
                return $"ПР-{year}-{month}-{count:D3}";
            }
            catch
            {
                return $"ПР-{year}-{month}-001";
            }
        }

        private void LoadOrderData()
        {
            try
            {
                string query = "SELECT * FROM Orders_Dip WHERE OrderID = @OrderID";
                var parameters = new Dictionary<string, object> { { "@OrderID", _orderId.Value } };
                DataTable order = DatabaseHelper.ExecuteQuery(query, parameters);

                if (order.Rows.Count > 0)
                {
                    DataRow row = order.Rows[0];
                    OrderNumberBox.Text = row["OrderNumber"].ToString();

                    // Выбор типа приказа
                    string orderType = row["OrderType"].ToString();
                    foreach (ComboBoxItem item in OrderTypeCombo.Items)
                    {
                        if (item.Tag.ToString() == orderType)
                        {
                            OrderTypeCombo.SelectedItem = item;
                            break;
                        }
                    }

                    if (row["OrderDate"] != DBNull.Value)
                        OrderDatePicker.SelectedDate = Convert.ToDateTime(row["OrderDate"]);

                    if (row["EffectiveDate"] != DBNull.Value)
                        EffectiveDatePicker.SelectedDate = Convert.ToDateTime(row["EffectiveDate"]);

                    ContentBox.Text = row["OrderContent"]?.ToString() ?? "";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OrderTypeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ComboBoxItem selected = OrderTypeCombo.SelectedItem as ComboBoxItem;
            if (selected != null && selected.Tag.ToString() == "Перевод")
            {
                TransferGroup.Visibility = Visibility.Visible;
            }
            else
            {
                TransferGroup.Visibility = Visibility.Collapsed;
            }
        }

        private void MakeReadOnly()
        {
            OrderTypeCombo.IsEnabled = false;
            OrderDatePicker.IsEnabled = false;
            EffectiveDatePicker.IsEnabled = false;
            ContentBox.IsEnabled = false;
            NewPositionCombo.IsEnabled = false;
            NewDepartmentCombo.IsEnabled = false;
            SaveButton.Visibility = Visibility.Collapsed;
        }

        private bool ValidateInput()
        {
            if (OrderTypeCombo.SelectedItem == null)
            {
                MessageBox.Show("Выберите тип приказа", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (OrderDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату приказа", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (EffectiveDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату вступления", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (string.IsNullOrWhiteSpace(ContentBox.Text))
            {
                MessageBox.Show("Введите содержание приказа", "Ошибка",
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
                string orderType = ((ComboBoxItem)OrderTypeCombo.SelectedItem).Tag.ToString();

                if (_orderId.HasValue)
                {
                    // Обновление приказа
                    string query = @"
                        UPDATE Orders_Dip SET
                            OrderType = @OrderType,
                            OrderDate = @OrderDate,
                            EffectiveDate = @EffectiveDate,
                            OrderContent = @OrderContent
                        WHERE OrderID = @OrderID
                    ";

                    var parameters = new Dictionary<string, object>
                    {
                        { "@OrderType", orderType },
                        { "@OrderDate", OrderDatePicker.SelectedDate.Value },
                        { "@EffectiveDate", EffectiveDatePicker.SelectedDate.Value },
                        { "@OrderContent", ContentBox.Text.Trim() },
                        { "@OrderID", _orderId.Value }
                    };

                    DatabaseHelper.ExecuteNonQuery(query, parameters);
                    NewOrderId = _orderId;
                }
                else
                {
                    // Создание нового приказа
                    string query = @"
                        INSERT INTO Orders_Dip (OrderNumber, OrderType, CreatedByUserID, OrderDate, EffectiveDate, OrderContent, IsSigned)
                        VALUES (@OrderNumber, @OrderType, @CreatedByUserID, @OrderDate, @EffectiveDate, @OrderContent, 0);
                        SELECT SCOPE_IDENTITY();
                    ";

                    var parameters = new Dictionary<string, object>
                    {
                        { "@OrderNumber", OrderNumberBox.Text.Trim() },
                        { "@OrderType", orderType },
                        { "@CreatedByUserID", DatabaseHelper.CurrentUserID },
                        { "@OrderDate", OrderDatePicker.SelectedDate.Value },
                        { "@EffectiveDate", EffectiveDatePicker.SelectedDate.Value },
                        { "@OrderContent", ContentBox.Text.Trim() }
                    };

                    object result = DatabaseHelper.ExecuteScalar(query, parameters);
                    NewOrderId = Convert.ToInt32(result);

                    // Если это приказ на перевод, обновляем данные сотрудника
                    if (orderType == "Перевод" && NewPositionCombo.SelectedValue != null && NewDepartmentCombo.SelectedValue != null)
                    {
                        // TODO: Здесь нужно обновить данные сотрудника
                        // Для этого нужно знать ID сотрудника, но у нас его нет в Orders_Dip
                        // Пока просто показываем сообщение
                        MessageBox.Show("Для перевода сотрудника необходимо указать ID сотрудника в содержании приказа",
                            "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }

                OrderNumber = OrderNumberBox.Text.Trim();
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {

        }
    }
}