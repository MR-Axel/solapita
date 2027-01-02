// Mostrar y esconder la barra: lugar que ocupa, transición y solapita del borde
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// cuándo conviene animar: se decide solo, según la PC y cómo viene andando
static class Fluidez {
    struct Energia { public byte corriente, estado, porciento, ahorro; public int queda, lleno; }
    [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(out Energia e);
    [DllImport("user32.dll")] static extern bool SystemParametersInfo(uint a, uint n, out bool v, uint f);
    static int lentas; static DateTime mirada; static bool va;
    // --fluido 0 o 1 en pruebas
    public static int DePrueba = -1;
    public static bool Hay {
        get {
            if (DePrueba >= 0) return DePrueba == 1 && lentas < 2; if (lentas >= 2) return false; if (DateTime.UtcNow < mirada) return va; mirada = DateTime.UtcNow.AddSeconds(5);
            bool quiere; if (SystemParametersInfo(0x1042, 0, out quiere, 0) && !quiere) return va = false; // la persona apagó las animaciones de Windows
            Energia e; if (GetSystemPowerStatus(out e) && e.ahorro == 1) return va = false; // ahorro de batería
            double usada, total; int uso; if (!Equipo.Memoria(out usada, out total, out uso)) return va = false;
            return va = !SystemInformation.TerminalServerSession && Environment.ProcessorCount >= 4 && total >= 5.5 && uso < 92;
        }
    }
    // si salió a los saltos dos veces, no se anima más hasta reiniciar
    public static void Anotar(int cuadros, long ms) { if (cuadros < 3 ? ms > 300 : ms / cuadros > 45) lentas++; else if (lentas > 0 && lentas < 2) lentas--; }
    public static double Suave(double x) { x = 1 - Math.Max(0, Math.Min(1, x)); return 1 - x * x * x; }
}

// solapita del borde: ventana con transparencia real, así los bordes redondeados salen suaves
class Pestana : Form {
    readonly float e; double abierta; bool encima; readonly Timer t = new Timer { Interval = 15 }; readonly Stopwatch w = new Stopwatch(); double desde; int cuadros;
    const int An = 34, Al = 88;
    // a la altura del botón de esconder y por debajo de la X de las ventanas maximizadas
    public static bool Izq; public Rectangle Lugar { get { Rectangle s = Screen.PrimaryScreen.Bounds; return new Rectangle(Izq ? s.Left : s.Right - (int)(An * e), s.Top + (int)(40 * e), (int)(An * e), (int)(Al * e)); } }
    public Pestana() {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Text = "Solapita, pestaña"; Cursor = Cursors.Hand;
        using (Graphics g = CreateGraphics()) e = g.DpiX / 96f;
        MouseEnter += delegate { Abrir(true); }; MouseLeave += delegate { Abrir(false); };
        t.Tick += delegate { cuadros++; double x = w.ElapsedMilliseconds / 160.0, fin = encima ? 1 : 0; abierta = desde + (fin - desde) * Fluidez.Suave(x); if (x >= 1) { abierta = fin; t.Stop(); Fluidez.Anotar(cuadros, w.ElapsedMilliseconds); } Pintar(); };
        Disposed += delegate { t.Dispose(); };
    }
    void Abrir(bool v) { if (encima == v) return; encima = v; if (!Fluidez.Hay) { t.Stop(); abierta = v ? 1 : 0; Pintar(); return; } desde = abierta; cuadros = 0; w.Restart(); t.Start(); }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08080080; return c; } }
    protected override void OnShown(EventArgs a) { base.OnShown(a); Pintar(); }
    protected override void OnVisibleChanged(EventArgs a) { base.OnVisibleChanged(a); t.Stop(); encima = false; abierta = 0; if (Visible) Pintar(); }
    static GraphicsPath Capsula(float x, float y, float an, float al, float r) { GraphicsPath p = new GraphicsPath(); p.AddArc(x, y, 2 * r, 2 * r, 180, 90); p.AddArc(x + an - 2 * r, y, 2 * r, 2 * r, 270, 90); p.AddArc(x + an - 2 * r, y + al - 2 * r, 2 * r, 2 * r, 0, 90); p.AddArc(x, y + al - 2 * r, 2 * r, 2 * r, 90, 90); p.CloseFigure(); return p; }
    static Color Entre(Color a, Color b, double k) { return Color.FromArgb((int)(a.A + (b.A - a.A) * k), (int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k)); }
    // quieta es una rayita separada del borde; con el mouse encima se abre en un botón
    public static Bitmap Dibujo(float e, double k, bool os) {
        int w = (int)(An * e), h = (int)(Al * e); Bitmap b = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(b)) {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            // una zona casi invisible para que sea fácil acertarle
            using (SolidBrush z = new SolidBrush(Color.FromArgb(1, 0, 0, 0))) { float zo = (float)(14 + (An - 14) * k) * e; g.FillRectangle(z, w - zo, 0, zo, h); }
            float an = (float)(5 + 21 * k) * e, al = (float)(50 + 18 * k) * e, x = w - 4 * e - an, y = (h - al) / 2;
            Color v = os ? Color.FromArgb(102, 194, 187) : Color.FromArgb(15, 116, 109);
            Color quieto = os ? Color.FromArgb(165, 236, 241, 243) : Color.FromArgb(150, 40, 52, 60), abierto = os ? Color.FromArgb(244, 36, 44, 50) : Color.FromArgb(250, 255, 255, 255);
            using (GraphicsPath p = Capsula(x, y, an, al, an / 2 < 9 * e ? an / 2 : 9 * e)) {
                using (SolidBrush f = new SolidBrush(Entre(quieto, abierto, k))) g.FillPath(f, p);
                // un filo del tono contrario: se distingue sobre fondos claros y oscuros
                using (Pen l = new Pen(Entre(os ? Color.FromArgb(90, 0, 0, 0) : Color.FromArgb(120, 255, 255, 255), Color.FromArgb(110, v), k), e)) g.DrawPath(l, p);
            }
            int a = (int)(255 * Math.Max(0, k * 1.6 - .6)); if (a > 0) {
                float cx = x + an / 2, cy = h / 2f, d = 4f * e;
                using (Pen l = new Pen(Color.FromArgb(a, v), 2f * e) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) g.DrawLines(l, new[] { new PointF(cx + d / 2, cy - 1.5f * d), new PointF(cx - d / 2, cy), new PointF(cx + d / 2, cy + 1.5f * d) });
            }
        }
        return b;
    }
    public void Pintar() { if (!IsHandleCreated) return; Rectangle l = Lugar; using (Bitmap b = Dibujo(e, abierta, Solapita.Oscuro())) { if (Izq) b.RotateFlip(RotateFlipType.RotateNoneFlipX); Subir(Handle, b, new Point(l.X + Programa.Corrida, l.Y), 255); } }
    // pasa un dibujo con transparencia a la ventana
    public static void Subir(IntPtr ventana, Bitmap b, Point q, byte alfa) {
        IntPtr sc = GetDC(IntPtr.Zero), m = CreateCompatibleDC(sc), k = b.GetHbitmap(Color.FromArgb(0)), v = SelectObject(m, k);
        Point o = new Point(0, 0); Size z = b.Size; Mezcla mz = new Mezcla { alfa = alfa, formato = 1 };
        UpdateLayeredWindow(ventana, sc, ref q, ref z, m, ref o, 0, ref mz, 2);
        SelectObject(m, v); DeleteObject(k); DeleteDC(m); ReleaseDC(IntPtr.Zero, sc);
    }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Mezcla { public byte op, marcas, alfa, formato; }
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr d, ref Point p, ref Size t, IntPtr s, ref Point o, int c, ref Mezcla m, int f);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr d);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr d);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr d, IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
}

partial class Solapita {
    // se esconde sola: sin solapita, aparece al llevar el mouse al borde. Fijada manda, y se queda
    bool Sola { get { return (general["auto"] || Compacta) && !fijada; } }
    // con Configuración abierta espera: si no, se iría en medio de un cambio
    bool Oculta { get { return (escondida || Sola) && !((configurando || editando) && Visible && !yendose); } }
    protected override void OnVisibleChanged(EventArgs a) { base.OnVisibleChanged(a); try { if (web.CoreWebView2 != null) web.CoreWebView2.MemoryUsageTargetLevel = Visible ? Microsoft.Web.WebView2.Core.CoreWebView2MemoryUsageTargetLevel.Normal : Microsoft.Web.WebView2.Core.CoreWebView2MemoryUsageTargetLevel.Low; } catch (Exception x) { Registrar(x); } if (!Visible && solapas != null) solapas.Esconder(); }
    float Escala() { using (Graphics g = CreateGraphics()) return g.DpiX / 96f; }

    // ---- lugar: si la barra de Windows está escondida se aprovecha todo el alto, y cuando asoma se le deja lugar
    Rectangle sitio; string sitioDe = "";
    // empieza debajo de la barra de arriba, con la misma separación que tiene ella del borde
    Rectangle Libre() { Rectangle a = Screen.PrimaryScreen.WorkingArea, s = Screen.PrimaryScreen.Bounds; if (Programa.BarraDePrueba >= 0) a.Height = s.Bottom - a.Top; Inferior b = tope ?? (inf != null && !SinInf && BordeDe == 1 ? inf : null); if (b != null && !b.Auto && a.Top < s.Top + b.Total) { a.Height -= s.Top + b.Total - a.Top; a.Y = s.Top + b.Total; } return a; }
    int Arriba0(float e) { return Pegada || inf != null && general["flota"] && (tope != null || BordeDe == 1 && !SinInf) ? 0 : (int)(12 * e); }
    int Abajo(Rectangle a, Rectangle s, float e) {
        // con la barra angosta al medio, el costado está libre: se aprovecha hasta abajo
        if (inf != null && !SinInf && !Unida && !Compacta && BordeDe == 3 && inf.Lugar.Width > 0 && !inf.Auto && (Izq ? inf.Lugar.X - (int)(12 * e) >= sitio.Right : inf.Lugar.Right + (int)(12 * e) <= sitio.X)) return a.Bottom - s.Bottom + (int)((general["flota"] ? 6 : 12) * e);
        if (Unida) return a.Bottom - s.Bottom + (general["flota"] ? (int)(6 * e) : 0); // llega hasta abajo, al costado de la barra
        int m = (int)(12 * e); if (a.Bottom != s.Bottom) return m; Rect r; IntPtr h = BarraWindows.Ventana;
        bool asoma = Programa.BarraDePrueba > 0 || h != IntPtr.Zero && Programa.BarraDePrueba < 0 && IsWindowVisible(h) && GetWindowRect(h, out r) && r.r - r.l > r.b - r.t && r.b > s.Bottom - 2 && r.t > s.Top + s.Height / 2 && r.t < s.Bottom - (int)(20 * e);
        return asoma ? (int)(60 * e) : m;
    }
    bool Unida { get { return inf != null && !SinInf && general["une"] && !general["auto"] && !general["autoinf"] && BordeDe == 3 && !Compacta; } } bool Pegada { get { return Unida && (!general["flota"] || inf.Llena); } } int esquinas = -1;
    // unida a la barra de abajo no lleva borde propio, y pegada a los bordes tampoco esquinas redondas
    void Esquinas() { int q = (Unida ? 1 : 0) + (Pegada ? 2 : 0) + (Oscuro() ? 4 : 0); if (q == esquinas) return; esquinas = q; int r = Pegada ? 1 : 2; DwmSetWindowAttribute(Handle, 33, ref r, 4); int c = Unida ? ColorTranslator.ToWin32(Oscuro() ? Color.FromArgb(27, 33, 38) : Color.FromArgb(238, 242, 245)) : -1; DwmSetWindowAttribute(Handle, 34, ref c, 4); }
    void Ubicar() {
        Rectangle a = Libre(), s = Screen.PrimaryScreen.Bounds; float e = Escala(); int n = (int)(332 * anchoBarra / 100.0 * e), m = Pegada ? 0 : (int)(12 * e), b = Abajo(a, s, e); if (IsHandleCreated) Esquinas();
        sitioDe = a + "|" + b + Pegada + Arriba0(e); sitio = new Rectangle((Izq ? a.Left + m : a.Right - n - m) + Programa.Corrida, a.Top + Arriba0(e), n, a.Height - Arriba0(e) - b); if (Compacta) {
            // desde su ícono se abre a lo ancho, en dos columnas; Configuración sigue siendo una lista y va parada
            sitioDe = "compacta" + n; int an = configurando ? n : Math.Min((int)(660 * e), a.Width - 2 * m), al = Math.Min((int)((configurando ? 780 : 400) * e), a.Height - 2 * m); sitio = BarraDe("panel").Panel("panel", an, al);
        } Corre(); SolapasAlDia();
    }
    void RevisarLugar() {
        if (chat || !Visible || Compacta && sitioDe.StartsWith("compacta")) return; Rectangle a = Libre(), s = Screen.PrimaryScreen.Bounds; if (a + "|" + Abajo(a, s, Escala()) + Pegada + Arriba0(Escala()) != sitioDe) Ubicar();
    }

    // ---- transición: entra desde el borde y se va hacia él
    System.Windows.Forms.Timer pasa; bool yendose; double velo = 1; int corrimiento;
    bool Anima { get { return !chat && lista && Fluidez.Hay && !PantallaCompleta(); } }
    int Recorrido() { Rectangle s = Screen.PrimaryScreen.Bounds; float e = Escala(); foreach (Screen o in Screen.AllScreens) if (!o.Primary && (Izq ? o.Bounds.Right <= s.Left : o.Bounds.Left >= s.Right)) return (int)(12 * e); return (int)(36 * e); } // con otro monitor a la derecha no se mete en él
    void Asoma() {
        if (Visible && !yendose) return; double de = Visible ? velo : 0; Cortado(); if (!Visible) { RevisarAntes(); ubicada = false; }
        if (!Anima) { velo = 1; corrimiento = 0; Visible = true; BeginInvoke((Action)delegate { if (Visible) CostadoYa(true); }); return; }
        velo = de; Cuadro(Recorrido()); Visible = true; Pasar(de, 1, 190);
    }
    void RevisarAntes() { if (!chat) Ubicar(); }
    void Guarda() {
        arriba = false; if (!Visible || yendose) return; if (editando) Editar(false); CostadoYa(false); double de = velo; Cortado(); if (!Anima) { velo = 1; corrimiento = 0; Visible = false; return; }
        yendose = true; Pasar(de, 0, 140);
    }
    void Cortado() { if (pasa != null) { pasa.Dispose(); pasa = null; } yendose = false; }
    // algo la necesita quieta y entera ya mismo
    void Entera() { if (pasa == null && velo == 1) return; bool iba = yendose; Cortado(); velo = 1; corrimiento = 0; if (iba) Visible = false; else if (!chat) Location = sitio.Location; if (claraVa >= 0) Alfa(); }
    void Pasar(double de, double a, int ms) {
        int lejos = Recorrido(), cuadros = 0; Stopwatch w = Stopwatch.StartNew(); System.Windows.Forms.Timer t = pasa = new System.Windows.Forms.Timer { Interval = 10 };
        t.Tick += delegate {
            if (pasa != t) return; cuadros++; double x = w.ElapsedMilliseconds / (double)ms; velo = de + (a - de) * Fluidez.Suave(x); if (x < 1) { Cuadro(lejos); return; }
            velo = a; long total = w.ElapsedMilliseconds; bool sale = yendose; Cortado(); if (sale) { Visible = false; velo = 1; corrimiento = 0; if (claraVa >= 0) Alfa(); } else { Cuadro(lejos); CostadoYa(true); } Fluidez.Anotar(cuadros, total);
        }; t.Start();
    }
    // entra desde su borde: el costado, o la barra si está compacta
    void Corre() { int k = Compacta ? (tope != null ? 1 : BordeDe) : LadoPanel; Rectangle r = sitio; if (k == 2) r.X += corrimiento; else if (k == 0) r.X -= corrimiento; else r.Y += k == 1 ? -corrimiento : corrimiento; if (Bounds != r) Bounds = r; }
    void Cuadro(int lejos) { corrimiento = (int)Math.Round((1 - velo) * lejos); Corre(); if (claraVa >= 0) Alfa(); if (solapas != null && solapas.Visible) SolapasAlDia(); }
}
