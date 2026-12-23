using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace BakeryManagementSystem
{
    public partial class ReportsForm : Form
    {
        string connect = @"Server=.\SQLEXPRESS;Database=SweetBiteBakeryDB;Integrated Security=True";

        public ReportsForm()
        {
            InitializeComponent();
            Text = "SweetBite - Reports";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1200, 650);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(253, 236, 218);
            Font = new Font("Georgia", 14, GraphicsUnit.Pixel);
            Color brown = Color.FromArgb(75, 30, 8);

            Label title = new Label
            {
                Text = "Reports",
                AutoSize = true,
                ForeColor = brown,
                Font = new Font("Georgia", 30, GraphicsUnit.Pixel),
                Location = new Point(20, 15)
            };
            Controls.Add(title);

            ComboBox cmb = new ComboBox
            {
                Location = new Point(200, 25),
                Width = 300,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmb.Items.AddRange(new object[] { "Daily Sales", "Best-Selling Products",
                "Low Stock Products", "Customer Spending" });
            Controls.Add(cmb);

            DataGridView grid = new DataGridView
            {
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            grid.SetBounds(20, 70, 1160, 510);
            Controls.Add(grid);


            // One SQL query for each report, in the same order as the list
            string[] queries =
            {
                "SELECT CAST(OrderDate AS date) AS SaleDate, COUNT(*) AS Orders, " +
                "SUM(TotalAmount) AS TotalSales FROM Orders WHERE OrderStatus<>'Cancelled' " +
                "GROUP BY CAST(OrderDate AS date) ORDER BY SaleDate DESC",

                "SELECT p.ProductName, SUM(d.Quantity) AS QuantitySold, SUM(d.Subtotal) AS Sales " +
                "FROM OrderDetails d JOIN Products p ON d.ProductID=p.ProductID " +
                "JOIN Orders o ON d.OrderID=o.OrderID WHERE o.OrderStatus<>'Cancelled' " +
                "GROUP BY p.ProductName ORDER BY QuantitySold DESC",

                "SELECT ProductName, AvailableQuantity, MinimumStockLevel FROM Products " +
                "WHERE AvailableQuantity <= MinimumStockLevel",

                "SELECT c.CustomerName, COUNT(o.OrderID) AS Orders, SUM(o.TotalAmount) AS TotalSpent " +
                "FROM Customers c JOIN Orders o ON c.CustomerID=o.CustomerID " +
                "WHERE o.OrderStatus<>'Cancelled' " +
                "GROUP BY c.CustomerID, c.CustomerName ORDER BY TotalSpent DESC"
            };

            cmb.SelectedIndexChanged += (s, e) =>
            {
                DataTable table = new DataTable();
                using (SqlDataAdapter adapter = new SqlDataAdapter(queries[cmb.SelectedIndex], connect))
                    adapter.Fill(table);
                grid.DataSource = table;
            };

            Load += (s, e) => cmb.SelectedIndex = 0;
        }
    }
}