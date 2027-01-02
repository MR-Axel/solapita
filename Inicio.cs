// El menú de Inicio a gusto de cada uno: pestañas por categoría, orden, lo que no se quiere ver, y dónde va el botón
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

class MenuInicio {
    public class Oculto { public string k = "", n = ""; }
    public string abre = "inicio", orden = "nombre"; public bool recientes = true, nuevos = true, pestanas = true, cuadros = true;
    // cat: lo que se acomodó a mano. tapadas: pestañas apagadas. fila: el orden de las pestañas
    public List<Oculto> ocultos = new List<Oculto>(); public Dictionary<string, string> cat = new Dictionary<string, string>(); public List<string> propias = new List<string>(), tapadas = new List<string>(), fila = new List<string>();
    public static MenuInicio Actual = new MenuInicio(); public static Dictionary<string, int> Usos = new Dictionary<string, int>(); public static Action Cambio = delegate { }, Uso = delegate { };
    public static readonly string[][] Base = { new[] { "juegos", "Juegos" }, new[] { "internet", "Internet" }, new[] { "charla", "Comunicación" }, new[] { "trabajo", "Trabajo" }, new[] { "diseno", "Diseño" }, new[] { "musica", "Música y video" }, new[] { "codigo", "Programación" }, new[] { "sistema", "Sistema" }, new[] { "otros", "Otros" } };
    // por palabras del nombre o del identificador. Gana la primera que coincide
    static readonly string[][] Pistas = {
        new[] { "juegos", "steam", "epic games", "epicgames", "gog galaxy", "battle net", "ubisoft", "ea app", "ea desktop", "riot", "xbox", "minecraft", "roblox", "playnite", "itch", "gaming", "solitaire", "solitario", "league of legends", "valorant", "path of exile", "amazon games", "emulator", "retroarch", "dolphin", "geforce now" },
        new[] { "charla", "whatsapp", "telegram", "discord", "slack", "teams", "msteams", "zoom", "skype", "signal", "messenger", "outlook", "thunderbird", "mail", "correo", "windowscommunicationsapps", "phone link", "enlace movil", "yourphone", "people" },
        new[] { "internet", "chrome", "msedge", "microsoft edge", "firefox", "brave", "opera", "vivaldi", "tor browser", "arc", "filezilla", "qbittorrent", "utorrent", "transmission", "google drive", "googledrivefs", "dropbox", "onedrive", "mega", "anydesk", "teamviewer", "remote desktop", "escritorio remoto", "tailscale", "vpn", "chatgpt", "claude", "gemini", "perplexity", "copilot" },
        new[] { "codigo", "visual studio", "visualstudio", "vscode", "cursor", "windsurf", "antigravity", "codex", "git", "github", "docker", "python", "idle", "node", "jetbrains", "pycharm", "intellij", "webstorm", "rider", "android studio", "postman", "insomnia", "dbeaver", "mysql", "pgadmin", "sublime", "notepad++", "powershell", "terminal", "windowsterminal", "windows subsystem", "wsl", "ubuntu", "putty", "winscp", "unity", "unreal", "godot", "orca", "developer" },
        new[] { "diseno", "photoshop", "illustrator", "indesign", "lightroom", "figma", "canva", "gimp", "inkscape", "krita", "blender", "paint", "affinity", "coreldraw", "sketchup", "autocad", "fusion", "aseprite", "photos", "fotos", "imagenes", "screensketch", "recortes", "snipping", "lightshot", "sharex", "printer 3d", "cura", "bambu", "premiere", "after effects", "davinci", "capcut", "clipchamp" },
        new[] { "musica", "spotify", "youtube", "music", "musica", "vlc", "media player", "reproductor", "netflix", "prime video", "primevideo", "disney", "hbo", "max", "twitch", "audacity", "obs", "winamp", "foobar", "itunes", "apple tv", "deezer", "tidal", "kodi", "plex", "stremio", "mpc", "zunevideo", "zunemusic", "peliculas", "sound recorder", "soundrecorder", "grabadora", "reaper", "ableton", "fl studio" },
        new[] { "trabajo", "word", "winword", "excel", "powerpoint", "powerpnt", "onenote", "access", "publisher", "office", "microsoft 365", "libreoffice", "openoffice", "acrobat", "pdf", "foxit", "sumatra", "notion", "obsidian", "evernote", "todo", "to do", "todos", "trello", "asana", "calendar", "calendario", "notepad", "windowsnotepad", "bloc de notas", "sticky", "notas", "calculator", "calculadora", "windowscalculator", "kindle", "calibre", "google docs", "google sheets", "google slides", "wordpad" },
        new[] { "sistema", "microsoft windows", "immersivecontrolpanel", "settings", "configuracion", "ajustes", "panel de control", "control panel", "administrador", "administrative", "task manager", "explorador", "file explorer", "seguridad", "security", "sechealthui", "nvidia", "amd", "radeon", "intel", "realtek", "logitech", "razer", "corsair", "armoury", "msi", "gigabyte", "asus", "samsung", "driver", "winrar", "7 zip", "7zip", "ccleaner", "revo", "everything", "powertoys", "cpu z", "gpu z", "hwinfo", "hwmonitor", "crystaldisk", "rufus", "ventoy", "uninstall", "desinstalar", "desinstalador", "windowsstore", "microsoft store", "get help", "obtener ayuda", "gethelp", "getstarted", "feedback", "windowsfeedbackhub", "alarms", "windowsalarms", "reloj", "camera", "windowscamera", "quick assist", "magnifier", "lupa", "narrator", "odbc", "services", "servicios", "solapita" } };
    // herramientas que se venden en Steam y no son juegos
    static readonly string[] Steam = { "Aseprite", "Blender", "Krita", "Godot", "GameMaker", "RPG Maker", "Wallpaper Engine", "Soundpad", "OBS" };
    static readonly Regex Raro = new Regex("[^a-z0-9+]+");
    public static bool EsJuego(string id) { return Regex.IsMatch(id, @"^(steam://rungameid/|com\.epicgames\.launcher://|uplay://launch|goggalaxy://)", RegexOptions.IgnoreCase); }
    static readonly Dictionary<string, string> sabidas = new Dictionary<string, string>();
    public static string Sola(string n, string id) {
        string k = n + "|" + id, r; if (sabidas.TryGetValue(k, out r)) return r; string bajo = id.ToLowerInvariant(); string her = Array.Find(Steam, x => n.StartsWith(x, StringComparison.OrdinalIgnoreCase)); if (her != null) r = her == "Wallpaper Engine" ? "sistema" : her == "Soundpad" || her == "OBS" ? "musica" : her == "Godot" || her == "GameMaker" || her == "RPG Maker" ? "codigo" : "diseno"; else if (EsJuego(id) || bajo.Contains("steamapps") || bajo.Contains(@"\epic games\")) r = "juegos"; else {
            // el nombre pesa más que el identificador, que a veces trae la carpeta del fabricante
            foreach (string t in new[] { Lanzador.Llana(n), Lanzador.Llana(id) }) { string s = " " + Raro.Replace(t, " ").Trim() + " "; foreach (string[] p in Pistas) { for (int i = 1; i < p.Length && r == null; i++) if (s.Contains(" " + p[i] + " ")) r = p[0]; if (r != null) break; } if (r != null) break; }
        } return sabidas[k] = r ?? (bajo.StartsWith("microsoft.windows.") || bajo.StartsWith("{1ac14e77") || bajo.StartsWith("{f38bf404") ? "sistema" : "otros");
    }
    public string De(string n, string id) { string c; return cat.TryGetValue(id, out c) && Existe(c) ? c : Sola(n, id); }
    public bool Existe(string k) { return propias.Contains(k) || Array.Exists(Base, b => b[0] == k); }
    public static string Nombre(string k) { foreach (string[] b in Base) if (b[0] == k) return Idi.T(b[1]); return k; }
    public List<string> Todas() { List<string> r = new List<string>(); foreach (string k in fila) if (Existe(k) && !r.Contains(k)) r.Add(k); foreach (string k in propias) if (!r.Contains(k)) r.Add(k); foreach (string[] b in Base) if (!r.Contains(b[0])) r.Add(b[0]); return r; }
    public bool Tapa(string k) { if (k == "") return false; return ocultos.Exists(o => string.Equals(o.k, k, StringComparison.OrdinalIgnoreCase)); }
    public void Esconder(string k, string n) { if (k != "" && !Tapa(k) && ocultos.Count < 500) { ocultos.Add(new Oculto { k = k, n = n }); Cambio(); } }
    public string Nueva(string n) { n = Regex.Replace(n ?? "", @"[\p{C},]", "").Trim(); if (n.Length > 22) n = n.Substring(0, 22).Trim(); if (n == "") return ""; foreach (string k in Todas()) if (Lanzador.Llana(Nombre(k)) == Lanzador.Llana(n)) return k; if (propias.Count >= 20) return ""; propias.Add(n); fila = Todas(); fila.Remove(n); fila.Insert(0, n); return n; }
    public static int Veces(string id) { int n; return Usos.TryGetValue(id, out n) ? n : 0; }
    // lo que llega de un archivo puede venir incompleto o de otra versión
    public MenuInicio Sano() {
        if (ocultos == null) ocultos = new List<Oculto>(); ocultos.RemoveAll(o => o == null || string.IsNullOrEmpty(o.k)); if (cat == null) cat = new Dictionary<string, string>(); if (propias == null) propias = new List<string>(); propias.RemoveAll(string.IsNullOrEmpty); if (tapadas == null) tapadas = new List<string>(); if (fila == null) fila = new List<string>();
        if (abre != "todos") abre = "inicio"; if (orden != "uso" && orden != "nuevo") orden = "nombre"; return this;
    }
}

partial class Solapita {
    string ArchivoMenu { get { return Path.Combine(datos, "menu.json"); } } string ArchivoUsos { get { return Path.Combine(datos, "usos.json"); } }
    void LeerMenu() {
        try { MenuInicio.Actual = (File.Exists(ArchivoMenu) ? js.Deserialize<MenuInicio>(File.ReadAllText(ArchivoMenu)) ?? new MenuInicio() : new MenuInicio()).Sano(); } catch (Exception x) { Registrar(x); MenuInicio.Actual = new MenuInicio(); }
        try { if (File.Exists(ArchivoUsos)) MenuInicio.Usos = js.Deserialize<Dictionary<string, int>>(File.ReadAllText(ArchivoUsos)) ?? new Dictionary<string, int>(); } catch (Exception x) { Registrar(x); }
        MenuInicio.Cambio = delegate { Escribir("menu.json", Encoding.UTF8.GetBytes(js.Serialize(MenuInicio.Actual))); AvisarMenu(); }; MenuInicio.Uso = delegate { Escribir("usos.json", Encoding.UTF8.GetBytes(js.Serialize(MenuInicio.Usos))); };
    }
    void AvisarMenu() {
        if (inf == null) return; MenuInicio m = MenuInicio.Actual; Dictionary<string, int> n = Lanzador.PorCategoria(); List<object> c = new List<object>(); foreach (string k in m.Todas()) { int q; n.TryGetValue(k, out q); if (q > 0 || m.propias.Contains(k)) c.Add(new { k = k, n = MenuInicio.Nombre(k), q = q, si = !m.tapadas.Contains(k), propia = m.propias.Contains(k) }); }
        Mandar(new { op = "menu", abre = m.abre, orden = m.orden, recientes = m.recientes, nuevos = m.nuevos, pestanas = m.pestanas, cuadros = m.cuadros, cats = c, ocultos = m.ocultos });
    }
    void TocoMenu(Dictionary<string, object> d) {
        MenuInicio m = MenuInicio.Actual; string k = T(d, "k"), v = T(d, "v"); bool si = v == "True"; switch (k) {
            case "pide": Lanzador.Leer(Registrar); AvisarMenu(); return; case "abre": m.abre = v; break; case "orden": m.orden = v; break; case "recientes": m.recientes = si; break; case "nuevos": m.nuevos = si; break; case "pestanas": m.pestanas = si; break; case "cuadros": m.cuadros = si; break;
            case "cat": { string c = T(d, "c"); if (!m.Existe(c)) return; m.tapadas.Remove(c); if (!si) m.tapadas.Add(c); break; }
            case "fila": m.fila = new List<string>(v.Split(',')); m.fila = m.Todas(); break; case "nueva": if (m.Nueva(v) == "") return; break;
            case "borra": if (!m.propias.Remove(v)) return; m.fila.Remove(v); m.tapadas.Remove(v); foreach (string x in new List<string>(m.cat.Keys)) if (m.cat[x] == v) m.cat.Remove(x); break;
            case "muestra": if (v == "todo") m.ocultos.Clear(); else m.ocultos.RemoveAll(o => o.k == v); break; default: return;
        } m.Sano(); MenuInicio.Cambio();
    }

    // ---- sin la barra inferior, lo que iba ahí pasa a la superior o al panel
    bool SinInf { get { return inf != null && !general["abajo"]; } }
    List<Inferior> Todas { get { List<Inferior> l = new List<Inferior>(); if (inf != null) l.Add(inf); if (tope != null) l.Add(tope); return l; } }
    static bool EnPanel(string k) { return Llaves.ContainsKey(k) || k == "inicio" || k == "buscar"; }
    bool ProgsPanel { get { string v; if (inf == null || !dondes.TryGetValue("programas", out v) || v == "auto") return SinInf; return v == "costado"; } }

    // ---- la parte del panel con Inicio, Buscar y los programas
    string progsDicho = ""; readonly HashSet<string> progsIc = new HashSet<string>(); float pieY;
    void OlvidarProgs() { progsDicho = ""; progsIc.Clear(); }
    void AvisarProgs() {
        if (!lista) return; bool ini = inf != null && EnCual("inicio") == "costado", bus = inf != null && EnCual("buscar") == "costado", pro = ProgsPanel; List<Inferior.Grupo> l = pro ? inf.Sueltos() : new List<Inferior.Grupo>();
        StringBuilder s = new StringBuilder().Append(ini).Append(bus).Append(pro).Append(logo); foreach (Inferior.Grupo g in l) s.Append('|').Append(Inferior.ClaveDe(g)).Append(g.n).Append(g.v.Count).Append(g.Tiene(inf.Activa)); if (s.ToString() == progsDicho) return; progsDicho = s.ToString();
        List<object> r = new List<object>(); foreach (Inferior.Grupo g in l) { string k = Inferior.ClaveDe(g), ic = ""; if (progsIc.Add(k)) { Bitmap b = inf.Icono(g); if (b != null) using (MemoryStream m = new MemoryStream()) { b.Save(m, System.Drawing.Imaging.ImageFormat.Png); ic = "data:image/png;base64," + Convert.ToBase64String(m.ToArray()); } } r.Add(new { k = k, n = g.n, v = g.v.Count, a = g.Tiene(inf.Activa), ic = ic }); }
        string im = ""; if (ini && logo == "imagen") try { im = "data:image/png;base64," + Convert.ToBase64String(File.ReadAllBytes(ArchivoLogo)); } catch (IOException x) { Registrar(x); }
        Mandar(new { op = "progs", inicio = ini, buscar = bus, ve = pro, logo = logo, im = im, l = r });
    }
    void TocoProg(Dictionary<string, object> m) {
        if (inf == null) return; string k = T(m, "k"), q = T(m, "q"); if (q == "inicio" || q == "buscar") { float y; if (float.TryParse(T(m, "y"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out y)) pieY = Math.Max(0, Math.Min(1, y)); toco = null; TocoInferior(q, Cursor.Position); return; }
        if (callada) { Mandar(new { op = "jtoco", q = "prog;" + q }); return; } Inferior.Grupo g = inf.Sueltos().Find(x => Inferior.ClaveDe(x) == k); if (g != null) inf.TocarSuelto(g, q, Cursor.Position); Enseguida();
    }
    // al lado del panel y a la altura del botón. Si el panel está guardado, contra su borde
    Rectangle JuntoAlPanel(int w, int h) {
        float e = Escala(); Rectangle z = Screen.PrimaryScreen.Bounds; z.X += Programa.Corrida; int m = (int)(8 * e); bool ve = Visible && !yendose && !chat && !escondida; int x = ve ? Izq ? Right + m : Left - w - m : Izq ? z.Left + m : z.Right - w - m, y = ve ? Top + (int)(pieY * Height) : z.Top + (int)(60 * e);
        return new Rectangle(Math.Max(z.Left + m, Math.Min(x, z.Right - w - m)), Math.Max(z.Top + m, Math.Min(y, z.Bottom - h - m)), w, h);
    }
}
