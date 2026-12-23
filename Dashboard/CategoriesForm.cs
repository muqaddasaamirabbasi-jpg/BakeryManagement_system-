using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace BakeryManagementSystem
{
    public partial class CategoriesForm : Form
    {
        string connect = @"Server=.\SQLEXPRESS;Database=SweetBiteBakeryDB;Integrated Security=True";
        Color brown = Color.FromArgb(75, 30, 8);
        Color orange = Color.FromArgb(200, 105, 25);

        TextBox txtSearch, txtName, txtDesc;
        ComboBox cmbStatus;
        DataGridView grid;
        int selectedId = 0;   // 0 means no customer is selected

        public CategoriesForm()
        {
            InitializeComponent();
            Text = "SweetBite - Categories";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1200, 650);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(253, 236, 218);
            Font = new Font("Georgia", 14, GraphicsUnit.Pixel);

            AddLabel("Categories", 20, 15).Font = new Font("Georgia", 30, GraphicsUnit.Pixel);
            AddLabel("Search by name", 440, 30);
            txtSearch = AddBox(570, 27, 240);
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
            AddLabel("Description", 840, 120);
            txtDesc = AddBox(940, 117, 240);
            AddLabel("Status", 840, 160);
            cmbStatus = new ComboBox
            {
                Location = new Point(940, 157),
                Width = 240,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbStatus.Items.AddRange(new object[] { "Active", "Inactive" });
            cmbStatus.SelectedIndex = 0;
            Controls.Add(cmbStatus);

            AddButton("Add", 840, 260, 165, brown).Click += (s, e) => Save(false);
            AddButton("Update", 1015, 260, 165, brown).Click += (s, e) => Save(true);
            AddButton("Delete", 840, 310, 165, Color.Firebrick).Click += Delete_Click;
            AddButton("Clear", 1015, 310, 165, orange).Click += (s, e) => ClearFields();

            Load += (s, e) => LoadItems();
        }

        void LoadItems()
        {
            DataTable table = new DataTable();
            using (SqlDataAdapter adapter = new SqlDataAdapter(
                "SELECT CategoryID, CategoryName, Description, CategoryStatus " +
                "FROM Categories WHERE CategoryName LIKE @search", connect))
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
            selectedId = Convert.ToInt32(row.Cells["CategoryID"].Value);
            txtName.Text = row.Cells["CategoryName"].Value.ToString();
            txtDesc.Text = row.Cells["Description"].Value.ToString();
            cmbStatus.Text = row.Cells["CategoryStatus"].Value.ToString();
        }

        void Save(bool update)
        {
            if (update && selectedId == 0)
            {
                MessageBox.Show("Click a category in the table first.");
                return;
            }
            if (txtName.Text.Trim() == "")
            {
                MessageBox.Show("Name is required.");
                return;
            }

            string query = update
                ? "UPDATE Categories SET CategoryName=@name, Description=@desc, " +
                  "CategoryStatus=@status WHERE CategoryID=@id"
                : "INSERT INTO Categories (CategoryName, Description, CategoryStatus) " +
                  "VALUES (@name, @desc, @status)";

            Run(query, update ? "Category updated." : "Category added.");
        }

        void Delete_Click(object sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Click a category in the table first.");
                return;
            }
            if (MessageBox.Show("Delete " + txtName.Text + "?", "Confirm",
                    MessageBoxButtons.YesNo) == DialogResult.Yes)
                Run("DELETE FROM Categories WHERE CategoryID=@id", "Category deleted.");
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
                    cmd.Parameters.AddWithValue("@desc", txtDesc.Text.Trim());
                    cmd.Parameters.AddWithValue("@status", cmbStatus.Text);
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
                    MessageBox.Show("This category has products, so it cannot be deleted.");
                else
                    MessageBox.Show("Database error: " + ex.Message);
            }
        }

        void ClearFields()
        {
            selectedId = 0;
            txtName.Clear();
            txtDesc.Clear();
            cmbStatus.SelectedIndex = 0;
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