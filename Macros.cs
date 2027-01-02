// Preguntas guardadas: un toque o una tecla sacan la captura de una zona y se la mandan a la IA. La respuesta va al chat, o arma una lista que queda fijada
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

class Macro { public string id = "", nombre = "", pregunta = "", juego = ""; public double[] zona = new double[0]; public int minutos, tecla; public string salida = "chat"; /* chat, lista o accion */ public bool lista { get { return salida == "lista"; } } }

partial class Solapita {
    List<Macro> macros; readonly HashSet<int> teclasMacro = new HashSet<int>(); const int DesdeMacros = 200; Process listando; string ArchivoMacros { get { return Path.Combine(datos, "macros.json"); } }
    static List<Macro> DeFabrica() {
        return new List<Macro> {
            new Macro { id = "comparar", nombre = Idi.T("Comparar objetos"), tecla = 1, juego = "", salida = "chat", pregunta = Idi.T("Compará los objetos que se ven y decime cuál le conviene a mi personaje.") + "\n" + Comparacion },
            new Macro { id = "ahora", nombre = Idi.T("¿Qué hago ahora?"), tecla = 2, juego = "", salida = "chat", pregunta = Idi.T("Mirá la pantalla y decime qué me conviene hacer ahora, en tres pasos cortos como mucho.") },
            new Macro { id = "objetivos", nombre = Idi.T("Lista de objetivos"), tecla = 3, juego = "", salida = "lista", pregunta = Idi.T("Armá la lista de lo próximo que tengo que hacer para avanzar, en orden, según lo que se ve y mi ficha.") },
            new Macro { id = "build", nombre = Idi.T("Ficha de mi build"), tecla = 5, juego = "pathofexile", salida = "accion", pregunta = Idi.T("Mirá mi personaje y dejame fijada una lista para consultar, sin tildes: qué atributos busco en cada parte del equipo, cuáles no me sirven y qué me falta mejorar primero.") },
            new Macro { id = "buscar", nombre = Idi.T("Búsqueda para la tienda"), tecla = 6, juego = "pathofexile", salida = "accion", pregunta = Idi.T("Según mi build, armá un texto para el cuadro de búsqueda del juego que resalte los objetos que me sirven, en el idioma del juego que se ve, y dejámelo copiado. Explicá en una línea qué resalta.") },
            new Macro { id = "items", nombre = Idi.T("Revisar mis ítems"), tecla = 5, juego = "dota", salida = "chat", pregunta = Idi.T("Mirá mi héroe, mis ítems y los de los enemigos que se vean. Decime si voy bien, qué cambiarías y por qué, en pocas líneas.") },
            new Macro { id = "compras", nombre = Idi.T("Plan de compras"), tecla = 6, juego = "dota", salida = "lista", pregunta = Idi.T("Armá el orden de compra de ítems para mi héroe en esta partida, según mi equipo y los enemigos, con el motivo de cada uno. Primera sección: lo próximo. Segunda: más adelante. Tercera: si pasa tal cosa, tal ítem.") },
            new Macro { id = "mano", nombre = Idi.T("¿Qué mano juego?"), tecla = 5, juego = "balatro", salida = "chat", pregunta = Idi.T("Mirá mis cartas, mis comodines y los puntos que faltan. Decime qué cartas jugar o descartar, y cuántos puntos da aproximadamente.") },
            new Macro { id = "tienda", nombre = Idi.T("¿Qué compro?"), tecla = 6, juego = "balatro", salida = "chat", pregunta = Idi.T("Mirá la tienda, mi plata y mis comodines. Decime qué comprar, qué vender y si conviene guardar para el interés.") },
            new Macro { id = "elegir", nombre = Idi.T("¿Cuál elijo?"), tecla = 5, juego = "deadcells,9kings,skul,isaac,peglin,slay,hades,vampire,keepers", salida = "chat", pregunta = Idi.T("Mirá las opciones que me ofrecen y lo que ya tengo. Decime cuál elegir para esta partida y por qué, en dos frases.") },
            new Macro { id = "jugada", nombre = Idi.T("Mejor jugada"), tecla = 5, juego = "terraforming,everdell,dune,wingspan,scythe,root,sagrada,munchkin,calico", salida = "chat", pregunta = Idi.T("Mirá el tablero, mis cartas y mis recursos. Decime las dos mejores jugadas de este turno, en orden, con el motivo.") },
            new Macro { id = "puntos", nombre = Idi.T("Plan de la partida"), tecla = 6, juego = "terraforming,everdell,dune,wingspan,scythe,root,sagrada,munchkin,calico", salida = "lista", pregunta = Idi.T("Según el tablero y mis cartas, armá el plan para sumar más puntos: qué hacer en los próximos turnos y qué no perder de vista de los rivales.") },
            new Macro { id = "economia", nombre = Idi.T("Revisar mi economía"), tecla = 5, juego = "northgard,frostpunk,billions,tropico,civilization,anno", salida = "chat", pregunta = Idi.T("Mirá mis recursos, mi gente y mis edificios. Decime qué me está frenando y qué construir o cambiar primero.") },
            new Macro { id = "proximos", nombre = Idi.T("Plan de los próximos minutos"), tecla = 6, juego = "northgard,frostpunk,billions,tropico,civilization,anno", salida = "lista", pregunta = Idi.T("Armá la lista de lo que tengo que construir, investigar y preparar en los próximos minutos, en orden.") },
            new Macro { id = "buceo", nombre = Idi.T("Qué pescar y mejorar"), tecla = 5, juego = "dave", salida = "lista", pregunta = Idi.T("Según lo que se ve, armá la lista de lo que me conviene pescar, juntar y mejorar en el próximo buceo.") }
        };
    }
    const string Comparacion = "Formato: primera línea, el nombre del que conviene en negrita y el motivo en una frase. Después una tabla de dos columnas, Atributo y Cambio, con una fila por cada atributo distinto: qué gano o pierdo si paso del que tengo puesto al otro. Empezá cada cambio con + si gano o con - si pierdo, y los valores de antes y después entre paréntesis si se ven los dos. Primero lo que más pesa para mi build. Si no se ve cuál tengo puesto, aclaralo en una línea.";
    void LeerMacros() { if (macros != null) return; try { if (File.Exists(ArchivoMacros)) macros = js.Deserialize<List<Macro>>(File.ReadAllText(ArchivoMacros)); } catch (Exception x) { Registrar(x); } if (macros == null) macros = DeFabrica(); macros.RemoveAll(m => m == null || string.IsNullOrEmpty(m.id) || !Regex.IsMatch(m.id, "^[a-z0-9]{1,40}$")); foreach (Macro m in macros) { m.zona = Zona(m.zona); m.juego = m.juego ?? ""; m.pregunta = m.pregunta ?? ""; m.nombre = m.nombre ?? ""; if (m.salida != "lista" && m.salida != "accion") m.salida = "chat"; if (Array.IndexOf(Teclas, m.tecla) < 0) m.tecla = 0; } }
    static double[] Zona(double[] z) { return z != null && z.Length == 4 && z[0] >= 0 && z[1] >= 0 && z[2] > .01 && z[3] > .01 && z[0] + z[2] <= 1.001 && z[1] + z[3] <= 1.001 ? z : new double[0]; }
    void GuardarMacros() { Escribir("macros.json", Encoding.UTF8.GetBytes(js.Serialize(macros))); AvisarMacros(); miradaMacros = DateTime.MinValue; }
    // juego puede tener varios nombres separados por coma: se buscan en el programa y en el título de la ventana
    bool Vale(Macro m) { if (m.juego == "") return true; if (actual.pid == 0) return false; string n = Regex.Replace(Lanzador.Llana(actual.nombre), "[^a-z0-9]", ""); foreach (string j in m.juego.Split(',')) if (j != "" && (actual.clave.StartsWith(j) || n.Contains(j))) return true; return false; }
    // sin F4: si se escapa el Ctrl, Alt+F4 cierra el juego
    static readonly int[] Teclas = { 1, 2, 3, 5, 6, 7, 8, 9 };
    void AvisarMacros() { LeerMacros(); Mandar(new { op = "macros", combo = "Ctrl+Alt+F", clave = actual.pid != 0 ? actual.clave : "", juego = actual.pid != 0 ? actual.nombre : "", juegos = ListaJuegos(), lista = macros.ConvertAll(m => (object)new { id = m.id, nombre = m.nombre, pregunta = m.pregunta, juego = m.juego, zona = m.zona.Length == 4, salida = m.salida, lista = m.lista, minutos = m.minutos, tecla = m.tecla, vale = Vale(m) }) }); }

    // las teclas se piden solo con un juego abierto, y solo las que se usan en ese juego
    DateTime miradaMacros; string macrosPara = "";
    void PulsoMacros() {
        if (DateTime.UtcNow < miradaMacros) return; miradaMacros = DateTime.UtcNow.AddSeconds(1); LeerMacros(); bool va = general["juego"] && actual.pid != 0; string para = va ? actual.clave : ""; if (para != macrosPara) { macrosPara = para; AvisarMacros(); }
        foreach (int n in Teclas) { bool hay = va && macros.Exists(m => m.tecla == n && Vale(m)); if (hay == teclasMacro.Contains(n)) continue; if (!hay) { teclasMacro.Remove(n); UnregisterHotKey(Handle, DesdeMacros + n); } else { teclasMacro.Add(n); if (!RegisterHotKey(Handle, DesdeMacros + n, callada ? 0x4007u : 0x4003u, (uint)(0x6F + n))) Registrar(new Exception("Ctrl+Alt+F" + n + " ya lo usa otro programa")); } }
        // listas que se actualizan solas: solo con el juego adelante, y de a una
        if (va && listando == null && JuegoAdelante) foreach (VentanaMod v in VentanaMod.Todas) { Macro m = macros.Find(x => x.id == v.Vivo); if (m != null && v.Minutos != m.minutos) { v.Minutos = m.minutos; v.Invalidate(); } if (m == null || m.minutos <= 0 || v.Minimizada || v.Ocupado || DateTime.UtcNow - v.Ultima < TimeSpan.FromMinutes(m.minutos)) continue; PedirLista(m, false); break; }
    }
    void TeclaMacro(int n) { LeerMacros(); Macro m = macros.Find(x => x.tecla == n && x.juego != "" && Vale(x)) ?? macros.Find(x => x.tecla == n && Vale(x)); if (m != null) Correr(m); }
    void Correr(Macro m) {
        if (!general["juego"]) return; Partida j = JuegoActivo(); if (j != null && j != actual) { Cortar(); actual = j; }
        if (m.lista) { PedirLista(m, false); return; } if (ia != null || leyendo) { if (!chat) AbrirChat(j); return; }
        Capturar(m.zona); if (!chat) AbrirChat(j); else MandarJuego(); string motor = MotorIA(); if (motor != "" && Array.IndexOf(Webs, motor) < 0) Mandar(new { op = "jmacro", t = m.nombre, mini = actual.mini }); Preguntar(m.pregunta + (m.salida == "accion" ? "\nDejá hecho lo pedido con la línea ACCION que corresponda." : ""), actual.captura != null, "", false, m.nombre, m.salida == "accion");
    }
    void TocoMacro(Dictionary<string, object> d) {
        LeerMacros(); string id = T(d, "id"), que = T(d, "que"); Macro m = macros.Find(x => x.id == id); if (que == "pide") { AvisarMacros(); return; } if (TocoJuego(d)) return; JuegoMio en = mios.Find(x => x.id == T(d, "en"));
        if (que == "corre" && m != null) { if (JuegoAdelante || JuegoAqui || callada) Correr(m); else Mandar(new { op = "javiso", texto = Idi.T("Volvé al juego para usar esta pregunta.") }); }
        else if (que == "zona" && m != null) ElegirZona(m);
        else if (que == "todo" && m != null) { m.zona = new double[0]; GuardarMacros(); }
        else if (que == "borra" && m != null) { if (en != null) Apartar(m, en); else macros.Remove(m); GuardarMacros(); }
        else if (que == "guarda") {
            string n = T(d, "nombre").Trim(), p = T(d, "pregunta").Trim(); if (n == "" || p == "") return; if (m != null && en != null && m.juego.IndexOf(',') >= 0) { double[] z = m.zona; int mi = m.minutos; Apartar(m, en); m = new Macro { id = Guid.NewGuid().ToString("N"), zona = z, minutos = mi }; macros.Add(m); } if (m == null) { if (macros.Count >= 400) return; m = new Macro { id = Guid.NewGuid().ToString("N") }; macros.Add(m); }
            m.nombre = Corto(n, 40); m.pregunta = Corto(p, 1800); m.salida = T(d, "salida") == "lista" || T(d, "salida") == "accion" ? T(d, "salida") : "chat"; if (en != null) { if (!De(en, m.juego)) m.juego = Propio0(en); } else if (T(d, "en") == "todos") m.juego = ""; else m.juego = Regex.Replace(T(d, "juego").ToLowerInvariant(), "[^a-z0-9_,-]", ""); int t; m.tecla = int.TryParse(T(d, "tecla"), out t) && Array.IndexOf(Teclas, t) >= 0 ? t : 0; GuardarMacros();
        }
    }
    // la zona se guarda en proporción de la pantalla: sirve igual con otra resolución
    void ElegirZona(Macro m) {
        if (Recorte.Abierto != null) { Recorte.Abierto.Close(); return; } try {
            Rectangle s = Screen.PrimaryScreen.Bounds; Bitmap b = Sacar(new double[0], false); Recorte r = new Recorte(b, false, null) { Zona = z => BeginInvoke((Action)delegate { m.zona = Zona(new[] { z.X / (double)s.Width, z.Y / (double)s.Height, z.Width / (double)s.Width, z.Height / (double)s.Height }); GuardarMacros(); }) }; r.Show(); r.Encima();
        } catch (Exception x) { Registrar(x); }
    }

    // ---- listas vivas
    const string FormaLista = "Respondé SOLO con un objeto JSON, sin texto antes ni después, con esta forma:\n{\"consejo\":\"una o dos frases: cómo viene la partida y qué hacer ya\",\"secciones\":[{\"titulo\":\"Ahora\",\"items\":[{\"t\":\"qué hacer o comprar\",\"d\":\"por qué, corto\"}]}]}\nEntre 1 y 4 secciones y 14 renglones en total como mucho, en el orden en que conviene hacerlos. \"t\" de hasta 60 letras y \"d\" de hasta 110.\nSi viene una lista anterior, es la que la persona está siguiendo: dejá los renglones hechos tal cual, mantené el mismo texto en los que siguen valiendo, y cambiá, sacá o agregá solo lo que la partida pida ahora.";
    string ArchivoLista(Macro m) { return "vivo-" + m.id + ".json"; }
    async void PedirLista(Macro m, bool nueva) {
        string motor = MotorIA(), exe; if (motor == "" || Array.IndexOf(Webs, motor) >= 0 || !IAs().TryGetValue(motor, out exe)) { new Cartel(Idi.T("Falta una IA instalada"), Idi.T("Las listas usan Claude Code, Codex o Antigravity"), "", 12, null).Show(); return; }
        PrepararMods(); string f = ArchivoLista(m), camino = Path.Combine(CarpetaMods, f); VentanaMod v = VentanaMod.Todas.Find(x => x.Archivo == f); if (v != null && v.Ocupado || listando != null || m == null) return; byte[] foto = null;
        try { using (Bitmap b = Sacar(m.zona, true)) if (b != null) foto = Achicar(b, 1568, 84); } catch (Exception x) { Registrar(x); }
        if (v == null || nueva) {
            string marcas = Path.Combine(CarpetaMods, Path.GetFileNameWithoutExtension(f) + ".hecho"); try { File.Delete(marcas); } catch (IOException) { }
            ModJuego espera = new ModJuego { nombre = m.nombre, juego = actual.nombre, secciones = new List<ModSeccion> { new ModSeccion { titulo = Idi.T("Un momento"), tildes = false, items = new List<ModItem> { new ModItem { t = Idi.T("Estoy mirando la partida y armando la lista.") } } } } };
            File.WriteAllText(camino, js.Serialize(espera), new UTF8Encoding(false)); if (v != null) v.Cambiar(espera, true); else { AbrirMod(f); v = VentanaMod.Todas.Find(x => x.Archivo == f); if (v == null) return; } nueva = true;
        }
        v.Ocupado = true; v.Minutos = m.minutos; v.Nota = ""; v.Invalidate(); Partida j = actual; string antes = nueva ? "" : v.Texto();
        string texto = (j.pid != 0 ? "Juego: " + j.nombre + "\n" : "") + (j.ficha == "" ? "" : "Ficha de la partida: " + j.ficha + "\n") + (antes == "" ? "" : "Lista anterior:\n" + Corto(antes, 5000) + "\n") + "\nPedido: " + m.pregunta; string r = "";
        try { r = await Consultar(motor, exe, Idi.Orden(Sistema.Substring(0, Sistema.IndexOf("Terminá siempre"))) + "\n\n" + FormaLista + (Idi.Codigo == "es" ? "" : "\n\nEscribí los textos en " + (Idi.Codigo == "en" ? "inglés" : "portugués de Brasil") + "."), texto, foto); } catch (Exception x) { Registrar(x); }
        if (v.IsDisposed) return; v.Ocupado = false; v.Ultima = DateTime.UtcNow;
        try { ModJuego n = ArmarLista(r, m, j); v.Cambiar(n, false); File.WriteAllText(camino, js.Serialize(v.Ahora), new UTF8Encoding(false)); } catch (Exception x) { Registrar(x); v.Nota = Idi.T("No se pudo actualizar. Probá de nuevo"); v.Invalidate(); }
    }
    class Respuesta { public string consejo = ""; public List<ModSeccion> secciones = new List<ModSeccion>(); }
    ModJuego ArmarLista(string r, Macro m, Partida j) {
        int a = r.IndexOf('{'), b = r.LastIndexOf('}'); if (a < 0 || b <= a) throw new Exception("la lista no vino en el formato pedido"); Respuesta x = js.Deserialize<Respuesta>(r.Substring(a, b - a + 1)); if (x == null || x.secciones == null || x.secciones.Count == 0) throw new Exception("la lista vino vacía"); foreach (ModSeccion s in x.secciones) if (s != null) s.tildes = true;
        if (!string.IsNullOrWhiteSpace(x.consejo)) x.secciones.Insert(0, new ModSeccion { titulo = Idi.T("Consejo"), tildes = false, items = new List<ModItem> { new ModItem { t = x.consejo } } });
        return ModJuego.Leer(js.Serialize(new ModJuego { nombre = m.nombre, juego = j.nombre, secciones = x.secciones }));
    }
    // una consulta aparte del chat, sin mostrar el avance
    async Task<string> Consultar(string m, string exe, string sistema, string texto, byte[] foto) {
        string carpeta = Path.Combine(CarpetaJuegos, "temporal"); Directory.CreateDirectory(carpeta); string f = Path.Combine(carpeta, "lista.jpg"), ar; byte[] entrada = new byte[0];
        if (m == "claude") { ar = "-p --model " + ModeloClaude() + " --tools WebSearch,WebFetch --allowedTools WebSearch,WebFetch --strict-mcp-config --setting-sources \"\" --no-session-persistence --system-prompt " + Arg(sistema) + " --input-format stream-json --output-format stream-json --verbose"; List<object> c = new List<object>(); if (foto != null) { c.Add(new { type = "text", text = "Captura del juego:" }); c.Add(Foto(foto)); } c.Add(new { type = "text", text = texto }); entrada = Encoding.UTF8.GetBytes(js.Serialize(new { type = "user", message = new { role = "user", content = c } }) + "\n"); }
        else if (m == "codex") { if (foto != null) File.WriteAllBytes(f, foto); ar = "exec --skip-git-repo-check --ephemeral --ignore-user-config --ignore-rules -s read-only --color never -c features.shell_tool=false -c features.unified_exec=false -c model_reasoning_effort=low -c web_search=live" + (foto == null ? "" : " -i " + Arg(f)) + " -"; entrada = Encoding.UTF8.GetBytes(sistema + "\n\n" + texto); }
        else { if (foto != null) File.WriteAllBytes(f, foto); ar = "-p " + Arg(sistema + "\n\nNo ejecutes comandos ni modifiques archivos: usá solo la búsqueda web" + (foto == null ? "" : " y abrí con view_file " + f.Replace('\\', '/')) + ".\n\n" + texto) + " --effort low --sandbox --add-dir " + Arg(carpeta); }
        ProcessStartInfo i = new ProcessStartInfo(exe, ar) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = carpeta }; foreach (string v in new[] { "CLAUDECODE", "CLAUDE_CODE_ENTRYPOINT", "CLAUDE_CODE_SESSION_ID" }) i.EnvironmentVariables.Remove(v);
        try {
            using (Process p = listando = Process.Start(i)) {
                try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (Exception) { }
                Task<string> sale = p.StandardOutput.ReadToEndAsync(), err = p.StandardError.ReadToEndAsync(); await p.StandardInput.BaseStream.WriteAsync(entrada, 0, entrada.Length); p.StandardInput.Close();
                if (await Task.WhenAny(sale, Task.Delay(120000)) != sale) { try { p.Kill(); } catch (Exception) { } throw new TimeoutException("la lista tardó demasiado"); } string t = sale.Result;
                if (m == "claude") { string final = ""; foreach (string l in t.Split('\n')) if (l.StartsWith("{")) try { Dictionary<string, object> d = js.Deserialize<Dictionary<string, object>>(l); if (T(d, "type") == "result" && T(d, "is_error") != "True") final = T(d, "result"); } catch (ArgumentException) { } t = final; }
                if (t.Trim() == "") throw new Exception("la IA no contestó: " + Corto((await err).Trim(), 200)); return t;
            }
        } finally { listando = null; try { File.Delete(f); } catch (IOException) { } }
    }
    // los botones de abajo de una lista viva
    void ListaViva(VentanaMod v, string que) {
        LeerMacros(); Macro m = macros.Find(x => x.id == v.Vivo); if (m == null) return; if (que == "sola") { int[] o = { 0, 4, 8, 15 }; m.minutos = o[(Array.IndexOf(o, m.minutos) + 1) % o.Length]; v.Minutos = m.minutos; GuardarMacros(); v.Invalidate(); return; } PedirLista(m, que == "nueva");
    }
}
