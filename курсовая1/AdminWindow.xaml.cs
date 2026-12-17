using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.VisualBasic;
using static курсовая1.Database;


namespace курсовая1
{
    public partial class AdminWindow : Window
    {
        public AdminWindow()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            OrdersDataGrid.ItemsSource = Database.GetAllOrders();
            UsersDataGrid.ItemsSource = Database.GetAllUsers();
            LoadTodayStats();
        }

        private void LoadTodayStats()
        {
            Database.GetTodaySummary(out int count, out decimal revenue);
            TodayRevenueText.Text = revenue.ToString("C");
            TodayOrdersText.Text = count.ToString();

            var top = Database.GetTodayTopDishes(3);
            TodayTopText.Text = top.Count == 0 ? "Сегодня заказов пока нет" : string.Join("\n", top);
        }

        private void OrderRow_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (OrdersDataGrid.SelectedItem == null) return;
            var order = (OrderView)OrdersDataGrid.SelectedItem;
            ShowOrderDetails(order.OrderId, order.OrderNumber, order.TotalPrice);
        }


        private void EditSelectedOrder_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersDataGrid.SelectedItem == null)
            {
                MessageBox.Show("Сначала выберите заказ!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var order = (OrderView)OrdersDataGrid.SelectedItem;

            var editWindow = new EditOrderItemsWindow(order.OrderId, order.OrderNumber);
            editWindow.Owner = this;

            if (editWindow.ShowDialog() == true)
            {
                LoadData(); 
            }
        }

        private void DeleteSelectedOrder_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersDataGrid.SelectedItem == null)
            {
                MessageBox.Show("Сначала выберите заказ в таблице!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var order = (OrderView)OrdersDataGrid.SelectedItem;

            if (MessageBox.Show($"Вы уверены, что хотите удалить заказ #{order.OrderNumber}?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                if (Database.DeleteOrder(order.OrderId))
                {
                    MessageBox.Show("Заказ удален.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadData();
                }
                else MessageBox.Show("Ошибка при удалении.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EditUser_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            var user = btn?.Tag as User;
            if (user == null) return;

            string newName = Interaction.InputBox($"Введите новое имя для {user.Login}:", "Редактирование", user.Name);
            if (string.IsNullOrWhiteSpace(newName)) return;

            string newAddress = Interaction.InputBox($"Введите новый адрес для {user.Login}:", "Редактирование", user.Address);
            if (string.IsNullOrWhiteSpace(newAddress)) return;

            if (Database.UpdateUser(user.Id, newName, newAddress))
            {
                MessageBox.Show("Данные обновлены!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadData();
            }
            else MessageBox.Show("Ошибка при обновлении.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private void ExportExcel_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Книга Excel (*.xlsx)|*.xlsx",
                DefaultExt = ".xlsx",
                FileName = $"Заказы_{DateTime.Now:yyyy-MM-dd}.xlsx"
            };
            if (dialog.ShowDialog(this) != true) return;

            try
            {
                var orders = Database.GetOrdersForExport();
                ExcelExporter.Export(dialog.FileName, orders);
                MessageBox.Show($"Экспортировано заказов: {orders.Count}\n\nФайл: {dialog.FileName}",
                    "Экспорт завершён", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить файл. Если он открыт в Excel, закройте его.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            AuthService.Logout();
            LoginWindow loginWin = new LoginWindow();
            Application.Current.MainWindow = loginWin;
            loginWin.Show();
            this.Close();
        }

        private void ShowOrderDetails(int orderId, int orderNumber, decimal total)
        {
            var items = Database.GetOrderItems(orderId);
            string details = $"Состав заказа #{orderNumber}:\n\n";
            if (items.Count == 0) details += "Нет данных.";
            else
            {
                foreach (var i in items) details += $"• {i.Name} x{i.Quantity} — {i.Price:C}\n";
                details += $"\nИтого: {total:C}";
            }
            MessageBox.Show(details, "Детали заказа", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
