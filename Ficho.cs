// Botón flotante de algo minimizado: un clic lo devuelve como estaba, arrastrando se mueve, y el clic con la rueda lo cierra
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

// lo que está fijado, para listarlo en la barra
interface IFija { int Id { get; } string Nombre { get; } string Tipo { get; } bool Minimizada { get; } bool Reservada { get; } Task<Lectura> Leer(); Image Mini { get; } string Juego { get; } DateTime Nacio { get; } void Asociar(string j); Puesto Estado(); void Abrir(); void Centrar(); void Cerrar(); void Esconder(); Form Cara { get; } Form Queda { get; } void Llevar(Func<Rectangle, Point> f); }
// lo que la IA puede mirar de una ventana fijada: texto, imagen o las dos
class Lectura { public string nombre = "", url = "", texto = "", que = ""; public byte[] foto; }
static class Fijas {
    public const double Piso = .6, Normal = .92;
    public static double Nivel(int v) { return Math.Max(Piso * 100, Math.Min(100, v)) / 100.0; }
    static readonly System.Collections.Generic.Dictionary<Form, double> metas = new System.Collections.Generic.Dictionary<Form, double>(); static System.Windows.Forms.Timer paso;
    // tope en 254 de 255: a 100 % justos Windows cambia el tipo de ventana y se ve un parpadeo
    public static void Poner(Form f, double v) { metas.Remove(f); f.Opacity = Math.Min(v, .997); }
    public static void Suave(Form f, double v) {
        metas[f] = Math.Min(v, .997); if (paso == null) { paso = new System.Windows.Forms.Timer { Interval = 15 }; paso.Tick += delegate {
            foreach (Form g in new System.Collections.Generic.List<Form>(metas.Keys)) { if (g.IsDisposed) { metas.Remove(g); continue; } double m = metas[g], d = m - g.Opacity; if (Math.Abs(d) < .006) { g.Opacity = m; metas.Remove(g); } else g.Opacity += d * .3; }
            if (metas.Count == 0) paso.Stop(); }; } paso.Start();
    }
    public static void AlCentro(Form f) { Rectangle s = Screen.PrimaryScreen.WorkingArea; f.Location = new Point(s.Left + Programa.Corrida + Math.Max(0, (s.Width - f.Width) / 2), s.Top + Math.Max(0, (s.Height - f.Height) / 2)); Tocar(); }
    public static readonly System.Collections.Generic.List<IFija> Todas = new System.Collections.Generic.List<IFija>(); static int ultimo; public static Action Cambio, Movio; public static string Juego = "";
    // cada ventana fijada tiene un número del 1 al 9, el más bajo libre, y lo conserva hasta que se cierra
    static readonly System.Collections.Generic.Dictionary<int, int> numeros = new System.Collections.Generic.Dictionary<int, int>(); public static Action Numerado; public static string Combo = "Ctrl+Alt+"; public static readonly System.Collections.Generic.HashSet<int> Andan = new System.Collections.Generic.HashSet<int>();
    // lo de un juego se oculta cuando el juego no está a la vista; lo que la persona pide o fija en ese momento queda suelto hasta que el juego vuelva
    public static readonly System.Collections.Generic.HashSet<int> Ocultas = new System.Collections.Generic.HashSet<int>(), Sueltas = new System.Collections.Generic.HashSet<int>(); public static bool DeMesa;
    public static bool Soltar(IFija f) { if (!Ocultas.Remove(f.Id)) return false; Sueltas.Add(f.Id); Ver(f, true); return true; }
    // la ventana y su botón se muestran y se esconden juntos
    public static void Ver(IFija f, bool v) { foreach (Form x in new[] { f.Cara, f.Queda }) if (x != null) { if (v) x.Show(); else x.Hide(); } }
    // adónde va algo que estaba dentro de la ventana del juego: mover es lo mismo que se movió, y con otro tamaño queda en la misma proporción
    public static Func<Rectangle, Point> Paso(Rectangle a, Rectangle b) {
        return delegate(Rectangle r) {
            if (!a.Contains(r.X + r.Width / 2, r.Y + r.Height / 2)) return r.Location; if (a.Size == b.Size) return new Point(r.X + b.X - a.X, r.Y + b.Y - a.Y);
            return new Point(Eje(r.X - a.X, a.Width - r.Width, b.Width - r.Width) + b.X, Eje(r.Y - a.Y, a.Height - r.Height, b.Height - r.Height) + b.Y);
        };
    }
    static int Eje(int d, int antes, int ahora) { return antes <= 0 || ahora <= 0 ? 0 : (int)Math.Round((double)d / antes * ahora); }
    // lo fijado va encima del juego, pero detrás del chat si está abierto
    public static Func<IntPtr> Chat; public static IntPtr Techo { get { IntPtr h = Chat == null ? IntPtr.Zero : Chat(); return h == IntPtr.Zero ? new IntPtr(-1) : h; } }
    public static void Numerar() {
        foreach (int k in new System.Collections.Generic.List<int>(numeros.Keys)) if (!Todas.Exists(f => f.Id == k)) { numeros.Remove(k); Ocultas.Remove(k); Sueltas.Remove(k); }
        foreach (IFija f in Todas) if (!numeros.ContainsKey(f.Id)) { int n = 1; while (numeros.ContainsValue(n)) n++; numeros[f.Id] = n; if (!DeMesa) Sueltas.Add(f.Id); } if (Numerado != null) Numerado();
    }
    public static IFija Con(int n) { return Todas.Find(f => numeros.ContainsKey(f.Id) && numeros[f.Id] == n); }
    // 0 si no tiene atajo: apagado en Configuración, más de nueve ventanas, o lo usa otro programa
    public static int Tecla(int id) { int n; return numeros.TryGetValue(id, out n) && Andan.Contains(n) ? n : 0; }
    public static string Atajo(int id) { int n = Tecla(id); return n == 0 ? "" : Combo + n; }
    public static void Chapa(Graphics g, int n, float x, float y, float e) { float t = 16 * e; using (SolidBrush f = new SolidBrush(Color.FromArgb(102, 194, 187))) g.FillEllipse(f, x, y, t, t); using (Font l = new Font("Segoe UI", 10.5f * e, FontStyle.Bold, GraphicsUnit.Pixel)) using (StringFormat c = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) using (SolidBrush q = new SolidBrush(Color.FromArgb(16, 32, 31))) g.DrawString(n.ToString(), l, q, new RectangleF(x - 4 * e, y, t + 8 * e, t + e), c); }
    // al esconderla con el teclado, el botón queda en la esquina de la ventana y no donde esté el mouse
    public static Point EnLaEsquina(Form f, float e) { int n = (int)(46 * e); return Ficho.Dentro(new Point(f.Right - n, f.Top), new Size(n, n)); }
    public static int Numero() { return ++ultimo; } public static void Avisar() { Numerar(); if (Cambio != null) Cambio(); Tocar(); } public static void Tocar() { if (Movio != null) Movio(); }
    // una ventana que quedó fuera de la vista vuelve a la pantalla
    public static void ALaVista(Form f) { Rectangle s = Screen.PrimaryScreen.WorkingArea; s.X += Programa.Corrida; Rectangle v = Rectangle.Intersect(s, f.Bounds); if (v.Width < 80 || v.Height < 60) f.Location = new Point(s.Left + (s.Width - Math.Min(f.Width, s.Width)) / 2, s.Top + (s.Height - Math.Min(f.Height, s.Height)) / 2); }
    // el botón se queda a la vista también con la ventana abierta: la primera vez va al costado de ella, para no taparla; después, siempre adonde la persona lo dejó
    public static Point Sitio(Point? s, Form f, float e) {
        int n = (int)(46 * e), a = (int)(8 * e); if (s != null) return Ficho.Dentro(s.Value, new Size(n, n)); Rectangle z = Screen.FromPoint(new Point(f.Left - Programa.Corrida + f.Width / 2, f.Top + f.Height / 2)).Bounds; z.X += Programa.Corrida;
        foreach (Point p in new[] { new Point(f.Right + a, f.Top), new Point(f.Left - n - a, f.Top), new Point(f.Right - n, f.Top - n - a), new Point(f.Right - n, f.Bottom + a) }) if (z.Contains(new Rectangle(p, new Size(n, n)))) return p; return EnLaEsquina(f, e);
    }
    // minimizar, bien a la vista: círculo turquesa con la raya de siempre
    public static void Raya(Graphics g, RectangleF r, float e) { using (SolidBrush f = new SolidBrush(Color.FromArgb(102, 194, 187))) g.FillEllipse(f, r); using (Pen p = new Pen(Color.FromArgb(16, 32, 31), 2.4f * e) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, r.X + r.Width * .3f, r.Y + r.Height * .6f, r.Right - r.Width * .3f, r.Y + r.Height * .6f); }
    public static Point EnElMouse(float e) { int n = (int)(46 * e); Point c = Cursor.Position; return Ficho.Dentro(new Point(c.X - n / 2 + Programa.Corrida, c.Y - n / 2), new Size(n, n)); }
}

class Ficho : Form {
    Image imagen; readonly string letra; readonly Action abrir, cerrar; readonly float e; bool dentro, movio, abierto; Point desde; Point? antes; readonly ToolTip pista = new ToolTip(); readonly int id; readonly string nombre; public static readonly System.Collections.Generic.List<Ficho> Vivos = new System.Collections.Generic.List<Ficho>();
    public Ficho(int numero, string como, Point lugar, Action alAbrir, Action alCerrar) {
        id = numero; nombre = como; Vivos.Add(this); abrir = alAbrir; cerrar = alCerrar; letra = nombre == "" ? "?" : nombre.Substring(0, 1).ToUpperInvariant(); using (Graphics g = CreateGraphics()) e = g.DpiX / 96f; int n = (int)(46 * e);
        Text = "Solapita, minimizada"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; DoubleBuffered = true; BackColor = Color.FromArgb(36, 44, 50); Bounds = new Rectangle(lugar, new Size(n, n)); Opacity = .9; Cursor = Cursors.Hand; Refrescar();
    }
    public void Refrescar() { string t = Fijas.Atajo(id); pista.SetToolTip(this, Dice != null ? Dice : nombre + (t == "" ? "" : "\n" + t) + Idi.T(abierto ? "\nClic para minimizar, con la rueda se cierra" : "\nClic para abrir, con la rueda se cierra")); Invalidate(); }
    // con la ventana a la vista queda como un botón apretado, y otro clic la minimiza
    public bool Abierto { get { return abierto; } set { if (abierto == value) return; abierto = value; Opacity = value ? .99 : .9; if (value) { pulso = 0; late.Stop(); } Refrescar(); } }
    public string Dice; // otro texto de ayuda, para el botón del chat
    // destello al aparecer, para que no se pierda de vista
    int pulso = 14; readonly System.Windows.Forms.Timer late = new System.Windows.Forms.Timer { Interval = 70 };
    protected override void OnShown(EventArgs a) { base.OnShown(a); Encima(); late.Tick += delegate { if (--pulso <= 0) late.Stop(); Invalidate(); }; late.Start(); }
    public void Poner(Image i) { Image v = imagen; imagen = i; if (v != null) v.Dispose(); Invalidate(); }
    protected override void OnPaint(PaintEventArgs a) {
        Graphics g = a.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; if (dentro || abierto) using (SolidBrush q = new SolidBrush(abierto ? Color.FromArgb(dentro ? 62 : 50, dentro ? 136 : 118, dentro ? 131 : 113) : Color.FromArgb(54, 66, 74))) g.FillRectangle(q, ClientRectangle); if (abierto) using (Pen p = new Pen(Color.FromArgb(150, 224, 217), 4 * e)) g.DrawRectangle(p, 0, 0, Width, Height);
        if (imagen != null) { float l = (abierto ? 23 : 26) * e, m = Math.Min(l / imagen.Width, l / imagen.Height), w = imagen.Width * m, h = imagen.Height * m; g.DrawImage(imagen, (Width - w) / 2, (Height - h) / 2, w, h); }
        else using (Font f = new Font("Segoe UI Semibold", 15f)) TextRenderer.DrawText(g, letra, f, ClientRectangle, abierto ? Color.White : Color.FromArgb(102, 194, 187), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        if (pulso > 0) { double f = Math.Abs(Math.Sin(pulso * Math.PI / 5)); using (Pen p = new Pen(Color.FromArgb((int)(40 + 215 * f), 102, 194, 187), 4 * e)) g.DrawRectangle(p, 2 * e, 2 * e, Width - 4 * e, Height - 4 * e); }
        if (!abierto) using (Pen p = new Pen(Color.FromArgb(70, 102, 194, 187), 2 * e)) g.DrawLine(p, Width * .3f, Height - 3 * e, Width * .7f, Height - 3 * e);
        int k = Fijas.Tecla(id); if (k > 0) Fijas.Chapa(g, k, Width - 18 * e, Height - 18 * e, e);
    }
    protected override void OnMouseDown(MouseEventArgs m) { if (m.Button == MouseButtons.Middle) { cerrar(); return; } if (m.Button != MouseButtons.Left) return; desde = Cursor.Position; antes = Location; movio = false; Capture = true; }
    protected override void OnMouseMove(MouseEventArgs m) { if (!dentro) { dentro = true; Invalidate(); } if (antes == null) return; Point p = Cursor.Position; int dx = p.X - desde.X, dy = p.Y - desde.Y; if (!movio && Math.Abs(dx) + Math.Abs(dy) < 6 * e) return; movio = true; Location = new Point(antes.Value.X + dx, antes.Value.Y + dy); }
    protected override void OnMouseUp(MouseEventArgs m) { if (antes == null) return; antes = null; Capture = false; if (!movio) { abrir(); return; } Location = Dentro(Location, Size); Fijas.Tocar(); }
    protected override void OnMouseLeave(EventArgs a) { dentro = false; Invalidate(); }
    public static Point Dentro(Point p, Size t) { Rectangle s = SystemInformation.VirtualScreen; s.X += Programa.Corrida; return new Point(Math.Max(s.Left, Math.Min(p.X, s.Right - t.Width)), Math.Max(s.Top, Math.Min(p.Y, s.Bottom - t.Height))); }
    public void Encima() { SetWindowPos(Handle, Fijas.Techo, 0, 0, 0, 0, 0x213); }
    protected override void Dispose(bool d) { if (d) { Vivos.Remove(this); if (imagen != null) imagen.Dispose(); pista.Dispose(); late.Dispose(); } base.Dispose(d); }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08000088; return c; } }
    protected override void OnHandleCreated(EventArgs a) { base.OnHandleCreated(a); int r = 2; DwmSetWindowAttribute(Handle, 33, ref r, 4); }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
}
