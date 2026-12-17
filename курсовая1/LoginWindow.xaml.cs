using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;


namespace курсовая1
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void ShowRegister_Click(object sender, RoutedEventArgs e)
        {
            LoginForm.Visibility = Visibility.Collapsed;
            RegisterForm.Visibility = Visibility.Visible;
            SubtitleText.Text = "Создайте аккаунт";
        }

        private void ShowLogin_Click(object sender, RoutedEventArgs e)
        {
            LoginForm.Visibility = Visibility.Visible;
            RegisterForm.Visibility = Visibility.Collapsed;
            SubtitleText.Text = "Войдите в аккаунт";
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                ShowError("Заполните все поля!");
                return;
            }

            if (AuthService.Login(login, password))
            {
                if (AuthService.Current.IsAdmin)
                {
                    AdminWindow adminWin = new AdminWindow();
                    Application.Current.MainWindow = adminWin; 
                    adminWin.Show();
                }
                else
                {
                    MainWindow mainWin = new MainWindow();
                    Application.Current.MainWindow = mainWin; 
                    mainWin.Show();
                }

                this.Close(); 
            }
            else
            {
                ShowError("Неверный логин или пароль!");
            }
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            string login = RegLoginTextBox.Text.Trim();
            string password = RegPasswordBox.Password;
            string confirm = RegPasswordConfirmBox.Password;
            string name = RegNameTextBox.Text.Trim();
            string address = RegAddressTextBox.Text.Trim();

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password) ||
                string.IsNullOrEmpty(name) || string.IsNullOrEmpty(address))
            { ShowRegError("Заполните все поля!"); return; }

            if (password != confirm) { ShowRegError("Пароли не совпадают!"); return; }

            if (AuthService.Register(login, password, name, address))
            {
                MessageBox.Show("Аккаунт создан! Добро пожаловать, " + name + "!",
                    "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);

                MainWindow mainWin = new MainWindow();
                Application.Current.MainWindow = mainWin;
                mainWin.Show();
                this.Close();
            }
            else ShowRegError("Такой логин уже занят!");
        }

        private void ShowError(string msg)
        { ErrorText.Text = msg; ErrorText.Visibility = Visibility.Visible; }

        private void ShowRegError(string msg)
        { RegErrorText.Text = msg; RegErrorText.Visibility = Visibility.Visible; }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown(); 
        }
    }
}