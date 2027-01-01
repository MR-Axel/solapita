// Una página web fijada: solo la ventana, siempre encima. Usa el motor que trae Windows, con su propia carpeta y sin permisos.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

class Tira : Control { public Tira() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); SetStyle(ControlStyles.Selectable, false); BackColor = Color.FromArgb(24, 29, 33); } }

class Pagina : Form, IFija {
    public static readonly System.Collections.Generic.List<Pagina> Todas = new System.Collections.Generic.List<Pagina>(); public static string Recuerdo = ""; public static Action<string> Guardar; public static Action<Exception> Error;
    readonly WebView2 web = new WebView2(); readonly Tira tira = new Tira(), esquina = new Tira(); readonly System.Windows.Forms.Timer mira = new System.Windows.Forms.Timer { Interval = 120 }; readonly float e; readonly string carpeta;
    double opaca = Fijas.Normal, zoom = 1; int modo; Point desde; Rectangle antes; string titulo = "", destino; bool listo; // modo: 1 mover, 2 tamaño, 3 transparencia
    string juego = Fijas.Juego; readonly DateTime nacio = DateTime.Now; public DateTime Nacio { get { return nacio; } } public void Asociar(string j) { juego = j; Fijas.Tocar(); } public string Juego { get { return juego; } } public static System.Collections.Generic.HashSet<string> Descargan; public static Action GuardarDescargan; string cargada = "";
    public Puesto Estado() { if (queda != null) sitio = queda.Location; string i = ""; try { if (icono != null) using (MemoryStream m = new MemoryStream()) { icono.Save(m, System.Drawing.Imaging.ImageFormat.Png); i = Convert.ToBase64String(m.ToArray()); } } catch (Exception) { } return new Puesto { tipo = "pagina", url = Sirve(cargada) ? cargada : destino, titulo = titulo, icono = i, opaca = (int)Math.Round(opaca * 100), zoom = (int)Math.Round(zoom * 100), x = Left - Programa.Corrida, y = Top, ancho = Width, alto = Height, min = ficho != null, lugar = ficho != null || sitio != null, bx = ficho != null ? ficho.Left - Programa.Corrida : sitio != null ? sitio.Value.X - Programa.Corrida : 0, by = ficho != null ? ficho.Top : sitio != null ? sitio.Value.Y : 0 }; }
    // minimizada vuelve como botón y sin cargar: la página se abre recién al tocarla
    public void Mostrar(Puesto p) { opaca = Fijas.Nivel(p.opaca); Fijas.Poner(this, opaca); zoom = Math.Max(25, Math.Min(400, p.zoom)) / 100.0; Bounds = new Rectangle(p.x + Programa.Corrida, p.y, Math.Max(Min, p.ancho), Math.Max(Min, p.alto)); Fijas.ALaVista(this); if (p.min || p.lugar) sitio = new Point(p.bx + Programa.Corrida, p.by); if (p.min) { IntPtr h = Handle; Achicar(new Point(p.bx + Programa.Corrida, p.by)); } else { Show(); Quedar(); } }
    public Pagina(string url, string dir, Puesto p) : this(url, dir) { titulo = p.titulo ?? ""; try { if (!string.IsNullOrEmpty(p.icono)) using (MemoryStream m = new MemoryStream(Convert.FromBase64String(p.icono))) using (Image i = Image.FromStream(m)) icono = new Bitmap(i); } catch (Exception) { } }
    public Pagina(string url, string dir) {
        destino = url; carpeta = dir; using (Graphics g = CreateGraphics()) e = g.DpiX / 96f; Text = "Solapita, página fijada"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; BackColor = Color.FromArgb(24, 29, 33);
        Rectangle s = Screen.PrimaryScreen.WorkingArea; Rectangle b = new Rectangle(s.Left + (int)(24 * e), s.Top + (int)(s.Height * .14), (int)(s.Width * .34), (int)(s.Height * .56)); string[] r = Recuerdo.Split(','); int[] v = new int[6]; bool bien = r.Length == 6; for (int i = 0; bien && i < 6; i++) bien = int.TryParse(r[i], out v[i]);
        if (bien) { opaca = Fijas.Nivel(v[0]); zoom = Math.Max(25, Math.Min(400, v[1])) / 100.0; if (SystemInformation.VirtualScreen.Contains(new Point(v[2] + 40, v[3] + 10))) b.Location = new Point(v[2], v[3]); b.Size = new Size(Math.Max(Min, Math.Min(v[4], s.Width)), Math.Max(Min, Math.Min(v[5], s.Height))); }
        int co = Todas.Count % 6 * (int)(30 * e); b.X += Programa.Corrida + co; b.Y += co; Bounds = b; Fijas.Poner(this, opaca); web.DefaultBackgroundColor = BackColor; web.Dock = DockStyle.Fill; Controls.Add(web); Controls.Add(tira); Controls.Add(esquina); tira.Visible = false; esquina.Visible = false; tira.BringToFront(); esquina.BringToFront(); Acomodar();
        tira.Paint += Pintar; tira.MouseDown += Baja; tira.MouseMove += Mueve; tira.MouseUp += Suelta; tira.MouseDoubleClick += delegate(object o, MouseEventArgs m) { if (m.X < Zx(5)) Acercar(1); };
        esquina.Cursor = Cursors.SizeNWSE; esquina.Paint += delegate(object o, PaintEventArgs a) { a.Graphics.SmoothingMode = SmoothingMode.AntiAlias; using (Pen p = new Pen(Color.FromArgb(190, 255, 255, 255), 1.6f * e)) for (int k = 1; k < 3; k++) a.Graphics.DrawLine(p, esquina.Width - k * 5 * e, esquina.Height - 3 * e, esquina.Width - 3 * e, esquina.Height - k * 5 * e); };
        esquina.MouseDown += delegate { modo = 2; desde = Cursor.Position; antes = Bounds; esquina.Capture = true; }; esquina.MouseMove += Mueve; esquina.MouseUp += Suelta; Resize += delegate { Acomodar(); };
        // los controles aparecen al acercar el mouse arriba o a la esquina
        mira.Tick += delegate { if (!Visible) { if (conMarca == this) conMarca = null; return; } Point p = EncimaDePrueba ? new Point(200, AltoDePrueba) : PointToClient(Cursor.Position); bool d = ClientRectangle.Contains(p); VerMarcado(d); bool t = modo == 1 || modo == 3 || d && p.Y < (tira.Visible ? 44 : 26) * e, q = modo == 2 || d && p.X > Width - 40 * e && p.Y > Height - 40 * e; if (tira.Visible != t) { tira.Visible = t; punto.Visible = mucha && !t; } if (esquina.Visible != q) esquina.Visible = q; };
        Acomodar();
        Controls.Add(punto); punto.BringToFront(); punto.Visible = false; punto.Bounds = new Rectangle((int)(6 * e), (int)(6 * e), (int)(12 * e), (int)(12 * e)); punto.Paint += delegate(object o, PaintEventArgs a) { a.Graphics.SmoothingMode = SmoothingMode.AntiAlias; using (SolidBrush q = new SolidBrush(Color.FromArgb(224, 170, 70))) a.Graphics.FillEllipse(q, 2 * e, 2 * e, 8 * e, 8 * e); };
        using (GraphicsPath gp = new GraphicsPath()) { gp.AddEllipse(0, 0, punto.Width, punto.Height); punto.Region = new Region(gp); } new ToolTip().SetToolTip(punto, Idi.T("Esta página está usando mucha memoria para tu PC"));
        pesa.Tick += delegate { Pesar(); }; pesa.Start(); mira.Start(); Todas.Add(this); Fijas.Todas.Add(this); Fijas.Avisar(); FormClosed += delegate { if (conMarca == this) conMarca = null; if (respuesta != null) try { Responder(false); } catch (Exception) { } mira.Dispose(); pesa.Dispose(); ayuda.Dispose(); if (ficho != null) { ficho.Close(); ficho.Dispose(); } if (queda != null) { queda.Close(); queda.Dispose(); } if (icono != null) icono.Dispose(); Todas.Remove(this); Fijas.Todas.Remove(this); web.Dispose(); Fijas.Avisar(); }; Load += async delegate { try { await Iniciar(); } catch (Exception x) { if (Error != null) Error(x); Close(); } };
    }
    // minimizada queda en pausa y con la página cargada: al volver está igual, en el mismo lugar y con el mismo zoom
    readonly int id = Fijas.Numero(); public int Id { get { return id; } } public string Tipo { get { return "pagina"; } } public string Nombre { get { return titulo == "" ? new Uri(destino).Host : titulo; } } public bool Minimizada { get { return ficho != null; } } public Image Mini { get { return icono; } } public string Destino { get { return destino; } }
    public void Abrir() { if (ficho != null) Volver(); Fijas.ALaVista(this); SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x213); } public void Cerrar() { Close(); } public void Centrar() { Fijas.AlCentro(this); }
    // correo y mensajes no se le pasan a la IA salvo que la persona los marque
    static readonly string[] Privadas = { "whatsapp.com", "telegram.org", "mail.google.com", "messages.google.com", "outlook.com", "outlook.live.com", "outlook.office.com", "messenger.com", "instagram.com", "facebook.com", "discord.com", "slack.com", "teams.microsoft.com", "mercadopago.com.ar" };
    public bool Reservada { get { Uri u; return Uri.TryCreate(Sirve(cargada) ? cargada : destino, UriKind.Absolute, out u) && Es(u.Host, Privadas); } }
    const string Lector = @"(()=>{const q=s=>(s||'').replace(/[ \t\u00a0]+/g,' ').replace(/\s*\n\s*/g,'\n').trim(),c=document.body;if(!c)return'';const z=document.querySelector('main,[role=main],article')||c;let t=q(z.innerText);if(t.length<200)t=q(c.innerText);const s=q(String(getSelection())),r=s?'Texto marcado por la persona: '+s.slice(0,1500)+'\n':'';if(t.length<=6000)return r+t;const v=[],a=innerHeight,w=document.createTreeWalker(z,4);let n=0;while(n<4200&&w.nextNode()){const x=w.currentNode.data.trim(),p=w.currentNode.parentElement;if(!x||!p||/^(SCRIPT|STYLE|NOSCRIPT)$/.test(p.tagName))continue;const b=p.getBoundingClientRect();if(!b.width||!b.height||b.bottom<-a/2||b.top>a*1.5)continue;v.push(x);n+=x.length+1}const h=[...z.querySelectorAll('h1,h2,h3')].map(e=>q(e.innerText)).filter(Boolean).join(' | ').slice(0,900);return r+'Lo que se ve ahora en la ventana:\n'+q(v.join('\n')).slice(0,4200)+'\nSecciones de la página: '+h+'\nComienzo de la página:\n'+t.slice(0,1500)})()";
    // primero el texto; si la página no lo deja leer o casi no tiene, una imagen de la ventana
    public async Task<Lectura> Leer() {
        if (!listo || ficho != null) return null; Uri u; Lectura r = new Lectura { nombre = Nombre, url = Uri.TryCreate(cargada, UriKind.Absolute, out u) ? u.GetLeftPart(UriPartial.Path) : "" };
        try { Task<string> t = web.CoreWebView2.ExecuteScriptAsync(Lector); if (await Task.WhenAny(t, Task.Delay(2500)) == t) r.texto = new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<string>(t.Result) ?? ""; } catch (Exception x) { if (Error != null) Error(x); }
        if (r.texto.Length < 120 && !IsDisposed) try { MemoryStream m = new MemoryStream(); Task c = web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg, m); if (await Task.WhenAny(c, Task.Delay(3000)) == c) { await c; m.Position = 0; using (Bitmap b = new Bitmap(m)) r.foto = Solapita.Achicar(b, 1400, 82); } } catch (Exception x) { if (Error != null) Error(x); }
        return r;
    }
    Ficho ficho; public static bool SinAnuncios = true; Image icono;
    public void Minimizar() { Achicar(Fijas.EnElMouse(e)); } public void Esconder() { Achicar(Fijas.EnLaEsquina(this, e)); }
    public Form Cara { get { return ficho != null ? (Form)ficho : this; } } public Form Queda { get { return queda; } } Ficho queda; void Alternar() { if (ficho != null) Volver(); else Esconder(); }
    void Quedar() { if (sitio == null || ficho != null || queda != null) return; queda = Boton(Fijas.Sitio(sitio, this, e)); queda.Abierto = true; }
    Ficho Boton(Point donde) { Ficho b = new Ficho(id, titulo == "" ? new Uri(destino).Host : titulo, donde, delegate { BeginInvoke((Action)Alternar); }, delegate { BeginInvoke((Action)Close); }); if (icono != null) b.Poner(new Bitmap(icono)); b.Show(); return b; }
    public void Llevar(Func<Rectangle, Point> f) { Location = f(Bounds); int n = (int)(46 * e); if (ficho != null) ficho.Location = f(ficho.Bounds); else if (queda != null) queda.Location = f(queda.Bounds); else if (sitio != null) sitio = f(new Rectangle(sitio.Value, new Size(n, n))); Fijas.Tocar(); }
    public static bool EncimaDePrueba; public static int AltoDePrueba = 200; Point? sitio;
    void Achicar(Point donde) {
        if (ficho != null) return; tira.Visible = esquina.Visible = punto.Visible = false; modo = 0;
        if (queda != null) { ficho = queda; queda = null; ficho.Abierto = false; } else ficho = Boton(Fijas.Sitio(sitio, this, e)); web.Visible = false; Hide(); Pausar(); Fijas.Avisar();
    }
    async void Pausar() { for (int i = 0; i < 3; i++) try { await Task.Delay(400 + 900 * i); if (ficho == null || !listo || IsDisposed || await web.CoreWebView2.TrySuspendAsync()) return; } catch (InvalidOperationException) { } catch (Exception x) { if (Error != null) Error(x); } }
    public void Volver() { if (ficho == null) return; queda = ficho; ficho = null; queda.Abierto = true; sitio = queda.Location; if (listo && web.CoreWebView2.IsSuspended) web.CoreWebView2.Resume(); web.Visible = true; Show(); SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x213); queda.Encima(); Fijas.Avisar(); }
    async void Icono() { try { using (Stream s = await web.CoreWebView2.GetFaviconAsync(CoreWebView2FaviconImageFormat.Png)) { if (s == null || IsDisposed) return; using (MemoryStream m = new MemoryStream()) { await s.CopyToAsync(m); if (m.Length < 30) return; m.Position = 0; using (Image i = Image.FromStream(m)) icono = new Bitmap(i); } if (ficho != null) ficho.Poner(new Bitmap(icono)); if (queda != null) queda.Poner(new Bitmap(icono)); Fijas.Avisar(); } } catch (ArgumentException) { } catch (Exception x) { if (Error != null) Error(x); } }
    // huecos que dejan los avisos que no se cargaron
    const string Huecos = "(()=>{const c='ins.adsbygoogle,[id^=\"google_ads\"],[id^=\"div-gpt-ad\"],[id^=\"ad-slot\"],[class^=\"ad-slot\"],[class*=\" ad-slot\"],[id^=\"nitro\"],[class*=\"nitro-ad\"],[id^=\"nn_\"],[class*=\"advert-\"],[class~=\"advertisement\"],[class~=\"adthrive-ad\"],[id^=\"AdThrive\"],.adthrive,.mv-ad-box,.pgPrimis,[id^=\"primis\"],[id^=\"pg-ad\"],[class*=\"pgAd\"],[data-ad-slot],[data-google-query-id],[id^=\"taboola-\"],.OUTBRAIN,[aria-label=\"Advertisement\"]{display:none!important}';const p=()=>{if(document.getElementById('sl-ha')||!document.documentElement)return;const s=document.createElement('style');s.id='sl-ha';s.textContent=c;(document.head||document.documentElement).append(s)};p();addEventListener('DOMContentLoaded',p)})()";
    // con un juego adelante la página no tiene el teclado: lo marcado se copia desde acá
    public static Action<Pagina> AMod; public string Direccion { get { return Sirve(cargada) ? cargada : destino; } }
    Label cartel; System.Windows.Forms.Timer calla;
    public void Decir(string t, bool queda = false) {
        if (cartel == null) { cartel = Tecla("", Color.FromArgb(38, 74, 76), Color.White, DockStyle.None, 0); Controls.Add(cartel); } if (calla != null) { calla.Dispose(); calla = null; }
        cartel.Text = t; cartel.Bounds = new Rectangle(0, ClientSize.Height - (int)(40 * e), ClientSize.Width, (int)(40 * e)); cartel.Visible = true; cartel.BringToFront(); if (queda) return;
        System.Windows.Forms.Timer c = calla = new System.Windows.Forms.Timer { Interval = 7000 }; c.Tick += delegate { c.Dispose(); if (!IsDisposed && calla == c) { calla = null; cartel.Visible = false; } }; c.Start();
    }
    // todo el texto, también el de las pestañas que no se están viendo
    public async Task<string> TextoEntero() {
        if (!listo) return ""; Task<string> t = web.CoreWebView2.ExecuteScriptAsync("(()=>{const q=s=>(s||'').replace(/[ \\t\\u00a0]+/g,' ').replace(/\\s*\\n\\s*/g,'\\n').trim(),z=document.querySelector('main,[role=main],article')||document.body;let r=q(z.innerText);const o=[...document.querySelectorAll('[role=tabpanel],[hidden]')].filter(e=>!e.offsetHeight&&e.textContent.trim().length>80).map(e=>q(e.textContent).slice(0,6000));return document.title+'\\n'+(r.slice(0,45000)+(o.length?'\\n\\nOtras pestañas de la página:\\n'+o.join('\\n---\\n'):'')).slice(0,60000)})()");
        if (await Task.WhenAny(t, Task.Delay(6000)) != t) return ""; return new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 4000000 }.Deserialize<string>(t.Result) ?? "";
    }
    public static Action<string> AlChat; public static Action Copiado; static Pagina conMarca; public static bool HayMarcado { get { Pagina p = conMarca; return p != null; } }
    Panel copia; Label dice; string marcado = "", yaCopiado = ""; bool mirando; DateTime proximaMarca;
    public static void CopiarMarcado() { Pagina p = conMarca; if (p != null) p.Copiar(); }
    async void VerMarcado(bool encima) {
        if (!listo || ficho != null || !quieta || !encima && Programa.Corrida == 0) { if (conMarca == this) conMarca = null; if (!quieta && copia != null) copia.Visible = false; return; }
        if (mirando || DateTime.UtcNow < proximaMarca) return; mirando = true; proximaMarca = DateTime.UtcNow.AddMilliseconds(350);
        try { string t = new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<string>(await web.CoreWebView2.ExecuteScriptAsync("String(getSelection()).slice(0,20000)")) ?? ""; if (!IsDisposed) Marcado(t.Trim()); } catch (Exception x) { if (Error != null && !IsDisposed) Error(x); } finally { mirando = false; }
    }
    void Marcado(string t) {
        if (t == "") yaCopiado = ""; marcado = t; conMarca = t == "" ? conMarca == this ? null : conMarca : this; bool ver = t != "" && t != yaCopiado; if (!ver && copia == null) return;
        if (copia == null) {
            copia = new Panel { BackColor = Color.FromArgb(27, 33, 38), Visible = false }; dice = Tecla("", Color.FromArgb(27, 33, 38), Color.FromArgb(200, 208, 213), DockStyle.Fill, 10); dice.TextAlign = ContentAlignment.MiddleLeft; dice.AutoEllipsis = true; dice.Cursor = Cursors.Default;
            Label a = Tecla(Idi.T("Copiar"), Color.FromArgb(54, 66, 74), Color.White, DockStyle.Right, 72), b = Tecla(Idi.T("Al chat"), Color.FromArgb(102, 194, 187), Color.FromArgb(16, 32, 31), DockStyle.Right, 72); a.MouseDown += delegate { Copiar(); }; b.MouseDown += delegate { string q = marcado; yaCopiado = q; copia.Visible = false; if (AlChat != null) AlChat(q); };
            copia.Controls.Add(dice); copia.Controls.Add(a); copia.Controls.Add(b); Controls.Add(copia); Acomodar();
        }
        if (ver) { dice.Text = t.Replace("\n", " "); copia.BringToFront(); esquina.BringToFront(); } if (copia.Visible != ver) copia.Visible = ver;
    }
    Label Tecla(string t, Color f, Color c, DockStyle d, int n) { return new Label { Text = t, UseMnemonic = false, Dock = d, Width = (int)(n * e), BackColor = f, ForeColor = c, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 9.5f), Cursor = Cursors.Hand, Padding = new Padding(d == DockStyle.Fill ? n : 0, 0, 0, 0) }; }
    void Copiar() { if (Copiado != null) Copiado(); bool b = Papel.Poner(marcado); dice.Text = b ? Idi.T("Copiado") : Idi.T("No se pudo copiar, probá de nuevo"); if (b) { string q = marcado; System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 900 }; t.Tick += delegate { t.Dispose(); if (IsDisposed) return; yaCopiado = q; if (marcado == q) copia.Visible = false; }; t.Start(); } }
    public void Marcar() { if (listo) web.CoreWebView2.ExecuteScriptAsync("getSelection().selectAllChildren(document.querySelector('h1,p'))"); }
    // pregunta corta abajo de la página, sin ventanas que saquen el foco
    Panel pregunta; Action<bool> respuesta;
    void Preguntar(string t, Action<bool> r) {
        if (respuesta != null) { r(false); return; } respuesta = r; pregunta = new Panel { BackColor = Color.FromArgb(27, 33, 38), Dock = DockStyle.Bottom, Height = (int)(44 * e) };
        Button si = Boton(Idi.T("Permitir"), Color.FromArgb(102, 194, 187), Color.FromArgb(16, 32, 31), true), no = Boton(Idi.T("No"), Color.FromArgb(54, 66, 74), Color.White, false); Label l = new Label { Text = t, UseMnemonic = false, AutoEllipsis = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(233, 237, 239), Font = new Font("Segoe UI", 9.5f), Padding = new Padding((int)(10 * e), 0, 0, 0) };
        pregunta.Controls.Add(l); pregunta.Controls.Add(si); pregunta.Controls.Add(no); Controls.Add(pregunta); pregunta.SendToBack();
    }
    Button Boton(string t, Color f, Color c, bool v) { Button b = new Button { Text = t, Dock = DockStyle.Right, Width = (int)((v ? 84 : 52) * e), FlatStyle = FlatStyle.Flat, BackColor = f, ForeColor = c, TabStop = false, Font = new Font("Segoe UI", 9.5f) }; b.FlatAppearance.BorderSize = 0; b.Click += delegate { Responder(v); }; return b; }
    void Responder(bool v) { Action<bool> r = respuesta; respuesta = null; if (pregunta != null) { Controls.Remove(pregunta); pregunta.Dispose(); pregunta = null; } if (r != null) r(v); }
    int Min { get { return (int)(220 * e); } }
    void Acomodar() { int a = (int)(32 * e), q = (int)(22 * e); tira.Bounds = new Rectangle(0, 0, ClientSize.Width, a); esquina.Bounds = new Rectangle(ClientSize.Width - q, ClientSize.Height - q, q, q); if (copia != null) copia.Bounds = new Rectangle(0, ClientSize.Height - (int)(40 * e), ClientSize.Width, (int)(40 * e)); tira.Invalidate(); }
    // sin placa de video una guía con árbol o mapa baja de unos 780 a 460 MB, igual de fluida; con videos conviene la placa
    static bool conPlaca; bool arranco; static readonly string[] Videos = { "youtube.com", "youtu.be", "twitch.tv", "vimeo.com", "kick.com", "netflix.com", "disneyplus.com", "primevideo.com", "max.com" };
    Task<CoreWebView2Environment> Motor(bool placa) { return CoreWebView2Environment.CreateAsync(null, carpeta, new CoreWebView2EnvironmentOptions("--disable-background-networking --disable-component-update --no-first-run --renderer-process-limit=2 --enable-low-end-device-mode" + (placa ? "" : " --disable-gpu"))); }
    async Task Iniciar() {
        // todas las páginas comparten motor, así que la primera decide; si justo quedaba uno abierto del otro tipo, se usa ese
        if (!Todas.Exists(p => p != this && p.arranco)) conPlaca = Todas.Exists(p => { Uri v; return Uri.TryCreate(p.destino, UriKind.Absolute, out v) && Es(v.Host, Videos); }); arranco = true;
        CoreWebView2Environment en = null; bool otra = false;
        try { en = await Motor(conPlaca); await web.EnsureCoreWebView2Async(en); } catch (Exception x) { if (IsDisposed) return; if (!(x is COMException || x is InvalidOperationException || x is ArgumentException)) throw; if (Error != null) Error(x); otra = true; }
        if (otra) { conPlaca = !conPlaca; en = await Motor(conPlaca); await web.EnsureCoreWebView2Async(en); }
        if (IsDisposed) return; entorno = en; CoreWebView2 c = web.CoreWebView2; CoreWebView2Settings s = c.Settings;
        s.AreDevToolsEnabled = false; s.AreHostObjectsAllowed = false; s.IsWebMessageEnabled = false; s.IsStatusBarEnabled = false; s.IsPasswordAutosaveEnabled = false; s.IsGeneralAutofillEnabled = false;
        // sin rastreadores ni avisos de terceros: una guía con publicidad usaba 1 GB
        c.Profile.PreferredTrackingPreventionLevel = SinAnuncios ? CoreWebView2TrackingPreventionLevel.Strict : CoreWebView2TrackingPreventionLevel.Balanced; if (SinAnuncios) await c.AddScriptToExecuteOnDocumentCreatedAsync("if(!/(^|\\.)youtube\\.com$/.test(location.hostname))" + Huecos); c.FaviconChanged += delegate { Icono(); }; c.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Low;
        c.FrameNavigationStarting += delegate(object o, CoreWebView2NavigationStartingEventArgs a) { if (SinAnuncios && !Recuadro(a.Uri, c.Source)) a.Cancel = true; };
        c.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Script); c.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Document);
        c.WebResourceRequested += delegate(object o, CoreWebView2WebResourceRequestedEventArgs a) { if (SinAnuncios && Aviso(a.Request.Uri)) a.Response = en.CreateWebResourceResponse(null, 403, "No", ""); };
        c.PermissionRequested += delegate(object o, CoreWebView2PermissionRequestedEventArgs a) { if (a.PermissionKind != CoreWebView2PermissionKind.Microphone && a.PermissionKind != CoreWebView2PermissionKind.Camera) a.State = CoreWebView2PermissionState.Deny; }; // micrófono y cámara los pregunta el motor y los recuerda por sitio; el resto, no
        c.ContextMenuRequested += delegate(object o, CoreWebView2ContextMenuRequestedEventArgs a) { if (quieta && a.ContextMenuTarget.HasSelection) { a.Handled = true; yaCopiado = ""; Marcado(a.ContextMenuTarget.SelectionText.Trim()); } }; // el menú común no anda bien sin el foco
        c.SourceChanged += delegate { cargada = c.Source; Fijas.Tocar(); };
        c.DownloadStarting += delegate(object o, CoreWebView2DownloadStartingEventArgs a) {
            Uri du; string sitio = Uri.TryCreate(c.Source, UriKind.Absolute, out du) ? du.Host : ""; if (Descargan == null || sitio == "") { a.Cancel = true; return; } if (Descargan.Contains(sitio)) return;
            CoreWebView2Deferral d = a.GetDeferral(); Preguntar(Idi.T("¿Permitir descargas de ") + (sitio.StartsWith("www.") ? sitio.Substring(4) : sitio) + "?", delegate(bool si) { if (si) { Descargan.Add(sitio); if (GuardarDescargan != null) GuardarDescargan(); } else a.Cancel = true; d.Complete(); });
        };
        c.NewWindowRequested += delegate(object o, CoreWebView2NewWindowRequestedEventArgs a) { a.Handled = true; if (a.IsUserInitiated && Sirve(a.Uri)) c.Navigate(a.Uri); };
        c.NavigationStarting += delegate(object o, CoreWebView2NavigationStartingEventArgs a) { if (!Sirve(a.Uri)) a.Cancel = true; };
        c.DocumentTitleChanged += delegate { titulo = c.DocumentTitle; tira.Invalidate(); Fijas.Avisar(); };
        web.ZoomFactor = zoom; web.ZoomFactorChanged += delegate { zoom = web.ZoomFactor; tira.Invalidate(); Recordar(); }; listo = true; c.Navigate(destino);
    }
    // para que una guía no ocupe un giga: nada de recuadros de otros sitios, salvo videos y verificaciones, ni redes de avisos
    static readonly string[] Bienvenidos = { "youtube.com", "youtube-nocookie.com", "player.vimeo.com", "player.twitch.tv", "challenges.cloudflare.com", "hcaptcha.com", "recaptcha.net" };
    static readonly string[] Avisos = { "doubleclick.net", "googlesyndication.com", "googletagservices.com", "googletagmanager.com", "google-analytics.com", "googleadservices.com", "adservice.google.com", "amazon-adsystem.com", "adnxs.com", "pubmatic.com", "rubiconproject.com", "criteo.com", "criteo.net", "openx.net", "casalemedia.com", "indexww.com", "taboola.com", "outbrain.com", "adthrive.com", "raptive.com", "cafemedia.com", "mediavine.com", "nitropay.com", "playwire.com", "intergi.com", "venatusmedia.com", "vntsm.com", "snigelweb.com", "ezoic.net", "ezojs.com", "teads.tv", "sharethrough.com", "33across.com", "smartadserver.com", "bidswitch.net", "id5-sync.com", "scorecardresearch.com", "quantserve.com", "moatads.com", "adsafeprotected.com", "doubleverify.com", "connatix.com", "primis.tech", "ex.co", "btloader.com", "blockthrough.com", "hotjar.com", "clarity.ms", "facebook.net" };
    static bool Es(string h, string[] l) { foreach (string d in l) if (h == d || h.EndsWith("." + d)) return true; return false; }
    static string Raiz(string h) { string[] p = h.Split('.'); int n = p.Length; return n <= 2 ? h : p[n - 1].Length == 2 && p[n - 2].Length <= 3 ? string.Join(".", p, n - 3, 3) : p[n - 2] + "." + p[n - 1]; }
    static bool Aviso(string t) { Uri u; return Uri.TryCreate(t, UriKind.Absolute, out u) && Es(u.Host, Avisos); }
    static bool Recuadro(string t, string pagina) { Uri u, p; if (!Uri.TryCreate(t, UriKind.Absolute, out u)) return false; if (u.Scheme == "about" || u.Scheme == "blob" || u.Scheme == "data") return true; if (u.Scheme != "https" || !Uri.TryCreate(pagina, UriKind.Absolute, out p)) return false; return Raiz(u.Host) == Raiz(p.Host) && !Aviso(t) || Es(u.Host, Bienvenidos); }

    // cuánta memoria usa, y si es mucha para esta PC: un punto ámbar a la vista y el dato en la franja
    readonly Tira punto = new Tira(); readonly System.Windows.Forms.Timer pesa = new System.Windows.Forms.Timer { Interval = 5000 }; double megas; bool mucha; CoreWebView2Environment entorno;
    [StructLayout(LayoutKind.Sequential)] struct Mem { public uint largo, uso; public ulong total, libre, a, b, c, d, e; }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Mem m);
    [StructLayout(LayoutKind.Sequential)] struct Gasto { public uint cb, fallas; public UIntPtr pico, uso, a, b, c, d, archivo, picoArchivo, privada; }
    [DllImport("psapi.dll")] static extern bool GetProcessMemoryInfo(IntPtr h, out Gasto g, uint n);
    public static bool EsMucha(double mb, double total, double libre) { return mb > total * .06 || mb > total * .03 && libre < total * .12; }
    void Pesar() {
        if (entorno == null || !Visible) return; double t = 0;
        try { foreach (CoreWebView2ProcessInfo i in entorno.GetProcessInfos()) try { using (System.Diagnostics.Process p = System.Diagnostics.Process.GetProcessById((int)i.ProcessId)) { Gasto g; if (GetProcessMemoryInfo(p.Handle, out g, (uint)Marshal.SizeOf(typeof(Gasto)))) t += Math.Min((double)g.privada, (double)g.uso); } } catch (Exception) { } } catch (Exception) { return; }
        megas = t / 1048576; Mem m = new Mem(); m.largo = (uint)Marshal.SizeOf(typeof(Mem)); GlobalMemoryStatusEx(ref m); mucha = EsMucha(megas, m.total / 1048576.0, m.libre / 1048576.0); punto.Visible = mucha && !tira.Visible; tira.Invalidate();
    }
    string Peso { get { return megas < 1 ? "" : megas < 1000 ? Math.Round(megas / 10) * 10 + " MB" : (megas / 1024).ToString("0.0", CultureInfo.GetCultureInfo(Idi.Cultura)) + " GB"; } }
    public static bool Sirve(string t) { Uri u; return Uri.TryCreate(t, UriKind.Absolute, out u) && u.Scheme == "https" && u.Host.Contains(".") && string.IsNullOrEmpty(u.UserInfo); }
    public void Ir(string u) { Volver(); destino = u; if (listo) web.CoreWebView2.Navigate(u); }
    void Acercar(double z) { zoom = Math.Max(.25, Math.Min(4, z)); if (listo) web.ZoomFactor = zoom; tira.Invalidate(); Recordar(); }
    void Recordar() { if (Guardar != null) Guardar(string.Join(",", new[] { (int)Math.Round(opaca * 100), (int)Math.Round(zoom * 100), Left - Programa.Corrida, Top, Width, Height })); Fijas.Tocar(); }
    // de derecha a izquierda: cerrar, minimizar, transparencia, acercar, alejar, hacer un mod (5)
    int Zx(int n) { int d = Width; return d - (int)((n == 4 ? 32 : n == 3 ? 62 : n == 2 ? 150 : n == 1 ? 178 : n == 5 ? 256 : 206) * e); }
    void Pintar(object o, PaintEventArgs a) {
        Graphics g = a.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; int h = tira.Height; float y = h / 2f; Color v = Color.FromArgb(102, 194, 187); int tk = Fijas.Tecla(id), mt = (int)((tk > 0 ? 32 : 10) * e); if (tk > 0) Fijas.Chapa(g, tk, 10 * e, y - 8 * e, e);
        using (Font f = new Font("Segoe UI", 9f)) TextRenderer.DrawText(g, titulo == "" ? new Uri(destino).Host : titulo, f, new Rectangle(mt, 0, Math.Max(0, Zx(5) - (int)(62 * e) - mt), h), Color.FromArgb(200, 208, 213), TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        using (Font f = new Font("Segoe UI", 8.5f)) TextRenderer.DrawText(g, Peso, f, new Rectangle(Zx(5) - (int)(62 * e), 0, (int)(58 * e), h), mucha ? Color.FromArgb(224, 170, 70) : Color.FromArgb(140, 152, 160), TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.NoPrefix);
        using (Font f = new Font("Segoe UI Semibold", 9f)) TextRenderer.DrawText(g, "Mod", f, new Rectangle(Zx(5), 0, (int)(46 * e), h), v, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
        using (Pen p = new Pen(Color.FromArgb(220, 228, 232), 1.7f * e) { StartCap = LineCap.Round, EndCap = LineCap.Round }) {
            float m = Zx(0) + 14 * e, l = Zx(1) + 14 * e, c = Zx(4) + 15 * e, k = 4.5f * e, n = Zx(3) + 15 * e; Fijas.Raya(g, new RectangleF(n - 11 * e, y - 11 * e, 22 * e, 22 * e), e); g.DrawLine(p, m - k, y, m + k, y); g.DrawLine(p, l - k, y, l + k, y); g.DrawLine(p, l, y - k, l, y + k); g.DrawLine(p, c - k, y - k, c + k, y + k); g.DrawLine(p, c + k, y - k, c - k, y + k);
        }
        float x0 = Zx(2) + 12 * e, x1 = Zx(3) - 10 * e, x = x0 + (x1 - x0) * (float)((opaca - Fijas.Piso) / (1 - Fijas.Piso)); using (Pen q = new Pen(Color.FromArgb(90, 255, 255, 255), 3 * e)) g.DrawLine(q, x0, y, x1, y); using (Pen q = new Pen(v, 3 * e)) g.DrawLine(q, x0, y, x, y); using (SolidBrush q = new SolidBrush(v)) g.FillEllipse(q, x - 5.5f * e, y - 5.5f * e, 11 * e, 11 * e);
    }
    void Aclarar(int x) { double a = Zx(2) + 12 * e, b = Zx(3) - 10 * e; opaca = Fijas.Piso + (1 - Fijas.Piso) * Math.Max(0, Math.Min(1, (x - a) / (b - a))); Fijas.Suave(this, opaca); tira.Invalidate(); }
    void Baja(object o, MouseEventArgs m) {
        if (m.Button != MouseButtons.Left) return; if (m.X >= Zx(4)) { Close(); return; } if (m.X >= Zx(3)) { BeginInvoke((Action)Minimizar); return; }
        if (m.X >= Zx(2)) { modo = 3; Aclarar(m.X); } else if (m.X >= Zx(1)) Acercar(zoom * 1.15); else if (m.X >= Zx(0)) Acercar(zoom / 1.15); else if (m.X >= Zx(5)) { if (AMod != null) AMod(this); return; } else { modo = 1; desde = Cursor.Position; antes = Bounds; } tira.Capture = modo != 0;
    }
    // la ayuda sale solo sobre el botón que explica, no en toda la franja
    readonly ToolTip ayuda = new ToolTip(); int zona;
    void Ayudar(int x) { int z = x >= Zx(4) ? 0 : x >= Zx(3) ? 2 : x >= Zx(5) && x < Zx(5) + (int)(46 * e) ? 1 : 0; if (z == zona) return; zona = z; string t = Fijas.Atajo(id); ayuda.SetToolTip(tira, z == 1 ? Idi.T("Mod: convierte la guía en una lista para tildar, sin navegador") : z == 2 ? Idi.T("Minimizar a un botón") + (t == "" ? "" : "\n" + t) : ""); }
    void Mueve(object o, MouseEventArgs m) {
        if (o == tira && modo == 0) Ayudar(m.X);
        Point p = Cursor.Position; if (modo == 1) Location = new Point(antes.X + p.X - desde.X, antes.Y + p.Y - desde.Y); else if (modo == 2) Size = new Size(Math.Max(Min, antes.Width + p.X - desde.X), Math.Max(Min, antes.Height + p.Y - desde.Y)); else if (modo == 3) Aclarar(m.X); else if (o == tira) tira.Cursor = m.X >= Zx(5) ? Cursors.Hand : Cursors.SizeAll;
    }
    void Suelta(object o, MouseEventArgs m) { if (modo == 0) return; modo = 0; Rectangle s = SystemInformation.VirtualScreen; s.X += Programa.Corrida; Location = new Point(Math.Max(s.Left - Width + 80, Math.Min(Left, s.Right - 80)), Math.Max(s.Top, Math.Min(Top, s.Bottom - 40))); Recordar(); }
    // con un juego adelante no toma el teclado; en el escritorio se puede escribir normal
    bool quieta; public void ConJuego(bool j) { if (ficho != null) { if (j) ficho.Encima(); return; } if (j) { SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x213); if (queda != null) queda.Encima(); } if (quieta == j) return; quieta = j; int x = GetWindowLong(Handle, -20); SetWindowLong(Handle, -20, j ? x | 0x08000000 : x & ~0x08000000); }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x88; return c; } }
    protected override void OnHandleCreated(EventArgs a) { base.OnHandleCreated(a); int r = 2; DwmSetWindowAttribute(Handle, 33, ref r, 4); }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x21 && quieta) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
}
