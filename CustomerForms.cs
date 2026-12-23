using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Security.Cryptography;
using System.Windows.Forms;

namespace BakeryManagementSystem
{
    // Database and password code for customers
    static class CustomerDb
    {
        public const string Connect = @"Server=.\SQLEXPRESS;Database=SweetBiteBakeryDB;Integrated Security=True";

        public static DataTable GetData(string query, params SqlParameter[] values)
        {
            DataTable table = new DataTable();
            using (SqlDataAdapter adapter = new SqlDataAdapter(query, Connect))
            {
                adapter.SelectCommand.Parameters.AddRange(values);
                adapter.Fill(table);
            }
            return table;
        }

        static byte[] Key(string password, byte[] salt, int rounds, int length)
        {
            using (var k = new Rfc2898DeriveBytes(password, salt, rounds, HashAlgorithmName.SHA512))
                return k.GetBytes(length);
        }

        static void Write(byte[] data, int at, int number)
        {
            for (int i = 0; i < 4; i++) data[at + i] = (byte)(number >> (24 - 8 * i));
        }

        static int Read(byte[] data, int at)
        {
            return (data[at] << 24) | (data[at + 1] << 16) | (data[at + 2] << 8) | data[at + 3];
        }

        // Salted hash in the same format the website uses
        public static string Hash(string password)
        {
            byte[] salt = new byte[16];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(salt);
            byte[] data = new byte[61];
            data[0] = 1;
            Write(data, 1, 2);          // 2 = SHA512
            Write(data, 5, 100000);     // rounds
            Write(data, 9, 16);         // salt length
            Array.Copy(salt, 0, data, 13, 16);
            Array.Copy(Key(password, salt, 100000, 32), 0, data, 29, 32);
            return Convert.ToBase64String(data);
        }

        static bool Matches(string password, string stored)
        {
            byte[] data = Convert.FromBase64String(stored);
            if (data.Length != 61 || data[0] != 1 || Read(data, 1) != 2) return false;
            byte[] salt = new byte[16];
            Array.Copy(data, 13, salt, 0, 16);
            byte[] key = Key(password, salt, Read(data, 5), 32);
            for (int i = 0; i < 32; i++)
                if (key[i] != data[29 + i]) return false;
            return true;
        }

        // Returns the CustomerID, or 0 if the login is wrong
        public static int Login(string user, string password)
        {
            DataTable t = GetData("SELECT CustomerID, PasswordHash FROM CustomerAccounts WHERE Username=@u",
                new SqlParameter("@u", user));
            if (t.Rows.Count == 0 || !Matches(password, t.Rows[0][1].ToString())) return 0;
            return (int)t.Rows[0][0];
        }
    }

    // ---------- Create account ----------
    class RegisterForm : Form
    {
        TextBox txtName, txtPhone, txtAddress, txtUser, txtPass;

        public RegisterForm()
        {
            Text = "SweetBite - Create Account";
            ClientSize = new Size(420, 330);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(253, 236, 218);
            txtName = Field("Full name", 20);
            txtPhone = Field("Phone", 65);
            txtAddress = Field("Address", 110);
            txtUser = Field("Username", 155);
            txtPass = Field("Password", 200);
            txtPass.UseSystemPasswordChar = true;

            Button b = new Button
            {
                Text = "Sign Up",
                BackColor = Color.FromArgb(75, 30, 8),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            b.SetBounds(130, 260, 250, 40);
            b.Click += SignUp;
            Controls.Add(b);
        }

        TextBox Field(string label, int y)
        {
            Controls.Add(new Label { Text = label, AutoSize = true, Location = new Point(30, y + 3) });
            TextBox t = new TextBox { Location = new Point(130, y), Width = 250 };
            Controls.Add(t);
            return t;
        }

        void SignUp(object sender, EventArgs e)
        {
            if (txtName.Text.Trim() == "" || txtPhone.Text.Trim() == "" ||
                txtUser.Text.Trim() == "" || txtPass.Text.Length < 6)
            {
                MessageBox.Show("Fill in name, phone, username and a password of 6 or more characters.");
                return;
            }
            try
            {
                // Both rows are saved together, or neither is
                CustomerDb.GetData("SET XACT_ABORT ON; BEGIN TRANSACTION; " +
                    "INSERT INTO Customers (CustomerName, PhoneNumber, Email, Address) VALUES (@n, @p, '', @a); " +
                    "INSERT INTO CustomerAccounts (CustomerID, Username, PasswordHash) " +
                    "VALUES (SCOPE_IDENTITY(), @u, @h); COMMIT;",
                    new SqlParameter("@n", txtName.Text.Trim()),
                    new SqlParameter("@p", txtPhone.Text.Trim()),
                    new SqlParameter("@a", txtAddress.Text.Trim()),
                    new SqlParameter("@u", txtUser.Text.Trim()),
                    new SqlParameter("@h", CustomerDb.Hash(txtPass.Text)));
                MessageBox.Show("Account created. You can log in now.");
                Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show(ex.Number == 2627 || ex.Number == 2601
                    ? "That username is taken." : "Database error: " + ex.Message);
            }
        }
    }

    // ---------- Customer menu and orders ----------
    class ShopForm : Form
    {
        int customerId;
        MenuPanel menu;
        DataGridView orders;
        DateTimePicker pickup;
        ComboBox cmbPayment;

        readonly Color brown = Color.FromArgb(75, 30, 8);
        readonly Color orange = Color.FromArgb(200, 105, 25);
        readonly Color card = Color.FromArgb(255, 248, 240);
        Label lblTotal;

        public ShopForm(int id)
        {
            customerId = id;
            Text = "SweetBite - Order";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1200, 650);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(253, 236, 218);
            Font = new Font("Segoe UI", 14, GraphicsUnit.Pixel);

            // Brown sidebar
            Panel side = new Panel { BackColor = brown };
            side.SetBounds(0, 0, 180, 650);
            Controls.Add(side);
            side.Controls.Add(Title("SweetBite", 30, Color.Wheat, 18, 25));
            side.Controls.Add(Title("Bake Happiness", 14, Color.Wheat, 38, 65));
            Button logout = AddButton("Logout", 20, 580, 140, orange);
            logout.Click += (s, e) => Application.Restart();
            side.Controls.Add(logout);

            // Welcome text and cake picture
            Controls.Add(Title("Welcome to SweetBite!", 32, brown, 205, 35));
            Controls.Add(Title("Freshly baked, made for your sweet moments.", 16, brown, 208, 85));
            PictureBox banner = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom };
            banner.SetBounds(900, 10, 280, 145);
            if (System.IO.File.Exists("cake_banner.png")) banner.Image = Image.FromFile("cake_banner.png");
            Controls.Add(banner);

            Controls.Add(Title("Our Menu", 22, brown, 200, 125));
            Controls.Add(Title("My Orders", 22, brown, 930, 165));
            menu = new MenuPanel(true, 730, 385) { Location = new Point(190, 155) };
            menu.CartChanged += () => lblTotal.Text = "Total: Rs. " + menu.Total();
            Controls.Add(menu);
            orders = Grid(930, 200, 260, 340);
            orders.ReadOnly = true;

            // Order bar
            lblTotal = Title("Total: Rs. 0", 24, brown, 200, 545);
            Controls.Add(lblTotal);
            Controls.Add(Title("Pickup date", 14, brown, 200, 603));
            pickup = new DateTimePicker { Location = new Point(290, 600), Width = 260, MinDate = DateTime.Today };
            Controls.Add(pickup);
            Controls.Add(Title("Payment", 14, brown, 580, 603));
            cmbPayment = new ComboBox
            {
                Location = new Point(650, 600),
                Width = 200,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbPayment.Items.AddRange(new object[] { "Cash on Pickup", "Online Payment (Card)" });
            cmbPayment.SelectedIndex = 0;
            Controls.Add(cmbPayment);
            Button place = AddButton("Place Order", 960, 588, 220, brown);
            place.Click += PlaceOrder;
            Controls.Add(place);

            Load += (s, e) => LoadData();
        }

        Label Title(string text, int size, Color color, int x, int y)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                ForeColor = color,
                Location = new Point(x, y),
                Font = new Font("Georgia", size, GraphicsUnit.Pixel)
            };
        }

        Button AddButton(string text, int x, int y, int width, Color color)
        {
            Button b = new Button
            {
                Text = text,
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Georgia", 16, GraphicsUnit.Pixel)
            };
            b.FlatAppearance.BorderSize = 0;
            b.SetBounds(x, y, width, 45);
            return b;
        }

        DataGridView Grid(int x, int y, int w, int h)
        {
            DataGridView g = new DataGridView
            {
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AllowUserToResizeRows = false,
                BackgroundColor = card,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = Color.FromArgb(235, 210, 185),
                EnableHeadersVisualStyles = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeight = 38,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            };
            g.ColumnHeadersDefaultCellStyle.BackColor = brown;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.DefaultCellStyle.BackColor = card;
            g.DefaultCellStyle.ForeColor = brown;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(245, 205, 160);
            g.DefaultCellStyle.SelectionForeColor = brown;
            g.RowTemplate.Height = 32;
            g.SetBounds(x, y, w, h);
            Controls.Add(g);
            return g;
        }

        void LoadData()
        {
            menu.LoadProducts(CustomerDb.GetData(MenuPanel.Query));
            lblTotal.Text = "Total: Rs. 0";

            orders.DataSource = CustomerDb.GetData("SELECT OrderID, PickupDate, TotalAmount, " +
                "OrderStatus FROM Orders WHERE CustomerID=@c ORDER BY OrderDate DESC",
                new SqlParameter("@c", customerId));
        }

        void PlaceOrder(object sender, EventArgs e)
        {
            if (menu.Cart.Count == 0)
            {
                MessageBox.Show("Choose a quantity for at least one product.");
                return;
            }

            bool online = cmbPayment.SelectedIndex == 1;
            decimal shown = menu.Total();
            if (online)
                using (PaymentForm card = new PaymentForm(shown))
                    if (card.ShowDialog(this) != DialogResult.OK) return;

            using (SqlConnection con = new SqlConnection(CustomerDb.Connect))
            {
                con.Open();
                SqlTransaction tran = con.BeginTransaction();   // not committed = nothing is saved
                try
                {
                    SqlCommand order = new SqlCommand("INSERT INTO Orders (CustomerID, UserID, OrderDate, " +
                        "PickupDate, TotalAmount, OrderStatus, StockDeducted) VALUES (@c, " +
                        "(SELECT TOP 1 UserID FROM Users WHERE Role='Admin' AND AccountStatus='Active' ORDER BY UserID), GETDATE(), @d, 0, 'Pending', 1); " +
                        "SELECT SCOPE_IDENTITY();", con, tran);
                    order.Parameters.AddWithValue("@c", customerId);
                    order.Parameters.AddWithValue("@d", pickup.Value.Date);
                    int orderId = Convert.ToInt32(order.ExecuteScalar());

                    foreach (var chosen in menu.Cart)
                    {
                        // Take stock only if enough is available
                        SqlCommand item = new SqlCommand(
                            "UPDATE Products SET AvailableQuantity = AvailableQuantity - @q " +
                            "WHERE ProductID=@p AND AvailableQuantity >= @q; " +
                            "IF @@ROWCOUNT = 1 INSERT INTO OrderDetails (OrderID, ProductID, Quantity, UnitPrice, Subtotal) " +
                            "SELECT @o, ProductID, @q, Price, Price * @q FROM Products WHERE ProductID=@p; " +
                            "SELECT COUNT(*) FROM OrderDetails WHERE OrderID=@o AND ProductID=@p;", con, tran);
                        item.Parameters.AddWithValue("@o", orderId);
                        item.Parameters.AddWithValue("@p", chosen.Key);
                        item.Parameters.AddWithValue("@q", chosen.Value);
                        if (Convert.ToInt32(item.ExecuteScalar()) == 0)
                        {
                            MessageBox.Show("Not enough stock for " + menu.NameOf(chosen.Key));
                            return;
                        }
                    }

                    SqlCommand total = new SqlCommand("UPDATE Orders SET TotalAmount=" +
                        "(SELECT SUM(Subtotal) FROM OrderDetails WHERE OrderID=@o) WHERE OrderID=@o", con, tran);
                    total.Parameters.AddWithValue("@o", orderId);
                    total.ExecuteNonQuery();

                    // A price may have changed while the customer was paying
                    SqlCommand check = new SqlCommand("SELECT TotalAmount FROM Orders WHERE OrderID=@o", con, tran);
                    check.Parameters.AddWithValue("@o", orderId);
                    if (online && Convert.ToDecimal(check.ExecuteScalar()) != shown)
                    {
                        MessageBox.Show("Prices have changed. Please order again.");
                        return;
                    }
                    // Online is recorded as paid (demo); Cash is paid later at Billing
                    if (online)
                    {
                        SqlCommand pay = new SqlCommand(
                            "INSERT INTO Payments (OrderID, PaymentDate, AmountPaid, PaymentMethod) " +
                            "SELECT OrderID, GETDATE(), TotalAmount, @m FROM Orders WHERE OrderID=@o", con, tran);
                        pay.Parameters.AddWithValue("@o", orderId);
                        pay.Parameters.AddWithValue("@m", "Online");
                        pay.ExecuteNonQuery();
                    }
                    tran.Commit();
                    MessageBox.Show("Order saved.");
                }
                catch (SqlException ex)
                {
                    MessageBox.Show("Database error: " + ex.Message);
                    return;
                }
            }
            LoadData();
        }
    }
}