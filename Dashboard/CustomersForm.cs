using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace BakeryManagementSystem
{
    public partial class CustomersForm : Form
    {
        string connect = @"Server=.\SQLEXPRESS;Database=SweetBiteBakeryDB;Integrated Security=True";
        Color brown = Color.FromArgb(75, 30, 8);
        Color orange = Color.FromArgb(200, 105, 25);

        TextBox txtSearch, txtName, txtPhone, txtEmail, txtAddress;
        DataGridView grid;
        int selectedId = 0;   // 0 means no customer is selected

        public CustomersForm()
        {
            InitializeComponent();
            Text = "SweetBite - Customers";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1200, 650);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(253, 236, 218);
            Font = new Font("Georgia", 14, GraphicsUnit.Pixel);

            AddLabel("Customers", 20, 15).Font = new Font("Georgia", 30, GraphicsUnit.Pixel);
            AddLabel("Search by name", 440, 30);
            txtSearch = AddBox(570, 27, 250);
            txtSearch.TextChanged += (s, e) => LoadCustomers();

            grid = new DataGridView();
            grid.SetBounds(20, 70, 800, 560);
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.RowHeadersVisible = false;
            grid.BackgroundColor = Color.White;
            grid.CellClick += Grid_CellClick;
            Controls.Add(grid);

            AddLabel("Name", 840, 80);
            txtName = AddBox(930, 77, 250);
            AddLabel("Phone", 840, 120);
            txtPhone = AddBox(930, 117, 250);
            AddLabel("Email", 840, 160);
            txtEmail = AddBox(930, 157, 250);
            AddLabel("Address", 840, 200);
            txtAddress = AddBox(930, 197, 250);

            AddButton("Add", 840, 260, 165, brown).Click += (s, e) => Save(false);
            AddButton("Update", 1015, 260, 165, brown).Click += (s, e) => Save(true);
            AddButton("Delete", 840, 310, 165, Color.Firebrick).Click += Delete_Click;
            AddButton("Clear", 1015, 310, 165, orange).Click += (s, e) => ClearFields();

            Load += (s, e) => LoadCustomers();
        }

        void LoadCustomers()
        {
            DataTable table = new DataTable();
            using (SqlDataAdapter adapter = new SqlDataAdapter(
                "SELECT CustomerID, CustomerName, PhoneNumber, Email, Address " +
                "FROM Customers WHERE CustomerName LIKE @search", connect))
            {
                adapter.SelectCommand.Parameters.AddWithValue("@search", "%" + txtSearch.Text + "%");
                adapter.Fill(table);
            }
            grid.DataSource = table;
        }

        void Grid_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            DataGridViewRow row = grid.Rows[e.RowIndex];
            selectedId = Convert.ToInt32(row.Cells["CustomerID"].Value);
            txtName.Text = row.Cells["CustomerName"].Value.ToString();
            txtPhone.Text = row.Cells["PhoneNumber"].Value.ToString();
            txtEmail.Text = row.Cells["Email"].Value.ToString();
            txtAddress.Text = row.Cells["Address"].Value.ToString();
        }

        void Save(bool update)
        {
            if (update && selectedId == 0)
            {
                MessageBox.Show("Click a customer in the table first.");
                return;
            }
            if (txtName.Text.Trim() == "" || txtPhone.Text.Trim() == "")
            {
                MessageBox.Show("Name and phone are required.");
                return;
            }

            string query = update
                ? "UPDATE Customers SET CustomerName=@name, PhoneNumber=@phone, " +
                  "Email=@email, Address=@address WHERE CustomerID=@id"
                : "INSERT INTO Customers (CustomerName, PhoneNumber, Email, Address) " +
                  "VALUES (@name, @phone, @email, @address)";

            Run(query, update ? "Customer updated." : "Customer added.");
        }

        void Delete_Click(object sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Click a customer in the table first.");
                return;
            }
            if (MessageBox.Show("Delete " + txtName.Text + "?", "Confirm",
                    MessageBoxButtons.YesNo) == DialogResult.Yes)
                Run("DELETE FROM Customers WHERE CustomerID=@id", "Customer deleted.");
        }

        void Run(string query, string message)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(connect))
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@id", selectedId);
                    cmd.Parameters.AddWithValue("@name", txtName.Text.Trim());
                    cmd.Parameters.AddWithValue("@phone", txtPhone.Text.Trim());
                    cmd.Parameters.AddWithValue("@email", txtEmail.Text.Trim());
                    cmd.Parameters.AddWithValue("@address", txtAddress.Text.Trim());
                    con.Open();
                    cmd.ExecuteNonQuery();
                }
                MessageBox.Show(message);
                ClearFields();
                LoadCustomers();
            }
            catch (SqlException ex)
            {
                if (query.StartsWith("DELETE") && ex.Number == 547)
                    MessageBox.Show("This customer has orders, so they cannot be deleted.");
                else
                    MessageBox.Show("Database error: " + ex.Message);
            }
        }

        void ClearFields()
        {
            selectedId = 0;
            txtName.Clear();
            txtPhone.Clear();
            txtEmail.Clear();
            txtAddress.Clear();
            grid.ClearSelection();
        }

        Label AddLabel(string text, int x, int y)
        {
            Label l = new Label { Text = text, AutoSize = true, ForeColor = brown, Location = new Point(x, y) };
            Controls.Add(l);
            return l;
        }

        TextBox AddBox(int x, int y, int width)
        {
            TextBox t = new TextBox { Location = new Point(x, y), Width = width };
            Controls.Add(t);
            return t;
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
            b.SetBounds(x, y, width, 40);
            Controls.Add(b);
            return b;
        }
    }
}