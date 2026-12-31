// Avisos propios (reuniones y checks con fecha), memoria en uso y versión nueva
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

// cartel chico abajo a la derecha: no toma el teclado, así no molesta a un juego
class Cartel : Form {
    static readonly List<Cartel> abiertos = new List<Cartel>();
    readonly System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
    public Cartel(string titulo, string detalle, string boton, int segundos, Action alTocar) {
        bool os = Solapita.Oscuro(); float e; using (Graphics g = CreateGraphics()) e = g.DpiX / 96f;
        Color f = os ? Color.FromArgb(36, 44, 50) : Color.White, tx = os ? Color.FromArgb(233, 237, 239) : Color.FromArgb(26, 34, 40), s = os ? Color.FromArgb(152, 164, 172) : Color.FromArgb(88, 102, 112), v = os ? Color.FromArgb(102, 194, 187) : Color.FromArgb(15, 116, 109);
        Text = "Solapita, aviso"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; BackColor = f; AutoScaleMode = AutoScaleMode.None; Size = new Size((int)(350 * e), (int)(78 * e));
        int an = boton == "" ? 0 : (int)(76 * e), ce = (int)(30 * e);
        Controls.Add(new Label { Text = titulo, AutoEllipsis = true, UseMnemonic = false, ForeColor = tx, Font = new Font("Segoe UI Semibold", 10.5f), Bounds = new Rectangle((int)(16 * e), (int)(15 * e), Width - an - ce - (int)(28 * e), (int)(24 * e)) });
        Controls.Add(new Label { Text = detalle, AutoEllipsis = true, UseMnemonic = false, ForeColor = s, Font = new Font("Segoe UI", 9.5f), Bounds = new Rectangle((int)(16 * e), (int)(41 * e), Width - an - ce - (int)(28 * e), (int)(22 * e)) });
        if (boton != "") Controls.Add(Boton(boton, v, os ? Color.FromArgb(16, 32, 31) : Color.White, new Rectangle(Width - an - ce - (int)(6 * e), (int)(23 * e), an, (int)(32 * e)), 9.5f, delegate { if (alTocar != null) alTocar(); Close(); }));
        Controls.Add(Boton("×", f, s, new Rectangle(Width - ce, (int)(4 * e), ce - (int)(4 * e), (int)(26 * e)), 12f, delegate { Close(); }));
        Panel r = new Panel { BackColor = v, Bounds = new Rectangle(0, 0, (int)(4 * e), Height) }; Controls.Add(r);
        t.Interval = segundos * 1000; t.Tick += delegate { Close(); }; t.Start();
        abiertos.Add(this); FormClosed += delegate { t.Dispose(); abiertos.Remove(this); Apilar(); }; Apilar();
    }
    static Button Boton(string t, Color f, Color c, Rectangle r, float n, EventHandler h) { Button b = new Button { Text = t, UseMnemonic = false, FlatStyle = FlatStyle.Flat, BackColor = f, ForeColor = c, Bounds = r, Font = new Font("Segoe UI", n), TabStop = false, Cursor = Cursors.Hand, AccessibleName = t == "×" ? "Cerrar" : t }; b.FlatAppearance.BorderSize = 0; b.Click += h; return b; }
    static void Apilar() { Rectangle a = Screen.PrimaryScreen.WorkingArea; int y = a.Bottom - 16; for (int i = abiertos.Count - 1; i >= 0; i--) { Cartel c = abiertos[i]; y -= c.Height; c.Location = new Point(a.Right - c.Width - 16 + Programa.Corrida, y); y -= 10; } }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08000088; return c; } }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); int r = 2; DwmSetWindowAttribute(Handle, 33, ref r, 4); }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
}

partial class Solapita {
    void Avisar(Dictionary<string, object> m) {
        string v = T(m, "v"), d = T(m, "m"); Uri u; bool video = Uri.TryCreate(v, UriKind.Absolute, out u) && u.Scheme == "https" && Video.IsMatch(u.Host);
        Action a = video ? (Action)delegate { Abrir(u.AbsoluteUri); } : d != "" ? (Action)delegate { Abrir("https://www.google.com/maps/search/?api=1&query=" + Uri.EscapeDataString(d)); } : null;
        new Cartel(T(m, "t"), T(m, "d"), video ? "Entrar" : d != "" ? "Mapa" : "", PantallaCompleta() ? 25 : T(m, "tipo") == "check" ? 600 : 330, a).Show(); Sonar();
    }
    void Sonar() { if (callada) return; try { string f = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Media\Windows Notify Calendar.wav"); if (System.IO.File.Exists(f)) new System.Media.SoundPlayer(f).Play(); } catch (Exception x) { Registrar(x); } }

    [StructLayout(LayoutKind.Sequential)] struct Mem { public uint largo, uso; public ulong total, libre, a, b, c, d, e; }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Mem m);
    DateTime proximaRam;
    void Ram() { proximaRam = DateTime.UtcNow.AddSeconds(3); Mem m = new Mem(); m.largo = (uint)Marshal.SizeOf(typeof(Mem)); if (GlobalMemoryStatusEx(ref m)) Mandar(new { op = "ram", usada = (m.total - m.libre) / 1073741824.0, total = m.total / 1073741824.0, uso = m.uso }); }

    public static readonly Version Version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
    DateTime proximaVersion = DateTime.UtcNow.AddMinutes(1); string versionNueva = "";
    void AvisarVersion(string nueva) { if (nueva != "") versionNueva = nueva; else nueva = versionNueva; Mandar(new { op = "version", esta = Version.ToString(2), nueva = nueva }); }
    string bajada = "", huella = ""; bool porAvisar, bajando2;
    // el cartel sale una vez por versión, y nunca encima de un juego
    void CartelVersion() {
        if (!porAvisar || PantallaCompleta()) return; porAvisar = false; string f = System.IO.Path.Combine(datos, "avisada.txt"); try { if (System.IO.File.Exists(f) && System.IO.File.ReadAllText(f).Trim() == versionNueva) return; Escribir("avisada.txt", System.Text.Encoding.UTF8.GetBytes(versionNueva)); } catch (System.IO.IOException) { }
        new Cartel("Solapita " + versionNueva + " está lista", "Se actualiza sola en unos segundos", "Actualizar", 60, Actualizar).Show();
    }
    // baja el instalador del repositorio, comprueba que sea el publicado y lo abre. Solo cuando la persona lo pide
    async void Actualizar() {
        const string sitio = "https://github.com/MR-Axel/solapita/releases/"; if (bajando2) return; if (huella == "" || !bajada.StartsWith(sitio + "download/")) { Abrir(sitio + "latest"); return; }
        bajando2 = true; Mandar(new { op = "actualiza", t = "Bajando la " + versionNueva + "…" });
        try {
            byte[] b = await http.GetByteArrayAsync(bajada); string h; using (System.Security.Cryptography.SHA256 s = System.Security.Cryptography.SHA256.Create()) h = BitConverter.ToString(s.ComputeHash(b)).Replace("-", ""); if (!string.Equals(h, huella, StringComparison.OrdinalIgnoreCase)) throw new Exception("La descarga no coincide con la publicada.");
            string f = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "InstalarSolapita-" + Guid.NewGuid().ToString("N") + ".exe"); System.IO.File.WriteAllBytes(f, b); if (callada) { Mandar(new { op = "actualiza", t = "Prueba: lista para instalar" }); System.IO.File.Delete(f); return; }
            foreach (Partida j in partidas.Values) if (j.pid != 0) GuardarMesa(j.clave); System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(f, "/S") { UseShellExecute = false });
        } catch (Exception x) { Registrar(x); Mandar(new { op = "actualiza", t = "No se pudo actualizar. Abrí la página de descarga." }); Abrir(sitio + "latest"); } finally { bajando2 = false; }
    }
    async void BuscarVersion() {
        proximaVersion = DateTime.UtcNow.AddHours(1);
        try {
            using (HttpRequestMessage q = new HttpRequestMessage(HttpMethod.Get, Programa.VersionDePrueba != "" ? Programa.VersionDePrueba : "https://api.github.com/repos/MR-Axel/solapita/releases/latest")) {
                q.Headers.TryAddWithoutValidation("User-Agent", "Solapita"); using (HttpResponseMessage r = await http.SendAsync(q)) {
                    if (!r.IsSuccessStatusCode) return; proximaVersion = DateTime.UtcNow.AddHours(12); Version v; Dictionary<string, object> d = js.Deserialize<Dictionary<string, object>>(await r.Content.ReadAsStringAsync());
                    if (!System.Version.TryParse(T(d, "tag_name").TrimStart('v'), out v) || v <= new Version(Version.Major, Version.Minor)) return;
                    object l; bajada = huella = ""; if (d.TryGetValue("assets", out l) && l is System.Collections.IEnumerable) foreach (object o in (System.Collections.IEnumerable)l) { Dictionary<string, object> a = o as Dictionary<string, object>; if (a != null && T(a, "name") == "InstalarSolapita.exe" && T(a, "digest").StartsWith("sha256:")) { bajada = T(a, "browser_download_url"); huella = T(a, "digest").Substring(7); } }
                    AvisarVersion(v.ToString()); porAvisar = true;
                }
            }
        } catch (Exception x) { if (!(x is HttpRequestException || x is TaskCanceledException)) Registrar(x); }
    }
}
