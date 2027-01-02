// Con la barra superior, la hora se toca y abre esto: reloj, cronómetro, temporizador, clima y calendario. Es la misma página del panel lateral, mostrando solo esa parte
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

partial class Solapita {
    CoreWebView2Environment motor; readonly Dictionary<string, string> dicho = new Dictionary<string, string>(); PanelHora horaW; DateTime cerroHora;
    static readonly Regex Dicho = new Regex("^\\{\"op\":\"(clima|ciudad|ics|gen|reloj|ram|usos|luz|red|bateria)\"", RegexOptions.CultureInvariant);
    // lo último que se le contó a la página, para que la otra arranque igual
    void Anotar(string j) { System.Text.RegularExpressions.Match m = Dicho.Match(j); if (!m.Success) return; dicho[m.Groups[1].Value] = j; if (horaW != null) horaW.Decir(j); }
    bool HoraArriba { get { return inf != null && (tope != null || Compacta || EsBarra(Elegido("hora"))) && DondeVa("hora") == "barra"; } }
    // el calendario sale siempre al tocar la hora; en el panel además queda fijo, salvo que se apague o que el panel sea un ícono
    bool AgendaArriba { get { string v = dondes.ContainsKey("agenda") ? dondes["agenda"] : "auto"; return v == "no" || Compacta && HoraArriba && v != "costado"; } }
    bool Crono { get { return dondes.ContainsKey("crono") && dondes["crono"] == "costado"; } }
    int climaT = int.MinValue, climaCod; bool climaDia = true;
    string ClimaBarra { get { return climaT == int.MinValue || !general["clima"] ? "" : (Idi.Cultura == "en-US" ? (int)Math.Round(climaT * 9 / 5.0 + 32) : climaT) + "°"; } }
    // parte: hora, ram, cpu, luz o red. Cada una se despliega pegada a lo que se tocó en la barra
    string parteW = ""; Inferior barraW; bool MiraW { get { return horaW != null && horaW.Visible; } }
    void AbrirParte(string parte, Inferior b, bool foco) {
        if (b == null || motor == null) return; if (MiraW && parteW == parte) { horaW.Hide(); return; } if (parteW == parte && DateTime.UtcNow - cerroHora < TimeSpan.FromMilliseconds(300)) return; parteW = parte; barraW = b;
        if (horaW == null) { horaW = new PanelHora(motor, (w, h) => barraW.Panel(parteW, w, h), callada, MensajeHora, Registrar); horaW.Cerro = delegate { cerroHora = DateTime.UtcNow; if (barraW != null) barraW.Suelta(); }; horaW.Abrio = delegate { if (barraW != null) barraW.Encima(); }; horaW.FormClosed += delegate { horaW = null; }; }
        if (parte == "ram" || parte == "cpu") proximaRam = DateTime.MinValue; horaW.Abrir(anchoBarra, foco, parte);
    }
    void MensajeHora(Dictionary<string, object> m) {
        switch (T(m, "op")) {
            case "listo": { string r = Path.Combine(datos, "reloj.json"); horaW.Decir(js.Serialize(new { op = "reloj", texto = File.Exists(r) ? File.ReadAllText(r) : "{}" })); foreach (string k in new[] { "gen", "ciudad", "clima", "ics", "bateria", "ram", "luz", "red" }) if (dicho.ContainsKey(k)) horaW.Decir(dicho[k]); horaW.Decir("{\"op\":\"abre\",\"parte\":\"" + parteW + "\"}"); break; }
            case "usos": Usos(); break; case "luz": TocoLuz(m); break; case "red": if (T(m, "m") != "medir") horaW.Hide(); Mensaje(m); break; case "acc": horaW.Hide(); Mensaje(m); break;
            case "timer": Mensaje(m); Mandar(new { op = "reloj", texto = T(m, "texto") }); break;
            case "aconfig": { int n; int.TryParse(T(m, "n"), out n); horaW.Hide(); Traer(true); Mandar(new { op = "config", n = n }); break; }
            case "reunion": case "mapa": case "evento": case "pronostico": horaW.Hide(); Mensaje(m); break;
        }
    }
    // lo que falta del temporizador, al lado de la hora
    string Falta() { long f = fin <= 0 ? 0 : (fin - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 999) / 1000; return f <= 0 ? "" : f >= 3600 ? f / 3600 + ":" + (f / 60 % 60).ToString("00") + ":" + (f % 60).ToString("00") : f / 60 + ":" + (f % 60).ToString("00"); }
}

class PanelHora : Form {
    readonly WebView2 web = new WebView2(); readonly CoreWebView2Environment motor; readonly Func<int, int, Rectangle> donde; readonly bool quieta; readonly Action<Dictionary<string, object>> llega; readonly Action<Exception> registra; readonly float e;
    readonly System.Windows.Forms.Timer suelta = new System.Windows.Forms.Timer { Interval = 180000 }; public Action Cerro, Abrio; bool lista, armando, foco = true; protected override bool ShowWithoutActivation { get { return !foco; } } int alto = 520, an = 332; const string Sitio = "https://solapita.example/";
    public PanelHora(CoreWebView2Environment motor, Func<int, int, Rectangle> donde, bool quieta, Action<Dictionary<string, object>> llega, Action<Exception> registra) {
        this.motor = motor; this.donde = donde; this.quieta = quieta; this.llega = llega; this.registra = registra; using (Graphics g = CreateGraphics()) e = g.DpiX / 96f; bool os = Solapita.Oscuro();
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Text = "Solapita, hora"; AutoScaleMode = AutoScaleMode.None; BackColor = os ? Color.FromArgb(27, 33, 38) : Color.FromArgb(238, 242, 245); web.DefaultBackgroundColor = BackColor; web.Dock = DockStyle.Fill; Controls.Add(web);
        if (!quieta) Deactivate += delegate { Hide(); }; suelta.Tick += delegate { Close(); }; // un rato sin usarlo y devuelve la memoria
        VisibleChanged += delegate { suelta.Stop(); if (!Visible) { suelta.Start(); if (Cerro != null) Cerro(); } }; FormClosed += delegate { suelta.Dispose(); web.Dispose(); };
    }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x80; c.ClassStyle |= 0x20000; return c; } }
    protected override void OnHandleCreated(EventArgs a) { base.OnHandleCreated(a); int r = 2; DwmSetWindowAttribute(Handle, 33, ref r, 4); }
    public void Decir(string j) { if (lista && web.CoreWebView2 != null) web.CoreWebView2.PostWebMessageAsJson(j); }
    public async void Abrir(int ancho, bool foco, string parte) {
        this.foco = foco;
        an = 332 * ancho / 100; if (lista) { armando = true; Decir("{\"op\":\"abre\",\"parte\":\"" + parte + "\"}"); return; } if (armando) return; armando = true;
        try {
            CreateControl(); IntPtr h = Handle; await web.EnsureCoreWebView2Async(motor); CoreWebView2 c = web.CoreWebView2; c.Settings.AreDefaultContextMenusEnabled = false; c.Settings.IsStatusBarEnabled = false; c.Settings.IsZoomControlEnabled = false; c.Settings.AreDevToolsEnabled = false; c.Settings.AreBrowserAcceleratorKeysEnabled = false;
            c.SetVirtualHostNameToFolderMapping("solapita.example", Path.Combine(Application.StartupPath, "web"), CoreWebView2HostResourceAccessKind.Deny); c.NavigationStarting += delegate(object s, CoreWebView2NavigationStartingEventArgs x) { if (!x.Uri.StartsWith(Sitio)) x.Cancel = true; }; c.NewWindowRequested += delegate(object s, CoreWebView2NewWindowRequestedEventArgs x) { x.Handled = true; };
            c.ProcessFailed += delegate { if (!IsDisposed) BeginInvoke((Action)Close); }; c.WebMessageReceived += delegate(object s, CoreWebView2WebMessageReceivedEventArgs x) { if (x.Source.StartsWith(Sitio)) try { Llego(new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Dictionary<string, object>>(x.WebMessageAsJson)); } catch (Exception k) { registra(k); } };
            await c.AddScriptToExecuteOnDocumentCreatedAsync(Idi.Guion()); c.Navigate(Sitio + "index.html#hora");
        } catch (Exception x) { registra(x); if (!IsDisposed) Close(); }
    }
    void Llego(Dictionary<string, object> m) {
        string op = Convert.ToString(m["op"]); if (op == "listo") lista = true;
        if (op == "calzar") { int v = Convert.ToInt32(m["v"]); if (v < 60 || v > 1200) return; alto = v; if (armando || Visible) Ajustar(); if (armando) { armando = false; Mostrarse(); } return; } if (op == "cerrar") { Hide(); return; } llega(m);
    }
    void Ajustar() { Bounds = donde((int)(an * e), (int)(alto * e)); }
    void Mostrarse() { Show(); if (Abrio != null) BeginInvoke(Abrio); if (!quieta && foco) { SetForegroundWindow(Handle); Activate(); web.Focus(); } }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
}
