using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;

namespace OtdelKadrov.Dialogs
{
    public partial class PositionDialog : Window
    {
        private int? _positionId;
        public int? NewPositionId { get; private set; }
        public string PositionName { get; private set; }

        public PositionDialog(int? positionId = null)
        {
            InitializeComponent();

            Resources.MergedDictionaries.Add(Application.Current.Resources);

            _positionId = positionId;

            if (_positionId.HasValue)
            {
                TitleText.Text = "Редактирование должности";
                LoadPositionData();
            }

            SaveButton.Click += SaveButton_Click;
            CancelButton.Click += (s, e) => DialogResult = false;
        }

        private void LoadPositionData()
        {
            try
            {
                string query = "SELECT * FROM Positions_Dip WHERE PositionID = @PositionID";
                var parameters = new Dictionary<string, object> { { "@PositionID", _positionId.Value } };
                DataTable position = DatabaseHelper.ExecuteQuery(query, parameters);

                if (position.Rows.Count > 0)
                {
                    DataRow row = position.Rows[0];
                    PositionNameBox.Text = row["PositionName"].ToString();
                    SalaryBox.Text = row["Salary"].ToString();
                    DescriptionBox.Text = row["Description"]?.ToString() ?? "";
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
            if (string.IsNullOrWhiteSpace(PositionNameBox.Text))
            {
                MessageBox.Show("Введите наименование должности", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                PositionNameBox.Focus();
                return false;
            }

            if (!decimal.TryParse(SalaryBox.Text, out decimal salary) || salary < 0)
            {
                MessageBox.Show("Введите корректную сумму оклада", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                SalaryBox.Focus();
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
                decimal salary = decimal.Parse(SalaryBox.Text);

                if (_positionId.HasValue)
                {
                    // Обновление
                    string query = @"
                        UPDATE Positions_Dip SET
                            PositionName = @PositionName,
                            Salary = @Salary,
                            Description = @Description
                        WHERE PositionID = @PositionID
                    ";

                    var parameters = new Dictionary<string, object>
                    {
                        { "@PositionName", PositionNameBox.Text.Trim() },
                        { "@Salary", salary },
                        { "@Description", string.IsNullOrWhiteSpace(DescriptionBox.Text) ? null : DescriptionBox.Text.Trim() },
                        { "@PositionID", _positionId.Value }
                    };

                    DatabaseHelper.ExecuteNonQuery(query, parameters);
                    NewPositionId = _positionId;
                }
                else
                {
                    // Добавление
                    string query = @"
                        INSERT INTO Positions_Dip (PositionName, Salary, Description)
                        VALUES (@PositionName, @Salary, @Description);
                        SELECT SCOPE_IDENTITY();
                    ";

                    var parameters = new Dictionary<string, object>
                    {
                        { "@PositionName", PositionNameBox.Text.Trim() },
                        { "@Salary", salary },
                        { "@Description", string.IsNullOrWhiteSpace(DescriptionBox.Text) ? null : DescriptionBox.Text.Trim() }
                    };

                    object result = DatabaseHelper.ExecuteScalar(query, parameters);
                    NewPositionId = Convert.ToInt32(result);
                }

                PositionName = PositionNameBox.Text.Trim();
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