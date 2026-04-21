using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Threading;

namespace AdminFelulet
{
    public partial class MainWindow : Window
    {
        private ObservableCollection<Order> allOrders = new ObservableCollection<Order>();
        private Order selectedOrder = null;
        private ObservableCollection<User> users = new ObservableCollection<User>();
        private DispatcherTimer autoRefreshTimer;

        public MainWindow()
        {
            InitializeComponent();
            LoadAllOrders();
            LoadUsers();
            SetupAutoRefresh();
        }

        private void SetupAutoRefresh()
        {
            autoRefreshTimer = new DispatcherTimer();
            autoRefreshTimer.Interval = TimeSpan.FromSeconds(10);
            autoRefreshTimer.Tick += (s, e) =>
            {
                LoadAllOrders();
                LoadUsers();
            };
            autoRefreshTimer.Start();
        }

        // --- Rendelések ---
        private void LoadAllOrders()
        {
            try
            {
                allOrders.Clear();

                using (var connection = Database.GetConnection())
                {
                    // MÓDOSÍTVA: minden rendelést lekérünk, nem csak PENDING
                    string query = @"
                        SELECT o.id, o.userId, u.username, o.productName, o.productPrice, o.status, o.createdAt
                        FROM `order` o
                        JOIN user u ON o.userId = u.id
                        ORDER BY o.createdAt DESC";

                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            allOrders.Add(new Order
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
                    OrdersDataGrid.ItemsSource = allOrders;
                    if (allOrders.Count == 0)
                    {
                        SelectedOrderInfo.Text = "Nincsenek rendelések";
                    }
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hiba a rendelések betöltésekor: {ex.Message}", "Hiba",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OrdersDataGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            selectedOrder = OrdersDataGrid.SelectedItem as Order;

            if (selectedOrder != null)
            {
                SelectedOrderInfo.Text = $"Kiválasztva: {selectedOrder.Username} - {selectedOrder.ProductName} ({selectedOrder.ProductPrice} Ft) - Státusz: {selectedOrder.Status}";
                // Az Elfogadás/Elutasítás gombok csak PENDING esetén aktívak
                AcceptButton.IsEnabled = selectedOrder.Status == "PENDING";
                RejectButton.IsEnabled = selectedOrder.Status == "PENDING";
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
            if (selectedOrder == null || selectedOrder.Status != "PENDING") return;
            UpdateOrderStatus(selectedOrder.Id, "COMPLETED");
        }

        private void RejectButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedOrder == null || selectedOrder.Status != "PENDING") return;
            UpdateOrderStatus(selectedOrder.Id, "CANCELLED");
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

                // Frissítjük a listát, a módosított rendelés benne marad
                LoadAllOrders();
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

        private void RefreshOrders_Click(object sender, RoutedEventArgs e) => LoadAllOrders();

        // --- Felhasználók ---
        private void LoadUsers()
        {
            try
            {
                users.Clear();
                using (var connection = Database.GetConnection())
                {
                    string query = "SELECT id, username, status, createdAt FROM user ORDER BY id";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var user = new User
                            {
                                Id = reader.GetInt32("id"),
                                Username = reader.GetString("username"),
                                Status = reader.GetString("status"),
                                CreatedAt = reader.GetDateTime("createdAt")
                            };
                            user.BanButtonText = user.Status == "BANNED" ? "Feloldás" : "Tiltás";
                            user.BanButtonColor = user.Status == "BANNED" ? "#27ae60" : "#e74c3c";
                            users.Add(user);
                        }
                    }
                }
                UsersDataGrid.ItemsSource = users;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hiba a felhasználók betöltésekor: {ex.Message}");
            }
        }

        private void RefreshUsers_Click(object sender, RoutedEventArgs e) => LoadUsers();

        private void ToggleBanButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as FrameworkElement;
            if (button == null) return;
            int userId = (int)button.Tag;
            var user = users.FirstOrDefault(u => u.Id == userId);
            if (user == null) return;

            string newStatus = user.Status == "BANNED" ? "ACTIVE" : "BANNED";
            try
            {
                using (var connection = Database.GetConnection())
                {
                    string query = "UPDATE user SET status = @status WHERE id = @id";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@status", newStatus);
                        cmd.Parameters.AddWithValue("@id", userId);
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadUsers();
                MessageBox.Show($"Felhasználó státusza módosítva: {newStatus}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hiba a státusz módosításakor: {ex.Message}");
            }
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e) => Close();

        protected override void OnClosed(EventArgs e)
        {
            autoRefreshTimer?.Stop();
            base.OnClosed(e);
        }
    }
}