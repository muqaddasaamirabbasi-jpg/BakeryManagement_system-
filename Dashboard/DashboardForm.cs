using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace BakeryManagementSystem
{
    public partial class DashboardForm : Form
    {
        Color brown = Color.FromArgb(75, 30, 8);
        Color orange = Color.FromArgb(200, 105, 25);
        Color cream = Color.FromArgb(253, 236, 218);
        Color card = Color.FromArgb(255, 247, 238);

        string connect = @"Server=.\SQLEXPRESS;Database=SweetBiteBakeryDB;Integrated Security=True";

        public DashboardForm()
        {
            InitializeComponent();
            Text = "SweetBite Bakery Management System";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1200, 650);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = cream;

            BuildSidebar();
            content.SetBounds(160, 0, 1040, 650);
            content.BackColor = Color.Transparent;
            Controls.Add(content);
            ShowPage("Dashboard");
        }

        // Everything opens here, on the right of the menu
        readonly Panel content = new Panel();
        readonly Dictionary<string, Button> menuButtons = new Dictionary<string, Button>();

        void ShowPage(string name)
        {
            // Only the admin can manage users
            if (name == "Users" && LoginForm.Role != "Admin")
            {
                MessageBox.Show("Only Admin can open Users.");
                return;
            }

            content.SuspendLayout();
            while (content.Controls.Count > 0) content.Controls[0].Dispose();
            foreach (var item in menuButtons)
                item.Value.BackColor = item.Key == name ? orange : brown;

            if (name == "Dashboard")
            {
                BuildHeader();
                BuildCards();
                BuildChart();
                BuildBestSellers();
                BuildOrders();
                Theme.Style(content);
            }
            else
            {
                Form page = null;
                if (name == "Menu") page = new MenuForm();
                else if (name == "Products") page = new ProductsForm();
                else if (name == "Categories") page = new CategoriesForm();
                else if (name == "Customers") page = new CustomersForm();
                else if (name == "Orders") page = new OrderForm();
                else if (name == "Billing") page = new BillingForm();
                else if (name == "Inventory") page = new InventoryForm();
                else if (name == "Reports") page = new ReportsForm();
                else if (name == "Users") page = new UsersForm();

                // Put the screen inside this window instead of opening a new one
                page.TopLevel = false;
                page.FormBorderStyle = FormBorderStyle.None;
                page.StartPosition = FormStartPosition.Manual;
                page.Scale(new SizeF(content.Width / 1200f, 1f));   // fit beside the menu
                page.Location = Point.Empty;
                content.Controls.Add(page);
                page.Show();
                Theme.Apply(page);
            }
            content.ResumeLayout();
        }

        // Left menu
        void BuildSidebar()
        {
            Panel side = AddPanel(this, 0, 0, 160, 650, brown);
            AddText(side, "SweetBite", 26, Color.Wheat, 15, 20);
            AddText(side, "Bake Happiness", 12, Color.Wheat, 30, 55);

            string[] menu = { "Dashboard", "Menu", "Products", "Categories", "Customers", "Orders",
                "Billing", "Inventory", "Reports", "Users", "Logout" };

            for (int i = 0; i < menu.Length; i++)
            {
                string name = menu[i];
                Button b = AddButton(side, name, 10, 88 + i * 49, 140, 38, brown);
                if (name != "Logout") menuButtons[name] = b;
                b.Click += (s, e) =>
                {
                    if (name == "Logout") Application.Restart();
                    else ShowPage(name);
                };
            }
        }

        // Moving cake banner with the greeting and New Order button
        void BuildHeader()
        {
            CakeShow banner = new CakeShow();
            banner.SetBounds(10, 8, 1020, 150);
            content.Controls.Add(banner);

            string hello = DateTime.Now.Hour < 12 ? "Good morning!" : DateTime.Now.Hour < 17 ? "Good afternoon!" : "Good evening!";
            AddText(banner, hello, 30, Color.Wheat, 18, 12);
            AddText(banner, "Let's make today sweeter...", 15, Color.Wheat, 22, 52);
            AddText(banner, DateTime.Now.ToString("ddd, MMM dd, yyyy") + "   " + LoginForm.Role, 13, Color.Wheat, 22, 76);
            Button b = AddButton(banner, "+ New Order", 22, 102, 150, 36, orange);
            b.Click += (s, e) => BeginInvoke((Action)(() => ShowPage("Orders")));
        }

        // Four summary boxes (from the database)
        void BuildCards()
        {
            string[] title = { "Today's Sales", "Orders Today", "Products", "Low Stock" };
            string today = " FROM Orders WHERE CAST(OrderDate AS date)=CAST(GETDATE() AS date) AND OrderStatus<>'Cancelled'";
            string[] value =
            {
                "Rs. " + GetData("SELECT ISNULL(SUM(TotalAmount),0)" + today).Rows[0][0],
                GetData("SELECT COUNT(*)" + today).Rows[0][0].ToString(),
                GetData("SELECT COUNT(*) FROM Products").Rows[0][0].ToString(),
                GetData("SELECT COUNT(*) FROM Products WHERE AvailableQuantity<=MinimumStockLevel").Rows[0][0].ToString()
            };
            string[] note = { "From orders", "Placed today", "Total Products", "Needs Attention" };

            for (int i = 0; i < 4; i++)
            {
                Panel p = AddPanel(content, 10 + i * 258, 166, 246, 76, card);
                AddText(p, title[i], 13, brown, 15, 6);
                AddText(p, value[i], 24, brown, 15, 24);
                AddText(p, note[i], 12, i == 3 ? Color.Red : Color.Green, 15, 55);
            }
        }

        // Weekly sales line chart, drawn by us
        void BuildChart()
        {
            Panel p = AddPanel(content, 10, 250, 610, 175, card);
            AddText(p, "Weekly Sales Overview", 16, brown, 15, 10);
            int[] sales = new int[7];
            string[] days = new string[7];
            int max = 1;

            for (int i = 0; i < 7; i++)
            {
                DateTime day = DateTime.Today.AddDays(i - 6);
                days[i] = day.ToString("ddd");
                sales[i] = Convert.ToInt32(GetData("SELECT ISNULL(SUM(TotalAmount),0) FROM Orders " +
                    "WHERE CAST(OrderDate AS date)='" + day.ToString("yyyyMMdd") + "' AND OrderStatus<>'Cancelled'").Rows[0][0]);
                max = Math.Max(max, sales[i]);
            }

            p.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Point[] points = new Point[7];

                for (int i = 0; i < 7; i++)
                {
                    points[i] = new Point(50 + i * 88, 145 - sales[i] * 85 / max);
                    g.DrawString(days[i], Font, Brushes.SaddleBrown, points[i].X - 14, 155);
                }

                g.DrawCurve(new Pen(orange, 3), points, 0.3f);

                for (int i = 0; i < 7; i++)
                {
                    g.FillEllipse(new SolidBrush(orange), points[i].X - 5, points[i].Y - 5, 10, 10);
                    g.DrawString("Rs." + sales[i], Font, Brushes.SaddleBrown, points[i].X - 18, points[i].Y - 22);
                }
            };
        }

        // Recent orders table (from the database)
        void BuildOrders()
        {
            Panel p = AddPanel(content, 10, 433, 1020, 211, card);
            AddText(p, "Recent Orders", 16, brown, 15, 6);

            DataGridView grid = new DataGridView();
            grid.SetBounds(10, 25, 1000, 186);
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.RowHeadersVisible = false;
            grid.AllowUserToAddRows = false;
            grid.ReadOnly = true;
            grid.BackgroundColor = card;
            grid.BorderStyle = BorderStyle.None;
            grid.DefaultCellStyle.BackColor = card;

            grid.DataSource = GetData(
                "SELECT TOP 5 o.OrderID AS [Order ID], c.CustomerName AS Customer, " +
                "o.TotalAmount AS [Total Amount], o.OrderStatus AS Status " +
                "FROM Orders o JOIN Customers c ON o.CustomerID=c.CustomerID " +
                "ORDER BY o.OrderDate DESC");
            p.Controls.Add(grid);
        }

        // Best selling products
        void BuildBestSellers()
        {
            Panel p = AddPanel(content, 630, 250, 400, 175, card);
            AddText(p, "Best-Selling Products", 16, brown, 15, 8);
            DataTable t = GetData(
                "SELECT TOP 3 p.ProductName, p.Price, SUM(d.Quantity) AS Sold " +
                "FROM OrderDetails d JOIN Products p ON d.ProductID=p.ProductID " +
                "JOIN Orders o ON d.OrderID=o.OrderID WHERE o.OrderStatus<>'Cancelled' " +
                "GROUP BY p.ProductID, p.ProductName, p.Price ORDER BY Sold DESC");

            for (int i = 0; i < t.Rows.Count; i++)
            {
                int y = 36 + i * 46;
                int sold = Convert.ToInt32(t.Rows[i]["Sold"]);
                int top = Convert.ToInt32(t.Rows[0]["Sold"]);
                AddText(p, t.Rows[i]["ProductName"].ToString(), 14, brown, 15, y);
                AddText(p, sold + " sold", 12, brown, 15, y + 20);
                AddPanel(p, 90, y + 25, sold * 200 / Math.Max(top, 1), 7, orange);
                AddText(p, "Rs. " + t.Rows[i]["Price"], 15, brown, 300, y + 8);
            }
        }

        // Runs a SELECT query and returns the result as a table
        DataTable GetData(string query)
        {
            DataTable table = new DataTable();
            using (SqlDataAdapter adapter = new SqlDataAdapter(query, connect))
            {
                adapter.Fill(table);
            }
            return table;
        }

        // Small helper methods used above
        Panel AddPanel(Control parent, int x, int y, int w, int h, Color color)
        {
            Panel p = new Panel();
            p.SetBounds(x, y, w, h);
            p.BackColor = color;
            parent.Controls.Add(p);
            return p;
        }

        void AddText(Control parent, string text, int size, Color color, int x, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.ForeColor = color;
            l.BackColor = Color.Transparent;
            l.Font = new Font("Georgia", size, GraphicsUnit.Pixel);
            l.Location = new Point(x, y);
            parent.Controls.Add(l);
        }

        Button AddButton(Control parent, string text, int x, int y, int w, int h, Color color)
        {
            Button b = new Button();
            b.Text = text;
            b.SetBounds(x, y, w, h);
            b.BackColor = color;
            b.ForeColor = Color.White;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Font = new Font("Georgia", 14, GraphicsUnit.Pixel);
            parent.Controls.Add(b);
            return b;
        }
    }
}