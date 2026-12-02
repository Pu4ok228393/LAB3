using System.Drawing.Drawing2D;

namespace Lab3_WinForms;

public class Form1 : Form
{
    private readonly NumericUpDown radiusInput = new() { Minimum = 30, Maximum = 250, Value = 100, Width = 90 };
    private readonly Button drawButton = new() { Text = "Построить семиугольник", AutoSize = true };
    private readonly Button saveButton = new() { Text = "Сохранить PNG", AutoSize = true };
    private readonly PictureBox canvasBox = new() { Dock = DockStyle.Fill, BackColor = Color.White, SizeMode = PictureBoxSizeMode.Zoom };
    private Bitmap? result;

    public Form1()
    {
        Text = "Лабораторная работа №3 — Растеризация отрезков";
        Width = 1120; Height = 520; MinimumSize = new Size(900, 430);
        StartPosition = FormStartPosition.CenterScreen;
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(10), WrapContents = false };
        top.Controls.Add(new Label { Text = "Радиус описанной окружности:", AutoSize = true, Padding = new Padding(0, 7, 0, 0) });
        top.Controls.Add(radiusInput); top.Controls.Add(drawButton); top.Controls.Add(saveButton);
        Controls.Add(canvasBox); Controls.Add(top);
        drawButton.Click += (_, _) => Render();
        saveButton.Click += (_, _) => SaveImage();
        Shown += (_, _) => Render();
    }

    private void Render()
    {
        int panelW = 260, panelH = 310, margin = 12;
        var bmp = new Bitmap(panelW * 4 + margin * 5, panelH + margin * 2);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.None;
        g.Clear(Color.White);
        string[] names = { "ЦДА", "Брезенхем (вещественный)", "Брезенхем (целочисленный)", "Graphics.DrawLine" };
        Color[] colors = { Color.RoyalBlue, Color.Crimson, Color.ForestGreen, Color.DarkOrange };
        int radius = (int)radiusInput.Value;

        for (int panel = 0; panel < 4; panel++)
        {
            int ox = margin + panel * panelW;
            g.DrawRectangle(Pens.LightGray, ox, margin, panelW - 8, panelH);
            using var font = new Font("Segoe UI", 9, FontStyle.Bold);
            using var brush = new SolidBrush(Color.Black);
            g.DrawString(names[panel], font, brush, ox + 8, margin + 8);
            int cx = ox + (panelW - 8) / 2;
            int cy = margin + 160;
            int r = Math.Min(radius, 115);
            var vertices = new PointF[7];
            for (int i = 0; i < 7; i++)
            {
                double a = -Math.PI / 2 + i * 2 * Math.PI / 7;
                vertices[i] = new PointF(cx + r * (float)Math.Cos(a), cy + r * (float)Math.Sin(a));
            }
            for (int i = 0; i < 7; i++)
            {
                PointF a = vertices[i], b = vertices[(i + 1) % 7];
                if (panel == 0) DrawDda(bmp, a, b, colors[panel]);
                else if (panel == 1) DrawBresFloat(bmp, a, b, colors[panel]);
                else if (panel == 2) DrawBresInt(bmp, Point.Round(a), Point.Round(b), colors[panel]);
                else
                {
                    using var pen = new Pen(colors[panel], 1);
                    g.DrawLine(pen, a, b);
                }
            }
        }
        var old = canvasBox.Image;
        canvasBox.Image = bmp; result = bmp;
        old?.Dispose();
    }

    private static void PutPixel(Bitmap b, int x, int y, Color c)
    {
        if (x >= 0 && y >= 0 && x < b.Width && y < b.Height) b.SetPixel(x, y, c);
    }

    private static void DrawDda(Bitmap b, PointF p1, PointF p2, Color c)
    {
        double dx0 = p2.X - p1.X, dy0 = p2.Y - p1.Y;
        double length = Math.Max(Math.Abs(dx0), Math.Abs(dy0));
        if (length == 0) { PutPixel(b, (int)Math.Floor(p1.X), (int)Math.Floor(p1.Y), c); return; }
        double dx = dx0 / length, dy = dy0 / length;
        double x = p1.X + 0.5 * Math.Sign(dx), y = p1.Y + 0.5 * Math.Sign(dy);
        for (int i = 0; i <= (int)Math.Round(length); i++)
        {
            PutPixel(b, (int)Math.Floor(x), (int)Math.Floor(y), c);
            x += dx; y += dy;
        }
    }

    private static void DrawBresFloat(Bitmap b, PointF p1, PointF p2, Color c)
    {
        int sx = Math.Sign(p2.X - p1.X), sy = Math.Sign(p2.Y - p1.Y);
        double dx = Math.Abs(p2.X - p1.X), dy = Math.Abs(p2.Y - p1.Y);
        double x = p1.X, y = p1.Y;
        if (dx == 0 && dy == 0) { PutPixel(b, (int)x, (int)y, c); return; }
        bool swap = dy > dx;
        if (swap) (dx, dy) = (dy, dx);
        double error = dy / dx - 0.5;
        for (int i = 0; i <= (int)Math.Round(dx); i++)
        {
            PutPixel(b, (int)Math.Floor(x), (int)Math.Floor(y), c);
            if (error >= 0)
            {
                if (swap) x += sx; else y += sy;
                error -= 1;
            }
            if (swap) y += sy; else x += sx;
            error += dy / dx;
        }
    }

    private static void DrawBresInt(Bitmap b, Point p1, Point p2, Color c)
    {
        int x = p1.X, y = p1.Y;
        int sx = Math.Sign(p2.X - p1.X), sy = Math.Sign(p2.Y - p1.Y);
        int dx = Math.Abs(p2.X - p1.X), dy = Math.Abs(p2.Y - p1.Y);
        bool swap = dy > dx;
        if (swap) (dx, dy) = (dy, dx);
        int error = 2 * dy - dx;
        for (int i = 0; i <= dx; i++)
        {
            PutPixel(b, x, y, c);
            if (error >= 0)
            {
                if (swap) x += sx; else y += sy;
                error -= 2 * dx;
            }
            if (swap) y += sy; else x += sx;
            error += 2 * dy;
        }
    }

    private void SaveImage()
    {
        if (result is null) return;
        using var dialog = new SaveFileDialog { Filter = "PNG image|*.png", FileName = "Lab3_Septagon.png" };
        if (dialog.ShowDialog() == DialogResult.OK) result.Save(dialog.FileName, System.Drawing.Imaging.ImageFormat.Png);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        canvasBox.Image?.Dispose();
        base.OnFormClosed(e);
    }
}
