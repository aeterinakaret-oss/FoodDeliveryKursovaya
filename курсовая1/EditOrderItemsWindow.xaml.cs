using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using static курсовая1.Database;
using Microsoft.VisualBasic;

namespace курсовая1
{
    public partial class EditOrderItemsWindow : Window
    {
        private int _orderId;
        private ObservableCollection<OrderItemView> _items;

        public EditOrderItemsWindow(int orderId, int orderNumber)
        {
            InitializeComponent();
            _orderId = orderId;
            HeaderText.Text = $"Состав заказа #{orderNumber}";

            LoadMenuItems();
            LoadOrderItems();

            ItemCombo.SelectionChanged += (s, e) => UpdatePrice();
            QtyBox.TextChanged += (s, e) => UpdatePrice();

        }

        private void LoadMenuItems()
        {
            ItemCombo.ItemsSource = MenuCatalog.Items;
        }

        private void LoadOrderItems()
        {
            var items = Database.GetOrderItems(_orderId);
            _items = new ObservableCollection<OrderItemView>(items);
            ItemsDataGrid.ItemsSource = _items;
        }

        private void UpdatePrice()
        {
            var selectedMenu = ItemCombo.SelectedItem as MenuItem;
            if (selectedMenu == null)
            {
                PriceBox.Text = "";
                return;
            }

            if (int.TryParse(QtyBox.Text, out int qty) && qty > 0)
                PriceBox.Text = (selectedMenu.Price * qty).ToString("C");
            else
                PriceBox.Text = selectedMenu.Price.ToString("C");
        }

        private void RemoveItem_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            var item = btn?.Tag as OrderItemView;
            if (item != null && _items.Contains(item))
                _items.Remove(item);
        }

        private void EditQty_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            var item = btn?.Tag as OrderItemView;
            if (item == null) return;

            string result = Microsoft.VisualBasic.Interaction.InputBox(
                $"Введите новое количество для \"{item.Name}\":",
                "Изменение количества",
                item.Quantity.ToString());

            if (string.IsNullOrWhiteSpace(result)) return; 

            if (int.TryParse(result, out int newQty) && newQty > 0)
            {
                item.Quantity = newQty;
                ItemsDataGrid.Items.Refresh(); 
            }
            else
            {
                MessageBox.Show("Введите корректное число больше 0.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void AddItem_Click(object sender, RoutedEventArgs e)
        {
            var selectedMenu = ItemCombo.SelectedItem as MenuItem;
            if (selectedMenu == null)
            {
                MessageBox.Show("Выберите блюдо из списка.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(QtyBox.Text, out int qty) || qty <= 0)
            {
                MessageBox.Show("Введите корректное количество (больше 0).", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var existing = _items.FirstOrDefault(i => i.Name == selectedMenu.Name);
            if (existing != null)
            {
                existing.Quantity += qty;
                ItemsDataGrid.Items.Refresh();
            }
            else
            {
                _items.Add(new OrderItemView { Name = selectedMenu.Name, Quantity = qty, Price = selectedMenu.Price });
            }

            QtyBox.Text = "1";
            ItemCombo.SelectedItem = null;
            PriceBox.Text = "";
        }

        private void SaveChanges_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_items.Count == 0)
                {
                    if (MessageBox.Show("Удалить пустой заказ полностью?", "Внимание", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        Database.DeleteOrder(_orderId);
                        this.DialogResult = true;
                        this.Close();
                    }
                    return;
                }

                decimal newTotal = _items.Sum(i => i.Price * i.Quantity);

                Database.ClearOrderItems(_orderId);
                foreach (var item in _items)
                    Database.AddOrderItem(_orderId, item.Name, item.Price, item.Quantity);

                Database.UpdateOrderTotal(_orderId, newTotal);

                MessageBox.Show("Состав заказа обновлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            Redact.Visibility = Visibility.Collapsed;
        }
    }
}