using System;
using System.Windows;

namespace курсовая1
{
    public partial class ProfileWindow : Window
    {
        public ProfileWindow()
        {
            InitializeComponent();
            NameBox.Text = AuthService.Current.Name;
            AddressBox.Text = AuthService.Current.Address;
            LoginBox.Text = AuthService.Current.Login;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            string name = NameBox.Text.Trim();
            string address = AddressBox.Text.Trim();
            string login = LoginBox.Text.Trim();
            string newPassword = NewPasswordBox.Password;

            if (name.Length == 0 || address.Length == 0 || login.Length == 0)
            { ShowError("Заполните имя, адрес и логин."); return; }

            if (newPassword != ConfirmPasswordBox.Password)
            { ShowError("Новые пароли не совпадают."); return; }

            try
            {
                var user = AuthService.Current;
                string error = Database.UpdateProfile(user.Id, login, name, address,
                    CurrentPasswordBox.Password, newPassword);
                if (error != null) { ShowError(error); return; }

                user.Name = name;
                user.Address = address;
                user.Login = login;
            }
            catch (Exception ex)
            {
                ShowError("Не удалось сохранить: " + ex.Message);
                return;
            }

            MessageBox.Show("Данные сохранены!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorText.Visibility = Visibility.Visible;
        }
    }
}
