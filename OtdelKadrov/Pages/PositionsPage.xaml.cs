using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace OtdelKadrov.Pages
{
    public partial class PositionsPage : Page
    {
        public PositionsPage()
        {
            InitializeComponent();
            LoadPositions();

            AddButton.Click += AddButton_Click;
            EditButton.Click += EditButton_Click;
            DeleteButton.Click += DeleteButton_Click;
            RefreshButton.Click += RefreshButton_Click;

            PositionsGrid.MouseDoubleClick += (s, e) => EditButton_Click(s, e);
        }

        private void LoadPositions()
        {
            try
            {
                string query = @"
                    SELECT 
                        PositionID,
                        PositionName,
                        Salary,
                        ISNULL(Description, '') AS Description
                    FROM Positions_Dip
                    ORDER BY PositionName
                ";

                DataTable positions = DatabaseHelper.ExecuteQuery(query);
                PositionsGrid.ItemsSource = positions.DefaultView;

                DatabaseHelper.LogUserAction("SELECT", "Positions_Dip", null, "Загрузка списка должностей");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке должностей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Dialogs.PositionDialog();
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true)
            {
                LoadPositions();
                DatabaseHelper.LogUserAction("INSERT", "Positions_Dip", dialog.NewPositionId,
                    $"Добавлена должность: {dialog.PositionName}");

                MessageBox.Show("Должность успешно добавлена!", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (PositionsGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите должность для редактирования", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView selectedRow = (DataRowView)PositionsGrid.SelectedItem;
            int positionId = Convert.ToInt32(selectedRow["PositionID"]);
            string positionName = selectedRow["PositionName"].ToString();

            var dialog = new Dialogs.PositionDialog(positionId);
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true)
            {
                LoadPositions();
                DatabaseHelper.LogUserAction("UPDATE", "Positions_Dip", positionId,
                    $"Отредактирована должность: {positionName}");

                MessageBox.Show("Должность успешно обновлена!", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (PositionsGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите должность для удаления", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView selectedRow = (DataRowView)PositionsGrid.SelectedItem;
            int positionId = Convert.ToInt32(selectedRow["PositionID"]);
            string positionName = selectedRow["PositionName"].ToString();

            // Проверка наличия сотрудников на этой должности
            string checkQuery = "SELECT COUNT(*) FROM Employees_Dip WHERE PositionID = @PositionID AND IsActive = 1";
            var checkParams = new Dictionary<string, object> { { "@PositionID", positionId } };
            int employeeCount = Convert.ToInt32(DatabaseHelper.ExecuteScalar(checkQuery, checkParams));

            if (employeeCount > 0)
            {
                MessageBox.Show($"Невозможно удалить должность \"{positionName}\". Её занимают активные сотрудники ({employeeCount} чел.).",
                    "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Вы уверены, что хотите удалить должность \"{positionName}\"?",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    string query = "DELETE FROM Positions_Dip WHERE PositionID = @PositionID";
                    var parameters = new Dictionary<string, object> { { "@PositionID", positionId } };
                    DatabaseHelper.ExecuteNonQuery(query, parameters);

                    DatabaseHelper.LogUserAction("DELETE", "Positions_Dip", positionId,
                        $"Удалена должность: {positionName}");

                    LoadPositions();

                    MessageBox.Show("Должность успешно удалена!", "Информация",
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
            LoadPositions();
            DatabaseHelper.LogUserAction("REFRESH", "Positions_Dip", null, "Обновление списка должностей");
        }
    }
}