using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Solapita")]
[assembly: System.Reflection.AssemblyProduct("Solapita")]
[assembly: System.Reflection.AssemblyCompany("Axel Rosso")]
[assembly: System.Reflection.AssemblyCopyright("2026 Axel Rosso, licencia MIT")]
[assembly: System.Reflection.AssemblyDescription("Barra lateral para Windows. Código: github.com/MR-Axel/solapita")]
[assembly: System.Reflection.AssemblyVersion("1.27.0.0")]

static class Programa {
    public const string Correr = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string Quitar = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Solapita";
    public static int JuegoDePrueba, EsperaDePrueba = -1; public static string VersionDePrueba = ""; public static string RedDePrueba = ""; public static int BarraDePrueba = -1; public static bool BarraReal; public static bool AdelanteDePrueba; public static string IAsDePrueba; public static Point? MouseDePrueba; public static IntPtr? FrenteDePrueba; public static int Compilado = Environment.OSVersion.Version.Build; public static bool Once { get { return Compilado >= 22000 && !Tienda.Es; } } public static int Corrida; // las pruebas se dibujan fuera de la pantalla, salvo que se pida --visible
    [STAThread]
    static void Main(string[] a) { if (Previo.Listo()) Empezar(a); }
    // aparte, para que el mensaje de Previo salga aunque falten las DLL
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void Empezar(string[] a) {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12; ServicePointManager.DefaultConnectionLimit = 16;
        Application.EnableVisualStyles(); Resguardo.Atajar();
        if (a.Length > 0 && a[0] == "--guardia") { BarraWindows.Guardia(a); return; }
        if (a.Length > 0 && a[0] == "--desinstalar") { Desinstalar(); return; }
        string datos = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Solapita");
        if (Tienda.Es) datos = Tienda.Datos(datos);
        bool prueba = a.Length > 1 && a[0] == "--datos";
        if (prueba) { datos = a[1]; if (Array.IndexOf(a, "--visible") < 0) Corrida = 6000; int jp = Array.IndexOf(a, "--juego"); if (jp > 0 && jp + 1 < a.Length) int.TryParse(a[jp + 1], out JuegoDePrueba); int ep = Array.IndexOf(a, "--espera"); if (ep > 0 && ep + 1 < a.Length) int.TryParse(a[ep + 1], out EsperaDePrueba); AdelanteDePrueba = Array.IndexOf(a, "--adelante") > 0; if (Array.IndexOf(a, "--w10") > 0) Compilado = 19045; int ip = Array.IndexOf(a, "--ias"); if (ip > 0 && ip + 1 < a.Length) IAsDePrueba = a[ip + 1]; int vp = Array.IndexOf(a, "--version"); if (vp > 0 && vp + 1 < a.Length) VersionDePrueba = a[vp + 1]; int rp = Array.IndexOf(a, "--red"); if (rp > 0 && rp + 1 < a.Length) RedDePrueba = a[rp + 1]; BarraReal = Array.IndexOf(a, "--barrareal") > 0; int hp = Array.IndexOf(a, "--h12"); if (hp > 0 && hp + 1 < a.Length) int.TryParse(a[hp + 1], out Idi.H12DePrueba); int fp = Array.IndexOf(a, "--fluido"); if (fp > 0 && fp + 1 < a.Length) int.TryParse(a[fp + 1], out Fluidez.DePrueba); }
        bool nuevo;
        string conf = !prueba && !Tienda.Es && a.Length > 0 && a[0].EndsWith(Mochila.Extension, StringComparison.OrdinalIgnoreCase) && File.Exists(a[0]) ? Path.GetFullPath(a[0]) : "", sigue = ""; bool trae = a.Length > 0 && a[0] == "--traer";
        using (Mutex unica = new Mutex(true, prueba ? "SolapitaPrueba" : "SolapitaUnica", out nuevo)) {
            if (!nuevo && trae) try { nuevo = unica.WaitOne(15000); } catch (AbandonedMutexException) { nuevo = true; }
            if (!nuevo) { if (conf != "") { File.WriteAllText(Path.Combine(datos, "llega.txt"), conf); PostMessage(new IntPtr(0xffff), Solapita.LlegaConfig, IntPtr.Zero, IntPtr.Zero); } return; }
            Directory.CreateDirectory(datos); int di = Array.IndexOf(a, "--idioma"); Idi.Elegir(datos, !prueba ? null : di > 0 && di + 1 < a.Length ? a[di + 1] : "es");
            // en una PC nueva, la configuración puede venir al lado del programa
            if (conf == "" && !prueba && !Tienda.Es && !File.Exists(Path.Combine(datos, "general.json")) && File.Exists(Path.Combine(Application.StartupPath, Mochila.Junto))) conf = Path.Combine(Application.StartupPath, Mochila.Junto);
            if (conf != "") try { using (Importador i = Importador.Abrir(conf, !Mochila.YaInstalada)) if (i.ShowDialog() == DialogResult.OK) { Mochila.Dejar(datos, i.Trae); if (i.Instala) { sigue = Mochila.Instalar(); Mochila.Asociar(sigue); } } } catch (Exception x) { MessageBox.Show(x.Message, "Solapita"); }
            if (sigue == "") { Mochila.Tomar(datos, x => { try { File.AppendAllText(Path.Combine(datos, "errores.txt"), DateTime.Now.ToString("s") + " " + x.GetType().Name + ": " + x.Message + "\r\n"); } catch (IOException) { } }); if (trae || conf != "") Idi.Elegir(datos, null); Application.Run(new Solapita(datos, prueba)); }
        }
        if (sigue != "") Process.Start(new ProcessStartInfo(sigue, "--traer") { UseShellExecute = false }).Dispose();
    }
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    static void Desinstalar() {
        if (MessageBox.Show(Idi.T("¿Desinstalar Solapita?\n\nTus notas quedan guardadas en AppData\\Local\\Solapita."), "Solapita", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        string yo = Application.ExecutablePath;
        foreach (Process p in Process.GetProcessesByName("Solapita"))
            if (p.Id != Process.GetCurrentProcess().Id) try { p.Kill(); p.WaitForExit(4000); } catch { }
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Correr, true)) if (k != null) k.DeleteValue("Solapita", false);
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run", true)) if (k != null) k.DeleteValue("Solapita", false);
        Solapita.PonerHora(true, true); { string bw = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Solapita\barrawindows.txt"); if (File.Exists(bw)) { BarraWindows.Volver(File.ReadAllText(bw)); File.Delete(bw); } }
        Mochila.Desasociar(); Registry.CurrentUser.DeleteSubKeyTree(Quitar, false);
        File.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Solapita.lnk"));
        // solo los archivos que puso el instalador, no la carpeta entera
        string d = Path.GetDirectoryName(yo);
        foreach (string f in new[] { "Microsoft.Web.WebView2.Core.dll", "Microsoft.Web.WebView2.WinForms.dll", "WebView2Loader.dll", "solapita.ico", @"web\index.html", @"web\solapita.css", @"web\solapita.js", @"web\ical.js", @"web\lite.js", @"licencias\WebView2.txt", @"licencias\ical.js.txt", @"licencias\Solapita.txt" })
            try { File.Delete(Path.Combine(d, f)); } catch { }
        try { File.Move(yo, Path.Combine(Path.GetTempPath(), "Solapita-" + Guid.NewGuid().ToString("N") + ".tmp")); foreach (string c in new[] { "web", "licencias", "" }) { string q = Path.Combine(d, c); if (Directory.Exists(q) && Directory.GetFileSystemEntries(q).Length == 0) Directory.Delete(q); } } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}

class Cal { public int id; public string nombre; public string color; public string url = ""; public string estado = "sin conectar"; public string texto; }

class Acc { public string id = ""; public string nombre = ""; public string destino = ""; public bool propio; public string icono = ""; public string dibujo = ""; }
class Accesos { public List<string> activos = new List<string>(); public List<Acc> propios = new List<Acc>(); }

partial class Solapita : Form {
    const string Host = "https://solapita.example/";
    readonly string datos;
    readonly WebView2 web = new WebView2();
    readonly NotifyIcon bandeja = new NotifyIcon();
    readonly System.Windows.Forms.Timer reloj = new System.Windows.Forms.Timer { Interval = 150 };
    readonly JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = 100000000 };
    readonly HttpClient http = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip }) { Timeout = TimeSpan.FromSeconds(40), MaxResponseContentBufferSize = 40000000 };
    readonly WinEvento evento;
    IntPtr gancho, anterior;
    bool lista, arriba, porBorde, bajando, fijada, escondida;
    readonly bool callada;
    ToolStripMenuItem enEscritorio;
    DateTime enBorde = DateTime.MaxValue, afuera = DateTime.MaxValue, proxima = DateTime.MaxValue;
    long fin;
    static readonly string[] Colores = { "#5b9bd5", "#8f7fe0", "#4db6ac", "#d98a5f", "#6fae6f", "#d9b45f", "#d5738f", "#7fb3c8", "#b58a6b", "#a3b45f" };
    readonly List<Cal> cals = new List<Cal>();
    int ultimo;

    public Solapita(string dir, bool prueba) {
        datos = dir; callada = prueba;
        string aj = Path.Combine(datos, "ajustes.txt"); if (File.Exists(aj)) { string t = File.ReadAllText(aj); fijada = t == "fijada"; escondida = t == "escondida"; }
        Text = "Solapita"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
        BackColor = Oscuro() ? Color.FromArgb(27, 33, 38) : Color.FromArgb(238, 242, 245);
        web.Dock = DockStyle.Fill; web.DefaultBackgroundColor = BackColor; Controls.Add(web);
        Ubicar();
        evento = AlCambiar;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        bandeja.Icon = Icon; bandeja.Text = "Solapita"; bandeja.Visible = !callada; // las copias de prueba no se anotan en la lista de íconos de Windows
        ArmarMenu();
        bandeja.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Traer(true); };
        reloj.Tick += delegate { Pulso(); };
        Resguardo.Anota = Registrar; Resguardo.Muchos = delegate { Soltar(null); }; SystemEvents.SessionEnding += AlApagar; SystemEvents.DisplaySettingsChanged += Pantalla; SystemEvents.UserPreferenceChanged += Tema;
        Load += async delegate { try { await Iniciar(); } catch (Exception x) { Registrar(x); MessageBox.Show(Idi.T("Solapita no pudo arrancar:\n") + x.Message, "Solapita"); Close(); } };
        FormClosing += delegate { foreach (Partida j in partidas.Values) if (j.pid != 0) GuardarMesa(j.clave); cerrandoMesa = true; }; FormClosed += delegate { SystemEvents.SessionEnding -= AlApagar; SalirBien(); reloj.Stop(); cerrando = true; SacarInferior(); if (luz.on) ApagarLuz(true); HoraWindows(); UnhookWinEvent(gancho); UnregisterHotKey(Handle, 1); UnregisterHotKey(Handle, 2); UnregisterHotKey(Handle, 3); UnregisterHotKey(Handle, 4); UnregisterHotKey(Handle, 5); UnregisterHotKey(Handle, 6); Soltar(); Cortar(); bandeja.Visible = false; bandeja.Dispose(); SystemEvents.DisplaySettingsChanged -= Pantalla; SystemEvents.UserPreferenceChanged -= Tema; };
    }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x80; return c; } }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        int r = 2; DwmSetWindowAttribute(Handle, 33, ref r, 4);
        Marco();
        Margenes g = new Margenes { a = 1, b = 1, c = 1, d = 1 }; DwmExtendFrameIntoClientArea(Handle, ref g);
        if (!callada) { RegisterHotKey(Handle, 4, 0x4007, (uint)Keys.B); RegisterHotKey(Handle, 6, 0x4007, (uint)Keys.S); if (!RegisterHotKey(Handle, 5, 0x4003, (uint)Keys.S)) Registrar(new Exception("Ctrl+Alt+S ya lo usa otro programa")); }
        if (!RegisterHotKey(Handle, 1, 0x4003, (uint)Keys.B)) Registrar(new Exception("Ctrl+Alt+B ya lo usa otro programa"));
    }
    void Marco() { int o = Oscuro() ? 1 : 0; DwmSetWindowAttribute(Handle, 20, ref o, 4); }
    static bool oscuro; static DateTime miradaOscuro; public static bool Oscuro() { DateTime a = DateTime.UtcNow; if (a < miradaOscuro && a > miradaOscuro.AddSeconds(-5)) return oscuro; miradaOscuro = a.AddSeconds(2); return oscuro = LeerOscuro(); }
    static bool LeerOscuro() { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) return k != null && 0.Equals(k.GetValue("AppsUseLightTheme")); }
    void Pantalla(object s, EventArgs e) { if (IsHandleCreated) BeginInvoke((Action)delegate { Ubicar(); foreach (Inferior b in Barras) b.CambioForma(); }); }
    void Tema(object s, UserPreferenceChangedEventArgs e) { miradaOscuro = DateTime.MinValue; if (e.Category == UserPreferenceCategory.Locale && IsHandleCreated) BeginInvoke((Action)delegate { if (lista) { AvisarGeneral(); MandarAgenda(); } }); if (e.Category == UserPreferenceCategory.General && IsHandleCreated) BeginInvoke((Action)delegate { BackColor = Oscuro() ? Color.FromArgb(27, 33, 38) : Color.FromArgb(238, 242, 245); web.DefaultBackgroundColor = BackColor; Marco(); Esquinas(); if (tira != null && tira.Visible) tira.Pintar(); if (solapas != null) solapas.Repintar(); }); }
    int anchoBarra = 100; // en % del original
    void LeerAncho() { string f = Path.Combine(datos, "ancho.txt"); int v; if (File.Exists(f) && int.TryParse(File.ReadAllText(f), out v)) anchoBarra = Math.Max(90, Math.Min(150, v)); }
    void Ensanchar(string t) { int v; if (!int.TryParse(t, out v)) return; anchoBarra = Math.Max(90, Math.Min(150, v)); Escribir("ancho.txt", Encoding.UTF8.GetBytes(anchoBarra.ToString())); if (!chat) Ubicar(); }
    // las solapas de Configuración siguen a la barra: mismo lugar, misma transparencia, mismo nivel
    Solapas solapas; bool configurando; int solapa;
    void SolapasAlDia() {
        bool ver = configurando && Visible && !chat && !bajando; if (solapas == null) { if (!ver) return; solapas = new Solapas { Eligio = n => Mandar(new { op = "solapa", n = n }) }; }
        bool nueva = ver && !solapas.Visible; float e; using (Graphics g = CreateGraphics()) e = g.DpiX / 96f;
        solapas.Barras = inf != null; solapas.Der = Izq; solapas.Poner(ver, solapa == 3 ? 0 : solapa == 9 ? 8 : solapa, new Point(Izq ? Right : Left, Top + (int)(58 * e)), (byte)Math.Max(0, Math.Min(255, Math.Round((claraVa < 0 ? 255 : claraVa) * velo)))); if (nueva) NivelSolapas(arriba);
    }
    void NivelSolapas(bool sube) {
        if (solapas == null || !solapas.Visible) return; if (sube) { SetWindowPos(solapas.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x213); return; }
        SetWindowPos(solapas.Handle, new IntPtr(-2), 0, 0, 0, 0, 0x213); SetWindowPos(solapas.Handle, detras, 0, 0, 0, 0, 0x213);
    }

    void ArmarMenu() {
        ContextMenuStrip m = Menus.Nuevo(), antes = bandeja.ContextMenuStrip;
        m.Items.Add(Idi.T("Traer al frente (Ctrl+Alt+B)"), null, delegate { Traer(true); });
        ToolStripMenuItem v = enEscritorio = new ToolStripMenuItem(Idi.T("Visible en el escritorio")) { Checked = !escondida };
        v.Click += delegate { Ajustar(false, !escondida); };
        ToolStripMenuItem w = new ToolStripMenuItem(Idi.T("Iniciar con Windows")) { CheckOnClick = true };
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Programa.Correr)) w.Checked = k != null && k.GetValue("Solapita") != null;
        w.CheckedChanged += delegate { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Programa.Correr)) if (w.Checked) k.SetValue("Solapita", "\"" + Application.ExecutablePath + "\""); else k.DeleteValue("Solapita", false); };
        m.Items.Add(v); if (!Tienda.Es) m.Items.Add(w); m.Items.Add(Idi.T("Salir"), null, delegate { Close(); });
        Menus.Vestir(m); bandeja.ContextMenuStrip = m; if (antes != null) antes.Dispose();
    }
    // cambiar de idioma no reinicia nada: se rearma el menú y se vuelve a cargar la barra
    string guion;
    async Task PonerIdioma() { CoreWebView2 c = web.CoreWebView2; if (guion != null) c.RemoveScriptToExecuteOnDocumentCreated(guion); guion = await c.AddScriptToExecuteOnDocumentCreatedAsync(Idi.Guion()); }
    async void CambiarIdioma(string v) { if (!Idi.Poner(v)) return; Escribir("idioma.txt", Encoding.UTF8.GetBytes(v)); ArmarMenu(); await PonerIdioma(); if (horaW != null) horaW.Close(); if (solapas != null) solapas.Repintar(); web.CoreWebView2.Reload(); }
    async Task Iniciar() {
        CoreWebView2EnvironmentOptions op = new CoreWebView2EnvironmentOptions("--disable-gpu --renderer-process-limit=1 --disable-background-timer-throttling --disable-renderer-backgrounding --autoplay-policy=no-user-gesture-required", Idi.Cultura); // fechas como día/mes
        CoreWebView2Environment en = await CoreWebView2Environment.CreateAsync(null, Path.Combine(datos, "web"), op); motor = en;
        await web.EnsureCoreWebView2Async(en);
        CoreWebView2 c = web.CoreWebView2;
        c.Settings.AreDefaultContextMenusEnabled = false; c.Settings.IsStatusBarEnabled = false; c.Settings.IsZoomControlEnabled = false;
        c.Settings.AreDevToolsEnabled = false; c.Settings.IsPasswordAutosaveEnabled = false; c.Settings.IsGeneralAutofillEnabled = false; c.Settings.AreBrowserAcceleratorKeysEnabled = false;
        c.SetVirtualHostNameToFolderMapping("solapita.example", Path.Combine(Application.StartupPath, "web"), CoreWebView2HostResourceAccessKind.Deny);
        c.NavigationStarting += delegate(object s, CoreWebView2NavigationStartingEventArgs e) { if (!e.Uri.StartsWith(Host)) e.Cancel = true; };
        c.NewWindowRequested += delegate(object s, CoreWebView2NewWindowRequestedEventArgs e) { e.Handled = true; };
        c.ProcessFailed += delegate(object s, CoreWebView2ProcessFailedEventArgs e) { Registrar(new Exception("Falló " + e.ProcessFailedKind)); if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited) c.Reload(); };
        c.WebMessageReceived += delegate(object s, CoreWebView2WebMessageReceivedEventArgs e) { if (e.Source.StartsWith(Host)) try { Mensaje(js.Deserialize<Dictionary<string, object>>(e.WebMessageAsJson)); } catch (Exception x) { Registrar(x); } };
        c.Profile.PreferredColorScheme = CoreWebView2PreferredColorScheme.Auto;
        LeerCals(); LeerClaras(); Aclarar(); LeerAncho(); if (anchoBarra != 100) Ubicar();
        string mr = Path.Combine(datos, "red.json");
        try { if (File.Exists(mr)) memoria = js.Deserialize<Memoria>(File.ReadAllText(mr)) ?? new Memoria(); } catch (Exception x) { Registrar(x); }
        // reiniciar el programa no adelanta la próxima medición de velocidad
        proximaMedida = memoria.ultima > 0 ? new DateTime(memoria.ultima, DateTimeKind.Utc).AddHours(Floja ? 1 : 6) : memoria.baja.Count > 0 ? DateTime.UtcNow.AddHours(6) : DateTime.UtcNow;
        string y = Path.Combine(datos, "general.json");
        try { if (File.Exists(y)) { Dictionary<string, bool> ya = js.Deserialize<Dictionary<string, bool>>(File.ReadAllText(y)); foreach (KeyValuePair<string, bool> v in ya) if (general.ContainsKey(v.Key)) general[v.Key] = v.Value; if (!ya.ContainsKey("cpu")) general["cpu"] = general["ram"]; if (!ya.ContainsKey("corte")) general["corte"] = general["red"]; if (!ya.ContainsKey("bcentro")) general["bcentro"] = BarraWindows.Alineada() != 0; } else general["bcentro"] = BarraWindows.Alineada() != 0; } catch (Exception x) { Registrar(x); }
        string g = Path.Combine(datos, "reloj.json");
        if (File.Exists(g)) try { Dictionary<string, object> d = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(g)); if (d.ContainsKey("t")) fin = (long)double.Parse(T(d, "fin"), System.Globalization.CultureInfo.InvariantCulture); } catch (Exception x) { Registrar(x); }
        await PonerIdioma(); c.Navigate(Host + "index.html");
        if (!callada || Programa.BarraReal || Array.IndexOf(Environment.GetCommandLineArgs(), "--visible") > 0) RegisterShellHookWindow(Handle); gancho = SetWinEventHook(3, 3, IntPtr.Zero, evento, 0, 0, 0);
        reloj.Start();
        if (Oculta) { arriba = false; Visible = false; } else Acomodar();
        EntrarConCuidado(); LeerBarras(); PonerInferior(); AvisarSeguro(); HoraWindows(); Tirador(); AtajoJuego(); AtajosFijas(); AvisarGeneral(); if (!callada || Array.IndexOf(Environment.GetCommandLineArgs(), "--copia") > 0) AddClipboardFormatListener(Handle);
    }
    static readonly System.Text.RegularExpressions.Regex Video = new System.Text.RegularExpressions.Regex(@"^(meet\.google\.com|([\w-]+\.)*zoom\.us|teams\.(microsoft|live)\.com|([\w-]+\.)*webex\.com|whereby\.com)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    static readonly Dictionary<string, string> Buscadores = new Dictionary<string, string> {
        { "google", "https://www.google.com/search?q=" }, { "perplexity", "https://www.perplexity.ai/search?q=" }, { "chatgpt", "https://chatgpt.com/?q=" }, { "claude", "https://claude.ai/new?q=" },
        { "youtube", "https://www.youtube.com/results?search_query=" }, { "maps", "https://www.google.com/maps/search/?api=1&query=" }, { "wikipedia", "https://es.wikipedia.org/w/index.php?search=" }, { "github", "https://github.com/search?q=" } };
    static string T(Dictionary<string, object> m, string k) { object v; return m.TryGetValue(k, out v) && v != null ? Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) : ""; }
    DateTime proximoVistazo;
    void Mensaje(Dictionary<string, object> m) {
        if ((general["juego"] || T(m, "op") == "jclara" || T(m, "op") == "macro") && MensajeJuego(m)) return;
        switch (T(m, "op")) {
            case "listo":
                lista = true; bateriaDicha = ""; proximaBateria = DateTime.MinValue; sonaba = ""; if (Tienda.Es) LeerTienda(); string n = Path.Combine(datos, "notas.json");
                Mandar(new { op = "notas", texto = File.Exists(n) ? File.ReadAllText(n) : "[]" });
                string r = Path.Combine(datos, "reloj.json"); Mandar(new { op = "reloj", texto = File.Exists(r) ? File.ReadAllText(r) : "{}" });
                OlvidarProgs(); AvisarGeneral(); AvisarMenu(); AvisarProgs(); AvisarMods(); AvisarMacros(); AvisarFijas(); AvisarVersion(""); LeerCiudad(); proximoClima = DateTime.MinValue; botonClima = -1; LeerAccesos(); string z = Path.Combine(datos, "buscador.json"); if (File.Exists(z)) Mandar(new { op = "pref", texto = File.ReadAllText(z) }); AvisarCals(); AvisarAjustes(); proxima = DateTime.Now; break;
            case "fijar": Ajustar(!fijada, false); break;
            case "esconder": Ajustar(false, true); break;
            case "notas": Escribir("notas.json", Encoding.UTF8.GetBytes(T(m, "texto"))); break;
            case "solapas": { bool antes = configurando; configurando = T(m, "v") == "True"; int.TryParse(T(m, "n"), out solapa); Enseguida(); if (Compacta && antes != configurando && !chat) Ubicar(); SolapasAlDia(); if (antes && !configurando && Visible && Oculta && !porBorde) Acomodar(); break; }
            case "idioma": CambiarIdioma(T(m, "v")); break;
            case "ancho": Ensanchar(T(m, "v")); break;
            case "buscar": { string b; if (Buscadores.TryGetValue(T(m, "m"), out b)) Abrir(b.Replace("//es.", "//" + Idi.Codigo + ".") + Uri.EscapeDataString(T(m, "q"))); break; }
            case "luz": TocoLuz(m); break; case "logo": ElegirLogo(T(m, "v")); break; case "anchoabajo": AnchoAbajo(T(m, "v")); break; case "busca": TocoFiltro(m); break; case "menu": TocoMenu(m); break; case "prog": TocoProg(m); break; case "editar": Editar(T(m, "v") == "True"); break; case "lleva": if (Acomodando && (Llaves.ContainsKey(T(m, "k")) || T(m, "k") == "inicio" || T(m, "k") == "buscar")) Llevar(T(m, "k"), null, T(m, "en") == "" ? "" : "costado"); break; case "lugar": PonerLugar(T(m, "k"), T(m, "en"), T(m, "v") == "True"); break; case "mochila": TocoMochila(m); break; case "maxi": PonerMaxi(T(m, "k"), T(m, "v")); break; case "orden": PonerOrden(T(m, "z"), T(m, "l")); break; case "lado": PonerLado(T(m, "v")); break; case "mudar": Mudar(0); break; case "posicion": PonerBorde(T(m, "v")); break; case "donde": PonerDonde(T(m, "k"), T(m, "v")); break; case "pie": TocoPie(T(m, "q"), T(m, "x")); break;
            case "red": if (T(m, "m") == "medir") Medir(); else Abrir("ms-settings:network-status"); break;
            case "gen": { string i = T(m, "k"); if (general.ContainsKey(i)) { if (i == "reemplaza" && seguro) { seguro = false; general[i] = false; } general[i] = !general[i]; Escribir("general.json", Encoding.UTF8.GetBytes(js.Serialize(general))); AtajosFijas(); AvisarGeneral(); Enseguida(); AvisarFijas(); HoraWindows(); AtajoJuego(); if (i == "reemplaza" || inf != null) { PonerInferior(); if (!chat && Visible) Ubicar(); } if (i == "auto" || i == "compacta" || i == "reemplaza" && general["compacta"]) { if (!general["auto"] && !escondida) Asoma(); Acomodar(); } } break; }
            case "pref": Escribir("buscador.json", Encoding.UTF8.GetBytes(T(m, "texto"))); break;
            case "evento": if (System.Text.RegularExpressions.Regex.IsMatch(T(m, "f"), @"^\d{8}T\d{6}/\d{8}T\d{6}$")) { Abrir("https://calendar.google.com/calendar/render?action=TEMPLATE&dates=" + T(m, "f")); apuro = DateTime.Now.AddMinutes(6); proxima = DateTime.Now.AddMinutes(1); } break;
            case "musica": Mover(T(m, "m")); break;
            case "cierrasesiones": CerrarSesiones(); break;
            case "fijaabre": ConFija(T(m, "id"), false); break;
            case "fijacierra": ConFija(T(m, "id"), true); break;
            case "fijaimg": Fijar(); break; case "pegadir": if (callada) Direccion(T(m, "t")); break; // solo en pruebas, sin tocar el portapapeles
            case "sincaptura": ultima = null; direccion = ""; break;
            case "avisa": Avisar(m); break;
            case "usos": Usos(); break;
            case "verversion": Actualizar(); break;
            // abre una página en el navegador: la app no manda nada, y lo que se cuenta es lo que la persona toca ahí
            case "opinar": Abrir("https://axelrosso.com/solapita/opinar/?i=" + Idi.Codigo + "&v=" + Version.ToString(2) + (T(m, "m") == "sin-ia" ? "&m=sin-ia" : "")); break;
            case "ciudad": BuscarCiudad(T(m, "q"), T(m, "zona")); break;
            case "ciudadok": ElegirCiudad(T(m, "nombre"), T(m, "lat"), T(m, "lon")); break;
            case "modcargar": CargarMod(T(m, "en")); break;
            case "modabre": AbrirMod(T(m, "f")); break;
            case "modborra": BorrarMod(T(m, "f")); break;
            case "modcarpeta": Abrir(CarpetaMods); break;
            case "arranque": Arrancar(T(m, "v") == "True"); AvisarGeneral(); break;
            case "widgets": Abrir("ms-settings:taskbar"); break;
            case "pronostico": if (ciudad != null) Abrir("https://www.google.com/search?q=" + Uri.EscapeDataString("clima " + ciudad.nombre)); break;
            case "sinc": proxima = DateTime.Now; break;
            case "google": Abrir("https://calendar.google.com/calendar/r/settings"); break;
            case "reunion": { Uri u; if (Uri.TryCreate(T(m, "url"), UriKind.Absolute, out u) && u.Scheme == "https" && Video.IsMatch(u.Host)) Abrir(u.AbsoluteUri); break; }
            case "mapa": if (T(m, "q") != "") Abrir("https://www.google.com/maps/search/?api=1&query=" + Uri.EscapeDataString(T(m, "q"))); break;
            case "acc": AbrirAcceso(T(m, "id")); break;
            case "accver": { string i = T(m, "id"); if (!accesos.activos.Remove(i)) accesos.activos.Add(i); GuardarAccesos(); break; }
            case "accborrar": { string i = T(m, "id"); accesos.activos.Remove(i); accesos.propios.RemoveAll(x => x.id == i); GuardarAccesos(); break; }
            case "accweb": AgregarWeb(T(m, "nombre"), T(m, "url"), T(m, "dibujo")); break;
            case "acceditar": { Acc a = accesos.propios.Find(x => x.id == T(m, "id")); if (a == null) break; string nn = T(m, "nombre"); if (nn != "") a.nombre = nn.Length > 40 ? nn.Substring(0, 40) : nn; a.dibujo = T(m, "dibujo"); GuardarAccesos(); Mandar(new { op = "accok" }); break; }
            case "accprog": BeginInvoke((Action)AgregarPrograma); break;
            case "timer": if (horaW != null) horaW.Decir(js.Serialize(new { op = "reloj", texto = T(m, "texto") })); fin = (long)double.Parse(T(m, "fin"), System.Globalization.CultureInfo.InvariantCulture); Escribir("reloj.json", Encoding.UTF8.GetBytes(T(m, "texto"))); break;
            case "reloj": if (horaW != null) horaW.Decir(js.Serialize(new { op = "reloj", texto = T(m, "texto") })); Escribir("reloj.json", Encoding.UTF8.GetBytes(T(m, "texto"))); break;
            case "cal": GuardarCal(int.Parse(T(m, "id")), T(m, "nombre"), T(m, "url")); break;
            case "calborrar": BorrarCal(int.Parse(T(m, "id"))); break;
        }
    }
    void Mandar(object o) { if (lista && web.CoreWebView2 != null) { string j = js.Serialize(o); web.CoreWebView2.PostWebMessageAsJson(j); Anotar(j); } }
    void Abrir(string u) { porBorde = false; Process.Start(new ProcessStartInfo(u) { UseShellExecute = true }); }
    void Escribir(string nombre, byte[] b) {
        string f = Path.Combine(datos, nombre), t = f + ".tmp"; File.WriteAllBytes(t, b);
        if (File.Exists(f)) File.Replace(t, f, f + ".ant"); else File.Move(t, f);
    }
    void Registrar(Exception x) { try { File.AppendAllText(Path.Combine(datos, "errores.txt"), DateTime.Now.ToString("s") + " " + x.GetType().Name + ": " + x.Message + "\r\n"); } catch { } }

    // hora de Windows y red
    readonly Dictionary<string, bool> general = new Dictionary<string, bool> { { "hora", true }, { "temporizador", true }, { "red", true }, { "musica", true }, { "juego", false }, { "clima", true }, { "ram", true }, { "cpu", true }, { "reuniones", true }, { "capturas", true }, { "alcopiar", false }, { "anuncios", true }, { "pista", true }, { "fijas", true }, { "corte", true }, { "auto", false }, { "borde", true }, { "reemplaza", false }, { "flota", true }, { "ajusta", false }, { "une", true }, { "compacta", false }, { "tope", false }, { "bbuscar", true }, { "bsonido", true }, { "bavisos", true }, { "bbandeja", true }, { "bhora", true }, { "bcentro", true }, { "propio", true }, { "bateria", true }, { "autoinf", false }, { "autotope", false }, { "llena", true }, { "luz", true }, { "botonia", true }, { "abajo", true } };
    void AvisarGeneral() { Mandar(new { op = "gen", once = Programa.Once, h12 = Idi.H12, hora = general["hora"], temporizador = general["temporizador"], red = general["red"], musica = general["musica"], juego = general["juego"], clima = general["clima"], ram = general["ram"], cpu = general["cpu"], bateria = general["bateria"], conBateria = bateria >= 0, reuniones = general["reuniones"], capturas = general["capturas"], alcopiar = general["alcopiar"], anuncios = general["anuncios"], pista = general["pista"], botonia = general["botonia"], fijas = general["fijas"], corte = general["corte"], auto = general["auto"], borde = general["borde"], puede = !Tienda.Es, reemplaza = Reemplaza, flota = general["flota"], une = general["une"], abajo = general["abajo"], progs = ProgsPanel, anchoAbajo = anchoAbajo, compacta = general["compacta"], tope = general["tope"], lado = Bordes[BordeDe], donde = new { hora = Elegido("hora"), ram = Elegido("ram"), cpu = Elegido("cpu"), red = Elegido("red"), luz = Elegido("luz"), sonido = Elegido("sonido"), avisos = Elegido("avisos"), bandeja = Elegido("bandeja"), bateria = Elegido("bateria"), agenda = dondes.ContainsKey("agenda") ? dondes["agenda"] : "auto" }, va = Repartido(), movido = Movido, lleva = true, llevaProg = !Tienda.Es, copia = Mochila.HayCopia(datos), filtro = Filtro.Actual, ladoPanel = Compacta ? "hora" : Izq ? "izquierda" : "derecha", horaArriba = HoraArriba, agendaArriba = AgendaArriba, horaPanel = HoraPanel, orden = string.Join(",", orden.ContainsKey("panel") ? orden["panel"] : new List<string>()), bbuscar = general["bbuscar"], bsonido = general["bsonido"], bavisos = general["bavisos"], bbandeja = general["bbandeja"], bhora = general["bhora"], bcentro = general["bcentro"], propio = general["propio"], autoinf = general["autoinf"], autotope = general["autotope"], maxi = new { inf = Maxi("inf"), sup = Maxi("sup") }, luz = general["luz"], logo = logo, combo = Fijas.Combo, arranque = Arranca(), ancho = anchoBarra, solapas = true, claraBarra = claraBarra, claraPanel = claraPanel, ias = new List<string>(IAs().Keys) }); }
    // el apagado se anota donde lo anota Windows: así una actualización no lo vuelve a prender
    const string Aprobados = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run"; string Clave { get { return callada ? "SolapitaPrueba" : "Solapita"; } }
    bool Arranca() {
        if (Tienda.Es) return Tienda.Prendido;
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Programa.Correr)) if (k == null || k.GetValue(Clave) == null) return false;
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Aprobados)) { byte[] v = k == null ? null : k.GetValue(Clave) as byte[]; return v == null || v.Length == 0 || (v[0] & 1) == 0; }
    }
    async void LeerTienda() { try { await Tienda.Leer(); AvisarGeneral(); } catch (Exception x) { Registrar(x); } }
    async void ArrancarTienda(bool si) {
        try { if (!await Tienda.Arrancar(si)) Abrir("ms-settings:startupapps"); } catch (Exception x) { Registrar(x); } AvisarGeneral();
    }
    void Arrancar(bool si) {
        if (Tienda.Es) { ArrancarTienda(si); return; }
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Programa.Correr)) k.SetValue(Clave, "\"" + Application.ExecutablePath + "\"");
        byte[] v = new byte[12]; v[0] = (byte)(si ? 2 : 3); if (!si) BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()).CopyTo(v, 4);
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Aprobados)) k.SetValue(Clave, v, RegistryValueKind.Binary);
    }
    bool cerrando;
    void HoraWindows() { if (!callada && Programa.Once) PonerHora(cerrando || Reemplaza || escondida || Sola || !general["hora"] || sinHora, cerrando); }
    // si otra ventana tapa el reloj de la barra, el de Windows vuelve; así siempre hay una hora a la vista
    bool sinHora, sinHoraAhora; DateTime sinHoraDesde, miradaHora;
    void HoraSegunBarra() {
        if (callada || Reemplaza || !Programa.Once || !general["hora"] || escondida || Sola || chat || DateTime.UtcNow < miradaHora) return; miradaHora = DateTime.UtcNow.AddMilliseconds(400); if (PantallaCompleta()) return;
        bool t = !Visible || GetAncestor(WindowFromPoint(new Point(Left + Width / 4, Top + Math.Min(Height / 4, 130))), 2) != Handle; if (t != sinHoraAhora) { sinHoraAhora = t; sinHoraDesde = DateTime.UtcNow; }
        if (t == sinHora || DateTime.UtcNow - sinHoraDesde < TimeSpan.FromMilliseconds(1200)) return; sinHora = t; HoraWindows();
    }
    // la ventana que está donde va la barra, sin contar las propias: ¿ocupa toda la pantalla principal?
    DateTime miradaOcupada; bool ocupada; [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n); [DllImport("user32.dll")] static extern IntPtr GetTopWindow(IntPtr h);
    bool Ocupada() {
        if (Programa.FrenteDePrueba != null || Programa.AdelanteDePrueba) return PantallaCompleta(); if (DateTime.UtcNow < miradaOcupada) return ocupada; miradaOcupada = DateTime.UtcNow.AddMilliseconds(250);
        Rectangle s = Screen.PrimaryScreen.Bounds; int x = Left - Programa.Corrida + Width / 2, y = Top + Height / 2; IntPtr h = GetTopWindow(IntPtr.Zero);
        for (int i = 0; i < 400 && h != IntPtr.Zero; i++, h = GetWindow(h, 2)) {
            Rect r; int c; if (!IsWindowVisible(h) || IsIconic(h) || Mia(h) || !GetWindowRect(h, out r) || x < r.l || x >= r.r || y < r.t || y >= r.b || DwmGetWindowAttribute(h, 14, out c, 4) == 0 && c != 0) continue;
            if (EsEscritorio(h)) return ocupada = false; if ((GetWindowLong(h, -20) & 0x20) != 0 || EsDePaso(h)) continue; // transparentes al clic y recortadores
            return ocupada = IsZoomed(h) || r.l <= s.Left && r.t <= s.Top && r.r >= s.Right && r.b >= s.Bottom;
        }
        return ocupada = false;
    }
    public static void PonerHora(bool ver, bool espera = false) {
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced")) {
            if ((ver ? 1 : 0).Equals(k.GetValue("ShowSystrayDateTimeValueName", 1))) return;
            k.SetValue("ShowSystrayDateTimeValueName", ver ? 1 : 0, RegistryValueKind.DWord);
        }
        WaitCallback avisa = delegate { IntPtr r; SendMessageTimeout(new IntPtr(0xffff), 0x1a, IntPtr.Zero, "TraySettings", 2, 500, out r); }; if (espera) avisa(null); else ThreadPool.QueueUserWorkItem(avisa); // aparte: un programa trabado no frena la barra
    }
    Pestana tira;
    void Tirador() {
        if (tira == null) {
            tira = new Pestana();
            tira.MouseDown += delegate { BeginInvoke((Action)delegate { Ajustar(false, false); }); };
            new Pista().SetToolTip(tira, Idi.T("Mostrar el panel"));
        }
        bool v = escondida && !Sola && (!Visible || yendose) && !PantallaCompleta() && !Tapada();
        if (tira.Visible != v) tira.Visible = v;
    }
    long bajo, subio; DateTime medida, proximaRed, proximoDns; int fallas; bool dnsMal, midiendo;
    static bool Placa(NetworkInterface n) { return n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel && n.GetIPProperties().GatewayAddresses.Count > 0; }
    List<NetworkInterface> placas; DateTime proximasPlacas; volatile bool cambioRed; bool miraWifi;
    void Red() {
        DateTime a = DateTime.UtcNow; double s = (a - medida).TotalSeconds; if (s < 2) return;
        long b = 0, u = 0; bool hay = false;
        if (placas == null || cambioRed || a >= proximasPlacas) { if (placas == null) NetworkChange.NetworkAddressChanged += delegate { cambioRed = true; }; cambioRed = false; proximasPlacas = a.AddSeconds(10); miraWifi = true; placas = new List<NetworkInterface>(); foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces()) if (Placa(n)) placas.Add(n); }
        foreach (NetworkInterface n in placas) { hay = true; IPInterfaceStatistics e = n.GetIPStatistics(); b += e.BytesReceived; u += e.BytesSent; }
        bool sirve = medida != DateTime.MinValue && s < 20 && b >= bajo && u >= subio; double vb = sirve ? (b - bajo) / s : 0, vu = sirve ? (u - subio) / s : 0;
        bajo = b; subio = u; medida = a; usoB = vb; usoS = vu;
        long en = 0; foreach (NetworkInterface n in placas) if (n.Speed > en) en = n.Speed;
        enlace = en / 1e6; bool fijo = false; foreach (NetworkInterface n in placas) if (n.NetworkInterfaceType != NetworkInterfaceType.Wireless80211) fijo = true; bool wifi = hay && !fijo; if (miraWifi) { miraWifi = false; MirarWifi(wifi); }
        if (fijo && enlace > memoria.enlace) memoria.enlace = enlace;
        if (hay && a >= proximaRed && !midiendo) Probar();
        // una medición corta cada 6 horas, solo si nadie está usando la conexión ni hay un juego en pantalla completa
        if (general["red"] && hay && fallas == 0 && !probando && a >= proximaMedida && a - inicio > TimeSpan.FromMinutes(3) && vb < 300000 && vu < 300000 && !callada && !PantallaCompleta()) Medir();
        int bl = Mediana(memoria.ms), br = Mediana(memoria.ruido); double nb = Normal(memoria.baja), ult = memoria.baja.Count > 0 ? memoria.baja[memoria.baja.Count - 1] : 0;
        bool ocupada = probando || vb * 8 / 1e6 > Math.Max(5, nb * .3) || vu * 8 / 1e6 > Math.Max(3, Normal(memoria.sube) * .3);
        if (!hay && fallas < 2) { fallas = 2; proximaRed = a; } // al volver el cable o el wifi, primero se confirma que haya internet
        string e2 = !hay ? "cable" : fallas > 1 ? "internet" : dnsMal ? "dns" : fijo && enlace < memoria.enlace * .5 ? "cablelento" : Evaluar(muestras, memoria.ms.Count < 6 ? 0 : bl, br, ocupada, ult, memoria.baja.Count < 3 ? 0 : nb);
        if (Programa.RedDePrueba != "") try { string z = File.ReadAllText(Programa.RedDePrueba).Trim(); if (z != "") e2 = z; } catch (IOException) { }
        MirarCorte(e2, a, s);
        nivelInf = e2 == "bien" ? "" : e2 == "cable" || e2 == "internet" || e2 == "dns" ? "mal" : "medio"; redInf = e2 == "cable" ? Idi.T("Sin conexión a la red") : e2 == "internet" ? Idi.T("Sin internet") : (wifi && redWifi != "" ? redWifi : Idi.T(wifi ? "Wifi" : "Cable")) + (Actual(muestras) > 0 ? " · " + Actual(muestras) + " ms" : "");
        if (Visible || MiraW) Mandar(new { op = "red", estado = e2, baja = vb, sube = vu, ms = Actual(muestras), @base = memoria.ms.Count < 6 ? 0 : bl, ruido = Ruido(muestras), ruidoBase = br, perdida = Perdida(muestras), vd = ult, vu = memoria.sube.Count > 0 ? memoria.sube[memoria.sube.Count - 1] : 0, vb = memoria.baja.Count < 2 ? 0 : nb, vbs = memoria.sube.Count < 2 ? 0 : Normal(memoria.sube), wifi = wifi, nombre = redWifi, enlace = enlace, probando = probando, fallo = noMidio, cuando = memoria.cuando });
    }
    // lo que la barra aprendió de esta conexión
    public class Memoria { public List<int> ms = new List<int>(); public List<int> ruido = new List<int>(); public List<double> baja = new List<double>(); public List<double> sube = new List<double>(); public double enlace; public string cuando = ""; public long ultima; }
    Memoria memoria = new Memoria(); readonly List<int> muestras = new List<int>(); int limpias; double usoB, usoS, enlace; bool probando;
    readonly DateTime inicio = DateTime.UtcNow; DateTime proximaMedida;
    static int Mediana(List<int> l) { if (l.Count == 0) return 0; List<int> o = new List<int>(l); o.Sort(); return o[o.Count / 2]; }
    static double Normal(List<double> l) { if (l.Count == 0) return 0; List<double> o = new List<double>(l); o.Sort(); return o[(int)((o.Count - 1) * .7)]; }
    static List<int> Buenas(List<int> m, int n) { List<int> b = m.FindAll(x => x >= 0); return b.GetRange(Math.Max(0, b.Count - n), Math.Min(n, b.Count)); }
    static int Actual(List<int> m) { return Mediana(Buenas(m, 5)); }
    static int Ruido(List<int> m) { List<int> b = Buenas(m, 12); if (b.Count < 2) return 0; int s = 0; for (int i = 1; i < b.Count; i++) s += Math.Abs(b[i] - b[i - 1]); return s / (b.Count - 1); }
    static int Perdida(List<int> m) { return m.Count == 0 ? 0 : m.FindAll(x => x < 0).Count * 100 / m.Count; }
    static string Evaluar(List<int> m, int bl, int br, bool ocupada, double ult, double nb) {
        if (m.Count >= 12 && Perdida(m) >= 10) return "cortes";
        // si la conexión está en uso es normal que responda más lento
        if (!ocupada && m.Count >= 6) { int a = Actual(m), r = Ruido(m); if (bl > 0 ? a > Math.Max(bl * 2.5, bl + 40) : a > 200) return "lenta"; if (r > Math.Max(br * 3, 30)) return "ruido"; }
        if (nb > 0 && ult < nb * .5) return "baja";
        return "bien";
    }
    void GuardarRed() { try { Escribir("red.json", Encoding.UTF8.GetBytes(js.Serialize(memoria))); } catch (IOException x) { Registrar(x); } }
    void Anotar(int t) {
        if (probando) return; // la propia medición altera la respuesta
        muestras.Add(t); if (muestras.Count > 30) muestras.RemoveAt(0);
        bool uso = probando || usoB > 600000 || usoS > 300000; limpias = t < 0 || uso ? 0 : limpias + 1;
        if (limpias < 30) return;
        limpias = 0; memoria.ms.Add(Mediana(Buenas(muestras, 30))); memoria.ruido.Add(Ruido(muestras));
        while (memoria.ms.Count > 288) memoria.ms.RemoveAt(0); while (memoria.ruido.Count > 288) memoria.ruido.RemoveAt(0); GuardarRed();
    }
    async void Medir() {
        if (probando) return; probando = true;
        try {
            double b = await Task.Run(() => Caudal(false)); double s = b > 0 ? await Task.Run(() => Caudal(true)) : 0;
            if (b > 0) { memoria.baja.Add(Math.Round(b, 1)); if (s > 0) memoria.sube.Add(Math.Round(s, 1)); while (memoria.baja.Count > 40) memoria.baja.RemoveAt(0); while (memoria.sube.Count > 40) memoria.sube.RemoveAt(0); memoria.cuando = DateTime.Now.ToString("d/M ") + Idi.Hora(DateTime.Now); memoria.ultima = DateTime.UtcNow.Ticks; GuardarRed(); }
            // si salió baja se confirma a los 10 minutos, y después cada vez más espaciado: así se nota cuando se arregla
            noMidio = b <= 0; if (b > 0 && !Floja) repite = 0; proximaMedida = DateTime.UtcNow.AddMinutes(b <= 0 ? 60 : !Floja ? 360 : repite < Repasos.Length ? Repasos[repite++] : 360);
        } catch (Exception x) { Registrar(x); noMidio = true; proximaMedida = DateTime.UtcNow.AddHours(1); } finally { probando = false; }
    }
    int repite; bool noMidio; static readonly int[] Repasos = { 10, 60, 180 };
    static bool Baja(List<double> l) { return l.Count >= 3 && l[l.Count - 1] < Normal(l) * .5; }
    bool Floja { get { return Baja(memoria.baja) || Baja(memoria.sube); } }
    // megas por segundo, contra el medidor público de Cloudflare: 4 conexiones, 4 segundos, el primero no cuenta
    async Task<double> Caudal(bool subir) {
        long total = 0; Stopwatch w = Stopwatch.StartNew(); long desde = -1; double t0 = 0; byte[] datosS = new byte[250000]; int mal = 0;
        using (CancellationTokenSource fin2 = new CancellationTokenSource(4000)) {
            List<Task> l = new List<Task>();
            for (int i = 0; i < 4; i++) l.Add(Task.Run(async () => {
                byte[] z = new byte[65536];
                try {
                    while (!fin2.IsCancellationRequested && mal < 4) {
                        if (subir) using (HttpResponseMessage r = await http.PostAsync("https://speed.cloudflare.com/__up", new ByteArrayContent(datosS), fin2.Token)) { if (!r.IsSuccessStatusCode) { Interlocked.Increment(ref mal); continue; } Interlocked.Add(ref total, datosS.Length); }
                        else using (HttpResponseMessage r = await http.GetAsync("https://speed.cloudflare.com/__down?bytes=25000000", HttpCompletionOption.ResponseHeadersRead, fin2.Token)) {
                            if (!r.IsSuccessStatusCode) { Interlocked.Increment(ref mal); continue; }
                            using (Stream s = await r.Content.ReadAsStreamAsync()) { int n; while (!fin2.IsCancellationRequested && (n = await s.ReadAsync(z, 0, z.Length, fin2.Token)) > 0) Interlocked.Add(ref total, n); }
                        }
                    }
                } catch (OperationCanceledException) { } catch (HttpRequestException) { Interlocked.Increment(ref mal); } catch (IOException) { } catch (WebException) { } catch (ObjectDisposedException) { }
            }));
            await Task.Delay(1000); desde = Interlocked.Read(ref total); t0 = w.Elapsed.TotalSeconds;
            await Task.Delay(2900); long hasta = Interlocked.Read(ref total); double t1 = w.Elapsed.TotalSeconds;
            fin2.Cancel(); await Task.WhenAny(Task.WhenAll(l), Task.Delay(2000));
            return mal >= 4 ? 0 : (hasta - desde) * 8 / 1e6 / (t1 - t0);
        }
    }
    async void Probar() {
        midiendo = true;
        try {
            long t = -1; bool primera = false;
            foreach (string ip in new[] { "1.1.1.1", "8.8.8.8" }) { try { using (Ping p = new Ping()) { PingReply r = await p.SendPingAsync(ip, 1500); if (r.Status == IPStatus.Success) { t = r.RoundtripTime; primera = ip == "1.1.1.1"; break; } } } catch (PingException) { } }
            if (t < 0) try { using (System.Net.Sockets.TcpClient c = new System.Net.Sockets.TcpClient()) { Stopwatch w = Stopwatch.StartNew(); Task k = c.ConnectAsync("1.1.1.1", 443); if (await Task.WhenAny(k, Task.Delay(2500)) == k && c.Connected) t = w.ElapsedMilliseconds; else { Task z = k.ContinueWith(x => x.Exception); } } } catch (Exception) { }
            if (t >= 0) fallas = 0; else fallas++;
            Anotar(primera ? (int)t : -1);
            if (t >= 0 && DateTime.UtcNow >= proximoDns) {
                proximoDns = DateTime.UtcNow.AddSeconds(dnsMal ? 10 : 45);
                Task<IPAddress[]> d = Dns.GetHostAddressesAsync("www.google.com"); bool ok = await Task.WhenAny(d, Task.Delay(6000)) == d && d.Status == TaskStatus.RanToCompletion; dnsMal = !ok;
                if (!ok) { Task z = d.ContinueWith(x => x.Exception); }
            }
        } finally { midiendo = false; proximaRed = DateTime.UtcNow.AddSeconds(fallas > 0 ? 3 : 10); }
    }
    // lo que se está reproduciendo, de cualquier programa, por los controles de medios de Windows
    Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager medios; Windows.Media.Control.GlobalSystemMediaTransportControlsSession sesion;
    bool mirando; DateTime proximaMusica; string sonaba = "", tapaDe = "", tapa = ""; readonly List<string> sonaron = new List<string>();
    static Task<R> Tarea<R>(Windows.Foundation.IAsyncOperation<R> o) {
        TaskCompletionSource<R> t = new TaskCompletionSource<R>();
        o.Completed = delegate(Windows.Foundation.IAsyncOperation<R> x, Windows.Foundation.AsyncStatus e) { try { if (e == Windows.Foundation.AsyncStatus.Completed) t.TrySetResult(x.GetResults()); else t.TrySetException(x.ErrorCode ?? new Exception("cancelado")); } catch (Exception y) { t.TrySetException(y); } };
        return t.Task;
    }
    async void Musica() {
        mirando = true; proximaMusica = DateTime.UtcNow.AddSeconds(1.5);
        try {
            if (medios == null) medios = await Tarea(Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
            Windows.Media.Control.GlobalSystemMediaTransportControlsSession s = null; List<string> hay = new List<string>();
            // se muestra lo que suena, o lo último que sonó y quedó en pausa
            foreach (Windows.Media.Control.GlobalSystemMediaTransportControlsSession x in medios.GetSessions()) {
                string i = x.SourceAppUserModelId; hay.Add(i);
                if (x.GetPlaybackInfo().PlaybackStatus == Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing) { sonaron.Remove(i); sonaron.Add(i); }
            }
            sonaron.RemoveAll(i => !hay.Contains(i));
            if (sonaron.Count > 0) foreach (Windows.Media.Control.GlobalSystemMediaTransportControlsSession x in medios.GetSessions()) if (x.SourceAppUserModelId == sonaron[sonaron.Count - 1]) s = x;
            sesion = s;
            if (s == null) { if (sonaba != "nada") { sonaba = "nada"; Mandar(new { op = "musica" }); } return; }
            Windows.Media.Control.GlobalSystemMediaTransportControlsSessionMediaProperties p = await Tarea(s.TryGetMediaPropertiesAsync());
            Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackInfo k = s.GetPlaybackInfo(); bool suena = k.PlaybackStatus == Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            string cancion = s.SourceAppUserModelId + "|" + p.Title + "|" + p.Artist;
            if (cancion != tapaDe) { tapa = ""; try { tapa = p.Thumbnail == null ? "" : await Tapa(p.Thumbnail); } catch (Exception) { } if (tapa != "") tapaDe = cancion; }
            Windows.Media.Control.GlobalSystemMediaTransportControlsSessionTimelineProperties li = s.GetTimelineProperties(); double dura = (li.EndTime - li.StartTime).TotalSeconds, pos = (li.Position - li.StartTime).TotalSeconds; long cuando = li.LastUpdatedTime.Year < 2000 ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : li.LastUpdatedTime.ToUnixTimeMilliseconds();
            string e2 = li.LastUpdatedTime.Ticks + "|" + (int)dura + cancion + suena + k.Controls.IsNextEnabled + k.Controls.IsPreviousEnabled + tapa.Length;
            if (e2 != sonaba) { sonaba = e2; Mandar(new { op = "musica", titulo = p.Title, artista = p.Artist, suena = suena, sig = k.Controls.IsNextEnabled, ant = k.Controls.IsPreviousEnabled, tapa = tapa, dura = dura, pos = pos, cuando = cuando }); }
        } catch (Exception x) { medios = null; proximaMusica = DateTime.UtcNow.AddSeconds(30); Registrar(x); } finally { mirando = false; }
    }
    static async Task<string> Tapa(Windows.Storage.Streams.IRandomAccessStreamReference r) {
        using (Windows.Storage.Streams.IRandomAccessStreamWithContentType s = await Tarea(r.OpenReadAsync())) {
            if (s.Size == 0 || s.Size > 8000000) return "";
            using (Windows.Storage.Streams.DataReader l = new Windows.Storage.Streams.DataReader(s.GetInputStreamAt(0))) {
                TaskCompletionSource<uint> t = new TaskCompletionSource<uint>(); Windows.Storage.Streams.DataReaderLoadOperation o = l.LoadAsync((uint)s.Size);
                o.Completed = delegate(Windows.Foundation.IAsyncOperation<uint> x, Windows.Foundation.AsyncStatus e) { if (e == Windows.Foundation.AsyncStatus.Completed) t.TrySetResult(x.GetResults()); else t.TrySetException(new IOException("tapa")); };
                byte[] b = new byte[await t.Task]; l.ReadBytes(b);
                using (MemoryStream m = new MemoryStream(b)) using (Image i = Image.FromStream(m)) using (Bitmap c = new Bitmap(80, 80)) using (Graphics g = Graphics.FromImage(c)) using (MemoryStream f = new MemoryStream()) {
                    int n = Math.Min(i.Width, i.Height); g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.DrawImage(i, new Rectangle(0, 0, 80, 80), new Rectangle((i.Width - n) / 2, (i.Height - n) / 2, n, n), GraphicsUnit.Pixel); c.Save(f, System.Drawing.Imaging.ImageFormat.Png); return "data:image/png;base64," + Convert.ToBase64String(f.ToArray());
                }
            }
        }
    }
    async void Mover(string que) {
        Windows.Media.Control.GlobalSystemMediaTransportControlsSession s = sesion; if (s == null) return;
        try { if (que == "sig") await Tarea(s.TrySkipNextAsync()); else if (que == "ant") await Tarea(s.TrySkipPreviousAsync()); else await Tarea(s.TryTogglePlayPauseAsync()); } catch (Exception x) { Registrar(x); }
        proximaMusica = DateTime.UtcNow.AddMilliseconds(250);
    }

    // accesos: los programas solo se agregan desde el selector de archivos
    static Acc B(string i, string n, string d) { return new Acc { id = i, nombre = n, destino = d }; }
    // si está instalada la app se abre esa; si no, la web
    static readonly Dictionary<string, string> Apps = new Dictionary<string, string> { { "whatsapp", "whatsapp" }, { "claude", "claude" }, { "spotify", "spotify" } };
    // páginas instaladas como app desde Chrome, Edge o Brave: tienen su acceso en el menú Inicio
    static readonly Dictionary<string, string> Instaladas = new Dictionary<string, string>();
    static void BuscarInstaladas() {
        Instaladas.Clear(); string raiz = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        try { foreach (string d in Directory.GetDirectories(raiz)) foreach (string f in Directory.GetFiles(d, "*.lnk")) foreach (Acc a in Base) if ((a.id == "youtube" || a.id == "ytmusic" || a.id == "gmail" || a.id == "gcal") && string.Equals(Path.GetFileNameWithoutExtension(f), a.nombre, StringComparison.OrdinalIgnoreCase)) Instaladas[a.id] = f; } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
    static bool HayApp(string id) { string p; if (Instaladas.ContainsKey(id)) return true; if (!Apps.TryGetValue(id, out p)) return false; uint n = 300; return AssocQueryString(0x1000, 4, p, null, new StringBuilder(300), ref n) == 0; }
    static readonly Acc[] Base = { B("calc", "Calculadora", ""), B("captura", "Captura", "ms-screenclip:"), B("carpetas", "Archivos", "explorer.exe"), B("bloc", "Bloc de notas", "notepad.exe"), B("tareas", "Administrador de tareas", "taskmgr.exe"), B("ajustes", "Ajustes de Windows", "ms-settings:"),
        B("gmail", "Gmail", "https://mail.google.com"), B("gcal", "Google Calendar", "https://calendar.google.com"), B("drive", "Google Drive", "https://drive.google.com"), B("github", "GitHub", "https://github.com"), B("claude", "Claude", "https://claude.ai"), B("whatsapp", "WhatsApp", "https://web.whatsapp.com"), B("youtube", "YouTube", "https://www.youtube.com"), B("ytmusic", "YouTube Music", "https://music.youtube.com"), B("spotify", "Spotify", "https://open.spotify.com") };
    Accesos accesos = new Accesos(); bool dialogo;
    void LeerAccesos() {
        BuscarInstaladas(); string f = Path.Combine(datos, "accesos.json"); accesos = null;
        try { if (File.Exists(f)) accesos = js.Deserialize<Accesos>(File.ReadAllText(f)); } catch (Exception x) { Registrar(x); }
        if (accesos == null) { accesos = new Accesos(); accesos.activos.Add("calc"); accesos.activos.Add("captura"); }
        AvisarAccesos();
    }
    void GuardarAccesos() { Escribir("accesos.json", Encoding.UTF8.GetBytes(js.Serialize(accesos))); AvisarAccesos(); }
    void AvisarAccesos() {
        List<Acc> t = new List<Acc>(Base); t.AddRange(accesos.propios); accesos.activos.RemoveAll(i => !t.Exists(a => a.id == i));
        Mandar(new { op = "accesos", lista = t.ConvertAll(a => (object)new { id = a.id, nombre = a.nombre, icono = a.icono, dibujo = a.dibujo, app = HayApp(a.id), propio = a.propio, activo = accesos.activos.IndexOf(a.id) }) });
    }
    void AbrirAcceso(string i) {
        Acc a = Array.Find(Base, x => x.id == i) ?? accesos.propios.Find(x => x.id == i); if (a == null || a.destino == "") return;
        if (i == "captura") { porBorde = false; Entera(); if (Oculta) { arriba = false; Visible = false; } else Nivel(false); }
        try { string lk; if (Instaladas.TryGetValue(i, out lk) && File.Exists(lk)) Abrir(lk); else Abrir(!Instaladas.ContainsKey(i) && HayApp(i) ? Apps[i] + (i == "spotify" ? ":" : "://") : a.destino); } catch (System.ComponentModel.Win32Exception x) { if (x.NativeErrorCode != 1223) { Registrar(x); MessageBox.Show(this, Idi.T("No pude abrir ") + Idi.T(a.nombre) + Idi.T(".\nPuede que se haya movido o desinstalado."), "Solapita"); } }
    }
    void AgregarWeb(string n, string u, string dib) {
        Uri r; if (u != "" && !u.Contains("://")) u = "https://" + u;
        if (!Uri.TryCreate(u, UriKind.Absolute, out r) || (r.Scheme != "https" && r.Scheme != "http") || r.Host == "") { Mandar(new { op = "accerror", texto = Idi.T("Esa dirección no parece válida. Ejemplo: wikipedia.org") }); return; }
        Sumar(n == "" ? r.Host.Replace("www.", "") : n, r.AbsoluteUri, "", dib); Mandar(new { op = "accok" });
    }
    void Sumar(string n, string d, string ic, string dib) { Acc a = new Acc { id = Guid.NewGuid().ToString("N"), nombre = n.Length > 40 ? n.Substring(0, 40) : n, destino = d, icono = ic, dibujo = dib, propio = true }; accesos.propios.Add(a); accesos.activos.Add(a.id); GuardarAccesos(); }
    void AgregarPrograma() {
        if (dialogo) return; dialogo = true;
        try {
            using (OpenFileDialog o = new OpenFileDialog { Title = Idi.T("Elegí un programa o acceso directo"), Filter = Idi.T("Programas y accesos directos|*.exe;*.lnk;*.url"), DereferenceLinks = false, InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms) }) {
                if (o.ShowDialog(this) != DialogResult.OK) return;
                string ic = "";
                try { using (Icon i = Icon.ExtractAssociatedIcon(o.FileName)) using (Bitmap b = i.ToBitmap()) using (MemoryStream s = new MemoryStream()) { b.Save(s, System.Drawing.Imaging.ImageFormat.Png); ic = "data:image/png;base64," + Convert.ToBase64String(s.ToArray()); } } catch (Exception x) { Registrar(x); }
                Sumar(Path.GetFileNameWithoutExtension(o.FileName), o.FileName, ic, "");
            }
        } finally { dialogo = false; }
    }

    // calendarios: las direcciones se guardan cifradas para este usuario de Windows
    Cal Nuevo(string n) {
        string c = Array.Find(Colores, x => !cals.Exists(y => y.color == x)) ?? Colores[cals.Count % Colores.Length];
        Cal r = new Cal { id = ++ultimo, nombre = n, color = c }; cals.Add(r); return r;
    }
    void LeerCals() {
        string f = Path.Combine(datos, "calendarios.dat"); string t = "";
        try { if (File.Exists(f)) t = Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(f), null, DataProtectionScope.CurrentUser)); } catch (Exception x) { Registrar(x); }
        if (t.StartsWith("[")) {
            foreach (Dictionary<string, string> d in js.Deserialize<List<Dictionary<string, string>>>(t)) { Cal c = Nuevo(d["nombre"]); c.color = d["color"]; c.url = d["url"]; }
        } else {
            // primera vez, o archivo de la versión anterior (nombre: dirección)
            Dictionary<string, string> d = t == "" ? new Dictionary<string, string>() : js.Deserialize<Dictionary<string, string>>(t);
            foreach (KeyValuePair<string, string> v in d) Nuevo(v.Key).url = v.Value;
        }
        foreach (Cal c in cals) if (c.url != "") c.estado = "leyendo";
    }
    void EscribirCals() {
        List<object> l = new List<object>(); foreach (Cal c in cals) l.Add(new { nombre = c.nombre, color = c.color, url = c.url });
        Escribir("calendarios.dat", ProtectedData.Protect(Encoding.UTF8.GetBytes(js.Serialize(l)), null, DataProtectionScope.CurrentUser));
        try { File.Delete(Path.Combine(datos, "calendarios.dat.ant")); } catch (IOException x) { Registrar(x); } // sin copia: al borrar un calendario no tiene que quedar su dirección
        Mandar(new { op = "error", texto = "" }); Mandar(new { op = "guardado" }); AvisarCals();
    }
    void GuardarCal(int id, string nombre, string u) {
        Uri r;
        if (nombre == "") { Mandar(new { op = "error", texto = Idi.T("Ponele un nombre al calendario.") }); return; }
        if (u != "" && !(Uri.TryCreate(u, UriKind.Absolute, out r) && r.Scheme == "https" && r.Host == "calendar.google.com" && r.AbsolutePath.StartsWith("/calendar/ical/"))) {
            Mandar(new { op = "error", texto = Idi.T("Esa no es una dirección iCal de Google. Empieza con https://calendar.google.com/calendar/ical/") }); return; }
        Cal c = id == 0 ? Nuevo(nombre) : cals.Find(x => x.id == id); if (c == null) return;
        c.nombre = nombre.Length > 40 ? nombre.Substring(0, 40) : nombre;
        if (u != "") { c.url = u; c.texto = null; c.estado = "leyendo"; proxima = DateTime.Now; }
        EscribirCals();
    }
    void BorrarCal(int id) { cals.RemoveAll(c => c.id == id); EscribirCals(); MandarAgenda(); }
    void AvisarCals() {
        List<object> l = new List<object>(); foreach (Cal c in cals) l.Add(new { id = c.id, nombre = c.nombre, color = c.color, estado = c.estado, tiene = c.url != "" });
        Mandar(new { op = "cals", lista = l });
    }
    DateTime apuro;
    async void Agenda() {
        // después de crear un evento se mira cada minuto, durante cinco
        proxima = DateTime.Now.AddMinutes(DateTime.Now < apuro ? 1 : 3); bool falla = false;
        await Task.WhenAll(cals.FindAll(c => c.url != "").ConvertAll(async c => {
            string u = c.url, antes = c.estado;
            try {
                string t = await http.GetStringAsync(u); if (c.url != u) return;
                if (!t.StartsWith("BEGIN:VCALENDAR")) throw new Exception("respuesta inesperada");
                c.texto = t; c.estado = "conectado";
            } catch (Exception x) { if (c.url != u) return; falla = true; c.estado = c.texto == null ? "no se pudo leer" : "sin actualizar"; Registrar(new Exception("Calendario " + c.nombre + ": " + x.GetType().Name)); }
        }));
        if (falla) proxima = DateTime.Now.AddMinutes(1);
        AvisarCals(); MandarAgenda();
    }
    void MandarAgenda() {
        List<object> l = new List<object>(); foreach (Cal c in cals) if (c.texto != null) l.Add(new { color = c.color, texto = c.texto });
        Mandar(new { op = "ics", datos = l, hora = Idi.Hora(DateTime.Now) });
    }

    // posición: detrás de las ventanas, visible en el escritorio, al frente por atajo o borde
    void Pulso() {
        DateTime a = DateTime.Now;
        if (fin > 0 && DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() >= fin) { fin = 0; Terminar(); }
        if (a >= proxima && lista && !Jugando) Agenda();
        if (configurando || solapas != null) SolapasAlDia();
        PulsoInferior(); PulsoLuz(); if (dialogo) return; RevisarLugar();
        if (tira != null) Tirador(); PulsoBateria(); PulsoResguardo();
        if (general["juego"]) { MirarJuegos(); if (teclado != null && DateTime.UtcNow - ultimaTecla > TimeSpan.FromSeconds(60)) Soltar(); if (!chat && a >= proximoVistazo) { proximoVistazo = a.AddSeconds(2); Partida j = JuegoActivo(); if (j != null) actual = j; } }
        if (general["juego"] || botonIA != null) BotonIA(); if (general["juego"] || teclasMacro.Count > 0) PulsoMacros(); if (avisosIA.Count > 0) PulsoAvisos();
        // mientras se juega no se consulta nada: ni red, ni calendario, ni música
        bool quieta = Jugando; int ritmo = quieta && !chat ? 500 : 150;
        if (chat) Encima();
        RepasarFijas(); SeguirJuegos(); RevisarMesa(); if (reloj.Interval != ritmo) reloj.Interval = ritmo;
        if (lista && (general["red"] || general["corte"]) && !quieta) Red();
        if (lista && Visible && !quieta) { if (general["clima"] && ciudad != null && !mirandoClima && DateTime.UtcNow >= proximoClima) Clima(); if (DateTime.UtcNow >= proximoBoton) BotonClima(); if ((general["ram"] || general["cpu"]) && DateTime.UtcNow >= proximaRam) Ram(); } else if (inf != null && Barras.Exists(b => b.Visible) && !quieta && (general["ram"] || general["cpu"]) && DateTime.UtcNow >= proximaRam) Ram();
        if (porAvisar && lista && !quieta) CartelVersion();
        if (lista && !quieta && DateTime.UtcNow >= proximaVersion && (!callada || Programa.VersionDePrueba != "")) BuscarVersion();
        if (lista && Visible && !quieta && general["musica"] && !mirando && DateTime.UtcNow >= proximaMusica) Musica();
        HoraSegunBarra();
        // fijada: encima de las ventanas comunes. Con una maximizada o a pantalla completa se corre, y vuelve con el mouse en el borde
        if (fijada) { bool q = !Ocupada() || chat || sostenida; if (arriba != q && !(porBorde && arriba)) Nivel(q); if (q) { porBorde = false; return; } }
        Point p = Programa.MouseDePrueba ?? Cursor.Position; Rectangle s = Screen.PrimaryScreen.Bounds;
        if (DateTime.UtcNow >= volvioAlEscritorio) { volvioAlEscritorio = DateTime.MaxValue; Acomodar(); }
        if (porCopia) { bool toque = Tocaron(); if (PantallaCompleta() || toque && DateTime.UtcNow > copiaDesde.AddMilliseconds(300) && !Bounds.Contains(p) && !EnSolapas(p)) { porCopia = false; Acomodar(); } return; }
        if (!arriba || !Visible) {
            // solo la última columna de esta pantalla: con otro monitor a la derecha, estar allá no es tocar el borde
            bool b = p.X == (Izq ? s.Left : s.Right - 1) && EnAltura(p, s) && MouseButtons == MouseButtons.None;
            // sobre la solapita manda el clic, no la espera
            if (b && tira != null && tira.Visible && tira.Bounds.Contains(p)) b = false;
            if (!b) enBorde = DateTime.MaxValue; else if (enBorde == DateTime.MaxValue) enBorde = a;
            else if (a - enBorde > TimeSpan.FromMilliseconds(Sola ? 120 : 400)) { enBorde = DateTime.MaxValue; if (!PantallaCompleta() && !Tapada()) Traer(false); }
        } else if (porBorde && GetForegroundWindow() != Handle) {
            Rectangle z = (Izq ? Rectangle.FromLTRB(s.Left, s.Top, Right - Programa.Corrida + 10, s.Bottom) : Rectangle.FromLTRB(Left - Programa.Corrida - 10, s.Top, s.Right, s.Bottom));
            if (z.Contains(p) || EnSolapas(p)) afuera = DateTime.MaxValue; else if (afuera == DateTime.MaxValue) afuera = a;
            else if (a - afuera > TimeSpan.FromMilliseconds(500)) { porBorde = false; Acomodar(); }
        }
    }
    // en las puntas del borde están la X de las ventanas maximizadas y el botón de mostrar el escritorio: ahí no se asoma
    bool EnAltura(Point p, Rectangle s) { if (Compacta) return false; if (!Sola || !general["borde"]) return p.Y > s.Top + s.Height / 4 && p.Y < s.Bottom - s.Height / 4; float e = Escala(); return p.Y > s.Top + 48 * e && p.Y < s.Bottom - 50 * e; }
    void Ajustar(bool fija, bool esconde) {
        fijada = fija; escondida = esconde; porBorde = false; enBorde = DateTime.MaxValue;
        Escribir("ajustes.txt", Encoding.UTF8.GetBytes(fijada ? "fijada" : escondida ? "escondida" : "escritorio"));
        enEscritorio.Checked = !escondida; AvisarAjustes(); HoraWindows();
        if (escondida) Guarda(); else { if (tira != null) tira.Visible = false; Acomodar(); }
    }
    void AvisarAjustes() { Mandar(new { op = "ajustes", fijada = fijada, escondida = escondida }); }
    void Acomodar() {
        IntPtr f = Programa.FrenteDePrueba ?? GetForegroundWindow();
        if (chat) { if (teclado != null && f != actual.ventana) Soltar(); if (!Visible) Visible = true; Nivel(true); return; } // el panel del juego queda hasta que se cierra
        if (Oculta && f != Handle) { Guarda(); return; }
        Asoma();
        Nivel(fijada ? !Ocupada() || f == Handle : f == Handle || solapas != null && f == solapas.Handle || EsEscritorio(f));
    }
    void Terminar() {
        if (general["temporizador"] && !PantallaCompleta() && HoraArriba) { if (!MiraW || parteW != "hora") AbrirParte("hora", BarraDe("hora"), false); }
        else if (general["temporizador"] && !PantallaCompleta()) {
            // queda al frente hasta que se toque la barra o se cambie de ventana
            Asoma();
            porBorde = false; Nivel(true); Mandar(new { op = "fin" });
        }
        if (callada) return;
        try { string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Media\Windows Notify Calendar.wav"); if (File.Exists(f)) { System.Media.SoundPlayer q = new System.Media.SoundPlayer(f); q.Play(); } } catch { }
        bandeja.ShowBalloonTip(10000, Idi.T("Terminó el temporizador"), Idi.T("Son las ") + Idi.Hora(DateTime.Now) + ".", ToolTipIcon.None);
    }
    // al copiar algo, si la persona lo eligió: aparece sin tomar el teclado y se va al tocar afuera o cambiar de ventana
    bool porCopia; DateTime copiaDesde; bool EnSolapas(Point p) { return solapas != null && solapas.Visible && solapas.Lugar.Contains(p); }
    static bool Tocaron() { return ((GetAsyncKeyState(1) | GetAsyncKeyState(2)) & 0x8001) != 0; }
    void MostrarCopia() {
        if (!general["alcopiar"] || fijada || chat || dialogo || actual.pid != 0 && !IsIconic(actual.ventana) || PantallaCompleta() || Tapada()) return;
        Tocaron(); porCopia = true; copiaDesde = DateTime.UtcNow; porBorde = false; Asoma(); Nivel(true);
    }
    bool sostenida;
    void Traer(bool foco) {
        porCopia = false;
        IntPtr f = GetForegroundWindow();
        // sobre un juego se muestra sin sacarle el teclado, y se va con el mismo atajo
        if (foco && PantallaCompleta()) {
            if (sostenida) { sostenida = false; Acomodar(); return; }
            sostenida = true; porBorde = false; if (chat) { chat = false; Soltar(); NoActivar(false); Mandar(new { op = "jcerrar" }); Ubicar(); Aclarar(); }
            Asoma(); Nivel(true); return;
        }
        if (foco && f == Handle) { porBorde = false; if (Oculta) Guarda(); else Nivel(fijada); if (anterior != IntPtr.Zero) SetForegroundWindow(anterior); return; }
        Asoma();
        afuera = DateTime.MaxValue; porBorde = !foco; Nivel(true);
        if (foco) { anterior = f; SetForegroundWindow(Handle); web.Focus(); Mandar(new { op = "foco" }); }
    }
    void AlCambiar(IntPtr h, uint ev, IntPtr w, int o, int c, uint t, uint ms) {
        if (!Mia(w)) ultimaAdelante = w; Enseguida();
        if (!Visible || bajando || dialogo) return;
        if (solapas != null && w == solapas.Handle || inf != null && Barras.Exists(b => b.Handle == w)) return;
        if (w == Handle) { porCopia = false; Nivel(true); if (chat && JuegoAqui) Devolver(); return; }
        if (chat) { porBorde = false; Acomodar(); return; }
        string k = Clase(w); if (k == "Shell_TrayWnd" || k == "XamlExplorerHostIslandWindow") return;
        // el recortador no cuenta como cambio de ventana, y al cerrarse Windows pasa un instante por el escritorio: sin esto la barra saltaba adelante y volvía atrás
        if (EsRecortador(w)) { recortando = true; return; }
        bool salio = recortando; recortando = false;
        if (porCopia) { if (salio) copiaDesde = DateTime.UtcNow; if (DateTime.UtcNow < copiaDesde.AddMilliseconds(1500)) return; porCopia = false; }
        else if (EsEscritorio(w) && !arriba && (salio || DateTime.UtcNow < copiaDesde.AddMilliseconds(1500))) { volvioAlEscritorio = DateTime.UtcNow.AddMilliseconds(500); return; }
        volvioAlEscritorio = DateTime.MaxValue; porBorde = false; sostenida = false; Acomodar();
    }
    bool recortando; DateTime volvioAlEscritorio = DateTime.MaxValue;
    bool ubicada; IntPtr detras = new IntPtr(1);
    void Nivel(bool sube) {
        arriba = sube; const uint q = 0x213; // sin mover a la ventana dueña, que comparten la barra, las solapas y los avisos: si no, una arrastra a las otras
        if (sube) {
            SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, q);
            if ((GetWindowLong(Handle, -20) & 8) == 0) { arriba = false; NivelSolapas(false); return; } // Windows no deja pasar adelante de un programa de administrador: se reintenta, y las solapas no quedan sueltas
        }
        else {
            // no va al fondo de todo sino justo detrás de la ventana que se tocó: así no la tapa otra que nadie tocó. Si ya estaba atrás, no se mueve
            bool encima = (GetWindowLong(Handle, -20) & 8) != 0; if (!encima && ubicada) return;
            IntPtr f = Programa.FrenteDePrueba ?? GetForegroundWindow(), tras = encima && f != IntPtr.Zero && !Mia(f) && !EsEscritorio(f) && (GetWindowLong(f, -20) & 8) == 0 ? f : new IntPtr(1);
            bajando = true; SetWindowPos(Handle, new IntPtr(-2), 0, 0, 0, 0, q); SetWindowPos(Handle, tras, 0, 0, 0, 0, q); bajando = false; ubicada = true; detras = tras;
        }
        NivelSolapas(sube); Cartel.Subir();
    }
    static string Clase(IntPtr h) { StringBuilder b = new StringBuilder(80); GetClassName(h, b, 80); return b.ToString(); }
    static bool EsEscritorio(IntPtr h) { string k = Clase(h); return k == "Progman" || k == "WorkerW"; }
    // los recortadores de pantalla y los paneles de Windows ocupan todo, pero no son un juego ni un video
    static readonly HashSet<string> DePaso = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SnippingTool", "ScreenClippingHost", "ScreenSketch", "ShareX", "Lightshot", "Greenshot", "Flameshot", "StartMenuExperienceHost", "SearchHost", "ShellExperienceHost", "ShellHost", "TextInputHost" };
    static readonly HashSet<string> Recortadores = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SnippingTool", "ScreenClippingHost", "ScreenSketch", "ShareX", "Lightshot", "Greenshot", "Flameshot" };
    static readonly Dictionary<IntPtr, KeyValuePair<uint, string>> programaDe = new Dictionary<IntPtr, KeyValuePair<uint, string>>();
    // el nombre del programa de una ventana. Se recuerda mientras la ventana siga siendo del mismo proceso
    static string ProgramaDe(IntPtr h) {
        uint p; GetWindowThreadProcessId(h, out p); KeyValuePair<uint, string> v; if (programaDe.TryGetValue(h, out v) && v.Key == p) return v.Value; string n = ""; IntPtr q = OpenProcess(0x1000, false, p); if (q != IntPtr.Zero) { StringBuilder b = new StringBuilder(1024); int t = 1024; if (QueryFullProcessImageName(q, 0, b, ref t)) n = Path.GetFileNameWithoutExtension(b.ToString()); CloseHandle(q); }
        if (programaDe.Count > 300) programaDe.Clear(); programaDe[h] = new KeyValuePair<uint, string>(p, n); return n;
    }
    static bool EsRecortador(IntPtr h) { return Recortadores.Contains(ProgramaDe(h)); }
    static bool EsDePaso(IntPtr h) { return DePaso.Contains(ProgramaDe(h)); }
    // un juego o un video que ocupa toda la pantalla principal, aunque se esté usando otro monitor
    DateTime miradaTapada; bool tapada;
    bool Tapada() {
        if (Screen.AllScreens.Length < 2) return false; if (DateTime.UtcNow < miradaTapada) return tapada; miradaTapada = DateTime.UtcNow.AddMilliseconds(700); Rectangle s = Screen.PrimaryScreen.Bounds; tapada = false;
        IntPtr h = GetAncestor(WindowFromPoint(new Point(s.Left + s.Width / 2, s.Top + s.Height / 2)), 2); if (h == IntPtr.Zero || Mia(h) || EsEscritorio(h) || IsZoomed(h) || EsDePaso(h)) return false;
        Rect r; return tapada = GetWindowRect(h, out r) && r.l <= s.Left && r.t <= s.Top && r.r >= s.Right && r.b >= s.Bottom;
    }
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
    bool PantallaCompleta() {
        if (Programa.AdelanteDePrueba) return Vive(Programa.JuegoDePrueba);
        IntPtr h = Programa.FrenteDePrueba ?? GetForegroundWindow(); if (h == Handle || EsEscritorio(h) || IsZoomed(h) || EsDePaso(h)) return false;
        Rect r; Rectangle s = Screen.PrimaryScreen.Bounds; return GetWindowRect(h, out r) && r.l <= s.Left && r.t <= s.Top && r.r >= s.Right && r.b >= s.Bottom;
    }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x21 && chat && actual.pid != 0 && !IsIconic(actual.ventana)) { m.Result = new IntPtr(3); return; } // el clic en el panel no activa la ventana
        if (m.Msg == (int)CascaraW && CascaraW != 0) { int q = (int)m.WParam & 0x7fff; if (q == 1 || q == 2 || q == 4 || q == 5) Enseguida(); } if (m.Msg == 0x31D) Copiaron(); if (m.Msg == LlegaConfig && LlegaConfig != 0 && !callada) BeginInvoke((Action)LlegoConfig);
        if (m.Msg == 0x312) { if ((int)m.WParam > DesdeMacros) TeclaMacro((int)m.WParam - DesdeMacros); else if ((int)m.WParam > DesdeFijas) AlternarFija(((int)m.WParam - DesdeFijas) % 10); else if ((int)m.WParam == 7) TocoTecla("inicio"); else if ((int)m.WParam == 8) TocoTecla("buscar"); else if ((int)m.WParam >= 5) Recortar(); else if ((int)m.WParam == 2 || (int)m.WParam == 3) AbrirJuego(); else Traer(true); } base.WndProc(ref m); }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, string l, uint f, uint t, out IntPtr r);
    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int AssocQueryString(uint f, int s, string a, string e, StringBuilder o, ref uint n);
    delegate void WinEvento(IntPtr h, uint ev, IntPtr w, int o, int c, uint t, uint ms);
    struct Rect { public int l, t, r, b; }
    struct Margenes { public int a, b, c, d; }
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr m, WinEvento f, uint p, uint t, uint fl);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder b, int n);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint m, uint k);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr h, ref Margenes m);
}
