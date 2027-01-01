// Buscador de la barra de abajo: ventanas abiertas, programas, archivos y la web
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

class Lanzador : Form {
    public class Cosa { public string n = "", id = "", dice = "", clave = ""; public IntPtr h; public Action abre; public char letra; }
    static List<Cosa> programas; static DateTime leidos; static readonly Dictionary<string, Bitmap> iconos = new Dictionary<string, Bitmap>();
    readonly TextBox q = new TextBox(); readonly float e; List<Cosa> l = new List<Cosa>(); int va, corre; readonly bool todo; readonly Func<int, int, Rectangle> donde; int Ver { get { return todo ? 9 : 8; } } int Pie { get { return todo ? 46 : 0; } } readonly List<Cosa> ventanas; readonly Action<string> abrir; readonly Action<Exception> registra; readonly bool os = Solapita.Oscuro(), quieta;
    const int An = 440, Arriba = 62, Fila = 44, Bo = 10;
    // la lista se arma aparte: la primera vez tarda un poco y no tiene que frenar nada
    public static void Leer(Action<Exception> registra) {
        if (programas != null && DateTime.UtcNow - leidos < TimeSpan.FromMinutes(5)) return; leidos = DateTime.UtcNow;
        Thread t = new Thread(delegate() {
            try {
                object s = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); object c = Pide(s, "NameSpace", BindingFlags.InvokeMethod, "shell:AppsFolder"), its = Pide(c, "Items", BindingFlags.InvokeMethod); int n = (int)Pide(its, "Count", BindingFlags.GetProperty); List<Cosa> r = new List<Cosa>();
                for (int i = 0; i < n; i++) { object x = Pide(its, "Item", BindingFlags.InvokeMethod, i); string nom = Pide(x, "Name", BindingFlags.GetProperty) as string, id = Pide(x, "Path", BindingFlags.GetProperty) as string; if (!string.IsNullOrEmpty(nom) && !string.IsNullOrEmpty(id) && id.IndexOf("://") < 0 && !r.Exists(y => y.n == nom)) r.Add(new Cosa { n = nom, id = id, clave = Llana(nom) }); } programas = r;
            } catch (Exception x) { registra(x); }
        }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start();
    }
    static object Pide(object o, string m, BindingFlags b, params object[] a) { return o.GetType().InvokeMember(m, b, null, o, a); }
    public static string Llana(string s) { StringBuilder b = new StringBuilder(); foreach (char c in s.Normalize(NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(char.ToLowerInvariant(c)); return b.ToString(); }
    // empieza igual, empieza una palabra, está adentro, o son las iniciales
    public static int Puntos(string t, string b) {
        if (b == "") return 0; if (t == b) return 5; if (t.StartsWith(b)) return 4; if (t.IndexOf(" " + b) >= 0) return 3; if (t.IndexOf(b) >= 0) return 2; StringBuilder i = new StringBuilder(); foreach (string p in t.Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries)) i.Append(p[0]); return b.Length > 1 && i.ToString().StartsWith(b) ? 2 : 0;
    }
    // con todo es el menú de Inicio: la lista completa de programas y los botones de apagado
    public Lanzador(Func<int, int, Rectangle> donde, List<Cosa> ventanas, Action<string> abrir, Action<Exception> registra, bool quieta, bool todo) {
        this.donde = donde; this.todo = todo; this.ventanas = ventanas; this.abrir = abrir; this.registra = registra; this.quieta = quieta; using (Graphics g = CreateGraphics()) e = g.DpiX / 96f;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Text = "Solapita, buscar"; AutoScaleMode = AutoScaleMode.None; DoubleBuffered = true; KeyPreview = true; BackColor = os ? Color.FromArgb(27, 33, 38) : Color.FromArgb(238, 242, 245);
        q.BorderStyle = BorderStyle.None; q.Font = new Font("Segoe UI", 16 * e, FontStyle.Regular, GraphicsUnit.Pixel); q.BackColor = os ? Color.FromArgb(40, 49, 55) : Color.White; q.ForeColor = os ? Color.FromArgb(233, 237, 239) : Color.FromArgb(26, 34, 40); q.Bounds = new Rectangle((int)(54 * e), (int)(20 * e), (int)((An - 76) * e), (int)(26 * e)); q.MaxLength = 120; q.AccessibleName = Idi.T("Buscar"); Controls.Add(q);
        q.TextChanged += delegate { va = corre = 0; Buscar(); }; MouseWheel += delegate(object o, MouseEventArgs m) { Correr(corre + (m.Delta > 0 ? -3 : 3)); }; KeyDown += delegate(object o, KeyEventArgs k) { if (k.KeyCode == Keys.Escape) Close(); else if (k.KeyCode == Keys.Down) { va = l.Count == 0 ? 0 : (va + 1) % l.Count; Seguir(); } else if (k.KeyCode == Keys.Up) { va = l.Count == 0 ? 0 : (va + l.Count - 1) % l.Count; Seguir(); } else if (k.KeyCode == Keys.Enter) Elegir(va); else return; k.Handled = k.SuppressKeyPress = true; };
        MouseMove += delegate(object o, MouseEventArgs m) { int i = Cual(m.Y); Cursor = i < 0 && !EnApagar(m.Location) ? Cursors.Default : Cursors.Hand; if (i >= 0 && i != va) { va = i; Invalidate(); } }; MouseUp += delegate(object o, MouseEventArgs m) { int i = Cual(m.Y); if (i >= 0) Elegir(i); else if (EnApagar(m.Location)) Apagado(); };
        if (!quieta) Deactivate += delegate { if (menu == null) Close(); }; System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 250 }; int habia = programas == null ? -1 : programas.Count; t.Tick += delegate { if (programas != null && programas.Count != habia) { habia = programas.Count; Buscar(); } }; t.Start(); FormClosed += delegate { t.Dispose(); q.Font.Dispose(); }; Leer(registra); Buscar();
    }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x80; c.ClassStyle |= 0x20000; return c; } }
    protected override void OnHandleCreated(EventArgs a) { base.OnHandleCreated(a); int r = 2; DwmSetWindowAttribute(Handle, 33, ref r, 4); }
    protected override void OnShown(EventArgs a) { base.OnShown(a); if (!quieta) { SetForegroundWindow(Handle); Activate(); } q.Focus(); }
    int Cual(int y) { float k = y / e - Arriba; int i = k < 0 ? -1 : (int)(k / Fila); return i < 0 || i >= Ver || i + corre >= l.Count ? -1 : i + corre; }
    void Correr(int n) { n = Math.Max(0, Math.Min(Math.Max(0, l.Count - Ver), n)); if (n != corre) { corre = n; Invalidate(); } }
    void Seguir() { if (va < corre) corre = va; else if (va >= corre + Ver) corre = va - Ver + 1; Invalidate(); }
    bool EnApagar(Point p) { return todo && p.Y > Height - (Pie - 2) * e && p.X > Width - 130 * e; }
    ContextMenuStrip menu; void Apagado() {
        menu = Inferior.Menu(); Action<string, Action> uno = (n, a) => menu.Items.Add(Idi.T(n), null, delegate { Close(); try { if (!quieta) a(); } catch (Exception x) { registra(x); } });
        uno("Bloquear", () => LockWorkStation()); uno("Suspender", () => Application.SetSuspendState(PowerState.Suspend, false, false)); uno("Reiniciar la PC", () => Sistema("/r /t 0")); uno("Apagar", () => Sistema("/s /t 0"));
        foreach (ToolStripItem i in menu.Items) { i.ForeColor = menu.ForeColor; i.Padding = new Padding(4, 4, 10, 4); } ContextMenuStrip c = menu; c.Closed += delegate { menu = null; BeginInvoke((Action)c.Dispose); }; c.Show(this, new Point(Width - (int)(10 * e), Height - (int)(Pie * e)), ToolStripDropDownDirection.AboveLeft);
    }
    static void Sistema(string a) { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("shutdown.exe", a) { UseShellExecute = false, CreateNoWindow = true }).Dispose(); }
    void Elegir(int i) { if (i < 0 || i >= l.Count) return; Cosa c = l[i]; Close(); try { if (c.abre != null) c.abre(); else abrir("shell:AppsFolder\\" + c.id); } catch (Exception x) { registra(x); } }
    void Buscar() {
        string t = q.Text.Trim(), b = Llana(t); List<Cosa> r = new List<Cosa>();
        if (b == "" && todo) { if (programas != null) { r.AddRange(programas); r.Sort((x, y) => string.Compare(x.n, y.n, StringComparison.CurrentCultureIgnoreCase)); } }
        else if (b == "") foreach (Cosa c in ventanas) { if (r.Count < 8) r.Add(c); }
        else {
            List<KeyValuePair<int, Cosa>> p = new List<KeyValuePair<int, Cosa>>(); foreach (Cosa c in ventanas) { int k = Puntos(Llana(c.n), b); if (k > 1) p.Add(new KeyValuePair<int, Cosa>(k * 10 + 1, c)); } if (programas != null) foreach (Cosa c in programas) { int k = Puntos(c.clave, b); if (k > 1) p.Add(new KeyValuePair<int, Cosa>(k * 10 + 2, c)); }
            p.Sort((x, y) => { int k = y.Key.CompareTo(x.Key); return k != 0 ? k : x.Value.n.Length != y.Value.n.Length ? x.Value.n.Length.CompareTo(y.Value.n.Length) : string.Compare(x.Value.n, y.Value.n, StringComparison.CurrentCultureIgnoreCase); }); foreach (KeyValuePair<int, Cosa> c in p) if (r.Count < 6) r.Add(c.Value);
            r.Add(new Cosa { n = Idi.T("Buscar \"{0}\" en la web", t), letra = 'w', abre = delegate { abrir("https://www.google.com/search?q=" + Uri.EscapeDataString(t)); } }); r.Add(new Cosa { n = Idi.T("Buscar \"{0}\" en mis archivos", t), letra = 'a', abre = delegate { abrir("search-ms:query=" + Uri.EscapeDataString(t) + "&crumb=location:" + Uri.EscapeDataString(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))); } });
        }
        l = r; if (va >= l.Count) va = 0; corre = Math.Max(0, Math.Min(corre, l.Count - Ver)); int W = (int)(An * e), H = (int)((Arriba + (todo ? Ver : Math.Max(1, Math.Min(Ver, l.Count))) * Fila + Bo + Pie) * e); Bounds = donde(W, H); Invalidate();
    }
    Bitmap Icono(Cosa c) { string k = c.id != "" ? c.id : c.dice; Bitmap b; if (k == "") return null; if (!iconos.TryGetValue(k, out b)) { b = c.id != "" ? Inferior.DeWindows("shell:AppsFolder\\" + c.id, (int)(28 * e)) : null; iconos[k] = b; } return b; }
    public Func<Cosa, Bitmap> IconoDe;
    protected override void OnPaint(PaintEventArgs a) { base.OnPaint(a); Dibujar(a.Graphics); }
    public void Foto(string f) { using (Bitmap b = new Bitmap(Width, Height)) { using (Graphics g = Graphics.FromImage(b)) { g.Clear(BackColor); Dibujar(g); using (SolidBrush s = new SolidBrush(q.ForeColor)) g.DrawString(q.Text, q.Font, s, q.Left - 3, q.Top); } b.Save(f); } }
    public void Escribir(string t) { q.Text = t; }
    public string Describir() { StringBuilder b = new StringBuilder(); foreach (Cosa c in l) b.Append(c.n).Append(';').Append(c.h != IntPtr.Zero ? "ventana" : c.id != "" ? "programa" : "otro").Append(';').Append(Imagen(c) != null).Append('\n'); return b.ToString(); }
    Bitmap Imagen(Cosa c) { return c.h != IntPtr.Zero && IconoDe != null ? IconoDe(c) : Icono(c); }
    void Dibujar(Graphics g) {
        g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.InterpolationMode = InterpolationMode.HighQualityBicubic; Color suave = os ? Color.FromArgb(160, 172, 180) : Color.FromArgb(80, 94, 104), pasa = os ? Color.FromArgb(46, 56, 63) : Color.FromArgb(217, 226, 231);
        using (GraphicsPath p = Inferior.Redondo(new RectangleF(Bo * e, Bo * e, (An - 2 * Bo) * e, 44 * e), 10 * e)) using (SolidBrush b = new SolidBrush(q.BackColor)) g.FillPath(b, p); Lupa(g, 24 * e, 23 * e, 18 * e, suave);
        using (Font f = new Font("Segoe UI", 14 * e, FontStyle.Regular, GraphicsUnit.Pixel)) using (Font fc = new Font("Segoe UI", 12 * e, FontStyle.Regular, GraphicsUnit.Pixel)) using (SolidBrush ti = new SolidBrush(q.ForeColor)) using (SolidBrush su = new SolidBrush(suave)) using (StringFormat c = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap }) using (StringFormat d = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) {
            if (l.Count == 0) g.DrawString(Idi.T("Escribí el nombre de un programa"), f, su, new RectangleF(24 * e, Arriba * e, (An - 48) * e, Fila * e), c);
            if (l.Count > Ver) { float al = Ver * Fila * e, h = Math.Max(30 * e, al * Ver / l.Count), y = Arriba * e + (al - h) * corre / (l.Count - Ver); using (GraphicsPath p = Inferior.Redondo(new RectangleF((An - 7) * e, y, 4 * e, h), 2 * e)) using (SolidBrush b = new SolidBrush(pasa)) g.FillPath(b, p); }
            if (todo) { using (Pen p = new Pen(pasa, 1)) g.DrawLine(p, 16 * e, Height - Pie * e, (An - 16) * e, Height - Pie * e); g.DrawString(Environment.UserName, f, ti, new RectangleF(20 * e, Height - Pie * e, 200 * e, Pie * e), c); g.DrawString(Idi.T("Apagar"), f, su, new RectangleF(0, Height - Pie * e, (An - 20) * e, Pie * e), d); float a = g.MeasureString(Idi.T("Apagar"), f).Width, px = (An - 20) * e - a - 20 * e, py = Height - Pie / 2f * e; using (Pen p = new Pen(suave, 1.7f * e) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { g.DrawArc(p, px, py - 7 * e, 14 * e, 14 * e, -55, 290); g.DrawLine(p, px + 7 * e, py - 9 * e, px + 7 * e, py - 2 * e); } }
            for (int i = corre; i < Math.Min(l.Count, corre + Ver); i++) {
                Cosa x = l[i]; RectangleF z = new RectangleF(Bo * e, (Arriba + (i - corre) * Fila) * e, (An - 2 * Bo) * e, (Fila - 2) * e); if (i == va) using (GraphicsPath p = Inferior.Redondo(z, 9 * e)) using (SolidBrush b = new SolidBrush(pasa)) g.FillPath(b, p);
                Bitmap ic = Imagen(x); float t = 26 * e; RectangleF r = new RectangleF((float)Math.Round(z.X + 10 * e), (float)Math.Round(z.Y + (z.Height - t) / 2), t, t); if (ic != null) g.DrawImage(ic, r); else if (x.letra == 'a') Carpeta(g, r.X + 3 * e, r.Y + 3 * e, 20 * e, suave); else if (x.letra == 'w') Lupa(g, r.X + 4 * e, r.Y + 4 * e, 18 * e, suave);
                string dice = todo && q.Text.Trim() == "" ? "" : x.h != IntPtr.Zero ? Idi.T("Abierta") : x.id != "" ? Idi.T("Programa") : ""; g.DrawString(x.n, f, ti, new RectangleF(z.X + 48 * e, z.Y, z.Width - (dice == "" ? 60 : 130) * e, z.Height), c); g.DrawString(dice, fc, su, new RectangleF(z.X, z.Y, z.Width - 12 * e, z.Height), d);
            }
        }
    }
    static void Lupa(Graphics g, float x, float y, float t, Color c) { GraphicsState s = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(t / 24, t / 24); using (Pen p = new Pen(c, 2) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { g.DrawEllipse(p, 4.5f, 4.5f, 13, 13); g.DrawLine(p, 16, 16, 20.5f, 20.5f); } g.Restore(s); }
    static void Carpeta(Graphics g, float x, float y, float t, Color c) { GraphicsState s = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(t / 24, t / 24); using (Pen p = new Pen(c, 1.8f) { LineJoin = LineJoin.Round }) g.DrawPolygon(p, new[] { new PointF(3, 6), new PointF(9, 6), new PointF(11, 8.5f), new PointF(21, 8.5f), new PointF(21, 19), new PointF(3, 19) }); g.Restore(s); }
    [DllImport("user32.dll")] static extern bool LockWorkStation();
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
}
