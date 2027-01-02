// Memoria y procesador en uso, y los programas que más ocupan. Todo sale de Windows y queda en esta PC
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

static class Equipo {
    [StructLayout(LayoutKind.Sequential)] struct Mem { public uint largo, uso; public ulong total, libre, a, b, c, d, e; }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Mem m);
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long quieto, out long nucleo, out long usuario);
    [DllImport("ntdll.dll")] static extern int NtQuerySystemInformation(int que, IntPtr b, int n, out int hace);

    public static bool Memoria(out double usada, out double total, out int uso) {
        Mem m = new Mem(); m.largo = (uint)Marshal.SizeOf(typeof(Mem)); bool bien = GlobalMemoryStatusEx(ref m);
        usada = (m.total - m.libre) / 1073741824.0; total = m.total / 1073741824.0; uso = (int)m.uso; return bien;
    }
    // batería: -1 si la PC no tiene. En pruebas, --bateria 57,0
    public static int Bateria(out bool carga, out int faltan) {
        string[] a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "--bateria"); if (i > 0 && i + 1 < a.Length && Programa.Corrida + (Array.IndexOf(a, "--datos") > 0 ? 1 : 0) > 0) { string[] v = a[i + 1].Split(','); carga = v[1] == "1"; faltan = carga ? -1 : 7800; return int.Parse(v[0]); }
        System.Windows.Forms.PowerStatus p = System.Windows.Forms.SystemInformation.PowerStatus; carga = p.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online; faltan = carga ? -1 : p.BatteryLifeRemaining;
        System.Windows.Forms.BatteryChargeStatus e = p.BatteryChargeStatus; if (e == System.Windows.Forms.BatteryChargeStatus.Unknown || (e & System.Windows.Forms.BatteryChargeStatus.NoSystemBattery) != 0 || p.BatteryLifePercent < 0 || p.BatteryLifePercent > 1) return -1; return (int)Math.Round(p.BatteryLifePercent * 100);
    }
    // el porcentaje sale de comparar dos momentos: -1 si el anterior falta o quedó viejo
    static long quieto0, todo0; static DateTime cuando0;
    public static int Cpu() {
        long q, n, u; if (!GetSystemTimes(out q, out n, out u)) return -1; long todo = n + u, dq = q - quieto0, dt = todo - todo0; DateTime a = DateTime.UtcNow; bool sirve = a - cuando0 < TimeSpan.FromSeconds(10) && dt > 0;
        quieto0 = q; todo0 = todo; cuando0 = a; return sirve ? (int)Math.Round(Math.Max(0, Math.Min(100, 100.0 * (dt - dq) / dt))) : -1;
    }

    public class Proceso { public uint pid, padre; public long creado, cpu, mem; public string exe; }
    // la lista completa se le pide a Windows de una vez, sin abrir ningún programa (tampoco el juego)
    public static List<Proceso> Lista() {
        List<Proceso> l = new List<Proceso>(); int n = 1 << 20, hace;
        for (int i = 0; i < 6; i++) {
            IntPtr b = Marshal.AllocHGlobal(n);
            try {
                int r = NtQuerySystemInformation(5, b, n, out hace); if (r == unchecked((int)0xC0000004)) { n = Math.Max(n * 2, hace + 65536); continue; } if (r != 0) return l;
                for (long p = b.ToInt64(); ; ) {
                    IntPtr q = new IntPtr(p); int sig = Marshal.ReadInt32(q), largo = Marshal.ReadInt16(q, 56); IntPtr t = Marshal.ReadIntPtr(q, 64);
                    l.Add(new Proceso { mem = Marshal.ReadInt64(q, 8), creado = Marshal.ReadInt64(q, 32), cpu = Marshal.ReadInt64(q, 40) + Marshal.ReadInt64(q, 48), exe = t == IntPtr.Zero ? "" : Marshal.PtrToStringUni(t, largo / 2), pid = (uint)Marshal.ReadInt64(q, 80), padre = (uint)Marshal.ReadInt64(q, 88) });
                    if (sig == 0) return l; p += sig;
                }
            } finally { Marshal.FreeHGlobal(b); }
        }
        return l;
    }
    static readonly HashSet<string> DeWindows = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "", "System", "Registry", "Secure System", "Memory Compression", "svchost.exe", "dwm.exe", "csrss.exe", "smss.exe", "wininit.exe", "winlogon.exe", "lsass.exe", "LsaIso.exe", "services.exe", "fontdrvhost.exe", "sihost.exe", "taskhostw.exe", "RuntimeBroker.exe", "dllhost.exe", "conhost.exe", "audiodg.exe", "WmiPrvSE.exe" };
    const string Visor = "msedgewebview2.exe";
    // el visor web cuenta como parte del programa que lo abrió
    public static string Duenio(Proceso p, Dictionary<uint, Proceso> todos) {
        for (int i = 0; i < 8 && string.Equals(p.exe, Visor, StringComparison.OrdinalIgnoreCase); i++) { Proceso a; if (!todos.TryGetValue(p.padre, out a) || a.creado > p.creado || a.pid == p.pid) break; p = a; }
        return DeWindows.Contains(p.exe) ? "Windows" : p.exe;
    }
    public class Uso { public string n; public double mb; public double cpu; }
    // dos listas: los que más memoria usan y los que más procesador
    public static List<Uso>[] Sumar(List<Proceso> antes, List<Proceso> ahora, long paso, int nucleos, int cuantos, Func<string, uint, string> nombre) {
        Dictionary<uint, Proceso> viejos = new Dictionary<uint, Proceso>(), todos = new Dictionary<uint, Proceso>(); foreach (Proceso p in antes) viejos[p.pid] = p; foreach (Proceso p in ahora) todos[p.pid] = p;
        Dictionary<string, Uso> suma = new Dictionary<string, Uso>(StringComparer.OrdinalIgnoreCase); Dictionary<string, uint> uno = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
        foreach (Proceso p in ahora) {
            if (p.pid == 0) continue; string d = Duenio(p, todos); Uso u; if (!suma.TryGetValue(d, out u)) suma[d] = u = new Uso { n = d };
            if (string.Equals(p.exe, d, StringComparison.OrdinalIgnoreCase) && !uno.ContainsKey(d)) uno[d] = p.pid;
            Proceso v; u.mb += p.mem / 1048576.0; if (paso > 0 && viejos.TryGetValue(p.pid, out v) && v.creado == p.creado) u.cpu += 100.0 * Math.Max(0, p.cpu - v.cpu) / paso / nucleos;
        }
        List<Uso> m = new List<Uso>(suma.Values), c = new List<Uso>(m); m.Sort((a, b) => b.mb.CompareTo(a.mb)); c.Sort((a, b) => b.cpu != a.cpu ? b.cpu.CompareTo(a.cpu) : b.mb.CompareTo(a.mb));
        foreach (List<Uso> l in new[] { m, c }) if (l.Count > cuantos) l.RemoveRange(cuantos, l.Count - cuantos);
        foreach (Uso u in Juntas(m, c)) { uint pid; u.cpu = Math.Min(100, u.cpu); if (u.n != "Windows") u.n = nombre(u.n, uno.TryGetValue(u.n, out pid) ? pid : 0); }
        return new[] { m, c };
    }
    static HashSet<Uso> Juntas(List<Uso> a, List<Uso> b) { HashSet<Uso> h = new HashSet<Uso>(a); h.UnionWith(b); return h; }
    static List<Proceso> previa; static long tic;
    public static List<Uso>[] Usos(int cuantos, Func<string, uint, string> nombre) {
        if (previa == null || Stopwatch.GetTimestamp() - tic > 10 * Stopwatch.Frequency) { previa = Lista(); tic = Stopwatch.GetTimestamp(); Thread.Sleep(600); }
        List<Proceso> l = Lista(); long t = Stopwatch.GetTimestamp(), paso = (long)((t - tic) * 1e7 / Stopwatch.Frequency);
        List<Uso>[] r = Sumar(previa, l, paso, Environment.ProcessorCount, cuantos, nombre); previa = l; tic = t; return r;
    }
}

partial class Solapita {
    int bateria = -1; bool cargando; string bateriaDice = "", bateriaDicha = ""; DateTime proximaBateria;
    void PulsoBateria() {
        if (DateTime.UtcNow < proximaBateria) return; proximaBateria = DateTime.UtcNow.AddSeconds(5); int f, antes = bateria; bateria = Equipo.Bateria(out cargando, out f); if (bateria < 0 && antes < 0) return;
        bateriaDice = Idi.T("Batería") + ": " + bateria + " %" + (cargando ? ", " + Idi.T(bateria >= 99 ? "cargada" : "cargando") : f > 0 ? ", " + Idi.T("quedan {0} h {1} min", f / 3600, f / 60 % 60) : ""); string s = bateria + "|" + bateriaDice; if (s == bateriaDicha || !lista) return; bateriaDicha = s; Mandar(new { op = "bateria", n = bateria, carga = cargando, dice = bateriaDice }); if (antes < 0) AvisarGeneral();
    }
    DateTime proximaRam; bool mirandoUsos; readonly Dictionary<string, string> nombresDe = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    void Ram() {
        double usada, total; int uso, cpu = Equipo.Cpu(); proximaRam = DateTime.UtcNow.AddSeconds(cpu < 0 ? 1 : 3);
        if (cpu >= 0) usoCpu = cpu; if (!Equipo.Memoria(out usada, out total, out uso)) return; usoRam = uso; if (Visible || MiraW) Mandar(new { op = "ram", usada = usada, total = total, uso = uso, cpu = cpu });
    }
    // solo se pide con el desplegable abierto
    async void Usos() {
        if (mirandoUsos) return; mirandoUsos = true;
        try { List<Equipo.Uso>[] l = await Task.Run(() => Equipo.Usos(5, NombreDe)); Mandar(new { op = "usos", mem = l[0], cpu = l[1] }); }
        catch (Exception x) { Registrar(x); } finally { mirandoUsos = false; }
    }
    string NombreDe(string exe, uint pid) {
        string n; string e = exe.ToLowerInvariant();
        if (e == "msmpeng.exe" || e == "nissrv.exe" || e == "mpdefendercoreservice.exe") return Idi.T("Antivirus de Windows"); if (e == "node.exe") return "Node.js";
        if (nombresDe.TryGetValue(exe, out n)) return n; n = "";
        try { string r = pid == 0 ? "" : Ruta(pid); if (r != "") n = (FileVersionInfo.GetVersionInfo(r).FileDescription ?? "").Trim(); } catch (System.IO.IOException) { } catch (ArgumentException) { }
        if (n.EndsWith(".Root")) n = n.Substring(0, n.Length - 5);
        if (n == "" || n.Length > 40) n = exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? exe.Substring(0, exe.Length - 4) : exe; return nombresDe[exe] = n;
    }

    // el nombre que Windows le da a la red wifi. No usa la ubicación, así que no pide permiso
    string redWifi = "";
    void MirarWifi(bool wifi) {
        if (!wifi) { redWifi = ""; return; }
        try { Windows.Networking.Connectivity.ConnectionProfile p = Windows.Networking.Connectivity.NetworkInformation.GetInternetConnectionProfile(); redWifi = p != null && p.IsWlanConnectionProfile ? p.ProfileName ?? "" : ""; } catch (Exception) { redWifi = ""; }
    }
}
