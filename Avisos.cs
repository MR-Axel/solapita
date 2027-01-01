// Avisos propios (reuniones y checks con fecha) y versión nueva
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
    public Cartel(string titulo, string detalle, string boton, int segundos, Action alTocar, bool vuelve = false) {
        bool os = Solapita.Oscuro(); float e; using (Graphics g = CreateGraphics()) e = g.DpiX / 96f;
        Color f = os ? Color.FromArgb(47, 58, 66) : Color.White, tx = os ? Color.FromArgb(233, 237, 239) : Color.FromArgb(26, 34, 40), s = os ? Color.FromArgb(178, 189, 196) : Color.FromArgb(88, 102, 112), v = os ? Color.FromArgb(102, 194, 187) : Color.FromArgb(15, 116, 109); borde = v;
        Text = "Solapita, aviso"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; BackColor = f; AutoScaleMode = AutoScaleMode.None; Size = new Size((int)(350 * e), (int)(78 * e));
        int an = boton == "" ? 0 : (int)(76 * e), ce = (int)(30 * e);
        Controls.Add(new Label { Text = titulo, AutoEllipsis = true, UseMnemonic = false, ForeColor = tx, Font = new Font("Segoe UI Semibold", 10.5f), Bounds = new Rectangle((int)(21 * e), (int)(15 * e), Width - an - ce - (int)(33 * e), (int)(24 * e)) });
        Label det = new Label { Text = detalle, AutoEllipsis = true, UseMnemonic = false, ForeColor = s, Font = new Font("Segoe UI", 9.5f), Bounds = new Rectangle((int)(21 * e), (int)(41 * e), Width - an - ce - (int)(33 * e), (int)(22 * e)) }; Controls.Add(det);
        if (boton != "") Controls.Add(Boton(boton, v, os ? Color.FromArgb(16, 32, 31) : Color.White, new Rectangle(Width - an - ce - (int)(6 * e), (int)(23 * e), an, (int)(32 * e)), 9.5f, delegate { if (alTocar != null) alTocar(); Close(); }));
        Controls.Add(Boton("×", f, s, new Rectangle(Width - ce - (int)(2 * e), (int)(5 * e), ce - (int)(4 * e), (int)(24 * e)), 12f, delegate { Close(); }));
        Panel r = new Panel { BackColor = v, Bounds = new Rectangle((int)(9 * e), (int)(16 * e), (int)(4 * e), Height - (int)(32 * e)) }; Controls.Add(r); // la marca queda adentro: el borde rodea todo el cartel
        // a pantalla completa se muestra encima un rato y después se guarda: al salir del juego o del video vuelve, así no se pierde
        DateTime nacio = DateTime.Now; int visto = 0, libre = 0; string corto = System.Text.RegularExpressions.Regex.Replace(detalle, @"^((En|In|Em) \d+ min|Ahora|Now|Agora) · ", "");
        t.Interval = 500; t.Tick += delegate {
            bool j = Completa != null && Completa(); libre = j ? 0 : libre + 1;
            if (guardado) { if (libre < 2) return; int hace = (int)(DateTime.Now - nacio).TotalMinutes; guardado = false; det.Text = hace < 1 ? Idi.T("{0} · te avisé recién", corto) : hace < 60 ? Idi.T("{0} · te avisé hace {1} min", corto, hace) : Idi.T("{0} · te avisé a las {1}", corto, Idi.Hora(nacio)); visto = 0; Visible = true; Apilar(); Subir(); return; }
            if (++visto >= 2 * (j ? Math.Min(segundos, 25) : segundos)) { if (j && vuelve) { guardado = true; Visible = false; Apilar(); } else Close(); return; }
            if (Tapado()) Subir();
        }; t.Start();
        abiertos.Add(this); FormClosed += delegate { t.Dispose(); abiertos.Remove(this); Apilar(); }; Apilar();
    }
    static Button Boton(string t, Color f, Color c, Rectangle r, float n, EventHandler h) { Button b = new Button { Text = t, UseMnemonic = false, FlatStyle = FlatStyle.Flat, BackColor = f, ForeColor = c, Bounds = r, Font = new Font("Segoe UI", n), TabStop = false, Cursor = Cursors.Hand, AccessibleName = t == "×" ? Idi.T("Cerrar") : t }; b.FlatAppearance.BorderSize = 0; b.Click += h; return b; }
    static void Apilar() { Rectangle a = Screen.PrimaryScreen.WorkingArea; int y = a.Bottom - 16; for (int i = abiertos.Count - 1; i >= 0; i--) { Cartel c = abiertos[i]; if (c.guardado) continue; y -= c.Height; c.Location = new Point(a.Right - c.Width - 16 + Programa.Corrida, y); y -= 10; } }
    // un borde del color de Solapita y sombra, para que se despegue de la barra cuando queda encima
    readonly Color borde;
    protected override void OnPaint(PaintEventArgs a) {
        base.OnPaint(a); float g = a.Graphics.DpiX / 96f * 2f, r = Programa.Compilado >= 22000 ? 8 * a.Graphics.DpiX / 96f : .1f; a.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        RectangleF z = new RectangleF(g / 2, g / 2, Width - g - .5f, Height - g - .5f); using (System.Drawing.Drawing2D.GraphicsPath p = new System.Drawing.Drawing2D.GraphicsPath()) using (Pen l = new Pen(borde, g)) { p.AddArc(z.X, z.Y, 2 * r, 2 * r, 180, 90); p.AddArc(z.Right - 2 * r, z.Y, 2 * r, 2 * r, 270, 90); p.AddArc(z.Right - 2 * r, z.Bottom - 2 * r, 2 * r, 2 * r, 0, 90); p.AddArc(z.X, z.Bottom - 2 * r, 2 * r, 2 * r, 90, 90); p.CloseFigure(); a.Graphics.DrawPath(l, p); }
    }
    public static Func<bool> Completa; bool guardado;
    // un juego puede volver a ponerse adelante de todo: si el centro del aviso ya no es suyo, algo lo tapa
    bool Tapado() { return GetAncestor(WindowFromPoint(new Point(Left + Width / 2, Top + Height / 2)), 2) != Handle; }
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
    // la barra, las páginas fijadas y las solapas se ponen adelante cada tanto: los avisos van siempre por encima
    public static void Subir() { foreach (Cartel c in abiertos) if (c.IsHandleCreated) SetWindowPos(c.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x213); }
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08000088; c.ClassStyle |= 0x20000; return c; } }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); int r = 2; DwmSetWindowAttribute(Handle, 33, ref r, 4); int k = ColorTranslator.ToWin32(borde); DwmSetWindowAttribute(Handle, 34, ref k, 4); }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
}

partial class Solapita {
    void Avisar(Dictionary<string, object> m) {
        string v = T(m, "v"), d = T(m, "m"); Uri u; bool video = Uri.TryCreate(v, UriKind.Absolute, out u) && u.Scheme == "https" && Video.IsMatch(u.Host);
        Action a = video ? (Action)delegate { Abrir(u.AbsoluteUri); } : d != "" ? (Action)delegate { Abrir("https://www.google.com/maps/search/?api=1&query=" + Uri.EscapeDataString(d)); } : null;
        Cartel.Completa = PantallaCompleta; new Cartel(T(m, "t"), T(m, "d"), video ? Idi.T("Entrar") : d != "" ? Idi.T("Mapa") : "", T(m, "tipo") == "check" ? 600 : 330, a, true).Show(); Sonar();
    }
    void Sonar() { if (callada) return; try { string f = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Media\Windows Notify Calendar.wav"); if (System.IO.File.Exists(f)) new System.Media.SoundPlayer(f).Play(); } catch (Exception x) { Registrar(x); } }

    // se corta internet: un aviso cuando se confirma y otro al volver. No cuenta el arranque ni el despertar de la PC, que tardan en conectarse
    bool huboRed; DateTime corteDesde, corteGracia; Cartel corte; bool corteAvisado;
    void MirarCorte(string estado, DateTime a, double paso) {
        bool cable = estado == "cable", mal = cable || estado == "internet";
        if (paso > 20 && huboRed) { corteGracia = a.AddSeconds(30); if (!corteAvisado) corteDesde = DateTime.MinValue; }
        if (!mal) {
            huboRed = true; DateTime d = corteDesde; if (d != DateTime.MinValue && Floja) { proximaMedida = a.AddMinutes(2); repite = 0; } // volvió la conexión, quizás reiniciaron el módem: se mide de nuevo
            corteDesde = DateTime.MinValue; if (!corteAvisado) return; corteAvisado = false; CerrarCorte(); if (!general["corte"]) return;
            int min = (int)Math.Round((a - d).TotalMinutes); Cartel.Completa = PantallaCompleta;
            corte = new Cartel(Idi.T("Volvió internet"), min < 1 ? Idi.T("Fue menos de un minuto") : min == 1 ? Idi.T("Estuviste 1 minuto sin conexión") : Idi.T("Estuviste {0} minutos sin conexión", min), "", 8, null); corte.Show(); return;
        }
        if (!huboRed || a < corteGracia || corteAvisado) return; if (corteDesde == DateTime.MinValue) corteDesde = a;
        if (cable && a - corteDesde < TimeSpan.FromSeconds(6)) return; corteAvisado = true; if (!general["corte"]) return;
        CerrarCorte(); Cartel.Completa = PantallaCompleta;
        corte = new Cartel(Idi.T(cable ? "Te quedaste sin conexión" : "Te quedaste sin internet"), Idi.T(cable ? "Revisá el cable o el wifi" : "Hay red, pero internet no responde"), Idi.T("Ver red"), 30, delegate { Abrir("ms-settings:network-status"); }); corte.Show(); Sonar();
    }
    void CerrarCorte() { if (corte != null && !corte.IsDisposed) corte.Close(); corte = null; }

    public static readonly Version Version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
    DateTime proximaVersion = DateTime.UtcNow.AddMinutes(1); string versionNueva = "";
    void AvisarVersion(string nueva) { if (nueva != "") versionNueva = nueva; else nueva = versionNueva; Mandar(new { op = "version", esta = Version.ToString(2), nueva = nueva }); }
    bool porAvisar;
    // el cartel sale una vez por versión, y nunca encima de un juego
    void CartelVersion() {
        if (!porAvisar || PantallaCompleta()) return; porAvisar = false; string f = System.IO.Path.Combine(datos, "avisada.txt"); try { if (System.IO.File.Exists(f) && System.IO.File.ReadAllText(f).Trim() == versionNueva) return; Escribir("avisada.txt", System.Text.Encoding.UTF8.GetBytes(versionNueva)); } catch (System.IO.IOException) { }
        new Cartel(Idi.T("Solapita {0} está lista", versionNueva), Idi.T("Bajala e instalala encima, no perdés nada"), Idi.T("Bajar"), 60, Actualizar).Show();
    }
    // la app no baja ni ejecuta nada: abre la descarga en el navegador
    void Actualizar() { Abrir("https://github.com/MR-Axel/solapita/releases/latest"); }
    async void BuscarVersion() {
        if (Tienda.Es) { proximaVersion = DateTime.MaxValue; return; }
        proximaVersion = DateTime.UtcNow.AddHours(1);
        try {
            using (HttpRequestMessage q = new HttpRequestMessage(HttpMethod.Get, Programa.VersionDePrueba != "" ? Programa.VersionDePrueba : "https://api.github.com/repos/MR-Axel/solapita/releases/latest")) {
                q.Headers.TryAddWithoutValidation("User-Agent", "Solapita"); using (HttpResponseMessage r = await http.SendAsync(q)) {
                    if (!r.IsSuccessStatusCode) return; proximaVersion = DateTime.UtcNow.AddHours(12); Version v; Dictionary<string, object> d = js.Deserialize<Dictionary<string, object>>(await r.Content.ReadAsStringAsync());
                    if (!System.Version.TryParse(T(d, "tag_name").TrimStart('v'), out v) || v <= new Version(Version.Major, Version.Minor)) return;
                    AvisarVersion(v.ToString()); porAvisar = true;
                }
            }
        } catch (Exception x) { if (!(x is HttpRequestException || x is TaskCanceledException)) Registrar(x); }
    }
}
