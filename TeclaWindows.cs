// La tecla Windows sola abre el Inicio de Solapita, y Windows + S el buscador. Solo mientras reemplaza la barra, y nunca con un juego o un video a pantalla completa.
// Mira nada más si otra tecla se apretó en el medio: no guarda cuál, ni la manda a ningún lado.
using System;
using System.Runtime.InteropServices;
using System.Threading;

class TeclaWindows : IDisposable {
    public const uint Abre = 0x97, Busca = 0xE8; // teclas que no existen en ningún teclado: se registran como atajo, y así Windows deja pasar al frente
    public static readonly UIntPtr Propia = new UIntPtr(0x50A1);
    readonly Gancho g; readonly Thread hilo; IntPtr h; uint id; public volatile bool Inicio, Buscar; bool baja, sola, tomada; readonly ManualResetEvent listo = new ManualResetEvent(false);
    public TeclaWindows(bool inicio, bool buscar) {
        Inicio = inicio; Buscar = buscar; g = Tecla;
        hilo = new Thread(delegate() { id = GetCurrentThreadId(); h = SetWindowsHookEx(13, g, GetModuleHandle(null), 0); listo.Set(); Msg m; while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0) { } if (h != IntPtr.Zero) UnhookWindowsHookEx(h); }) { IsBackground = true, Priority = ThreadPriority.AboveNormal };
        hilo.Start(); listo.WaitOne(1000);
    }
    public bool Anda { get { return h != IntPtr.Zero; } }
    public void Dispose() { PostThreadMessage(id, 0x12, IntPtr.Zero, IntPtr.Zero); }
    static bool Baja(int k) { return (GetAsyncKeyState(k) & 0x8000) != 0; }
    static void Toque(uint k) { keybd_event((byte)k, 0, 0, Propia); keybd_event((byte)k, 0, 2, Propia); }
    IntPtr Tecla(int n, IntPtr w, ref Dato d) {
        if (n < 0 || d.extra == Propia) return CallNextHookEx(h, n, w, ref d); bool abajo = (int)w == 0x100 || (int)w == 0x104;
        if (d.vk == 0x5B || d.vk == 0x5C) {
            if (abajo) { if (!baja) { baja = true; sola = !(Baja(0x10) || Baja(0x11) || Baja(0x12)); } return CallNextHookEx(h, n, w, ref d); }
            bool va = baja && sola && Inicio; baja = sola = false; if (!va) return CallNextHookEx(h, n, w, ref d);
            Toque(Abre); keybd_event((byte)d.vk, 0, 3, Propia); return new IntPtr(1); // el toque va antes de soltarla: así Windows no abre el suyo
        }
        if (d.vk != 0x53) { if (abajo) sola = false; return CallNextHookEx(h, n, w, ref d); }
        if (!abajo) { bool t = tomada; tomada = false; return t ? new IntPtr(1) : CallNextHookEx(h, n, w, ref d); }
        sola = false; if (tomada) return new IntPtr(1); if (!baja || !Buscar || Baja(0x10) || Baja(0x11) || Baja(0x12)) return CallNextHookEx(h, n, w, ref d); // Windows + Shift + S sigue siendo la captura de Windows
        tomada = true; Toque(Busca); return new IntPtr(1);
    }
    delegate IntPtr Gancho(int n, IntPtr w, ref Dato d);
    [StructLayout(LayoutKind.Sequential)] struct Dato { public uint vk, scan, marcas, hora; public UIntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct Msg { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int t, Gancho g, IntPtr m, uint h);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, ref Dato d);
    [DllImport("user32.dll")] static extern int GetMessage(out Msg m, IntPtr h, uint a, uint b);
    [DllImport("user32.dll")] static extern bool PostThreadMessage(uint t, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
    [DllImport("user32.dll")] static extern void keybd_event(byte k, byte s, uint f, UIntPtr e);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);
}
