using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace BakeryManagementSystem
{
    // Colours and pictures shared by every screen
    static class Theme
    {
        public static readonly Color Brown = Color.FromArgb(75, 30, 8);
        public static readonly Color Orange = Color.FromArgb(200, 105, 25);
        public static readonly Color Cream = Color.FromArgb(255, 248, 240);
        public static readonly Color Peach = Color.FromArgb(245, 205, 160);

        static readonly Dictionary<Size, Bitmap> backgrounds = new Dictionary<Size, Bitmap>();

        // Uses background.jpg (next to the .exe) if you add one, otherwise draws a bakery pattern
        public static Image Background(Size size)
        {
            Bitmap picture;
            if (backgrounds.TryGetValue(size, out picture)) return picture;

            picture = new Bitmap(size.Width, size.Height);
            using (Graphics g = Graphics.FromImage(picture))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                string file = Path.Combine(Application.StartupPath, "background.jpg");
                Rectangle all = new Rectangle(Point.Empty, size);

                if (File.Exists(file))
                {
                    using (Image photo = Image.FromFile(file)) g.DrawImage(photo, all);
                    // Light layer on top so the text stays easy to read
                    using (Brush veil = new SolidBrush(Color.FromArgb(175, Cream))) g.FillRectangle(veil, all);
                }
                else
                {
                    using (var fill = new LinearGradientBrush(all, Cream, Color.FromArgb(250, 220, 190), 60f))
                        g.FillRectangle(fill, all);

                    for (int row = 0; row * 120 < size.Height; row++)
                        for (int col = 0; col * 150 < size.Width; col++)
                        {
                            int x = col * 150 + (row % 2) * 75 + 20;
                            int y = row * 120 + 30;
                            if ((row + col) % 2 == 0) Cupcake(g, x, y, 44, 45);
                            else Donut(g, x, y, 40, 45);
                        }
                }
            }
            backgrounds[size] = picture;
            return picture;
        }

        public static void Cupcake(Graphics g, int x, int y, int s, int alpha)
        {
            using (Brush cup = new SolidBrush(Color.FromArgb(alpha, 150, 75, 30)))
            using (Brush icing = new SolidBrush(Color.FromArgb(alpha, 225, 105, 130)))
            using (Brush cherry = new SolidBrush(Color.FromArgb(alpha, 180, 30, 40)))
            {
                g.FillPolygon(cup, new[]
                {
                    new Point(x + s / 8, y + s / 2), new Point(x + s * 7 / 8, y + s / 2),
                    new Point(x + s * 3 / 4, y + s), new Point(x + s / 4, y + s)
                });
                g.FillEllipse(icing, x, y + s / 4, s, s / 3);
                g.FillEllipse(icing, x + s / 6, y + s / 10, s * 2 / 3, s / 3);
                g.FillEllipse(cherry, x + s * 2 / 5, y, s / 5, s / 5);
            }
        }

        static void Donut(Graphics g, int x, int y, int s, int alpha)
        {
            using (Pen ring = new Pen(Color.FromArgb(alpha, 190, 110, 40), s / 3f))
                g.DrawEllipse(ring, x, y, s, s);
        }

        // Styles a screen and every control on it
        public static void Apply(Form form)
        {
            // Login already has its own large picture
            if (!(form is LoginForm))
            {
                form.BackgroundImage = Background(form.ClientSize);
                form.BackgroundImageLayout = ImageLayout.Stretch;
                foreach (Control c in form.Controls)
                    if (c is Label) c.BackColor = Color.Transparent;
            }
            Style(form);
        }

        public static void Style(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is DataGridView grid)
                {
                    grid.EnableHeadersVisualStyles = false;
                    grid.BorderStyle = BorderStyle.None;
                    grid.BackgroundColor = Cream;
                    grid.GridColor = Color.FromArgb(235, 210, 185);
                    grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
                    grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
                    grid.ColumnHeadersHeight = 36;
                    grid.ColumnHeadersDefaultCellStyle.BackColor = Brown;
                    grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                    grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Brown;
                    grid.DefaultCellStyle.BackColor = Cream;
                    grid.DefaultCellStyle.ForeColor = Brown;
                    grid.DefaultCellStyle.SelectionBackColor = Peach;
                    grid.DefaultCellStyle.SelectionForeColor = Brown;
                    grid.RowTemplate.Height = 30;
                    foreach (DataGridViewRow row in grid.Rows) row.Height = 30;
                }
                else if (c is Button button)
                {
                    button.FlatStyle = FlatStyle.Flat;
                    button.FlatAppearance.BorderSize = 0;
                    button.Cursor = Cursors.Hand;
                }
                Style(c);
            }
        }
    }
}
