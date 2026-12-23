using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace BakeryManagementSystem
{
    public partial class LoginForm : Form
    {
        // Theme colours
        Color brown = Color.FromArgb(75, 30, 8);
        Color cream = Color.FromArgb(253, 232, 208);
        Color card = Color.FromArgb(255, 242, 226);

        TextBox txtUser, txtPass;

        // Role of the person who is logged in (Admin or Staff)
        public static string Role = "";
        public static int UserId = 0;

        public LoginForm()
        {
            InitializeComponent();
            BuildUI();
        }

        void BuildUI()
        {
            Text = "SweetBite - Bakery Management System";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1100, 594);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = cream;

            // 1. Left side picture
            PictureBox pic = new PictureBox();
            pic.SetBounds(0, 0, 619, 594);
            pic.SizeMode = PictureBoxSizeMode.StretchImage;
            pic.Image = Image.FromFile("login_left.png");
            Controls.Add(pic);

            // 2. Right side card
            Panel box = new Panel();
            box.SetBounds(628, 74, 455, 475);
            box.BackColor = card;
            box.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(box);

            // 3. Headings
            AddLabel(box, "Welcome Back!", 36, FontStyle.Bold, 20, 35, 415, 50);
            AddLabel(box, "Login to your SweetBite account", 17, FontStyle.Regular, 20, 90, 415, 28);

            // 4. Username and password
            AddLabel(box, "Username", 16, FontStyle.Bold, 30, 135, 200, 24);
            txtUser = AddTextBox(box, 162);
            AddLabel(box, "Password", 16, FontStyle.Bold, 30, 208, 200, 24);
            txtPass = AddTextBox(box, 235);
            txtPass.UseSystemPasswordChar = true;

            // 5. Show password and forgot password
            CheckBox show = new CheckBox();
            show.Text = "Show Password";
            show.SetBounds(30, 283, 180, 26);
            show.CheckedChanged += (s, e) => txtPass.UseSystemPasswordChar = !show.Checked;
            box.Controls.Add(show);

            LinkLabel forgot = new LinkLabel();
            forgot.Text = "Forgot Password?";
            forgot.LinkColor = brown;
            forgot.AutoSize = true;
            forgot.Location = new Point(300, 287);
            forgot.LinkClicked += (s, e) => MessageBox.Show("Please contact the administrator.");
            box.Controls.Add(forgot);

            // 6. Login button
            Button btn = new Button();
            btn.Text = "Login";
            btn.SetBounds(30, 328, 395, 52);
            btn.BackColor = brown;
            btn.ForeColor = Color.White;
            btn.FlatStyle = FlatStyle.Flat;
            btn.Font = new Font("Georgia", 20, FontStyle.Bold, GraphicsUnit.Pixel);
            btn.Click += Login_Click;
            box.Controls.Add(btn);
            LinkLabel signUp = new LinkLabel();
            signUp.Text = "Customer? Create an account";
            signUp.LinkColor = brown;
            signUp.AutoSize = true;
            signUp.Location = new Point(140, 445);
            signUp.LinkClicked += (s, e) => new RegisterForm().ShowDialog();
            box.Controls.Add(signUp);

            AcceptButton = btn; // Enter key also logs in

            AddLabel(box, "Sweet Moments. Better Together.", 17, FontStyle.Italic, 20, 410, 415, 30);
        }

        void AddLabel(Panel box, string text, int size, FontStyle style, int x, int y, int w, int h)
        {
            Label l = new Label();
            l.Text = text;
            l.ForeColor = brown;
            l.Font = new Font("Georgia", size, style, GraphicsUnit.Pixel);
            l.SetBounds(x, y, w, h);
            if (w > 400) l.TextAlign = ContentAlignment.MiddleCenter;
            box.Controls.Add(l);
        }

        TextBox AddTextBox(Panel box, int y)
        {
            TextBox t = new TextBox();
            t.Font = new Font("Segoe UI", 20, GraphicsUnit.Pixel);
            t.SetBounds(30, y, 395, 34);
            box.Controls.Add(t);
            return t;
        }

        void Login_Click(object sender, EventArgs e)
        {
            // Connection to our SQL Server database
            string connect = @"Server=.\SQLEXPRESS;Database=SweetBiteBakeryDB;Integrated Security=True";

            // Get the role of the active user with this username and password
            string query = "SELECT UserID, Role FROM Users WHERE Username=@user " +
                           "AND PasswordHash=@pass AND AccountStatus='Active'";
            try
            {
                using (SqlConnection con = new SqlConnection(connect))
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@user", txtUser.Text);
                    cmd.Parameters.AddWithValue("@pass", Hash(txtPass.Text));
                    con.Open();

                    string role = null;
                    using (SqlDataReader reader = cmd.ExecuteReader())
                        if (reader.Read())
                        {
                            UserId = Convert.ToInt32(reader["UserID"]);
                            role = reader["Role"].ToString();
                        }

                    if (role != null)
                    {
                        Role = role;
                        DashboardForm dash = new DashboardForm();
                        dash.FormClosed += (s, a) => Close();
                        dash.Show();
                        Hide();
                    }
                    else
                    {
                        // Not admin or staff, so check the customer accounts
                        int id = CustomerDb.Login(txtUser.Text.Trim(), txtPass.Text);
                        if (id > 0)
                        {
                            ShopForm shop = new ShopForm(id);
                            shop.FormClosed += (s, a) => Close();
                            shop.Show();
                            Hide();
                        }
                        else
                        {
                            MessageBox.Show("Wrong username or password.");
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error: " + ex.Message);
            }
        }

        // Scrambles the password the same way SQL Server did
        string Hash(string text)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
                return BitConverter.ToString(bytes).Replace("-", "");
            }
        }
    }
}