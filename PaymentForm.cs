using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BakeryManagementSystem
{
    // DEMO card payment. Card details are only checked on screen:
    // they are never saved, logged or sent anywhere.
    class PaymentForm : Form
    {
        readonly TextBox txtName, txtNumber, txtExpiry, txtCvv;

        public PaymentForm(decimal amount)
        {
            Text = "SweetBite - Online Payment";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(440, 420);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Georgia", 14, GraphicsUnit.Pixel);

            AddLabel("Debit / Credit Card", 30, 20).Font = new Font("Georgia", 26, GraphicsUnit.Pixel);
            AddLabel("Amount to pay: Rs. " + amount, 30, 58);
            AddLabel("Demo only. Do not enter a real card.\nTest number: 4111 1111 1111 1111", 30, 85);

            AddLabel("Name on card", 30, 135);
            txtName = AddBox(30, 156, 380, 40);
            AddLabel("Card number (16 digits)", 30, 195);
            txtNumber = AddBox(30, 216, 380, 19);
            AddLabel("Expiry (MM/YY)", 30, 255);
            txtExpiry = AddBox(30, 276, 180, 5);
            AddLabel("CVV (3 digits)", 230, 255);
            txtCvv = AddBox(230, 276, 180, 3);
            txtCvv.UseSystemPasswordChar = true;

            Button pay = AddButton("Pay Now", 230, 345, Theme.Brown);
            pay.Click += (s, e) =>
            {
                string problem = Check(txtName.Text, txtNumber.Text, txtExpiry.Text, txtCvv.Text, DateTime.Today);
                if (problem != null) MessageBox.Show(problem);
                else DialogResult = DialogResult.OK;
            };
            Button cancel = AddButton("Cancel", 30, 345, Theme.Orange);
            cancel.DialogResult = DialogResult.Cancel;
            AcceptButton = pay;
            CancelButton = cancel;
        }

        // Returns what is wrong, or null when everything is fine
        public static string Check(string name, string number, string expiry, string cvv, DateTime today)
        {
            if (name.Trim().Length < 3 || !name.All(c => char.IsLetter(c) || c == ' ' || c == '.'))
                return "Enter the name written on the card (letters only).";

            string digits = number.Replace(" ", "");
            if (digits.Length != 16 || !digits.All(IsDigit) || !Luhn(digits))
                return "That card number is not valid.";

            int month, year;
            if (expiry.Length != 5 || expiry[2] != '/' ||
                !int.TryParse(expiry.Substring(0, 2), out month) || month < 1 || month > 12 ||
                !int.TryParse(expiry.Substring(3, 2), out year) || year < 0)
                return "Enter the expiry date as MM/YY, for example 08/29.";
            if (new DateTime(2000 + year, month, 1).AddMonths(1) <= today)
                return "This card has expired.";

            if (cvv.Length != 3 || !cvv.All(IsDigit))
                return "CVV is the 3 digit code on the back of the card.";
            return null;
        }

        static bool IsDigit(char c)
        {
            return c >= '0' && c <= '9';
        }

        // Standard check that catches mistyped card numbers
        static bool Luhn(string digits)
        {
            int sum = 0;
            for (int i = 0; i < digits.Length; i++)
            {
                int d = digits[digits.Length - 1 - i] - '0';
                if (i % 2 == 1) d = d * 2 > 9 ? d * 2 - 9 : d * 2;
                sum += d;
            }
            return sum % 10 == 0;
        }

        Label AddLabel(string text, int x, int y)
        {
            Label l = new Label { Text = text, AutoSize = true, ForeColor = Theme.Brown, Location = new Point(x, y) };
            Controls.Add(l);
            return l;
        }

        TextBox AddBox(int x, int y, int width, int maxLength)
        {
            TextBox t = new TextBox { Location = new Point(x, y), Width = width, MaxLength = maxLength };
            Controls.Add(t);
            return t;
        }

        Button AddButton(string text, int x, int y, Color color)
        {
            Button b = new Button { Text = text, BackColor = color, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            b.SetBounds(x, y, 180, 42);
            Controls.Add(b);
            return b;
        }
    }
}
