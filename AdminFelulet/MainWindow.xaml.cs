using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Threading;

namespace AdminFelulet
{
    public partial class MainWindow : Window
    {
        private List<Order> pendingOrders = new List<Order>();
        private Order selectedOrder = null;
        private DispatcherTimer autoRefreshTimer;

        public MainWindow()
        {
            InitializeComponent();
            LoadPendingOrders();
            SetupAutoRefresh();
        }

        private void SetupAutoRefresh()
        {
            autoRefreshTimer = new DispatcherTimer();
            autoRefreshTimer.Interval = TimeSpan.FromSeconds(10); // 10 másodpercenként frissít
            autoRefreshTimer.Tick += (s, e) => LoadPendingOrders();
            autoRefreshTimer.Start();
        }

        private void LoadPendingOrders()
        {
            try
            {
                pendingOrders.Clear();

                using (var connection = Database.GetConnection())
                {
                    string query = @"
                        SELECT o.id, o.userId, u.username, o.productName, o.productPrice, o.status, o.createdAt
                        FROM `order` o
                        JOIN user u ON o.userId = u.id
                        WHERE o.status = 'PENDING'
                        ORDER BY o.createdAt ASC";

                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            pendingOrders.Add(new Order
                            {
                                Id = reader.GetInt32("id"),
                                UserId = reader.GetInt32("userId"),
                                Username = reader.GetString("username"),
                                ProductName = reader.GetString("productName"),
                                ProductPrice = reader.GetInt32("productPrice"),
                                Status = reader.GetString("status"),
                                CreatedAt = reader.GetDateTime("createdAt")
                            });
                        }
                    }
                }

                OrdersDataGrid.Dispatcher.Invoke(() =>
                {
                    OrdersDataGrid.ItemsSource = null;
                    OrdersDataGrid.ItemsSource = pendingOrders;

                    if (pendingOrders.Count == 0)
                    {
                        SelectedOrderInfo.Text = "Nincs függőben lévő rendelés";
                    }
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hiba a rendelések betöltésekor: {ex.Message}", "Hiba",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateOrderStatus(int orderId, string newStatus)
        {
            try
            {
                using (var connection = Database.GetConnection())
                {
                    string query = "UPDATE `order` SET status = @status WHERE id = @id";

                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@status", newStatus);
                        cmd.Parameters.AddWithValue("@id", orderId);
                        cmd.ExecuteNonQuery();
                    }
                }

                // Sikeres frissítés után újratöltjük a listát
                LoadPendingOrders();
                selectedOrder = null;
                AcceptButton.IsEnabled = false;
                RejectButton.IsEnabled = false;
                SelectedOrderInfo.Text = "Nincs kiválasztott rendelés";

                MessageBox.Show($"Rendelés státusza sikeresen frissítve: {newStatus}", "Siker",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hiba a rendelés frissítésekor: {ex.Message}", "Hiba",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OrdersDataGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            selectedOrder = OrdersDataGrid.SelectedItem as Order;

            if (selectedOrder != null)
            {
                SelectedOrderInfo.Text = $"Kiválasztva: {selectedOrder.Username} - {selectedOrder.ProductName} ({selectedOrder.ProductPrice} Ft)";
                AcceptButton.IsEnabled = true;
                RejectButton.IsEnabled = true;
            }
            else
            {
                SelectedOrderInfo.Text = "Nincs kiválasztott rendelés";
                AcceptButton.IsEnabled = false;
                RejectButton.IsEnabled = false;
            }
        }

        private void AcceptButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedOrder == null) return;

            var result = MessageBox.Show(
                $"Biztosan elfogadod {selectedOrder.Username} rendelését?\n\n" +
                $"Termék: {selectedOrder.ProductName}\n" +
                $"Ár: {selectedOrder.ProductPrice} Ft",
                "Rendelés elfogadása",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                UpdateOrderStatus(selectedOrder.Id, "COMPLETED");
            }
        }

        private void RejectButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedOrder == null) return;

            var result = MessageBox.Show(
                $"Biztosan elutasítod {selectedOrder.Username} rendelését?\n\n" +
                $"Termék: {selectedOrder.ProductName}\n" +
                $"Ár: {selectedOrder.ProductPrice} Ft",
                "Rendelés elutasítása",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                UpdateOrderStatus(selectedOrder.Id, "CANCELLED");
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadPendingOrders();
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            autoRefreshTimer?.Stop();
            base.OnClosed(e);
        }
    }
}