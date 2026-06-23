using System;
using System.Windows;

namespace OtdelKadrov
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Проверка подключения к БД
            string errorMessage;
            if (!DatabaseHelper.TestConnection(out errorMessage))
            {
                MessageBox.Show($"Ошибка подключения: {errorMessage}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
                return;
            }

            // Запускаем окно авторизации
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
        }
    }
}