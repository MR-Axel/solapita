// El clima de la ciudad que elige la persona, por Open-Meteo. No usa la ubicación de la PC.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;

partial class Solapita {
    class Ciudad { public string nombre = ""; public double lat; public double lon; }
    Ciudad ciudad; DateTime proximoClima; bool mirandoClima; int botonClima = -1; DateTime proximoBoton;
    static double N(Dictionary<string, object> d, string k) { object v; if (!d.TryGetValue(k, out v) || v == null) return double.NaN; if (v is IList) { IList l = (IList)v; v = l.Count > 0 ? l[0] : null; if (v == null) return double.NaN; } return Convert.ToDouble(v, CultureInfo.InvariantCulture); }
    static string Punto(double v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }
    void LeerCiudad() { string f = Path.Combine(datos, "clima.json"); try { if (File.Exists(f)) ciudad = js.Deserialize<Ciudad>(File.ReadAllText(f)); } catch (Exception x) { Registrar(x); } AvisarCiudad(); }
    void AvisarCiudad() { Mandar(new { op = "ciudad", nombre = ciudad == null ? "" : ciudad.nombre }); }
    async void Clima() {
        if (ciudad == null) return; mirandoClima = true; proximoClima = DateTime.UtcNow.AddMinutes(20); Ciudad c = ciudad;
        try {
            Dictionary<string, object> r = js.Deserialize<Dictionary<string, object>>(await http.GetStringAsync("https://api.open-meteo.com/v1/forecast?latitude=" + Punto(c.lat) + "&longitude=" + Punto(c.lon) + "&current=temperature_2m,apparent_temperature,weather_code,is_day&daily=temperature_2m_max,temperature_2m_min,precipitation_probability_max&timezone=auto&forecast_days=1"));
            Dictionary<string, object> a = (Dictionary<string, object>)r["current"], d = (Dictionary<string, object>)r["daily"]; if (c != ciudad) return;
            double ll = N(d, "precipitation_probability_max");
            Mandar(new { op = "clima", ciudad = c.nombre, t = Math.Round(N(a, "temperature_2m")), st = Math.Round(N(a, "apparent_temperature")), cod = (int)N(a, "weather_code"), dia = N(a, "is_day") == 1, min = Math.Round(N(d, "temperature_2m_min")), max = Math.Round(N(d, "temperature_2m_max")), lluvia = double.IsNaN(ll) ? -1 : (int)ll });
        } catch (Exception x) { proximoClima = DateTime.UtcNow.AddMinutes(2); if (!(x is HttpRequestException || x is TaskCanceledException)) Registrar(x); } finally { mirandoClima = false; }
    }
    async void BuscarCiudad(string q) {
        q = q.Trim(); if (q.Length < 2) return; List<object> l = new List<object>(); string error = "";
        try {
            Dictionary<string, object> r = js.Deserialize<Dictionary<string, object>>(await http.GetStringAsync("https://geocoding-api.open-meteo.com/v1/search?count=6&language=es&name=" + Uri.EscapeDataString(q))); object o;
            if (r.TryGetValue("results", out o)) foreach (object x in (IList)o) { Dictionary<string, object> d = (Dictionary<string, object>)x; l.Add(new { nombre = T(d, "name"), donde = (T(d, "admin1") == "" ? "" : T(d, "admin1") + ", ") + T(d, "country"), lat = Punto(N(d, "latitude")), lon = Punto(N(d, "longitude")) }); }
            if (l.Count == 0) error = "No encontré esa ciudad.";
        } catch (Exception x) { error = "No pude buscar. Revisá la conexión."; if (!(x is HttpRequestException || x is TaskCanceledException)) Registrar(x); }
        Mandar(new { op = "ciudades", lista = l, error = error });
    }
    void ElegirCiudad(string nombre, string lat, string lon) {
        double a, o; if (nombre == "" || !double.TryParse(lat, NumberStyles.Float, CultureInfo.InvariantCulture, out a) || !double.TryParse(lon, NumberStyles.Float, CultureInfo.InvariantCulture, out o) || Math.Abs(a) > 90 || Math.Abs(o) > 180) return;
        ciudad = new Ciudad { nombre = nombre.Length > 60 ? nombre.Substring(0, 60) : nombre, lat = a, lon = o }; Escribir("clima.json", Encoding.UTF8.GetBytes(js.Serialize(ciudad))); AvisarCiudad(); proximoClima = DateTime.MinValue;
    }
    // el botón de widgets de Windows 11: el sistema no deja cambiarlo desde un programa, así que solo se mira y se abre su pantalla
    void BotonClima() {
        proximoBoton = DateTime.UtcNow.AddSeconds(3); int v = 1;
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced")) if (k != null) v = 0.Equals(k.GetValue("TaskbarDa", 1)) ? 0 : 1;
        if (v != botonClima) { botonClima = v; Mandar(new { op = "widgets", oculto = v == 0 }); }
    }
}
