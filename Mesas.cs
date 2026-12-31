// Lo fijado durante un juego se guarda al cerrarlo y vuelve al abrirlo. Lo que la persona cierra se borra.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;

class Puesto { public string tipo = "", url = "", titulo = "", icono = "", archivo = ""; public int opaca = 92, zoom = 100, x, y, ancho, alto, bx, by, ox, oy; public bool min, lugar; }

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
            foreach (IFija x in Fijas.Todas) if (x.Juego == clave) l.Add(x.Estado());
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
                PrepararFijas(); Fijas.Juego = clave;
                if (p.tipo == "imagen") { string r = Path.Combine(d, Path.GetFileName(p.archivo)); if (File.Exists(r)) { Bitmap b; using (MemoryStream m = new MemoryStream(File.ReadAllBytes(r))) using (Image i = Image.FromStream(m)) b = new Bitmap(i); new Fijada(b, p).Mostrar(p); } }
                else if (p.tipo == "mod") { PrepararMods(); if (File.Exists(Path.Combine(CarpetaMods, Path.GetFileName(p.archivo)))) new VentanaMod(p.archivo).Mostrar(p); }
                else if (Pagina.Sirve(p.url) && !Pagina.Todas.Exists(q => q.Destino == p.url)) { PrepararPaginas(); Pagina q = new Pagina(p.url, Path.Combine(datos, "pagina"), p); q.Mostrar(p); if (PantallaCompleta()) q.ConJuego(true); carga = !p.min; }
            } catch (Exception x) { Registrar(x); }
            l.RemoveAt(0); if (l.Count > 0) await Task.Delay(carga ? Entre * 1000 : 200);
        }
        pendientes.Remove(clave); AvisarFijas();
    }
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
