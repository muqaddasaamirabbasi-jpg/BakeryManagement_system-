using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace BakeryManagementSystem
{
    public partial class OrderForm : Form
    {
        string connect = @"Server=.\SQLEXPRESS;Database=SweetBiteBakeryDB;Integrated Security=True";
        Color brown = Color.FromArgb(75, 30, 8);
        Color orange = Color.FromArgb(200, 105, 25);

        ComboBox cmbCustomer, cmbProduct;
        NumericUpDown numQty;
        DateTimePicker pickup;
        DataGridView gridCart, gridOrders;
        Label lblTotal;
        DataTable cart = new DataTable();

        public OrderForm()
        {
            InitializeComponent();
            Text = "SweetBite - Orders";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1200, 650);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(253, 236, 218);
            Font = new Font("Georgia", 14, GraphicsUnit.Pixel);

            // New order (left side)
            AddLabel("New Order", 20, 15).Font = new Font("Georgia", 28, GraphicsUnit.Pixel);
            AddLabel("Customer", 20, 70);
            cmbCustomer = AddCombo(130, 67);
            AddLabel("Product", 20, 110);
            cmbProduct = AddCombo(130, 107);
            AddLabel("Quantity", 20, 150);
            numQty = new NumericUpDown { Minimum = 1, Maximum = 1000, Location = new Point(130, 147), Width = 100 };
            Controls.Add(numQty);
            AddButton("Add to Order", 250, 142, 180, orange).Click += AddItem;
            AddLabel("Pickup Date", 20, 190);
            pickup = new DateTimePicker { Location = new Point(130, 187), Width = 300, MinDate = DateTime.Today };
            Controls.Add(pickup);

            cart.Columns.Add("ProductID", typeof(int));
            cart.Columns.Add("Product", typeof(string));
            cart.Columns.Add("Quantity", typeof(int));
            cart.Columns.Add("Price", typeof(decimal));
            cart.Columns.Add("Subtotal", typeof(decimal));
            gridCart = AddGrid(20, 230, 480, 300);
            gridCart.DataSource = cart;

            lblTotal = AddLabel("Total: Rs. 0", 20, 545);
            lblTotal.Font = new Font("Georgia", 22, GraphicsUnit.Pixel);
            AddButton("Clear", 20, 590, 150, orange).Click += (s, e) => { cart.Clear(); ShowTotal(); };
            AddButton("Save Order", 320, 590, 180, brown).Click += SaveOrder;

            // All orders (right side)
            AddLabel("All Orders", 530, 20).Font = new Font("Georgia", 28, GraphicsUnit.Pixel);
            gridOrders = AddGrid(530, 70, 650, 500);
            AddButton("Mark Completed", 530, 590, 180, orange).Click += Complete;
            AddButton("Cancel Order", 730, 590, 180, Color.Firebrick).Click += CancelOrder;

            // Double-click an order to see its items
            AddLabel("Double-click an order to see its items.", 720, 30);
            gridOrders.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                int id = Convert.ToInt32(gridOrders.Rows[e.RowIndex].Cells["OrderID"].Value);
                DataTable items = GetData("SELECT p.ProductName, d.Quantity, d.UnitPrice, d.Subtotal " +
                    "FROM OrderDetails d JOIN Products p ON d.ProductID=p.ProductID WHERE d.OrderID=" + id);

                string text = "";
                foreach (DataRow row in items.Rows)
                    text += row["ProductName"] + "  x " + row["Quantity"] + "  @ Rs. " +
                            row["UnitPrice"] + "  =  Rs. " + row["Subtotal"] + "\n";

                MessageBox.Show(text == "" ? "This order has no items." : text, "Order #" + id);
            };

            Load += (s, e) =>
            {
                gridCart.Columns["ProductID"].Visible = false;
                Fill(cmbCustomer, "SELECT CustomerID, CustomerName FROM Customers", "CustomerName", "CustomerID");
                Fill(cmbProduct, "SELECT ProductID, ProductName FROM Products WHERE ProductStatus='Active'",
                    "ProductName", "ProductID");
                LoadOrders();
            };
        }

        void AddItem(object sender, EventArgs e)
        {
            if (cmbProduct.SelectedValue == null) return;
            int id = (int)cmbProduct.SelectedValue;
            DataRow p = GetData("SELECT Price, AvailableQuantity FROM Products WHERE ProductID=" + id).Rows[0];

            int qty = (int)numQty.Value;
            foreach (DataRow row in cart.Rows)
                if ((int)row["ProductID"] == id) qty += (int)row["Quantity"];

            if (qty > Convert.ToInt32(p["AvailableQuantity"]))
            {
                MessageBox.Show("Only " + p["AvailableQuantity"] + " available.");
                return;
            }

            // Remove the old line for this product, then add the new one
            for (int i = cart.Rows.Count - 1; i >= 0; i--)
                if ((int)cart.Rows[i]["ProductID"] == id) cart.Rows.RemoveAt(i);

            decimal price = (decimal)p["Price"];
            cart.Rows.Add(id, cmbProduct.Text, qty, price, price * qty);
            ShowTotal();
        }

        decimal Total()
        {
            decimal total = 0;
            foreach (DataRow row in cart.Rows) total += (decimal)row["Subtotal"];
            return total;
        }

        void ShowTotal()
        {
            lblTotal.Text = "Total: Rs. " + Total();
        }

        // Save the order, its items and the new stock together
        void SaveOrder(object sender, EventArgs e)
        {
            if (cmbCustomer.SelectedValue == null || cart.Rows.Count == 0)
            {
                MessageBox.Show("Choose a customer and add at least one product.");
                return;
            }

            using (SqlConnection con = new SqlConnection(connect))
            {
                con.Open();
                SqlTransaction tran = con.BeginTransaction();
                try
                {
                    SqlCommand order = new SqlCommand(
                        "INSERT INTO Orders (CustomerID, UserID, OrderDate, PickupDate, TotalAmount, " +
                        "OrderStatus, StockDeducted) VALUES (@cust, " +
                        "@user, GETDATE(), @pickup, " +
                        "@total, 'Pending', 1); SELECT SCOPE_IDENTITY();", con, tran);
                    order.Parameters.AddWithValue("@user", LoginForm.UserId);
                    order.Parameters.AddWithValue("@cust", cmbCustomer.SelectedValue);
                    order.Parameters.AddWithValue("@pickup", pickup.Value.Date);
                    order.Parameters.AddWithValue("@total", Total());
                    int orderId = Convert.ToInt32(order.ExecuteScalar());

                    foreach (DataRow row in cart.Rows)
                    {
                        SqlCommand item = new SqlCommand(
                            "INSERT INTO OrderDetails (OrderID, ProductID, Quantity, UnitPrice, Subtotal) " +
                            "VALUES (@order, @product, @qty, @price, @sub); " +
                            "UPDATE Products SET AvailableQuantity = AvailableQuantity - @qty " +
                            "WHERE ProductID=@product AND AvailableQuantity >= @qty;", con, tran);
                        item.Parameters.AddWithValue("@order", orderId);
                        item.Parameters.AddWithValue("@product", row["ProductID"]);
                        item.Parameters.AddWithValue("@qty", row["Quantity"]);
                        item.Parameters.AddWithValue("@price", row["Price"]);
                        item.Parameters.AddWithValue("@sub", row["Subtotal"]);
                        // 2 rows = item added and stock reduced
                        if (item.ExecuteNonQuery() < 2)
                        {
                            tran.Rollback();
                            MessageBox.Show("Not enough stock for " + row["Product"]);
                            return;
                        }
                    }

                    tran.Commit();
                    MessageBox.Show("Order saved.");
                    cart.Clear();
                    ShowTotal();
                    LoadOrders();
                }
                catch (SqlException ex)
                {
                    tran.Rollback();   // nothing is saved if any step fails
                    MessageBox.Show("Database error: " + ex.Message);
                }
            }
        }

        void Complete(object sender, EventArgs e)
        {
            if (gridOrders.CurrentRow == null) return;
            using (SqlConnection con = new SqlConnection(connect))
            {
                SqlCommand cmd = new SqlCommand(
                    "UPDATE Orders SET OrderStatus='Completed' WHERE OrderID=@id AND OrderStatus='Pending'", con);
                cmd.Parameters.AddWithValue("@id", gridOrders.CurrentRow.Cells["OrderID"].Value);
                con.Open();
                cmd.ExecuteNonQuery();
            }
            LoadOrders();
        }

        // Cancels a pending, unpaid order and puts its stock back
        void CancelOrder(object sender, EventArgs e)
        {
            if (gridOrders.CurrentRow == null) return;
            int id = Convert.ToInt32(gridOrders.CurrentRow.Cells["OrderID"].Value);
            if (MessageBox.Show("Cancel order #" + id + "?", "Confirm",
                    MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            try
            {
                using (SqlConnection con = new SqlConnection(connect))
                using (SqlCommand cmd = new SqlCommand(
                    "SET XACT_ABORT ON; BEGIN TRANSACTION; " +
                    "UPDATE Orders SET OrderStatus='Cancelled' WHERE OrderID=@id AND OrderStatus='Pending' " +
                    "AND NOT EXISTS (SELECT 1 FROM Payments WHERE OrderID=@id); " +
                    "DECLARE @done int = @@ROWCOUNT; " +
                    "IF @done = 1 UPDATE p SET p.AvailableQuantity = p.AvailableQuantity + d.Qty " +
                    "FROM Products p JOIN (SELECT ProductID, SUM(Quantity) AS Qty FROM OrderDetails " +
                    "WHERE OrderID=@id GROUP BY ProductID) d ON p.ProductID=d.ProductID; " +
                    "COMMIT; SELECT @done;", con))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    con.Open();
                    if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                        MessageBox.Show("Only pending orders with no payment can be cancelled.");
                }
                LoadOrders();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error: " + ex.Message);
            }
        }

        void LoadOrders()
        {
            gridOrders.DataSource = GetData(
                "SELECT o.OrderID, c.CustomerName, o.OrderDate, o.TotalAmount, o.OrderStatus " +
                "FROM Orders o JOIN Customers c ON o.CustomerID=c.CustomerID ORDER BY o.OrderDate DESC");
        }

        DataTable GetData(string query)
        {
            DataTable table = new DataTable();
            using (SqlDataAdapter adapter = new SqlDataAdapter(query, connect))
                adapter.Fill(table);
            return table;
        }

        void Fill(ComboBox box, string query, string show, string value)
        {
            box.DataSource = GetData(query);
            box.DisplayMember = show;
            box.ValueMember = value;
        }

        // Design helpers
        Label AddLabel(string text, int x, int y)
        {
            Label l = new Label { Text = text, AutoSize = true, ForeColor = brown, Location = new Point(x, y) };
            Controls.Add(l);
            return l;
        }

        ComboBox AddCombo(int x, int y)
        {
            ComboBox c = new ComboBox
            {
                Location = new Point(x, y),
                Width = 300,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            Controls.Add(c);
            return c;
        }

        Button AddButton(string text, int x, int y, int width, Color color)
        {
            Button b = new Button
            {
                Text = text,
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            b.SetBounds(x, y, width, 38);
            Controls.Add(b);
            return b;
        }

        DataGridView AddGrid(int x, int y, int w, int h)
        {
            DataGridView g = new DataGridView
            {
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                BackgroundColor = Color.White
            };
            g.SetBounds(x, y, w, h);
            Controls.Add(g);
            return g;
        }
    }
}