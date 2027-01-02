// Inicio y buscador de Solapita: programas fijados, recientes, ventanas abiertas, archivos, ajustes de Windows y la web
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

class Lanzador : Form {
    public class Cosa { public string n = "", id = "", dice = "", clave = "", ruta = "", sub = ""; public bool carpeta; public IntPtr h; public Action abre; public char letra; public DateTime cuando; public string icono = ""; }
    class Celda { public RectangleF r; public Cosa c; public int i; public bool grilla; } class Titulo { public string t; public float y; public string der = ""; }
    static List<Cosa> programas; static DateTime leidos; static readonly Dictionary<string, Bitmap> iconos = new Dictionary<string, Bitmap>();
    // los fijados de Inicio se guardan por su identificador de Windows
    public static string Archivo = ""; static List<string> fijados; public Action Configurar; public Action<Cosa> ALaBarra; public Func<Cosa, Bitmap> IconoDe;
    readonly TextBox q = new TextBox(); readonly float e; List<Cosa> l = new List<Cosa>(), archivos = new List<Cosa>(), recientes = new List<Cosa>(); List<Celda> celdas = new List<Celda>(); List<Titulo> titulos = new List<Titulo>(); int va, alto, vuelta; string pes = ""; readonly bool todo, quieta, os = Solapita.Oscuro();
    readonly Func<int, int, Rectangle> donde; readonly List<Cosa> ventanas; readonly Action<string> abrir; readonly Action<Exception> registra; readonly System.Windows.Forms.Timer espera = new System.Windows.Forms.Timer { Interval = 180 };
    const int Arriba = 62, Fila = 44, Bo = 10, Ti = 34, Cu = 82, Col = 6, Co = 154; bool Costado { get { return ConPes && Mi.lugar != "arriba"; } } int An { get { return todo ? Costado ? 560 + Co : 560 : 440; } } int Bl { get { return Costado ? Bo + Co : Bo; } } int Pie { get { return todo ? 52 : 0; } } bool Casa { get { return todo && pes == "" && q.Text.Trim() == ""; } } bool Lista { get { return todo && pes != "" && q.Text.Trim() == ""; } } bool Cuadros { get { return (Lista || Casa) && Mi.cuadros; } } static MenuInicio Mi { get { return MenuInicio.Actual; } } bool ConPes { get { return todo && Mi.pestanas; } } float AltoPes;
    float AltoInicio { get { return Math.Min(600, Screen.PrimaryScreen.Bounds.Height / e - 130); } }
    // lo que se desplaza: desde los filtros hasta el pie. corrido es dónde está ahora; meta, adónde va
    float corrido, meta, largo; System.Windows.Forms.Timer desliza; DateTime paso; bool tira; float tiraEn; float AreaY { get { return Arriba + (ConChips ? 36 : AltoPes) - 2; } } float AreaH { get { return alto / e - Pie - AreaY - (todo ? 1 : 0); } } float Tope { get { return todo ? Math.Max(0, largo + Bo - (AreaY + AreaH)) : 0; } } float Va { get { return (float)Math.Round(corrido * e); } }
    // la lista se arma aparte: la primera vez tarda un poco y no tiene que frenar nada
    public static void Leer(Action<Exception> registra) {
        if (programas != null && DateTime.UtcNow - leidos < TimeSpan.FromMinutes(5)) return; leidos = DateTime.UtcNow;
        Thread t = new Thread(delegate() {
            try {
                object s = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); object c = Pide(s, "NameSpace", BindingFlags.InvokeMethod, "shell:AppsFolder"), its = Pide(c, "Items", BindingFlags.InvokeMethod); int n = (int)Pide(its, "Count", BindingFlags.GetProperty); List<Cosa> r = new List<Cosa>();
                for (int i = 0; i < n; i++) { object x = Pide(its, "Item", BindingFlags.InvokeMethod, i); string nom = Pide(x, "Name", BindingFlags.GetProperty) as string, id = Pide(x, "Path", BindingFlags.GetProperty) as string; if (!string.IsNullOrEmpty(nom) && !string.IsNullOrEmpty(id) && (id.IndexOf("://") < 0 || MenuInicio.EsJuego(id)) && !r.Exists(y => y.n == nom)) r.Add(new Cosa { n = nom, id = id, clave = Llana(nom) }); } Fechar(r); programas = r;
            } catch (Exception x) { registra(x); }
        }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start();
    }
    // cuándo se instaló cada uno, por la fecha de su acceso en el menú de Windows
    static void Fechar(List<Cosa> r) {
        Dictionary<string, FileInfo> d = new Dictionary<string, FileInfo>(StringComparer.OrdinalIgnoreCase); foreach (Environment.SpecialFolder s in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms }) try { string c = Environment.GetFolderPath(s); if (Directory.Exists(c)) foreach (string p in new[] { "*.lnk", "*.url" }) foreach (FileInfo a in new DirectoryInfo(c).GetFiles(p, SearchOption.AllDirectories)) d[Path.GetFileNameWithoutExtension(a.Name)] = a; } catch (Exception) { } // una carpeta sin permiso no frena al resto
        FileInfo f; foreach (Cosa c in r) if (d.TryGetValue(c.n, out f)) { c.cuando = f.CreationTime; if (c.id.IndexOf("://") > 0) c.icono = f.FullName; } // el ícono de un juego de Steam está en su acceso
    }
    public static Dictionary<string, int> PorCategoria() { Dictionary<string, int> d = new Dictionary<string, int>(); List<Cosa> l = programas; if (l != null) foreach (Cosa c in l) if (!Mi.Tapa(c.id)) { string k = Mi.De(c.n, c.id); int n; d.TryGetValue(k, out n); d[k] = n + 1; } return d; }
    // cada uno en su orden: por nombre, los que más se abren desde acá, o los últimos instalados
    static void Acomodar(List<Cosa> r) { string o = Mi.orden; r.Sort((x, y) => { int k = o == "uso" ? MenuInicio.Veces(y.id).CompareTo(MenuInicio.Veces(x.id)) : o == "nuevo" ? y.cuando.CompareTo(x.cuando) : 0; return k != 0 ? k : string.Compare(x.n, y.n, StringComparison.CurrentCultureIgnoreCase); }); }
    public static Dictionary<string, Cosa> PorId() { Dictionary<string, Cosa> d = new Dictionary<string, Cosa>(); List<Cosa> l = programas; if (l != null) foreach (Cosa c in l) d[c.id] = c; return d; }
    static object Pide(object o, string m, BindingFlags b, params object[] a) { return o.GetType().InvokeMember(m, b, null, o, a); }
    public static string Llana(string s) { StringBuilder b = new StringBuilder(); foreach (char c in s.Normalize(NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(char.ToLowerInvariant(c)); return b.ToString(); }
    // empieza igual, empieza una palabra, está adentro, o son las iniciales
    public static int Puntos(string t, string b) {
        if (b == "") return 0; if (t == b) return 5; if (t.StartsWith(b)) return 4; if (t.IndexOf(" " + b) >= 0) return 3; if (t.IndexOf(b) >= 0) return 2; StringBuilder i = new StringBuilder(); foreach (string p in t.Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries)) i.Append(p[0]); return b.Length > 1 && i.ToString().StartsWith(b) ? 2 : 0;
    }
    static readonly string[] Conocidos = { "WhatsApp", "MSEdge", "Chrome", "308046B0AF4A39CB", "Spotify", "Discord", "TelegramDesktop", "Valve.Steam", "WINWORD", "EXCEL", "POWERPNT", "OUTLOOK", "WindowsCalculator", "VisualStudioCode", "Microsoft.Paint", "Windows.Photos", "immersivecontrolpanel", "WindowsNotepad" };
    List<Cosa> Fijos() {
        List<Cosa> r = new List<Cosa>(); if (programas == null) return r;
        if (fijados == null) { try { if (Archivo != "" && File.Exists(Archivo)) fijados = new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<List<string>>(File.ReadAllText(Archivo)); } catch (Exception x) { registra(x); } if (fijados == null) { fijados = new List<string>(); foreach (string k in Conocidos) { Cosa c = programas.Find(p => p.id.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0); if (c != null && fijados.Count < 18 && !fijados.Contains(c.id)) fijados.Add(c.id); } } }
        foreach (string id in fijados) { Cosa c = programas.Find(p => p.id == id); if (c != null && r.Count < 24 && !Mi.Tapa(id)) r.Add(c); } return r;
    }
    static string Breve(string n) { foreach (string p in new[] { "Microsoft ", "Google ", "Mozilla " }) if (n.Length > 11 && n.StartsWith(p) && n.Length - p.Length > 2) n = n.Substring(p.Length); int k = n.IndexOf(" ("); return k > 2 ? n.Substring(0, k) : n; }
    void GuardarFijos() { if (Archivo != "") try { File.WriteAllText(Archivo, new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(fijados)); } catch (Exception x) { registra(x); } Buscar(); }
    static string Hace(DateTime d) { TimeSpan t = DateTime.Now - d; return t.TotalMinutes < 60 ? Idi.T("Hace {0} min", Math.Max(1, (int)t.TotalMinutes)) : d.Date == DateTime.Today ? Idi.T("Hoy") + ", " + Idi.Hora(d) : d.Date == DateTime.Today.AddDays(-1) ? Idi.T("Ayer") : Idi.T("Hace {0} días", (int)(DateTime.Today - d.Date).TotalDays); }
    // programas instalados hace poco y, si Windows tiene prendidos los recientes, los últimos archivos. Solo nombres y fechas: no abre nada
    void LeerRecientes() {
        List<Cosa> r = new List<Cosa>(); if (programas == null) return; try {
            object v = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_TrackDocs", 1);
            if (Mi.recientes && !quieta && !(v is int && (int)v == 0)) { List<FileInfo> f = new List<FileInfo>(new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.Recent)).GetFiles("*.lnk")); f.Sort((a, b) => b.LastWriteTime.CompareTo(a.LastWriteTime)); foreach (FileInfo a in f) { string n = Path.GetFileNameWithoutExtension(a.Name); if (r.Count < 3 && Path.GetExtension(n).Length > 1 && !Mi.Tapa(a.FullName)) r.Add(new Cosa { n = n, ruta = a.FullName, sub = Hace(a.LastWriteTime) }); } }
            List<KeyValuePair<DateTime, Cosa>> i = new List<KeyValuePair<DateTime, Cosa>>(); if (Mi.nuevos) foreach (Cosa c in programas) if (DateTime.Now - c.cuando < TimeSpan.FromDays(7) && !Mi.Tapa(c.id)) i.Add(new KeyValuePair<DateTime, Cosa>(c.cuando, c));
            i.Sort((a, b) => b.Key.CompareTo(a.Key)); foreach (KeyValuePair<DateTime, Cosa> c in i) if (r.Count < 3) r.Add(new Cosa { n = c.Value.n, id = c.Value.id, icono = c.Value.icono, sub = Idi.T("Recién instalado") });
        } catch (Exception x) { registra(x); } recientes = r;
    }
    // ajustes de Windows por su nombre de todos los días
    // la foto y el nombre que Windows muestra en la pantalla de bloqueo
    public static string NombreCuenta = ""; static string nombre; static Bitmap cara; int sobreZ; float AnchoNombre = 60; readonly ToolTip pista = new Pista();
    static void LeerCuenta() {
        if (nombre != null) return; nombre = Environment.UserName; try {
            string sid = System.Security.Principal.WindowsIdentity.GetCurrent().User.Value; using (Microsoft.Win32.RegistryKey m = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry64)) {
                using (Microsoft.Win32.RegistryKey k = m.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\AccountPicture\Users\" + sid)) foreach (string q in new[] { "Image192", "Image96", "Image448" }) { string f = k == null ? null : k.GetValue(q) as string; if (cara == null && !string.IsNullOrEmpty(f) && File.Exists(f)) using (Image i = Image.FromStream(new MemoryStream(File.ReadAllBytes(f)))) cara = new Bitmap(i); }
            }
        } catch (Exception) { } // sin permiso o sin foto: queda la inicial
    }
    static readonly string[][] Ajustes = { new[] { "Bluetooth", "bluetooth", "auriculares headphones fones" }, new[] { "Pantalla", "display", "monitor resolucion brillo display brightness tela" }, new[] { "Sonido", "sound", "audio volumen parlantes sound speaker som" }, new[] { "Red e internet", "network", "wifi internet network rede" }, new[] { "Actualizaciones de Windows", "windowsupdate", "update atualizacoes" }, new[] { "Aplicaciones instaladas", "appsfeatures", "desinstalar programas uninstall apps" }, new[] { "Impresoras", "printers", "escaner printer scanner impressoras" }, new[] { "Mouse", "mousetouchpad", "cursor puntero raton" }, new[] { "Teclado e idioma", "regionlanguage", "keyboard language idioma" }, new[] { "Energía y batería", "powersleep", "suspender power sleep battery bateria" }, new[] { "Fondo de pantalla", "personalization-background", "wallpaper tema papel" }, new[] { "Almacenamiento", "storagesense", "disco espacio storage disk armazenamento" }, new[] { "Fecha y hora", "dateandtime", "reloj date time zona" }, new[] { "Cuentas", "yourinfo", "usuario contrasena account password conta senha" } };
    // con todo es el menú de Inicio: fijados, recientes, la lista completa y los botones de apagado
    public Lanzador(Func<int, int, Rectangle> donde, List<Cosa> ventanas, Action<string> abrir, Action<Exception> registra, bool quieta, bool todo) {
        this.donde = donde; this.todo = todo; this.ventanas = ventanas; this.abrir = abrir; this.registra = registra; this.quieta = quieta; using (Graphics g = CreateGraphics()) e = g.DpiX / 96f;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Text = "Solapita, buscar"; AutoScaleMode = AutoScaleMode.None; DoubleBuffered = true; KeyPreview = true; BackColor = os ? Color.FromArgb(27, 33, 38) : Color.FromArgb(238, 242, 245);
        q.BorderStyle = BorderStyle.None; q.Font = new Font("Segoe UI", 16 * e, FontStyle.Regular, GraphicsUnit.Pixel); q.BackColor = os ? Color.FromArgb(40, 49, 55) : Color.White; q.ForeColor = os ? Color.FromArgb(233, 237, 239) : Color.FromArgb(26, 34, 40); q.Bounds = new Rectangle((int)(54 * e), (int)(20 * e), (int)((An - 76) * e), (int)(26 * e)); q.MaxLength = 120; q.AccessibleName = Idi.T("Buscar"); Controls.Add(q); q.HandleCreated += delegate { SendMessage(q.Handle, 0x1501, new IntPtr(1), Idi.T("Programas, archivos, ajustes o la web")); };
        q.TextChanged += delegate { va = 0; corrido = meta = 0; archivos.Clear(); vuelta++; espera.Stop(); if (q.Text.Trim().Length > 1) espera.Start(); Buscar(); }; espera.Tick += delegate { espera.Stop(); BuscarArchivos(q.Text.Trim(), vuelta); };
        MouseDown += delegate(object o, MouseEventArgs m) { int i = Cual(m.Location); RectangleF pu = Pulgar(); if (m.Button == MouseButtons.Left && pu.Height > 0 && m.X > (An - Bo) * e && m.Y > AreaY * e && m.Y < (AreaY + AreaH) * e) { tira = true; tiraEn = pu.Contains(pu.X + 1, m.Y) ? m.Y - pu.Y : pu.Height / 2; Tirar(m.Y); return; } tomada = m.Button == MouseButtons.Left && ConPes && i >= 0 && l[i].id != "" ? l[i] : null; desde = m.Location; };
        MouseWheel += delegate(object o, MouseEventArgs m) { if (ConPes && (Costado ? m.X < Bl * e && m.Y > Arriba * e : !ConChips && m.Y > Arriba * e && m.Y < (Arriba + AltoPes) * e)) { int n = Math.Max(0, Math.Min(pesSobran, desdePes + (m.Delta > 0 ? -1 : 1))); if (n != desdePes) { desdePes = n; Armar(); Invalidate(); } return; } if (!arrastra) Correr(meta - m.Delta / 120f * 92); }; KeyDown += Tecla;
        MouseMove += delegate(object o, MouseEventArgs m) { raton = m.Location; if (tira) { Tirar(m.Y); return; } if (tomada != null && (arrastra || Math.Abs(m.X - desde.X) + Math.Abs(m.Y - desde.Y) > 10 * e)) { arrastra = true; dedo = m.Location; Cursor = Cursors.Hand; Invalidate(); return; } string sp = EnPes(m.Location); if (sp != sobrePes) { sobrePes = sp; pista.Hide(this); if (sp != null && !Costado && sp != pes) pista.Show(NombrePes(sp), this, m.X - (int)(10 * e), (int)((Arriba + 40) * e), 2500); Invalidate(); } int i = Cual(m.Location); Cursor = i < 0 && Zona(m.Location) == 0 && sp == null && !chips.Exists(c => c.Key.Contains(m.Location)) ? Cursors.Default : Cursors.Hand; int z = Zona(m.Location); if (z != sobreZ) { sobreZ = z; pista.Hide(this); string dz = z == 1 ? "Apagar" : z == 2 ? "Configuración de Solapita" : z == 4 ? "Tu cuenta de Windows" : z == 5 ? "Configuración de Windows" : ""; if (dz != "") pista.Show(Idi.T(dz), this, Math.Max(0, m.X - (int)(20 * e)), alto - (int)((Pie + 30) * e), 3000); Invalidate(); } if (i >= 0 && i != va) { va = i; Invalidate(); } };
        MouseUp += delegate(object o, MouseEventArgs m) { if (tira) { tira = false; Invalidate(); return; } bool iba = arrastra; Cosa t0 = tomada; arrastra = false; tomada = null; string ep = EnPes(m.Location); if (iba) { Cursor = Cursors.Default; Dejar(t0, ep); return; } if (ep != null) { if (m.Button == MouseButtons.Left) { if (q.Text != "") q.Text = ""; if (ep == pes) Correr(0); Ira(ep); } else if (m.Button == MouseButtons.Right && ep != "") MenuPes(ep, m.Location); return; } int i = Cual(m.Location), z = Zona(m.Location); if (m.Button == MouseButtons.Left) foreach (KeyValuePair<RectangleF, string> c in chips) if (c.Key.Contains(m.Location)) { Elige(c.Value); return; } if (i >= 0 && m.Button == MouseButtons.Right) MenuDe(l[i], m.Location); else if (m.Button != MouseButtons.Left) return; else if (i >= 0) Elegir(i); else if (z == 1) Apagado(); else if (z == 4 || z == 5) { Close(); if (!this.quieta) try { this.abrir(z == 4 ? "ms-settings:yourinfo" : "ms-settings:"); } catch (Exception x) { this.registra(x); } } else if (z == 2) { Close(); if (Configurar != null) Configurar(); } };
        if (!quieta) Deactivate += delegate { if (menu == null && !pregunta) Close(); }; System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 250 }; int habia = programas == null ? -1 : programas.Count; t.Tick += delegate { if (programas != null && programas.Count != habia) { habia = programas.Count; if (todo) LeerRecientes(); Buscar(); } }; t.Start(); FormClosed += delegate { vuelta++; if (desliza != null) desliza.Dispose(); pista.Dispose(); espera.Dispose(); t.Dispose(); q.Font.Dispose(); }; Leer(registra); if (todo) LeerRecientes(); Buscar();
    }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x80; c.ClassStyle |= 0x20000; return c; } }
    protected override bool ProcessDialogKey(Keys k) { if ((k & Keys.KeyCode) == Keys.Tab) { Tecla(this, new KeyEventArgs(k)); return true; } return base.ProcessDialogKey(k); }
    protected override void OnHandleCreated(EventArgs a) { base.OnHandleCreated(a); int r = 2; DwmSetWindowAttribute(Handle, 33, ref r, 4); }
    protected override void OnShown(EventArgs a) { base.OnShown(a); if (!quieta) { SetForegroundWindow(Handle); Activate(); } q.Focus(); }
    void Tecla(object o, KeyEventArgs k) {
        int n = l.Count; if (k.KeyCode == Keys.Tab && !ConChips && ConPes) { List<string> ps = Pestanas(); Ira(ps[(Math.Max(0, ps.IndexOf(pes)) + (k.Shift ? ps.Count - 1 : 1)) % ps.Count]); } else if (k.KeyCode == Keys.Tab && chips.Count > 1) { int a = Math.Max(0, chips.FindIndex(c => c.Value == Solo)); Elige(chips[(a + (k.Shift ? chips.Count - 1 : 1)) % chips.Count].Value); } else if (k.KeyCode == Keys.Escape) { if (Lista) Ira(""); else Close(); } else if (k.KeyCode == Keys.Enter) Elegir(va); else if ((Casa || Cuadros) && n > 0 && k.KeyCode == Keys.Right) Ir(va + 1); else if ((Casa || Cuadros) && n > 0 && k.KeyCode == Keys.Left) Ir(va - 1); else if (k.KeyCode == Keys.Down) Saltar(1); else if (k.KeyCode == Keys.Up) Saltar(-1); else if (todo && k.KeyCode == Keys.PageDown) Correr(meta + AreaH - 60); else if (todo && k.KeyCode == Keys.PageUp) Correr(meta - AreaH + 60); else return; k.Handled = k.SuppressKeyPress = true;
    }
    void Ir(int n) { if (l.Count == 0) return; va = (n + l.Count) % l.Count; Celda c = celdas.Find(x => x.i == va); if (c != null) { float y = c.r.Y / e, h = c.r.Height / e; if (y - meta < AreaY + 30) Correr(va < Col ? 0 : y - AreaY - 30); else if (y + h - meta > AreaY + AreaH - 24) Correr(y + h - AreaY - AreaH + 24); } Invalidate(); }
    // arriba y abajo van al de la fila vecina que quede más derecho, sea cuadrícula o lista
    void Saltar(int d) {
        Celda a = celdas.Find(x => x.i == va), m = null; if (a == null) return; foreach (Celda c in celdas) { float dy = (c.r.Y - a.r.Y) * d; if (dy < 2) continue; if (m != null) { float my = (m.r.Y - a.r.Y) * d; if (dy > my + 1 || Math.Abs(dy - my) <= 1 && Math.Abs(c.r.X + c.r.Width / 2 - a.r.X - a.r.Width / 2) >= Math.Abs(m.r.X + m.r.Width / 2 - a.r.X - a.r.Width / 2)) continue; } m = c; }
        if (m != null) Ir(m.i); else if (!todo) Ir(va + d);
    }
    int Cual(Point p) { if (todo && (p.Y < AreaY * e || p.Y > (AreaY + AreaH) * e)) return -1; foreach (Celda c in celdas) if (c.r.Contains(p.X, p.Y + Va)) return c.i; return -1; }
    // 1 apagar, 2 configuración, 4 la cuenta, 5 ajustes de Windows
    int Zona(Point p) { if (!todo) return 0; float x = p.X / e, y = p.Y / e; if (y > alto / e - Pie + 2) return x > An - 56 ? 1 : x > An - 100 ? 5 : x > An - 144 ? 2 : x < AnchoNombre + 62 ? 4 : 0; return 0; }
    // se acerca a la meta frenando, al ritmo del reloj y no de los cuadros: dura lo mismo en cualquier PC
    Point raton; void Correr(float n) {
        meta = Math.Max(0, Math.Min(Tope, n)); if (Math.Abs(meta - corrido) < .5f) return; if (!Fluidez.Hay) { corrido = meta; Invalidate(); return; }
        if (desliza == null) { desliza = new System.Windows.Forms.Timer { Interval = 10 }; desliza.Tick += delegate {
            DateTime a = DateTime.UtcNow; double ms = Math.Min(50, (a - paso).TotalMilliseconds); paso = a; corrido += (meta - corrido) * (float)(1 - Math.Exp(-ms / 75)); if (Math.Abs(meta - corrido) < .4f) { corrido = meta; desliza.Stop(); int i = Cual(raton); if (i >= 0 && Bounds.Contains(Cursor.Position)) va = i; } Invalidate(); Update();
        }; } if (!desliza.Enabled) { paso = DateTime.UtcNow; desliza.Start(); }
    }
    RectangleF Pulgar() { float t = Tope; if (t <= 0) return RectangleF.Empty; float al = (AreaH - 12) * e, h = Math.Max(34 * e, al * AreaH / (AreaH + t)); return new RectangleF((An - 7) * e, (AreaY + 6) * e + (al - h) * corrido / t, 4 * e, h); }
    void Tirar(int y) { RectangleF p = Pulgar(); float al = (AreaH - 12) * e - p.Height; if (al <= 0) return; if (desliza != null) desliza.Stop(); corrido = meta = Math.Max(0, Math.Min(Tope, (y - tiraEn - (AreaY + 6) * e) / al * Tope)); Invalidate(); }
    // las pestañas: Inicio, que tiene todo, y una por categoría que tenga algo
    List<string> Pestanas() { List<string> r = new List<string> { "" }; Dictionary<string, int> n = PorCategoria(); foreach (string k in Mi.Todas()) if (n.ContainsKey(k) && !Mi.tapadas.Contains(k)) r.Add(k); return r; }
    static string NombrePes(string k) { return k == "" ? Idi.T("Inicio") : MenuInicio.Nombre(k); }
    void Ira(string k) { if (k == pes) return; pes = k; veaPes = true; va = 0; corrido = meta = 0; Buscar(); }
    void MenuPes(string k, Point p) { menu = Inferior.Menu(); ContextMenuStrip m = menu; m.Items.Add(Iconos(k)); m.Items.Add(Idi.T("Ocultar esta pestaña"), null, delegate { if (!Mi.tapadas.Contains(k)) Mi.tapadas.Add(k); if (pes == k) pes = ""; MenuInicio.Cambio(); va = 0; corrido = meta = 0; Buscar(); }); m.Items.Add(Idi.T("Ordenar y elegir pestañas"), null, delegate { Close(); if (Configurar != null) Configurar(); }); Menus.Vestir(m); m.Closed += delegate { menu = null; BeginInvoke((Action)m.Dispose); }; m.Show(this, p); }
    // dónde quedó cada pestaña; si no entran todas, la rueda del mouse las corre
    List<KeyValuePair<RectangleF, string>> lados = new List<KeyValuePair<RectangleF, string>>(); int desdePes, pesSobran; bool veaPes, arrastra; string sobrePes; Cosa tomada; Point desde, dedo;
    string EnPes(Point p) { foreach (KeyValuePair<RectangleF, string> c in lados) if (c.Key.Contains(p)) return c.Value; return null; }
    void ArmarPes() {
        lados.Clear(); AltoPes = 0; if (!ConPes) return; List<string> ps = Pestanas(); int va0 = Math.Max(0, ps.IndexOf(pes)); if (Costado) {
            float a = AltoInicio - Arriba - Pie - 8; int caben = Math.Max(1, (int)(a / 34)); float al = Math.Min(40, Math.Max(34, a / ps.Count)); pesSobran = Math.Max(0, ps.Count - caben); if (veaPes) desdePes = Math.Max(va0 - caben + 1, Math.Min(desdePes, va0)); desdePes = Math.Max(0, Math.Min(pesSobran, desdePes));
            for (int i = desdePes; i < Math.Min(ps.Count, desdePes + caben); i++) lados.Add(new KeyValuePair<RectangleF, string>(new RectangleF(Bo * e, (Arriba + 2 + (i - desdePes) * al) * e, (Co - 8) * e, (al - 3) * e), ps[i]));
        } else {
            AltoPes = 44; if (ConChips) return; float nom = Math.Min(130, Largo(NombrePes(pes)) + 16), sitio = An - 2 * Bo - 36 - nom; int caben = Math.Max(1, 1 + (int)(sitio / 34)); float an = Math.Min(40, Math.Max(34, sitio / Math.Max(1, ps.Count - 1))); pesSobran = Math.Max(0, ps.Count - caben); if (veaPes) desdePes = Math.Max(va0 - caben + 1, Math.Min(desdePes, va0)); desdePes = Math.Max(0, Math.Min(pesSobran, desdePes));
            float x = Bo; for (int i = desdePes; i < Math.Min(ps.Count, desdePes + caben); i++) { float w = ps[i] == pes ? 36 + nom : an; lados.Add(new KeyValuePair<RectangleF, string>(new RectangleF(x * e, (Arriba + 1) * e, (w - 3) * e, 34 * e), ps[i])); x += w; }
        } veaPes = false;
    }
    // soltar un programa en una pestaña lo muda; en la primera, lo fija
    void Dejar(Cosa c, string k) { if (k == null || c == null) { Invalidate(); return; } if (k == "") { Fijos(); if (fijados != null && !fijados.Contains(c.id)) fijados.Add(c.id); GuardarFijos(); } else { Mi.Llevar(c.id, k); Buscar(); } }
    public void SoltarEn(string n, string k) { Dejar(l.Find(x => x.n == n), k); } // en las pruebas
    static Bitmap Dibujito(string g0) { int t = SystemInformation.SmallIconSize.Width; Bitmap b = new Bitmap(t, t); using (Graphics g = Graphics.FromImage(b)) using (Font f = new Font("Segoe MDL2 Assets", t * .85f, FontStyle.Regular, GraphicsUnit.Pixel)) using (SolidBrush s = new SolidBrush(Solapita.Oscuro() ? Color.FromArgb(160, 172, 180) : Color.FromArgb(80, 94, 104))) using (StringFormat m = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) { g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; g.DrawString(g0, f, s, new RectangleF(0, 0, t, t), m); } return b; }
    ToolStripMenuItem Iconos(string k) { ToolStripMenuItem a = new ToolStripMenuItem(Idi.T("Cambiar el ícono")); foreach (string[] d0 in MenuInicio.Dibujos) { string[] d = d0; a.DropDownItems.Add(new ToolStripMenuItem(Idi.T(d[1]), Dibujito(d[2]), delegate { Mi.ico[k] = d[0]; MenuInicio.Cambio(); Invalidate(); })); } return a; }
    bool pregunta; void Esconder(string k, string n) { Mi.Esconder(k, n); if (todo) LeerRecientes(); Buscar(); }
    ToolStripMenuItem Mover(Cosa c) {
        ToolStripMenuItem a = new ToolStripMenuItem(Idi.T("Mover a la pestaña")); string en = Mi.De(c.n, c.id); foreach (string k0 in Mi.Todas()) { string k = k0; ToolStripMenuItem i = new ToolStripMenuItem(MenuInicio.Nombre(k), null, delegate { Mi.Llevar(c.id, k); Buscar(); }) { Checked = k == en }; a.DropDownItems.Add(i); }
        a.DropDownItems.Add(new ToolStripSeparator()); a.DropDownItems.Add(Idi.T("Pestaña nueva"), null, delegate { pregunta = true; string n; try { n = Inferior.Preguntar(Idi.T("Nombre de la pestaña"), "", 22); } finally { pregunta = false; } if (n != "" && (n = Mi.Nueva(n)) != "") Mi.Llevar(c.id, n); if (!IsDisposed) { Activate(); Buscar(); } }); return a;
    }
    ContextMenuStrip menu; void Apagado() {
        menu = Inferior.Menu(); Action<string, Action> uno = (n, a) => menu.Items.Add(Idi.T(n), null, delegate { Close(); try { if (!quieta) a(); } catch (Exception x) { registra(x); } });
        uno("Bloquear", () => LockWorkStation()); uno("Suspender", () => Application.SetSuspendState(PowerState.Suspend, false, false)); uno("Reiniciar la PC", () => Sistema("/r /t 0")); uno("Apagar", () => Sistema("/s /t 0"));
        ContextMenuStrip c = menu; Menus.Vestir(c); c.Closed += delegate { menu = null; BeginInvoke((Action)c.Dispose); }; c.Show(this, new Point(Width - (int)(10 * e), alto - (int)(Pie * e)), ToolStripDropDownDirection.AboveLeft);
    }
    static void Sistema(string a) { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("shutdown.exe", a) { UseShellExecute = false, CreateNoWindow = true }).Dispose(); }
    void MenuDe(Cosa c, Point p) {
        if (c.ruta != "" && c.sub != "") { menu = Inferior.Menu(); ContextMenuStrip n = menu; n.Items.Add(Idi.T("Abrir"), null, delegate { Elegir(l.IndexOf(c)); }); n.Items.Add(Idi.T("Abrir su carpeta"), null, delegate { Close(); if (!quieta) try { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + c.ruta + "\"").Dispose(); } catch (Exception x) { registra(x); } }); n.Items.Add(Idi.T("Copiar la ruta"), null, delegate { Papel.Poner(c.ruta); Close(); }); n.Items.Add(Idi.T("Ocultar"), null, delegate { archivos.Remove(c); Esconder(c.ruta, c.n); }); Menus.Vestir(n); n.Closed += delegate { menu = null; BeginInvoke((Action)n.Dispose); }; n.Show(this, p); return; }
        if (c.id == "") return; Fijos(); menu = Inferior.Menu(); ContextMenuStrip m = menu; int k = fijados == null ? -1 : fijados.IndexOf(c.id); m.Items.Add(Idi.T("Abrir"), null, delegate { Elegir(l.IndexOf(c)); });
        if (fijados != null) { if (k < 0) m.Items.Add(Idi.T("Fijar en Inicio"), null, delegate { fijados.Add(c.id); GuardarFijos(); }); else { if (k > 0) m.Items.Add(Idi.T("Poner primero"), null, delegate { fijados.Remove(c.id); fijados.Insert(0, c.id); GuardarFijos(); }); m.Items.Add(Idi.T("Quitar de Inicio"), null, delegate { fijados.Remove(c.id); GuardarFijos(); }); } }
        m.Items.Add(Mover(c)); if (ALaBarra != null && c.id.IndexOf("://") < 0) m.Items.Add(Idi.T("Fijar a la barra"), null, delegate { ALaBarra(c); }); m.Items.Add(Idi.T("Ocultar"), null, delegate { Esconder(c.id, c.n); }); Menus.Vestir(m); m.Closed += delegate { menu = null; BeginInvoke((Action)m.Dispose); }; m.Show(this, p);
    }
    void Elegir(int i) { if (i < 0 || i >= l.Count) return; Cosa c = l[i]; Close(); try { if (c.abre == null && c.id != "") { MenuInicio.Usos[c.id] = MenuInicio.Veces(c.id) + 1; MenuInicio.Uso(); } if (c.abre != null) c.abre(); else abrir(c.ruta != "" ? c.ruta : c.id.IndexOf("://") > 0 ? c.id : "shell:AppsFolder\\" + c.id); } catch (Exception x) { registra(x); } }
    // los archivos salen del índice de Windows, en otro hilo y por su nombre
    void BuscarArchivos(string t, int v) {
        string so = Solo == "programas" ? null : Solo; if (so == null || so == "" && !Filtro.Actual.AlgunArchivo) return; int cu = so == "" ? 5 : 9; if (quieta) { List<Filtro.Hallado> p = new List<Filtro.Hallado>(); foreach (string f in new[] { @"C:\n\Planilla de prueba.xlsx", @"C:\n\Mi planilla vieja.zip", @"C:\n\planilla.png", @"C:\n\Planillas\", @"C:\n\node_modules\planilla.txt", @"C:\n\planilla.ts", @"C:\n\planilla.tmp", @"C:\n\Viejo\planilla 2019.docx" }) { bool d = f.EndsWith("\\"); string r = f.TrimEnd('\\'); if (Path.GetFileName(r).IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0 && Filtro.Actual.Muestra(r, d, so)) p.Add(new Filtro.Hallado { ruta = r, carpeta = d, puntos = Filtro.Puntos(r, Llana(t)) }); } Filtro.Ordenar(p); Llegaron(so == "" ? Filtro.Mezclar(p) : p); return; }
        ThreadPool.QueueUserWorkItem(delegate {
            List<Filtro.Hallado> r = new List<Filtro.Hallado>(); try { r = Filtro.Actual.Buscar(t, so, cu); } catch (Exception) { } // sin índice no hay archivos acá: queda el renglón que los busca en el Explorador
            try { BeginInvoke((Action)delegate { if (v == vuelta && !IsDisposed) Llegaron(r); }); } catch (InvalidOperationException) { }
        });
    }
    void Llegaron(List<Filtro.Hallado> r) { r.RemoveAll(h => Mi.Tapa(h.ruta)); archivos = r.ConvertAll(h => new Cosa { n = Path.GetFileName(h.ruta), ruta = h.ruta, carpeta = h.carpeta, sub = (h.adentro ? Idi.T("Lo dice adentro") + " · " : "") + Path.GetFileName(Path.GetDirectoryName(h.ruta) ?? "") }); Buscar(); }
    // los filtros de arriba de los resultados: qué se ve de todo lo que hay
    static readonly string[][] Chips = { new[] { "", "Todo" }, new[] { "programas", "Programas" }, new[] { "documentos", "Documentos" }, new[] { "fotos", "Fotos y videos" }, new[] { "carpetas", "Carpetas" } }; string Solo = ""; List<KeyValuePair<RectangleF, string>> chips = new List<KeyValuePair<RectangleF, string>>(); bool ConChips { get { return q.Text.Trim() != ""; } }
    void Elige(string k) { if (k == Solo) return; Solo = k; va = 0; corrido = meta = 0; archivos.Clear(); vuelta++; if (q.Text.Trim().Length > 1) BuscarArchivos(q.Text.Trim(), vuelta); Buscar(); }
    int nf, nr;
    void Buscar() {
        string t = q.Text.Trim(), b = Llana(t); List<Cosa> r = new List<Cosa>();
        if (Casa) { r.AddRange(Fijos()); nf = r.Count; r.AddRange(recientes); nr = r.Count; List<Cosa> t0 = new List<Cosa>(); if (programas != null) foreach (Cosa c in programas) if (!Mi.Tapa(c.id)) t0.Add(c); Acomodar(t0); r.AddRange(t0); }
        else if (Lista) { if (programas != null) { foreach (Cosa c in programas) if (!Mi.Tapa(c.id) && Mi.De(c.n, c.id) == pes) r.Add(c); Acomodar(r); } }
        else if (b == "") foreach (Cosa c in ventanas) { if (r.Count < 8) r.Add(c); }
        else {
            List<KeyValuePair<int, Cosa>> p = new List<KeyValuePair<int, Cosa>>(); if (Solo == "" || Solo == "programas") foreach (Cosa c in ventanas) { int k = Puntos(Llana(c.n), b); if (k > 1) p.Add(new KeyValuePair<int, Cosa>(k * 10 + 1, c)); } if (programas != null && (Solo == "" ? Filtro.Actual.programas : Solo == "programas")) foreach (Cosa c in programas) { int k = Puntos(c.clave, b); if (k > 1 && !Mi.Tapa(c.id)) p.Add(new KeyValuePair<int, Cosa>(k * 10 + 2, c)); }
            if (Solo == "" && Filtro.Actual.ajustes) foreach (string[] a0 in Ajustes) { string[] a = a0; string n = Idi.T(a[0]); int k = Math.Max(Puntos(Llana(n), b), b.Length > 2 && (" " + a[2]).IndexOf(" " + b) >= 0 ? 3 : 0); if (k > 2) p.Add(new KeyValuePair<int, Cosa>(k * 10, new Cosa { n = n, letra = 's', sub = Idi.T("Ajuste de Windows"), abre = delegate { abrir("ms-settings:" + a[1]); } })); }
            p.Sort((x, y) => { int k = y.Key.CompareTo(x.Key); return k != 0 ? k : x.Value.n.Length != y.Value.n.Length ? x.Value.n.Length.CompareTo(y.Value.n.Length) : string.Compare(x.Value.n, y.Value.n, StringComparison.CurrentCultureIgnoreCase); }); int lleno = todo ? 6 : 7, cu = Solo == "programas" ? lleno - 1 : archivos.Count > 0 ? 3 : 6; foreach (KeyValuePair<int, Cosa> c in p) if (r.Count < cu) r.Add(c.Value); foreach (Cosa c in archivos) if (r.Count < lleno - 1) r.Add(c);
            r.Add(new Cosa { n = Idi.T("Buscar \"{0}\" en la web", t), letra = 'w', abre = delegate { abrir("https://www.google.com/search?q=" + Uri.EscapeDataString(t)); } }); r.Add(new Cosa { n = Idi.T("Buscar \"{0}\" en mis archivos", t), letra = 'a', abre = delegate { abrir("search-ms:query=" + Uri.EscapeDataString(t) + "&crumb=location:" + Uri.EscapeDataString(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))); } });
        }
        l = r; ArmarPes(); if (va >= l.Count) va = 0; float fin = Armar(); largo = fin; int W = (int)(An * e), H = (int)((todo ? AltoInicio : fin + Bo) * e); alto = H; meta = Math.Min(meta, Tope); corrido = Math.Min(corrido, Tope); Bounds = donde(W, H); Invalidate();
    }
    static float Largo(string t) { using (Font f = new Font("Segoe UI", 12, FontStyle.Regular, GraphicsUnit.Pixel)) return TextRenderer.MeasureText(t, f, Size.Empty, TextFormatFlags.NoPadding).Width; }
    // dónde va cada cosa. Devuelve hasta dónde llega
    float Armar() {
        ArmarPes();
        celdas = new List<Celda>(); titulos = new List<Titulo>(); float y = Arriba; bool busca = q.Text.Trim() != ""; chips.Clear(); if (!busca) y += AltoPes; else { float x = Bl + 2; foreach (string[] c in Chips) { if (c[0] == "fotos" && !Filtro.Actual.fotos && !Filtro.Actual.musica || c[0] == "documentos" && !Filtro.Actual.documentos || c[0] == "carpetas" && !Filtro.Actual.carpetas || c[0] == "programas" && !Filtro.Actual.programas) continue; float w = Largo(Idi.T(c[1])) + 20; chips.Add(new KeyValuePair<RectangleF, string>(new RectangleF(x * e, (y + 1) * e, w * e, 27 * e), c[0])); x += w + 5; } y += 36; }
        if (Casa || Lista) {
            int de = 0; Action<int> cuadros = h => { float an = (float)(An - Bl - Bo) / Col; for (int i = de; i < h; i++) { int k = i - de; celdas.Add(new Celda { c = l[i], i = i, grilla = true, r = new RectangleF((Bl + k % Col * an) * e, (y + k / Col * Cu) * e, an * e, (Cu - 2) * e) }); } y += (h - de + Col - 1) / Col * Cu; de = h; };
            if (Casa) {
                if (nf > 0) { titulos.Add(new Titulo { t = Idi.T("Fijados"), y = y }); y += Ti; cuadros(nf); }
                if (nr > nf) { titulos.Add(new Titulo { t = Idi.T("Recientes"), y = y }); y += Ti; float ar = (An - Bl - Bo) / 3f; for (int i = nf; i < nr; i++) celdas.Add(new Celda { c = l[i], i = i, r = new RectangleF((Bl + (i - nf) * ar) * e, y * e, ar * e, 50 * e) }); y += 56; } de = nr;
                if (l.Count > nr) { titulos.Add(new Titulo { t = Idi.T("Todos los programas"), y = y }); y += Ti; }
            }
            if (Mi.cuadros) cuadros(l.Count); else for (int i = de; i < l.Count; i++) { celdas.Add(new Celda { c = l[i], i = i, r = new RectangleF(Bl * e, y * e, (An - Bl - Bo) * e, (Fila - 2) * e) }); y += Fila; }
            return Math.Max(y, Arriba + Fila);
        }
        for (int i = 0; i < l.Count; i++) { if (busca && i == 0 && l.Count > 2) { titulos.Add(new Titulo { t = Idi.T("Mejor resultado"), y = y - 4 }); y += Ti - 6; } else if (busca && i == 1 && l.Count > 2) { titulos.Add(new Titulo { t = Idi.T("También"), y = y }); y += Ti - 4; } celdas.Add(new Celda { c = l[i], i = i, r = new RectangleF(Bl * e, y * e, (An - Bl - Bo) * e, (Fila - 2) * e) }); y += Fila; }
        return Math.Max(y, Arriba + Fila);
    }
    // si Steam se mudó de carpeta, sus accesos apuntan a un ícono que ya no está: queda el que guarda él mismo
    static Bitmap DeSteam(string id, int t) {
        System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(id, @"^steam://rungameid/(\d{1,10})$"); string s = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", "") as string; if (!m.Success || string.IsNullOrEmpty(s)) return null; string d = Path.Combine(s.Replace('/', '\\'), @"appcache\librarycache", m.Groups[1].Value); if (!Directory.Exists(d)) return null;
        foreach (string f in Directory.GetFiles(d, "*.jpg")) if (System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(f), "^[0-9a-f]{40}\\.jpg$")) using (Image i = Image.FromStream(new MemoryStream(File.ReadAllBytes(f)))) { Bitmap b = new Bitmap(t, t); using (Graphics g = Graphics.FromImage(b)) using (GraphicsPath p = Inferior.Redondo(new RectangleF(0, 0, t, t), t * .18f)) using (Bitmap a = new Bitmap(t, t)) { using (Graphics h = Graphics.FromImage(a)) { h.InterpolationMode = InterpolationMode.HighQualityBicubic; h.PixelOffsetMode = PixelOffsetMode.HighQuality; h.DrawImage(i, 0, 0, t, t); } g.SmoothingMode = SmoothingMode.AntiAlias; using (TextureBrush q = new TextureBrush(a)) g.FillPath(q, p); } return b; } return null;
    }
    static bool SinIcono(string url) { try { foreach (string l in File.ReadAllLines(url)) if (l.StartsWith("IconFile=", StringComparison.OrdinalIgnoreCase)) return !File.Exists(l.Substring(9).Trim()); } catch (IOException) { } return true; }
    // los íconos se traen en otro hilo mientras se desplaza: leerlos todos juntos lo trabaría
    static readonly Queue<Action> pedidos = new Queue<Action>(); static readonly HashSet<string> pidiendo = new HashSet<string>(); static Thread trae; bool ya;
    Bitmap Icono(Cosa c, int t) {
        string n = c.icono != "" ? c.icono : c.ruta != "" ? c.ruta : c.id != "" ? "shell:AppsFolder\\" + c.id : "", k = n + "|" + t; Bitmap b; if (n == "") return null; lock (iconos) if (iconos.TryGetValue(k, out b)) return b;
        Func<Bitmap> lee = () => { try { return (c.icono != "" && SinIcono(c.icono) ? DeSteam(c.id, t) : null) ?? Inferior.DeWindows(n, t); } catch (Exception) { return null; } }; if (ya) { b = lee(); lock (iconos) iconos[k] = b; return b; }
        lock (pedidos) {
            if (!pidiendo.Add(k)) return null; pedidos.Enqueue(delegate { Bitmap x = lee(); lock (iconos) iconos[k] = x; lock (pedidos) pidiendo.Remove(k); try { if (!IsDisposed && IsHandleCreated) BeginInvoke((Action)delegate { if (!IsDisposed) Invalidate(); }); } catch (InvalidOperationException) { } });
            if (trae == null) { trae = new Thread(delegate() { while (true) { Action a; lock (pedidos) { if (pedidos.Count == 0) { trae = null; return; } a = pedidos.Dequeue(); } a(); } }) { IsBackground = true }; trae.SetApartmentState(ApartmentState.STA); trae.Start(); }
        } return null;
    }
    bool Falta(Cosa c, int t) { lock (pedidos) return pidiendo.Contains((c.icono != "" ? c.icono : c.ruta != "" ? c.ruta : "shell:AppsFolder\\" + c.id) + "|" + t); }
    Bitmap Imagen(Cosa c, int t) { return c.h != IntPtr.Zero && IconoDe != null ? IconoDe(c) : Icono(c, t); }
    protected override void OnPaint(PaintEventArgs a) { cuadrosHechos++; base.OnPaint(a); Dibujar(a.Graphics); }
    public void Foto(string f) { ya = true; using (Bitmap b = new Bitmap(Width, Height)) { using (Graphics g = Graphics.FromImage(b)) { g.Clear(BackColor); Dibujar(g); using (SolidBrush s = new SolidBrush(q.ForeColor)) g.DrawString(q.Text, q.Font, s, q.Left - 3, q.Top); } b.Save(f); } ya = false; }
    public void Escribir(string t) { if (t.StartsWith("#")) { Elige(t.Substring(1)); return; } if (t.StartsWith("~")) { Correr(float.Parse(t.Substring(1), CultureInfo.InvariantCulture)); return; } if (t.StartsWith("@")) { q.Text = ""; Ira(t.Substring(1)); return; } if (t.StartsWith("-")) { Cosa c = l.Find(x => x.n == t.Substring(1)); if (c != null) Esconder(c.id, c.n); return; } q.Text = t; if (quieta && t.Length > 1) { espera.Stop(); BuscarArchivos(t, vuelta); } }
    public string Corrido() { return string.Format(CultureInfo.InvariantCulture, "{0:0.0};{1:0.0};{2:0.0};{3};{4}", corrido, meta, Tope, cuadrosHechos, va); } int cuadrosHechos;
    public string Describir() { ya = true; StringBuilder b = new StringBuilder(); foreach (Cosa c in l) b.Append(c.n).Append(';').Append(c.h != IntPtr.Zero ? "ventana" : c.ruta != "" ? c.carpeta ? "carpeta" : "archivo" : c.id != "" ? "programa" : c.letra == 's' ? "ajuste" : "otro").Append(';').Append(c.ruta == "" && Imagen(c, (int)(28 * e)) != null).Append('\n'); ya = false; return b.ToString(); }
    void Dibujar(Graphics g) {
        g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.InterpolationMode = InterpolationMode.HighQualityBicubic; Color suave = os ? Color.FromArgb(160, 172, 180) : Color.FromArgb(80, 94, 104), pasa = os ? Color.FromArgb(46, 56, 63) : Color.FromArgb(217, 226, 231), viva = os ? Color.FromArgb(102, 194, 187) : Color.FromArgb(15, 116, 109);
        using (GraphicsPath p = Inferior.Redondo(new RectangleF(Bo * e, Bo * e, (An - 2 * Bo) * e, 44 * e), 10 * e)) using (SolidBrush b = new SolidBrush(q.BackColor)) g.FillPath(b, p); Lupa(g, 24 * e, 23 * e, 18 * e, suave);
        using (Font f = new Font("Segoe UI", 14 * e, FontStyle.Regular, GraphicsUnit.Pixel)) using (Font fc = new Font("Segoe UI", 12 * e, FontStyle.Regular, GraphicsUnit.Pixel)) using (Font ft = new Font("Segoe UI Semibold", 13 * e, FontStyle.Regular, GraphicsUnit.Pixel)) using (SolidBrush ti = new SolidBrush(q.ForeColor)) using (SolidBrush su = new SolidBrush(suave)) using (SolidBrush vi = new SolidBrush(viva)) using (StringFormat c = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap }) using (StringFormat d = new StringFormat(c) { Alignment = StringAlignment.Far }) using (StringFormat m = new StringFormat(c) { Alignment = StringAlignment.Center }) {
            if (l.Count == 0) g.DrawString(Idi.T(Lista ? "No hay programas acá" : "Escribí el nombre de un programa"), f, su, new RectangleF((Bl + 14) * e, (Arriba + (ConChips ? 0 : AltoPes)) * e, (An - Bl - 38) * e, Fila * e), c);
            foreach (KeyValuePair<RectangleF, string> k in chips) { bool si = k.Value == Solo; using (GraphicsPath p = Inferior.Redondo(k.Key, 13 * e)) using (SolidBrush b = new SolidBrush(si ? viva : q.BackColor)) g.FillPath(b, p); using (SolidBrush b = new SolidBrush(si ? BackColor : suave)) g.DrawString(Idi.T(Array.Find(Chips, c0 => c0[0] == k.Value)[1]), fc, b, k.Key, m); }
            string cae = arrastra ? EnPes(dedo) : null; if (Costado) using (Pen p = new Pen(pasa, 1)) g.DrawLine(p, (Bl - 4) * e, (Arriba + 2) * e, (Bl - 4) * e, alto - (Pie + 8) * e); using (Font fg = new Font("Segoe MDL2 Assets", 16 * e, FontStyle.Regular, GraphicsUnit.Pixel)) using (Font fs = new Font("Segoe UI", 13 * e, FontStyle.Regular, GraphicsUnit.Pixel)) foreach (KeyValuePair<RectangleF, string> k in lados) {
                bool si = k.Value == pes && !ConChips, en = cae == k.Value; RectangleF r = k.Key; if (si || en || k.Value == sobrePes) using (GraphicsPath p = Inferior.Redondo(r, 9 * e)) { using (SolidBrush b = new SolidBrush(en ? viva : pasa)) g.FillPath(b, p); } if (si && Costado && !en) using (GraphicsPath p = Inferior.Redondo(new RectangleF(r.X, r.Y + r.Height / 2 - 8 * e, 3 * e, 16 * e), 1.5f * e)) g.FillPath(vi, p);
                using (SolidBrush b = new SolidBrush(en ? BackColor : si ? viva : suave)) using (SolidBrush b2 = new SolidBrush(en ? BackColor : q.ForeColor)) { bool dice = Costado || si; g.DrawString(Mi.Glifo(k.Value), fg, b, dice ? new RectangleF(r.X + 5 * e, r.Y + 1 * e, 30 * e, r.Height) : new RectangleF(r.X, r.Y + 1 * e, r.Width, r.Height), m); if (dice) g.DrawString(NombrePes(k.Value), fs, si || en ? b2 : su, new RectangleF(r.X + 36 * e, r.Y, r.Width - 38 * e, r.Height), c); }
            }
            if (todo) {
                float y0 = alto - Pie * e, my = alto - Pie / 2f * e; using (Pen p = new Pen(pasa, 1)) g.DrawLine(p, 16 * e, y0, (An - 16) * e, y0); LeerCuenta(); string u = NombreCuenta != "" ? NombreCuenta : nombre; AnchoNombre = Math.Min(260, g.MeasureString(u, f).Width / e);
                Action<float, float> marca = (x0, w) => { using (GraphicsPath p = Inferior.Redondo(new RectangleF(x0 * e, y0 + 7 * e, w * e, (Pie - 14) * e), 9 * e)) using (SolidBrush b = new SolidBrush(pasa)) g.FillPath(b, p); }; if (sobreZ == 4) marca(10, AnchoNombre + 56); else if (sobreZ == 1) marca(An - 54, 40); else if (sobreZ == 5) marca(An - 98, 40); else if (sobreZ == 2) marca(An - 142, 40);
                RectangleF ca = new RectangleF(18 * e, my - 14 * e, 28 * e, 28 * e); if (cara != null) { using (TextureBrush b = new TextureBrush(cara, WrapMode.Clamp)) { b.TranslateTransform(ca.X, ca.Y); b.ScaleTransform(ca.Width / cara.Width, ca.Height / cara.Height); g.FillEllipse(b, ca); } } else { using (SolidBrush b = new SolidBrush(Color.FromArgb(47, 111, 106))) g.FillEllipse(b, ca); g.DrawString(u.Substring(0, 1).ToUpper(), fc, Brushes.White, ca, m); } g.DrawString(u, f, ti, new RectangleF(54 * e, y0, 264 * e, Pie * e), c);
                using (Font fg = new Font("Segoe MDL2 Assets", 17 * e, FontStyle.Regular, GraphicsUnit.Pixel)) g.DrawString("\uE713", fg, su, new RectangleF((An - 98) * e, y0 + 1 * e, 40 * e, Pie * e), m);
                using (Pen p = new Pen(suave, 1.7f * e) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { float px = (An - 41) * e; g.DrawArc(p, px, my - 7 * e, 14 * e, 14 * e, -55, 290); g.DrawLine(p, px + 7 * e, my - 9 * e, px + 7 * e, my - 2 * e); px = (An - 131) * e; g.DrawLine(p, px, my - 4 * e, px + 9 * e, my - 4 * e); g.DrawEllipse(p, px + 9 * e, my - 6.5f * e, 5 * e, 5 * e); g.DrawLine(p, px + 16 * e, my - 4 * e, px + 17 * e, my - 4 * e); g.DrawLine(p, px, my + 4 * e, px + 1 * e, my + 4 * e); g.DrawEllipse(p, px + 3 * e, my + 1.5f * e, 5 * e, 5 * e); g.DrawLine(p, px + 9 * e, my + 4 * e, px + 17 * e, my + 4 * e); }
            }
            GraphicsState todo0 = g.Save(); if (todo) { g.SetClip(new RectangleF((Bl - 2) * e, AreaY * e, (An - Bl) * e, AreaH * e)); g.TranslateTransform(0, -Va); }
            foreach (Titulo t in titulos) { RectangleF r = new RectangleF((Bl + 10) * e, t.y * e, (An - Bl - 20) * e, Ti * e); g.DrawString(t.t, ft, ti, r, c); if (t.der != "") g.DrawString(t.der + (t.der == Idi.T("Volver") ? "" : "  ›"), fc, vi, r, d); }
            foreach (Celda k in celdas) {
                Cosa x = k.c; RectangleF z = k.r; if (todo && (z.Bottom - Va < AreaY * e || z.Y - Va > (AreaY + AreaH) * e)) continue; if (k.i == va) using (GraphicsPath p = Inferior.Redondo(z, 9 * e)) using (SolidBrush b = new SolidBrush(pasa)) g.FillPath(b, p);
                float t = (k.grilla ? 34 : 26) * e; Bitmap ic = Imagen(x, (int)Math.Round((k.grilla ? 34 : 28) * e)); if (k.grilla) { if (ic != null) g.DrawImage(ic, (float)Math.Round(z.X + (z.Width - t) / 2), (float)Math.Round(z.Y + 10 * e), t, t); else if (Falta(x, (int)Math.Round(34 * e))) using (GraphicsPath p = Inferior.Redondo(new RectangleF((float)Math.Round(z.X + (z.Width - t) / 2), (float)Math.Round(z.Y + 10 * e), t, t), 9 * e)) using (SolidBrush b = new SolidBrush(q.BackColor)) g.FillPath(b, p); g.DrawString(Breve(x.n), fc, ti, new RectangleF(z.X + 3 * e, z.Y + 49 * e, z.Width - 6 * e, 22 * e), m); continue; }
                RectangleF r = new RectangleF((float)Math.Round(z.X + 10 * e), (float)Math.Round(z.Y + (z.Height - t) / 2), t, t); if (ic != null) g.DrawImage(ic, r); else if (x.letra == 'a') Carpeta(g, r.X + 3 * e, r.Y + 3 * e, 20 * e, suave); else if (x.letra == 'w') Lupa(g, r.X + 4 * e, r.Y + 4 * e, 18 * e, suave); else if (x.letra == 's') using (Font fg = new Font("Segoe MDL2 Assets", 17 * e, FontStyle.Regular, GraphicsUnit.Pixel)) g.DrawString("\uE713", fg, su, r, m);
                if (x.sub != "") { g.DrawString(x.n, f, ti, new RectangleF(z.X + 46 * e, z.Y + 3 * e, z.Width - 50 * e, z.Height / 2), c); g.DrawString(x.sub, fc, su, new RectangleF(z.X + 46 * e, z.Y + z.Height / 2 - 1 * e, z.Width - 50 * e, z.Height / 2 - 2 * e), c); continue; }
                string dice = Lista || Casa ? "" : x.h != IntPtr.Zero ? Idi.T("Abierta") : x.id != "" ? Idi.T("Programa") : ""; g.DrawString(x.n, f, ti, new RectangleF(z.X + 48 * e, z.Y, z.Width - (dice == "" ? 60 : 130) * e, z.Height), c); g.DrawString(dice, fc, su, new RectangleF(z.X, z.Y, z.Width - 12 * e, z.Height), d);
            }
            g.Restore(todo0); if (todo) {
                // se desvanece donde sigue habiendo cosas, arriba o abajo
                Action<float, bool, float> borde = (y, arriba, cu) => { int a = (int)(255 * Math.Min(1, cu / 30)); if (a < 4) return; RectangleF r = new RectangleF((Bl - 2) * e, y * e, (An - Bl - 6) * e, 30 * e); using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), arriba ? Color.FromArgb(a, BackColor) : Color.FromArgb(0, BackColor), arriba ? Color.FromArgb(0, BackColor) : Color.FromArgb(a, BackColor), 90f)) g.FillRectangle(b, r); };
                borde(AreaY, true, corrido); borde(AreaY + AreaH - 30, false, Tope - corrido); RectangleF pu = Pulgar(); if (pu.Height > 0) { bool cerca = tira || raton.X > (An - 14) * e; if (cerca) { pu.X -= 2 * e; pu.Width += 2 * e; } using (GraphicsPath p = Inferior.Redondo(pu, pu.Width / 2)) using (SolidBrush b = new SolidBrush(cerca ? suave : pasa)) g.FillPath(b, p); }
            }
            if (arrastra && tomada != null) { Bitmap ic = Imagen(tomada, (int)Math.Round(34 * e)); if (ic != null) g.DrawImage(ic, dedo.X - 17 * e, dedo.Y - 17 * e, 34 * e, 34 * e); }
        }
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, string l);
    static void Lupa(Graphics g, float x, float y, float t, Color c) { GraphicsState s = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(t / 24, t / 24); using (Pen p = new Pen(c, 2) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { g.DrawEllipse(p, 4.5f, 4.5f, 13, 13); g.DrawLine(p, 16, 16, 20.5f, 20.5f); } g.Restore(s); }
    static void Carpeta(Graphics g, float x, float y, float t, Color c) { GraphicsState s = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(t / 24, t / 24); using (Pen p = new Pen(c, 1.8f) { LineJoin = LineJoin.Round }) g.DrawPolygon(p, new[] { new PointF(3, 6), new PointF(9, 6), new PointF(11, 8.5f), new PointF(21, 8.5f), new PointF(21, 19), new PointF(3, 19) }); g.Restore(s); }
    [DllImport("user32.dll")] static extern bool LockWorkStation();
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
}
