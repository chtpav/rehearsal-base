using System;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using WpfAppEI1226;

namespace WpfAppEI1226
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void LoginBtn_Click(object sender, RoutedEventArgs e)
        {
            string username = LoginTxt.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введите логин и пароль.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string testConnectionString =
                $@"Server=DESKTOP-5VGO746\SQLEXPRESS;Database=RehearsalBaseDB;User Id={username};Password={password};TrustServerCertificate=True;";

            try
            {
                using (SqlConnection connection = new SqlConnection(testConnectionString))
                {
                    connection.Open();
                }

                DatabaseHelper.ConnectionString = testConnectionString;

                MainWindow mainWindow = new MainWindow(username);
                mainWindow.Show();
                this.Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Ошибка подключения: " + ex.Message, "Отказ в доступе", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Критическая ошибка: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}