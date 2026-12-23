using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace BakeryManagementSystem
{
    public partial class UsersForm : Form
    {
        string connect = @"Server=.\SQLEXPRESS;Database=SweetBiteBakeryDB;Integrated Security=True";
        Color brown = Color.FromArgb(75, 30, 8);

        DataGridView grid;
        TextBox txtName, txtUser, txtPass;
        ComboBox cmbRole, cmbStatus;
        int selectedId = 0;   // 0 means no user is selected

        public UsersForm()
        {
            InitializeComponent();
            Text = "SweetBite - Users";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1200, 650);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(253, 236, 218);
            Font = new Font("Georgia", 14, GraphicsUnit.Pixel);

            AddLabel("Users", 20, 15).Font = new Font("Georgia", 30, GraphicsUnit.Pixel);

            grid = new DataGridView
            {
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            grid.SetBounds(20, 70, 780, 560);
            grid.CellClick += Grid_CellClick;
            Controls.Add(grid);

            AddLabel("Full Name", 820, 80);
            txtName = AddBox(930, 77);
            AddLabel("Username", 820, 120);
            txtUser = AddBox(930, 117);
            AddLabel("Password", 820, 160);
            txtPass = AddBox(930, 157);
            txtPass.UseSystemPasswordChar = true;
            AddLabel("Role", 820, 200);
            cmbRole = AddCombo(930, 197, "Admin", "Staff");
            AddLabel("Status", 820, 240);
            cmbStatus = AddCombo(930, 237, "Active", "Inactive");

            AddButton("Add", 820, 300).Click += (s, e) => Save(false);
            AddButton("Update", 1000, 300).Click += (s, e) => Save(true);
            AddButton("Clear", 820, 350).Click += (s, e) => ClearFields();
            AddLabel("Leave password empty to keep it.", 820, 405);

            Load += (s, e) => LoadUsers();
        }

        // The password hash is never shown on screen
        void LoadUsers()
        {
            DataTable table = new DataTable();
            using (SqlDataAdapter adapter = new SqlDataAdapter(
                "SELECT UserID, FullName, Username, Role, AccountStatus FROM Users", connect))
                adapter.Fill(table);
            grid.DataSource = table;
        }

        void Grid_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            DataGridViewRow row = grid.Rows[e.RowIndex];
            selectedId = Convert.ToInt32(row.Cells["UserID"].Value);
            txtName.Text = row.Cells["FullName"].Value.ToString();
            txtUser.Text = row.Cells["Username"].Value.ToString();
            cmbRole.Text = row.Cells["Role"].Value.ToString();
            cmbStatus.Text = row.Cells["AccountStatus"].Value.ToString();
            txtPass.Clear();
        }

        void Save(bool update)
        {
            if (update && selectedId == 0)
            {
                MessageBox.Show("Click a user in the table first.");
                return;
            }
            if (txtName.Text.Trim() == "" || txtUser.Text.Trim() == "" ||
                (!update && txtPass.Text == ""))
            {
                MessageBox.Show("Enter the full name, username and password.");
                return;
            }

            if (update && selectedId == LoginForm.UserId &&
                (cmbRole.Text != "Admin" || cmbStatus.Text != "Active"))
            {
                MessageBox.Show("You cannot remove your own Admin access.");
                return;
            }

            string query = update
                ? "UPDATE Users SET FullName=@name, Username=@user, Role=@role, AccountStatus=@status, " +
                  "PasswordHash=ISNULL(@pass, PasswordHash) WHERE UserID=@id"
                : "INSERT INTO Users (FullName, Username, PasswordHash, Role, AccountStatus) " +
                  "VALUES (@name, @user, @pass, @role, @status)";
            try
            {
                using (SqlConnection con = new SqlConnection(connect))
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@id", selectedId);
                    cmd.Parameters.AddWithValue("@name", txtName.Text.Trim());
                    cmd.Parameters.AddWithValue("@user", txtUser.Text.Trim());
                    cmd.Parameters.Add("@pass", SqlDbType.NVarChar, 64).Value =
                        txtPass.Text == "" ? (object)DBNull.Value : Hash(txtPass.Text);
                    cmd.Parameters.AddWithValue("@role", cmbRole.Text);
                    cmd.Parameters.AddWithValue("@status", cmbStatus.Text);
                    con.Open();
                    cmd.ExecuteNonQuery();
                }
                MessageBox.Show(update ? "User updated." : "User added.");
                ClearFields();
                LoadUsers();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error: " + ex.Message);
            }
        }

        // Same hashing as the login screen
        string Hash(string text)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
                return BitConverter.ToString(bytes).Replace("-", "");
            }
        }

        void ClearFields()
        {
            selectedId = 0;
            txtName.Clear();
            txtUser.Clear();
            txtPass.Clear();
            grid.ClearSelection();
        }

        Label AddLabel(string text, int x, int y)
        {
            Label l = new Label { Text = text, AutoSize = true, ForeColor = brown, Location = new Point(x, y) };
            Controls.Add(l);
            return l;
        }

        TextBox AddBox(int x, int y)
        {
            TextBox t = new TextBox { Location = new Point(x, y), Width = 250 };
            Controls.Add(t);
            return t;
        }

        ComboBox AddCombo(int x, int y, string first, string second)
        {
            ComboBox c = new ComboBox
            {
                Location = new Point(x, y),
                Width = 250,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            c.Items.AddRange(new object[] { first, second });
            c.SelectedIndex = 0;
            Controls.Add(c);
            return c;
        }

        Button AddButton(string text, int x, int y)
        {
            Button b = new Button
            {
                Text = text,
                BackColor = brown,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            b.SetBounds(x, y, 170, 40);
            Controls.Add(b);
            return b;
        }
    }
}