// Lo fijado durante un juego se guarda al cerrarlo y vuelve al abrirlo. Lo que la persona cierra se borra.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

class Puesto { public string tipo = "", url = "", titulo = "", icono = "", archivo = ""; public int opaca = 92, zoom = 100, x, y, ancho, alto, bx, by, ox, oy; public bool min, lugar; public int jx, jy, ja, jl; }

partial class Solapita {
    // lo que todavía no volvió: cuenta como puesto, así cerrar el juego antes de tiempo no lo pierde
    readonly Dictionary<string, List<Puesto>> pendientes = new Dictionary<string, List<Puesto>>(); const int Espera = 40, Entre = 3;
    bool cerrandoMesa; DateTime mesaSucia = DateTime.MaxValue;
    static byte[] Png(Image i) { using (MemoryStream m = new MemoryStream()) { i.Save(m, System.Drawing.Imaging.ImageFormat.Png); return m.ToArray(); } }
    string Mesa(string clave) { return Path.Combine(CarpetaJuegos, clave + ".mesa"); }
    // al juego que está abierto se le asocia lo que se fija; sin juego, lo fijado no se guarda
    void PrepararFijas() { Fijas.Juego = general["juego"] && actual.pid != 0 ? actual.clave : ""; Fijas.Cambio = AvisarFijas; Fijas.Numerado = AtajosFijas; Fijas.Movio = delegate { if (!cerrandoMesa) mesaSucia = DateTime.UtcNow.AddSeconds(1.5); }; }
    void RevisarMesa() { if (DateTime.UtcNow < mesaSucia) return; mesaSucia = DateTime.MaxValue; foreach (Partida j in partidas.Values) if (j.pid != 0) GuardarMesa(j.clave); }
    void GuardarMesa(string clave) {
        try {
            string d = Mesa(clave), f = Path.Combine(d, "mesa.json"); List<Puesto> l = new List<Puesto>(); HashSet<string> usados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (IFija x in Fijas.Todas) if (x.Juego == clave) { Puesto e = x.Estado(); Partida g; if (partidas.TryGetValue(clave, out g)) { e.jx = g.marco.X - Programa.Corrida; e.jy = g.marco.Y; e.ja = g.marco.Width; e.jl = g.marco.Height; } l.Add(e); }
            List<Puesto> faltan; if (pendientes.TryGetValue(clave, out faltan)) foreach (Puesto p in faltan) { l.Add(p); if (p.tipo == "imagen") usados.Add(Path.GetFileName(p.archivo)); }
            if (l.Count == 0) { if (Directory.Exists(d)) Vaciar(d, usados); return; }
            Directory.CreateDirectory(d); foreach (IFija x in Fijas.Todas) { Fijada i = x as Fijada; if (i == null || i.Juego != clave) continue; usados.Add(i.Archivo); string r = Path.Combine(d, i.Archivo); if (!File.Exists(r)) File.WriteAllBytes(r, Png(i.Imagen)); }
            string t = f + ".tmp"; File.WriteAllText(t, js.Serialize(l), Encoding.UTF8); if (File.Exists(f)) File.Replace(t, f, null); else File.Move(t, f); usados.Add("mesa.json"); Vaciar(d, usados);
        } catch (Exception x) { Registrar(x); }
    }
    static void Vaciar(string d, HashSet<string> menos) { foreach (string f in Directory.GetFiles(d)) { string n = Path.GetFileName(f); if (!menos.Contains(n) && (n == "mesa.json" || n.EndsWith(".tmp") || n.StartsWith("img-") && n.EndsWith(".png"))) File.Delete(f); } if (menos.Count == 0 && Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d); }
    void LevantarMesa(string clave) {
        GuardarMesa(clave); pendientes.Remove(clave); cerrandoMesa = true; try { foreach (IFija x in new List<IFija>(Fijas.Todas)) if (x.Juego == clave) x.Cerrar(); } finally { cerrandoMesa = false; mesaSucia = DateTime.MaxValue; }
    }
    // lo fijado con el juego ya abierto, pero antes de detectarlo, también es de ese juego
    void AdoptarFijas(Partida j) { long i = Inicio(j.pid); if (!general["juego"] || i == 0) return; foreach (IFija x in Fijas.Todas) if (x.Juego == "" && x.Nacio.Ticks > i) x.Asociar(j.clave); }
    async void PonerMesa(string clave) {
        string d = Mesa(clave), f = Path.Combine(d, "mesa.json"); if (!File.Exists(f)) return;
        List<Puesto> l; try { l = js.Deserialize<List<Puesto>>(File.ReadAllText(f, Encoding.UTF8)); } catch (Exception x) { Registrar(x); return; } if (l == null) return;
        // primero carga el juego; después vuelven de a una. Si Solapita se reinicia con el juego ya abierto, no espera
        pendientes[clave] = l; Partida j; int pid = partidas.TryGetValue(clave, out j) ? j.pid : 0; long inicio = Inicio(pid); double falta = Programa.EsperaDePrueba >= 0 ? Programa.EsperaDePrueba : Espera;
        if (inicio != 0) falta -= (DateTime.Now - new DateTime(inicio)).TotalSeconds; if (falta > 0) await Task.Delay((int)(Math.Min(falta, Espera) * 1000));
        while (l.Count > 0) {
            List<Puesto> va; if (IsDisposed || !pendientes.TryGetValue(clave, out va) || va != l) return; // se cerró el juego mientras tanto
            Puesto p = l[0]; bool carga = false;
            try {
                PrepararFijas(); Fijas.Juego = clave; Fijas.DeMesa = true; int van = Fijas.Todas.Count;
                if (p.tipo == "imagen") { string r = Path.Combine(d, Path.GetFileName(p.archivo)); if (File.Exists(r)) { Bitmap b; using (MemoryStream m = new MemoryStream(File.ReadAllBytes(r))) using (Image i = Image.FromStream(m)) b = new Bitmap(i); new Fijada(b, p).Mostrar(p); } }
                else if (p.tipo == "mod") { PrepararMods(); if (File.Exists(Path.Combine(CarpetaMods, Path.GetFileName(p.archivo)))) new VentanaMod(p.archivo).Mostrar(p); }
                else if (Pagina.Sirve(p.url) && !Pagina.Todas.Exists(q => q.Destino == p.url)) { PrepararPaginas(); Pagina q = new Pagina(p.url, Path.Combine(datos, "pagina"), p); q.Mostrar(p); if (PantallaCompleta()) q.ConJuego(true); carga = !p.min; }
                // si la ventana del juego quedó en otro lado que la vez pasada, lo suyo va con ella
                if (Fijas.Todas.Count > van && partidas.TryGetValue(clave, out j)) { Rectangle era = new Rectangle(p.jx + Programa.Corrida, p.jy, p.ja, p.jl); if (era.Width > 0 && j.marco.Width > 0 && era != j.marco) Fijas.Todas[Fijas.Todas.Count - 1].Llevar(Fijas.Paso(era, j.marco)); }
            } catch (Exception x) { Registrar(x); } finally { Fijas.DeMesa = false; } SeguirJuegos();
            l.RemoveAt(0); if (l.Count > 0) await Task.Delay(carga ? Entre * 1000 : 200);
        }
        pendientes.Remove(clave); AvisarFijas();
    }
    // lo fijado de un juego acompaña a su ventana: se oculta si se minimiza o queda tapada, y se mueve con ella
    System.Windows.Forms.Timer sigue; DateTime quietaDesde;
    void SeguirJuegos() {
        bool hay = Fijas.Todas.Exists(f => f.Juego != ""); if (!hay) { if (sigue != null) sigue.Stop(); return; }
        if (sigue == null) { sigue = new System.Windows.Forms.Timer { Interval = 250 }; sigue.Tick += delegate { SeguirJuegos(); }; } if (!sigue.Enabled) sigue.Start();
        foreach (Partida j in partidas.Values) {
            if (j.pid == 0) continue; bool v = EnVista(j); if (v) j.tapada = 0; else if (++j.tapada < 2 && !IsIconic(j.ventana)) v = true; // un instante tapado, como al cambiar de ventana, no cuenta
            Rect r; if (v && IsWindow(j.ventana) && !IsIconic(j.ventana) && GetWindowRect(j.ventana, out r) && Sirve(r)) {
                Rectangle b = Rectangle.FromLTRB(r.l, r.t, r.r, r.b), a = j.marco; bool va = a != b;
                // mover se sigue al instante; un tamaño nuevo, recién cuando queda quieto: al minimizar y volver pasa por medidas que no son
                if (va && a.Width > 0 && a.Size != b.Size) { if (j.otro != b) { j.otro = b; j.desde = DateTime.UtcNow; } va = DateTime.UtcNow - j.desde > TimeSpan.FromMilliseconds(350); }
                if (va) { j.marco = b; if (a.Width > 0) { quietaDesde = DateTime.UtcNow; foreach (IFija f in Fijas.Todas) if (f.Juego == j.clave) { int n = f.Id; f.Llevar(x => Acompaniar(n, x, a, b)); } } }
            }
            foreach (IFija f in new List<IFija>(Fijas.Todas)) {
                if (f.Juego != j.clave) continue;
                if (v) { Fijas.Sueltas.Remove(f.Id); if (Fijas.Ocultas.Remove(f.Id)) Fijas.Ver(f, true); }
                else if (!Fijas.Sueltas.Contains(f.Id) && f.Cara.Visible) { Fijas.Ocultas.Add(f.Id); Fijas.Ver(f, false); }
            }
        }
        // rápido solo mientras la ventana se está moviendo
        int ms = DateTime.UtcNow - quietaDesde < TimeSpan.FromMilliseconds(700) ? 15 : 250; if (sigue.Interval != ms) sigue.Interval = ms;
    }
    // minimizada, Windows deja la ventana en -32000 y de 160 x 28
    static bool Sirve(Rect r) { return r.l > -30000 && r.t > -30000 && r.r - r.l >= 400 && r.b - r.t >= 300; }
    // se calcula siempre desde donde lo dejó la persona, así al volver al tamaño de antes queda exacto
    class Lugar { public int id; public Rectangle puesto, de, marco; } readonly List<Lugar> lugares = new List<Lugar>();
    Point Acompaniar(int id, Rectangle r, Rectangle a, Rectangle b) {
        lugares.RemoveAll(x => !Fijas.Todas.Exists(f => f.Id == x.id)); Lugar l = lugares.Find(x => x.id == id && x.puesto == r);
        if (l == null) { lugares.RemoveAll(x => x.id == id && x.puesto.Size == r.Size); l = new Lugar { id = id, de = r, marco = a }; lugares.Add(l); }
        Point p = Fijas.Paso(l.marco, b)(l.de); l.puesto = new Rectangle(p, r.Size); return p;
    }
    bool EnVista(Partida j) {
        IntPtr h = j.ventana; int c; if (!IsWindow(h)) return true; if (IsIconic(h) || !IsWindowVisible(h) || DwmGetWindowAttribute(h, 14, out c, 4) == 0 && c != 0) return false;
        Rect g, r; if ((Programa.FrenteDePrueba ?? GetForegroundWindow()) == h || !GetWindowRect(h, out g)) return true; double area = Math.Max(1.0, (double)(g.r - g.l) * (g.b - g.t)); uint suyo, p; GetWindowThreadProcessId(h, out suyo);
        // una ventana común encima que lo cubre casi entero; las capas de avisos y los menús de Windows no cuentan
        IntPtr o = h; for (int i = 0; i < 300 && (o = GetWindow(o, 3)) != IntPtr.Zero; i++) {
            if (!IsWindowVisible(o) || IsIconic(o) || (GetWindowLong(o, -20) & 0x080000A8) != 0 || Mia(o) || !GetWindowRect(o, out r)) continue;
            double w = Math.Min(g.r, r.r) - Math.Max(g.l, r.l), a = Math.Min(g.b, r.b) - Math.Max(g.t, r.t); if (w <= 0 || a <= 0 || w * a < area * .9) continue;
            GetWindowThreadProcessId(o, out p); if (p == suyo || DwmGetWindowAttribute(o, 14, out c, 4) == 0 && c != 0) continue; return false;
        }
        return true;
    }
    // un juego maximizado o en ventana: por la carpeta donde lo instaló su tienda, o porque ya tiene cosas fijadas
    static readonly System.Text.RegularExpressions.Regex DeTienda = new System.Text.RegularExpressions.Regex(@"\\(steamapps\\common|Epic Games|XboxGames|GOG Games|GOG Galaxy\\Games|Riot Games|EA Games|Ubisoft Game Launcher\\games|Amazon Games\\Library)\\", System.Text.RegularExpressions.RegexOptions.IgnoreCase), NoEsJuego = new System.Text.RegularExpressions.Regex(@"\\Epic Games\\Launcher\\|\\Riot Client\\|(launcher|setup|install|crash|redist|editor|server|wallpaper)[^\\]*$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    public static bool RutaDeJuego(string ruta) { return DeTienda.IsMatch(ruta) && !NoEsJuego.IsMatch(ruta); }
    uint pidMirado; bool esDeJuego;
    bool EnVentana(IntPtr h) {
        Rect r; if (h == IntPtr.Zero || Mia(h) || EsEscritorio(h) || EsDePaso(h) || IsIconic(h) || !GetWindowRect(h, out r) || r.r - r.l < 800 || r.b - r.t < 560) return false;
        uint p; GetWindowThreadProcessId(h, out p); if (p == pidMirado) return esDeJuego; pidMirado = p; esDeJuego = false; string ruta = Ruta(p); if (ruta == "") return false;
        string n = System.Text.RegularExpressions.Regex.Replace(Path.GetFileNameWithoutExtension(ruta).ToLowerInvariant(), "[^a-z0-9_-]", ""); return esDeJuego = RutaDeJuego(ruta) || n != "" && Directory.Exists(Mesa(n));
    }
    static string Ruta(uint pid) { IntPtr q = OpenProcess(0x1000, false, pid); if (q == IntPtr.Zero) return ""; try { StringBuilder b = new StringBuilder(1024); int n = b.Capacity; return QueryFullProcessImageName(q, 0, b, ref n) ? b.ToString() : ""; } finally { CloseHandle(q); } }
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool b, uint p);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int f, StringBuilder b, ref int n);
    void PrepararPaginas() {
        if (Pagina.AlChat == null) { Pagina.AMod = HacerMod; Pagina.AlChat = Pegar; Pagina.Copiado = delegate { copiaPropia = DateTime.UtcNow.AddSeconds(2); }; }
        if (Pagina.Guardar == null) { string f = Path.Combine(datos, "pagina.txt"); try { if (File.Exists(f)) Pagina.Recuerdo = File.ReadAllText(f); } catch (IOException x) { Registrar(x); } Pagina.Error = Registrar; Pagina.Guardar = t => { Pagina.Recuerdo = t; try { Escribir("pagina.txt", Encoding.UTF8.GetBytes(t)); } catch (IOException x) { Registrar(x); } }; }
        if (Pagina.Descargan == null) { Pagina.Descargan = new HashSet<string>(StringComparer.OrdinalIgnoreCase); string f = Path.Combine(datos, "descargas.txt"); try { if (File.Exists(f)) foreach (string s in File.ReadAllLines(f)) if (s != "") Pagina.Descargan.Add(s); } catch (IOException x) { Registrar(x); } Pagina.GuardarDescargan = delegate { try { Escribir("descargas.txt", Encoding.UTF8.GetBytes(string.Join("\n", Pagina.Descargan))); } catch (IOException x) { Registrar(x); } }; }
        Pagina.SinAnuncios = general["anuncios"];
    }
    // borra sesiones, permisos y todo lo que las páginas guardaron
    async void CerrarSesiones() {
        foreach (List<Puesto> l in pendientes.Values) l.RemoveAll(p => p.tipo == "pagina"); foreach (Pagina p in new List<Pagina>(Pagina.Todas)) p.Cerrar(); mesaSucia = DateTime.UtcNow; string d = Path.Combine(datos, "pagina"); bool bien = !Directory.Exists(d);
        for (int i = 0; i < 12 && !bien; i++) { await Task.Delay(700); try { Directory.Delete(d, true); bien = true; } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        if (Pagina.Descargan != null) Pagina.Descargan.Clear(); try { File.Delete(Path.Combine(datos, "descargas.txt")); } catch (IOException) { } Mandar(new { op = "sesiones", bien = bien });
    }
}
