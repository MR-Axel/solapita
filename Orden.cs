// Qué va en cada parte y en qué orden. Con Configuración abierta, los íconos de las barras se arrastran para cambiarlos de lugar
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

partial class Solapita {
    // cada barra tiene zonas: la de arriba, tres; la de programas, antes y después de ellos. panel: las secciones del costado
    static readonly Dictionary<string, string> DeBase = new Dictionary<string, string> { { "sup.izq", "inicio,buscar" }, { "sup.cen", "hora" }, { "sup.der", "bandeja,luz,ram,cpu,bateria,red,sonido,panel,avisos" }, { "inf.izq", "inicio,buscar" }, { "inf.cen", "" }, { "inf.der", "bandeja,luz,ram,cpu,bateria,red,sonido,hora,panel,avisos" }, { "panel", "programas,reloj,accesos,notas,varios,calendario" } };
    Dictionary<string, List<string>> orden = new Dictionary<string, List<string>>();
    void LeerOrden() { try { string f = Path.Combine(datos, "orden.json"); if (File.Exists(f)) orden = js.Deserialize<Dictionary<string, List<string>>>(File.ReadAllText(f)) ?? new Dictionary<string, List<string>>(); } catch (Exception x) { Registrar(x); } Completar(); }
    void GuardarOrden() { Escribir("orden.json", Encoding.UTF8.GetBytes(js.Serialize(orden))); }
    // lo guardado puede ser de una versión con menos cosas: lo que falta va a su lugar de siempre, y nada queda dos veces
    void Completar() {
        foreach (string grupo in new[] { "sup.", "inf.", "panel" }) { HashSet<string> hay = new HashSet<string>(), vale = new HashSet<string>(); foreach (KeyValuePair<string, string> z in DeBase) if (z.Key.StartsWith(grupo)) foreach (string k in z.Value.Split(',')) if (k != "") vale.Add(k);
            foreach (string z in DeBase.Keys) if (z.StartsWith(grupo)) { List<string> l, r = new List<string>(); if (orden.TryGetValue(z, out l) && l != null) foreach (string k in l) if (k != null && vale.Contains(k) && hay.Add(k)) r.Add(k); orden[z] = r; }
            foreach (KeyValuePair<string, string> z in DeBase) if (z.Key.StartsWith(grupo)) { string[] b = z.Value.Split(','); for (int i = 0; i < b.Length; i++) if (b[i] != "" && hay.Add(b[i])) { int en = i == 0 ? 0 : orden[z.Key].IndexOf(b[i - 1]) + 1; orden[z.Key].Insert(en <= 0 && i > 0 ? orden[z.Key].Count : en, b[i]); } } }
    }
    string Propia { get { return tope != null ? "sup" : SinInf ? "costado" : "inf"; } }
    bool EnBarra(string k) { List<string> l = LugaresDe(k); return l.Contains("sup") || l.Contains("inf"); }
    // en qué barra está algo: sup, inf, o nada si no va en ninguna
    string EnCual(string k) {
        string v; if (Array.IndexOf(DeBarra, k) < 0) { List<string> l = LugaresDe(k); return l.Contains("sup") ? "sup" : l.Contains("inf") ? "inf" : ""; } if (k == "buscar" && !general["bbuscar"] || k == "panel" && !Compacta) return ""; v = dondes.TryGetValue(k, out v) ? v : ""; return v == "sup" && tope != null || v == "inf" && !SinInf || v == "costado" && k != "panel" && !Compacta ? v : Propia;
    }
    Inferior BarraDe(string k) { string v = EnCual(k); return v == "sup" ? tope : v == "costado" || SinInf ? null : inf; }
    static readonly string[] DeBarra = { "inicio", "buscar", "panel" };
    void RepartirEn(Inferior b) {
        string y = b.Tope ? "sup" : "inf"; HashSet<string> m = new HashSet<string>(); foreach (string k in DeBarra) if (EnCual(k) == y) m.Add(k); foreach (string k in Llaves.Keys) if (LugaresDe(k).Contains(y)) m.Add(k); b.Muestra = m; if (orden.Count == 0) Completar(); b.Izq0 = orden[y + ".izq"]; b.Cen0 = orden[y + ".cen"]; b.Der0 = orden[y + ".der"];
    }
    void PonerOrden(string z, string l) { if (z != "panel") return; orden["panel"] = new List<string>(l.Split(',')); Completar(); GuardarOrden(); AvisarGeneral(); }

    // ---- arrastrar un ícono
    static bool Sacable(string k, string sale) { return sale != "" && (Llaves.ContainsKey(k) || k == "buscar"); }
    static string NombreDeParte(string k) { switch (k) { case "inicio": return "Inicio"; case "buscar": return "Buscar"; case "panel": return "Panel lateral"; case "hora": return "Hora y temporizador"; case "ram": return "Memoria"; case "cpu": return "Procesador"; case "bateria": return "Batería"; case "red": return "Estado de la red"; case "luz": return "Luz nocturna"; case "sonido": return "Sonido"; case "avisos": return "Notificaciones"; default: return "Íconos ocultos"; } }
    void Llevar(string k, Inferior de) { Llevar(k, de, de == null ? "costado" : de == tope && tope != null ? "sup" : "inf"); }
    // sale: de dónde viene. Vacío, de lo que no está en ningún lado
    void Llevar(string k, Inferior de, string sale) {
        if (muda != null) return; Point ini = Programa.MouseDePrueba ?? Cursor.Position; bool movio = false, dato = Llaves.ContainsKey(k); string va = ""; List<string> otros = dato ? LugaresDe(k, true) : new List<string>(); otros.Remove(sale); Func<string, string> mas = x => { List<string> l = new List<string>(otros); l.Remove(x); l.Add(x); return string.Join(",", l); }; Dictionary<string, string> antesD = new Dictionary<string, string>(dondes); Dictionary<string, List<string>> antesO = new Dictionary<string, List<string>>(); foreach (KeyValuePair<string, List<string>> x in orden) antesO[x.Key] = new List<string>(x.Value);
        muda = new System.Windows.Forms.Timer { Interval = 15 }; Action fin = delegate { muda.Dispose(); muda = null; if (destino != null) { destino.Close(); destino = null; } }; Action vuelve = delegate { dondes.Clear(); foreach (KeyValuePair<string, string> x in antesD) dondes[x.Key] = x.Value; orden = antesO; }; Action pinta = delegate { DatosInferior(); foreach (Inferior b in Barras) b.Repintar(); };
        muda.Tick += delegate {
            Point p = Programa.MouseDePrueba ?? Cursor.Position; if ((GetAsyncKeyState(0x1B) & 0x8000) != 0 || inf == null) { fin(); vuelve(); if (inf != null) pinta(); return; }
            if (Apretado) {
                if (!movio && Math.Abs(p.X - ini.X) + Math.Abs(p.Y - ini.Y) < 10) return; movio = true; string a = ""; float e = Escala(); foreach (Inferior b in Barras) { Rectangle l = b.Lugar; l.X -= Programa.Corrida; l.Inflate((int)(30 * e), (int)(26 * e)); if (a == "" && b.Visible && l.Contains(p)) { string z; int i; b.DondeCae(p, k, out z, out i); a = (b.Tope ? "sup." : "inf.") + z + "." + i; } }
                Rectangle pa = Bounds; pa.X -= Programa.Corrida; if (a == "" && Visible && EnPanel(k) && pa.Contains(p)) a = "costado"; if (destino == null) destino = new Destino(); string dice = Idi.T(NombreDeParte(k)) + "  ·  " + Idi.T(a == "" ? Sacable(k, sale) ? "soltalo para sacarlo" : EnPanel(k) ? "soltalo en una barra o en el panel" : "soltalo en una barra" : a == "costado" ? "al panel lateral" : a.StartsWith("sup") ? "barra superior" : "barra inferior"); destino.Cartelito(p, dice, a != "");
                if (a == va) return; va = a; vuelve(); antesO = new Dictionary<string, List<string>>(); foreach (KeyValuePair<string, List<string>> x in orden) antesO[x.Key] = new List<string>(x.Value);
                if (a == "costado") dondes[k] = dato ? mas("costado") : "costado"; else if (a != "") { string[] q = a.Split('.'); foreach (string z in new[] { ".izq", ".cen", ".der" }) orden[q[0] + z].Remove(k); List<string> l = orden[q[0] + "." + q[1]]; l.Insert(Math.Min(int.Parse(q[2]), l.Count), k); dondes[k] = dato ? mas(q[0]) : q[0]; } pinta(); return;
            }
            fin(); if (!movio) { if (de != null && !de.IsDisposed) de.Toca(k, p); return; } if (va == "") { vuelve(); pinta(); if (Sacable(k, sale)) { if (k == "buscar") PonerDonde(k, "no"); else PonerLugar(k, sale, false); AvisarProgs(); } return; } if (k == "buscar") { general["bbuscar"] = true; GuardarGeneral(); }
            if (Llaves.ContainsKey(k)) { general[Llaves[k]] = true; GuardarGeneral(); } Escribir("donde.json", Encoding.UTF8.GetBytes(js.Serialize(dondes))); GuardarOrden(); PonerInferior(); AvisarGeneral(); AvisarProgs();
        }; muda.Start();
    }
}
