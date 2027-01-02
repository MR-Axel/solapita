// Mis juegos: cada juego con sus atajos y sus mods. Se agregan a mano, o de un toque si está abierto
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

class JuegoMio { public string id = "", nombre = "", clave = ""; } // clave: el programa, cuando se sabe
class Idea { public string nombre = "", pregunta = "", salida = "chat", base0 = ""; public ModJuego mod; }

partial class Solapita {
    List<JuegoMio> mios; readonly Dictionary<string, List<Idea>> ideas = new Dictionary<string, List<Idea>>(); string ideando = "", avisoIdeas = ""; string ArchivoMios { get { return Path.Combine(datos, "mis-juegos.json"); } }
    static string Liso(string s) { return Regex.Replace(Lanzador.Llana(s ?? ""), "[^a-z0-9]", ""); }
    // los atajos guardan pedazos de nombre separados por coma; se buscan en el programa y en el nombre del juego
    static bool Es(JuegoMio g, string t) { return t != "" && (g.clave != "" && g.clave.StartsWith(t) || Liso(g.nombre).Contains(t)); }
    static bool De(JuegoMio g, string juego) { foreach (string t in (juego ?? "").Split(',')) if (Es(g, t)) return true; return false; }
    static bool DelMod(JuegoMio g, string juego) { string a = Liso(juego), b = Liso(g.nombre); return a.Length > 2 && b.Length > 2 && (a.Contains(b) || b.Contains(a)); }
    bool Abierto(JuegoMio g) { return actual.pid != 0 && (g.clave != "" && g.clave == actual.clave || DelMod(g, actual.nombre)); }
    string JuegoDelMod(string f) { try { return ModJuego.Leer(File.ReadAllText(f, Encoding.UTF8)).juego; } catch (Exception) { return ""; } }
    List<string> ArchivosMods() { List<string> l = new List<string>(); foreach (string f in Directory.GetFiles(CarpetaMods, "*.json")) if (!Path.GetFileName(f).StartsWith("vivo-")) l.Add(f); return l; }
    void LeerMios() {
        if (mios != null) return; try { if (File.Exists(ArchivoMios)) mios = js.Deserialize<List<JuegoMio>>(File.ReadAllText(ArchivoMios)); } catch (Exception x) { Registrar(x); }
        if (mios != null) { mios.RemoveAll(g => g == null || string.IsNullOrEmpty(g.nombre) || !Regex.IsMatch(g.id ?? "", "^[a-z0-9]{1,40}$")); foreach (JuegoMio g in mios) g.clave = g.clave ?? ""; return; }
        // la primera vez: los que ya tenían una ficha, un mod o un atajo propio
        mios = new List<JuegoMio>(); foreach (string f in Directory.GetFiles(CarpetaJuegos, "*.json")) try { Ficha x = js.Deserialize<Ficha>(File.ReadAllText(f)); if (x != null && (x.ficha ?? "").Length > 20) Sumar(x.nombre, Path.GetFileNameWithoutExtension(f)); } catch (Exception x) { Registrar(x); }
        foreach (string f in ArchivosMods()) { string j = JuegoDelMod(f); if (j != "" && !mios.Exists(g => DelMod(g, j))) Sumar(j, ""); }
        foreach (Macro m in macros) if (m.juego != "" && m.juego.IndexOf(',') < 0 && m.id.Length == 32 && !mios.Exists(g => De(g, m.juego))) Sumar(m.juego, m.juego); GuardarMios();
    }
    JuegoMio Sumar(string nombre, string clave) {
        nombre = Corto(Regex.Replace(nombre ?? "", @"\s+", " ").Trim(), 60); if (Liso(nombre) == "") return null; JuegoMio g = mios.Find(x => clave != "" && x.clave == clave || Liso(x.nombre) == Liso(nombre)); if (g != null) { if (g.clave == "") g.clave = clave; return g; }
        if (mios.Count >= 200) return null; g = new JuegoMio { id = Guid.NewGuid().ToString("N"), nombre = nombre, clave = clave }; mios.Add(g); return g;
    }
    void GuardarMios() { Escribir("mis-juegos.json", Encoding.UTF8.GetBytes(js.Serialize(mios))); }
    // sin la IA también hay de dónde elegir: los de fábrica que sirven para casi cualquier juego
    List<Idea> IdeasDe(JuegoMio g) {
        List<Idea> l; if (ideas.TryGetValue(g.id, out l)) return l; l = new List<Idea>(); if (!macros.Exists(m => m.juego != "" && De(g, m.juego))) foreach (Macro m in DeFabrica()) if (Array.IndexOf(new[] { "elegir", "jugada", "economia" }, m.id) >= 0) l.Add(new Idea { nombre = m.nombre, pregunta = m.pregunta, salida = m.salida, base0 = m.id }); return ideas[g.id] = l;
    }
    object ListaJuegos() {
        LeerMios(); List<object> r = new List<object>(); Dictionary<string, string> mods = new Dictionary<string, string>(); foreach (string f in ArchivosMods()) mods[Path.GetFileName(f)] = JuegoDelMod(f); HashSet<string> con = new HashSet<string>();
        foreach (JuegoMio g0 in mios) { JuegoMio g = g0; List<string> suyos = new List<string>(); foreach (KeyValuePair<string, string> m in mods) if (DelMod(g, m.Value)) { suyos.Add(m.Key); con.Add(m.Key); } r.Add(new { id = g.id, nombre = g.nombre, abierto = Abierto(g), macros = macros.FindAll(m => m.juego != "" && De(g, m.juego)).ConvertAll(m => m.id), mods = suyos, ideas = IdeasDe(g).ConvertAll(i => (object)new { nombre = i.nombre, d = i.mod != null ? "" : i.pregunta, salida = i.mod != null ? "mod" : i.salida }), espera = ideando == g.id }); }
        List<string> sueltos = new List<string>(); foreach (string f in mods.Keys) if (!con.Contains(f)) sueltos.Add(f); return new { lista = r, sueltos = sueltos, abierto = actual.pid != 0 && !mios.Exists(Abierto) ? actual.nombre : "", aviso = avisoIdeas, ia = MotorLista() != "" };
    }
    string MotorLista() { string m = MotorIA(); return m == "" || Array.IndexOf(Webs, m) >= 0 || !IAs().ContainsKey(m) ? "" : m; }
    // los nombres de lo instalado en Steam, para completar al escribir. Solo salen del registro: no recorre discos
    static List<string> DeSteam() {
        SortedSet<string> l = new SortedSet<string>(StringComparer.CurrentCultureIgnoreCase); try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam\Apps")) if (k != null) foreach (string n in k.GetSubKeyNames()) using (RegistryKey a = k.OpenSubKey(n)) { string t = a == null ? null : a.GetValue("Name") as string; if (!string.IsNullOrEmpty(t) && a.GetValue("Installed") is int && (int)a.GetValue("Installed") == 1 && !Regex.IsMatch(t, "Redistributable|Steamworks|Proton|Runtime")) l.Add(t); } } catch (Exception) { } return new List<string>(l);
    }
    int TeclaLibre(JuegoMio g) { foreach (int n in new[] { 5, 6, 7, 8, 9 }) if (!macros.Exists(m => m.tecla == n && (m.juego == "" || De(g, m.juego)))) return n; return 0; }
    static string Propio0(JuegoMio g) { return g.clave != "" ? g.clave : Liso(g.nombre); }
    // un atajo que sirve para varios juegos se copia al cambiarlo en uno, así los demás no se enteran
    void Apartar(Macro m, JuegoMio g) { List<string> q = new List<string>(); foreach (string t in m.juego.Split(',')) if (t != "" && !Es(g, t)) q.Add(t); if (q.Count == 0) macros.Remove(m); else m.juego = string.Join(",", q); }
    bool TocoJuego(Dictionary<string, object> d) {
        LeerMacros(); LeerMios(); string que = T(d, "que"); JuegoMio g = mios.Find(x => x.id == T(d, "en")); int n; int.TryParse(T(d, "n"), out n); avisoIdeas = "";
        if (que == "nombres") { Mandar(new { op = "steam", lista = DeSteam() }); return true; }
        if (que == "jsuma") { bool ab = T(d, "nombre") == ""; if (ab && actual.pid == 0) return true; g = ab ? Sumar(actual.nombre, actual.clave) : Sumar(T(d, "nombre"), ""); if (g == null) return true; GuardarMios(); AvisarMacros(); Mandar(new { op = "juegomio", id = g.id }); return true; }
        if (g == null) return false;
        if (que == "jquita") { macros.RemoveAll(m => m.id.Length == 32 && m.juego.IndexOf(',') < 0 && De(g, m.juego)); mios.Remove(g); ideas.Remove(g.id); GuardarMios(); GuardarMacros(); return true; }
        if (que == "idear") { Idear(g); return true; }
        if (que == "idea") {
            List<Idea> l = IdeasDe(g); if (n < 0 || n >= l.Count) return true; Idea i = l[n]; l.RemoveAt(n); if (i.mod != null) { i.mod.juego = g.nombre; GuardarMod(i.mod); } else macros.Add(new Macro { id = Guid.NewGuid().ToString("N"), nombre = i.nombre, pregunta = i.pregunta, salida = i.salida, juego = Propio0(g), tecla = TeclaLibre(g) }); GuardarMacros(); return true;
        }
        return false;
    }
    const string SistemaIdeas = "Preparás ayudas para un juego de PC. La persona usa un programa que, al tocar una tecla, saca una captura de la pantalla y se la manda a una IA con una pregunta ya escrita. El programa solo mira la pantalla: nunca toca el juego.\nProponé 4 preguntas útiles y propias de ESTE juego, para momentos que se repiten y donde la captura alcanza para contestar, y una guía corta para tener fijada.\nSi no conocés bien el juego o puede haber cambiado, buscalo en la web antes de contestar. No inventes nombres ni números: si no estás seguro de un dato, no lo pongas.\nRespondé SOLO con un objeto JSON, sin texto antes ni después:\n{\"atajos\":[{\"nombre\":\"hasta 30 letras\",\"pregunta\":\"lo que se le pide a la IA, en primera persona, una a tres frases, aclarando qué tiene que mirar\",\"salida\":\"chat\"}],\"guia\":{\"nombre\":\"hasta 40 letras\",\"secciones\":[{\"titulo\":\"\",\"tildes\":true,\"items\":[{\"t\":\"hasta 90 letras\",\"d\":\"por qué, hasta 140\"}]}]}}\n\"salida\" es \"chat\" para una respuesta corta o \"lista\" si conviene una lista de pasos para ir tildando. La guía lleva entre 2 y 4 secciones y 20 renglones como mucho.";
    class RespuestaIdeas { public List<Idea> atajos = new List<Idea>(); public ModJuego guia; }
    async void Idear(JuegoMio g) {
        string motor = MotorLista(), exe; if (ideando != "" || motor == "" || !IAs().TryGetValue(motor, out exe)) return; if (listando != null) { avisoIdeas = Idi.T("Tu IA está ocupada con una lista. Probá en un momento."); AvisarMacros(); return; }
        ideando = g.id; AvisarMacros(); try {
            List<string> ya = macros.FindAll(m => m.juego == "" || De(g, m.juego)).ConvertAll(m => m.nombre); string r = await Consultar(motor, exe, Idi.Orden(SistemaIdeas), "Juego: " + g.nombre + "\nPreguntas que ya tiene: " + string.Join("; ", ya), null);
            int a = r.IndexOf('{'), b = r.LastIndexOf('}'); if (a < 0 || b <= a) throw new Exception("las ideas no vinieron en el formato pedido"); RespuestaIdeas x = js.Deserialize<RespuestaIdeas>(r.Substring(a, b - a + 1)); List<Idea> l = new List<Idea>();
            if (x.atajos != null) foreach (Idea i in x.atajos) if (i != null && l.Count < 6 && !string.IsNullOrWhiteSpace(i.nombre) && !string.IsNullOrWhiteSpace(i.pregunta)) l.Add(new Idea { nombre = Corto(i.nombre.Trim(), 40), pregunta = Corto(i.pregunta.Trim(), 1800), salida = i.salida == "lista" ? "lista" : "chat" });
            if (x.guia != null) try { ModJuego m = ModJuego.Leer(js.Serialize(x.guia)); m.juego = g.nombre; l.Add(new Idea { nombre = m.nombre, mod = m }); } catch (Exception k) { Registrar(k); } if (l.Count == 0) throw new Exception("la IA no propuso nada"); ideas[g.id] = l;
        } catch (Exception x) { Registrar(x); avisoIdeas = Idi.T("No pude armarlas. Probá de nuevo en un rato."); } finally { ideando = ""; if (!IsDisposed) AvisarMacros(); }
    }
}
