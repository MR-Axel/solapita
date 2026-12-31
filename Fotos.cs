// Fotos en el chat: la IA dice en qué página está la imagen y Solapita la trae, solo cuando la persona pidió verla
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

static class Fotos {
    public const int Tope = 4000000;
    static readonly HttpClient web = Cliente();
    static HttpClient Cliente() {
        HttpClient c = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false, AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate }) { Timeout = TimeSpan.FromSeconds(14) };
        c.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Solapita"); c.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "text/html,image/webp,image/png,image/jpeg,*/*;q=0.8"); return c;
    }
    // saca de la respuesta las líneas FOTO: dirección | qué es
    public static List<string[]> Separar(ref string r) {
        List<string[]> l = new List<string[]>();
        r = Regex.Replace(r, @"(?:^|\n)[^\w\n]*FOTO:[^\n]*", delegate(Match m) {
            Match x = Regex.Match(m.Value, @"https://[^\s|<>""\)\]]+"); int b = m.Value.IndexOf('|'); Uri u;
            if (x.Success && l.Count < 3 && Uri.TryCreate(x.Value, UriKind.Absolute, out u) && !l.Exists(y => y[0] == u.AbsoluteUri)) l.Add(new[] { u.AbsoluteUri, b < 0 ? "" : m.Value.Substring(b + 1).Trim(' ', '*', '|', '\r') });
            return "";
        }).Trim(); return l;
    }
    // la dirección la propone una IA que leyó páginas ajenas: nunca a la red de la casa ni sin cifrar
    static async Task<bool> Publica(Uri u) {
        IPAddress ip; if (u.Scheme != "https" || !u.IsDefaultPort || u.UserInfo != "" || !u.Host.Contains(".") || IPAddress.TryParse(u.Host.Trim('[', ']'), out ip)) return false;
        foreach (IPAddress a in await Dns.GetHostAddressesAsync(u.Host)) if (!DeAfuera(a)) return false; return true;
    }
    public static bool DeAfuera(IPAddress a) {
        if (a.IsIPv4MappedToIPv6) a = a.MapToIPv4(); byte[] b = a.GetAddressBytes(); if (IPAddress.IsLoopback(a)) return false;
        if (a.AddressFamily == AddressFamily.InterNetworkV6) return (b[0] & 0xE0) == 0x20; // solo las públicas
        return !(b[0] == 0 || b[0] == 10 || b[0] == 127 || b[0] >= 224 || b[0] == 169 && b[1] == 254 || b[0] == 172 && b[1] >= 16 && b[1] < 32 || b[0] == 192 && b[1] == 168 || b[0] == 100 && b[1] >= 64 && b[1] < 128);
    }
    static async Task<Tuple<Uri, byte[]>> Bajar(Uri u) {
        for (int i = 0; i < 5; i++) {
            if (!await Publica(u)) return null;
            using (HttpResponseMessage r = await web.GetAsync(u, HttpCompletionOption.ResponseHeadersRead)) {
                int c = (int)r.StatusCode; if (c >= 300 && c < 400 && r.Headers.Location != null) { u = new Uri(u, r.Headers.Location); continue; } if (!r.IsSuccessStatusCode) return null;
                using (Stream s = await r.Content.ReadAsStreamAsync()) using (MemoryStream m = new MemoryStream()) { byte[] b = new byte[32768]; int n; while ((n = await s.ReadAsync(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > Tope) return null; } return Tuple.Create(u, m.ToArray()); }
            }
        } return null;
    }
    // por el contenido y no por lo que diga el sitio
    public static string Tipo(byte[] b) {
        if (b.Length < 64) return ""; if (b[0] == 0x89 && b[1] == 'P' && b[2] == 'N' && b[3] == 'G') return "image/png"; if (b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "image/jpeg"; if (b[0] == 'G' && b[1] == 'I' && b[2] == 'F' && b[3] == '8') return "image/gif";
        return b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P' ? "image/webp" : "";
    }
    // la imagen con la que la página se presenta al compartirla
    public static string Principal(string html) {
        string t = ""; foreach (Match m in Regex.Matches(html, @"<(?:meta|link)\b[^>]{0,2000}>", RegexOptions.IgnoreCase)) {
            if (!Regex.IsMatch(m.Value, @"[""'](og:image|og:image:url|og:image:secure_url|twitter:image|twitter:image:src|image_src)[""']", RegexOptions.IgnoreCase)) continue;
            Match c = Regex.Match(m.Value, @"\b(?:content|href)\s*=\s*(?:""([^""]+)""|'([^']+)')", RegexOptions.IgnoreCase); if (c.Success) { t = WebUtility.HtmlDecode(c.Groups[1].Value + c.Groups[2].Value).Trim(); break; }
        } return t;
    }
    // la imagen lista para mostrar, o vacío si la página no la deja sacar
    public static async Task<string> Traer(string url) {
        try {
            Tuple<Uri, byte[]> r = await Bajar(new Uri(url)); if (r == null) return ""; string t = Tipo(r.Item2);
            if (t == "") { string p = Principal(Encoding.UTF8.GetString(r.Item2)); Uri u; if (p == "" || !Uri.TryCreate(r.Item1, p, out u)) return ""; if (u.Scheme == "http") u = new UriBuilder(u) { Scheme = "https", Port = 443 }.Uri; r = await Bajar(u); if (r == null) return ""; t = Tipo(r.Item2); }
            return t == "" ? "" : "data:" + t + ";base64," + Convert.ToBase64String(r.Item2);
        } catch (Exception) { return ""; }
    }
}

partial class Solapita {
    // quedan mientras el juego siga abierto, junto a su respuesta; no se guardan en el disco
    readonly ConditionalWeakTable<string[], List<object>> fotosDe = new ConditionalWeakTable<string[], List<object>>();
    List<object> FotosDe(string[] t) { List<object> l; return fotosDe.TryGetValue(t, out l) ? l : new List<object>(); }
    async void TraerFotos(Partida j, string[] turno, List<string[]> pedidas) {
        List<object> l = new List<object>(); Func<int> donde = () => actual == j ? j.turnos.IndexOf(turno) : -1; if (donde() >= 0) Mandar(new { op = "jfotos", i = donde(), trae = true, fotos = l });
        Task<string>[] t = new Task<string>[pedidas.Count]; for (int n = 0; n < t.Length; n++) t[n] = Fotos.Traer(pedidas[n][0]); string[] r = await Task.WhenAll(t); if (IsDisposed) return;
        for (int n = 0; n < r.Length; n++) l.Add(new { src = r[n], t = Corto(pedidas[n][1], 120), url = pedidas[n][0], sitio = new Uri(pedidas[n][0]).Host.Replace("www.", "") });
        fotosDe.Remove(turno); fotosDe.Add(turno, l); if (donde() >= 0) Mandar(new { op = "jfotos", i = donde(), trae = false, fotos = l, juego = j.pid != 0 ? j.nombre : "" });
    }
    void FijarDireccion(string url) {
        Uri u; if (!Uri.TryCreate(url, UriKind.Absolute, out u) || !Pagina.Sirve(u.AbsoluteUri)) return; string antes = direccion; byte[] captura = ultima; try { direccion = u.AbsoluteUri; FijarPagina(); } finally { direccion = antes; ultima = captura; }
    }
    void FijarFoto(string src) {
        const string C = "data:image/png;base64,"; if (!src.StartsWith(C)) return; byte[] antes = ultima; try { ultima = Convert.FromBase64String(src.Substring(C.Length)); Fijar(); } catch (Exception x) { Registrar(x); } finally { ultima = antes; }
    }
}
