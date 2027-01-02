// Programas que siguen abiertos sin ventana, y cerrar una aplicación del todo
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Fondo {
    // cerrar una ventana no siempre cierra el programa: muchos se esconden al lado del reloj. Primero se pide bien, y a la fuerza solo si no quedó nada a la vista
    static readonly string[] Ajenos = { "python", "pythonw", "java", "javaw", "node", "powershell", "pwsh", "cmd", "wscript", "cscript", "msedgewebview2", "applicationframehost", "explorer", "solapita" };
    public static bool SePuede(string exe) { return exe != "" && !exe.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\", StringComparison.OrdinalIgnoreCase) && Array.IndexOf(Ajenos, Path.GetFileNameWithoutExtension(exe).ToLowerInvariant()) < 0; }
    public static string Exe(uint pid) { IntPtr q = OpenProcess(0x1000, false, pid); if (q == IntPtr.Zero) return ""; try { StringBuilder b = new StringBuilder(1024); int n = 1024; return QueryFullProcessImageName(q, 0, b, ref n) ? b.ToString() : ""; } finally { CloseHandle(q); } }
    static string IdDe(uint pid) { IntPtr q = OpenProcess(0x1000, false, pid); if (q == IntPtr.Zero) return ""; try { uint n = 300; StringBuilder b = new StringBuilder(300); return GetApplicationUserModelId(q, ref n, b) == 0 ? b.ToString() : ""; } finally { CloseHandle(q); } }
    static uint[] Pids() { uint[] a = new uint[4096]; uint n; return EnumProcesses(a, (uint)a.Length * 4, out n) ? Cortar(a, (int)n / 4) : new uint[0]; } static uint[] Cortar(uint[] a, int n) { Array.Resize(ref a, n); return a; }
    static bool Mia(uint pid) { uint s, y; return ProcessIdToSessionId(pid, out s) && ProcessIdToSessionId((uint)Process.GetCurrentProcess().Id, out y) && s == y; }
    // los procesos de una aplicación: por su archivo, o por su identificador si es de la Store
    public static List<uint> De(string exe, string id) { List<uint> r = new List<uint>(); bool tienda = id.IndexOf('!') > 0; foreach (uint p in Pids()) { string e = Exe(p); if (e != "" && SePuede(e) && (exe != "" ? string.Equals(e, exe, StringComparison.OrdinalIgnoreCase) : tienda && e.IndexOf("\\WindowsApps\\", StringComparison.OrdinalIgnoreCase) > 0 && string.Equals(IdDe(p), id, StringComparison.OrdinalIgnoreCase)) && Mia(p)) r.Add(p); } return r; }
    static List<IntPtr> Ventanas(ICollection<uint> pids, bool vistas) { List<IntPtr> l = new List<IntPtr>(); EnumWindows(delegate(IntPtr h, IntPtr x) { uint p; GetWindowThreadProcessId(h, out p); if (pids.Contains(p) && (!vistas || IsWindowVisible(h) && GetWindowTextLength(h) > 0 && !Tapada(h))) l.Add(h); return true; }, IntPtr.Zero); return l; }
    static bool Tapada(IntPtr h) { int c; return DwmGetWindowAttribute(h, 14, out c, 4) == 0 && c != 0; }
    public static void Cerrar(List<uint> pids, Action<Exception> registra, Action<bool> listo) {
        if (pids.Count == 0) return; HashSet<uint> mios = new HashSet<uint>(pids); IntPtr pantalla = GetThreadDesktop(GetCurrentThreadId()); Thread t = new Thread(delegate() {
            bool bien = true; try {
                SetThreadDesktop(pantalla); Func<bool> quedan = () => { foreach (uint p in mios) if (Exe(p) != "") return true; return false; }; Func<int, bool> espera = ms => { DateTime h = DateTime.UtcNow.AddMilliseconds(ms); while (DateTime.UtcNow < h) { if (!quedan()) return true; Thread.Sleep(80); } return !quedan(); };
                foreach (IntPtr h in Ventanas(mios, true)) PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); if (espera(2500)) return;
                // si sigue algo a la vista es que pregunta por guardar, o es otra ventana suya: no se toca
                if (Ventanas(mios, true).Count > 0) return; IntPtr r; foreach (IntPtr h in Ventanas(mios, false)) { SendMessageTimeout(h, 0x11, IntPtr.Zero, new IntPtr(1), 2, 1000, out r); if (IsWindow(h)) SendMessageTimeout(h, 0x16, new IntPtr(1), new IntPtr(1), 2, 1500, out r); if (!quedan()) return; } // como al apagar la PC: guardan y salen
                if (espera(2000) || Ventanas(mios, true).Count > 0) return; foreach (uint p in mios) try { using (Process x = Process.GetProcessById((int)p)) if (!x.HasExited) x.Kill(); } catch (ArgumentException) { } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception x) { bien = false; registra(x); }
            } catch (Exception x) { bien = false; registra(x); } finally { listo(bien); }
        }) { IsBackground = true }; t.Start();
    }

    // Windows anota qué programas pusieron un ícono al lado del reloj, con su dibujo. Los que están abiertos y no se lo avisaron a Solapita salen de ahí
    public static List<Bandeja.Icono> Mirar() {
        List<Bandeja.Icono> r = new List<Bandeja.Icono>(); Dictionary<string, uint> abiertos = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase); foreach (uint p in Pids()) { string e = Exe(p); if (e != "" && SePuede(e) && !abiertos.ContainsKey(e) && Mia(p)) abiertos[e] = p; }
        foreach (Anotado a in Anotados()) { uint p; if (!abiertos.TryGetValue(a.exe, out p) || r.Exists(x => string.Equals(x.exe, a.exe, StringComparison.OrdinalIgnoreCase))) continue; Bitmap b = null; if (a.foto != null) try { using (Image i = Image.FromStream(new MemoryStream(a.foto))) b = new Bitmap(i); } catch (ArgumentException) { } if (b == null) try { b = Inferior.DeWindows(a.exe, 32); } catch (Exception) { } if (b == null) continue; string n = ""; try { n = FileVersionInfo.GetVersionInfo(a.exe).FileDescription ?? ""; } catch (IOException) { } r.Add(new Bandeja.Icono { exe = a.exe, pid = p, fondo = true, img = b, dice = n != "" ? n : Path.GetFileNameWithoutExtension(a.exe) }); } return r;
    }
    class Anotado { public string exe; public byte[] foto; public bool vista; }
    static List<Anotado> Anotados() {
        List<Anotado> r = new List<Anotado>(); using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings")) if (k != null) foreach (string n in k.GetSubKeyNames()) using (RegistryKey a = k.OpenSubKey(n)) { string e = a == null ? null : a.GetValue("ExecutablePath") as string; if (!string.IsNullOrEmpty(e)) r.Add(new Anotado { exe = Entera(e), foto = a.GetValue("IconSnapshot") as byte[], vista = a.GetValue("IsPromoted") is int && (int)a.GetValue("IsPromoted") == 1 }); } return r;
    }
    static string Entera(string e) { if (!e.StartsWith("{")) return e; int i = e.IndexOf('}'); Guid g; IntPtr p; if (i < 0 || !Guid.TryParse(e.Substring(0, i + 1), out g) || SHGetKnownFolderPath(ref g, 0, IntPtr.Zero, out p) != 0) return e; try { return Marshal.PtrToStringUni(p) + e.Substring(i + 1); } finally { Marshal.FreeCoTaskMem(p); } }
    public static List<string> DeWindowsALaVista() { List<string> r = new List<string>(); try { foreach (Anotado a in Anotados()) { string n = Path.GetFileName(a.exe).ToLowerInvariant(); if (a.vista && !r.Contains(n)) r.Add(n); } } catch (Exception) { } return r; }
    public static void Abrir(Bandeja.Icono i) { string id = IdDe(i.pid); Process.Start(new ProcessStartInfo(id.IndexOf('!') > 0 ? "shell:AppsFolder\\" + id : i.exe) { UseShellExecute = true }); }

    delegate bool Recorre(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(Recorre f, IntPtr l);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextLength(IntPtr h);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint t, out IntPtr r);
    [DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(uint t);
    [DllImport("user32.dll")] static extern bool SetThreadDesktop(IntPtr d);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
    [DllImport("psapi.dll")] static extern bool EnumProcesses([Out] uint[] a, uint n, out uint r);
    [DllImport("kernel32.dll")] static extern bool ProcessIdToSessionId(uint p, out uint s);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool h, uint p);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(IntPtr p, ref uint n, StringBuilder b);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr p, int f, StringBuilder b, ref int n);
    [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath(ref Guid g, uint f, IntPtr t, out IntPtr p);
}

partial class Solapita {
    // los íconos de otros programas que se ven sueltos en la barra, por el nombre de su archivo. La primera vez, los que la persona ya tenía a la vista en Windows
    List<string> aLaVista; List<string> VistaElegida() { if (aLaVista != null) return aLaVista; try { string f = Path.Combine(datos, "alavista.json"); if (File.Exists(f)) aLaVista = js.Deserialize<List<string>>(File.ReadAllText(f)); } catch (Exception x) { Registrar(x); } return aLaVista ?? (aLaVista = Fondo.DeWindowsALaVista()); }
    List<Bandeja.Icono> IconosALaVista() { List<Bandeja.Icono> r = new List<Bandeja.Icono>(); if (bandejaW != null) foreach (Bandeja.Icono i in bandejaW.Todos()) if (r.Count < 12 && VistaElegida().Contains(i.Nombre)) r.Add(i); return r; }
    bool EstaALaVista(Bandeja.Icono i) { return VistaElegida().Contains(i.Nombre); }
    void CambiarVista(Bandeja.Icono i) { if (i.Nombre == "") return; List<string> l = VistaElegida(); if (!l.Remove(i.Nombre)) l.Add(i.Nombre); Escribir("alavista.json", System.Text.Encoding.UTF8.GetBytes(js.Serialize(l))); foreach (Inferior b in Barras) b.Pintar(); }
    // se mira en otro hilo y de a ratos: recorrer los programas abiertos lleva unos milisegundos
    DateTime miradaFondo; bool mirandoFondo; void MirarFondo(bool ya) {
        if (bandejaW == null || mirandoFondo || !ya && DateTime.UtcNow < miradaFondo) return; mirandoFondo = true; miradaFondo = DateTime.UtcNow.AddSeconds(15);
        ThreadPool.QueueUserWorkItem(delegate { List<Bandeja.Icono> l = null; try { l = Fondo.Mirar(); } catch (Exception x) { Registrar(x); } try { BeginInvoke((Action)delegate { mirandoFondo = false; if (l != null && bandejaW != null) bandejaW.PonerFondo(l); }); } catch (InvalidOperationException) { } });
    }
    DateTime pintadaIconos; void CambioIconos() { if (inf == null || DateTime.UtcNow - pintadaIconos < TimeSpan.FromMilliseconds(250)) return; pintadaIconos = DateTime.UtcNow; try { BeginInvoke((Action)delegate { foreach (Inferior b in Barras) b.Pintar(); }); } catch (InvalidOperationException) { } } // un ícono que parpadea no hace trabajar de más
    void TocarIcono(Bandeja.Icono i, MouseButtons b, bool doble) {
        if (!i.fondo) { bandejaW.Tocar(i, b, doble); return; } if (b == MouseButtons.Left) { try { if (!callada) Fondo.Abrir(i); } catch (Exception x) { Registrar(x); } return; } if (b != MouseButtons.Right) return;
        ContextMenuStrip c = Inferior.Menu(); c.Items.Add(Idi.T("Abrir"), null, delegate { TocarIcono(i, MouseButtons.Left, false); }); c.Items.Add(Idi.T("Cerrar la aplicación"), null, delegate { CerrarApp(i.exe, ""); }); Menus.Vestir(c); c.Closed += delegate { BeginInvoke((Action)c.Dispose); }; SetForegroundWindow(Handle); c.Show(Cursor.Position);
    }
    void CerrarApp(string exe, string id) { Fondo.Cerrar(Fondo.De(exe, id), Registrar, bien => { try { BeginInvoke((Action)delegate { MirarFondo(true); Enseguida(); if (!bien) new Cartel(Idi.T("No pude cerrarla"), Idi.T("Puede estar abierta como administrador"), "", 8, null).Show(); }); } catch (InvalidOperationException) { } }); }
}
