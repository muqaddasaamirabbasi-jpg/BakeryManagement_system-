using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace BakeryManagementSystem
{
    public partial class BillingForm : Form
    {
        string connect = @"Server=.\SQLEXPRESS;Database=SweetBiteBakeryDB;Integrated Security=True";
        Color brown = Color.FromArgb(75, 30, 8);

        DataGridView grid;
        TextBox txtAmount;
        ComboBox cmbMethod;
        Label lblInfo;

        public BillingForm()
        {
            InitializeComponent();
            Text = "SweetBite - Billing";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1200, 650);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(253, 236, 218);
            Font = new Font("Georgia", 14, GraphicsUnit.Pixel);

            AddLabel("Billing", 20, 15).Font = new Font("Georgia", 30, GraphicsUnit.Pixel);

            grid = new DataGridView();
            grid.SetBounds(20, 70, 800, 560);
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.RowHeadersVisible = false;
            grid.BackgroundColor = Color.White;
            grid.CellClick += (s, e) => ShowSelected();
            Controls.Add(grid);

            lblInfo = AddLabel("Click an order to pay.", 840, 80);

            AddLabel("Amount", 840, 210);
            txtAmount = new TextBox { Location = new Point(930, 207), Width = 250 };
            Controls.Add(txtAmount);

            AddLabel("Method", 840, 250);
            cmbMethod = new ComboBox
            {
                Location = new Point(930, 247),
                Width = 250,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbMethod.Items.AddRange(new object[] { "Cash", "Card", "Online" });
            cmbMethod.SelectedIndex = 0;
            Controls.Add(cmbMethod);

            AddButton("Save Payment", 840, 310, brown).Click += Pay;

            Load += (s, e) => LoadOrders();
        }

        // Each order with how much is paid and how much is left
        void LoadOrders()
        {
            DataTable table = new DataTable();
            using (SqlDataAdapter adapter = new SqlDataAdapter(
                "SELECT o.OrderID, c.CustomerName, o.TotalAmount, " +
                "ISNULL(SUM(p.AmountPaid),0) AS Paid, " +
                "o.TotalAmount - ISNULL(SUM(p.AmountPaid),0) AS Balance " +
                "FROM Orders o JOIN Customers c ON o.CustomerID=c.CustomerID " +
                "LEFT JOIN Payments p ON o.OrderID=p.OrderID " +
                "WHERE o.OrderStatus<>'Cancelled' " +
                "GROUP BY o.OrderID, c.CustomerName, o.TotalAmount " +
                "ORDER BY o.OrderID DESC", connect))
            {
                adapter.Fill(table);
            }
            grid.DataSource = table;
            grid.ClearSelection();
        }

        void ShowSelected()
        {
            if (grid.SelectedRows.Count == 0) return;
            DataGridViewRow row = grid.SelectedRows[0];
            lblInfo.Text = "Order #" + row.Cells["OrderID"].Value +
                "\n" + row.Cells["CustomerName"].Value +
                "\nTotal: Rs. " + row.Cells["TotalAmount"].Value +
                "\nDue: Rs. " + row.Cells["Balance"].Value;
            txtAmount.Text = row.Cells["Balance"].Value.ToString();
        }

        void Pay(object sender, EventArgs e)
        {
            if (grid.SelectedRows.Count == 0)
            {
                MessageBox.Show("Click an order first.");
                return;
            }

            DataGridViewRow row = grid.SelectedRows[0];
            decimal due = Convert.ToDecimal(row.Cells["Balance"].Value);
            decimal amount;

            if (!decimal.TryParse(txtAmount.Text, out amount) || amount <= 0 || amount > due)
            {
                MessageBox.Show("Enter an amount between 1 and " + due + ".");
                return;
            }

            try
            {
                using (SqlConnection con = new SqlConnection(connect))
                using (SqlCommand cmd = new SqlCommand(
                    "INSERT INTO Payments (OrderID, PaymentDate, AmountPaid, PaymentMethod) " +
                    "VALUES (@order, GETDATE(), @amount, @method)", con))
                {
                    cmd.Parameters.AddWithValue("@order", row.Cells["OrderID"].Value);
                    cmd.Parameters.AddWithValue("@amount", amount);
                    cmd.Parameters.AddWithValue("@method", cmbMethod.Text);
                    con.Open();
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("SweetBite Receipt\n\n" +
                    "Order #" + row.Cells["OrderID"].Value +
                    "\nCustomer: " + row.Cells["CustomerName"].Value +
                    "\nPaid: Rs. " + amount + " (" + cmbMethod.Text + ")" +
                    "\nRemaining: Rs. " + (due - amount));

                LoadOrders();
                txtAmount.Clear();
                lblInfo.Text = "Click an order to pay.";
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error: " + ex.Message);
            }
        }

        Label AddLabel(string text, int x, int y)
        {
            Label l = new Label { Text = text, AutoSize = true, ForeColor = brown, Location = new Point(x, y) };
            Controls.Add(l);
            return l;
        }

        Button AddButton(string text, int x, int y, Color color)
        {
            Button b = new Button
            {
                Text = text,
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            b.SetBounds(x, y, 340, 40);
            Controls.Add(b);
            return b;
        }
    }
}