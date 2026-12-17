using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
namespace курсовая1
{
    public static class Database
    {
        private static readonly string DbDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "KursovayaFoodDelivery");

        public static readonly string DbPath = Path.Combine(DbDirectory, "fooddelivery.db");
        private static readonly string ConnectionString = "Data Source=" + DbPath + ";Version=3;Foreign Keys=True;";

        static Database()
        {
            Initialize();
        }

        private static SQLiteConnection OpenConnection()
        {
            var conn = new SQLiteConnection(ConnectionString);
            conn.Open();
            return conn;
        }

        public static void Initialize()
        {
            if (!Directory.Exists(DbDirectory))
                Directory.CreateDirectory(DbDirectory);

            using (var conn = OpenConnection())
            {
                const string schema = @"
                CREATE TABLE IF NOT EXISTS users (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                login TEXT NOT NULL UNIQUE,
                password_hash TEXT NOT NULL,
                name TEXT NOT NULL,
                address TEXT NOT NULL,
                created_at TEXT NOT NULL DEFAULT (datetime('now','localtime'))
                );
                CREATE TABLE IF NOT EXISTS orders (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                order_number INTEGER NOT NULL UNIQUE,
                user_id INTEGER NOT NULL,
                address TEXT NOT NULL,
                total REAL NOT NULL,
                created_at TEXT NOT NULL DEFAULT (datetime('now','localtime')),
                FOREIGN KEY (user_id) REFERENCES users(id)
                );
                CREATE TABLE IF NOT EXISTS order_items (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                order_id INTEGER NOT NULL,
                item_name TEXT NOT NULL,
                price REAL NOT NULL,
                quantity INTEGER NOT NULL CHECK (quantity > 0),
                FOREIGN KEY (order_id) REFERENCES orders(id) ON DELETE CASCADE
                );
                CREATE INDEX IF NOT EXISTS idx_orders_user ON orders(user_id);
                CREATE INDEX IF NOT EXISTS idx_items_order ON order_items(order_id);";

                using (var cmd = new SQLiteCommand(schema, conn))
                    cmd.ExecuteNonQuery();

                bool hasAdminColumn = false;
                using (var cmd = new SQLiteCommand("PRAGMA table_info(users);", conn))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        if (r.GetString(1).Equals("is_admin", StringComparison.OrdinalIgnoreCase))
                        {
                            hasAdminColumn = true;
                            break;
                        }
                    }
                }

                if (!hasAdminColumn)
                {
                    using (var cmd = new SQLiteCommand("ALTER TABLE users ADD COLUMN is_admin INTEGER NOT NULL DEFAULT 0;", conn))
                        cmd.ExecuteNonQuery();
                }

                long count;
                using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM users", conn))
                    count = (long)cmd.ExecuteScalar();

                if (count == 0)
                {
                    InsertUser(conn, "user", "1234", "Иван", "г. Чебоксары, ул. Примерная, д. 1");
                }
                
                using (var checkAdmin = new SQLiteCommand("SELECT 1 FROM users WHERE login = 'admin'", conn))
                {
                    if (checkAdmin.ExecuteScalar() == null)
                    {
                        using (var cmd = new SQLiteCommand(
                        @"INSERT INTO users (login, password_hash, name, address, is_admin) VALUES ('admin', @hash, 'Администратор', 'Офис', 1)", conn))
                        {
                            cmd.Parameters.AddWithValue("@hash", HashPassword("admin"));
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                
            }
        }

        public static User Authenticate(string login, string password)
        {
            using (var conn = OpenConnection())
            using (var cmd = new SQLiteCommand(
            "SELECT id, password_hash, name, address, is_admin FROM users WHERE login = @login", conn))
            {
                cmd.Parameters.AddWithValue("@login", login);
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return null;
                    if (!VerifyPassword(password, r.GetString(1))) return null;
                    return new User
                    {
                        Id = r.GetInt32(0),
                        Login = login,
                        Name = r.GetString(2),
                        Address = r.GetString(3),
                        IsAdmin = r.GetInt32(4) == 1
                    };
                }
            }
        }

        public static User CreateUser(string login, string password, string name, string address)
        {
            using (var conn = OpenConnection())
            {
                using (var check = new SQLiteCommand("SELECT 1 FROM users WHERE login = @login", conn))
                {
                    check.Parameters.AddWithValue("@login", login);
                    if (check.ExecuteScalar() != null) return null;
                }
                try
                {
                    long id = InsertUser(conn, login, password, name, address);
                    return new User
                    {
                        Id = (int)id,
                        Login = login,
                        Name = name,
                        Address = address,
                        IsAdmin = false
                    };
                }
                catch (SQLiteException ex) when (ex.ResultCode == SQLiteErrorCode.Constraint)
                {
                    return null;
                }
            }
        }

        private static long InsertUser(SQLiteConnection conn, string login, string password, string name, string address)
        {
            using (var cmd = new SQLiteCommand(
            @"INSERT INTO users (login, password_hash, name, address) VALUES (@login, @hash, @name, @address)", conn))
            {
                cmd.Parameters.AddWithValue("@login", login);
                cmd.Parameters.AddWithValue("@hash", HashPassword(password));
                cmd.Parameters.AddWithValue("@name", name);
                cmd.Parameters.AddWithValue("@address", address);
                cmd.ExecuteNonQuery();
                return conn.LastInsertRowId;
            }
        }

        public static int CreateOrder(int userId, string address, IEnumerable<MenuItem> cartItems)
        {
            var lines = cartItems
            .GroupBy(i => i.Name)
            .Select(g => new { Name = g.Key, Price = g.First().Price, Qty = g.Count() })
            .ToList();

            if (lines.Count == 0) throw new InvalidOperationException("Корзина пуста.");
            decimal total = lines.Sum(l => l.Price * l.Qty);

            using (var conn = OpenConnection())
            using (var tx = conn.BeginTransaction())
            {
                long orderNumber;
                using (var cmd = new SQLiteCommand("SELECT IFNULL(MAX(order_number), 1000) + 1 FROM orders", conn, tx))
                    orderNumber = (long)cmd.ExecuteScalar();

                long orderId;
                using (var cmd = new SQLiteCommand(
                @"INSERT INTO orders (order_number, user_id, address, total) VALUES (@num, @user, @address, @total)", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@num", orderNumber);
                    cmd.Parameters.AddWithValue("@user", userId);
                    cmd.Parameters.AddWithValue("@address", address ?? "");
                    cmd.Parameters.AddWithValue("@total", (double)total);
                    cmd.ExecuteNonQuery();
                    orderId = conn.LastInsertRowId;
                }

                foreach (var l in lines)
                {
                    using (var cmd = new SQLiteCommand(
                    @"INSERT INTO order_items (order_id, item_name, price, quantity) VALUES (@order, @name, @price, @qty)", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@order", orderId);
                        cmd.Parameters.AddWithValue("@name", l.Name);
                        cmd.Parameters.AddWithValue("@price", (double)l.Price);
                        cmd.Parameters.AddWithValue("@qty", l.Qty);
                        cmd.ExecuteNonQuery();
                    }
                }
                tx.Commit();
                return (int)orderNumber;
            }
        }

        public static List<User> GetAllUsers()
        {
            var result = new List<User>();
            using (var conn = OpenConnection())
            using (var cmd = new SQLiteCommand("SELECT id, login, name, address, is_admin FROM users", conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    result.Add(new User
                    {
                        Id = r.GetInt32(0),
                        Login = r.GetString(1),
                        Name = r.GetString(2),
                        Address = r.GetString(3),
                        IsAdmin = r.GetInt32(4) == 1
                    });
                }
            }
            return result;
        }

        public static List<OrderView> GetAllOrders()
        {
            var result = new List<OrderView>();
            using (var conn = OpenConnection())
            using (var cmd = new SQLiteCommand(
            @"SELECT o.id, o.order_number, u.name, o.address, o.total, o.created_at
            FROM orders o
            JOIN users u ON o.user_id = u.id
            ORDER BY o.created_at DESC", conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    result.Add(new OrderView
                    {
                        OrderId = r.GetInt32(0),
                        OrderNumber = r.GetInt32(1),
                        UserName = r.GetString(2),
                        Address = r.GetString(3),
                        TotalPrice = (decimal)r.GetDouble(4),
                        CreatedAt = r.GetString(5)
                    });
                }
            }
            return result;
        }

        public static List<OrderItemView> GetOrderItems(int orderId)
        {
            var result = new List<OrderItemView>();
            using (var conn = OpenConnection())
            using (var cmd = new SQLiteCommand(
            "SELECT item_name, price, quantity FROM order_items WHERE order_id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", orderId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        result.Add(new OrderItemView
                        {
                            Name = r.GetString(0),
                            Price = (decimal)r.GetDouble(1),
                            Quantity = r.GetInt32(2)
                        });
                    }
                }
            }
            return result;
        }

        public static List<ExportOrder> GetOrdersForExport()
        {
            var result = new List<ExportOrder>();
            var byId = new Dictionary<long, ExportOrder>();

            using (var conn = OpenConnection())
            using (var cmd = new SQLiteCommand(
            @"SELECT o.id, o.order_number, o.created_at, u.name, u.login, o.address, o.total,
            i.item_name, i.price, i.quantity 
            FROM orders o
            JOIN users u ON o.user_id = u.id
            LEFT JOIN order_items i ON i.order_id = o.id
            ORDER BY o.created_at, o.order_number, i.id", conn))

            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    long id = r.GetInt64(0);
                    ExportOrder order;
                    if (!byId.TryGetValue(id, out order))
                    {
                        order = new ExportOrder
                        {
                            Number = r.GetInt32(1),
                            CreatedAt = DateTime.ParseExact(r.GetString(2), "yyyy-MM-dd HH:mm:ss",
                                System.Globalization.CultureInfo.InvariantCulture),
                            ClientName = r.GetString(3),
                            Login = r.GetString(4),
                            Address = r.GetString(5),
                            Total = (decimal)r.GetDouble(6)
                        };
                        byId.Add(id, order);
                        result.Add(order);
                    }

                    if (!r.IsDBNull(7))
                        order.Items.Add(new ExportItem
                        {
                            Name = r.GetString(7),
                            Price = (decimal)r.GetDouble(8),
                            Quantity = r.GetInt32(9)
                        });
                }
            }
            return result;
        }

        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 10000;

        private static string HashPassword(string password)
        {
            var salt = new byte[SaltSize];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
                return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(pbkdf2.GetBytes(HashSize));
        }

        private static bool VerifyPassword(string password, string stored)
        {
            var parts = stored.Split(':');
            if (parts.Length != 2) return false;
            var salt = Convert.FromBase64String(parts[0]);
            var expected = Convert.FromBase64String(parts[1]);
            byte[] actual;
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
                actual = pbkdf2.GetBytes(HashSize);
            int diff = expected.Length ^ actual.Length;
            for (int i = 0; i < expected.Length && i < actual.Length; i++)
                diff |= expected[i] ^ actual[i];
            return diff == 0;
        }

        public static bool UpdateUser(int id, string newName, string newAddress)
        {
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand(
                    "UPDATE users SET name = @name, address = @address WHERE id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@name", newName);
                    cmd.Parameters.AddWithValue("@address", newAddress);
                    cmd.Parameters.AddWithValue("@id", id);
                    return cmd.ExecuteNonQuery() > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public static string UpdateProfile(int id, string login, string name, string address,
                                           string currentPassword, string newPassword)
        {
            using (var conn = OpenConnection())
            {
                string oldLogin, storedHash;
                using (var cmd = new SQLiteCommand("SELECT login, password_hash FROM users WHERE id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) return "Пользователь не найден.";
                        oldLogin = r.GetString(0);
                        storedHash = r.GetString(1);
                    }
                }

                bool changePassword = !string.IsNullOrEmpty(newPassword);
                if ((changePassword || login != oldLogin) && !VerifyPassword(currentPassword, storedHash))
                    return "Неверный текущий пароль.";

                using (var cmd = new SQLiteCommand(
                    @"UPDATE users SET login = @login, name = @name, address = @address, password_hash = @hash WHERE id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@login", login);
                    cmd.Parameters.AddWithValue("@name", name);
                    cmd.Parameters.AddWithValue("@address", address);
                    cmd.Parameters.AddWithValue("@hash", changePassword ? HashPassword(newPassword) : storedHash);
                    cmd.Parameters.AddWithValue("@id", id);
                    try { cmd.ExecuteNonQuery(); }
                    catch (SQLiteException ex) when ((ex.ResultCode & (SQLiteErrorCode)0xFF) == SQLiteErrorCode.Constraint)
                    {
                        return "Такой логин уже занят.";
                    }
                }
                return null;
            }
        }

        public static void GetTodaySummary(out int ordersCount, out decimal revenue)
        {
            using (var conn = OpenConnection())
            using (var cmd = new SQLiteCommand(
                "SELECT COUNT(*), TOTAL(total) FROM orders WHERE date(created_at) = date('now','localtime')", conn))
            using (var r = cmd.ExecuteReader())
            {
                r.Read();
                ordersCount = r.GetInt32(0);
                revenue = (decimal)r.GetDouble(1);
            }
        }

        public static List<string> GetTodayTopDishes(int limit)
        {
            var result = new List<string>();
            using (var conn = OpenConnection())
            using (var cmd = new SQLiteCommand(
            @"SELECT i.item_name, SUM(i.quantity) AS qty
            FROM order_items i
            JOIN orders o ON o.id = i.order_id
            WHERE date(o.created_at) = date('now','localtime')
            GROUP BY i.item_name
            ORDER BY qty DESC, i.item_name
            LIMIT @limit", conn))
            {
                cmd.Parameters.AddWithValue("@limit", limit);
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        result.Add($"{result.Count + 1}. {r.GetString(0)} — {r.GetInt32(1)} шт.");
            }
            return result;
        }

        public static bool DeleteOrder(int orderId)
        {
            try
            {
                using (var conn = OpenConnection())
                using (var tx = conn.BeginTransaction())
                {
                    using (var cmd1 = new SQLiteCommand("DELETE FROM order_items WHERE order_id = @id", conn, tx))
                    {
                        cmd1.Parameters.AddWithValue("@id", orderId);
                        cmd1.ExecuteNonQuery();
                    }
                    using (var cmd2 = new SQLiteCommand("DELETE FROM orders WHERE id = @id", conn, tx))
                    {
                        cmd2.Parameters.AddWithValue("@id", orderId);
                        cmd2.ExecuteNonQuery();
                    }
                    tx.Commit();
                    return true;
                }
            }
            catch { return false; }
        }
        public static void ClearOrderItems(int orderId)
        {
            using (var conn = OpenConnection())
            using (var cmd = new SQLiteCommand("DELETE FROM order_items WHERE order_id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", orderId);
                cmd.ExecuteNonQuery();
            }
        }

        public static void AddOrderItem(int orderId, string name, decimal price, int quantity)
        {
            using (var conn = OpenConnection())
            using (var cmd = new SQLiteCommand(
                "INSERT INTO order_items (order_id, item_name, price, quantity) VALUES (@order, @name, @price, @qty)", conn))
            {
                cmd.Parameters.AddWithValue("@order", orderId);
                cmd.Parameters.AddWithValue("@name", name);
                cmd.Parameters.AddWithValue("@price", (double)price);
                cmd.Parameters.AddWithValue("@qty", quantity);
                cmd.ExecuteNonQuery();
            }
        }

        public static void UpdateOrderTotal(int orderId, decimal newTotal)
        {
            using (var conn = OpenConnection())
            using (var cmd = new SQLiteCommand("UPDATE orders SET total = @total WHERE id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@total", (double)newTotal);
                cmd.Parameters.AddWithValue("@id", orderId);
                cmd.ExecuteNonQuery();
            }
        }
        
        public static bool UpdateOrder(int orderId, string newAddress, decimal newTotal)
        {
            try
            {
                using (var conn = OpenConnection())
                using (var cmd = new SQLiteCommand(
                    "UPDATE orders SET address = @address, total = @total WHERE id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@address", newAddress);
                    cmd.Parameters.AddWithValue("@total", (double)newTotal);
                    cmd.Parameters.AddWithValue("@id", orderId);
                    return cmd.ExecuteNonQuery() > 0;
                }
            }
            catch
            {
                return false;
            }
        }
        public class OrderView
        {
            public int OrderId { get; set; }
            public int OrderNumber { get; set; }
            public string UserName { get; set; }
            public string Address { get; set; }
            public decimal TotalPrice { get; set; }
            public string CreatedAt { get; set; }
        }

        public class OrderItemView
        {
            public string Name { get; set; }
            public decimal Price { get; set; }
            public int Quantity { get; set; }
        }

    }
}