using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
// Las solapas de Configuración: salen de atrás de la barra hacia la izquierda y se guardan al volver
class Solapas : Form {
    static readonly string[] Nombres = { "Panel lateral", "General", "Fijar", "Accesos", "Calendarios", "Juegos", "Barra superior", "Barra inferior", "Menú de Inicio" };
    int[] Orden = { 1, 0, 4, 2, 5 }; public bool Barras { set { if (value == (Orden.Length > 5)) return; Orden = value ? new[] { 1, 0, 7, 6, 8, 4, 2, 5 } : new[] { 1, 0, 4, 2, 5 }; if (Visible) { ticks = 99; t.Start(); } } } // en qué orden se ven; el número es el de la sección
    const int Alto = 44, Paso = 50, Lleno = 166, Pad = 12; // en puntos de 96 por pulgada
    readonly float e; readonly double[] ancho = new double[9]; readonly Timer t = new Timer { Interval = 15 };
    bool abierta; int elegida, sobre = -1, ticks; Point esquina; byte alfa = 255;
    public bool Der; public Action<int> Eligio; public static string Foto = ""; // solo en pruebas
    public Solapas() {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Text = "Solapita, solapas";
        using (Graphics g = CreateGraphics()) e = g.DpiX / 96f;
        t.Tick += delegate { Avanzar(); };
        MouseMove += delegate(object o, MouseEventArgs m) { Sobre(Cual(m.Y)); }; MouseLeave += delegate { Sobre(-1); };
        MouseUp += delegate(object o, MouseEventArgs m) { int n = Cual(m.Y); if (m.Button == MouseButtons.Left && n >= 0 && Eligio != null) Eligio(n); };
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08080080; return c; } } // sin tomar el foco, con transparencia y fuera de Alt+Tab
    // tocarlas no las activa: si no, la barra creería que se cambió de ventana y se iría atrás
    protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }
    public Rectangle Lugar { get { return new Rectangle(Der ? esquina.X - (int)(2 * e) : esquina.X - (int)(Lleno * e), esquina.Y - (int)(Pad * e), (int)((Lleno + 2) * e), (int)((Paso * Orden.Length + 2 * Pad) * e)); } }
    int Cual(int y) { double p = y / e - Pad; int n = (int)Math.Floor(p / Paso); return n >= 0 && n < Orden.Length && p - n * Paso <= Alto ? Orden[n] : -1; }
    void Sobre(int n) { if (n == sobre) return; sobre = n; Cursor = n < 0 ? Cursors.Default : Cursors.Hand; t.Start(); }
    double Meta(int i) { return !abierta ? 0 : i == elegida ? 162 : i == sobre ? 153 : 146; }
    // punto: donde termina la barra por la izquierda
    public void Poner(bool ver, int n, Point punto, byte a) {
        bool cambia = ver != abierta || n != elegida, mueve = punto != esquina || a != alfa; if (!cambia && !mueve) return;
        if (ver && !abierta) ticks = 0; abierta = ver; elegida = n; esquina = punto; alfa = a;
        if (ver && !Visible) Show();
        bool anima = true; if (!SystemParametersInfo(0x1042, 0, ref anima, 0)) anima = true;
        if (!anima) for (int i = 0; i < 9; i++) ancho[i] = Meta(i);
        if (cambia) t.Start(); else if (Visible) Pintar();
    }
    // se va junto con la barra, sin animación propia
    public void Esconder() { t.Stop(); abierta = false; sobre = -1; for (int i = 0; i < 9; i++) ancho[i] = 0; if (Visible) Hide(); }
    public void Repintar() { if (Visible) Pintar(); }
    void Avanzar() {
        bool quieta = true; ticks++;
        for (int i = 0; i < 9; i++) { if (abierta && ticks <= Array.IndexOf(Orden, i) * 2) { quieta = false; continue; } double d = Meta(i) - ancho[i]; if (Math.Abs(d) < .6) ancho[i] = Meta(i); else { ancho[i] += d * .26; quieta = false; } }
        if (quieta) { t.Stop(); if (!abierta) { Hide(); return; } } Pintar();
    }
    void Pintar() {
        if (!IsHandleCreated) return; Rectangle z = Lugar; bool os = Solapita.Oscuro();
        Color fondo = os ? Color.FromArgb(27, 33, 38) : Color.FromArgb(238, 242, 245), otra = os ? Color.FromArgb(34, 41, 47) : Color.FromArgb(222, 230, 235), pasa = os ? Color.FromArgb(42, 50, 57) : Color.FromArgb(211, 221, 227);
        Color letra = os ? Color.FromArgb(168, 179, 186) : Color.FromArgb(72, 86, 96), viva = os ? Color.FromArgb(102, 194, 187) : Color.FromArgb(15, 116, 109);
        using (Bitmap b = new Bitmap(z.Width, z.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) {
            using (Graphics g = Graphics.FromImage(b)) {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.ScaleTransform(e, e);
                using (Font f = new Font("Segoe UI", 14, FontStyle.Regular, GraphicsUnit.Pixel)) using (Font fu = new Font("Segoe UI Semibold", 14, FontStyle.Regular, GraphicsUnit.Pixel)) using (StringFormat m = new StringFormat(StringFormat.GenericTypographic) { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                foreach (int i in Primero(elegida)) {
                    if (ancho[i] < 1) continue; bool si = i == elegida; float x = Lleno - (float)ancho[i] + .5f, y = Pad + Array.IndexOf(Orden, i) * Paso + .5f, r = 12, h = Alto - 1;
                    GraphicsState esp = g.Save(); if (Der) { g.TranslateTransform(Lleno + 2, 0); g.ScaleTransform(-1, 1); }
                    using (GraphicsPath p = new GraphicsPath()) {
                        float t = 2 * r, c0 = 20, fin = Lleno + 2; // la curva de afuera; los 2 puntos de más tapan la línea del borde del panel
                        if (si) { p.AddArc(Lleno - c0, y - c0, c0, c0, 0, 90); p.AddArc(x, y, t, t, 270, -90); p.AddArc(x, y + h - t, t, t, 180, -90); p.AddArc(Lleno - c0, y + h, c0, c0, 270, 90); using (GraphicsPath q = (GraphicsPath)p.Clone()) { q.AddLine(fin, y + h + c0 / 2, fin, y - c0 / 2); q.CloseFigure(); using (SolidBrush k = new SolidBrush(fondo)) g.FillPath(k, q); } using (Pen l = new Pen(os ? Color.FromArgb(34, 255, 255, 255) : Color.FromArgb(40, 20, 30, 40), 1)) g.DrawPath(l, p); }
                        else { float w = Math.Max(t, (float)ancho[i] - 8), a = (float)Math.Min(1, ancho[i] / 110); p.AddArc(x, y, t, t, 180, 90); p.AddArc(x + w - t, y, t, t, 270, 90); p.AddArc(x + w - t, y + h - t, t, t, 0, 90); p.AddArc(x, y + h - t, t, t, 90, 90); p.CloseFigure(); using (SolidBrush q = new SolidBrush(Color.FromArgb((int)(255 * a), i == sobre ? pasa : otra))) g.FillPath(q, p); }
                    }
                    g.Restore(esp); if (Der) x = (si ? 2 : 10) + (float)(ancho[i] - Meta(i)) + .5f;
                    Color c = si ? viva : letra; GraphicsState s = g.Save(); g.TranslateTransform(x + 13, y + 11.5f); g.ScaleTransform(20 / 24f, 20 / 24f); Icono(g, i, c); g.Restore(s);
                    using (SolidBrush q = new SolidBrush(c)) g.DrawString(Idi.T(Nombres[i]), si ? fu : f, q, new RectangleF(x + 43, y, 110, h), m);
                }
            }
            Pestana.Subir(Handle, b, z.Location, alfa); if (Foto != "") b.Save(Foto);
        }
    }
    // la elegida se dibuja última: su curva va por encima de las vecinas
    System.Collections.Generic.IEnumerable<int> Primero(int ultima) { foreach (int i in Orden) if (i != ultima) yield return i; if (Array.IndexOf(Orden, ultima) >= 0) yield return ultima; }
    static void Icono(Graphics g, int i, Color c) {
        using (Pen p = new Pen(c, 1.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) switch (i) {
            case 0: Caja(g, p, 3, 4, 18, 16, 3); g.DrawLine(p, 15, 4, 15, 20); break;
            case 1: g.DrawLine(p, 4, 7, 12.5f, 7); g.DrawLine(p, 18.5f, 7, 20, 7); g.DrawEllipse(p, 13, 4.5f, 5, 5); g.DrawLine(p, 4, 17, 5.5f, 17); g.DrawLine(p, 11.5f, 17, 20, 17); g.DrawEllipse(p, 6, 14.5f, 5, 5); break;
            case 2: g.DrawLines(p, new[] { new PointF(9, 4), new PointF(15, 4), new PointF(14, 10), new PointF(17, 13), new PointF(7, 13), new PointF(10, 10), new PointF(9, 4) }); g.DrawLine(p, 12, 13, 12, 20); break;
            case 3: Caja(g, p, 4, 4, 6.5f, 6.5f, 1.8f); Caja(g, p, 13.5f, 4, 6.5f, 6.5f, 1.8f); Caja(g, p, 4, 13.5f, 6.5f, 6.5f, 1.8f); Caja(g, p, 13.5f, 13.5f, 6.5f, 6.5f, 1.8f); break;
            case 4: Caja(g, p, 4, 5.5f, 16, 14.5f, 2.5f); g.DrawLine(p, 4, 10, 20, 10); g.DrawLine(p, 8.5f, 3.5f, 8.5f, 7.5f); g.DrawLine(p, 15.5f, 3.5f, 15.5f, 7.5f); break;
            case 6: Caja(g, p, 3, 4, 18, 16, 3); g.DrawLine(p, 3, 8.5f, 21, 8.5f); break;
            case 7: Caja(g, p, 3, 4, 18, 16, 3); g.DrawLine(p, 3, 15.5f, 21, 15.5f); break;
            case 8: foreach (float a in new[] { 5f, 12f, 19f }) foreach (float b in new[] { 5f, 12f, 19f }) g.DrawEllipse(p, a - 1, b - 1, 2, 2); break;
            case 5: Caja(g, p, 2, 7, 20, 11, 5); g.DrawLine(p, 7.5f, 10.5f, 7.5f, 14.5f); g.DrawLine(p, 5.5f, 12.5f, 9.5f, 12.5f); g.DrawLine(p, 15, 13.8f, 15.05f, 13.8f); g.DrawLine(p, 18, 11.2f, 18.05f, 11.2f); break;
        }
    }
    static void Caja(Graphics g, Pen p, float x, float y, float w, float h, float r) { using (GraphicsPath c = new GraphicsPath()) { c.AddArc(x, y, 2 * r, 2 * r, 180, 90); c.AddArc(x + w - 2 * r, y, 2 * r, 2 * r, 270, 90); c.AddArc(x + w - 2 * r, y + h - 2 * r, 2 * r, 2 * r, 0, 90); c.AddArc(x, y + h - 2 * r, 2 * r, 2 * r, 90, 90); c.CloseFigure(); g.DrawPath(p, c); } }
    [DllImport("user32.dll")] static extern bool SystemParametersInfo(uint a, uint p, ref bool v, uint f);
}
