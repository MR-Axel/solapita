// Escribir en el panel sin sacarle el foco al juego: mientras se escribe, las teclas llegan acá y no al juego.
// Solo funciona con el panel esperando texto y el juego adelante. Nada se guarda.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

static class Papel {
    public static string Prueba = "";
    public static string Leer() { if (Programa.Corrida != 0) return Prueba; for (int i = 0; i < 5; i++) try { return Clipboard.ContainsText() ? Clipboard.GetText() : ""; } catch (ExternalException) { Thread.Sleep(40); } return ""; }
    public static bool Poner(string t) { if (t == "") return false; if (Programa.Corrida != 0) { Prueba = t; return true; } try { Clipboard.SetDataObject(t, true, 5, 60); return true; } catch (ExternalException) { return false; } }
}

class Teclado : IDisposable {
    readonly IntPtr juego; readonly Action<string, string> recibe; readonly Thread hilo; readonly HashSet<uint> tomadas = new HashSet<uint>();
    Gancho g; IntPtr h; uint id; volatile bool activo = true; readonly ManualResetEvent listo = new ManualResetEvent(false);
    public Teclado(IntPtr ventana, Action<string, string> f) {
        juego = ventana; recibe = f; g = Tecla;
        hilo = new Thread(delegate() {
            id = GetCurrentThreadId(); h = SetWindowsHookEx(13, g, GetModuleHandle(null), 0); listo.Set();
            Msg m; while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0) { }
            if (h != IntPtr.Zero) UnhookWindowsHookEx(h);
        }) { IsBackground = true, Priority = ThreadPriority.AboveNormal };
        hilo.Start(); listo.WaitOne(1000);
    }
    public bool Anda { get { return h != IntPtr.Zero; } }
    // al terminar se sueltan primero las teclas que quedaron apretadas, para que el juego no reciba medias pulsaciones
    public void Dispose() { activo = false; new System.Threading.Timer(delegate { PostThreadMessage(id, 0x12, IntPtr.Zero, IntPtr.Zero); }, null, 400, Timeout.Infinite); }
    static bool Baja(int k) { return (GetAsyncKeyState(k) & 0x8000) != 0; }
    IntPtr Tecla(int n, IntPtr w, ref Dato d) {
        if (n < 0) return CallNextHookEx(h, n, w, ref d);
        bool abajo = (int)w == 0x100 || (int)w == 0x104; uint k = d.vk;
        if (!abajo) return tomadas.Remove(k) ? new IntPtr(1) : CallNextHookEx(h, n, w, ref d);
        if (!activo || GetForegroundWindow() != juego) return CallNextHookEx(h, n, w, ref d);
        bool ctrl = Baja(0x11), alt = Baja(0x12), altgr = Baja(0xA5) && ctrl, win = Baja(0x5B) || Baja(0x5C);
        // Shift, Ctrl, Alt, Windows, bloqueos y teclas de función siguen de largo
        if (k >= 0x10 && k <= 0x14 || k >= 0x5B && k <= 0x5D || k >= 0x70 && k <= 0x87 || k >= 0xA0 && k <= 0xB7 || k == 0x2C || k == 0x90 || k == 0x91) return CallNextHookEx(h, n, w, ref d);
        if (win || (alt && !altgr)) return CallNextHookEx(h, n, w, ref d);
        string t = "", o = "";
        if (k == 0x0D) o = "enter"; else if (k == 0x1B) o = "esc"; else if (k == 0x08) o = ctrl ? "palabra" : "borrar"; else if (ctrl && !altgr) { if (k == 0x56) o = "pegar"; else if (k == 0x43 && Pagina.HayMarcado) o = "copiar"; else return CallNextHookEx(h, n, w, ref d); }
        else {
            byte[] e = new byte[256]; if (Baja(0x10)) e[0x10] = 0x80; if (altgr) { e[0x11] = 0x80; e[0x12] = 0x80; } if ((GetKeyState(0x14) & 1) != 0) e[0x14] = 1; if ((GetKeyState(0x90) & 1) != 0) e[0x90] = 1;
            uint p; IntPtr l = GetKeyboardLayout(GetWindowThreadProcessId(juego, out p)); StringBuilder b = new StringBuilder(8); int c = ToUnicodeEx(k, d.scan, e, b, 8, 0, l); if (c > 0) t = b.ToString(0, Math.Min(c, b.Length));
            if (t.Length > 0 && char.IsControl(t[0])) t = "";
        }
        tomadas.Add(k); if (t != "" || o != "") recibe(o, t);
        return new IntPtr(1);
    }
    delegate IntPtr Gancho(int n, IntPtr w, ref Dato d);
    [StructLayout(LayoutKind.Sequential)] struct Dato { public uint vk, scan, marcas, hora; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct Msg { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int t, Gancho g, IntPtr m, uint h);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, ref Dato d);
    [DllImport("user32.dll")] static extern int GetMessage(out Msg m, IntPtr h, uint a, uint b);
    [DllImport("user32.dll")] static extern bool PostThreadMessage(uint t, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
    [DllImport("user32.dll")] static extern short GetKeyState(int k);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(uint t);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ToUnicodeEx(uint k, uint s, byte[] e, StringBuilder b, int n, uint f, IntPtr l);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);
}
