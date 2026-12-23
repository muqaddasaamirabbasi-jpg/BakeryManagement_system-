using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace BakeryManagementSystem
{
    // Moving banner at the top of the dashboard.
    // First the camera moves over the shopfront photo (sign, then cake counter),
    // then cake photos glide past in arched frames. It pauses under the mouse.
    class CakeShow : Panel
    {
        const int CardW = 150, CardH = 134, Gap = 14, StripX = 330;

        readonly List<Bitmap> cards = new List<Bitmap>();
        readonly Timer timer = new Timer { Interval = 30 };
        int offset;

        // Timings in ticks (1 tick = about 0.03 seconds)
        const int ShopTime = 300, CakeTime = 330, Fade = 30;
        readonly Image shop = File.Exists("shopfront.jpg") ? Image.FromFile("shopfront.jpg") : null;
        int time;

        public CakeShow()
        {
            DoubleBuffered = true;   // stops flickering
            BackColor = Theme.Brown;
            LoadCards();
            timer.Tick += (s, e) =>
            {
                if (cards.Count == 0 || !Visible) return;
                if (ClientRectangle.Contains(PointToClient(MousePosition))) return;
                time = (time + 1) % (ShopTime + CakeTime);
                if (shop == null || time >= ShopTime - Fade) offset = (offset + 1) % (cards.Count * (CardW + Gap));
                Invalidate(new Rectangle(StripX, 0, Width - StripX, Height));
            };
            timer.Start();
        }

        // Your photos from the Slides folder, otherwise cakes cut from the app's own artwork
        void LoadCards()
        {
            if (Directory.Exists("Slides"))
                foreach (string file in Directory.GetFiles("Slides"))
                {
                    string type = Path.GetExtension(file).ToLower();
                    if (type == ".jpg" || type == ".jpeg" || type == ".png") AddCard(file, Rectangle.Empty);
                }
            if (cards.Count > 0) return;

            AddCard("login_left.png", new Rectangle(95, 450, 450, 402));    // big chocolate cake
            AddCard("login_left.png", new Rectangle(560, 610, 270, 241));   // cupcakes
            AddCard("cake_banner.png", new Rectangle(20, 10, 318, 284));    // strawberry cake
            AddCard("login_left.png", new Rectangle(645, 420, 230, 205));   // cream cake
            AddCard("login_left.png", new Rectangle(455, 700, 215, 192));   // macarons
        }

        // Crops one photo and frames it in an arch (done once, so moving it is fast)
        void AddCard(string file, Rectangle part)
        {
            if (!File.Exists(file)) return;
            using (Image photo = Image.FromFile(file))
            {
                if (part.IsEmpty)
                {
                    // Cut the middle of the photo so it is not stretched
                    int w = Math.Min(photo.Width, photo.Height * CardW / CardH);
                    int h = Math.Min(photo.Height, photo.Width * CardH / CardW);
                    part = new Rectangle((photo.Width - w) / 2, (photo.Height - h) / 2, w, h);
                }

                Bitmap card = new Bitmap(CardW, CardH);
                using (Bitmap small = new Bitmap(CardW, CardH))
                using (Graphics g = Graphics.FromImage(card))
                using (GraphicsPath arch = new GraphicsPath())
                {
                    using (Graphics s = Graphics.FromImage(small))
                    {
                        s.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        s.DrawImage(photo, new Rectangle(0, 0, CardW, CardH), part, GraphicsUnit.Pixel);
                    }
                    arch.AddArc(2, 2, CardW - 5, 100, 180, 180);
                    arch.AddArc(CardW - 23, CardH - 23, 20, 20, 0, 90);
                    arch.AddArc(2, CardH - 23, 20, 20, 90, 90);
                    arch.CloseFigure();

                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (TextureBrush fill = new TextureBrush(small)) g.FillPath(fill, arch);
                    using (Pen gold = new Pen(Color.FromArgb(230, 190, 110), 3)) g.DrawPath(gold, arch);
                }
                cards.Add(card);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (cards.Count == 0) return;
            Graphics g = e.Graphics;
            g.SetClip(new Rectangle(StripX, 0, Width - StripX, Height));

            int step = CardW + Gap;
            for (int i = offset / step, x = StripX - offset % step; x < Width; i++, x += step)
                g.DrawImage(cards[i % cards.Count], x, 8, CardW, CardH);

            if (shop != null) DrawShop(g);

            // Soft fade where the pictures slide out
            Rectangle edge = new Rectangle(StripX, 0, 60, Height);
            using (var fade = new LinearGradientBrush(edge, Theme.Brown, Color.FromArgb(0, Theme.Brown), 0f))
                g.FillRectangle(fade, edge);
        }

        // The shopfront, drawn over the cakes while it is its turn
        void DrawShop(Graphics g)
        {
            float alpha = 0;
            if (time < ShopTime) alpha = Math.Min(1f, (ShopTime - time) / (float)Fade);
            else if (time >= ShopTime + CakeTime - Fade) alpha = (time - (ShopTime + CakeTime - Fade)) / (float)Fade;
            if (alpha <= 0) return;

            // 0 = looking at the sign, 1 = looking at the cake counter
            float move = time < ShopTime ? Math.Max(0, Math.Min(1f, (time - 90) / 150f)) : 0;
            move = move * move * (3 - 2 * move);   // start and stop gently

            // Part of the photo to show, as fractions of its size
            float x = shop.Width * (0.093f + (0.283f - 0.093f) * move);
            float y = shop.Height * (0.032f + (0.606f - 0.032f) * move);
            float w = shop.Width * (0.899f + (0.712f - 0.899f) * move);
            float h = w * Height / (Width - StripX);

            using (var see = new ImageAttributes())
            {
                see.SetColorMatrix(new ColorMatrix { Matrix33 = alpha });
                see.SetWrapMode(WrapMode.TileFlipXY);
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                PointF[] to = { new PointF(StripX, 0), new PointF(Width, 0), new PointF(StripX, Height) };
                g.DrawImage(shop, to, new RectangleF(x, y, w, h), GraphicsUnit.Pixel, see);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                shop?.Dispose();
                foreach (Bitmap card in cards) card.Dispose();
                cards.Clear();
            }
            base.Dispose(disposing);
        }
    }
}
