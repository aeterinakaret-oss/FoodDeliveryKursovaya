using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using MaterialDesignThemes.Wpf;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace курсовая1
{
    public class MenuItem
    {
        public string Name { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public string ImagePath { get; set; }
        public PackIconKind IconKind { get; set; }
    }

    public class User
    {
        
            public int Id { get; set; }
            public string Login { get; set; }
            public string Name { get; set; }
            public string Address { get; set; }
            public bool IsAuthenticated { get; set; }
            public bool IsAdmin { get; set; }

    }

    public static class AuthService
    {
        private static User _current;

        public static bool Login(string login, string password)
        {
            var u = Database.Authenticate(login, password);
            if (u == null) return false;
            u.IsAuthenticated = true;
            _current = u;
            return true;
        }

        public static bool Register(string login, string password, string name, string address)
        {
            var u = Database.CreateUser(login, password, name, address);
            if (u == null) return false;
            u.IsAuthenticated = true;
            _current = u;
            return true;
        }

        public static void Logout() { if (_current != null) _current.IsAuthenticated = false; _current = null; }
        public static User Current => _current;
        public static bool IsAuthenticated() => _current != null && _current.IsAuthenticated;
    }

    public partial class MainWindow : Window
    {
        private ObservableCollection<MenuItem> _cart = new ObservableCollection<MenuItem>();

        public MainWindow()
        {
            InitializeComponent();
            LoadMenu();
            UserInfoText.Text = " | " + AuthService.Current.Name;
            CartItemsControl.ItemsSource = _cart;
            _cart.CollectionChanged += (s, e) => UpdateTotal();
            UpdateTotal(); this.Closed += (s, e) => Application.Current.Shutdown();
        }

        private void AboutProgram_Click(object sender, RoutedEventArgs e)
        {
            AboutScreen.Visibility = Visibility.Visible;
        }

        private void CloseAbout_Click(object sender, RoutedEventArgs e)
        {
            AboutScreen.Visibility = Visibility.Collapsed;
        }

        private void LoadMenu()
        {
            CategoryList.ItemsSource = MenuCatalog.Categories;
            CategoryList.SelectedIndex = 0;
        }

        private void Category_Changed(object sender, SelectionChangedEventArgs e)
        {
            var category = CategoryList.SelectedItem as string;
            if (category == null) return;
            MenuItemsControl.ItemsSource = MenuCatalog.GetByCategory(category);
            MenuScroll.ScrollToTop();
        }

        private void OpenProfile_Click(object sender, RoutedEventArgs e)
        {
            var window = new ProfileWindow { Owner = this };
            if (window.ShowDialog() == true)
                UserInfoText.Text = " | " + AuthService.Current.Name;
        }

        private void UpdateTotal()
        {
            TotalText.Text = "Итого: " + _cart.Sum(i => i.Price).ToString("C");
        }

        private void AddToCart_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as Button)?.Tag as MenuItem;
            if (item == null) return;
            _cart.Add(item);
            MessageBox.Show($"\"{item.Name}\" добавлен в корзину!",
                "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OpenCart_Click(object sender, RoutedEventArgs e)
        {
            if (_cart.Count == 0)
            {
                MessageBox.Show("Корзина пуста!", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            CartScreen.Visibility = Visibility.Visible;
        }

        private void CloseCart_Click(object sender, RoutedEventArgs e)
        {
            CartScreen.Visibility = Visibility.Collapsed;
        }

        private void RemoveFromCart_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as Button)?.Tag as MenuItem;
            if (item != null) _cart.Remove(item);
        }

        private void Checkout_Click(object sender, RoutedEventArgs e)
        {
            if (_cart.Count == 0) return;

            int orderNumber;
            try
            {
                orderNumber = Database.CreateOrder(
                    AuthService.Current.Id, AuthService.Current.Address, _cart);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить заказ:\n" + ex.Message,
                    "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            OrderNumberText.Text = "Заказ #" + orderNumber;
            AddressText.Text = "Адрес: " + (AuthService.Current?.Address ?? "—");

            DeliveryTimeText.Text = "Ожидайте к " + DateTime.Now.AddMinutes(45).ToString("HH:mm");

            RateOrderButton.Visibility = Visibility.Collapsed;

            CartScreen.Visibility = Visibility.Collapsed;
            StatusScreen.Visibility = Visibility.Visible;
            _cart.Clear();

            StartOrderAnimation();
        }

        private void StartOrderAnimation()
        {
            StatusProgress.Value = 0;
            StatusProgress.BeginAnimation(System.Windows.Controls.Primitives.RangeBase.ValueProperty, null);

            var gray = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#C8C8C8"));

            Step1Circle.Background = gray; Step1Text.Foreground = gray;
            Step2Circle.Background = gray; Step2Text.Foreground = gray;
            Step3Circle.Background = gray; Step3Text.Foreground = gray;
            Step4Circle.Background = gray; Step4Text.Foreground = gray;

            var animProgress = new System.Windows.Media.Animation.DoubleAnimation(0, 100, TimeSpan.FromSeconds(10));
            StatusProgress.BeginAnimation(System.Windows.Controls.Primitives.RangeBase.ValueProperty, animProgress);

            var timer = new System.Windows.Threading.DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(2.5);
            int step = 0;

            timer.Tick += (s, args) =>
            {
                step++;
                var orange = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#FF6B35"));

                switch (step)
                {
                    case 1: Step1Circle.Background = orange; Step1Text.Foreground = orange; break;
                    case 2: Step2Circle.Background = orange; Step2Text.Foreground = orange; break;
                    case 3: Step3Circle.Background = orange; Step3Text.Foreground = orange; break;
                    case 4:
                        Step4Circle.Background = orange;
                        Step4Text.Foreground = orange;
                        timer.Stop();
                        RateOrderButton.Visibility = Visibility.Visible;
                        break;
                }
            };
            timer.Start();
        }

        private void RateOrder_Click(object sender, RoutedEventArgs e)
        {
           
            RateOrderButton.Visibility = Visibility.Collapsed;
            RatingPanel.Visibility = Visibility.Visible;
        }
        private void CloseStatus_Click(object sender, RoutedEventArgs e)
        {
            StatusScreen.Visibility = Visibility.Collapsed;
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            AuthService.Logout();

            LoginWindow loginWin = new LoginWindow();
            Application.Current.MainWindow = loginWin; 
            loginWin.Show();

            this.Close();
        }
        private int _selectedRating = 0; 
        private void Star_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var icon = sender as PackIcon; 
            if (icon == null) return;

            int rating = int.Parse(icon.Tag.ToString());
            _selectedRating = rating;

            UpdateStars(rating);
        }
        private void UpdateStars(int count)
        {
            var orange = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFB300"));
            var gray = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D3D3D3"));

            var stars = new[] { Star1, Star2, Star3, Star4, Star5 };
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].Foreground = i < count ? orange : gray;
            }
        }
        private void ConfirmRating_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRating == 0)
            {
                MessageBox.Show("Пожалуйста, выберите оценку (звезды).",
                                "Оценка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBox.Show($"Спасибо! Вы поставили {_selectedRating} из 5 звезд.",
                            "Оценка заказа", MessageBoxButton.OK, MessageBoxImage.Information);

            RatingPanel.Visibility = Visibility.Collapsed;
            _selectedRating = 0;
            UpdateStars(0);
            StatusScreen.Visibility = Visibility.Collapsed;
        }

    }
}