// Barra de abajo: reemplaza a la de Windows si la persona lo elige. Programas fijados, ventanas abiertas, estado y hora
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

// la barra de Windows no se borra: se esconde, y vuelve siempre, aunque Solapita se cierre mal
static class BarraWindows {
    [StructLayout(LayoutKind.Sequential)] public struct Dato { public int cb; public IntPtr h; public uint mensaje, borde; public int l, t, r, b; public IntPtr p; }
    [DllImport("shell32.dll")] public static extern IntPtr SHAppBarMessage(uint m, ref Dato d);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr d, string c, string t);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    // la de verdad tiene adentro el sector de los íconos; la que pone Solapita para recibirlos, no
    public static IntPtr Ventana { get { IntPtr h = IntPtr.Zero; for (int i = 0; i < 9 && (h = FindWindowEx(IntPtr.Zero, h, "Shell_TrayWnd", null)) != IntPtr.Zero; i++) if (FindWindowEx(h, IntPtr.Zero, "TrayNotifyWnd", null) != IntPtr.Zero) return h; return IntPtr.Zero; } }
    public static bool SeVe { get { IntPtr h = Ventana; return h != IntPtr.Zero && IsWindowVisible(h); } }
    public static int Estado() { Dato d = new Dato(); d.cb = Marshal.SizeOf(d); return (int)SHAppBarMessage(4, ref d); }
    static void PonerEstado(int v) { Dato d = new Dato(); d.cb = Marshal.SizeOf(d); d.h = Ventana; d.p = new IntPtr(v); Bandeja.Pedir(10, ref d); }
    // en ocultar automáticamente no reserva lugar; además se esconde la ventana
    public static void Sacar() { if ((Estado() & 1) == 0) PonerEstado(1); Tapar(); }
    public static void Tapar() { IntPtr h = Ventana; if (h != IntPtr.Zero) ShowWindow(h, 0); }
    public static void Asomar() { IntPtr h = Ventana; if (h != IntPtr.Zero) ShowWindow(h, 5); }
    // dónde abre Inicio: 0 a la izquierda, 1 al centro. Windows lo toma de este ajuste, y se devuelve al volver
    const string Ajuste = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    public static int Alineada() { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Ajuste)) { object v = k == null ? null : k.GetValue("TaskbarAl"); return v is int ? (int)v : Environment.OSVersion.Version.Build >= 22000 ? 1 : 0; } }
    public static void Alinear(int v) { if (v == Alineada() || Environment.OSVersion.Version.Build < 22000) return; using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Ajuste)) k.SetValue("TaskbarAl", v, RegistryValueKind.DWord); }
    public static string Recuerdo() { return Estado() + "," + Alineada(); }
    public static void Volver(string r) { string[] p = r.Split(','); int e, a; int.TryParse(p[0], out e); Asomar(); PonerEstado(e); if (p.Length > 1 && int.TryParse(p[1], out a)) Alinear(a); }
    // otra copia chiquita de Solapita que solo espera: si la principal se cierra de golpe, devuelve la barra de Windows y termina
    [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr p, IntPtr a, IntPtr b);
    public static void Guardia(string[] a) {
        int pid; if (a.Length < 3 || !int.TryParse(a[1], out pid)) return; string estado = a[2];
        // se abre otra vez a sí misma y termina: así no cuelga de Solapita, y sigue viva aunque cierren todo el árbol de procesos
        if (a.Length < 4) { Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--guardia " + pid + " " + estado + " sola") { UseShellExecute = false }).Dispose(); return; }
        SetProcessWorkingSetSize(new IntPtr(-1), new IntPtr(-1), new IntPtr(-1)); // solo espera: suelta la memoria que usó para arrancar
        try { using (Process p = Process.GetProcessById(pid)) Resguardo.Vigilar(p, estado, Volver, () => SeVe, () => Resguardo.Sana(pid), 1500, 3); } catch (ArgumentException) { } catch (InvalidOperationException) { }
        if (!SeVe || Recuerdo() != estado) Volver(estado);
    }
}

class Inferior : Form {
    // con hijos es una carpeta
    public class Fijo { public string n = "", ruta = "", exe = "", id = ""; public List<Fijo> hijos; }
    internal class Grupo {
        public string clave = "", exe = "", id = "", n = ""; public Fijo fijo; public List<IntPtr> v = new List<IntPtr>(); public List<Grupo> dentro;
        public int Ventanas { get { int k = v.Count; if (dentro != null) foreach (Grupo g in dentro) k += g.v.Count; return k; } }
        public bool Tiene(IntPtr h) { return v.Contains(h) || dentro != null && dentro.Exists(g => g.v.Contains(h)); }
    }
    class Pieza { public Bandeja.Icono ic; public RectangleF r; public string que; public Grupo g; public string dice; }
    // Ancho: 0 lo que ocupan los íconos, 100 todo. Junto: dónde empieza Solapita al costado, o -1 si van separadas
    // Borde: 0 izquierda, 1 arriba, 2 derecha, 3 abajo. Tope: la barra fina de arriba, con Inicio, hora y estado. Muestra: qué lleva
    public bool JuntoIzq, Edita; public int Elegida; public Action<int> Muda; public int Ancho = 100, Junto = -1, Borde = 3, Quita; public string Clima = "", Cielo = "", Falta = ""; public bool Propio, Flota = true, Tope, Centro = true, LunaOn; public HashSet<string> Muestra = new HashSet<string>(); public List<string> Izq0 = new List<string>(), Cen0 = new List<string>(), Der0 = new List<string>(); public Action<string, Inferior> Lleva;
    bool Vert { get { return Borde == 0 || Borde == 2; } } int Fino { get { return Tope ? 34 : Vert ? 56 : 48; } } int Grosor { get { return Llena && Flota ? Fino + 2 * Margen : Fino; } } bool Aparte { get { return Flota && !Llena; } } public bool Llena, HayMaxima, Auto; float Eje(PointF p) { return Vert ? p.Y : p.X; } float Ini(Pieza p) { return Vert ? p.r.Y : p.r.X; } float Largo(Pieza p) { return Vert ? p.r.Height : p.r.Width; } public bool DePrueba; public string Logo = "cuadros"; public Bitmap Imagen0;
    public int UsoRam = -1, UsoCpu = -1, Bateria = -1; public bool Carga; public string DiceBateria = ""; public string TextoRed = "", NivelRed = ""; public byte Alfa = 255;
    public Action<string, Point> Toca; public Action<Exception> Registra; public Action Guarda; public List<Fijo> Fijos = new List<Fijo>();
    readonly float e; readonly uint yo = (uint)Process.GetCurrentProcess().Id; readonly ToolTip ayuda = new Pista { InitialDelay = 400, ReshowDelay = 100 };
    List<Grupo> grupos = new List<Grupo>(); List<Pieza> piezas = new List<Pieza>(); int sobre = -1; string dibujada = ""; IntPtr activa; Dictionary<IntPtr, string[]> quien = new Dictionary<IntPtr, string[]>(); readonly Dictionary<string, Bitmap> iconos = new Dictionary<string, Bitmap>();
    Rectangle lugar; const int Margen = 6; bool registrada; readonly uint aviso = RegisterWindowMessage("SolapitaBarra"), nace = RegisterWindowMessage("TaskbarCreated"); public bool SeReinicio;

    public Inferior(bool tope) {
        Tope = tope;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Text = tope ? "Solapita, barra superior" : "Solapita, barra"; AutoScaleMode = AutoScaleMode.None;
        using (Graphics g = CreateGraphics()) e = g.DpiX / 96f;
        MouseMove += Movio; MouseDown += delegate(object o, MouseEventArgs m) { int i = Cual(m.Location); tomada = m.Button == MouseButtons.Left && i >= 0 && piezas[i].g != null ? piezas[i].g : null; desdeX = (int)Eje(m.Location); if (m.Button == MouseButtons.Left && i >= 0 && piezas[i].que == "mover" && Muda != null) { ayuda.Hide(this); Capture = false; Muda(Tope ? 6 : 7); } else if (Acomoda && Lleva != null && m.Button == MouseButtons.Left && i >= 0 && piezas[i].g == null) { ayuda.Hide(this); Capture = false; Lleva(piezas[i].que == "icono" ? "bandeja" : piezas[i].que, this); } }; MouseCaptureChanged += delegate { if (!Capture && arrastra && !soltando && !cae) { arrastra = false; tomada = junta = cerca = null; Repintar(); } }; MouseLeave += delegate { Sobre(-1); }; MouseUp += Solto; MouseWheel += delegate(object o, MouseEventArgs m) { int i = Cual(m.Location); if (i >= 0 && piezas[i].que == "sonido") Tecla(m.Delta > 0 ? (byte)0xAF : (byte)0xAE); };
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override void OnVisibleChanged(EventArgs a) { base.OnVisibleChanged(a); if (!Visible) Cerrar(); }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08080088; return c; } }

    // ---- lugar: se anota como barra del sistema, así las ventanas maximizadas no la tapan
    public int Total { get { return (int)((Flota ? Fino + 2 * Margen : Fino) * e); } }
    public void Registrar(bool si) {
        if (DePrueba || si == registrada) return; BarraWindows.Dato d = new BarraWindows.Dato(); d.cb = Marshal.SizeOf(d); d.h = Handle; d.mensaje = aviso; Bandeja.Pedir(si ? 0u : 1u, ref d); registrada = si; if (si) Reservar();
    }
    void Reservar() {
        if (!registrada) return; Rectangle s = Screen.PrimaryScreen.Bounds; BarraWindows.Dato d = new BarraWindows.Dato(); d.cb = Marshal.SizeOf(d); d.h = Handle; d.borde = (uint)Borde;
        for (int i = 0; i < 2; i++) { d.l = Borde == 2 ? s.Right - Total : s.Left; d.r = Borde == 0 ? s.Left + Total : s.Right; d.t = Borde == 3 ? s.Bottom - Total : s.Top; d.b = Borde == 1 ? s.Top + Total : s.Bottom; Bandeja.Pedir(i == 0 ? 2u : 3u, ref d); }
    }
    // dónde va un panel de este tamaño para quedar pegado a algo de la barra
    public Rectangle Donde(string q, int W, int H) { foreach (Pieza p in piezas) if (p.que == q) return Donde(p.r, W, H); return Donde(new RectangleF(lugar.Width / 2f, lugar.Height / 2f, 0, 0), W, H); }
    Rectangle Donde(RectangleF r, int W, int H) {
        int a = (int)(8 * e), cx = lugar.X + (int)(r.X + r.Width / 2), cy = lugar.Y + (int)(r.Y + r.Height / 2) - (Junto >= 0 ? (int)(14 * e) : 0); Rectangle z = Screen.PrimaryScreen.Bounds; z.X += Programa.Corrida;
        int x = Borde == 0 ? lugar.Right + a : Borde == 2 ? lugar.X - W - a : cx - W / 2, y = Borde == 3 ? lugar.Y - H - a : Borde == 1 ? lugar.Bottom + a : cy - H / 2; return new Rectangle(Math.Max(z.Left + a, Math.Min(x, z.Right - W - a)), Math.Max(z.Top + a, Math.Min(y, z.Bottom - H - a)), W, H);
    }
    // los paneles no se salen de la barra. Unida a Solapita, además, salen de ella como una sola pieza: el panel sigue por detrás y la línea de arriba se corta ahí
    public Rectangle Pega; const int Sol = 14;
    public Rectangle Panel(string q, int W, int H) {
        Rectangle r = Donde(q, W, H); if (Vert) return r; if (Junto >= 0 && JuntoIzq) { int de0 = Junto + Programa.Corrida + (int)(Sol * e); r.X = Math.Max(de0, Math.Min(r.X, lugar.Right - W)); } int fin = Junto >= 0 && JuntoIzq ? lugar.Right : Junto >= 0 ? Junto + Programa.Corrida - (int)(Sol * e) : lugar.Right; if (Junto >= 0 && JuntoIzq) { } else if (fin - lugar.X >= W) r.X = Math.Max(lugar.X, Math.Min(r.X, fin - W)); else if (Junto >= 0) r.X = fin - W;
        bool une = Borde == 3 && Junto >= 0; if (une) r = new Rectangle(r.X, lugar.Y - H, W, H + (int)(Sol * e)); Rectangle p = une ? r : Rectangle.Empty; if (p != Pega) { Pega = p; Repintar(); } return r;
    }
    public void Suelta() { if (Pega.IsEmpty) return; Pega = Rectangle.Empty; if (!IsDisposed) Repintar(); }
    public void Encima() { if (!Pega.IsEmpty && IsHandleCreated) SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13); }
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);
    // ocultar automáticamente: se va hacia su borde y vuelve al llevar el mouse ahí
    double asoma = 1; bool sale; System.Windows.Forms.Timer mueve; DateTime lejosDesde = DateTime.MaxValue; public bool Guardada { get { return Auto && asoma <= 0; } } public bool Reteniendo { get { return Edita || menu != null || abierta != null || arrastra; } }
    public void Vigilar(Point p, bool retiene, bool anima) {
        if (!Auto) { if (asoma < 1) Ir(true, false); return; } if (lugar.Width == 0) return; Rectangle s = Screen.PrimaryScreen.Bounds; s.X += Programa.Corrida; int x = (int)(60 * e), c = 2; Rectangle l = Rectangle.Inflate(lugar, (int)(14 * e), (int)(14 * e));
        bool cerca = asoma > 0 && !sale && l.Contains(p) || (Borde == 3 ? p.Y >= s.Bottom - c && p.Y < s.Bottom : Borde == 1 ? p.Y < s.Top + c && p.Y >= s.Top : Borde == 0 ? p.X < s.Left + c && p.X >= s.Left : p.X >= s.Right - c && p.X < s.Right) && (Vert ? p.Y > lugar.Y - x && p.Y < lugar.Bottom + x : p.X > lugar.X - x && p.X < lugar.Right + x);
        if (cerca || retiene || Reteniendo) { lejosDesde = DateTime.MaxValue; if (asoma < 1 || sale) Ir(true, anima); } else if (lejosDesde == DateTime.MaxValue) lejosDesde = DateTime.UtcNow; else if (!sale && asoma > 0 && DateTime.UtcNow - lejosDesde > TimeSpan.FromMilliseconds(500)) Ir(false, anima);
    }
    public void Ir(bool entra, bool anima) {
        sale = !entra; if (entra && !Visible) { if (asoma <= 0) asoma = anima ? .12 : 1; Show(); } if (!anima) { asoma = entra ? 1 : 0; if (mueve != null) mueve.Stop(); Repintar(); if (!entra) { Sobre(-1); Hide(); } return; }
        if (mueve == null) { mueve = new System.Windows.Forms.Timer { Interval = 15 }; mueve.Tick += delegate { double d = sale ? 0 : 1; asoma += (d - asoma) * .34; if (Math.Abs(d - asoma) < .03) { asoma = d; mueve.Stop(); } Repintar(); if (asoma <= 0) { Sobre(-1); Hide(); } }; } mueve.Start(); Repintar();
    }
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Marco r); [StructLayout(LayoutKind.Sequential)] struct Marco { public int l, t, r, b; }
    static bool Maxima(IntPtr h) { Marco r; if (!IsZoomed(h) || IsIconic(h) || !GetWindowRect(h, out r)) return false; return Screen.PrimaryScreen.Bounds.Contains((r.l + r.r) / 2, (r.t + r.b) / 2); }
    // en qué zona y detrás de cuál queda algo que se suelta en este punto
    public void DondeCae(Point p, string k, out string zona, out int i) {
        float x = Eje(new PointF(p.X + Programa.Corrida - lugar.X, p.Y - lugar.Y)), t = Vert ? lugar.Height : lugar.Width; if (Tope) zona = Cen0.Exists(c => c != k && Muestra.Contains(c)) || x > t * .36f && x < t * .64f ? x < t * .36f ? "izq" : x < t * .64f ? "cen" : "der" : x < t / 2 ? "izq" : "der";
        else { float a = -1, b = -1; foreach (Pieza q in piezas) if (q.que == "app") { if (a < 0) a = Ini(q); b = Ini(q) + Largo(q); } zona = x < (a < 0 ? t / 2 : (a + b) / 2) ? "izq" : "der"; }
        List<string> l = new List<string>(zona == "izq" ? Izq0 : zona == "cen" ? Cen0 : Der0); l.Remove(k); i = 0; for (int n = 0; n < l.Count; n++) { Pieza q = piezas.Find(c => c.que == l[n]); if (q != null && Ini(q) + Largo(q) / 2 < x) i = n + 1; }
    }
    public void CambioForma() { Reservar(); dibujada = ""; Pintar(); }
    public void Repintar() { dibujada = ""; Pintar(); }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } // tocarla no le saca el foco a la ventana que se usa
        if (m.Msg == nace && nace != 0) { if (DateTime.UtcNow - global::Bandeja.Aviso > TimeSpan.FromSeconds(4)) { registrada = false; SeReinicio = true; } } else if (m.Msg == aviso && aviso != 0 && (int)m.WParam == 1) { dibujada = ""; }
        base.WndProc(ref m);
    }
    protected override void OnFormClosed(FormClosedEventArgs a) { Cerrar(); if (mueve != null) mueve.Dispose(); if (corre != null) corre.Dispose(); Registrar(false); foreach (Bitmap b in iconos.Values) if (b != null) b.Dispose(); ayuda.Dispose(); base.OnFormClosed(a); }

    // ---- ventanas abiertas
    public void Mirar() {
        if (arrastra) return; // mientras se arrastra, la lista no cambia
        if (Tope) { if (!sinPintar) Pintar(); return; }
        List<IntPtr> l = new List<IntPtr>(); EnumWindows(delegate(IntPtr h, IntPtr x) { if (Cuenta(h)) l.Add(h); return true; }, IntPtr.Zero);
        IntPtr f = Programa.FrenteDePrueba ?? GetForegroundWindow(); uint pf; GetWindowThreadProcessId(f, out pf); if (pf != yo) activa = GetAncestor(f, 3) != IntPtr.Zero && !l.Contains(f) ? GetAncestor(f, 3) : f;
        HayMaxima = l.Exists(Maxima);
        Dictionary<IntPtr, string[]> q = new Dictionary<IntPtr, string[]>(); foreach (IntPtr h in l) { string[] d; q[h] = quien.TryGetValue(h, out d) ? d : Quien(h); } quien = q;
        List<Grupo> n = new List<Grupo>(), plano = new List<Grupo>(), viejos = Plano(grupos); Func<Fijo, Grupo> uno = x => { Grupo g = new Grupo { fijo = x, exe = x.exe, id = x.id, n = x.n, clave = x.ruta }; plano.Add(g); return g; };
        foreach (Fijo x in Fijos) if (x.hijos == null) n.Add(uno(x)); else n.Add(new Grupo { fijo = x, n = x.n, clave = "carpeta", dentro = x.hijos.ConvertAll(y => uno(y)) });
        // el orden de las que no están fijadas es el de llegada: no saltan al cambiar de ventana
        foreach (Grupo g in grupos) if (g.fijo == null && g.v.Exists(l.Contains)) { Grupo c = new Grupo { clave = g.clave, exe = g.exe, id = g.id, n = g.n }; n.Add(c); plano.Add(c); }
        foreach (Grupo g in viejos) foreach (IntPtr h in g.v) if (l.Contains(h)) { Meter(n, plano, h, q[h]); l.Remove(h); }
        foreach (IntPtr h in l) Meter(n, plano, h, q[h]); n.RemoveAll(g => g.fijo == null && g.v.Count == 0); grupos = n; if (!sinPintar) Pintar(); if (abierta != null) abierta.AlDia();
    }
    bool sinPintar; public void Contar() { sinPintar = true; try { Mirar(); } finally { sinPintar = false; } } public IntPtr Activa { get { return activa; } }
    static bool Pwa(string id) { return id.IndexOf("_crx_", StringComparison.OrdinalIgnoreCase) >= 0; }
    static List<Grupo> Plano(List<Grupo> l) { List<Grupo> r = new List<Grupo>(); foreach (Grupo g in l) if (g.dentro == null) r.Add(g); else r.AddRange(g.dentro); return r; }
    static void Meter(List<Grupo> n, List<Grupo> plano, IntPtr h, string[] d) {
        string exe = d[0], id = d[1]; Grupo g = id == "" ? null : plano.Find(x => string.Equals(x.id, id, StringComparison.OrdinalIgnoreCase));
        if (g == null && exe != "" && !Pwa(id)) g = plano.Find(x => !Pwa(x.id) && string.Equals(x.exe, exe, StringComparison.OrdinalIgnoreCase));
        if (g == null) { g = new Grupo { exe = exe, id = id, n = d[2], clave = id != "" ? id : exe != "" ? exe : h.ToString() }; n.Add(g); plano.Add(g); } g.v.Add(h);
    }
    bool Cuenta(IntPtr h) {
        if (!IsWindowVisible(h) || GetWindowTextLength(h) == 0) return false; int x = GetWindowLong(h, -20); if ((x & 0x80) != 0 || (x & 0x08000000) != 0 && (x & 0x40000) == 0) return false;
        if (GetWindow(h, 4) != IntPtr.Zero && (x & 0x40000) == 0) return false; int c; if (DwmGetWindowAttribute(h, 14, out c, 4) == 0 && c != 0) return false; uint p; GetWindowThreadProcessId(h, out p); if (p == yo) return false;
        StringBuilder b = new StringBuilder(60); GetClassName(h, b, 60); string k = b.ToString(); return k != "Progman" && k != "WorkerW" && k != "Shell_TrayWnd";
    }
    string[] Quien(IntPtr h) {
        uint p; GetWindowThreadProcessId(h, out p); string exe = "", tienda = ""; IntPtr q = OpenProcess(0x1000, false, p); if (q != IntPtr.Zero) { StringBuilder b = new StringBuilder(1024); int n = 1024; if (QueryFullProcessImageName(q, 0, b, ref n)) exe = b.ToString(); uint k = 300; StringBuilder c = new StringBuilder(300); if (GetApplicationUserModelId(q, ref k, c) == 0) tienda = c.ToString(); CloseHandle(q); }
        string id = Id(h), nom = ""; if (id == "") id = tienda; // algunas de la Store, como WhatsApp, solo lo dicen en su proceso
        if (id.IndexOf('!') > 0) try { Fijo x = DeTienda(id); if (x != null) return new[] { exe, id, x.n }; } catch (Exception x) { Registra(x); }
        if (exe != "") try { nom = FileVersionInfo.GetVersionInfo(exe).FileDescription ?? ""; } catch (IOException) { } if (nom == "" || id.IndexOf('!') > 0) nom = Titulo(h); return new[] { exe, id, nom };
    }
    static string Titulo(IntPtr h) { StringBuilder b = new StringBuilder(300); GetWindowText(h, b, 300); return b.ToString(); }
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct Clave { public Guid g; public int n; }
    [StructLayout(LayoutKind.Sequential)] struct Valor { public ushort tipo, a, b, c; public IntPtr p, q; }
    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IPropiedades { void Cuantas(out uint n); void Cual(uint i, out Clave k); void Dar(ref Clave k, out Valor v); void Poner(ref Clave k, ref Valor v); void Listo(); }
    [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid i, [MarshalAs(UnmanagedType.Interface)] out IPropiedades p);
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref Valor v);
    static string Id(IntPtr h) {
        Guid i = new Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"); IPropiedades s; if (SHGetPropertyStoreForWindow(h, ref i, out s) != 0 || s == null) return "";
        try { Clave k = new Clave { g = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), n = 5 }; Valor v; s.Dar(ref k, out v); string t = v.tipo == 31 ? Marshal.PtrToStringUni(v.p) : ""; PropVariantClear(ref v); return t ?? ""; } catch (COMException) { return ""; } finally { Marshal.ReleaseComObject(s); }
    }

    // ---- programas fijados: la primera vez, los que ya estaban en la barra de Windows y en el mismo orden
    public static List<Fijo> DeWindows(Action<Exception> registra) {
        List<Fijo> l = new List<Fijo>(); string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"); if (!Directory.Exists(d)) return l;
        // Windows guarda el orden en un bloque binario: los nombres pueden empezar en byte par o impar
        string[] orden = { "", "" }; using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Taskband")) { byte[] b = k == null ? null : k.GetValue("Favorites") as byte[]; if (b != null && b.Length > 2) { orden[0] = Encoding.Unicode.GetString(b); orden[1] = Encoding.Unicode.GetString(b, 1, b.Length - 1); } }
        Dictionary<Fijo, int> lugar = new Dictionary<Fijo, int>();
        foreach (string f in Directory.GetFiles(d, "*.lnk")) try { int p = int.MaxValue; foreach (string o in orden) { int i = o.IndexOf(Path.GetFileName(f), StringComparison.OrdinalIgnoreCase); if (i >= 0 && i < p) p = i; } Fijo x = DeAcceso(f); lugar[x] = p; l.Add(x); } catch (Exception x) { registra(x); }
        if (l.Exists(x => lugar[x] < int.MaxValue)) l.RemoveAll(x => lugar[x] == int.MaxValue); // accesos viejos, que ya no están en la barra
        // las apps de la Store no tienen acceso: solo su identificador
        foreach (string o in orden) foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(o, @"[A-Za-z0-9.\-]{3,50}_[a-z0-9]{13}![A-Za-z0-9._\-]{1,64}")) try { Fijo x = DeTienda(m.Value) ?? DeTienda(m.Value.Substring(0, m.Value.Length - 1)); if (x != null && !l.Exists(y => y.id == x.id)) { lugar[x] = m.Index; l.Add(x); } } catch (Exception x) { registra(x); }
        List<Fijo> antes = new List<Fijo>(l); l.Sort((a, b) => { int c = lugar[a].CompareTo(lugar[b]); return c != 0 ? c : antes.IndexOf(a).CompareTo(antes.IndexOf(b)); }); return l;
    }
    static Fijo DeTienda(string id) {
        object ap = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")), ca = Pide(ap, "NameSpace", BindingFlags.InvokeMethod, "shell:AppsFolder"), it = ca == null ? null : Pide(ca, "ParseName", BindingFlags.InvokeMethod, id);
        return it == null ? null : new Fijo { id = id, ruta = "shell:AppsFolder\\" + id, n = Pide(it, "Name", BindingFlags.GetProperty) as string ?? id };
    }
    static object Pide(object o, string m, BindingFlags b, params object[] a) { return o.GetType().InvokeMember(m, b, null, o, a); }
    static Fijo DeAcceso(string f) {
        Fijo x = new Fijo { ruta = f, n = Path.GetFileNameWithoutExtension(f) };
        object sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")), a = Pide(sh, "CreateShortcut", BindingFlags.InvokeMethod, f); x.exe = Pide(a, "TargetPath", BindingFlags.GetProperty) as string ?? "";
        object ap = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")), ca = Pide(ap, "NameSpace", BindingFlags.InvokeMethod, Path.GetDirectoryName(f)), it = ca == null ? null : Pide(ca, "ParseName", BindingFlags.InvokeMethod, Path.GetFileName(f));
        if (it != null) x.id = Pide(it, "ExtendedProperty", BindingFlags.InvokeMethod, "System.AppUserModel.ID") as string ?? "";
        if (x.id.Equals("Microsoft.Windows.Explorer", StringComparison.OrdinalIgnoreCase)) { x.exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"); x.id = ""; } return x;
    }

    // ---- íconos
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IImagen { [PreserveSig] int Dar(Size t, int f, out IntPtr b); }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)] static extern int SHCreateItemFromParsingName(string n, IntPtr c, ref Guid i, [MarshalAs(UnmanagedType.Interface)] out IImagen o);
    internal Bitmap Icono(Grupo g) {
        string k = g.fijo != null ? g.fijo.ruta : g.clave; Bitmap r; if (iconos.TryGetValue(k, out r)) return r; int t = (int)Math.Round(28 * e);
        foreach (string n in new[] { g.fijo != null ? g.fijo.ruta : "", g.id == "" ? "" : "shell:AppsFolder\\" + g.id, g.exe }) if (n != "" && (r = DeWindows(n, t)) != null) break;
        if (r == null && g.v.Count > 0) { IntPtr h = SendMessageTimeout(g.v[0], 0x7f, new IntPtr(1), IntPtr.Zero, 2, 200); if (h == IntPtr.Zero) h = GetClassLongPtr(g.v[0], -14); if (h != IntPtr.Zero) try { using (Icon i = Icon.FromHandle(h)) r = new Bitmap(i.ToBitmap(), t, t); } catch (ArgumentException) { } }
        return iconos[k] = r;
    }
    public static Bitmap DeWindows(string n, int t) {
        Guid i = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"); IImagen o; if (SHCreateItemFromParsingName(n, IntPtr.Zero, ref i, out o) != 0 || o == null) return null; IntPtr h = IntPtr.Zero;
        try {
            if (o.Dar(new Size(t, t), 4, out h) != 0 || h == IntPtr.Zero) return null;
            using (Bitmap b = Image.FromHbitmap(h)) { if (Image.GetPixelFormatSize(b.PixelFormat) < 32) return new Bitmap(b); System.Drawing.Imaging.BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), System.Drawing.Imaging.ImageLockMode.ReadOnly, b.PixelFormat); try { using (Bitmap c = new Bitmap(d.Width, d.Height, d.Stride, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, d.Scan0)) return new Bitmap(c); } finally { b.UnlockBits(d); } }
        } finally { if (h != IntPtr.Zero) DeleteObject(h); Marshal.ReleaseComObject(o); }
    }

    // ---- dibujo
    int Cual(Point p) { for (int i = 0; i < piezas.Count; i++) if (piezas[i].r.Contains(p)) return i; return -1; }
    void Sobre(int n) { if (n == sobre) return; sobre = n; Cursor = n < 0 ? Cursors.Default : Cursors.Hand; if (n < 0) ayuda.Hide(this); else if (piezas[n].g != null && piezas[n].g.dentro != null) Desplegar(piezas[n]); else { string t = Dice(piezas[n]); if (t == "") ayuda.Hide(this); else ayuda.Show(t, this, Borde == 0 ? lugar.Width + (int)(8 * e) : Borde == 2 ? -(int)(120 * e) : (int)piezas[n].r.X, Vert ? (int)piezas[n].r.Y + (int)(8 * e) : Borde == 1 ? lugar.Height + (int)(8 * e) : -(int)(30 * e), 4000); } Pintar(); }
    static string Corto(string t) { return t.Length > 70 ? t.Substring(0, 69) + "..." : t; }
    string Dice(Pieza p) { if (p.g == null) return p.dice ?? ""; return p.g.v.Count == 1 ? Corto(Titulo(p.g.v[0])) : p.g.v.Count > 1 ? p.g.n + " (" + p.g.v.Count + ")" : p.g.n; }
    Pieza P(string q, float an, string dice) { return new Pieza { que = q, r = new RectangleF(0, 0, an * e, 0), dice = dice }; }
    static string Fecha(DateTime d) { return d.ToString("ddd d MMM", new System.Globalization.CultureInfo(Idi.Cultura)).Replace(".", "").Replace(",", "").Replace(" de ", " "); }
    static string Corta(DateTime d) { return d.ToString("d MMM", new System.Globalization.CultureInfo(Idi.Cultura)).Replace(".", "").Replace(" de ", " "); }
    public void Pintar() {
        if (!IsHandleCreated || !Visible) return; bool os = Solapita.Oscuro(); Rectangle s = Screen.PrimaryScreen.Bounds; if (Vert) { s.Y += Quita; s.Height -= Quita; }
        DateTime ya = DateTime.Now; string hora = Idi.Hora(ya), fecha = Vert ? Corta(ya) : Fecha(ya); Func<float, float, float, float> mide = (h, v, tp) => Tope ? tp : Vert ? v : h; Func<string, bool> va = Muestra.Contains;
        Func<string, Pieza> una = k => {
            if (!va(k)) return null; switch (k) {
                case "inicio": return P(k, mide(40, 46, 38), Idi.T("Inicio")); case "buscar": return P(k, mide(40, 40, 32), Idi.T("Buscar")); case "bandeja": return P(k, mide(28, 30, 28), Idi.T("Íconos ocultos")); case "luz": return P(k, mide(34, 36, 30), Idi.T("Luz nocturna"));
                case "ram": return UsoRam < 0 ? null : P(k, mide(66, 46, 62), Idi.T("Memoria")); case "cpu": return UsoCpu < 0 ? null : P(k, mide(66, 46, 62), Idi.T("Procesador")); case "bateria": return Bateria < 0 ? null : P(k, mide(70, 46, 66), DiceBateria); case "red": return P(k, mide(34, 36, 30), TextoRed); case "sonido": return P(k, mide(34, 36, 30), Idi.T("Sonido"));
                case "panel": return P(k, mide(36, 38, 32), Idi.T("Panel: notas, accesos y más")); case "avisos": return P(k, mide(36, 38, 32), Idi.T("Notificaciones"));
                case "hora": { Pieza h = P(k, Idi.H12 ? mide(78, 58, 150) : mide(70, 46, 130), ya.ToString("D", new System.Globalization.CultureInfo(Idi.Cultura))); if (Tope) { if (Clima != "") h.r.Width += 62 * e; if (Falta != "") h.r.Width += (Falta.Length > 5 ? 82 : 66) * e; } return h; }
            } return null;
        };
        List<Pieza> iz = new List<Pieza>(), ce = new List<Pieza>(), de = new List<Pieza>(); Action<List<string>, List<Pieza>> junta0 = (l, a) => { foreach (string k in l) { if (k == "bandeja" && va(k) && Vista != null) foreach (Bandeja.Icono i in Vista()) a.Add(new Pieza { que = "icono", ic = i, dice = i.dice, r = new RectangleF(0, 0, mide(32, 34, 28) * e, 0) }); Pieza p = una(k); if (p != null) a.Add(p); } }; junta0(Izq0, iz); junta0(Der0, de);
        if (Centro && !Tope) { ce.AddRange(iz); iz.Clear(); } if (Edita) (Centro && !Tope ? ce : iz).Insert(0, P("mover", mide(34, 34, 30), Idi.T(Tope ? "Tocá para ver los ajustes de esta barra" : "Arrastrala para moverla. Tocala para ver sus ajustes"))); int fijasCe = ce.Count; float ap = mide(44, 46, 30);
        if (!Tope) foreach (Grupo g in grupos) ce.Add(new Pieza { que = "app", g = g, r = new RectangleF(0, 0, ap * e, 0) });
        if (Tope) junta0(Cen0, ce);
        StringBuilder f = new StringBuilder(); f.Append(os).Append(s).Append(hora).Append(fecha).Append(Aparte).Append(Llena).Append(asoma).Append(Edita).Append(Elegida).Append(JuntoIzq).Append(string.Join(",", Izq0)).Append(string.Join(",", Cen0)).Append(string.Join(",", Der0)).Append(Borde).Append(Ancho).Append(';').Append(Junto).Append(';').Append(sobre).Append(UsoRam).Append('|').Append(UsoCpu).Append(Bateria).Append(Carga).Append(NivelRed).Append(TextoRed).Append(Alfa).Append(LunaOn).Append(Clima).Append(Cielo).Append(Falta).Append(Logo).Append(Imagen0 == null ? 0 : Imagen0.GetHashCode()).Append(Centro).Append(activa).Append(Idi.Codigo); foreach (List<Pieza> t0 in new[] { iz, ce, de }) foreach (Pieza p in t0) { f.Append(p.que); if (p.ic != null) f.Append(p.ic.img.GetHashCode()); } foreach (Grupo g in grupos) f.Append(g.clave).Append(g.n).Append(g.Ventanas).Append(g.Tiene(activa)).Append(g.dentro == null ? 0 : g.dentro.Count).Append(',');
        if (f.ToString() == dibujada) return; dibujada = f.ToString();
        // todo se mide a lo largo de la barra: de izquierda a derecha, o de arriba a abajo si está parada
        Func<List<Pieza>, float> suma = l => { float a = 0; foreach (Pieza p in l) a += p.r.Width; return a; }; float lado = (Tope ? 5 : 8) * e, aire = (iz.Count + de.Count == 0 ? 0 : 14) * e, m = Aparte ? 12 * e : 0, todo = Vert ? s.Height : s.Width; bool une = Junto >= 0; float monta = une ? 12 * e : 0, fin = une ? (JuntoIzq ? s.Right - Junto : Junto - s.Left) + monta : todo - m, max = fin - m, libre = max - 2 * lado - monta - 2 * aire - suma(iz) - suma(de); int sube = une ? (int)(14 * e) : 0;
        if (!Tope && ce.Count > fijasCe && suma(ce) > libre) { float otros = 0; for (int i = 0; i < fijasCe; i++) otros += ce[i].r.Width; float c = Math.Max(26 * e, (libre - otros) / (ce.Count - fijasCe)); for (int i = fijasCe; i < ce.Count; i++) ce[i].r.Width = c; while (ce.Count > fijasCe + 1 && suma(ce) > libre) ce.RemoveAt(ce.Count - 1); }
        float justo = Math.Min(max, 2 * lado + monta + 2 * aire + suma(iz) + suma(ce) + suma(de)), an = justo + (max - justo) * (Tope || Llena ? 100 : Ancho) / 100; int L = Math.Max(1, (int)an), G = (int)(Grosor * e), desde = une ? JuntoIzq ? s.Width - (int)fin : (int)fin - L : ((int)todo - L) / 2, mg = Aparte ? (int)(Margen * e) : 0;
        float x = lado; foreach (Pieza p in iz) { p.r.X = x; x += p.r.Width; } float finIz = x; x = L - lado - monta; for (int i = de.Count - 1; i >= 0; i--) { x -= de[i].r.Width; de[i].r.X = x; } float iniDe = x;
        float w = suma(ce); x = Math.Max(finIz + (iz.Count == 0 ? 0 : aire / 2), Math.Min((L - monta - w) / 2, iniDe - (de.Count == 0 ? 0 : aire / 2) - w)); foreach (Pieza p in ce) { p.r.X = x; x += p.r.Width; } if (une && JuntoIzq) { foreach (Pieza p in iz) p.r.X += monta; foreach (Pieza p in ce) p.r.X += monta; foreach (Pieza p in de) p.r.X += monta; }
        lugar = Vert ? new Rectangle(Borde == 0 ? s.Left + mg : s.Right - G - mg, s.Top + desde, G, L) : new Rectangle(s.Left + desde, Borde == 1 ? s.Top + mg : s.Bottom - G - mg, L, G); lugar.X += Programa.Corrida;
        List<Pieza> t = new List<Pieza>(iz); t.AddRange(ce); t.AddRange(de); foreach (Pieza p in t) p.r = Vert ? new RectangleF(0, p.r.X, G, p.r.Width) : new RectangleF(p.r.X, sube, p.r.Width, G); piezas = t;
        using (Bitmap b = new Bitmap(lugar.Width, lugar.Height + sube, System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) { using (Graphics g = Graphics.FromImage(b)) { g.TranslateTransform(0, sube); Dibujar(g, lugar.Width, lugar.Height, os, hora, fecha); } int lejos = (int)((1 - asoma) * (Total + 4 * e)); Pestana.Subir(Handle, b, new Point(lugar.X + (Borde == 0 ? -lejos : Borde == 2 ? lejos : 0), lugar.Y - sube + (Borde == 1 ? -lejos : Borde == 3 ? lejos : 0)), Pega.IsEmpty ? Alfa : (byte)255); }
    }
    public static GraphicsPath Redondo(RectangleF z, float r) { GraphicsPath p = new GraphicsPath(); p.AddArc(z.X, z.Y, 2 * r, 2 * r, 180, 90); p.AddArc(z.Right - 2 * r, z.Y, 2 * r, 2 * r, 270, 90); p.AddArc(z.Right - 2 * r, z.Bottom - 2 * r, 2 * r, 2 * r, 0, 90); p.AddArc(z.X, z.Bottom - 2 * r, 2 * r, 2 * r, 90, 90); p.CloseFigure(); return p; }
    void Dibujar(Graphics g, int W, int H, bool os, string hora, string fecha) {
        g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        Color fondo = os ? Color.FromArgb(27, 33, 38) : Color.FromArgb(238, 242, 245), pasa = os ? Color.FromArgb(46, 56, 63) : Color.FromArgb(217, 226, 231), prende = os ? Color.FromArgb(40, 49, 55) : Color.White, tinta = os ? Color.FromArgb(233, 237, 239) : Color.FromArgb(26, 34, 40), suave = os ? Color.FromArgb(160, 172, 180) : Color.FromArgb(80, 94, 104), viva = os ? Color.FromArgb(102, 194, 187) : Color.FromArgb(15, 116, 109), filo = os ? Color.FromArgb(30, 255, 255, 255) : Color.FromArgb(40, 20, 30, 40);
        Rectangle sp = Screen.PrimaryScreen.Bounds; bool redonda = !Aparte && !Tope && (Vert ? lugar.Height < sp.Height - Quita - 2 : Junto >= 0 ? JuntoIzq ? lugar.Right - Programa.Corrida < sp.Right - 2 : lugar.X - Programa.Corrida > sp.X + 2 : lugar.Width < sp.Width - 2);
        if (Junto >= 0) {
            // una sola pieza con Solapita: la esquina de adentro es una curva, y el final queda debajo de ella
            GraphicsState esp = g.Save(); if (JuntoIzq) { g.TranslateTransform(W, 0); g.ScaleTransform(-1, 1); } float j = W - 12 * e, c = 14 * e, r = 13 * e; using (GraphicsPath p = new GraphicsPath()) using (GraphicsPath l = new GraphicsPath()) {
                if (Aparte) { p.AddArc(.5f, .5f, 2 * r, 2 * r, 180, 90); l.AddArc(.5f, .5f, 2 * r, 2 * r, 180, 90); } else if (redonda) { p.AddArc(.5f, .5f, 2 * r, 2 * r, 180, 90); l.AddLine(.5f, H, .5f, r); l.AddArc(.5f, .5f, 2 * r, 2 * r, 180, 90); } else { p.AddLine(0, .5f, 1, .5f); l.AddLine(0, .5f, 1, .5f); } p.AddArc(j - 2 * c, .5f - 2 * c, 2 * c, 2 * c, 90, -90); l.AddArc(j - 2 * c, .5f - 2 * c, 2 * c, 2 * c, 90, -90);
                p.AddLine(W, -c, W, H - .5f); if (Aparte) p.AddArc(.5f, H - .5f - 2 * r, 2 * r, 2 * r, 90, 90); else p.AddLine(0, H, 0, redonda ? r : 1); p.CloseFigure(); using (SolidBrush q = new SolidBrush(fondo)) g.FillPath(q, p); if (!Pega.IsEmpty) g.SetClip(new RectangleF(JuntoIzq ? lugar.Right - Pega.Right : Pega.X - lugar.X, 0, Pega.Width, Sol * e), CombineMode.Exclude); using (Pen q = new Pen(filo, 1)) g.DrawPath(q, l); g.ResetClip(); g.Restore(esp);
            }
        }
        else if (Aparte) using (GraphicsPath p = Redondo(new RectangleF(.5f, .5f, W - 1, H - 1), 13 * e)) { using (SolidBrush q = new SolidBrush(fondo)) g.FillPath(q, p); using (Pen l = new Pen(filo, 1)) g.DrawPath(l, p); }
        else if (redonda) using (GraphicsPath p = new GraphicsPath()) {
            // el contorno va abierto del lado del borde de la pantalla
            float r = 13 * e, w = W - .5f, h = H - .5f, o = .5f; if (Borde == 3) { p.AddLine(o, H, o, r); p.AddArc(o, o, 2 * r, 2 * r, 180, 90); p.AddArc(w - 2 * r, o, 2 * r, 2 * r, 270, 90); p.AddLine(w, r, w, H); } else if (Borde == 1) { p.AddLine(w, 0, w, h - r); p.AddArc(w - 2 * r, h - 2 * r, 2 * r, 2 * r, 0, 90); p.AddArc(o, h - 2 * r, 2 * r, 2 * r, 90, 90); p.AddLine(o, h - r, o, 0); }
            else if (Borde == 0) { p.AddLine(0, o, w - r, o); p.AddArc(w - 2 * r, o, 2 * r, 2 * r, 270, 90); p.AddArc(w - 2 * r, h - 2 * r, 2 * r, 2 * r, 0, 90); p.AddLine(w - r, h, 0, h); } else { p.AddLine(W, h, r, h); p.AddArc(o, h - 2 * r, 2 * r, 2 * r, 90, 90); p.AddArc(o, o, 2 * r, 2 * r, 180, 90); p.AddLine(r, o, W, o); }
            using (SolidBrush q = new SolidBrush(fondo)) g.FillPath(q, p); using (Pen l = new Pen(filo, 1)) g.DrawPath(l, p);
        }
        else { using (SolidBrush q = new SolidBrush(fondo)) g.FillRectangle(q, 0, 0, W, H); using (Pen l = new Pen(filo, 1)) { if (Borde == 3) g.DrawLine(l, 0, .5f, W, .5f); else if (Borde == 1) g.DrawLine(l, 0, H - .5f, W, H - .5f); else if (Borde == 0) g.DrawLine(l, W - .5f, 0, W - .5f, H); else g.DrawLine(l, .5f, 0, .5f, H); } }
        using (Font nu = new Font("Segoe UI", 12.5f * e, FontStyle.Regular, GraphicsUnit.Pixel)) using (Font ho = new Font("Segoe UI Semibold", 13 * e, FontStyle.Regular, GraphicsUnit.Pixel)) using (Font fe = new Font("Segoe UI", 11.5f * e, FontStyle.Regular, GraphicsUnit.Pixel)) using (SolidBrush ti = new SolidBrush(tinta)) using (SolidBrush su = new SolidBrush(suave)) using (SolidBrush vi = new SolidBrush(viva))
        using (StringFormat der = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) using (StringFormat izq = new StringFormat(StringFormat.GenericTypographic) { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) using (StringFormat med = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
        for (int i = 0; i < piezas.Count; i++) {
            Pieza p = piezas[i]; RectangleF pr = p.r; float vx; if (arrastra && p.g != null && enX.TryGetValue(p.g, out vx)) pr.Offset(Vert ? 0 : vx - Ini(p), Vert ? vx - Ini(p) : 0); RectangleF r = Vert ? pr : new RectangleF(pr.X, 0, pr.Width, H); RectangleF z = Vert ? new RectangleF(5 * e, r.Y + 2 * e, W - 10 * e, r.Height - 4 * e) : new RectangleF(r.X + 2 * e, (Tope ? 3 : 4) * e, r.Width - 4 * e, H - (Tope ? 6 : 8) * e); float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
            if (p.que == "app") {
                if (arrastra && p.g == tomada) continue; bool une = arrastra && p.g == junta; if (une) { using (GraphicsPath q = Redondo(z, 11 * e)) using (SolidBrush c = new SolidBrush(pasa)) using (Pen l = new Pen(viva, 2 * e)) { g.FillPath(c, q); g.DrawPath(l, q); } } else Ficha(g, z, 9 * e, p.g.Ventanas, p.g.Tiene(activa), i == sobre, os);
                float im = Math.Min(28 * e, Largo(p) - 8 * e) * (une ? .68f : 1); if (une) Imagen(g, p.g, Vert ? cx : cx - 7 * e, Vert ? cy - 7 * e : cy, im, os); else Imagen(g, p.g, cx, cy, im, os); continue;
            }
            if (p.que == "mover") {
                using (GraphicsPath q = Redondo(z, 8 * e)) using (SolidBrush c = new SolidBrush(Elegida == 1 || i == sobre ? viva : pasa)) g.FillPath(c, q); Color tono = Elegida == 1 || i == sobre ? fondo : viva;
                using (SolidBrush c = new SolidBrush(tono)) for (int a = 0; a < 6; a++) g.FillEllipse(c, cx + (a % 2 == 0 ? -5 : 2) * e, cy + (a / 2 * (Tope ? 5 : 6) - (Tope ? 6.5f : 7.5f)) * e, (Tope ? 2.8f : 3.2f) * e, (Tope ? 2.8f : 3.2f) * e); continue;
            }
            if (i == sobre) using (GraphicsPath q = Redondo(z, 8 * e)) using (SolidBrush c = new SolidBrush(pasa)) g.FillPath(c, q);
            if (p.ic != null) { float t = (Tope ? 17 : 20) * e; try { g.DrawImage(p.ic.img, (float)Math.Round(cx - t / 2), (float)Math.Round(cy - t / 2), t, t); } catch (ArgumentException) { } continue; } // el programa lo cambió recién
            Color col = p.que == "inicio" ? viva : p.que == "luz" && LunaOn ? (os ? Color.FromArgb(233, 165, 95) : Color.FromArgb(196, 110, 30)) : p.que == "red" && NivelRed != "" ? (NivelRed == "mal" ? (os ? Color.FromArgb(224, 138, 114) : Color.FromArgb(179, 55, 46)) : (os ? Color.FromArgb(217, 180, 95) : Color.FromArgb(154, 106, 0))) : suave;
            if (p.que == "hora" && Tope) { float a = g.MeasureString(fecha, nu, 999, izq).Width, b = g.MeasureString(hora, ho, 999, izq).Width, c = Clima == "" ? 0 : 24 * e + g.MeasureString(Clima, nu, 999, izq).Width, t = Falta == "" ? 0 : 22 * e + g.MeasureString(Falta, ho, 999, izq).Width, x = cx - (a + b + 9 * e + (c > 0 ? c + 14 * e : 0) + (t > 0 ? t + 14 * e : 0)) / 2, y = x + a + b + 23 * e; if (t > 0) { Dibujito(g, "falta", y, H / 2f - 8 * e, 16 * e, viva); g.DrawString(Falta, ho, vi, new RectangleF(y + 22 * e, 0, t, H), izq); y += t + 14 * e; } if (c > 0) { Dibujito(g, Cielo, y, H / 2f - 9 * e, 18 * e, suave); g.DrawString(Clima, nu, ti, new RectangleF(y + 24 * e, 0, c, H), izq); } g.DrawString(fecha, nu, su, new RectangleF(x, 0, a + 4, H), izq); g.DrawString(hora, ho, ti, new RectangleF(x + a + 9 * e, 0, b + 4, H), izq); continue; }
            if (p.que == "hora" && Vert) { string[] k = hora.Split(' '); float y = r.Y + 4 * e; g.DrawString(k[0], ho, ti, new RectangleF(r.X, y, r.Width, 18 * e), med); y += 18 * e; if (k.Length > 1) { g.DrawString(k[1], fe, ti, new RectangleF(r.X, y - 2 * e, r.Width, 14 * e), med); y += 12 * e; } g.DrawString(fecha, fe, su, new RectangleF(r.X, y, r.Width, 16 * e), med); continue; }
            if (p.que == "hora") { g.DrawString(hora, ho, ti, new RectangleF(r.X, 6 * e, r.Width - 8 * e, 19 * e), der); g.DrawString(fecha, fe, su, new RectangleF(r.X, 24 * e, r.Width - 8 * e, 17 * e), der); continue; }
            if (p.que == "inicio" && Logo == "imagen" && Imagen0 != null) { float t = (Tope ? 22 : 28) * e; g.DrawImage(Imagen0, (float)Math.Round(cx - t / 2), (float)Math.Round(cy - t / 2), t, t); continue; }
            bool num = p.que == "ram" || p.que == "cpu" || p.que == "bateria"; if (p.que == "bateria") col = Carga ? viva : Bateria <= 20 ? (os ? Color.FromArgb(224, 138, 114) : Color.FromArgb(179, 55, 46)) : suave; string cuanto = (p.que == "ram" ? UsoRam : p.que == "cpu" ? UsoCpu : Bateria) + " %"; float lado = (p.que == "inicio" ? Tope ? 18 : 22 : Tope ? 16 : 18) * e; bool enDos = num && Vert; GraphicsState est = g.Save(); g.TranslateTransform(enDos ? cx - lado / 2 : num ? r.X + 8 * e : cx - lado / 2, enDos ? r.Y + 6 * e : cy - lado / 2); g.ScaleTransform(lado / 24, lado / 24); if (p.que == "bateria") Pila(g, col, Bateria, Carga); else Simbolo(g, p.que == "inicio" ? "inicio-" + Logo : p.que == "panel" ? "inicio-solapita" : p.que, p.que == "panel" ? viva : col, p.que == "luz" && LunaOn); g.Restore(est);
            if (enDos) g.DrawString(cuanto, fe, su, new RectangleF(r.X, r.Y + 25 * e, r.Width, 16 * e), med); else if (num) g.DrawString(cuanto, nu, su, new RectangleF(r.X + 29 * e, 0, r.Width - 29 * e, H), izq);
        }
        if (arrastra && tomada != null) {
            float jx; if (junta == null || !enX.TryGetValue(junta, out jx)) Imagen(g, tomada, Vert ? W / 2f : dedoX, Vert ? dedoX : H / 2f, 31 * e, os); else { jx += Paso / 2 + 7 * e; Imagen(g, tomada, Vert ? W / 2f : jx, Vert ? jx : H / 2f, 19 * e, os); } // los dos a la vista, uno al lado del otro
        }
    }
    static void Pila(Graphics g, Color c, int n, bool carga) {
        using (Pen p = new Pen(c, 1.8f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round }) using (SolidBrush b = new SolidBrush(c)) {
            using (GraphicsPath q = Redondo(new RectangleF(2, 7, 18, 10.5f), 2.5f)) g.DrawPath(p, q); g.DrawLine(p, 22.3f, 11, 22.3f, 13.5f); if (carga) g.FillPolygon(b, new[] { new PointF(12, 8.5f), new PointF(7.5f, 13), new PointF(10.5f, 13), new PointF(9.8f, 16.2f), new PointF(14.5f, 11.6f), new PointF(11.4f, 11.6f) }); else g.FillRectangle(b, 4.2f, 9.2f, Math.Max(1.2f, 13.6f * n / 100f), 6.1f);
        }
    }
    void Dibujito(Graphics g, string q, float x, float y, float t, Color c) {
        Color sol = Color.FromArgb(224, 166, 58), agua = Color.FromArgb(91, 155, 213); GraphicsState s = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(t / 24, t / 24);
        using (Pen p = new Pen(c, 1.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) using (Pen so = new Pen(sol, 1.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) using (Pen ag = new Pen(agua, 1.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) {
            Action<float, float> nube = (nx, ny) => { using (GraphicsPath k = new GraphicsPath()) { k.AddArc(nx, ny + 5, 8, 8, 90, 180); k.AddArc(nx + 4, ny, 10.5f, 10.5f, 190, 160); k.AddArc(nx + 11, ny + 6, 7, 7, 270, 180); k.CloseFigure(); g.DrawPath(p, k); } };
            if (q == "falta") { g.DrawEllipse(p, 4.5f, 6, 15, 15); g.DrawLine(p, 12, 10, 12, 13.5f); g.DrawLine(p, 9.5f, 2.5f, 14.5f, 2.5f); }
            else if (q == "sol") { g.DrawEllipse(so, 8, 8, 8, 8); for (int i = 0; i < 8; i++) { double w = i * Math.PI / 4; g.DrawLine(so, 12 + 7.2f * (float)Math.Cos(w), 12 + 7.2f * (float)Math.Sin(w), 12 + 9 * (float)Math.Cos(w), 12 + 9 * (float)Math.Sin(w)); } }
            else if (q == "luna") Simbolo(g, "luz", Color.FromArgb(169, 163, 224), false);
            else if (q == "nubes") nube(3, 6); else if (q == "algo") { if (Dia) { g.DrawArc(so, 11, 3, 8, 8, 200, 190); g.DrawLine(so, 15, .8f, 15, 1.2f); g.DrawLine(so, 21.6f, 7, 22, 7); } nube(2, 8); }
            else { nube(3, 2.5f); if (q == "niebla") { g.DrawLine(p, 5, 18.5f, 19, 18.5f); g.DrawLine(p, 7, 22, 17, 22); } else if (q == "tormenta") g.DrawLines(so, new[] { new PointF(13, 16.5f), new PointF(10.5f, 19.5f), new PointF(13.5f, 19.5f), new PointF(11.5f, 23) }); else if (q == "nieve") { g.DrawLine(ag, 8, 19, 8.1f, 19); g.DrawLine(ag, 12, 21.5f, 12.1f, 21.5f); g.DrawLine(ag, 16, 19, 16.1f, 19); } else { g.DrawLine(ag, 8.5f, 18.5f, 7.5f, 22); g.DrawLine(ag, 12.5f, 18.5f, 11.5f, 22); g.DrawLine(ag, 16.5f, 18.5f, 15.5f, 22); } }
        } g.Restore(s);
    }
    public bool Dia = true;
    // abierta: una ficha detrás del ícono, y otra asomando si tiene varias ventanas. La del frente, con el color de Solapita
    void Ficha(Graphics g, RectangleF z, float r, int ventanas, bool frente, bool sobre, bool os) {
        if (ventanas == 0) { if (sobre) using (GraphicsPath q = Redondo(z, r)) using (SolidBrush c = new SolidBrush(os ? Color.FromArgb(46, 56, 63) : Color.FromArgb(217, 226, 231))) g.FillPath(c, q); return; }
        // las demás abiertas van apenas marcadas, así la del frente se ve de un vistazo
        Color fondo = frente ? (os ? Color.FromArgb(sobre ? 66 : 54, sobre ? 142 : 126, sobre ? 137 : 121) : Color.FromArgb(sobre ? 104 : 122, sobre ? 190 : 201, sobre ? 183 : 195)) : os ? Color.FromArgb(sobre ? 56 : 41, sobre ? 67 : 50, sobre ? 75 : 56) : Color.FromArgb(sobre ? 246 : 226, sobre ? 249 : 232, sobre ? 250 : 236), filo = os ? Color.FromArgb(150, 224, 217) : Color.FromArgb(15, 116, 109);
        if (ventanas > 1) { RectangleF a = new RectangleF(z.X + 5 * e, z.Y + 3 * e, z.Width - 4 * e, z.Height - 6 * e); z.Width -= 2 * e; using (GraphicsPath q = Redondo(a, r)) using (SolidBrush c = new SolidBrush(os ? Color.FromArgb(frente ? 37 : 60, frente ? 86 : 72, frente ? 83 : 80) : Color.FromArgb(frente ? 84 : 200, frente ? 160 : 210, frente ? 153 : 216))) g.FillPath(c, q); }
        using (GraphicsPath q = Redondo(z, r)) { using (SolidBrush c = new SolidBrush(fondo)) g.FillPath(c, q); if (frente) using (Pen l = new Pen(filo, 1.6f * e)) g.DrawPath(l, q); }
    }
    void Imagen(Graphics g, Grupo p, float cx, float cy, float t, bool os) {
        RectangleF d = new RectangleF((float)Math.Round(cx - t / 2), (float)Math.Round(cy - t / 2), t, t); Color viva = os ? Color.FromArgb(102, 194, 187) : Color.FromArgb(15, 116, 109);
        if (p.dentro != null) {
            // carpeta: una cajita con los primeros cuatro
            using (GraphicsPath q = Redondo(new RectangleF(d.X - 1, d.Y - 1, t + 2, t + 2), 7 * e)) { using (SolidBrush c = new SolidBrush(os ? Color.FromArgb(70, 84, 93) : Color.FromArgb(200, 211, 217))) g.FillPath(c, q); }
            float m = t * .38f, s = t * .08f; for (int i = 0; i < Math.Min(4, p.dentro.Count); i++) Imagen(g, p.dentro[i], d.X + s + m / 2 + i % 2 * (m + s), d.Y + s + m / 2 + i / 2 * (m + s), m, os); return;
        }
        Bitmap ic = Icono(p); if (ic != null) { g.DrawImage(ic, d); return; }
        using (GraphicsPath q = Redondo(d, t / 4)) using (SolidBrush c = new SolidBrush(viva)) g.FillPath(c, q); using (Font f = new Font("Segoe UI Semibold", t * .5f, FontStyle.Regular, GraphicsUnit.Pixel)) using (StringFormat c = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) using (SolidBrush q = new SolidBrush(os ? Color.FromArgb(27, 33, 38) : Color.White)) g.DrawString(p.n == "" ? "?" : p.n.Substring(0, 1).ToUpper(), f, q, d, c);
    }
    static void Caja(Graphics g, Pen p, float x, float y, float w, float h, float r) { using (GraphicsPath c = Redondo(new RectangleF(x, y, w, h), r)) g.DrawPath(p, c); }
    static PointF[] Puntos(params float[] v) { PointF[] r = new PointF[v.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new PointF(v[2 * i], v[2 * i + 1]); return r; }
    static void Simbolo(Graphics g, string q, Color c, bool lleno) {
        using (Pen p = new Pen(c, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) switch (q) {
            case "inicio-puntos": using (SolidBrush b = new SolidBrush(c)) for (int i = 0; i < 9; i++) g.FillEllipse(b, 3.2f + i % 3 * 6.8f, 3.2f + i / 3 * 6.8f, 4, 4); break;
            case "inicio-circulos": using (SolidBrush b = new SolidBrush(c)) foreach (PointF o in Puntos(3, 3, 12.7f, 3, 3, 12.7f, 12.7f, 12.7f)) g.FillEllipse(b, o.X, o.Y, 8.3f, 8.3f); break;
            case "inicio-petalos": using (SolidBrush b = new SolidBrush(c)) for (int i = 0; i < 4; i++) { GraphicsState s = g.Save(); g.TranslateTransform(12, 12); g.RotateTransform(90 * i); using (GraphicsPath t = new GraphicsPath()) { t.AddLine(-.9f, -.9f, -.9f, -5); t.AddArc(-9.3f, -9.3f, 8.4f, 8.4f, 0, -270); t.CloseFigure(); g.FillPath(b, t); } g.Restore(s); } break;
            case "inicio-gema": g.DrawPolygon(p, Puntos(7, 3.5f, 17, 3.5f, 21.5f, 9.5f, 12, 21, 2.5f, 9.5f)); g.DrawLine(p, 2.5f, 9.5f, 21.5f, 9.5f); g.DrawLines(p, Puntos(7, 3.5f, 9, 9.5f, 12, 21, 15, 9.5f, 17, 3.5f)); break;
            case "inicio-solapita": Caja(g, p, 3, 3.5f, 18, 17, 4); using (SolidBrush b = new SolidBrush(c)) using (GraphicsPath t = Redondo(new RectangleF(13.5f, 6.5f, 5, 11), 1.8f)) g.FillPath(b, t); break;
            default: if (!q.StartsWith("inicio")) break; using (SolidBrush b = new SolidBrush(c)) foreach (PointF o in Puntos(3, 3, 12.7f, 3, 3, 12.7f, 12.7f, 12.7f)) using (GraphicsPath t = Redondo(new RectangleF(o.X, o.Y, 8.3f, 8.3f), 1.8f)) g.FillPath(b, t); break;
            case "luz": using (GraphicsPath t = new GraphicsPath()) { t.AddArc(4.5f, 3.5f, 16, 16, 28, 214); t.AddBezier(8.7f, 4.5f, 7.5f, 10.5f, 12.5f, 16.2f, 19.6f, 15.3f); t.CloseFigure(); if (lleno) using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, t); g.DrawPath(p, t); } break;
            case "buscar": g.DrawEllipse(p, 4.5f, 4.5f, 13, 13); g.DrawLine(p, 16, 16, 20.5f, 20.5f); break;
            case "bandeja": g.DrawLines(p, Puntos(6, 14.5f, 12, 9, 18, 14.5f)); break;
            case "ram": g.DrawRectangle(p, 3, 7, 18, 10); g.DrawLine(p, 8, 10.5f, 8, 13.5f); g.DrawLine(p, 12, 10.5f, 12, 13.5f); g.DrawLine(p, 16, 10.5f, 16, 13.5f); break;
            case "cpu": Caja(g, p, 6, 6, 12, 12, 2); g.DrawRectangle(p, 10, 10, 4, 4); foreach (float k in new[] { 9f, 15f }) { g.DrawLine(p, k, 3, k, 6); g.DrawLine(p, k, 18, k, 21); g.DrawLine(p, 3, k, 6, k); g.DrawLine(p, 18, k, 21, k); } break;
            case "red": g.DrawLines(p, Puntos(5, 4, 19, 4, 19, 16, 16, 16, 16, 20, 8, 20, 8, 16, 5, 16, 5, 4)); g.DrawLine(p, 9, 4, 9, 8); g.DrawLine(p, 12, 4, 12, 8); g.DrawLine(p, 15, 4, 15, 8); break;
            case "sonido": g.DrawLines(p, Puntos(4, 9.5f, 4, 14.5f, 7.5f, 14.5f, 12, 18.5f, 12, 5.5f, 7.5f, 9.5f, 4, 9.5f)); g.DrawArc(p, 11, 8, 8, 8, -50, 100); g.DrawArc(p, 8, 5, 14, 14, -45, 90); break;
            case "avisos": g.DrawArc(p, 6, 5, 12, 12, 180, 180); g.DrawLines(p, Puntos(6, 11, 6, 16, 4.5f, 18, 19.5f, 18, 18, 16, 18, 11)); g.DrawLine(p, 10.5f, 21, 13.5f, 21); break;
        }
    }

    public Rectangle Lugar { get { return lugar; } }
    public void Foto(string f) { int W = lugar.Width, H = lugar.Height; using (Bitmap b = new Bitmap(W, H + 20)) using (Graphics g = Graphics.FromImage(b)) { if (Junto < 0) g.Clear(Color.FromArgb(40, 84, 100)); using (Bitmap c = new Bitmap(W, H + 20)) { using (Graphics x = Graphics.FromImage(c)) { DateTime y = DateTime.Now; x.TranslateTransform(0, 20); Dibujar(x, W, H, Solapita.Oscuro(), Idi.Hora(y), Fecha(y)); } g.DrawImage(c, 0, Junto < 0 ? -10 : 0, W, H + 20); } b.Save(f); } }
    public void FotoCarpeta(string f) { if (abierta != null) using (Bitmap b = abierta.Dibujo()) b.Save(f); }
    public List<Lanzador.Cosa> Abiertas() { List<Lanzador.Cosa> r = new List<Lanzador.Cosa>(); foreach (Grupo g in Plano(grupos)) foreach (IntPtr h0 in g.v) { IntPtr h = h0; r.Add(new Lanzador.Cosa { n = Titulo(h), h = h, abre = delegate { Traer(h); } }); } return r; }
    public Bitmap IconoDe(IntPtr h) { Grupo g = Plano(grupos).Find(x => x.v.Contains(h)); return g == null ? null : Icono(g); }
    // los mismos programas, para mostrarlos en el panel
    internal List<Grupo> Sueltos() { return Plano(grupos); } internal static string ClaveDe(Grupo g) { return g.fijo != null ? g.fijo.ruta : g.clave; }
    internal void TocarSuelto(Grupo g, string q, Point p) { if (q == "menu" || q == "abre" && g.v.Count > 1) MenuDe(g, p.X, p.Y); else if (q == "otra" || g.v.Count == 0) Abrir(g); else Alternar(g.v[0]); }
    // para las pruebas: qué hay y dónde
    public string Describir() { StringBuilder b = new StringBuilder(); foreach (Pieza p in piezas) b.Append(p.que).Append(';').Append((int)(Ini(p) + Largo(p) / 2)).Append(';').Append(p.g == null ? "" : p.g.n + ";" + p.g.Ventanas + ";" + (p.g.fijo != null) + ";" + p.g.Tiene(activa) + ";" + (p.g.dentro != null ? p.g.dentro.Count > 0 : Icono(p.g) != null) + ";" + (p.g.dentro == null ? "" : string.Join("+", p.g.dentro.ConvertAll(x => x.n).ToArray()))).Append('\n'); return b.ToString(); }

    // ---- arrastrar: los demás se corren para hacerle lugar. Quieto un ratito encima de otro, los junta en una carpeta
    Grupo tomada, junta, cerca; bool arrastra, soltando, cae, sucio; int desdeX, hueco; float dedoX; DateTime cercaDesde, pasoA; readonly Dictionary<Grupo, float> enX = new Dictionary<Grupo, float>(); Timer corre; const int Ratito = 600;
    List<Pieza> Otras() { return piezas.FindAll(p => p.g != null && p.g != tomada); }
    float Ini0 { get { Pieza p = piezas.Find(x => x.g != null); return p == null ? 0 : Ini(p); } } float Paso { get { Pieza p = piezas.Find(x => x.g != null); return p == null ? 1 : Math.Max(1, Largo(p)); } }
    void Movio(object o, MouseEventArgs m) {
        if (cae) return; if (tomada == null) { Sobre(Cual(m.Location)); return; } float d = Eje(m.Location); if (!arrastra && Math.Abs(d - desdeX) < 8 * e) return;
        if (!arrastra) { Repintar(); Pieza hoy = piezas.Find(p => p.g != null && (p.g == tomada || (tomada.fijo != null ? p.g.fijo == tomada.fijo : p.g.fijo == null && p.g.clave == tomada.clave))); if (hoy == null) { tomada = null; return; } tomada = hoy.g; // la lista pudo rehacerse desde que se apretó
            arrastra = true; Cerrar(); ayuda.Hide(this); sobre = -1; hueco = Otras().FindAll(p => p.g.fijo != null).FindIndex(p => Ini(p) > desdeX); if (hueco < 0) hueco = Otras().FindAll(p => p.g.fijo != null).Count; enX.Clear(); foreach (Pieza p in Otras()) enX[p.g] = Ini(p); Andar(); }
        dedoX = d; List<Pieza> l = Otras(); int fijas = l.FindAll(p => p.g.fijo != null).Count, n = (int)Math.Floor((d - Ini0) / Paso); float fr = (d - Ini0) / Paso - n; Grupo c = null;
        // pasado el otro ícono, ocupa su lugar; mientras está encima, espera por si es para juntarlos
        if (n < 0) hueco = 0; else if (n > l.Count) hueco = fijas; else if (n > hueco) { if (fr > .72f) hueco = Math.Min(fijas, n); else { hueco = Math.Min(fijas, n - 1); c = n - 1 < l.Count ? l[n - 1].g : null; } } else if (n < hueco) { if (fr < .28f) hueco = n; else { hueco = Math.Min(fijas, n + 1); c = l[n].g; } }
        if (c != null && (c.fijo == null || tomada.dentro != null)) c = null; if (c != cerca) { cerca = c; cercaDesde = DateTime.UtcNow; junta = null; } sucio = true; // se dibuja en el próximo cuadro: el mouse avisa muchas más veces de las que se ven
    }
    float Lugar0(int i) { return Ini0 + (i < hueco ? i : i + 1) * Paso; }
    void Andar() {
        if (corre == null) { corre = new Timer { Interval = 10 }; corre.Tick += delegate {
            if (!arrastra) { corre.Stop(); return; } DateTime a = DateTime.UtcNow; float k = Fluidez.Hay ? (float)(1 - Math.Exp(-Math.Min(50, (a - pasoA).TotalMilliseconds) / 55)) : 1; pasoA = a; bool cambia = sucio; sucio = false; List<Pieza> l = Otras();
            for (int i = 0; i < l.Count; i++) { float x, va = Lugar0(i); if (!enX.TryGetValue(l[i].g, out x)) x = va; if (Math.Abs(va - x) > .4f) { x += (va - x) * k; if (Math.Abs(va - x) < .5f) x = va; cambia = true; } enX[l[i].g] = x; }
            if (cae) { float va = junta != null ? enX[junta] + Paso / 2 : Ini0 + (hueco + .5f) * Paso; dedoX += (va - dedoX) * Math.Max(k, .2f); if (Math.Abs(va - dedoX) < 1.5f) { Dejo(); return; } cambia = true; }
            else if (cerca != null && junta == null && a - cercaDesde >= TimeSpan.FromMilliseconds(Ratito)) { junta = cerca; cambia = true; }
            if (cambia) Repintar();
        }; } pasoA = DateTime.UtcNow; corre.Start();
    }
    Fijo Fijado(Grupo g) { return g.fijo ?? new Fijo { n = g.n, exe = g.exe, id = g.id, ruta = g.id.IndexOf('!') > 0 ? "shell:AppsFolder\\" + g.id : g.exe }; }
    void Dejo() {
        soltando = true; Grupo g = tomada, j = junta; int k = hueco, fijas = Otras().FindAll(p => p.g.fijo != null).Count; arrastra = cae = false; if (corre != null) corre.Stop(); tomada = junta = cerca = null; enX.Clear(); if (g.fijo == null && j == null && k >= fijas) { dibujada = ""; Mirar(); soltando = false; return; } // una abierta sin fijar que vuelve a su lado no se fija
        Fijo f = Fijado(g); Fijos.Remove(f);
        if (j != null) Juntar(f, j.fijo); else Fijos.Insert(Math.Max(0, Math.Min(Fijos.Count, k)), f); Guarda(); dibujada = ""; Mirar(); soltando = false;
    }
    void Juntar(Fijo f, Fijo con) { if (con.hijos != null) { con.hijos.Add(f); return; } int i = Fijos.IndexOf(con); if (i < 0) { Fijos.Add(f); return; } Fijos[i] = new Fijo { n = Idi.T("Carpeta"), hijos = new List<Fijo> { con, f } }; }
    public void Fijar(string id, string n) { if (Fijos.Exists(f => f.id == id || f.hijos != null && f.hijos.Exists(h => h.id == id))) return; Fijos.Add(new Fijo { id = id, n = n, ruta = "shell:AppsFolder\\" + id }); Listo(); }
    void Quitar(Fijo f) { Fijos.Remove(f); foreach (Fijo c in Fijos.ToArray()) if (c.hijos != null && c.hijos.Remove(f)) { if (c.hijos.Count == 0) Fijos.Remove(c); } }
    void Listo() { Guarda(); dibujada = ""; Mirar(); }

    // ---- carpeta abierta, arriba de la barra
    Desplegada abierta; Grupo DeCarpeta(Fijo f) { return grupos.Find(g => g.fijo == f); }
    void Desplegar(Pieza p) { if (abierta != null && abierta.De == p.g.fijo) return; Cerrar(); ayuda.Hide(this); abierta = new Desplegada(this, p.g.fijo, p.r); abierta.Show(); abierta.AlDia(); }
    void Cerrar() { if (abierta != null) { Desplegada a = abierta; abierta = null; a.Close(); } }
    bool SobreCarpeta(Point c, Fijo f) { foreach (Pieza p in piezas) if (p.g != null && p.g.fijo == f) return RectangleF.Inflate(Vert ? new RectangleF(lugar.X, lugar.Y + p.r.Y, lugar.Width, p.r.Height) : new RectangleF(lugar.X + p.r.X, lugar.Y, p.r.Width, lugar.Height), Vert ? 10 * e : 0, Vert ? 0 : 10 * e).Contains(c); return false; }
    class Desplegada : Form {
        readonly Inferior b; public readonly Fijo De; readonly RectangleF ancla; readonly float e; readonly Timer t = new Timer { Interval = 80 }; int afuera, sobre = -1, W, H, col; Rectangle lugar; string dibujada = "";
        const int An = 86, Al = 80, Bo = 10, Ti = 30;
        public Desplegada(Inferior b, Fijo f, RectangleF ancla) {
            this.b = b; De = f; this.ancla = ancla; e = b.e; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Text = "Solapita, carpeta"; AutoScaleMode = AutoScaleMode.None;
            MouseMove += delegate(object o, MouseEventArgs m) { int i = Cual(m.Location); if (i != sobre) { sobre = i; Cursor = i < 0 ? Cursors.Default : Cursors.Hand; AlDia(); } };
            MouseUp += delegate(object o, MouseEventArgs m) { int i = Cual(m.Location); Grupo g = b.DeCarpeta(De); if (i < 0 || g == null || i >= g.dentro.Count) return; Grupo d = g.dentro[i]; if (m.Button == MouseButtons.Right) b.MenuDe(d, lugar.X + (int)((Bo + (i % col) * An) * e), lugar.Y + (int)((Ti + Bo + (i / col) * Al) * e)); else { if (m.Button == MouseButtons.Middle || d.v.Count == 0) b.Abrir(d); else if (d.v.Count == 1) b.Alternar(d.v[0]); else { b.MenuDe(d, lugar.X + (int)((Bo + (i % col) * An) * e), lugar.Y + (int)((Ti + Bo + (i / col) * Al) * e)); return; } b.Cerrar(); } };
            t.Tick += delegate { Point c = Programa.MouseDePrueba ?? Cursor.Position; if (b.menu != null || Rectangle.Inflate(lugar, (int)(12 * e), (int)(12 * e)).Contains(c) || b.SobreCarpeta(c, De)) { afuera = 0; return; } if (++afuera >= 4) b.Cerrar(); }; t.Start(); FormClosed += delegate { t.Dispose(); };
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08080088; return c; } }
        protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }
        int Cual(Point p) { float x = p.X / e - Bo, y = p.Y / e - Bo - Ti; if (x < 0 || y < 0 || x >= col * An) return -1; int i = (int)(y / Al) * col + (int)(x / An); return i < De.hijos.Count ? i : -1; }
        public void AlDia() {
            Grupo g = b.DeCarpeta(De); if (g == null || !IsHandleCreated) { if (g == null) b.Cerrar(); return; } StringBuilder s = new StringBuilder(); s.Append(sobre).Append(De.n).Append(b.activa).Append(Solapita.Oscuro()); foreach (Grupo d in g.dentro) s.Append(d.clave).Append(d.v.Count).Append(','); if (s.ToString() == dibujada) return; dibujada = s.ToString();
            int n = g.dentro.Count; col = Math.Max(1, n <= 4 ? n : n <= 6 ? 3 : 4); W = (int)((2 * Bo + Math.Max(col, 2) * An) * e); H = (int)((2 * Bo + Ti + (n + col - 1) / col * Al) * e); lugar = b.Donde(ancla, W, H);
            using (Bitmap m = Dibujo()) Pestana.Subir(Handle, m, lugar.Location, 255);
        }
        public Bitmap Dibujo() {
            Grupo g = b.DeCarpeta(De); bool os = Solapita.Oscuro(); Bitmap m = new Bitmap(W, H, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics x = Graphics.FromImage(m)) {
                x.SmoothingMode = SmoothingMode.AntiAlias; x.PixelOffsetMode = PixelOffsetMode.HighQuality; x.InterpolationMode = InterpolationMode.HighQualityBicubic; x.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; Color tinta = os ? Color.FromArgb(233, 237, 239) : Color.FromArgb(26, 34, 40), suave = os ? Color.FromArgb(160, 172, 180) : Color.FromArgb(80, 94, 104);
                using (GraphicsPath p = Redondo(new RectangleF(.5f, .5f, W - 1, H - 1), 13 * e)) { using (SolidBrush q = new SolidBrush(os ? Color.FromArgb(27, 33, 38) : Color.FromArgb(238, 242, 245))) x.FillPath(q, p); using (Pen l = new Pen(os ? Color.FromArgb(34, 255, 255, 255) : Color.FromArgb(44, 20, 30, 40), 1)) x.DrawPath(l, p); }
                using (Font f = new Font("Segoe UI", 12 * e, FontStyle.Regular, GraphicsUnit.Pixel)) using (Font fu = new Font("Segoe UI Semibold", 13 * e, FontStyle.Regular, GraphicsUnit.Pixel)) using (SolidBrush ti = new SolidBrush(tinta)) using (SolidBrush su = new SolidBrush(suave)) using (StringFormat c = new StringFormat { Alignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap }) using (StringFormat iz = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap }) {
                    x.DrawString(De.n, fu, su, new RectangleF((Bo + 4) * e, (Bo + 1) * e, W - 2 * (Bo + 4) * e, 20 * e), iz);
                    for (int i = 0; i < g.dentro.Count; i++) { Grupo d = g.dentro[i]; RectangleF z = new RectangleF((Bo + i % col * An + 2) * e, (Bo + Ti + i / col * Al + 1) * e, (An - 4) * e, (Al - 4) * e); b.Ficha(x, z, 10 * e, d.v.Count, d.v.Contains(b.activa), i == sobre, os); b.Imagen(x, d, z.X + z.Width / 2, z.Y + 27 * e, 34 * e, os); x.DrawString(d.n, f, ti, new RectangleF(z.X + 3 * e, z.Y + 51 * e, z.Width - 6 * e, 20 * e), c); }
                }
            }
            return m;
        }
    }
    // la pregunta por un nombre: de una carpeta o de una pestaña de Inicio
    void Nombrar(Fijo c) { string t = Preguntar(Idi.T("Nombre de la carpeta"), c.n, 30); if (t != "") { c.n = t; Listo(); } }
    public static string Preguntar(string titulo, string texto, int largo) {
        float e; using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) e = g.DpiX / 96f; bool os = Solapita.Oscuro(); using (Form f = new Form { Text = titulo, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, TopMost = true, StartPosition = FormStartPosition.CenterScreen, AutoScaleMode = AutoScaleMode.None, ClientSize = new Size((int)(320 * e), (int)(104 * e)), Font = new Font("Segoe UI", 10), BackColor = os ? Color.FromArgb(27, 33, 38) : Color.FromArgb(238, 242, 245), ForeColor = os ? Color.FromArgb(233, 237, 239) : Color.FromArgb(26, 34, 40) }) {
            TextBox t = new TextBox { Text = texto, MaxLength = largo, Bounds = new Rectangle((int)(16 * e), (int)(16 * e), (int)(288 * e), (int)(28 * e)), BackColor = os ? Color.FromArgb(46, 56, 63) : Color.White, ForeColor = f.ForeColor, BorderStyle = BorderStyle.FixedSingle };
            Button si = new Button { Text = Idi.T("Guardar"), DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = os ? Color.FromArgb(102, 194, 187) : Color.FromArgb(15, 116, 109), ForeColor = os ? Color.FromArgb(16, 32, 31) : Color.White, Bounds = new Rectangle((int)(214 * e), (int)(58 * e), (int)(90 * e), (int)(32 * e)) }; si.FlatAppearance.BorderSize = 0;
            f.Controls.Add(t); f.Controls.Add(si); f.AcceptButton = si; f.Shown += delegate { int o = os ? 1 : 0; DwmSetWindowAttribute(f.Handle, 20, ref o, 4); f.Activate(); t.SelectAll(); t.Focus(); }; f.KeyPreview = true; f.KeyDown += delegate(object o, KeyEventArgs k) { if (k.KeyCode == Keys.Escape) f.Close(); };
            return f.ShowDialog() == DialogResult.OK ? t.Text.Trim() : "";
        }
    }

    // ---- toques
    public static void Tecla(params byte[] t) { foreach (byte k in t) keybd_event(k, 0, 0, TeclaWindows.Propia); for (int i = t.Length - 1; i >= 0; i--) keybd_event(t[i], 0, 2, TeclaWindows.Propia); }
    Bandeja.Icono ultimoIc; DateTime ultimoToque; public Func<List<Bandeja.Icono>> Vista; public Action<Bandeja.Icono, MouseButtons, bool> TocaIcono; public Action<string, string> CierraApp;
    // solo si se sabe qué proceso es y no lo comparte con otro ícono, como una página instalada con su navegador
    bool SeCierra(Grupo g) { if (CierraApp == null || Pwa(g.id) || g.exe != "" && !Fondo.SePuede(g.exe) || g.exe == "" && g.id.IndexOf('!') < 0) return false; if (g.exe != "" && Plano(grupos).Exists(x => x != g && x.v.Count > 0 && string.Equals(x.exe, g.exe, StringComparison.OrdinalIgnoreCase))) return false; return g.v.Count > 0 || Fondo.De(g.exe, g.id).Count > 0; }
    public bool Acomoda; public void CerrarPorNombre(string n) { Grupo g = Plano(grupos).Find(x => x.n == n); if (g != null && SeCierra(g)) CierraApp(g.exe, g.id); } // en las pruebas
    void Solto(object o, MouseEventArgs m) {
        if (cae) return; if (arrastra) { if (Fluidez.Hay) cae = true; else Dejo(); return; } tomada = null; int i = Cual(m.Location); ayuda.Hide(this); if (i >= 0 && piezas[i].ic != null && !Acomoda && TocaIcono != null) { Bandeja.Icono ic = piezas[i].ic; bool dos = m.Button == MouseButtons.Left && ultimoIc == ic && DateTime.UtcNow - ultimoToque < TimeSpan.FromMilliseconds(SystemInformation.DoubleClickTime); ultimoIc = dos ? null : ic; ultimoToque = DateTime.UtcNow; TocaIcono(ic, m.Button, dos); return; } if (m.Button == MouseButtons.Right) { if (i >= 0 && piezas[i].g != null) MenuDe(piezas[i].g, int.MinValue, (int)Ini(piezas[i])); else Toca("menu", Cursor.Position); return; } if (i < 0 || piezas[i].que == "mover" || Acomoda && piezas[i].g == null) return; Pieza p = piezas[i];
        if (p.g != null && p.g.dentro != null) { Desplegar(p); return; }
        if (p.g != null) { if (m.Button == MouseButtons.Middle || p.g.v.Count == 0) Abrir(p.g); else if (m.Button == MouseButtons.Left) { if (p.g.v.Count == 1) Alternar(p.g.v[0]); else MenuDe(p.g, int.MinValue, (int)Ini(p)); } return; }
        if (m.Button != MouseButtons.Left) return; if (DePrueba) { Toca(p.que, Cursor.Position); return; }
        switch (p.que) { case "inicio": if (!Propio) Tecla(0x5B); else Toca("inicio", Cursor.Position); break; case "avisos": Tecla(0x5B, Programa.Compilado >= 22000 ? (byte)0x4E : (byte)0x41); break; default: Toca(p.que, Cursor.Position); break; }
    }
    void Alternar(IntPtr h) { if (h == activa && !IsIconic(h)) { ShowWindowAsync(h, 6); activa = IntPtr.Zero; Repintar(); return; } Traer(h); activa = h; Repintar(); } // se marca ya, sin esperar a que Windows confirme
    static void Traer(IntPtr h) { if (IsIconic(h)) ShowWindowAsync(h, 9); SetForegroundWindow(h); }
    void Abrir(Grupo g) { string r = g.fijo != null && g.fijo.ruta != "" ? g.fijo.ruta : g.id.IndexOf('!') > 0 ? "shell:AppsFolder\\" + g.id : g.exe; if (r == "") return; try { Process.Start(new ProcessStartInfo(r) { UseShellExecute = true }); } catch (System.ComponentModel.Win32Exception x) { if (x.NativeErrorCode != 1223) Registra(x); } catch (FileNotFoundException x) { Registra(x); } }
    void MenuDe(Grupo g, int x, int y) {
        ContextMenuStrip c = Menu(); if (g.dentro != null) { c.Items.Add(Idi.T("Cambiar el nombre"), null, delegate { Nombrar(g.fijo); }); Mover(c, g.fijo); c.Items.Add(Idi.T("Deshacer la carpeta"), null, delegate { int k = Fijos.IndexOf(g.fijo); Fijos.RemoveAt(k); Fijos.InsertRange(k, g.fijo.hijos); Cerrar(); Listo(); }); Mostrar(c, x, y); return; }
        foreach (IntPtr h0 in g.v) { IntPtr h = h0; c.Items.Add(Corto(Titulo(h)), Icono(g), delegate { Traer(h); }); } if (g.v.Count > 0) c.Items.Add(new ToolStripSeparator());
        c.Items.Add(g.v.Count > 0 ? Idi.T("Abrir otra") : Idi.T("Abrir"), null, delegate { Abrir(g); }); Fijo en = g.fijo == null ? null : Fijos.Find(f => f.hijos != null && f.hijos.Contains(g.fijo));
        if (en != null) c.Items.Add(Idi.T("Sacar de la carpeta"), null, delegate { int k = Fijos.IndexOf(en); Quitar(g.fijo); Fijos.Insert(Math.Min(Fijos.Count, k + 1), g.fijo); Listo(); });
        else { ToolStripMenuItem a = new ToolStripMenuItem(Idi.T("Poner en una carpeta")); foreach (Fijo f0 in Fijos) if (f0.hijos != null) { Fijo f = f0; a.DropDownItems.Add(f.n, null, delegate { Fijo w = Fijado(g); Fijos.Remove(w); f.hijos.Add(w); Listo(); }); } a.DropDownItems.Add(Idi.T("Carpeta nueva"), null, delegate { Fijo w = Fijado(g); int k = Fijos.IndexOf(w); if (k >= 0) Fijos.RemoveAt(k); else k = Fijos.Count; Fijo f = new Fijo { n = Idi.T("Carpeta"), hijos = new List<Fijo> { w } }; Fijos.Insert(k, f); Listo(); Nombrar(f); }); c.Items.Add(a); if (g.fijo != null) Mover(c, g.fijo); }
        if (g.fijo != null) c.Items.Add(Idi.T("Desfijar de la barra"), null, delegate { Quitar(g.fijo); Listo(); }); else c.Items.Add(Idi.T("Fijar a la barra"), null, delegate { Fijos.Add(Fijado(g)); Listo(); });
        if (g.v.Count > 0) c.Items.Add(g.v.Count == 1 ? Idi.T("Cerrar la ventana") : Idi.T("Cerrar todas las ventanas"), null, delegate { foreach (IntPtr h in g.v.ToArray()) PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); }); if (SeCierra(g)) c.Items.Add(Idi.T("Cerrar la aplicación"), null, delegate { CierraApp(g.exe, g.id); });
        Mostrar(c, x, y);
    }
    void Mover(ContextMenuStrip c, Fijo f) { int k = Fijos.IndexOf(f); if (k > 0) c.Items.Add(Idi.T("Mover a la izquierda"), null, delegate { Cambiar(k, k - 1); }); if (k >= 0 && k < Fijos.Count - 1) c.Items.Add(Idi.T("Mover a la derecha"), null, delegate { Cambiar(k, k + 1); }); }
    void Cambiar(int a, int b) { Fijo x = Fijos[a]; Fijos[a] = Fijos[b]; Fijos[b] = x; Guarda(); Mirar(); }
    public static new ContextMenuStrip Menu() { return Menus.Nuevo(); }
    ContextMenuStrip menu; // en la barra, del lado de adentro de la pantalla; x mínimo avisa que y es la posición a lo largo de la barra
    public void Mostrar(ContextMenuStrip c, Point p) { Mostrar(c, int.MinValue, (int)Eje(new PointF(p.X - lugar.X, p.Y - lugar.Y))); }
    void Mostrar(ContextMenuStrip c, int x, int y) { menu = c; Menus.Vestir(c); c.Closed += delegate { if (menu == c) menu = null; BeginInvoke((Action)c.Dispose); }; SetForegroundWindow(Handle); int a = (int)(6 * e); if (x != int.MinValue) c.Show(new Point(x, y - a), ToolStripDropDownDirection.AboveRight); else if (Borde == 3) c.Show(new Point(lugar.X + y, lugar.Y - a), ToolStripDropDownDirection.AboveRight); else if (Borde == 1) c.Show(new Point(lugar.X + y, lugar.Bottom + a), ToolStripDropDownDirection.BelowRight); else if (Borde == 0) c.Show(new Point(lugar.Right + a, lugar.Y + y), ToolStripDropDownDirection.BelowRight); else c.Show(new Point(lugar.X - a, lugar.Y + y), ToolStripDropDownDirection.BelowLeft); }

    delegate bool Recorre(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(Recorre f, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder b, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder b, int n);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int n);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint n);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int n);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")] static extern IntPtr SendMessageTimeoutW(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint t, out IntPtr r);
    static IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint t) { IntPtr r; return SendMessageTimeoutW(h, m, w, l, f, t, out r) == IntPtr.Zero ? IntPtr.Zero : r; }
    [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")] static extern IntPtr GetClassLongPtr(IntPtr h, int n);
    [DllImport("user32.dll")] static extern void keybd_event(byte k, byte s, uint f, UIntPtr x);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string s);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool h, uint p);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(IntPtr p, ref uint n, StringBuilder b);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr p, int f, StringBuilder b, ref int n);
}

partial class Solapita {
    // inf es la barra de los programas; tope, la fina de arriba, si se eligió
    Inferior inf, tope, toco; string estadoWindows = ""; DateTime asomaDesde = DateTime.MaxValue, miradaInf, miradaSeVe; bool seVeCostado; int usoRam = -1, usoCpu = -1; string redInf = "", nivelInf = "";
    string ArchivoBarra { get { return Path.Combine(datos, "barra.json"); } }
    bool Reemplaza { get { return general["reemplaza"] && !seguro && !Tienda.Es; } }
    // Solapita guardada adentro de la barra: se abre desde la hora, pegada a ella
    bool Compacta { get { return inf != null && general["compacta"] && (tope != null || !SinInf); } }
    List<Inferior> Barras { get { List<Inferior> l = new List<Inferior>(); if (inf != null && !SinInf) l.Add(inf); if (tope != null) l.Add(tope); return l; } } // las que se ven
    static readonly string[] Bordes = { "izquierda", "arriba", "derecha", "abajo" }; int borde = 3; readonly Dictionary<string, string> dondes = new Dictionary<string, string>();
    int BordeDe { get { return general["tope"] && borde == 1 ? 3 : borde; } } // con la barra de arriba puesta, la otra no puede ir en el mismo borde
    void LeerBarras() {
        LeerAnchoAbajo(); try { string f = Path.Combine(datos, "posicion.txt"); if (File.Exists(f)) { int i = Array.IndexOf(Bordes, File.ReadAllText(f).Trim()); if (i >= 0) borde = i; } f = Path.Combine(datos, "donde.json"); if (File.Exists(f)) foreach (KeyValuePair<string, string> v in js.Deserialize<Dictionary<string, string>>(File.ReadAllText(f))) dondes[v.Key] = v.Value; } catch (Exception x) { Registrar(x); } LeerLado(); LeerOrden(); LeerMaxi();
    }
    void PonerBorde(string v) { int i = Array.IndexOf(Bordes, v); if (i < 0) return; borde = i; if (!general["compacta"] && i == LadoPanel) { izq = i == 2; GuardarLado(); Pestana.Izq = Izq; sitioDe = ""; if (tira != null) { tira.Dispose(); tira = null; } } Escribir("posicion.txt", Encoding.UTF8.GetBytes(v)); PonerInferior(); Ubicar(); AvisarGeneral(); }
    // ---- dónde va cada dato: auto, barra, costado o no
    static readonly Dictionary<string, string> Llaves = new Dictionary<string, string> { { "hora", "bhora" }, { "ram", "ram" }, { "cpu", "cpu" }, { "bateria", "bateria" }, { "red", "red" }, { "luz", "luz" }, { "sonido", "bsonido" }, { "avisos", "bavisos" }, { "bandeja", "bbandeja" } };
    string Elegido(string k) { string v; return !general[Llaves[k]] ? "no" : dondes.TryGetValue(k, out v) ? v : "auto"; }
    void PonerDonde(string k, string v) {
        if (k == "todo") { dondes.Clear(); orden.Clear(); Completar(); GuardarOrden(); foreach (string x in Llaves.Values) general[x] = true; GuardarGeneral(); Escribir("donde.json", Encoding.UTF8.GetBytes("{}")); AvisarGeneral(); PonerInferior(); return; }
        if (k == "inicio" || k == "buscar") { if (Array.IndexOf(new[] { "sup", "inf", "costado", "no" }, v) < 0 || k == "inicio" && v == "no") return; if (k == "buscar") general["bbuscar"] = v != "no"; if (v != "no") dondes[k] = v; GuardarGeneral(); Escribir("donde.json", Encoding.UTF8.GetBytes(js.Serialize(dondes))); PonerInferior(); AvisarGeneral(); return; }
        if (k == "programas" && (v == "costado" || v == "no")) { dondes[k] = v; Escribir("donde.json", Encoding.UTF8.GetBytes(js.Serialize(dondes))); AvisarGeneral(); AvisarProgs(); return; }
        if (k == "agenda" && (v == "auto" || v == "costado" || v == "no")) { dondes[k] = v; Escribir("donde.json", Encoding.UTF8.GetBytes(js.Serialize(dondes))); AvisarGeneral(); return; }
        if (!Llaves.ContainsKey(k)) return; foreach (string x in v.Split(',')) if (Array.IndexOf(new[] { "auto", "barra", "sup", "inf", "costado", "no" }, x) < 0) return; general[Llaves[k]] = v != "no"; if (v != "no") dondes[k] = v; GuardarGeneral(); Escribir("donde.json", Encoding.UTF8.GetBytes(js.Serialize(dondes))); AvisarGeneral(); PonerInferior();
    }
    // dónde se ve cada cosa: puede ser en más de un lugar. Separado por comas: sup, inf, costado
    string Automatico(string k, bool costado) { return !costado || tope != null || Compacta || general["auto"] ? Propia : k == "sonido" || k == "avisos" || k == "bandeja" ? anchoAbajo < 100 ? "costado" : Propia : "costado"; } // sonido, avisos e íconos ocultos estorban en una barra angosta
    List<string> LugaresDe(string k, bool costado) {
        List<string> r = new List<string>(); string v = Elegido(k); if (v == "no") return r; if (v == "auto") { r.Add(Automatico(k, costado)); return r; }
        foreach (string x0 in v.Split(',')) { string x = x0 == "barra" || x0 == "sup" && tope == null || x0 == "inf" && SinInf ? Propia : x0; if ((x == "sup" || x == "inf" || x == "costado") && !r.Contains(x)) r.Add(x); } return r;
    }
    List<string> LugaresDe(string k) { return LugaresDe(k, seVeCostado); } // si el panel aparece y se va, lo elegido a mano no cambia
    // prender o apagar algo en un lugar no toca los demás
    void PonerLugar(string k, string en, bool si) { if (!Llaves.ContainsKey(k) || Array.IndexOf(new[] { "sup", "inf", "costado" }, en) < 0) return; List<string> l = LugaresDe(k, true); l.Remove(en); if (si) l.Add(en); PonerDonde(k, l.Count == 0 ? "no" : string.Join(",", l)); }
    Dictionary<string, string> Repartido() { Dictionary<string, string> d = new Dictionary<string, string>(); foreach (string k in Llaves.Keys) d[k] = string.Join(",", LugaresDe(k, true)); d["inicio"] = EnCual("inicio"); d["buscar"] = EnCual("buscar"); return d; }
    bool Movido { get { foreach (string k in Llaves.Keys) if (Elegido(k) != "auto") return true; foreach (KeyValuePair<string, string> x in DeBase) if (orden.ContainsKey(x.Key) && string.Join(",", orden[x.Key]) != x.Value) return true; return dondes.Count > 0 && new List<string>(dondes.Values).Exists(x => x != "auto"); } }
    string pieDicho = "";
    void AvisarPie() { Dictionary<string, object> d = new Dictionary<string, object> { { "op", "pie" }, { "hay", inf != null } }; string s = (inf != null).ToString(); foreach (string k in Llaves.Keys) { bool v = inf != null && LugaresDe(k).Contains("costado"); d[k] = v; s += v; } if (s == pieDicho || !lista) return; pieDicho = s; Mandar(d); }

    bool[] repartida = { false, false };
    void ArmarInferior() {
        if (!Reemplaza) { SacarInferior(); return; } bool nueva = inf == null; if (nueva) {
            inf = NuevaBarra(false); inf.Guarda = delegate { Escribir("barra.json", Encoding.UTF8.GetBytes(js.Serialize(inf.Fijos))); };
            try { if (File.Exists(ArchivoBarra)) inf.Fijos = js.Deserialize<List<Inferior.Fijo>>(File.ReadAllText(ArchivoBarra)); else { inf.Fijos = Inferior.DeWindows(Registrar); inf.Guarda(); } } catch (Exception x) { Registrar(x); }
            if (!inf.DePrueba) {
                // el estado que tenía antes queda anotado: si la PC se apaga de golpe, la próxima vez se devuelve el verdadero
                string f = Path.Combine(datos, "barrawindows.txt"); string v = File.Exists(f) ? File.ReadAllText(f).Trim() : ""; if (v == "") v = BarraWindows.Recuerdo(); else if (v.IndexOf(',') < 0) v += "," + BarraWindows.Alineada(); Escribir("barrawindows.txt", Encoding.UTF8.GetBytes(v)); estadoWindows = v;
                LanzarGuardia();
                PonerBandeja(); if (!callada && !Arranca()) Arrancar(true);
            }
            else if (Array.IndexOf(Environment.GetCommandLineArgs(), "--bandeja") > 0) PonerBandeja();
            Lanzador.Archivo = Path.Combine(datos, "inicio.json"); Lanzador.Leer(Registrar); PedirNombre(); LeerFiltro(); LeerMenu();
        }
        bool sale = general["tope"] != (tope != null); if (sale && tope != null) { Inferior t = tope; tope = null; t.Close(); } else if (sale) tope = NuevaBarra(true);
        if (nueva || sale) LeerLogo(); if (!inf.DePrueba && tope == null && BordeDe == 3) BarraWindows.Alinear(general["bcentro"] ? 1 : 0);
        DatosInferior(); if (SinInf) { inf.Registrar(false); inf.Hide(); } foreach (Inferior b in Barras) { if (!b.Auto) b.Ir(true, false); if (!b.Visible && !b.Guardada) b.Show(); b.Registrar(!b.Auto); b.CambioForma(); } inf.Mirar(); if (nueva && !inf.DePrueba) { if (!SinInf && (!inf.IsHandleCreated || inf.Lugar.Width <= 0 || !inf.Visible && !inf.Guardada)) throw new Exception("la barra no se pudo mostrar"); BarraWindows.Sacar(); } HoraWindows(); AvisarPie(); bool[] ya = { HoraArriba, AgendaArriba }; if (ya[0] != repartida[0] || ya[1] != repartida[1]) { repartida = ya; AvisarGeneral(); } else if (sale || nueva) AvisarGeneral();
    }
    Inferior NuevaBarra(bool arriba) { Inferior b = new Inferior(arriba) { DePrueba = callada && !Programa.BarraReal, Registra = Registrar }; b.Vista = IconosALaVista; b.TocaIcono = TocarIcono; b.CierraApp = CerrarApp; b.Muda = Mudar; b.Lleva = Llevar; b.Toca = (q, p) => { toco = b; TocoInferior(q, p); }; return b; }
    void CerrarPaneles() { if (horaW != null) horaW.Close(); if (sonido != null) sonido.Close(); if (ocultos != null) ocultos.Close(); if (lanzador != null) lanzador.Close(); }
    void SacarInferior() {
        if (inf == null) return; bool real = !inf.DePrueba; PonerTeclas(false); CerrarPaneles(); if (bandejaW != null) { bandejaW.Dispose(); bandejaW = null; } foreach (Inferior b in Todas) b.Close(); inf = tope = toco = null; asomaDesde = DateTime.MaxValue; if (!cerrando) AvisarPie(); if (!real) return; BarraWindows.Volver(estadoWindows == "" ? "0" : estadoWindows); try { File.Delete(Path.Combine(datos, "barrawindows.txt")); } catch (IOException) { } if (!cerrando) HoraWindows();
    }
    void DatosInferior() {
        bool cerca = !SinInf && general["une"] && !general["auto"] && !general["autoinf"] && seVeCostado && !chat && BordeDe == 3 && !Compacta;
        foreach (Inferior b in Barras) {
            string mx = Maxi(b.Tope ? "sup" : "inf"); bool au = general[b.Tope ? "autotope" : "autoinf"] || mx == "ocultar" && inf.HayMaxima && !Editando; if (au != b.Auto) { b.Auto = au; if (b.IsHandleCreated && b.Lugar.Width > 0) b.Registrar(!au); } b.Llena = mx == "llenar" && !b.Auto && inf.HayMaxima && (b.Tope || !seVeCostado || Unida || general["auto"]); b.Propio = Propio; b.Flota = general["flota"]; b.Ancho = anchoAbajo; b.Borde = b.Tope ? 1 : BordeDe; b.Junto = cerca && !b.Tope ? (Izq ? sitio.Right : sitio.X) - Programa.Corrida : -1; b.JuntoIzq = Izq; b.Edita = Editando; b.Acomoda = Acomodando; b.Elegida = solapa == (b.Tope ? 6 : 7) ? 1 : 0; RepartirEn(b); b.Quita = tope == null || b.Tope ? 0 : tope.Total;
            b.UsoRam = usoRam; b.UsoCpu = usoCpu; b.Bateria = bateria; b.Carga = cargando; b.DiceBateria = bateriaDice; b.TextoRed = redInf; b.NivelRed = nivelInf; b.Alfa = (byte)(255 * (100 - claraBarra) / 100); b.Centro = general["bcentro"]; b.LunaOn = luz.on && luzPuesta > 0; b.Clima = b.Tope ? ClimaBarra : ""; b.Cielo = Cielo(climaCod, climaDia); b.Dia = climaDia; b.Falta = b.Tope ? Falta() : "";
        }
    }
    // ¿Solapita está a la vista al costado? Un instante tapada no cuenta, para que los datos no parpadeen
    bool costadoAhora; DateTime costadoDesde;
    // cuando la que se mueve es Solapita no hace falta esperar: la barra se acomoda junto con ella
    void CostadoYa(bool v) { if (inf == null || Compacta || v && !arriba) return; costadoAhora = seVeCostado = v; costadoDesde = DateTime.UtcNow; miradaSeVe = DateTime.UtcNow.AddMilliseconds(400); DatosInferior(); foreach (Inferior b in Barras) b.Pintar(); AvisarPie(); }
    int anchoAbajo = 100; void LeerAnchoAbajo() { string f = Path.Combine(datos, "anchoabajo.txt"); int v; try { if (File.Exists(f) && int.TryParse(File.ReadAllText(f), out v)) anchoAbajo = Math.Max(0, Math.Min(100, v)); else if (general["ajusta"]) anchoAbajo = 0; } catch (IOException x) { Registrar(x); } }
    void AnchoAbajo(string t) { int v; if (!int.TryParse(t, out v)) return; anchoAbajo = Math.Max(0, Math.Min(100, v)); Escribir("anchoabajo.txt", Encoding.UTF8.GetBytes(anchoAbajo.ToString())); if (inf != null) { DatosInferior(); inf.Pintar(); AvisarPie(); AvisarGeneral(); } }
    // ya: cambió la ventana de adelante, así que se cree lo que se ve sin esperar a que se quede quieto
    void MirarCostado(bool ya) {
        if (Compacta) { costadoAhora = seVeCostado = false; return; } if (!ya && DateTime.UtcNow < miradaSeVe) return; miradaSeVe = DateTime.UtcNow.AddMilliseconds(300);
        // las notificaciones, los ajustes rápidos o Inicio lo tapan un momento: no cuenta, así la barra no cambia de forma
        if (EsDePaso(Programa.FrenteDePrueba ?? GetForegroundWindow()) || Visible && !arriba && EsDePaso(GetAncestor(WindowFromPoint(new Point(Left + Width / 4, Top + Math.Min(Height / 4, 130))), 2))) { costadoDesde = DateTime.UtcNow; return; } bool v = Visible && !yendose && !chat && (arriba || Programa.Corrida != 0 || GetAncestor(WindowFromPoint(new Point(Left + Width / 4, Top + Math.Min(Height / 4, 130))), 2) == Handle);
        if (v != costadoAhora) { costadoAhora = v; costadoDesde = DateTime.UtcNow; } if (v != seVeCostado && (ya || DateTime.UtcNow - costadoDesde >= TimeSpan.FromMilliseconds(500))) seVeCostado = v;
    }
    // Windows avisa cuando se abre, se cierra o cambia una ventana: se mira en el momento, y el repaso de cada segundo queda por las dudas
    string comoEsta = ""; bool enseguida; static readonly uint CascaraW = RegisterWindowMessage("SHELLHOOK"); [DllImport("user32.dll")] static extern bool RegisterShellHookWindow(IntPtr h);
    void Enseguida() { if (inf == null || enseguida || !IsHandleCreated) return; enseguida = true; BeginInvoke((Action)delegate { enseguida = false; if (inf == null || cerrando) return; miradaInf = DateTime.MinValue; try { PulsoInferior(); } catch (Exception x) { Resguardo.Error(x); } }); }
    // qué hace cada barra con una ventana maximizada: nada, llenar u ocultar
    readonly Dictionary<string, string> maxi = new Dictionary<string, string>(); string Maxi(string k) { string v; return maxi.TryGetValue(k, out v) ? v : general["llena"] ? "llenar" : "nada"; }
    void LeerMaxi() { try { string f = Path.Combine(datos, "maxima.txt"); if (File.Exists(f)) foreach (string x in File.ReadAllText(f).Split(',')) { string[] p = x.Trim().Split(':'); if (p.Length == 2) AnotarMaxi(p[0], p[1]); } } catch (IOException x) { Registrar(x); } }
    bool AnotarMaxi(string k, string v) { if (k != "inf" && k != "sup" || v != "nada" && v != "llenar" && v != "ocultar") return false; maxi[k] = v; return true; }
    void PonerMaxi(string k, string v) { if (!AnotarMaxi(k, v)) return; Escribir("maxima.txt", Encoding.UTF8.GetBytes("inf:" + Maxi("inf") + ",sup:" + Maxi("sup"))); if (inf != null) { inf.Contar(); DatosInferior(); foreach (Inferior b in Barras) b.CambioForma(); } AvisarGeneral(); }
    void PulsoInferior() {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "--falla") > 0 && File.Exists(Path.Combine(datos, "fallar.txt"))) throw new Exception("falla de prueba"); if (inf == null) return; bool reinicio = false; foreach (Inferior b in Barras) if (b.SeReinicio) { b.SeReinicio = false; reinicio = true; }
        if (reinicio && !inf.DePrueba) { BarraWindows.Sacar(); foreach (Inferior b in Barras) b.Registrar(!b.Auto); } // Windows reinició el Explorador
        if (asomaDesde != DateTime.MaxValue) { Point p = Cursor.Position; Rectangle s = Screen.PrimaryScreen.Bounds; TimeSpan t = DateTime.UtcNow - asomaDesde; if (p.Y > s.Bottom - s.Height / 3 && p.X > s.Right - s.Width / 2 && t < TimeSpan.FromSeconds(30) || t < TimeSpan.FromSeconds(3)) return; asomaDesde = DateTime.MaxValue; BarraWindows.Tapar(); if (!SinInf) { inf.Show(); inf.Repintar(); } }
        if (bandejaW != null) { bandejaW.Adelante(); MirarFondo(false); } if (!inf.DePrueba && BarraWindows.SeVe) BarraWindows.Tapar(); // Windows la vuelve a mostrar sola a veces, por ejemplo al abrir Inicio
        bool completa = PantallaCompleta() || Tapada(); foreach (Inferior b in Barras) { bool va = !completa && !b.Guardada; if (b.Visible != va) { b.Visible = va; if (va) b.Repintar(); } } if (!completa) { bool paneles = lanzador != null || sonido != null || ocultos != null || horaW != null && horaW.Visible; foreach (Inferior b in Barras) b.Vigilar(Programa.MouseDePrueba ?? Cursor.Position, paneles && toco == b, Fluidez.Hay); } PonerTeclas(!completa); if (completa) return;
        IntPtr fa = Programa.FrenteDePrueba ?? GetForegroundWindow(); string como = fa + (IsZoomed(fa) ? "z" : "") + (IsIconic(fa) ? "i" : ""); bool cambio = como != comoEsta, antesSeVe = seVeCostado; comoEsta = como; MirarCostado(cambio); if (cambio || antesSeVe != seVeCostado) miradaInf = DateTime.MinValue; if (DateTime.UtcNow < miradaInf) return; miradaInf = DateTime.UtcNow.AddMilliseconds(fin > 0 ? 500 : 1000); inf.Contar(); DatosInferior(); foreach (Inferior b in Barras) b.Pintar(); AvisarPie(); AvisarProgs();
    }
    // los paneles se pegan a lo que se tocó: en una barra, o en el pie de Solapita
    float pieX; Func<int, int, Rectangle> Ancla(string q) {
        Inferior b = toco; if (b != null) return (w, h) => b.Panel(q, w, h); if (q == "inicio" || q == "buscar") return JuntoAlPanel; float e = Escala(); Rectangle z = Screen.PrimaryScreen.Bounds; z.X += Programa.Corrida; int x = Left + (int)(pieX * Width), y = Bottom - (int)(50 * e), m = (int)(8 * e);
        return (w, h) => { Rectangle r = new Rectangle(Math.Max(z.Left + m, Math.Min(x - w / 2, z.Right - w - m)), y - h, w, h); if (BordeDe == 3 && inf.Visible && r.Left < inf.Lugar.Right && r.Bottom + m > inf.Lugar.Top) r.Y = inf.Lugar.Top - m - h; r.Y = Math.Max(z.Top + m, r.Y); return r; }; // sin pisar la barra de abajo
    }
    // el menú de Inicio de Windows solo abre abajo: con la barra en otro lado, o con la de arriba, va el de Solapita
    static string Cielo(int k, bool dia) { return k <= 0 ? dia ? "sol" : "luna" : k <= 2 ? "algo" : k == 3 ? "nubes" : k < 50 ? "niebla" : k < 70 || k >= 80 && k < 85 ? "lluvia" : k < 90 ? "nieve" : "tormenta"; }
    bool Propio { get { return general["propio"] || tope != null || BordeDe != 3 || EnCual("inicio") == "costado"; } }
    TeclaWindows teclaW; bool pedidasW;
    void PonerTeclas(bool si) {
        bool va = si && inf != null && !inf.DePrueba && (Propio || general["bbuscar"]); if (va && !pedidasW) { pedidasW = true; RegisterHotKey(Handle, 7, 0x4008, TeclaWindows.Abre); RegisterHotKey(Handle, 8, 0x4008, TeclaWindows.Busca); } else if (!va && pedidasW) { pedidasW = false; UnregisterHotKey(Handle, 7); UnregisterHotKey(Handle, 8); }
        if (!va) { if (teclaW != null) { teclaW.Dispose(); teclaW = null; } return; } if (teclaW == null) { teclaW = new TeclaWindows(Propio, general["bbuscar"]); if (!teclaW.Anda) Registrar(new Exception("No pude tomar la tecla Windows")); } teclaW.Inicio = Propio; teclaW.Buscar = general["bbuscar"];
    }
    // el nombre de la cuenta, para el pie de Inicio. Lo da Windows y no sale de la PC
    async void PedirNombre() {
        try { IReadOnlyList<Windows.System.User> l = await Tarea(Windows.System.User.FindAllAsync(Windows.System.UserType.LocalUser)); foreach (Windows.System.User u in l) { string n = await Tarea(u.GetPropertyAsync(Windows.System.KnownUserProperties.DisplayName)) as string; if (!string.IsNullOrEmpty(n)) { Lanzador.NombreCuenta = n.Trim(); break; } } } catch (Exception) { } // si no lo da, queda el nombre de usuario
    }
    void TocoTecla(string q) { if (inf == null) return; toco = EnCual(q) == "costado" || SinInf && tope == null ? null : BarraDe(q) ?? tope ?? inf; if (toco != null && toco.Auto) toco.Ir(true, false); TocoInferior(q, Point.Empty); }
    // el panel va por detrás de la barra y la barra vuelve a su forma cuando se cierra
    void Pegar(Form f) { Inferior b = toco; if (b == null) return; f.Shown += delegate { b.Encima(); }; f.Activated += delegate { b.Encima(); }; f.FormClosed += delegate { b.Suelta(); }; }
    void TocoPie(string q, string x) { float v; if (inf == null || !Llaves.ContainsKey(q) || !float.TryParse(x, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) return; pieX = Math.Max(0, Math.Min(1, v)); toco = null; if (q == "avisos") { if (!callada) Inferior.Tecla(0x5B, Programa.Compilado >= 22000 ? (byte)0x4E : (byte)0x41); } else TocoInferior(q, Cursor.Position); }
    void TocoInferior(string q, Point p) {
        if (callada) Mandar(new { op = "jtoco", q = q });
        if (toco != null && (q == "hora" ? HoraArriba : q == "ram" || q == "cpu" || q == "luz" || q == "red")) AbrirParte(q, toco, true); else if (q == "panel" || q == "hora" || q == "ram" || q == "cpu") Traer(true); else if (q == "luz") { if (GetForegroundWindow() != Handle) Traer(true); Mandar(new { op = "verluz" }); } else if (q == "red") Abrir("ms-settings:network-status"); else if (q == "bateria") Abrir("ms-settings:powersleep");
        else if (q == "sonido") { if (sonido != null) { sonido.Close(); return; } sonido = new PanelSonido(Ancla(q), delegate { if (!callada) Inferior.Tecla(0x5B, 0x41); }, Registrar); sonido.FormClosed += delegate { sonido = null; }; Pegar(sonido); sonido.Show(); }
        else if (q == "buscar" || q == "inicio") { if (lanzador != null || DateTime.UtcNow - cerroLanzador < TimeSpan.FromMilliseconds(300)) { if (lanzador != null) lanzador.Close(); return; } lanzador = new Lanzador(Ancla(q), inf.Abiertas(), Abrir, Registrar, callada && !Programa.BarraReal, q == "inicio") { IconoDe = x => inf == null ? null : inf.IconoDe(x.h), Configurar = delegate { AbrirConfiguracion(8); }, ALaBarra = x => { if (inf != null) inf.Fijar(x.id, x.n); } }; lanzador.FormClosed += delegate { lanzador = null; cerroLanzador = DateTime.UtcNow; }; Pegar(lanzador); lanzador.Show(); }
        else if (q == "bandeja" && bandejaW != null) { if (ocultos != null) { ocultos.Close(); return; } ocultos = new Ocultos(bandejaW, Ancla(q), delegate { TocoInferior("windows", Point.Empty); }, EstaALaVista, CambiarVista, (x, bo) => TocarIcono(x, bo, false)); MirarFondo(true); ocultos.FormClosed += delegate { ocultos = null; }; Pegar(ocultos); ocultos.Show(); }
        else if (q == "bandeja" || q == "windows") { if (inf.DePrueba) return; asomaDesde = DateTime.UtcNow; if (BordeDe == 3) inf.Hide(); BarraWindows.Asomar(); SetForegroundWindow(BarraWindows.Ventana); }
        else if (q == "menu") { ContextMenuStrip c = Inferior.Menu(); c.Items.Add(Idi.T("Configuración"), null, delegate { AbrirConfiguracion(toco == tope ? 6 : 7); }); if (!Compacta) c.Items.Add(Idi.T("Editar barras y panel"), null, delegate { Editar(true); }); c.Items.Add(Idi.T("Administrador de tareas"), null, delegate { Abrir("taskmgr.exe"); }); c.Items.Add(new ToolStripSeparator()); c.Items.Add(Idi.T("Volver a la barra de Windows"), null, delegate { general["reemplaza"] = false; GuardarGeneral(); AvisarGeneral(); PonerInferior(); Acomodar(); }); toco.Mostrar(c, p); }
    }
    Bandeja bandejaW; Ocultos ocultos; PanelSonido sonido; Lanzador lanzador; DateTime cerroLanzador;
    void PonerBandeja() { if (bandejaW != null) return; try { bandejaW = new Bandeja(); if (!bandejaW.Anda) { bandejaW.Dispose(); bandejaW = null; } else bandejaW.CambioBarra = CambioIconos; } catch (Exception x) { Registrar(x); bandejaW = null; } }
    // el dibujo del botón de Inicio
    static readonly string[] Logos = { "cuadros", "petalos", "circulos", "puntos", "gema", "solapita", "imagen" }; string logo = "cuadros"; string ArchivoLogo { get { return Path.Combine(datos, "logo.png"); } }
    void LeerLogo() {
        string f = Path.Combine(datos, "logo.txt"); try { if (File.Exists(f)) { string t = File.ReadAllText(f).Trim(); if (Array.IndexOf(Logos, t) >= 0) logo = t; } } catch (IOException x) { Registrar(x); } if (inf == null) return; if (inf.Imagen0 != null) { inf.Imagen0.Dispose(); inf.Imagen0 = null; }
        if (logo == "imagen") try { using (MemoryStream m = new MemoryStream(File.ReadAllBytes(ArchivoLogo))) using (Image i = Image.FromStream(m)) inf.Imagen0 = new Bitmap(i); } catch (Exception x) { Registrar(x); logo = "cuadros"; } foreach (Inferior b in Barras) { b.Logo = logo; b.Imagen0 = inf.Imagen0; }
    }
    void ElegirLogo(string v) {
        if (Array.IndexOf(Logos, v) < 0) return;
        if (v == "imagen") {
            if (dialogo) return; dialogo = true; try { using (OpenFileDialog o = new OpenFileDialog { Title = Idi.T("Elegí una imagen"), Filter = Idi.T("Imágenes|*.png;*.jpg;*.jpeg;*.bmp;*.ico;*.gif") }) { if (o.ShowDialog(this) != DialogResult.OK) return; GuardarLogo(o.FileName); } } catch (Exception x) { Registrar(x); return; } finally { dialogo = false; }
        }
        Escribir("logo.txt", Encoding.UTF8.GetBytes(v)); logo = v; LeerLogo(); foreach (Inferior b in Barras) b.Repintar(); AvisarGeneral();
    }
    void GuardarLogo(string f) { using (Image i = Path.GetExtension(f).ToLower() == ".ico" ? (Image)new Icon(f, 256, 256).ToBitmap() : Image.FromFile(f)) using (Bitmap b = new Bitmap(128, 128)) { using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; float k = Math.Min(128f / i.Width, 128f / i.Height); g.DrawImage(i, (128 - i.Width * k) / 2, (128 - i.Height * k) / 2, i.Width * k, i.Height * k); } using (MemoryStream m = new MemoryStream()) { b.Save(m, System.Drawing.Imaging.ImageFormat.Png); Escribir("logo.png", m.ToArray()); } } }
    void AbrirConfiguracion(int n) { if (GetForegroundWindow() != Handle) Traer(true); Mandar(new { op = "config", n = n }); }
    void GuardarGeneral() { Escribir("general.json", Encoding.UTF8.GetBytes(js.Serialize(general))); }
}
