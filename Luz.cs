// Luz nocturna: maneja la que ya trae Windows. Solapita solo decide cuándo y cuánto, así no gasta memoria de más
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using Microsoft.Win32;

// Microsoft no da una forma oficial: es el mismo ajuste que cambia la pantalla de Configuración de Windows
static class LuzWindows {
    const string Raiz = @"Software\Microsoft\Windows\CurrentVersion\CloudStore\Store\DefaultAccount\Current\default$windows.data.bluelightreduction.{0}\windows.data.bluelightreduction.{0}";
    public static bool DePrueba; public static string Hecho = ""; static long ultima;
    static byte[] Lee(string n) { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(string.Format(Raiz, n))) return k == null ? null : k.GetValue("Data") as byte[]; }
    static void Graba(string n, byte[] cuerpo) {
        ultima = Math.Max(DateTimeOffset.UtcNow.ToUnixTimeSeconds(), ultima + 1); List<byte> b = new List<byte> { 0x43, 0x42, 1, 0, 0x0A, 2, 1, 0, 0x2A, 6 }; Numero(b, ultima); b.AddRange(new byte[] { 0x2A, 0x2B, 0x0E }); Numero(b, cuerpo.Length); b.AddRange(cuerpo); b.AddRange(new byte[4]);
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(string.Format(Raiz, n), true)) if (k != null) k.SetValue("Data", b.ToArray(), RegistryValueKind.Binary);
    }
    static void Numero(List<byte> b, long v) { while (v > 127) { b.Add((byte)(v & 127 | 128)); v >>= 7; } b.Add((byte)v); }
    static int Busca(byte[] b, params byte[] q) { for (int i = 0; b != null && i + q.Length <= b.Length; i++) { int j = 0; while (j < q.Length && b[i + j] == q[j]) j++; if (j == q.Length) return i; } return -1; }
    static byte[] Cuerpo(string n) { byte[] b = Lee(n); int i = Busca(b, 0x2A, 0x2B, 0x0E); if (i < 0 || i + 4 > b.Length) return null; int l = b[i + 3]; if (l > 127 || i + 4 + l > b.Length) return null; byte[] r = new byte[l]; Array.Copy(b, i + 4, r, 0, l); return r; }
    static byte[] Cambia(byte[] b, int desde, int cuantos, byte[] por) { List<byte> l = new List<byte>(b); l.RemoveRange(desde, cuantos); l.InsertRange(desde, por); return l.ToArray(); }
    // solo si el ajuste tiene la forma que se conoce: si Windows lo cambia, no se toca nada
    public static bool Puede { get { if (DePrueba) return true; if (Tienda.Es) return false; byte[] e = Cuerpo("bluelightreductionstate"), a = Cuerpo("settings"); return Busca(e, 0x43, 0x42, 1, 0) == 0 && Busca(e, 0xC6, 0x14) >= 4 && Busca(a, 0x43, 0x42, 1, 0) == 0; } }
    public static bool Prendida { get { return DePrueba ? Hecho != "no" : Busca(Cuerpo("bluelightreductionstate"), 0x43, 0x42, 1, 0, 0x10, 0) == 0; } }
    public static string Ajustes { get { byte[] a = DePrueba ? null : Cuerpo("settings"); return a == null ? "" : BitConverter.ToString(a).Replace("-", ""); } }
    public static void Devolver(string hex) { if (DePrueba || hex.Length < 8 || hex.Length % 2 != 0) return; byte[] b = new byte[hex.Length / 2]; for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(hex.Substring(2 * i, 2), 16); Graba("settings", b); }
    public static void Poner(bool si, int grados) {
        Hecho = si ? grados.ToString() : "no"; if (DePrueba || !Puede) return;
        if (si) {
            byte[] a = Cuerpo("settings"); if (Busca(a, 0x43, 0x42, 1, 0, 2, 1) == 0) a = Cambia(a, 4, 2, new byte[0]); // sin el horario de Windows, que la apagaría
            List<byte> v = new List<byte> { 0xCF, 0x28 }; Numero(v, grados * 2); int i = Busca(a, 0xCF, 0x28);
            byte[] igual = Cuerpo("settings"); if (i > 0) a = Cambia(a, i, 4, v.ToArray()); else { int j = Busca(a, 0xCA, 0x32); if (j < 0) j = a.Length - 1; a = Cambia(a, j, 0, v.ToArray()); } if (BitConverter.ToString(a) != BitConverter.ToString(igual)) Graba("settings", a);
        }
        byte[] e = Cuerpo("bluelightreductionstate"); bool esta = Busca(e, 0x43, 0x42, 1, 0, 0x10, 0) == 0; if (esta != si) Graba("bluelightreductionstate", si ? Cambia(e, 4, 0, new byte[] { 0x10, 0 }) : Cambia(e, 4, 2, new byte[0]));
    }
}

class Luz {
    public bool on; public string modo = "auto", duerme = "00:30", despierta = "08:00", desde = "21:00", hasta = "07:00", antes = ""; public int tono = 55; public bool juegos = true, videos = true;
    public static int Minutos(string h) { string[] p = (h ?? "").Split(':'); int a, b; return p.Length == 2 && int.TryParse(p[0], out a) && int.TryParse(p[1], out b) && a >= 0 && a < 24 && b >= 0 && b < 60 ? a * 60 + b : -1; }
    static double Sube(double x, double a, double b) { x = Math.Max(0, Math.Min(1, (x - a) / (b - a))); return x * x * (3 - 2 * x); }
    static double Del(double m) { return ((m - 720) % 1440 + 1440) % 1440; } // de mediodía a mediodía: la noche queda de corrido
    // 0 es el color normal y 1 el tono más cálido. Un poco al atardecer, y del todo antes de dormir
    public double Cuanto(double m, double salida, double puesta) {
        if (modo == "siempre") return 1; double u = Del(m);
        if (modo == "horario") { double a = Minutos(desde), largo = ((Minutos(hasta) - a) % 1440 + 1440) % 1440, x = ((m - a) % 1440 + 1440) % 1440, r = Math.Min(30, Math.Max(1, largo / 4)); return x > largo ? 0 : Math.Min(Sube(x, 0, r), 1 - Sube(x, largo - r, largo)); }
        double d = Del(Minutos(duerme)), w = Del(Minutos(despierta)); if (w <= d) w += 1440; double p = Del(puesta), s = Del(salida);
        double tarde = .45 * Sube(u, p - 30, p + 60) * (1 - Sube(u, s - 30, s + 30)); Func<double, double> cama = x => Sube(x, d - 120, d - 30) * (1 - Sube(x, w - 30, w + 30)); return Math.Max(tarde, Math.Max(cama(u), cama(u + 1440)));
    }
    public int Grados(double f) { int max = 5000 - 32 * tono; return (int)Math.Round(6500 - f * (6500 - max)); }
    // salida y puesta del sol en minutos del día local
    public static void Sol(DateTime dia, double lat, double lon, double huso, out double salida, out double puesta) {
        double g = 2 * Math.PI / 365 * (dia.DayOfYear - 1), ec = 229.18 * (.000075 + .001868 * Math.Cos(g) - .032077 * Math.Sin(g) - .014615 * Math.Cos(2 * g) - .040849 * Math.Sin(2 * g));
        double de = .006918 - .399912 * Math.Cos(g) + .070257 * Math.Sin(g) - .006758 * Math.Cos(2 * g) + .000907 * Math.Sin(2 * g) - .002697 * Math.Cos(3 * g) + .00148 * Math.Sin(3 * g), la = lat * Math.PI / 180;
        double c = Math.Cos(90.833 * Math.PI / 180) / (Math.Cos(la) * Math.Cos(de)) - Math.Tan(la) * Math.Tan(de); if (c < -1 || c > 1) { salida = 420; puesta = 1260; return; } // cerca de los polos hay días sin salida ni puesta
        double h = Math.Acos(c) * 180 / Math.PI, medio = 720 - 4 * lon - ec + huso; salida = ((medio - 4 * h) % 1440 + 1440) % 1440; puesta = ((medio + 4 * h) % 1440 + 1440) % 1440;
    }
}

partial class Solapita {
    Luz luz = new Luz(); DateTime proximaLuz, luzPausa, luzMuestra; int luzPuesta = -2; DateTime luzCambio; string luzPor = "", luzDicha = ""; double luzAhora;
    void LeerLuz() { string f = Path.Combine(datos, "luz.json"); LuzWindows.DePrueba = callada && Array.IndexOf(Environment.GetCommandLineArgs(), "--luzreal") < 0; try { if (File.Exists(f)) luz = js.Deserialize<Luz>(File.ReadAllText(f)) ?? luz; } catch (Exception x) { Registrar(x); } foreach (string h in new[] { luz.duerme, luz.despierta, luz.desde, luz.hasta }) if (Luz.Minutos(h) < 0) { bool on = luz.on; luz = new Luz { on = on, antes = luz.antes }; break; } AvisarLuz(true); }
    void GuardarLuz() { Escribir("luz.json", Encoding.UTF8.GetBytes(js.Serialize(luz))); }
    void SolDeHoy(out double s, out double p) { if (ciudad == null) { s = 390; p = 1170; } else Luz.Sol(DateTime.Now, ciudad.lat, ciudad.lon, TimeZoneInfo.Local.GetUtcOffset(DateTime.Now).TotalMinutes, out s, out p); }
    static readonly HashSet<string> DeVideo = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "vlc", "mpv", "mpc-hc", "mpc-hc64", "mpc-be64", "PotPlayerMini64", "PotPlayer64", "chrome", "msedge", "firefox", "brave", "comet", "opera", "vivaldi", "Netflix", "ApplicationFrameHost", "Microsoft.Media.Player", "Video.UI", "Plex", "Stremio", "kodi", "DisneyPlus", "PrimeVideo" };
    IntPtr miradaVideo; bool esVideo;
    string PausaPor() {
        if (DateTime.UtcNow < luzPausa) return "hora"; if (!PantallaCompleta()) return ""; IntPtr h = Programa.FrenteDePrueba ?? GetForegroundWindow();
        if (h != miradaVideo) { miradaVideo = h; esVideo = false; uint p; GetWindowThreadProcessId(h, out p); try { using (Process q = Process.GetProcessById((int)p)) esVideo = DeVideo.Contains(q.ProcessName); } catch (Exception) { } }
        return esVideo ? luz.videos ? "video" : "" : luz.juegos ? "juego" : "";
    }
    void PulsoLuz() {
        if (!lista || DateTime.UtcNow < proximaLuz) return; proximaLuz = DateTime.UtcNow.AddSeconds(1); if (!luz.on) return;
        double s, p; SolDeHoy(out s, out p); luzPor = PausaPor(); luzAhora = luz.Cuanto(DateTime.Now.TimeOfDay.TotalMinutes, s, p); double f = DateTime.UtcNow < luzMuestra ? 1 : luzPor != "" ? 0 : luzAhora;
        // pasos chicos: de a uno no se notan
        int k = f < .02 ? -1 : luz.Grados(f);
        // al tocar sus ajustes Windows puede apagarla por su cuenta: los primeros segundos se corrige. Después, si está apagada es porque la persona la apagó desde Windows
        if (luzPuesta > 0 && !LuzWindows.Prendida) { if (DateTime.UtcNow - luzCambio < TimeSpan.FromSeconds(6)) luzPuesta = -2; else { luz.on = false; luzPuesta = -2; GuardarLuz(); AvisarLuz(true); return; } }
        if (k == luzPuesta || k > 0 && luzPuesta > 0 && Math.Abs(k - luzPuesta) < 20) { AvisarLuz(false); return; }
        try { if (luzPuesta > 0 != k > 0 && luzPuesta != -2 || DateTime.UtcNow - luzCambio > TimeSpan.FromSeconds(6)) luzCambio = DateTime.UtcNow; LuzWindows.Poner(k > 0, k); luzPuesta = k; } catch (Exception x) { Registrar(x); proximaLuz = DateTime.UtcNow.AddMinutes(1); } AvisarLuz(false);
    }
    // al cerrar Solapita, Windows recupera el horario que tenía
    void ApagarLuz(bool cierra) { luzPuesta = -2; try { LuzWindows.Poner(false, 0); if (cierra && luz.antes != "") LuzWindows.Devolver(luz.antes); } catch (Exception x) { Registrar(x); } }
    void AvisarLuz(bool siempre) {
        string d = luz.on + luzPor + (int)(luzAhora * 100) + (luzPausa > DateTime.UtcNow); if (!siempre && d == luzDicha) return; luzDicha = d; double s, p; SolDeHoy(out s, out p); List<double> c = new List<double>(); for (int i = 0; i <= 96; i++) c.Add(Math.Round(luz.Cuanto((720 + i * 15) % 1440, s, p), 3));
        Mandar(new { op = "luz", puede = LuzWindows.Puede, on = luz.on, modo = luz.modo, tono = luz.tono, duerme = luz.duerme, despierta = luz.despierta, desde = luz.desde, hasta = luz.hasta, juegos = luz.juegos, videos = luz.videos, por = luz.on ? luzPor : "", hastaPausa = luzPausa > DateTime.UtcNow ? Idi.Hora(luzPausa.ToLocalTime()) : "", ahora = luzAhora, curva = c, puesta = (int)p, ciudad = ciudad != null, flux = luz.on && Process.GetProcessesByName("flux").Length > 0 });
    }
    void TocoLuz(Dictionary<string, object> m) {
        string k = T(m, "k"), v = T(m, "v"); bool si = v == "True"; if (k == "ajustes" || !LuzWindows.Puede) { Abrir("ms-settings:nightlight"); return; }
        switch (k) {
            case "on": if (si == luz.on) break; luz.on = si; luzPausa = DateTime.MinValue; if (si) { string a = LuzWindows.Ajustes; if (a != "" && luz.antes == "") luz.antes = a; luzPuesta = -2; luzMuestra = DateTime.UtcNow.AddSeconds(2); } else ApagarLuz(false); break;
            case "modo": if (v == "auto" || v == "horario" || v == "siempre") luz.modo = v; break;
            case "tono": { int n; if (int.TryParse(v, out n)) { luz.tono = Math.Max(0, Math.Min(100, n)); luzMuestra = DateTime.UtcNow.AddSeconds(2.5); } break; }
            case "duerme": if (Luz.Minutos(v) >= 0) luz.duerme = v; break; case "despierta": if (Luz.Minutos(v) >= 0) luz.despierta = v; break; case "desde": if (Luz.Minutos(v) >= 0) luz.desde = v; break; case "hasta": if (Luz.Minutos(v) >= 0) luz.hasta = v; break;
            case "juegos": luz.juegos = si; break; case "videos": luz.videos = si; break; case "pausa": luzPausa = luzPausa > DateTime.UtcNow ? DateTime.MinValue : DateTime.UtcNow.AddHours(1); luzMuestra = DateTime.MinValue; break;
        }
        GuardarLuz(); proximaLuz = DateTime.MinValue; PulsoLuz(); AvisarLuz(true);
    }
}
