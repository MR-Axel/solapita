// La última captura copiada y las imágenes fijadas en pantalla
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

// imagen siempre encima: se arrastra, se agranda con la rueda o la esquina, y abajo tiene la transparencia
class Fijada : Form {
    public static readonly List<Fijada> Todas = new List<Fijada>();
    readonly Image imagen; readonly float e; readonly System.Windows.Forms.Timer afina = new System.Windows.Forms.Timer { Interval = 140 }; Bitmap lista; bool dentro; int modo; Point desde; Rectangle antes; // modo: 1 mover, 2 agrandar, 3 transparencia
    double opaca = .85;
    public Fijada(Image i) {
        imagen = i; using (Graphics g = CreateGraphics()) e = g.DpiX / 96f;
        Text = "Solapita, imagen fijada"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; DoubleBuffered = true; ResizeRedraw = true; BackColor = Color.FromArgb(24, 29, 33); Opacity = opaca;
        Rectangle s = Screen.PrimaryScreen.WorkingArea; double k = Math.Min(1, Math.Min(s.Width * .34 / i.Width, s.Height * .5 / i.Height)); Size t = Medida(i.Width * k);
        int n = Todas.Count % 6 * (int)(28 * e); Bounds = new Rectangle(new Point(s.Left + (int)(24 * e) + n + Programa.Corrida, s.Top + (int)(s.Height * .16) + n), t);
        afina.Tick += delegate { afina.Stop(); Preparar(); Invalidate(); }; Preparar(); Todas.Add(this);
        FormClosed += delegate { Todas.Remove(this); afina.Dispose(); if (lista != null) lista.Dispose(); imagen.Dispose(); };
    }
    Size Medida(double ancho) { Rectangle s = Screen.PrimaryScreen.Bounds; double p = (double)imagen.Height / imagen.Width, a = Math.Max(150 * e, Math.Min(ancho, s.Width * .95)); if (a * p > s.Height * .95) a = s.Height * .95 / p; if (a * p < 60 * e) a = 60 * e / p; return new Size((int)a, Math.Max(1, (int)(a * p))); }
    void Preparar() { Bitmap b = new Bitmap(ClientSize.Width, ClientSize.Height); using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(imagen, new Rectangle(Point.Empty, b.Size)); } if (lista != null) lista.Dispose(); lista = b; }
    Rectangle Cierra { get { int n = (int)(26 * e); return new Rectangle(Width - n - (int)(8 * e), (int)(8 * e), n, n); } }
    Rectangle Esquina { get { int n = (int)(24 * e); return new Rectangle(Width - n, Height - n, n, n); } }
    Rectangle Barra { get { int a = Math.Min((int)(150 * e), Width - (int)(60 * e)); return new Rectangle((int)(12 * e), Height - (int)(32 * e), a, (int)(24 * e)); } }
    protected override void OnPaint(PaintEventArgs a) {
        Graphics g = a.Graphics; if (lista != null && lista.Size == ClientSize) g.DrawImageUnscaled(lista, 0, 0); else { g.InterpolationMode = InterpolationMode.Low; g.DrawImage(imagen, ClientRectangle); }
        if (!dentro && modo == 0) return; g.SmoothingMode = SmoothingMode.AntiAlias; Color v = Color.FromArgb(102, 194, 187);
        using (SolidBrush f = new SolidBrush(Color.FromArgb(205, 20, 25, 29))) using (Pen b = new Pen(Color.White, 1.8f * e) { StartCap = LineCap.Round, EndCap = LineCap.Round }) {
            Rectangle c = Cierra; g.FillEllipse(f, c); float m = 9 * e; g.DrawLine(b, c.Left + m, c.Top + m, c.Right - m, c.Bottom - m); g.DrawLine(b, c.Right - m, c.Top + m, c.Left + m, c.Bottom - m);
            Rectangle r = Barra; using (GraphicsPath p = new GraphicsPath()) { int d = r.Height; p.AddArc(r.Left, r.Top, d, d, 90, 180); p.AddArc(r.Right - d, r.Top, d, d, 270, 180); p.CloseFigure(); g.FillPath(f, p); }
            float x0 = r.Left + 13 * e, x1 = r.Right - 13 * e, y = r.Top + r.Height / 2f, x = x0 + (x1 - x0) * (float)((opaca - .2) / .8);
            using (Pen q = new Pen(Color.FromArgb(120, 255, 255, 255), 3 * e)) g.DrawLine(q, x0, y, x1, y); using (Pen q = new Pen(v, 3 * e)) g.DrawLine(q, x0, y, x, y); using (SolidBrush q = new SolidBrush(v)) g.FillEllipse(q, x - 6 * e, y - 6 * e, 12 * e, 12 * e);
            Rectangle z = Esquina; g.FillPolygon(f, new[] { new Point(z.Right, z.Top), new Point(z.Right, z.Bottom), new Point(z.Left, z.Bottom) }); for (int k = 1; k < 3; k++) g.DrawLine(b, z.Right - k * 5 * e, z.Bottom - 3 * e, z.Right - 3 * e, z.Bottom - k * 5 * e);
        }
    }
    void Aclarar(int x) { Rectangle r = Barra; double p = (x - r.Left - 13 * e) / (r.Width - 26 * e); opaca = .2 + .8 * Math.Max(0, Math.Min(1, p)); Opacity = opaca; Invalidate(); }
    void Tamano(double ancho, Point centro) { Size t = Medida(ancho); if (t == Size) return; double k = (double)t.Width / Width; Bounds = new Rectangle(new Point(Left + (int)(centro.X - centro.X * k), Top + (int)(centro.Y - centro.Y * k)), t); afina.Stop(); afina.Start(); }
    protected override void OnMouseDown(MouseEventArgs m) {
        if (m.Button == MouseButtons.Middle || m.Button == MouseButtons.Left && Cierra.Contains(m.Location)) { Close(); return; } if (m.Button != MouseButtons.Left) return;
        modo = Barra.Contains(m.Location) ? 3 : Esquina.Contains(m.Location) ? 2 : 1; desde = Cursor.Position; antes = Bounds; Capture = true; if (modo == 3) Aclarar(m.X);
    }
    protected override void OnMouseMove(MouseEventArgs m) {
        if (!dentro) { dentro = true; Invalidate(); } Point p = Cursor.Position;
        if (modo == 0) Cursor = Cierra.Contains(m.Location) || Barra.Contains(m.Location) ? Cursors.Hand : Esquina.Contains(m.Location) ? Cursors.SizeNWSE : Cursors.SizeAll;
        else if (modo == 1) Location = new Point(antes.X + p.X - desde.X, antes.Y + p.Y - desde.Y); else if (modo == 2) Tamano(Math.Max(antes.Width + p.X - desde.X, (antes.Height + p.Y - desde.Y) * (double)imagen.Width / imagen.Height), Point.Empty); else Aclarar(m.X);
    }
    protected override void OnMouseUp(MouseEventArgs m) { modo = 0; Capture = false; Rectangle s = SystemInformation.VirtualScreen; s.X += Programa.Corrida; Location = new Point(Math.Max(s.Left - Width + 60, Math.Min(Left, s.Right - 60)), Math.Max(s.Top, Math.Min(Top, s.Bottom - 60))); }
    protected override void OnMouseLeave(EventArgs a) { if (modo == 0) { dentro = false; Invalidate(); } }
    protected override void OnMouseWheel(MouseEventArgs m) { Tamano(Width * (m.Delta > 0 ? 1.1 : 1 / 1.1), m.Location); }
    public void Encima() { SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13); }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08000088; return c; } }
    protected override void OnHandleCreated(EventArgs a) { base.OnHandleCreated(a); int r = 2; DwmSetWindowAttribute(Handle, 33, ref r, 4); }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
}

partial class Solapita {
    byte[] ultima; bool esperandoCopia; DateTime copiaPropia, repasoFijas;
    // cuando se copia una imagen (un recorte de pantalla, por ejemplo) se ofrece fijarla. Queda en memoria, no se guarda en disco
    async void Copiaron() {
        if (esperandoCopia || !general["capturas"] || DateTime.UtcNow < copiaPropia) return; esperandoCopia = true;
        try {
            await Task.Delay(250);
            for (int i = 0; i < 4; i++) {
                try {
                    if (!Clipboard.ContainsImage()) return;
                    using (Image m = Clipboard.GetImage()) { if (m == null || m.Width < 24 || m.Height < 24) return; Recibir(m); } return;
                } catch (ExternalException) { } await Task.Delay(200);
            }
        } catch (Exception x) { Registrar(x); } finally { esperandoCopia = false; }
    }
    void Recibir(Image m) {
        using (Bitmap b = new Bitmap(m.Width, m.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb)) {
            using (Graphics g = Graphics.FromImage(b)) { g.Clear(Color.Black); g.DrawImage(m, 0, 0, m.Width, m.Height); } using (MemoryStream s = new MemoryStream()) { b.Save(s, System.Drawing.Imaging.ImageFormat.Png); ultima = s.ToArray(); }
            Mandar(new { op = "captura", mini = "data:image/jpeg;base64," + Convert.ToBase64String(Achicar(b, 200, 82)), ancho = b.Width, alto = b.Height });
        }
    }
    void Fijar() { if (ultima == null) return; using (MemoryStream s = new MemoryStream(ultima)) using (Image i = Image.FromStream(s)) new Fijada(new Bitmap(i)).Show(); }
    // un juego que vuelve adelante no las tapa
    void RepasarFijas() { if (Fijada.Todas.Count == 0 || DateTime.UtcNow < repasoFijas) return; repasoFijas = DateTime.UtcNow.AddMilliseconds(700); if (PantallaCompleta()) foreach (Fijada f in Fijada.Todas) f.Encima(); }
    [DllImport("user32.dll")] static extern bool AddClipboardFormatListener(IntPtr h);
}
