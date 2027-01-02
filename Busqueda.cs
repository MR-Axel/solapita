// Qué archivos muestra el buscador: por tipo, sin las carpetas ni extensiones que la persona no quiere ver
using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

class Filtro {
    public bool programas = true, ajustes = true, documentos = true, fotos = true, musica = true, carpetas = true, comprimidos = true, codigo = false, otros = false, adentro = false; public string nunca = "";
    public static Filtro Actual = new Filtro(); public static readonly string[] Tipos = { "documentos", "fotos", "musica", "carpetas", "comprimidos", "codigo", "otros" };
    static readonly Dictionary<string, string> De = Armar();
    static Dictionary<string, string> Armar() {
        Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); Action<string, string> p = (t, l) => { foreach (string x in l.Split(' ')) d["." + x] = t; };
        p("documentos", "pdf doc docx docm odt rtf txt md xls xlsx xlsm ods csv ppt pptx odp epub mobi pages numbers key one vsdx eml msg ics"); p("fotos", "jpg jpeg png gif webp bmp tif tiff heic heif avif svg raw cr2 nef arw dng psd ai xcf mp4 mov mkv avi webm wmv m4v mpg mpeg 3gp"); p("musica", "mp3 wav flac ogg m4a aac wma opus mid aiff"); p("comprimidos", "zip rar 7z tar gz iso xz bz2");
        p("codigo", "ts tsx js jsx mjs cjs map css scss less html htm json jsonc xml yml yaml toml ini cfg conf py pyc go rs java kt swift c h cpp hpp cs vb php rb lua sql sh ps1 bat cmd psm1 vue svelte astro lock log env ipynb gd shader glsl proto dart r m csproj sln gradle editorconfig gitignore"); return d;
    }
    public static string Tipo(string ruta, bool carpeta) { string t; return carpeta ? "carpetas" : De.TryGetValue(Path.GetExtension(ruta), out t) ? t : "otros"; }
    public bool Va(string tipo) { switch (tipo) { case "documentos": return documentos; case "fotos": return fotos; case "musica": return musica; case "carpetas": return carpetas; case "comprimidos": return comprimidos; case "codigo": return codigo; default: return otros; } }
    public bool AlgunArchivo { get { return documentos || fotos || musica || carpetas || comprimidos || codigo || otros; } }
    static readonly string[] Ruido = { "node_modules", ".git", "appdata", "$recycle.bin", "__pycache__", ".next", ".cache", "venv", ".venv", "dist-packages", "site-packages" };
    List<string> lNunca; string deNunca;
    List<string> Nunca() { if (lNunca == null || deNunca != nunca) { deNunca = nunca; lNunca = new List<string>(); foreach (string x in (nunca ?? "").Split(',', ';', '\n')) { string t = x.Trim().Trim('"', '*').TrimEnd('\\', '/').ToLowerInvariant(); if (t != "" && lNunca.Count < 60) lNunca.Add(t); } } return lNunca; }
    // ".tmp" es una extensión; "Descargas" una carpeta con ese nombre; "D:\Viejo" esa carpeta y lo de adentro
    public bool Oculto(string ruta) {
        string r = ruta.ToLowerInvariant(), con = r + "\\"; string[] partes = r.Split('\\'); for (int i = 1; i < partes.Length - 1; i++) if (Array.IndexOf(Ruido, partes[i]) >= 0) return true; string ult = partes[partes.Length - 1]; if (ult.StartsWith("~$") || ult == "desktop.ini" || ult == "thumbs.db" || Array.IndexOf(Ruido, ult) >= 0) return true;
        foreach (string n in Nunca()) { if (n.StartsWith(".") && n.IndexOf('\\') < 0) { if (r.EndsWith(n)) return true; } else if (n.IndexOf('\\') >= 0 || n.IndexOf(':') >= 0) { if (con.StartsWith(n.Replace('/', '\\') + "\\")) return true; } else if (Array.IndexOf(partes, n) >= 1) return true; } return false;
    }
    public bool Muestra(string ruta, bool carpeta, string solo) { string t = Tipo(ruta, carpeta); return (solo == "" ? Va(t) : solo == t || solo == "fotos" && t == "musica") && !Oculto(ruta); }

    // ---- el índice de Windows
    static string Limpia(string t) { return Regex.Replace(t, "[\"%\\[\\]*?<>|]", "").Replace("'", "''").Replace("_", "[_]"); }
    static List<string> Palabras(string t) { List<string> l = new List<string>(); foreach (string p in Limpia(t).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) if (l.Count < 6) l.Add(p); return l; }
    public static int Puntos(string nombre, string b) { string n = Lanzador.Llana(Path.GetFileNameWithoutExtension(nombre)); return n == b ? 5 : n.StartsWith(b) ? 4 : Regex.IsMatch(n, "(^|[^a-z0-9])" + Regex.Escape(b)) ? 3 : n.Contains(b) ? 2 : 1; }
    public class Hallado { public string ruta; public bool carpeta, adentro; public int puntos; }
    public List<Hallado> Buscar(string t, string solo, int cuantos) {
        List<Hallado> r = new List<Hallado>(); List<string> w = Palabras(t); if (w.Count == 0 || t.Trim().Length < 2) return r; string casa = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).Replace('\\', '/').Replace("'", "''"), b = Lanzador.Llana(t.Trim());
        StringBuilder con = new StringBuilder(); foreach (string p in w) con.Append(" AND System.FileName LIKE '%").Append(p).Append("%'");
        using (OleDbConnection c = new OleDbConnection("Provider=Search.CollatorDSO;Extended Properties='Application=Windows';")) {
            c.Open(); Leer(c, "SELECT TOP 1200 System.ItemPathDisplay, System.ItemType FROM SystemIndex WHERE SCOPE='file:" + casa + "'" + con + " ORDER BY System.DateModified DESC", solo, false, b, r); Ordenar(r);
            if (adentro && r.Count < cuantos && (solo == "" || solo == "documentos") && t.Trim().Length > 2) { List<Hallado> d = new List<Hallado>(); StringBuilder k = new StringBuilder(); foreach (string p in w) k.Append(k.Length > 0 ? " AND " : "").Append("\"").Append(p.Replace("[_]", "_")).Append("*\""); Leer(c, "SELECT TOP 60 System.ItemPathDisplay, System.ItemType FROM SystemIndex WHERE SCOPE='file:" + casa + "' AND CONTAINS(System.Search.Contents, '" + k + "') ORDER BY System.DateModified DESC", solo == "" ? "documentos" : solo, true, b, d); foreach (Hallado h in d) if (!r.Exists(x => x.ruta == h.ruta)) r.Add(h); }
        }
        if (solo == "") r = Mezclar(r); if (r.Count > cuantos) r.RemoveRange(cuantos, r.Count - cuantos); return r;
    }
    // en Todo, hasta dos de cada tipo antes de repetir: si no, las carpetas o las fotos tapan a los documentos
    public static List<Hallado> Mezclar(List<Hallado> r) { List<Hallado> a = new List<Hallado>(), b = new List<Hallado>(); Dictionary<string, int> n = new Dictionary<string, int>(); foreach (Hallado h in r) { string t = Tipo(h.ruta, h.carpeta); int k; n.TryGetValue(t, out k); n[t] = k + 1; (k < 2 ? a : b).Add(h); } a.AddRange(b); return a; }
    // primero los que mejor coinciden; entre iguales, el más nuevo
    public static void Ordenar(List<Hallado> r) { List<Hallado> o = new List<Hallado>(r); r.Sort((x, y) => x.puntos != y.puntos ? y.puntos.CompareTo(x.puntos) : o.IndexOf(x).CompareTo(o.IndexOf(y))); }
    void Leer(OleDbConnection c, string q, string solo, bool dentro, string b, List<Hallado> r) { using (OleDbCommand k = new OleDbCommand(q, c) { CommandTimeout = 4 }) using (OleDbDataReader d = k.ExecuteReader()) while (d.Read() && r.Count < 300) { string f = d[0] as string; bool car = (d[1] as string) == "Directory"; if (!string.IsNullOrEmpty(f) && Muestra(f, car, solo)) r.Add(new Hallado { ruta = f, carpeta = car, adentro = dentro, puntos = dentro ? 0 : Puntos(f, b) }); } }
}

partial class Solapita {
    string ArchivoFiltro { get { return Path.Combine(datos, "busqueda.json"); } }
    void LeerFiltro() { try { if (File.Exists(ArchivoFiltro)) Filtro.Actual = js.Deserialize<Filtro>(File.ReadAllText(ArchivoFiltro)) ?? new Filtro(); } catch (Exception x) { Registrar(x); } }
    void TocoFiltro(Dictionary<string, object> m) {
        Filtro f = Filtro.Actual; string k = T(m, "k"); bool v = T(m, "v") == "True"; switch (k) { case "programas": f.programas = v; break; case "ajustes": f.ajustes = v; break; case "documentos": f.documentos = v; break; case "fotos": f.fotos = v; break; case "musica": f.musica = v; break; case "carpetas": f.carpetas = v; break; case "comprimidos": f.comprimidos = v; break; case "codigo": f.codigo = v; break; case "otros": f.otros = v; break; case "adentro": f.adentro = v; break; case "nunca": f.nunca = Corto(T(m, "v"), 1500); break; default: return; }
        Escribir("busqueda.json", Encoding.UTF8.GetBytes(js.Serialize(f))); AvisarGeneral();
    }
}
