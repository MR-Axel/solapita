// Recorte de pantalla que no le saca el teclado al juego: se elige con el mouse sobre la imagen congelada
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class Recorte : Form {
    public Action<Rectangle> Zona { set { soloZona = value; botones = new[] { "Usar esta zona", "×" }; } } Action<Rectangle> soloZona; public static Recorte Abierto; readonly Bitmap foto, tenue; readonly Action<string, Bitmap> listo; readonly float e; Point? desde; Rectangle zona; bool elegida; int sobre = -1; string[] botones; readonly System.Windows.Forms.Timer vence = new System.Windows.Forms.Timer { Interval = 60000 };
    public Recorte(Bitmap f, bool conIA, Action<string, Bitmap> alTerminar) {
        foto = f; listo = alTerminar; botones = conIA ? new[] { "Fijar", "Copiar", "Preguntar", "×" } : new[] { "Fijar", "Copiar", "×" }; using (Graphics g = CreateGraphics()) e = g.DpiX / 96f; tenue = new Bitmap(f.Width, f.Height); using (Graphics g = Graphics.FromImage(tenue)) { g.DrawImage(f, 0, 0, f.Width, f.Height); using (SolidBrush q = new SolidBrush(Color.FromArgb(120, 0, 0, 0))) g.FillRectangle(q, 0, 0, f.Width, f.Height); }
        Text = "Solapita, recorte"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; DoubleBuffered = true; Cursor = Cursors.Cross; Rectangle s = Screen.PrimaryScreen.Bounds; s.X += Programa.Corrida; Bounds = s;
        vence.Tick += delegate { Close(); }; vence.Start(); Abierto = this; FormClosed += delegate { if (Abierto == this) Abierto = null; vence.Dispose(); foto.Dispose(); tenue.Dispose(); };
    }
    int Ancho(int i) { return (int)((botones[i] == "×" ? 34 : botones[i] == "Preguntar" ? 88 : botones[i] == "Usar esta zona" ? 124 : 66) * e); }
    // los botones van debajo de lo elegido, o adentro si no entran
    Rectangle Boton(int i) { int t = 0; for (int k = 0; k < botones.Length; k++) t += Ancho(k); int h = (int)(34 * e), x = Math.Max(4, Math.Min(zona.Right - t, Width - t - 4)), y = zona.Bottom + (int)(8 * e); if (y + h > Height - 4) y = zona.Bottom - h - (int)(8 * e); for (int k = 0; k < i; k++) x += Ancho(k); return new Rectangle(x, y, Ancho(i), h); }
    protected override void OnPaint(PaintEventArgs a) {
        Graphics g = a.Graphics; g.DrawImageUnscaled(tenue, 0, 0); Color v = Color.FromArgb(102, 194, 187);
        if (zona.Width > 1 && zona.Height > 1) { g.DrawImage(foto, zona, zona, GraphicsUnit.Pixel); using (Pen p = new Pen(v, 2 * e)) g.DrawRectangle(p, zona); }
        using (Font f = new Font("Segoe UI", 10f)) {
            if (!elegida && desde == null) { string t = Idi.T("Elegí una parte con el mouse. Clic derecho para salir"); Size m = TextRenderer.MeasureText(t, f); Rectangle r = new Rectangle((Width - m.Width) / 2 - 16, (int)(26 * e), m.Width + 32, m.Height + 18); using (SolidBrush q = new SolidBrush(Color.FromArgb(27, 33, 38))) g.FillRectangle(q, r); TextRenderer.DrawText(g, t, f, r, Color.FromArgb(233, 237, 239), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); }
            if (elegida) for (int i = 0; i < botones.Length; i++) { Rectangle r = Boton(i); bool p = i == 0; using (SolidBrush q = new SolidBrush(p ? v : sobre == i ? Color.FromArgb(54, 66, 74) : Color.FromArgb(27, 33, 38))) g.FillRectangle(q, r); TextRenderer.DrawText(g, Idi.T(botones[i]), f, r, p ? Color.FromArgb(16, 32, 31) : Color.FromArgb(233, 237, 239), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); }
        }
    }
    int EnBoton(Point p) { if (elegida) for (int i = 0; i < botones.Length; i++) if (Boton(i).Contains(p)) return i; return -1; }
    protected override void OnMouseDown(MouseEventArgs m) {
        if (m.Button == MouseButtons.Right) { Close(); return; } if (m.Button != MouseButtons.Left) return; int b = EnBoton(m.Location);
        if (b >= 0) { string que = botones[b]; if (que != "×" && soloZona != null) soloZona(zona); else if (que != "×") { Bitmap c = foto.Clone(zona, System.Drawing.Imaging.PixelFormat.Format24bppRgb); listo(que, c); } Close(); return; }
        elegida = false; desde = m.Location; zona = Rectangle.Empty; Capture = true; Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs m) {
        if (desde != null) { Point d = desde.Value; int x = Math.Max(0, Math.Min(m.X, Width)), y = Math.Max(0, Math.Min(m.Y, Height)); zona = Rectangle.FromLTRB(Math.Min(d.X, x), Math.Min(d.Y, y), Math.Max(d.X, x), Math.Max(d.Y, y)); Invalidate(); return; }
        int b = EnBoton(m.Location); Cursor = b >= 0 ? Cursors.Hand : Cursors.Cross; if (b != sobre) { sobre = b; Invalidate(); }
    }
    protected override void OnMouseUp(MouseEventArgs m) { if (desde == null) return; desde = null; Capture = false; zona.Intersect(new Rectangle(0, 0, foto.Width, foto.Height)); elegida = zona.Width > 20 && zona.Height > 20; if (!elegida) zona = Rectangle.Empty; Invalidate(); }
    public void Encima() { SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x213); }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08000088; return c; } }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);
}

partial class Solapita {
    void Recortar() {
        if (Recorte.Abierto != null) { Recorte.Abierto.Close(); return; }
        try {
            Rectangle s = Screen.PrimaryScreen.Bounds; Bitmap b = new Bitmap(s.Width, s.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb); using (chat || actual.pid != 0 ? new Afuera() : null) using (Graphics g = Graphics.FromImage(b)) g.CopyFromScreen(s.Location, Point.Empty, s.Size);
            Recorte r = new Recorte(b, general["juego"], (que, c) => BeginInvoke((Action)delegate { Recortado(que, c); })); r.Show(); r.Encima();
        } catch (Exception x) { Registrar(x); }
    }
    void Recortado(string que, Bitmap c) {
        try {
            using (c) {
                Recibir(c); if (que == "Fijar") Fijar();
                else if (que == "Copiar") { copiaPropia = DateTime.UtcNow.AddSeconds(2); Clipboard.SetImage(c); }
                else { Partida j = JuegoActivo(); if (j != null) actual = j; if (ia == null) { actual.captura = Achicar(c, 1568, 88); actual.mini = "data:image/jpeg;base64," + Convert.ToBase64String(Achicar(c, 300, 78)); } AbrirChat(); }
            }
        } catch (Exception x) { Registrar(x); }
    }
}
