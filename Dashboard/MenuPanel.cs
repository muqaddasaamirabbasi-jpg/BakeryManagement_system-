using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace BakeryManagementSystem
{
    // Picture menu: category buttons on top, one card for every product
    class MenuPanel : Panel
    {
        public const string Query =
            "SELECT p.ProductID, p.ProductName, c.CategoryName, p.Description, p.Price, " +
            "p.AvailableQuantity, p.ProductPhoto FROM Products p " +
            "JOIN Categories c ON p.CategoryID=c.CategoryID " +
            "WHERE p.ProductStatus='Active' ORDER BY c.CategoryName, p.ProductName";

        // ProductID -> quantity chosen by the customer
        public readonly Dictionary<int, int> Cart = new Dictionary<int, int>();
        public event Action CartChanged;

        readonly bool canOrder;
        readonly FlowLayoutPanel tabs = new FlowLayoutPanel();
        readonly FlowLayoutPanel cards = new FlowLayoutPanel();
        DataTable products;
        string category = "All";

        public MenuPanel(bool canOrder, int width, int height)
        {
            this.canOrder = canOrder;
            Size = new Size(width, height);
            BackColor = Color.Transparent;

            tabs.SetBounds(0, 0, width, 48);
            tabs.WrapContents = false;
            tabs.AutoScroll = true;
            cards.SetBounds(0, 52, width, height - 52);
            cards.AutoScroll = true;
            cards.BackColor = Color.FromArgb(253, 236, 218);
            Controls.Add(tabs);
            Controls.Add(cards);
        }

        public void LoadProducts(DataTable table)
        {
            products = table;
            Cart.Clear();

            tabs.Controls.Clear();
            var names = new List<string> { "All" };
            foreach (DataRow row in products.Rows)
            {
                string name = row["CategoryName"].ToString();
                if (!names.Contains(name)) names.Add(name);
            }
            foreach (string name in names)
            {
                string chosen = name;
                Button b = new Button
                {
                    Text = name,
                    AutoSize = true,
                    MinimumSize = new Size(90, 34),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Georgia", 14, GraphicsUnit.Pixel),
                    Cursor = Cursors.Hand
                };
                b.FlatAppearance.BorderSize = 0;
                b.Click += (s, e) => { category = chosen; ShowCards(); };
                tabs.Controls.Add(b);
            }
            category = "All";
            ShowCards();
        }

        void ShowCards()
        {
            foreach (Control tab in tabs.Controls)
            {
                tab.BackColor = tab.Text == category ? Theme.Brown : Theme.Peach;
                tab.ForeColor = tab.Text == category ? Color.White : Theme.Brown;
            }

            cards.SuspendLayout();
            while (cards.Controls.Count > 0) cards.Controls[0].Dispose();
            foreach (DataRow row in products.Rows)
                if (category == "All" || row["CategoryName"].ToString() == category)
                    cards.Controls.Add(Card(row));
            cards.ResumeLayout();
        }

        Panel Card(DataRow row)
        {
            int id = Convert.ToInt32(row["ProductID"]);
            int stock = Convert.ToInt32(row["AvailableQuantity"]);
            Panel card = new Panel { Size = new Size(220, 285), BackColor = Color.White, Margin = new Padding(8) };

            PictureBox photo = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom, BackColor = Theme.Cream };
            photo.SetBounds(8, 8, 204, 130);
            photo.Image = ProductArt.For(row["ProductName"].ToString(),
                row["CategoryName"].ToString(), row["ProductPhoto"].ToString());
            photo.Disposed += (s, e) => { if (photo.Image != null) photo.Image.Dispose(); };
            card.Controls.Add(photo);

            card.Controls.Add(MakeLabel(row["ProductName"].ToString(), 16, FontStyle.Bold, Theme.Brown, 144, 22));
            card.Controls.Add(MakeLabel(row["Description"].ToString(), 12, FontStyle.Regular, Color.DimGray, 168, 36));
            card.Controls.Add(MakeLabel("Rs. " + row["Price"], 16, FontStyle.Bold, Theme.Orange, 208, 22));
            card.Controls.Add(MakeLabel(stock > 0 ? "Available: " + stock : "Sold out", 12, FontStyle.Regular,
                stock > 0 ? Color.Green : Color.Firebrick, 232, 18));

            if (canOrder && stock > 0)
            {
                card.Controls.Add(MakeLabel("Quantity", 13, FontStyle.Regular, Theme.Brown, 256, 20));
                NumericUpDown qty = new NumericUpDown { Minimum = 0, Maximum = stock, Location = new Point(130, 252), Width = 80 };
                int chosen;
                if (Cart.TryGetValue(id, out chosen)) qty.Value = chosen;
                qty.ValueChanged += (s, e) =>
                {
                    if (qty.Value > 0) Cart[id] = (int)qty.Value;
                    else Cart.Remove(id);
                    CartChanged?.Invoke();
                };
                card.Controls.Add(qty);
                qty.BringToFront();
            }
            // Admin and Staff can pick their own picture for this item
            if (!canOrder)
            {
                Button add = new Button
                {
                    Text = "Choose Picture",
                    BackColor = Theme.Orange,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    Font = new Font("Georgia", 13, GraphicsUnit.Pixel)
                };
                add.FlatAppearance.BorderSize = 0;
                add.SetBounds(8, 252, 204, 28);
                add.Click += (s, e) => ChoosePicture(row, photo);
                card.Controls.Add(add);
            }
            return card;
        }

        // Copies the chosen file into the Photos folder and saves it for this product
        void ChoosePicture(DataRow row, PictureBox photo)
        {
            using (OpenFileDialog open = new OpenFileDialog())
            {
                open.Title = "Picture for " + row["ProductName"];
                open.Filter = "Pictures|*.jpg;*.jpeg;*.png";
                open.RestoreDirectory = true;
                if (open.ShowDialog() != DialogResult.OK) return;

                try
                {
                    // Check that the file really is a picture before saving it
                    using (Image test = Image.FromFile(open.FileName)) { }

                    Directory.CreateDirectory("Photos");
                    string path = Path.Combine("Photos",
                        Guid.NewGuid().ToString("N") + Path.GetExtension(open.FileName));
                    File.Copy(open.FileName, path);

                    CustomerDb.GetData("UPDATE Products SET ProductPhoto=@photo WHERE ProductID=@id",
                        new SqlParameter("@photo", path),
                        new SqlParameter("@id", row["ProductID"]));
                    row["ProductPhoto"] = path;

                    Image old = photo.Image;
                    photo.Image = ProductArt.For(row["ProductName"].ToString(),
                        row["CategoryName"].ToString(), path);
                    if (old != null) old.Dispose();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Could not use that picture: " + ex.Message);
                }
            }
        }

        public decimal Total()
        {
            decimal total = 0;
            foreach (DataRow row in products.Rows)
            {
                int qty;
                if (Cart.TryGetValue(Convert.ToInt32(row["ProductID"]), out qty))
                    total += qty * Convert.ToDecimal(row["Price"]);
            }
            return total;
        }

        public string NameOf(int id)
        {
            foreach (DataRow row in products.Rows)
                if (Convert.ToInt32(row["ProductID"]) == id) return row["ProductName"].ToString();
            return "Product";
        }

        static Label MakeLabel(string text, int size, FontStyle style, Color color, int y, int height)
        {
            Label l = new Label
            {
                Text = text,
                ForeColor = color,
                AutoEllipsis = true,
                Font = new Font("Georgia", size, style, GraphicsUnit.Pixel)
            };
            l.SetBounds(8, y, 204, height);
            return l;
        }
    }

    // Menu window for Admin and Staff (view only)
    class MenuForm : Form
    {
        public MenuForm()
        {
            Text = "SweetBite - Our Menu";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1200, 650);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            Controls.Add(new Label
            {
                Text = "Our Menu",
                AutoSize = true,
                ForeColor = Theme.Brown,
                Font = new Font("Georgia", 32, GraphicsUnit.Pixel),
                Location = new Point(20, 12)
            });

            MenuPanel menu = new MenuPanel(false, 1160, 570) { Location = new Point(20, 65) };
            Controls.Add(menu);
            Load += (s, e) => menu.LoadProducts(CustomerDb.GetData(MenuPanel.Query));
        }
    }
}
