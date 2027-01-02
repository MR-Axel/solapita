// Pase lo que pase con Solapita, la persona no se queda sin barra: ante cualquier falla vuelve la de Windows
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

static class Resguardo {
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr d, string c, string t);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint t, out IntPtr r);
    static IntPtr De(int pid, string titulo) { IntPtr h = IntPtr.Zero; for (int i = 0; i < 40 && (h = FindWindowEx(IntPtr.Zero, h, null, titulo)) != IntPtr.Zero; i++) { uint p; GetWindowThreadProcessId(h, out p); if (p == pid) return h; } return IntPtr.Zero; }
    // contesta, y su barra existe
    public static bool Sana(int pid) { IntPtr h = De(pid, "Solapita, barra"), r; return h != IntPtr.Zero && SendMessageTimeout(h, 0, IntPtr.Zero, IntPtr.Zero, 2, 1800, out r) != IntPtr.Zero; }
    // lo que hace la otra copia, la que vigila. Si se cuelga o pierde su barra unos segundos, vuelve la de Windows; cuando Solapita se recupera, la esconde de nuevo ella sola
    public static void Vigilar(Process p, string estado, Action<string> devolver, Func<bool> seVe, Func<bool> sana, int cada, int aguante) {
        int mal = 0; DateTime nacio = DateTime.UtcNow; while (!p.WaitForExit(cada)) { if (DateTime.UtcNow - nacio < TimeSpan.FromMilliseconds(cada * 10)) continue; if (sana()) { mal = 0; continue; } if (++mal >= aguante && !seVe()) devolver(estado); } devolver(estado);
    }
    // errores que nadie atajó: se anotan. Si llueven, se suelta la barra
    static readonly Queue<DateTime> errores = new Queue<DateTime>(); public static Action<Exception> Anota; public static Action Muchos;
    public static void Atajar() {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException); Application.ThreadException += delegate(object o, ThreadExceptionEventArgs a) { Error(a.Exception); };
        AppDomain.CurrentDomain.UnhandledException += delegate(object o, UnhandledExceptionEventArgs a) { try { if (Anota != null) Anota(a.ExceptionObject as Exception ?? new Exception("falla sin detalle")); } catch { } if (Muchos != null) try { Muchos(); } catch { } };
    }
    public static bool Error(Exception x) { try { if (Anota != null) Anota(x); } catch { } DateTime a = DateTime.UtcNow; errores.Enqueue(a); while (errores.Count > 0 && a - errores.Peek() > TimeSpan.FromSeconds(60)) errores.Dequeue(); if (errores.Count < 12) return false; errores.Clear(); if (Muchos != null) Muchos(); return true; }
}

partial class Solapita {
    // si se cerró mal dos veces seguidas apenas abrió, esta vez arranca sin reemplazar la barra
    bool seguro; DateTime sanaDesde = DateTime.MaxValue, miradaGuardia = DateTime.MinValue; string ArchivoArranque { get { return Path.Combine(datos, "arranque.txt"); } }
    void EntrarConCuidado() {
        if (callada && Array.IndexOf(Environment.GetCommandLineArgs(), "--cuidado") < 0) return; int n = 0; try { if (File.Exists(ArchivoArranque)) int.TryParse(File.ReadAllText(ArchivoArranque).Trim(), out n); } catch (IOException) { }
        if (n >= 2) { seguro = true; try { File.Delete(ArchivoArranque); } catch (IOException) { } return; } try { File.WriteAllText(ArchivoArranque, (n + 1).ToString()); } catch (IOException) { } catch (UnauthorizedAccessException) { } sanaDesde = DateTime.UtcNow;
    }
    void SalirBien() { sanaDesde = DateTime.MaxValue; try { File.Delete(ArchivoArranque); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    void AvisarSeguro() { if (seguro) new Cartel(Idi.T("Te dejé la barra de Windows"), Idi.T("Solapita se cerró mal dos veces al abrir. Tocá para usar la suya de nuevo"), Idi.T("Probar"), 30, delegate { seguro = false; PonerInferior(); Ubicar(); AvisarGeneral(); }).Show(); }
    // algo salió mal con la barra: se saca todo y vuelve la de Windows, sin importar qué haya fallado
    void Soltar(Exception x) {
        if (x != null) Registrar(x); seguro = true; try { SacarInferior(); } catch (Exception k) { Registrar(k); foreach (Inferior b in Barras) try { b.Close(); } catch { } inf = tope = toco = null; if (!callada || Programa.BarraReal) try { BarraWindows.Volver(estadoWindows == "" ? "0" : estadoWindows); } catch { } }
        try { Ubicar(); AvisarGeneral(); new Cartel(Idi.T("Te dejé la barra de Windows"), Idi.T("La de Solapita tuvo un problema. Tocá para probarla de nuevo"), Idi.T("Probar"), 30, delegate { seguro = false; PonerInferior(); Ubicar(); AvisarGeneral(); }).Show(); } catch (Exception k) { Registrar(k); }
    }
    void PonerInferior() { try { ArmarInferior(); } catch (Exception x) { Soltar(x); } }
    void LanzarGuardia() { try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--guardia " + Process.GetCurrentProcess().Id + " " + estadoWindows) { UseShellExecute = false }).Dispose(); } catch (System.ComponentModel.Win32Exception x) { Registrar(x); } miradaGuardia = DateTime.UtcNow.AddSeconds(20); }
    // cada tanto: que el vigilante siga vivo, que la barra de Windows siga guardada, y anotar que todo anda
    void PulsoResguardo() {
        DateTime a = DateTime.UtcNow; if (sanaDesde != DateTime.MaxValue && a - sanaDesde > TimeSpan.FromSeconds(25)) SalirBien(); if (inf == null || inf.DePrueba || a < miradaGuardia) return; miradaGuardia = a.AddSeconds(10);
        int yo = Process.GetCurrentProcess().Id; bool hay = false; foreach (Process p in Process.GetProcessesByName("Solapita")) { if (p.Id != yo) hay = true; p.Dispose(); } if (!hay) LanzarGuardia(); if ((BarraWindows.Estado() & 1) == 0) BarraWindows.Sacar();
    }
    // al apagar la PC se devuelve lo de Windows: si un día Solapita no vuelve a abrir, queda como siempre
    void AlApagar(object o, SessionEndingEventArgs a) { SalirBien(); if (inf != null && !inf.DePrueba) try { BarraWindows.Volver(estadoWindows == "" ? "0" : estadoWindows); } catch { } }
}
