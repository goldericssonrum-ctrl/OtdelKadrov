using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace OtdelKadrov.Pages
{
    public partial class OrdersPage : Page
    {
        public OrdersPage()
        {
            InitializeComponent();
            LoadOrders();
            LoadOrderTypes();

            CreateButton.Click += CreateButton_Click;
            ViewButton.Click += ViewButton_Click;
            SignButton.Click += SignButton_Click;
            PrintOrderButton.Click += PrintOrderButton_Click;
            RefreshButton.Click += RefreshButton_Click;

            OrdersGrid.MouseDoubleClick += (s, e) => ViewButton_Click(s, e);

            OrderTypeFilterCombo.SelectionChanged += FilterCombo_SelectionChanged;
            StartDateFilterPicker.SelectedDateChanged += FilterDate_Changed;
            EndDateFilterPicker.SelectedDateChanged += FilterDate_Changed;
        }

        private void LoadOrders()
        {
            try
            {
                string query = @"
                    SELECT 
                        o.OrderID,
                        o.OrderNumber,
                        o.OrderType,
                        o.OrderDate,
                        o.EffectiveDate,
                        o.OrderContent,
                        u.Login AS CreatedByUser,
                        o.IsSigned
                    FROM Orders_Dip o
                    LEFT JOIN SystemUsers_Dip u ON o.CreatedByUserID = u.UserID
                    ORDER BY o.OrderDate DESC
                ";

                DataTable orders = DatabaseHelper.ExecuteQuery(query);
                OrdersGrid.ItemsSource = orders.DefaultView;

                DatabaseHelper.LogUserAction("SELECT", "Orders_Dip", null, "Загрузка списка приказов");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке приказов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadOrderTypes()
        {
            OrderTypeFilterCombo.Items.Clear();
            OrderTypeFilterCombo.Items.Add(new ComboBoxItem { Content = "Все", Tag = "" });
            OrderTypeFilterCombo.Items.Add(new ComboBoxItem { Content = "Приём", Tag = "Приём" });
            OrderTypeFilterCombo.Items.Add(new ComboBoxItem { Content = "Перевод", Tag = "Перевод" });
            OrderTypeFilterCombo.Items.Add(new ComboBoxItem { Content = "Увольнение", Tag = "Увольнение" });
            OrderTypeFilterCombo.SelectedIndex = 0;
        }

        private void ApplyFilters()
        {
            DataTable dt = OrdersGrid.ItemsSource as DataTable;
            if (dt == null) return;

            string filter = "";

            ComboBoxItem selectedType = OrderTypeFilterCombo.SelectedItem as ComboBoxItem;
            if (selectedType != null && selectedType.Tag.ToString() != "")
            {
                filter = $"OrderType = '{selectedType.Tag}'";
            }

            if (StartDateFilterPicker.SelectedDate.HasValue)
            {
                string dateFilter = $"OrderDate >= #{StartDateFilterPicker.SelectedDate.Value:yyyy-MM-dd}#";
                filter = string.IsNullOrEmpty(filter) ? dateFilter : $"{filter} AND {dateFilter}";
            }

            if (EndDateFilterPicker.SelectedDate.HasValue)
            {
                string dateFilter = $"OrderDate <= #{EndDateFilterPicker.SelectedDate.Value.AddDays(1):yyyy-MM-dd}#";
                filter = string.IsNullOrEmpty(filter) ? dateFilter : $"{filter} AND {dateFilter}";
            }

            dt.DefaultView.RowFilter = filter;
        }

        private void FilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void FilterDate_Changed(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void CreateButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Dialogs.OrderDialog();
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true)
            {
                LoadOrders();
                DatabaseHelper.LogUserAction("INSERT", "Orders_Dip", dialog.NewOrderId,
                    $"Создан приказ: {dialog.OrderNumber}");

                MessageBox.Show("Приказ успешно создан!", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void ViewButton_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите приказ для просмотра", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView selectedRow = (DataRowView)OrdersGrid.SelectedItem;
            int orderId = Convert.ToInt32(selectedRow["OrderID"]);

            var dialog = new Dialogs.OrderDialog(orderId, true);
            dialog.Owner = Window.GetWindow(this);
            dialog.ShowDialog();
        }

        private void SignButton_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите приказ для подписания", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView selectedRow = (DataRowView)OrdersGrid.SelectedItem;
            int orderId = Convert.ToInt32(selectedRow["OrderID"]);
            string orderNumber = selectedRow["OrderNumber"].ToString();
            bool isSigned = Convert.ToBoolean(selectedRow["IsSigned"]);

            if (isSigned)
            {
                MessageBox.Show("Приказ уже подписан", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show($"Подписать приказ №{orderNumber}?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    string query = "UPDATE Orders_Dip SET IsSigned = 1 WHERE OrderID = @OrderID";
                    var parameters = new Dictionary<string, object> { { "@OrderID", orderId } };
                    DatabaseHelper.ExecuteNonQuery(query, parameters);

                    DatabaseHelper.LogUserAction("UPDATE", "Orders_Dip", orderId,
                        $"Подписан приказ: {orderNumber}");

                    LoadOrders();

                    MessageBox.Show("Приказ подписан!", "Информация",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при подписании: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void PrintOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите приказ для печати", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBox.Show("Функция печати будет реализована в следующей версии", "Информация",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadOrders();
            DatabaseHelper.LogUserAction("REFRESH", "Orders_Dip", null, "Обновление списка приказов");
        }
    }
}