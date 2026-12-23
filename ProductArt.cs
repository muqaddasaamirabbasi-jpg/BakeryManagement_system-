using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace BakeryManagementSystem
{
    // Picks the picture for a product from its name
    static class ProductArt
    {
        // 1. Photo chosen on the Products screen
        // 2. Pictures\<product name>.jpg / .jpeg / .png
        // 3. The bakery photo for that type of item
        // 4. A drawing that matches the name
        public static Image For(string name, string category, string chosenPhoto)
        {
            string file = Find(name, chosenPhoto) ?? TypePhoto(name, category);
            if (file != null)
                using (Image img = Image.FromFile(file)) return new Bitmap(img);
            return Draw(name, category);
        }

        static string Find(string name, string chosenPhoto)
        {
            if (chosenPhoto != "")
            {
                string full = Path.Combine(Application.StartupPath, chosenPhoto);
                if (File.Exists(full)) return full;
            }
            string safe = string.Join("", name.Trim().Split(Path.GetInvalidFileNameChars()));
            foreach (string type in new[] { ".jpg", ".jpeg", ".png" })
            {
                string full = Path.Combine(Application.StartupPath, "Pictures", safe + type);
                if (File.Exists(full)) return full;
            }
            return null;
        }

        // Gives each menu item the photo that suits its name
        static string TypePhoto(string name, string category)
        {
            string n = name.ToLower();
            string kind = Kind(n) ?? Kind(category.ToLower());
            bool chocolate = Has(n, "chocolate", "choco", "cocoa", "fudge");
            string photo = null;

            if (kind == "bread" || kind == "brownie" || kind == "donut" || kind == "cookie" || kind == "pastry")
                photo = kind;
            else if (kind == "cupcake" || kind == "muffin")
                photo = chocolate ? "chocolate-cupcake" : "cupcake";
            else if (kind == "cake" && !Has(n, "red velvet"))
                photo = chocolate || Has(n, "black forest") ? "chocolate-cake"
                    : Has(n, "strawberry", "berry") ? "strawberry-cake" : "cake";

            if (photo == null) return null;   // no suitable photo: use the drawing
            string full = Path.Combine(Application.StartupPath, "Pictures", "type-" + photo + ".jpg");
            return File.Exists(full) ? full : null;
        }

        static bool Has(string text, params string[] words)
        {
            foreach (string word in words)
                if (text.Contains(word)) return true;
            return false;
        }

        // Colour of the flavour named in the product
        static Color Flavour(string n)
        {
            if (Has(n, "red velvet")) return Color.FromArgb(160, 30, 45);
            if (Has(n, "black forest", "chocolate", "choco", "cocoa", "fudge", "brownie")) return Color.FromArgb(105, 55, 30);
            if (Has(n, "strawberry", "raspberry", "cherry")) return Color.FromArgb(232, 100, 125);
            if (Has(n, "blueberry")) return Color.FromArgb(105, 90, 170);
            if (Has(n, "pineapple", "lemon", "mango", "banana")) return Color.FromArgb(245, 200, 60);
            if (Has(n, "pistachio", "mint")) return Color.FromArgb(150, 185, 105);
            if (Has(n, "caramel", "coffee", "butterscotch")) return Color.FromArgb(190, 125, 60);
            return Color.FromArgb(250, 228, 170);   // vanilla and others
        }

        static Image Draw(string name, string category)
        {
            string n = name.ToLower();
            // The name decides first; the category is used only if the name says nothing
            string kind = Kind(n) ?? Kind(category.ToLower()) ?? "other";

            Bitmap picture = new Bitmap(204, 130);
            using (Graphics g = Graphics.FromImage(picture))
            using (Brush flavour = new SolidBrush(Flavour(n)))
            using (Brush dough = new SolidBrush(Color.FromArgb(214, 150, 75)))
            using (Brush crust = new SolidBrush(Color.FromArgb(165, 100, 45)))
            using (Brush white = new SolidBrush(Color.FromArgb(255, 250, 240)))
            using (Brush red = new SolidBrush(Color.FromArgb(185, 30, 45)))
            using (Brush chip = new SolidBrush(Color.FromArgb(75, 35, 15)))
            using (Brush plate = new SolidBrush(Color.FromArgb(225, 215, 205)))
            using (Pen line = new Pen(Color.FromArgb(145, 85, 35), 4))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillEllipse(plate, 22, 100, 160, 22);

                if (kind == "cupcake" || kind == "muffin")
                {
                    g.FillPolygon(kind == "muffin" ? dough : crust, new[]
                        { new Point(67, 72), new Point(137, 72), new Point(125, 113), new Point(79, 113) });
                    for (int x = 80; x <= 124; x += 11) g.DrawLine(line, x, 76, 102 + (x - 102) * 3 / 4, 111);
                    if (kind == "muffin")
                    {
                        g.FillEllipse(Has(n, "chocolate", "choco") ? flavour : crust, 55, 35, 94, 52);
                        for (int i = 0; i < 6; i++) g.FillEllipse(Has(n, "blueberry") ? flavour : chip, 68 + i * 12, 45 + (i % 3) * 9, 8, 8);
                    }
                    else
                    {
                        g.FillEllipse(flavour, 58, 55, 88, 30);
                        g.FillEllipse(flavour, 68, 38, 68, 30);
                        g.FillEllipse(flavour, 80, 24, 44, 28);
                        g.FillEllipse(red, 94, 11, 17, 17);
                    }
                }
                else if (kind == "cake")
                {
                    g.FillRectangle(flavour, 47, 50, 110, 58);
                    g.FillEllipse(flavour, 47, 96, 110, 22);
                    g.FillRectangle(white, 47, 76, 110, 8);
                    Brush top = Has(n, "black forest") ? white : flavour;
                    g.FillEllipse(top, 47, 36, 110, 28);
                    g.DrawEllipse(line, 47, 36, 110, 28);
                    for (int x = 50; x < 150; x += 17) g.FillEllipse(top, x, 51, 14, 18);
                    for (int x = 68; x <= 122; x += 27)
                        g.FillEllipse(Has(n, "pineapple", "mango", "lemon") ? dough : red, x, 34, 14, 14);
                }
                else if (kind == "donut")
                {
                    g.FillEllipse(dough, 47, 22, 110, 92);
                    g.FillEllipse(flavour, 54, 25, 96, 72);
                    g.FillEllipse(plate, 85, 48, 34, 25);
                    for (int i = 0; i < 10; i++)
                    {
                        double a = i * Math.PI / 5;
                        g.FillEllipse(i % 2 == 0 ? white : red,
                            99 + (int)(35 * Math.Cos(a)), 58 + (int)(24 * Math.Sin(a)), 7, 5);
                    }
                }
                else if (kind == "cookie")
                {
                    Brush body = Has(n, "chocolate chip") || !Has(n, "chocolate", "choco") ? dough : flavour;
                    g.FillEllipse(body, 34, 40, 84, 76);
                    g.FillEllipse(body, 92, 30, 80, 72);
                    foreach (Point p in new[] { new Point(52, 62), new Point(78, 50), new Point(70, 88), new Point(92, 74),
                                                new Point(112, 46), new Point(140, 60), new Point(122, 76) })
                        g.FillEllipse(chip, p.X, p.Y, 11, 9);
                }
                else if (kind == "croissant")
                {
                    g.FillEllipse(crust, 26, 74, 46, 30);
                    g.FillEllipse(crust, 132, 74, 46, 30);
                    g.FillEllipse(dough, 45, 55, 52, 54);
                    g.FillEllipse(dough, 107, 55, 52, 54);
                    g.FillEllipse(dough, 70, 40, 64, 72);
                    g.DrawArc(line, 55, 55, 40, 58, 250, 110);
                    g.DrawArc(line, 109, 55, 40, 58, 180, 110);
                    g.DrawArc(line, 78, 42, 48, 30, 20, 140);
                }
                else if (kind == "bread")
                {
                    Brush loaf = Has(n, "brown", "wheat", "bran", "rye") ? crust : dough;
                    g.FillEllipse(loaf, 36, 30, 132, 62);
                    g.FillRectangle(loaf, 40, 60, 124, 50);
                    for (int x = 66; x <= 124; x += 29) g.DrawLine(line, x, 40, x + 18, 66);
                }
                else if (kind == "bun")
                {
                    g.FillPie(dough, 45, 35, 114, 120, 180, 180);
                    g.FillRectangle(crust, 45, 95, 114, 16);
                    for (int i = 0; i < 9; i++) g.FillEllipse(white, 67 + i * 8, 52 + (i % 3) * 9, 6, 4);
                }
                else if (kind == "brownie")
                {
                    foreach (Point p in new[] { new Point(38, 68), new Point(106, 68), new Point(72, 30) })
                    {
                        g.FillRectangle(flavour, p.X, p.Y, 60, 42);
                        g.FillRectangle(chip, p.X, p.Y, 60, 10);
                    }
                }
                else if (kind == "pastry")
                {
                    g.FillPolygon(flavour, new[] { new Point(50, 62), new Point(155, 45), new Point(155, 100), new Point(50, 113) });
                    g.FillPolygon(white, new[] { new Point(50, 84), new Point(155, 68), new Point(155, 77), new Point(50, 93) });
                    g.FillPolygon(Has(n, "black forest") ? white : flavour,
                        new[] { new Point(50, 62), new Point(120, 30), new Point(155, 45) });
                    g.DrawLine(line, 50, 62, 155, 45);
                    g.FillEllipse(red, 108, 28, 17, 17);
                }
                else if (kind == "pie")
                {
                    g.FillPie(crust, 37, 20, 130, 98, 0, 180);
                    g.FillEllipse(dough, 37, 48, 130, 42);
                    g.FillEllipse(flavour, 52, 54, 100, 30);
                    for (int x = 66; x <= 126; x += 30) g.FillEllipse(red, x, 62, 12, 12);
                }
                else
                {
                    // Unknown item: show its first letter instead of a wrong picture
                    g.FillEllipse(flavour, 57, 18, 90, 90);
                    using (Font font = new Font("Georgia", 42, GraphicsUnit.Pixel))
                    using (StringFormat centre = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        g.DrawString(n.Length > 0 ? name.Substring(0, 1).ToUpper() : "?", font, chip,
                            new RectangleF(57, 18, 90, 90), centre);
                }
            }
            return picture;
        }

        // Order matters: "cupcake" must be checked before "cake"
        static string Kind(string text)
        {
            if (Has(text, "cupcake", "cup cake")) return "cupcake";
            if (Has(text, "muffin")) return "muffin";
            if (Has(text, "brownie")) return "brownie";
            if (Has(text, "donut", "doughnut")) return "donut";
            if (Has(text, "cookie", "biscuit")) return "cookie";
            if (Has(text, "croissant")) return "croissant";
            if (Has(text, "pastry", "pastries")) return "pastry";
            if (Has(text, "tart") || System.Text.RegularExpressions.Regex.IsMatch(text, @"\bpies?\b")) return "pie";
            if (System.Text.RegularExpressions.Regex.IsMatch(text, @"\b(bun|buns|roll|rolls)\b")) return "bun";
            if (Has(text, "bread", "loaf")) return "bread";
            if (Has(text, "cake")) return "cake";
            return null;
        }
    }
}
