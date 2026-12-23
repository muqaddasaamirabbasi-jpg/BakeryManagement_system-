using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace BakeryManagementSystem
{
    public partial class ProductsForm : Form
    {
        string connect = @"Server=.\SQLEXPRESS;Database=SweetBiteBakeryDB;Integrated Security=True";
        Color brown = Color.FromArgb(75, 30, 8);
        Color orange = Color.FromArgb(200, 105, 25);
        Color cream = Color.FromArgb(253, 236, 218);

        TextBox txtSearch, txtName, txtDesc, txtPrice, txtQty, txtMin;
        ComboBox cmbCategory, cmbStatus;
        PictureBox picPhoto;
        DataGridView grid;
        int selectedId = 0;       // 0 means no product is selected
        string photoPath = "";

        public ProductsForm()
        {
            InitializeComponent();
            Text = "SweetBite - Products";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1200, 650);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = cream;
            Font = new Font("Georgia", 14, GraphicsUnit.Pixel);

            // Heading and search
            AddLabel("Products", 20, 15).Font = new Font("Georgia", 30, GraphicsUnit.Pixel);
            AddLabel("Search by name", 440, 30);
            txtSearch = AddBox(570, 27, 250);
            txtSearch.TextChanged += (s, e) => LoadProducts();

            // Table of products
            grid = new DataGridView();
            grid.SetBounds(20, 70, 800, 560);
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.RowHeadersVisible = false;
            grid.BackgroundColor = Color.White;
            grid.DefaultCellStyle.SelectionBackColor = orange;
            grid.CellClick += Grid_CellClick;
            Controls.Add(grid);

            // Input fields
            AddLabel("Name", 840, 20);
            txtName = AddBox(960, 17, 220);
            AddLabel("Category", 840, 60);
            cmbCategory = AddCombo(960, 57);
            AddLabel("Description", 840, 100);
            txtDesc = AddBox(960, 97, 220);
            AddLabel("Price", 840, 140);
            txtPrice = AddBox(960, 137, 220);
            AddLabel("Quantity", 840, 180);
            txtQty = AddBox(960, 177, 220);
            AddLabel("Min. Stock", 840, 220);
            txtMin = AddBox(960, 217, 220);
            AddLabel("Status", 840, 260);
            cmbStatus = AddCombo(960, 257);
            cmbStatus.Items.AddRange(new object[] { "Active", "Inactive" });
            cmbStatus.SelectedIndex = 0;

            // Photo
            picPhoto = new PictureBox();
            picPhoto.SetBounds(960, 300, 220, 150);
            picPhoto.SizeMode = PictureBoxSizeMode.Zoom;
            picPhoto.BackColor = Color.White;
            Controls.Add(picPhoto);
            AddButton("Choose Photo", 840, 300, 115, orange).Click += ChoosePhoto;

            // Buttons
            AddButton("Add", 840, 475, 165, brown).Click += (s, e) => SaveProduct(false);
            AddButton("Update", 1015, 475, 165, brown).Click += (s, e) => SaveProduct(true);
            AddButton("Delete", 840, 525, 165, Color.Firebrick).Click += Delete_Click;
            AddButton("Clear", 1015, 525, 165, orange).Click += (s, e) => ClearFields();

            Load += (s, e) =>
            {
                cmbCategory.DataSource = GetData("SELECT CategoryID, CategoryName FROM Categories");
                cmbCategory.DisplayMember = "CategoryName";
                cmbCategory.ValueMember = "CategoryID";
                LoadProducts();
            };
        }

        // VIEW and SEARCH
        void LoadProducts()
        {
            string query = "SELECT p.ProductID, p.ProductName, c.CategoryName, p.Price, " +
                "p.AvailableQuantity, p.MinimumStockLevel, p.ProductStatus, " +
                "p.CategoryID, p.Description, p.ProductPhoto " +
                "FROM Products p JOIN Categories c ON p.CategoryID=c.CategoryID " +
                "WHERE p.ProductName LIKE @search";

            grid.DataSource = GetData(query, new SqlParameter("@search", "%" + txtSearch.Text + "%"));
            grid.Columns["CategoryID"].Visible = false;
            grid.Columns["Description"].Visible = false;
            grid.Columns["ProductPhoto"].Visible = false;
            grid.ClearSelection();
        }

        // Clicking a row fills the fields
        void Grid_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            DataGridViewRow row = grid.Rows[e.RowIndex];
            selectedId = Convert.ToInt32(row.Cells["ProductID"].Value);
            txtName.Text = row.Cells["ProductName"].Value.ToString();
            cmbCategory.SelectedValue = row.Cells["CategoryID"].Value;
            txtDesc.Text = row.Cells["Description"].Value.ToString();
            txtPrice.Text = row.Cells["Price"].Value.ToString();
            txtQty.Text = row.Cells["AvailableQuantity"].Value.ToString();
            txtMin.Text = row.Cells["MinimumStockLevel"].Value.ToString();
            cmbStatus.Text = row.Cells["ProductStatus"].Value.ToString();
            ShowPhoto(row.Cells["ProductPhoto"].Value.ToString());
        }

        // ADD and UPDATE
        void SaveProduct(bool update)
        {
            decimal price;
            int qty, min;

            if (update && selectedId == 0)
            {
                MessageBox.Show("Click a product in the table first.");
                return;
            }
            if (txtName.Text.Trim() == "" || cmbCategory.SelectedValue == null ||
                !decimal.TryParse(txtPrice.Text, out price) || price < 0 ||
                !int.TryParse(txtQty.Text, out qty) || qty < 0 ||
                !int.TryParse(txtMin.Text, out min) || min < 0)
            {
                MessageBox.Show("Enter a name, category, price and whole numbers for stock.");
                return;
            }

            string query = update
                ? "UPDATE Products SET CategoryID=@cat, ProductName=@name, Description=@desc, " +
                  "ProductPhoto=@photo, Price=@price, AvailableQuantity=@qty, " +
                  "MinimumStockLevel=@min, ProductStatus=@status WHERE ProductID=@id"
                : "INSERT INTO Products (CategoryID, ProductName, Description, ProductPhoto, " +
                  "Price, AvailableQuantity, MinimumStockLevel, ProductStatus) " +
                  "VALUES (@cat, @name, @desc, @photo, @price, @qty, @min, @status)";

            bool ok = Run(query,
                new SqlParameter("@cat", cmbCategory.SelectedValue),
                new SqlParameter("@name", txtName.Text.Trim()),
                new SqlParameter("@desc", txtDesc.Text),
                new SqlParameter("@photo", photoPath),
                new SqlParameter("@price", price),
                new SqlParameter("@qty", qty),
                new SqlParameter("@min", min),
                new SqlParameter("@status", cmbStatus.Text),
                new SqlParameter("@id", selectedId));

            if (ok) Finish(update ? "Product updated." : "Product added.");
        }

        // DELETE
        void Delete_Click(object sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Click a product in the table first.");
                return;
            }
            if (MessageBox.Show("Delete " + txtName.Text + "?", "Confirm",
                    MessageBoxButtons.YesNo) != DialogResult.Yes) return;

            if (Run("DELETE FROM Products WHERE ProductID=@id", new SqlParameter("@id", selectedId)))
                Finish("Product deleted.");
        }

        // PHOTO: copy it into a Photos folder and save its path
        void ChoosePhoto(object sender, EventArgs e)
        {
            OpenFileDialog open = new OpenFileDialog();
            open.Filter = "Pictures|*.jpg;*.jpeg;*.png";
            open.RestoreDirectory = true;
            if (open.ShowDialog() != DialogResult.OK) return;

            Directory.CreateDirectory("Photos");
            string path = Path.Combine("Photos",
                Guid.NewGuid().ToString("N") + Path.GetExtension(open.FileName));
            File.Copy(open.FileName, path);
            ShowPhoto(path);
        }

        void ShowPhoto(string path)
        {
            photoPath = path;
            picPhoto.Image = null;
            if (!File.Exists(path)) return;
            using (Image img = Image.FromFile(path)) picPhoto.Image = new Bitmap(img);
        }

        void Finish(string message)
        {
            MessageBox.Show(message);
            ClearFields();
            LoadProducts();
        }

        void ClearFields()
        {
            selectedId = 0;
            txtName.Clear();
            txtDesc.Clear();
            txtPrice.Clear();
            txtQty.Clear();
            txtMin.Clear();
            cmbStatus.SelectedIndex = 0;
            ShowPhoto("");
            grid.ClearSelection();
        }

        // Database helpers
        DataTable GetData(string query, params SqlParameter[] values)
        {
            DataTable table = new DataTable();
            using (SqlDataAdapter adapter = new SqlDataAdapter(query, connect))
            {
                adapter.SelectCommand.Parameters.AddRange(values);
                adapter.Fill(table);
            }
            return table;
        }

        bool Run(string query, params SqlParameter[] values)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(connect))
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddRange(values);
                    con.Open();
                    cmd.ExecuteNonQuery();
                    return true;
                }
            }
            catch (SqlException ex)
            {
                if (query.StartsWith("DELETE") && ex.Number == 547)
                    MessageBox.Show("This product is used in an order. Set its status to Inactive instead.");
                else
                    MessageBox.Show("Database error: " + ex.Message);
                return false;
            }
        }

        // Design helpers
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

        ComboBox AddCombo(int x, int y)
        {
            ComboBox c = new ComboBox
            {
                Location = new Point(x, y),
                Width = 220,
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
            b.SetBounds(x, y, width, 40);
            Controls.Add(b);
            return b;
        }
    }
}