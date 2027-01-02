// Llevarse la configuración a otra PC, o compartirla. Lo privado va cifrado con una contraseña; lo que llega de afuera se revisa antes de guardarlo
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

static class Mochila {
    public class Caja { public int solapita = 1; public string version = "", fecha = ""; public bool privado; public int vueltas; public string sal = "", iv = "", firma = "", datos = ""; }
    public const string Extension = ".solapita", Junto = "mi-configuracion.solapita"; static JavaScriptSerializer Js { get { return new JavaScriptSerializer { MaxJsonLength = 60000000 }; } }
    static readonly string[] Publicos = { "general.json", "transparencia.txt", "ancho.txt", "anchoabajo.txt", "posicion.txt", "lado.txt", "donde.json", "orden.json", "maxima.txt", "logo.txt", "buscador.json", "busqueda.json", "macros.json", "mis-juegos.json" };
    static readonly string[] Privados = { "notas.json", "calendarios.json", "clima.json", "accesos.json", "barra.json", "inicio.json", "menu.json", "alavista.json", "luz.json", "idioma.txt", "ajustes.txt", "ia.txt", "modelo.txt", "logo.png" };
    static readonly Regex Suelto = new Regex(@"^(mods|juegos)/[a-z0-9_-]{1,90}\.json$");
    public static bool Permitido(string n, bool privado) { return Array.IndexOf(Publicos, n) >= 0 || privado && Array.IndexOf(Privados, n) >= 0 || Suelto.IsMatch(n) && (privado || n.StartsWith("mods/")) && !n.StartsWith("mods/vivo-"); }

    // las rutas de la carpeta de usuario viajan sin el nombre de la persona, y en la otra PC apuntan a la suya
    const string Casa = "%USERPROFILE%"; static string Hogar { get { return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); } }
    static string Sale(string t) { return Regex.Replace(t, Regex.Escape(Hogar) + @"(?=\\|/|$)", Casa.Replace("$", "$$"), RegexOptions.IgnoreCase); } static string Entra(string t) { return t.Replace(Casa, Hogar); }
    static object Recorre(object o, Func<string, string> f) { string s = o as string; if (s != null) return f(s); IDictionary<string, object> d = o as IDictionary<string, object>; if (d != null) { Dictionary<string, object> r = new Dictionary<string, object>(); foreach (KeyValuePair<string, object> x in d) r[x.Key] = Recorre(x.Value, f); return r; } IEnumerable l = o as IEnumerable; if (l != null) { List<object> r = new List<object>(); foreach (object x in l) r.Add(Recorre(x, f)); return r; } return o; }
    static string Json(string t, Func<string, string> f) { JavaScriptSerializer j = Js; return j.Serialize(Recorre(j.DeserializeObject(t), f)); }

    public static Dictionary<string, string> Juntar(string datos, bool privado) {
        Dictionary<string, string> r = new Dictionary<string, string>(); List<string> n = new List<string>(Publicos); if (privado) n.AddRange(Privados); foreach (string c in new[] { "mods", "juegos" }) if (Directory.Exists(Path.Combine(datos, c))) foreach (string f in Directory.GetFiles(Path.Combine(datos, c), "*.json")) n.Add(c + "/" + Path.GetFileName(f));
        foreach (string k in n) {
            if (!Permitido(k, privado)) continue; string f = Path.Combine(datos, k.Replace('/', '\\')); try {
                if (k == "calendarios.json") { f = Path.Combine(datos, "calendarios.dat"); if (File.Exists(f)) r[k] = Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(f), null, DataProtectionScope.CurrentUser)); continue; }
                if (!File.Exists(f) || new FileInfo(f).Length > 2000000) continue; if (k == "logo.png") { r[k] = Convert.ToBase64String(File.ReadAllBytes(f)); continue; } string t = File.ReadAllText(f, Encoding.UTF8).TrimStart('\uFEFF'); if (k.EndsWith(".json")) t = Json(t, Sale);
                if (!privado && k == "busqueda.json") { Filtro b = Js.Deserialize<Filtro>(t); b.nunca = ""; t = Js.Serialize(b); } if (!privado && k == "logo.txt" && t.Trim() == "imagen") continue; r[k] = t;
            } catch (Exception) { } // un archivo roto no frena a los demás
        } return r;
    }
    static byte[] Comprime(byte[] b) { using (MemoryStream m = new MemoryStream()) { using (GZipStream g = new GZipStream(m, CompressionMode.Compress)) g.Write(b, 0, b.Length); return m.ToArray(); } }
    static byte[] Descomprime(byte[] b) { using (GZipStream g = new GZipStream(new MemoryStream(b), CompressionMode.Decompress)) using (MemoryStream m = new MemoryStream()) { byte[] t = new byte[65536]; int n; while ((n = g.Read(t, 0, t.Length)) > 0) { m.Write(t, 0, n); if (m.Length > 40000000) throw new InvalidDataException(Idi.T("El archivo es demasiado grande.")); } return m.ToArray(); } }
    static byte[][] Claves(string clave, byte[] sal, int vueltas) { using (Rfc2898DeriveBytes d = new Rfc2898DeriveBytes(clave, sal, vueltas, HashAlgorithmName.SHA256)) return new[] { d.GetBytes(32), d.GetBytes(32) }; }
    static byte[] Une(params byte[][] l) { using (MemoryStream m = new MemoryStream()) { foreach (byte[] b in l) m.Write(b, 0, b.Length); return m.ToArray(); } }
    public static byte[] Cerrar(Dictionary<string, string> archivos, bool privado, string clave, string version) {
        Caja c = new Caja { privado = privado, version = version, fecha = DateTime.Now.ToString("yyyy-MM-dd") }; byte[] b = Comprime(Encoding.UTF8.GetBytes(Js.Serialize(archivos)));
        if (privado) { if ((clave ?? "").Length < 8) throw new Exception(Idi.T("La contraseña necesita al menos 8 letras o números.")); byte[] sal = new byte[16], iv; using (RNGCryptoServiceProvider r = new RNGCryptoServiceProvider()) r.GetBytes(sal); c.vueltas = 300000; byte[][] k = Claves(clave, sal, c.vueltas); using (AesCryptoServiceProvider a = new AesCryptoServiceProvider { KeySize = 256, Key = k[0] }) { a.GenerateIV(); iv = a.IV; using (ICryptoTransform t = a.CreateEncryptor()) b = t.TransformFinalBlock(b, 0, b.Length); } using (HMACSHA256 h = new HMACSHA256(k[1])) c.firma = Convert.ToBase64String(h.ComputeHash(Une(sal, iv, b))); c.sal = Convert.ToBase64String(sal); c.iv = Convert.ToBase64String(iv); }
        c.datos = Convert.ToBase64String(b); return Encoding.UTF8.GetBytes(Js.Serialize(c));
    }
    public static Caja Mirar(byte[] f) { if (f.Length > 50000000) throw new Exception(Idi.T("El archivo es demasiado grande.")); Caja c; try { c = Js.Deserialize<Caja>(Encoding.UTF8.GetString(f)); } catch (Exception) { c = null; } if (c == null || string.IsNullOrEmpty(c.datos)) throw new Exception(Idi.T("Ese archivo no es una configuración de Solapita.")); if (c.solapita > 1) throw new Exception(Idi.T("Es de una versión más nueva de Solapita. Actualizala primero.")); return c; }
    public static Dictionary<string, string> Abrir(Caja c, string clave) {
        byte[] b = Convert.FromBase64String(c.datos); if (c.privado) {
            byte[] sal = Convert.FromBase64String(c.sal), iv = Convert.FromBase64String(c.iv), firma = Convert.FromBase64String(c.firma); if (c.vueltas < 1000 || c.vueltas > 3000000 || sal.Length != 16 || iv.Length != 16) throw new Exception(Idi.T("El archivo está dañado.")); byte[][] k = Claves(clave ?? "", sal, c.vueltas); byte[] h; using (HMACSHA256 m = new HMACSHA256(k[1])) h = m.ComputeHash(Une(sal, iv, b)); int dif = firma.Length ^ h.Length; for (int i = 0; i < Math.Min(firma.Length, h.Length); i++) dif |= firma[i] ^ h[i]; if (dif != 0) throw new UnauthorizedAccessException(Idi.T("La contraseña no es esa."));
            using (AesCryptoServiceProvider a = new AesCryptoServiceProvider { KeySize = 256, Key = k[0], IV = iv }) using (ICryptoTransform t = a.CreateDecryptor()) b = t.TransformFinalBlock(b, 0, b.Length);
        }
        Dictionary<string, string> r = Js.Deserialize<Dictionary<string, string>>(Encoding.UTF8.GetString(Descomprime(b))), v = new Dictionary<string, string>(); if (r == null || r.Count > 600) throw new Exception(Idi.T("El archivo está dañado.")); foreach (KeyValuePair<string, string> x in r) if (x.Value != null && x.Value.Length < 3000000 && Permitido(x.Key, c.privado)) v[x.Key] = x.Value; return v;
    }
    // un programa o acceso solo entra si es una página, una app instalada o un archivo de esta PC; nunca algo de la red
    public static bool Existe(string r) { if (string.IsNullOrEmpty(r) || r.StartsWith(@"\\") || r.StartsWith("//")) return false; if (r.StartsWith("http://") || r.StartsWith("https://")) { Uri u; return Uri.TryCreate(r, UriKind.Absolute, out u); } if (r.StartsWith(@"shell:AppsFolder\", StringComparison.OrdinalIgnoreCase)) { try { using (Bitmap b = Inferior.DeWindows(r, 16)) return b != null; } catch (Exception) { return false; } } return Regex.IsMatch(r, @"^[A-Za-z]:\\") && (File.Exists(r) || Directory.Exists(r)); }
    static bool Queda(Inferior.Fijo f) { if (f == null) return false; f.ruta = f.ruta ?? ""; f.exe = f.exe ?? ""; f.id = f.id ?? ""; f.n = f.n ?? ""; if (f.hijos != null) { f.hijos.RemoveAll(x => x == null || x.hijos != null || !Queda(x)); return f.hijos.Count > 0; } if (Existe(f.ruta)) return true; if (Existe(f.exe)) { f.ruta = f.exe; return true; } return false; }
    static string Revisa(string n, string t) {
        JavaScriptSerializer j = Js; if (n.EndsWith(".txt")) { t = t.Trim(); return t.Length <= 60 && Regex.IsMatch(t, @"^[\w.,:%+ -]*$") ? t : null; } if (n == "logo.png") { byte[] b = Convert.FromBase64String(t); using (Image i = Image.FromStream(new MemoryStream(b))) return i.Width <= 4000 && i.Height <= 4000 ? t : null; } t = Json(t, Entra);
        if (n == "general.json") { Dictionary<string, bool> g = new Dictionary<string, bool>(); foreach (KeyValuePair<string, object> x in j.Deserialize<Dictionary<string, object>>(t)) if (x.Value is bool && Regex.IsMatch(x.Key, "^[a-z0-9]{1,20}$")) g[x.Key] = (bool)x.Value; return j.Serialize(g); }
        if (n == "barra.json") { List<Inferior.Fijo> l = j.Deserialize<List<Inferior.Fijo>>(t); l.RemoveAll(f => !Queda(f)); return j.Serialize(l); } if (n == "accesos.json") { Accesos a = j.Deserialize<Accesos>(t); a.propios.RemoveAll(x => x == null || !Existe(x.destino)); return j.Serialize(a); }
        if (n == "macros.json") { List<Macro> l = j.Deserialize<List<Macro>>(t); if (l.Count > 400) l.RemoveRange(400, l.Count - 400); return j.Serialize(l.ConvertAll(m => new { id = m.id, nombre = m.nombre, pregunta = m.pregunta, juego = m.juego, zona = m.zona, minutos = 0, tecla = m.tecla, salida = m.salida })); } if (n.StartsWith("mods/")) return j.Serialize(ModJuego.Leer(t));
        if (n == "notas.json" || n == "calendarios.json" || n == "inicio.json" || n == "mis-juegos.json") { if (!(j.DeserializeObject(t) is object[])) return null; } return t;
    }
    // todo se revisa antes; lo que había queda en una copia por si hay que volver
    public static int Poner(string datos, Dictionary<string, string> archivos) {
        Dictionary<string, byte[]> van = new Dictionary<string, byte[]>(); foreach (KeyValuePair<string, string> x in archivos) { string t; try { t = Revisa(x.Key, x.Value); } catch (Exception) { t = null; } if (t == null) continue; if (x.Key == "calendarios.json") van["calendarios.dat"] = ProtectedData.Protect(Encoding.UTF8.GetBytes(t), null, DataProtectionScope.CurrentUser); else van[x.Key] = x.Key == "logo.png" ? Convert.FromBase64String(t) : Encoding.UTF8.GetBytes(t); }
        Directory.CreateDirectory(datos); string copia = Path.Combine(datos, "respaldo"); try { if (Directory.Exists(copia)) Directory.Delete(copia, true); } catch (IOException) { } Directory.CreateDirectory(copia); List<string> nuevos = new List<string>();
        foreach (string k in van.Keys) { string f = Path.Combine(datos, k.Replace('/', '\\')), c = Path.Combine(copia, k.Replace('/', '\\')); Directory.CreateDirectory(Path.GetDirectoryName(f)); Directory.CreateDirectory(Path.GetDirectoryName(c)); if (File.Exists(f)) File.Copy(f, c, true); else nuevos.Add(k); } File.WriteAllLines(Path.Combine(copia, "nuevos.lst"), nuevos.ToArray());
        try { foreach (KeyValuePair<string, byte[]> x in van) { string f = Path.Combine(datos, x.Key.Replace('/', '\\')), t = f + ".tmp"; File.WriteAllBytes(t, x.Value); if (File.Exists(f)) File.Delete(f); File.Move(t, f); } } catch (Exception) { Deshacer(datos); throw; } return van.Count;
    }
    public static bool HayCopia(string datos) { return File.Exists(Path.Combine(datos, @"respaldo\nuevos.lst")); }
    public static void Deshacer(string datos) {
        string copia = Path.Combine(datos, "respaldo"); if (!HayCopia(datos)) return; foreach (string k in File.ReadAllLines(Path.Combine(copia, "nuevos.lst"))) if (k != "" && (Permitido(k, true) || k == "calendarios.dat")) try { File.Delete(Path.Combine(datos, k.Replace('/', '\\'))); } catch (IOException) { }
        foreach (string c in Directory.GetFiles(copia, "*", SearchOption.AllDirectories)) { string k = c.Substring(copia.Length + 1); if (k != "nuevos.lst") { string f = Path.Combine(datos, k); Directory.CreateDirectory(Path.GetDirectoryName(f)); File.Copy(c, f, true); } } try { Directory.Delete(copia, true); } catch (IOException) { }
    }
    // entre que se acepta y se reinicia, lo que llega espera cifrado para este usuario
    static string Espera(string datos) { return Path.Combine(datos, "traer.dat"); }
    public static void Dejar(string datos, Dictionary<string, string> a) { Directory.CreateDirectory(datos); File.WriteAllBytes(Espera(datos), ProtectedData.Protect(Encoding.UTF8.GetBytes(Js.Serialize(a)), null, DataProtectionScope.CurrentUser)); }
    public static void Tomar(string datos, Action<Exception> registra) { string f = Espera(datos); if (!File.Exists(f)) return; try { string t = Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(f), null, DataProtectionScope.CurrentUser)); if (t == "\"deshacer\"") Deshacer(datos); else Poner(datos, Js.Deserialize<Dictionary<string, string>>(t)); } catch (Exception x) { registra(x); } finally { try { File.Delete(f); } catch (IOException) { } } }
    public static void DejarDeshacer(string datos) { File.WriteAllBytes(Espera(datos), ProtectedData.Protect(Encoding.UTF8.GetBytes("\"deshacer\""), null, DataProtectionScope.CurrentUser)); }

    // ---- el programa, para una PC que no lo tiene
    static readonly string[] Propios = { "Solapita.exe", "Solapita.exe.config", "Microsoft.Web.WebView2.Core.dll", "Microsoft.Web.WebView2.WinForms.dll", "WebView2Loader.dll", "solapita.ico", "LEEME.txt" };
    static List<string> DelPrograma(string d) { List<string> r = new List<string>(); foreach (string f in Propios) if (File.Exists(Path.Combine(d, f))) r.Add(f); foreach (string c in new[] { "web", "licencias" }) if (Directory.Exists(Path.Combine(d, c))) foreach (string f in Directory.GetFiles(Path.Combine(d, c))) r.Add(c + "\\" + Path.GetFileName(f)); return r; }
    public static void Zip(string destino, string programa, byte[] caja) {
        string t = destino + ".tmp"; using (ZipArchive z = new ZipArchive(File.Create(t), ZipArchiveMode.Create)) { foreach (string f in DelPrograma(programa)) z.CreateEntryFromFile(Path.Combine(programa, f), "Solapita/" + f.Replace('\\', '/')); using (Stream s = z.CreateEntry("Solapita/" + Junto).Open()) s.Write(caja, 0, caja.Length); byte[] l = Encoding.UTF8.GetBytes(Idi.T("1. Descomprimí esta carpeta: clic derecho, Extraer todo.\r\n2. Abrí Solapita.exe.\r\n3. Te pregunta si querés traer la configuración. Si tiene datos privados, pide la contraseña.\r\n")); using (Stream s = z.CreateEntry(Idi.T("LEER PRIMERO") + ".txt").Open()) s.Write(l, 0, l.Length); } if (File.Exists(destino)) File.Delete(destino); File.Move(t, destino);
    }
    public static string Instalada { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Solapita"); } }
    public static bool YaInstalada { get { return string.Equals(Path.GetFullPath(Application.StartupPath).TrimEnd('\\'), Instalada, StringComparison.OrdinalIgnoreCase); } }
    // copia sus propios archivos a la carpeta de programas del usuario y deja el acceso en Inicio. No pide permisos de administrador ni baja nada
    public static string Instalar() {
        string d = Instalada, yo = Application.StartupPath; foreach (string f in DelPrograma(yo)) { string x = Path.Combine(d, f); Directory.CreateDirectory(Path.GetDirectoryName(x)); File.Copy(Path.Combine(yo, f), x, true); } string exe = Path.Combine(d, "Solapita.exe");
        object sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")), a = sh.GetType().InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, sh, new object[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Solapita.lnk") }); foreach (string[] p in new[] { new[] { "TargetPath", exe }, new[] { "WorkingDirectory", d }, new[] { "IconLocation", Path.Combine(d, "solapita.ico") } }) a.GetType().InvokeMember(p[0], System.Reflection.BindingFlags.SetProperty, null, a, new object[] { p[1] }); a.GetType().InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, a, null);
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Programa.Quitar)) { k.SetValue("DisplayName", "Solapita"); k.SetValue("DisplayIcon", Path.Combine(d, "solapita.ico")); k.SetValue("Publisher", "Axel Rosso"); k.SetValue("InstallLocation", d); k.SetValue("UninstallString", "\"" + exe + "\" --desinstalar"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); } return exe;
    }
    // doble clic en un archivo .solapita lo abre con Solapita
    public static void Asociar(string exe) { try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + Extension)) k.SetValue("", "Solapita.Configuracion"); using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\Solapita.Configuracion")) { k.SetValue("", Idi.T("Configuración de Solapita")); using (RegistryKey i = k.CreateSubKey("DefaultIcon")) i.SetValue("", "\"" + exe + "\",0"); using (RegistryKey o = k.CreateSubKey(@"shell\open\command")) o.SetValue("", "\"" + exe + "\" \"%1\""); } } catch (Exception) { } }
    public static void Desasociar() { try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\Solapita.Configuracion", false); using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\" + Extension)) if (k == null || k.GetValue("") as string != "Solapita.Configuracion") return; Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\" + Extension, false); } catch (Exception) { } }
}

// la ventana que pregunta antes de traer nada
class Importador : Form {
    readonly TextBox clave = new TextBox { UseSystemPasswordChar = true }; readonly Label error = new Label(); readonly CheckBox instala = new CheckBox(); readonly Button si = new Button(), no = new Button(); public Dictionary<string, string> Trae; public bool Instala { get { return instala.Visible && instala.Checked; } } bool ofrece;
    public Importador(byte[] archivo, bool puedeInstalar) {
        Mochila.Caja c = Mochila.Mirar(archivo); ofrece = puedeInstalar; bool os = Solapita.Oscuro(); float e; using (Graphics g = CreateGraphics()) e = g.DpiX / 96f; Color fondo = os ? Color.FromArgb(27, 33, 38) : Color.FromArgb(238, 242, 245), campo = os ? Color.FromArgb(40, 49, 55) : Color.White, tinta = os ? Color.FromArgb(233, 237, 239) : Color.FromArgb(26, 34, 40), suave = os ? Color.FromArgb(160, 172, 180) : Color.FromArgb(80, 94, 104), viva = os ? Color.FromArgb(102, 194, 187) : Color.FromArgb(15, 116, 109);
        Text = Idi.T("Traer configuración"); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.None; BackColor = fondo; ForeColor = tinta; Font = new Font("Segoe UI", 10); TopMost = true; try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        int x = (int)(24 * e), w = (int)(412 * e), y = (int)(20 * e); Func<string, Color, float, int, Label> texto = (t, k, pt, al) => { Label l = new Label { Text = t, ForeColor = k, Font = new Font(pt > 11 ? "Segoe UI Semibold" : "Segoe UI", pt), Bounds = new Rectangle(x, y, w, (int)(al * e)), UseMnemonic = false }; Controls.Add(l); y += (int)(al * e); return l; };
        texto(Idi.T(c.privado ? "Tu configuración, con datos privados" : "Una configuración para compartir"), tinta, 13, 30); DateTime f; texto(DateTime.TryParse(c.fecha, out f) ? Idi.T("Guardada el {0}", f.ToString("d", new System.Globalization.CultureInfo(Idi.Cultura))) : "", suave, 9.5f, 26);
        texto(Idi.T(c.privado ? "Trae apariencia, barras, atajos, notas, calendarios, accesos y programas fijados. Reemplaza lo que haya en esta PC; antes guardo una copia." : "Trae apariencia, barras, atajos de juegos y mods. No toca tus notas ni tus calendarios; antes guardo una copia."), tinta, 10, 66);
        if (c.privado) { texto(Idi.T("Contraseña"), suave, 9.5f, 22); Panel p = new Panel { BackColor = campo, Bounds = new Rectangle(x, y, w, (int)(36 * e)) }; clave.BorderStyle = BorderStyle.None; clave.BackColor = campo; clave.ForeColor = tinta; clave.Font = new Font("Segoe UI", 11); clave.Bounds = new Rectangle((int)(10 * e), (int)(8 * e), w - (int)(20 * e), (int)(24 * e)); p.Controls.Add(clave); Controls.Add(p); y += (int)(44 * e); }
        instala.Text = Idi.T("Instalar Solapita en esta PC"); instala.Checked = true; instala.Visible = puedeInstalar; instala.Bounds = new Rectangle(x, y, w, (int)(28 * e)); instala.FlatStyle = FlatStyle.System; instala.ForeColor = tinta; if (puedeInstalar) { Controls.Add(instala); y += (int)(34 * e); }
        error.ForeColor = Color.FromArgb(224, 138, 114); error.Bounds = new Rectangle(x, y, w, (int)(24 * e)); error.UseMnemonic = false; Controls.Add(error); y += (int)(28 * e); int b = (int)(130 * e), h = (int)(36 * e); foreach (Button q in new[] { no, si }) { q.FlatStyle = FlatStyle.Flat; q.FlatAppearance.BorderSize = 0; q.Size = new Size(b, h); q.Cursor = Cursors.Hand; Controls.Add(q); }
        si.Text = Idi.T("Traer"); si.BackColor = viva; si.ForeColor = os ? Color.FromArgb(20, 28, 32) : Color.White; si.Location = new Point(x + w - b, y); no.Text = Idi.T("Ahora no"); no.BackColor = campo; no.ForeColor = tinta; no.Location = new Point(x + w - 2 * b - (int)(10 * e), y); ClientSize = new Size(w + 2 * x, y + h + (int)(20 * e)); AcceptButton = si; CancelButton = no; no.DialogResult = DialogResult.Cancel;
        si.Click += delegate { Cursor = Cursors.WaitCursor; error.Text = ""; try { Trae = Mochila.Abrir(c, clave.Text); DialogResult = DialogResult.OK; } catch (Exception k) { error.Text = k is UnauthorizedAccessException ? k.Message : k is CryptographicException || k is FormatException || k is InvalidDataException ? Idi.T("El archivo está dañado.") : k.Message; clave.SelectAll(); clave.Focus(); } finally { Cursor = Cursors.Default; } }; Shown += delegate { Activate(); if (c.privado) clave.Focus(); };
    }
    protected override void OnHandleCreated(EventArgs a) { base.OnHandleCreated(a); int o = Solapita.Oscuro() ? 1 : 0; DwmSetWindowAttribute(Handle, 20, ref o, 4); }
    public static Importador Abrir(string ruta, bool puedeInstalar) { return new Importador(File.ReadAllBytes(ruta), puedeInstalar); }
    public string Probar(string k) { clave.Text = k; si.PerformClick(); return error.Text; }
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
}

partial class Solapita {
    public static readonly uint LlegaConfig = RegisterWindowMessage("SolapitaTraer");
    static string Version0 { get { return System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3); } }
    void DecirMochila(string t, bool mal) { Mandar(new { op = "mochila", texto = t, mal = mal }); }
    void Exportar(Dictionary<string, object> m) {
        if (dialogo) return; bool priv = T(m, "priv") == "True", prog = T(m, "prog") == "True" && !Tienda.Es; string clave = T(m, "clave"), destino = T(m, "a"); dialogo = true; try {
            if (!callada || destino == "") using (SaveFileDialog s = new SaveFileDialog { Title = Idi.T("Guardar tu configuración"), FileName = (priv ? Idi.T("Mi Solapita") : "Solapita") + " " + DateTime.Now.ToString("yyyy-MM-dd") + (prog ? ".zip" : Mochila.Extension), Filter = prog ? "ZIP|*.zip" : "Solapita|*" + Mochila.Extension, OverwritePrompt = true }) { if (s.ShowDialog(this) != DialogResult.OK) return; destino = s.FileName; }
            if (inf != null) inf.Guarda(); byte[] b = Mochila.Cerrar(Mochila.Juntar(datos, priv), priv, clave, Version0); if (prog) Mochila.Zip(destino, Application.StartupPath, b); else File.WriteAllBytes(destino, b); if (!callada && !Tienda.Es) Mochila.Asociar(Application.ExecutablePath); DecirMochila(Idi.T("Listo: {0}", Path.GetFileName(destino)), false);
        } catch (Exception x) { Registrar(x); DecirMochila(x.Message, true); } finally { dialogo = false; }
    }
    void Importar(string ruta, string clave) {
        if (dialogo) return; dialogo = true; try {
            if (ruta == "") using (OpenFileDialog o = new OpenFileDialog { Title = Idi.T("Elegí una configuración de Solapita"), Filter = "Solapita|*" + Mochila.Extension }) { if (o.ShowDialog(this) != DialogResult.OK) return; ruta = o.FileName; }
            using (Importador i = Importador.Abrir(ruta, false)) { if (callada) { i.Show(); string er = i.Probar(clave); if (er != "") { DecirMochila(er, true); return; } } else if (i.ShowDialog() != DialogResult.OK) return; Mochila.Dejar(datos, i.Trae); } Reabrir();
        } catch (Exception x) { Registrar(x); DecirMochila(x.Message, true); } finally { dialogo = false; }
    }
    // los cambios entran con Solapita cerrada: se cierra y abre otra vez
    void Reabrir() { if (callada) { DecirMochila("reabrir", false); return; } SalirBien(); System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Application.ExecutablePath, "--traer") { UseShellExecute = false }).Dispose(); Close(); }
    void TocoMochila(Dictionary<string, object> m) { string q = T(m, "que"); if (q == "exporta") Exportar(m); else if (q == "importa") Importar(callada ? T(m, "a") : "", T(m, "clave")); else if (q == "deshacer" && Mochila.HayCopia(datos)) { Mochila.DejarDeshacer(datos); Reabrir(); } }
    void LlegoConfig() { try { string f = Path.Combine(datos, "llega.txt"); if (!File.Exists(f)) return; string r = File.ReadAllText(f).Trim(); File.Delete(f); if (File.Exists(r)) Importar(r, ""); } catch (Exception x) { Registrar(x); } }
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern uint RegisterWindowMessage(string s);
}
