using System;
using System.Windows;
using System.Windows.Controls;
using OtdelKadrov.Pages;

namespace OtdelKadrov
{
    public partial class MainWindow : Window
    {
        private static bool _isOpen = false;
        private bool _isExiting = false; // Флаг для предотвращения повторного вызова

        public MainWindow()
        {
            if (_isOpen)
            {
                this.Close();
                return;
            }

            _isOpen = true;

            InitializeComponent();

            string userName = DatabaseHelper.CurrentUserFullName ?? "Пользователь";
            string userRole = DatabaseHelper.CurrentUserRole ?? "Роль не определена";
            UserInfoText.Text = $"Пользователь: {userName} ({userRole})";

            EmployeesButton.Click += EmployeesButton_Click;
            DepartmentsButton.Click += DepartmentsButton_Click;
            PositionsButton.Click += PositionsButton_Click;
            OrdersButton.Click += OrdersButton_Click;
            ReportsButton.Click += ReportsButton_Click;
            UsersButton.Click += UsersButton_Click;
            ExitButton.Click += ExitButton_Click;

            EmployeesButton_Click(null, null);

            this.Closed += (s, e) => _isOpen = false;
        }

        private void EmployeesButton_Click(object sender, RoutedEventArgs e)
        {
            ContentFrame.Navigate(new EmployeesPage());
            StatusText.Text = "Страница: Сотрудники";
        }

        private void DepartmentsButton_Click(object sender, RoutedEventArgs e)
        {
            ContentFrame.Navigate(new DepartmentsPage());
            StatusText.Text = "Страница: Подразделения";
        }

        private void PositionsButton_Click(object sender, RoutedEventArgs e)
        {
            ContentFrame.Navigate(new PositionsPage());
            StatusText.Text = "Страница: Должности";
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            ContentFrame.Navigate(new OrdersPage());
            StatusText.Text = "Страница: Приказы";
        }

        private void ReportsButton_Click(object sender, RoutedEventArgs e)
        {
            ContentFrame.Navigate(new ReportsPage());
            StatusText.Text = "Страница: Отчеты";
        }

        private void UsersButton_Click(object sender, RoutedEventArgs e)
        {
            if (DatabaseHelper.CurrentUserRole != "Администратор")
            {
                MessageBox.Show("Доступ запрещён. Только для администратора.", "Ошибка доступа",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ContentFrame.Navigate(new UsersPage());
            StatusText.Text = "Страница: Пользователи";
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            // Защита от повторного вызова
            if (_isExiting)
                return;

            _isExiting = true;

            var result = MessageBox.Show("Вы уверены, что хотите выйти из системы?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                DatabaseHelper.LogUserAction("LOGOUT", null, null, "Выход из системы");

                // Сбрасываем данные пользователя
                DatabaseHelper.CurrentUserID = 0;
                DatabaseHelper.CurrentUserLogin = "";
                DatabaseHelper.CurrentUserRole = "";
                DatabaseHelper.CurrentUserFullName = "";

                // Сбрасываем флаг открытия главного окна
                _isOpen = false;

                // Открываем окно авторизации
                LoginWindow loginWindow = new LoginWindow();
                loginWindow.Show();

                // Закрываем главное окно
                this.Close();
            }
            else
            {
                // Сбрасываем флаг, если пользователь отменил выход
                _isExiting = false;
            }
        }
    }
}