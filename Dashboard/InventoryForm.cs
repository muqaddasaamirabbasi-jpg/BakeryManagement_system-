using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace BakeryManagementSystem
{
    public partial class InventoryForm : Form
    {
        string connect = @"Server=.\SQLEXPRESS;Database=SweetBiteBakeryDB;Integrated Security=True";
        Color brown = Color.FromArgb(75, 30, 8);
        Color orange = Color.FromArgb(200, 105, 25);

        TextBox txtSearch, txtName, txtUnit, txtQty, txtMin;
        ComboBox cmbSupplier;
        DataGridView grid;
        int selectedId = 0;   // 0 means no customer is selected

        public InventoryForm()
        {
            InitializeComponent();
            Text = "SweetBite - Inventory";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1200, 650);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(253, 236, 218);
            Font = new Font("Georgia", 14, GraphicsUnit.Pixel);

            AddLabel("Inventory", 20, 15).Font = new Font("Georgia", 30, GraphicsUnit.Pixel);
            AddLabel("Search by name", 440, 30);
            txtSearch = AddBox(570, 27, 250);
            txtSearch.TextChanged += (s, e) => LoadItems();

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
            txtName = AddBox(940, 77, 240);
            AddLabel("Supplier", 840, 120);
            cmbSupplier = new ComboBox
            {
                Location = new Point(940, 117),
                Width = 240,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            Controls.Add(cmbSupplier);
            AddLabel("Unit", 840, 160);
            txtUnit = AddBox(940, 157, 240);
            AddLabel("Quantity", 840, 200);
            txtQty = AddBox(940, 197, 240);
            AddLabel("Min. Stock", 840, 240);
            txtMin = AddBox(940, 237, 240);

            AddButton("Add", 840, 290, 165, brown).Click += (s, e) => Save(false);
            AddButton("Update", 1015, 290, 165, brown).Click += (s, e) => Save(true);
            AddButton("Delete", 840, 340, 165, Color.Firebrick).Click += Delete_Click;
            AddButton("Clear", 1015, 340, 165, orange).Click += (s, e) => ClearFields();

            // Low stock rows are shown in light red
            grid.CellFormatting += (s, e) =>
            {
                DataGridViewRow row = grid.Rows[e.RowIndex];
                if (Convert.ToDecimal(row.Cells["AvailableQuantity"].Value) <=
                    Convert.ToDecimal(row.Cells["MinimumStockLevel"].Value))
                    e.CellStyle.BackColor = Color.MistyRose;
            };

            Load += (s, e) =>
            {
                DataTable suppliers = new DataTable();
                using (SqlDataAdapter adapter = new SqlDataAdapter(
                    "SELECT SupplierID, SupplierName FROM Suppliers", connect))
                    adapter.Fill(suppliers);
                cmbSupplier.DataSource = suppliers;
                cmbSupplier.DisplayMember = "SupplierName";
                cmbSupplier.ValueMember = "SupplierID";
                LoadItems();
            };
        }

        void LoadItems()
        {
            DataTable table = new DataTable();
            using (SqlDataAdapter adapter = new SqlDataAdapter(
                "SELECT i.IngredientID, i.IngredientName, s.SupplierName, i.Unit, " +
                "i.AvailableQuantity, i.MinimumStockLevel, i.LastUpdated, i.SupplierID " +
                "FROM Ingredients i JOIN Suppliers s ON i.SupplierID=s.SupplierID " +
                "WHERE i.IngredientName LIKE @search", connect))
            {
                adapter.SelectCommand.Parameters.AddWithValue("@search", "%" + txtSearch.Text + "%");
                adapter.Fill(table);
            }
            grid.DataSource = table;
            grid.Columns["SupplierID"].Visible = false;
        }

        void Grid_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            DataGridViewRow row = grid.Rows[e.RowIndex];
            selectedId = Convert.ToInt32(row.Cells["IngredientID"].Value);
            txtName.Text = row.Cells["IngredientName"].Value.ToString();
            cmbSupplier.SelectedValue = row.Cells["SupplierID"].Value;
            txtUnit.Text = row.Cells["Unit"].Value.ToString();
            txtQty.Text = row.Cells["AvailableQuantity"].Value.ToString();
            txtMin.Text = row.Cells["MinimumStockLevel"].Value.ToString();
        }

        void Save(bool update)
        {
            decimal qty, min;
            if (update && selectedId == 0)
            {
                MessageBox.Show("Click an ingredient in the table first.");
                return;
            }
            if (txtName.Text.Trim() == "" || txtUnit.Text.Trim() == "" ||
                cmbSupplier.SelectedValue == null ||
                !decimal.TryParse(txtQty.Text, out qty) || qty < 0 ||
                !decimal.TryParse(txtMin.Text, out min) || min < 0)
            {
                MessageBox.Show("Enter a name, supplier, unit and valid stock numbers.");
                return;
            }

            string query = update
                ? "UPDATE Ingredients SET SupplierID=@supplier, IngredientName=@name, Unit=@unit, " +
                  "AvailableQuantity=@qty, MinimumStockLevel=@min, LastUpdated=GETDATE() " +
                  "WHERE IngredientID=@id"
                : "INSERT INTO Ingredients (SupplierID, IngredientName, Unit, AvailableQuantity, " +
                  "MinimumStockLevel, LastUpdated) VALUES (@supplier, @name, @unit, @qty, @min, GETDATE())";

            Run(query, update ? "Ingredient updated." : "Ingredient added.");
        }

        void Delete_Click(object sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Click an ingredient in the table first.");
                return;
            }
            if (MessageBox.Show("Delete " + txtName.Text + "?", "Confirm",
                    MessageBoxButtons.YesNo) == DialogResult.Yes)
                Run("DELETE FROM Ingredients WHERE IngredientID=@id", "Ingredient deleted.");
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
                    cmd.Parameters.AddWithValue("@supplier", cmbSupplier.SelectedValue ?? 0);
                    cmd.Parameters.AddWithValue("@unit", txtUnit.Text.Trim());
                    decimal q, m;
                    decimal.TryParse(txtQty.Text, out q);
                    decimal.TryParse(txtMin.Text, out m);
                    cmd.Parameters.AddWithValue("@qty", q);
                    cmd.Parameters.AddWithValue("@min", m);
                    con.Open();
                    cmd.ExecuteNonQuery();
                }
                MessageBox.Show(message);
                ClearFields();
                LoadItems();
            }
            catch (SqlException ex)
            {
                if (query.StartsWith("DELETE") && ex.Number == 547)
                    MessageBox.Show("This ingredient is linked to other records and cannot be deleted.");
                else
                    MessageBox.Show("Database error: " + ex.Message);
            }
        }

        void ClearFields()
        {
            selectedId = 0;
            txtName.Clear();
            txtUnit.Clear();
            txtQty.Clear();
            txtMin.Clear();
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