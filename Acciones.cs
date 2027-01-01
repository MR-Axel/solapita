// Lo que la IA puede dejar hecho además de contestar: una lista fijada, un texto copiado, una nota, un aviso, una guía o un archivo.
// Son pocas y cerradas: nada se ejecuta, nada toca el juego, y los archivos los guarda la persona donde quiera
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

class Accion {
    public int id, minutos = 0; public string tipo = "", titulo = "", nombre = "", texto = "", url = ""; public List<ModSeccion> secciones = new List<ModSeccion>();
    static string C(string s, int n) { s = (s ?? "").Trim(); return s.Length > n ? s.Substring(0, n) : s; }
    // null si no es una de las permitidas o le falta algo
    public static Accion Sirve(Accion a) {
        if (a == null) return null; a.tipo = C(a.tipo, 12).ToLowerInvariant(); a.titulo = Regex.Replace(C(a.titulo, 50), @"\s+", " "); a.nombre = C(a.nombre, 60); a.texto = C(a.texto, 60000); a.url = C(a.url, 1500);
        switch (a.tipo) {
            case "lista": return a.secciones != null && a.secciones.Exists(s => s != null && s.items != null && s.items.Count > 0) ? a : null;
            case "copiar": case "nota": return a.texto != "" ? a : null;
            case "aviso": return a.minutos >= 1 && a.minutos <= 240 && a.texto != "" ? a : null;
            case "pagina": Uri u; return Uri.TryCreate(a.url, UriKind.Absolute, out u) && u.Scheme == "https" ? a : null;
            case "archivo": string e = Path.GetExtension(a.nombre.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ? "" : a.nombre).ToLowerInvariant(); return a.texto != "" && Array.IndexOf(Tipos, e) >= 0 ? a : null;
        } return null;
    }
    public static readonly string[] Tipos = { ".txt", ".filter", ".json", ".csv", ".cfg", ".ini", ".md" }; // ninguno se ejecuta
    public string Rotulo { get { string t = titulo == "" ? "" : ": " + titulo; switch (tipo) { case "lista": return Idi.T("Fijar la lista"); case "copiar": return Idi.T("Copiar") + t; case "nota": return Idi.T("Guardar en notas"); case "aviso": return Idi.T("Avisarme en {0} min", minutos); case "pagina": return Idi.T("Fijar la guía") + t; default: return Idi.T("Guardar ") + nombre; } } }
}

partial class Solapita {
    const string SistemaAcciones = "Además de contestar podés dejar algo hecho. Si te piden algo para usar, seguir o guardar, o si es claramente útil, agregá antes de la ficha una línea por acción, hasta tres, cada una en un solo renglón, con esta forma exacta: ACCION: y un objeto JSON. Los únicos tipos son:\n"
        + "{\"tipo\":\"lista\",\"nombre\":\"...\",\"secciones\":[{\"titulo\":\"...\",\"tildes\":true,\"items\":[{\"t\":\"...\",\"d\":\"...\"}]}]} deja una lista fijada sobre el juego, para tildar o, con tildes en false, para consultar.\n"
        + "{\"tipo\":\"copiar\",\"titulo\":\"...\",\"texto\":\"...\"} para textos que se pegan en el juego: una búsqueda, un código de build, un macro que el juego permita.\n{\"tipo\":\"nota\",\"texto\":\"...\"} guarda una nota.\n{\"tipo\":\"aviso\",\"minutos\":5,\"texto\":\"...\"} avisa dentro de esos minutos.\n{\"tipo\":\"pagina\",\"titulo\":\"...\",\"url\":\"https://...\"} fija una guía que hayas visto en tu búsqueda.\n{\"tipo\":\"archivo\",\"nombre\":\"algo.filter\",\"texto\":\"...\"} ofrece guardar un archivo de texto que el juego acepte, como un filtro de botín.\n"
        + "No expliques el formato ni repitas en la respuesta lo que va en la acción. Si no hace falta ninguna, no pongas esas líneas.\n\n";
    static string Ordenes { get { int i = Sistema.IndexOf("El texto de la captura, de la ficha"); return Sistema.Insert(i, SistemaAcciones); } }

    readonly Dictionary<string[], List<Accion>> accionesDe = new Dictionary<string[], List<Accion>>(); readonly Dictionary<int, Accion> acciones = new Dictionary<int, Accion>(); int ultimaAccion;
    List<Accion> SepararAcciones(ref string r) {
        List<Accion> l = new List<Accion>(); r = Regex.Replace(r, @"(?m)^[^\w\r\n]*ACCI[OÓ]N:\s*(.*)$", m => {
            string t = m.Groups[1].Value; int a = t.IndexOf('{'), b = t.LastIndexOf('}'); if (a >= 0 && b > a && l.Count < 3) try { Accion x = Accion.Sirve(js.Deserialize<Accion>(t.Substring(a, b - a + 1))); if (x != null) { x.id = ++ultimaAccion; acciones[x.id] = x; l.Add(x); } } catch (Exception x) { Registrar(x); } return "";
        }); r = Regex.Replace(r, @"\n{3,}", "\n\n").Trim(); return l;
    }
    List<object> AccionesDe(string[] t) { List<Accion> l; List<object> r = new List<object>(); if (accionesDe.TryGetValue(t, out l)) foreach (Accion a in l) r.Add(new { id = a.id, tipo = a.tipo, t = a.Rotulo }); return r; }
    // sola es cuando la hace un macro: una guía o un archivo siempre esperan el clic de la persona
    void Hacer(Accion a, bool sola) {
        if (sola && (a.tipo == "pagina" || a.tipo == "archivo")) return; string dice = "";
        try {
            switch (a.tipo) {
                case "lista": AbrirMod(GuardarMod(ModJuego.Leer(js.Serialize(new ModJuego { nombre = a.nombre == "" ? a.titulo == "" ? Idi.T("Lista") : a.titulo : a.nombre, juego = actual.pid != 0 ? actual.nombre : "", secciones = a.secciones })))); dice = Idi.T("Lista fijada"); break;
                case "copiar": dice = Papel.Poner(a.texto) ? Idi.T("Copiado: pegalo con Ctrl+V") : Idi.T("No se pudo copiar, probá de nuevo"); copiaPropia = DateTime.UtcNow.AddSeconds(2); break;
                case "nota": Mandar(new { op = "jnota", t = a.texto.Length > 2000 ? a.texto.Substring(0, 2000) : a.texto }); dice = Idi.T("Guardado en tus notas"); break;
                case "aviso": avisosIA.Add(new KeyValuePair<DateTime, string>(DateTime.UtcNow.AddMinutes(a.minutos), a.texto)); dice = Idi.T("Te aviso en {0} min", a.minutos); break;
                case "pagina": FijarDireccion(a.url); return;
                case "archivo": if (dialogo) return; dialogo = true; try { string e = Path.GetExtension(a.nombre); using (SaveFileDialog d = new SaveFileDialog { FileName = a.nombre, DefaultExt = e, Filter = "*" + e + "|*" + e, AddExtension = true }) if (d.ShowDialog(this) == DialogResult.OK) { File.WriteAllText(d.FileName, a.texto, new UTF8Encoding(false)); dice = Idi.T("Archivo guardado"); } } finally { dialogo = false; } break;
            }
        } catch (Exception x) { Registrar(x); dice = Idi.T("No se pudo hacer. Probá de nuevo"); }
        if (dice != "") Mandar(new { op = "jhecho", id = a.id, t = dice });
    }
    readonly List<KeyValuePair<DateTime, string>> avisosIA = new List<KeyValuePair<DateTime, string>>();
    void PulsoAvisos() { for (int i = avisosIA.Count - 1; i >= 0; i--) if (DateTime.UtcNow >= avisosIA[i].Key) { string t = avisosIA[i].Value; avisosIA.RemoveAt(i); Cartel.Completa = PantallaCompleta; new Cartel(Idi.T("Me pediste que te avise"), t, "", 30, null, true).Show(); Sonar(); } }
}
