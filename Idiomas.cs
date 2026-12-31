// Español, inglés y portugués. El texto en español es la clave: si falta una traducción, se ve en español
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

static class Idi {
    static readonly string[] Codigos = { "es", "en", "pt" };
    static readonly Dictionary<string, string[]> textos = Cargar();
    public static string Codigo = DeWindows();
    static Dictionary<string, string[]> Cargar() {
        using (Stream s = typeof(Idi).Assembly.GetManifestResourceStream("idiomas.json")) using (StreamReader r = new StreamReader(s, Encoding.UTF8)) return new JavaScriptSerializer().Deserialize<Dictionary<string, string[]>>(r.ReadToEnd());
    }
    static string DeWindows() { string c = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName; return Array.IndexOf(Codigos, c) >= 0 ? c : "en"; }
    // la primera vez, el de Windows. Quien ya la usaba, de cuando estaba solo en español, sigue en español
    public static void Elegir(string datos, string pedido) {
        string f = Path.Combine(datos, "idioma.txt"); if (pedido != null) { Codigo = pedido; return; }
        try { if (File.Exists(f)) { string t = File.ReadAllText(f).Trim(); if (Array.IndexOf(Codigos, t) >= 0) { Codigo = t; return; } } if (File.Exists(Path.Combine(datos, "notas.json"))) Codigo = "es"; File.WriteAllText(f, Codigo); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
    public static bool Poner(string c) { if (Array.IndexOf(Codigos, c) < 0 || c == Codigo) return false; Codigo = c; return true; }
    // para fechas y números. En inglés, el mes va primero solo si Windows está con la región de Estados Unidos
    public static string Cultura { get { string r = CultureInfo.CurrentCulture.Name; return Codigo == "es" ? "es-AR" : Codigo == "pt" ? r == "pt-PT" ? r : "pt-BR" : r.EndsWith("-US") ? "en-US" : "en-GB"; } }
    public static string T(string s) { string[] t; return Codigo != "es" && s != null && textos.TryGetValue(s, out t) ? t[Codigo == "en" ? 0 : 1] : s; }
    public static string T(string s, params object[] a) { return string.Format(T(s), a); }
    public static string Guion() {
        Dictionary<string, string> d = new Dictionary<string, string>(); if (Codigo != "es") foreach (string k in textos.Keys) d[k] = T(k);
        return "window.IDI=" + new JavaScriptSerializer { MaxJsonLength = 4000000 }.Serialize(new { l = Codigo, c = Cultura, t = d });
    }
    // las instrucciones para la IA quedan en español; cambia el idioma en que contesta
    public static string Orden(string s) {
        if (Codigo == "es") return s; string i = Codigo == "en" ? "inglés" : "portugués de Brasil";
        return s.Replace("Contestá en español", "Contestá en " + i).Replace("Escribí en español rioplatense, tratando de vos (usá, poné, sacá), y con tus palabras", "Escribí en " + i + ", con tus palabras")
            + (Codigo == "en" ? "\n\nThe person reads English: write everything they will see in English, including the FICHA line content." : "\n\nA pessoa lê português do Brasil: escreva tudo o que ela vai ver em português, inclusive o conteúdo da linha FICHA.");
    }
}
