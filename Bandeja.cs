// Íconos de otros programas (los de al lado del reloj), en un panel propio
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

// Los programas le mandan su ícono a la ventana de la barra de Windows. Mientras Solapita la reemplaza, una ventana propia los recibe primero, los anota y se los pasa igual a la de Windows: al cerrar no cambió nada
class Bandeja : IDisposable {
    public class Icono { public IntPtr h; public uint uid, mensaje, version; public Guid guid; public string dice = ""; public Bitmap img; public bool oculto, fondo; public string exe = ""; public uint pid; public string Nombre { get { return exe == "" ? "" : System.IO.Path.GetFileName(exe).ToLowerInvariant(); } } }
    public readonly List<Icono> Iconos = new List<Icono>(); public Action Cambio; public static DateTime Aviso = DateTime.MinValue;
    delegate IntPtr Proc(IntPtr h, uint m, IntPtr w, IntPtr l); readonly Proc proc; readonly IntPtr ventana; ushort clase;
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Clase { public int cb; public uint estilo; public IntPtr proc; public int a, b; public IntPtr inst, icono, cursor, fondo; public string menu, nombre; public IntPtr chico; }
    [StructLayout(LayoutKind.Sequential)] struct Copia { public IntPtr que; public int cb; public IntPtr p; }
    public Bandeja() {
        proc = Llega; Clase c = new Clase { proc = Marshal.GetFunctionPointerForDelegate(proc), inst = GetModuleHandle(null), nombre = "Shell_TrayWnd" }; c.cb = Marshal.SizeOf(c); clase = RegisterClassEx(ref c);
        ventana = CreateWindowEx(0x08000088, "Shell_TrayWnd", "", 0x80000000, 0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, c.inst, IntPtr.Zero); if (ventana == IntPtr.Zero) return;
        ChangeWindowMessageFilterEx(ventana, 0x4A, 1, IntPtr.Zero); esta = this; Adelante(); Aviso = DateTime.UtcNow; SendNotifyMessage(new IntPtr(0xffff), RegisterWindowMessage("TaskbarCreated"), IntPtr.Zero, IntPtr.Zero); // les pide a los programas que vuelvan a anotarse
    }
    public bool Anda { get { return ventana != IntPtr.Zero; } }
    // los programas buscan la primera: tiene que estar por encima de la de Windows
    public void Adelante() { if (ventana != IntPtr.Zero && FindWindow("Shell_TrayWnd", null) != ventana) SetWindowPos(ventana, new IntPtr(-1), 0, 0, 0, 0, 0x13); }
    // Windows no aplica lo que le pide una barra si el pedido pasa por esta ventana desde el mismo programa: se corre mientras tanto
    static Bandeja esta; public static IntPtr Pedir(uint m, ref BarraWindows.Dato d) { Bandeja b = esta; if (b != null) SetWindowPos(b.ventana, new IntPtr(1), 0, 0, 0, 0, 0x13); try { return BarraWindows.SHAppBarMessage(m, ref d); } finally { if (b != null) b.Adelante(); } }
    public void Dispose() { if (esta == this) esta = null; if (ventana != IntPtr.Zero) DestroyWindow(ventana); if (clase != 0) UnregisterClass("Shell_TrayWnd", GetModuleHandle(null)); foreach (Icono i in Iconos) if (i.img != null) i.img.Dispose(); Iconos.Clear(); foreach (Icono i in fondo) i.img.Dispose(); fondo.Clear(); }
    IntPtr Llega(IntPtr h, uint m, IntPtr w, IntPtr l) {
        if (m == 0x4A) {
            bool mio = false; try { Copia c = (Copia)Marshal.PtrToStructure(l, typeof(Copia)); if (c.que == new IntPtr(1) && c.cb >= 8 + 952) mio = Anotar(c.p); } catch (Exception) { }
            IntPtr r = IntPtr.Zero, real = BarraWindows.Ventana; if (real != IntPtr.Zero) SendMessageTimeout(real, m, w, l, 2, 1500, out r); return mio ? new IntPtr(1) : r;
        }
        if (m >= 0x400) { IntPtr real = BarraWindows.Ventana, r = IntPtr.Zero; if (real != IntPtr.Zero) SendMessageTimeout(real, m, w, l, 2, 1000, out r); return r; }
        return DefWindowProc(h, m, w, l);
    }
    static string Texto(IntPtr p, int largo) { string s = Marshal.PtrToStringUni(p, largo); int i = s.IndexOf('\0'); return i < 0 ? s : s.Substring(0, i); }
    bool Anotar(IntPtr p) {
        int que = Marshal.ReadInt32(p, 4); IntPtr n = p + 8; IntPtr h = new IntPtr(Marshal.ReadInt32(n, 4)); uint uid = (uint)Marshal.ReadInt32(n, 8), trae = (uint)Marshal.ReadInt32(n, 12); byte[] gb = new byte[16]; Marshal.Copy(n + 936, gb, 0, 16); Guid g = (trae & 0x20) != 0 ? new Guid(gb) : Guid.Empty;
        Icono i = Iconos.Find(x => g != Guid.Empty ? x.guid == g : x.h == h && x.uid == uid && x.guid == Guid.Empty);
        if (que == 2) { if (i != null) { Iconos.Remove(i); if (i.img != null) i.img.Dispose(); Avisar(); } return true; } if (que == 3) return false; if (que == 4) { if (i != null) i.version = (uint)Marshal.ReadInt32(n, 800); return true; }
        if (que > 1) return false; if (i == null) { if (!IsWindow(h)) return false; i = new Icono { h = h, uid = uid, guid = g }; GetWindowThreadProcessId(h, out i.pid); i.exe = Fondo.Exe(i.pid); Iconos.Add(i); } i.h = h; i.uid = uid;
        if ((trae & 1) != 0) i.mensaje = (uint)Marshal.ReadInt32(n, 16); if ((trae & 4) != 0) i.dice = Texto(n + 24, 128); if ((trae & 8) != 0) { int e = Marshal.ReadInt32(n, 280), cual = Marshal.ReadInt32(n, 284); if ((cual & 1) != 0) i.oculto = (e & 1) != 0; }
        if ((trae & 2) != 0) { Bitmap b = null; IntPtr ic = CopyIcon(new IntPtr(Marshal.ReadInt32(n, 20))); if (ic != IntPtr.Zero) { try { using (Icon x = Icon.FromHandle(ic)) b = x.ToBitmap(); } catch (ArgumentException) { } DestroyIcon(ic); } if (i.img != null) i.img.Dispose(); i.img = b; } Avisar(); return true;
    }
    void Avisar() { if (Cambio != null) Cambio(); if (CambioBarra != null) CambioBarra(); } public Action CambioBarra;
    public List<Icono> Vivos() { Iconos.RemoveAll(i => !IsWindow(i.h)); return Iconos.FindAll(i => !i.oculto && i.img != null); }
    // más los que están abiertos y no se anotaron acá: si no, quedarían sin forma de llegar a ellos
    List<Icono> fondo = new List<Icono>(); public List<Icono> Todos() { List<Icono> r = Vivos(); foreach (Icono f in fondo) if (!r.Exists(x => string.Equals(x.exe, f.exe, StringComparison.OrdinalIgnoreCase))) r.Add(f); return r; }
    public void PonerFondo(List<Icono> l) {
        bool igual = l.Count == fondo.Count; List<Icono> n = new List<Icono>(); foreach (Icono x in l) { Icono v = fondo.Find(y => y.exe == x.exe && y.pid == x.pid); if (v == null) igual = false; else x.img.Dispose(); n.Add(v ?? x); }
        foreach (Icono v in fondo) if (!n.Contains(v)) v.img.Dispose(); fondo = n; if (!igual) Avisar();
    }
    // igual que lo haría Windows: cada programa recibe el clic por su mensaje
    public void Tocar(Icono i, MouseButtons b, bool doble) {
        uint pid; GetWindowThreadProcessId(i.h, out pid); AllowSetForegroundWindow(pid); Point c = Cursor.Position; bool der = b == MouseButtons.Right;
        Action<uint> manda = m => { if (i.version >= 4) PostMessage(i.h, i.mensaje, new IntPtr((c.Y << 16) | (c.X & 0xffff)), new IntPtr(((int)(i.uid & 0xffff) << 16) | (int)m)); else PostMessage(i.h, i.mensaje, new IntPtr((int)i.uid), new IntPtr((int)m)); };
        manda(0x200); manda(der ? 0x204u : 0x201u); manda(der ? 0x205u : 0x202u); if (doble && !der) { manda(0x203); manda(0x202); } if (i.version >= 3) manda(der ? 0x7Bu : 0x400u);
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClassEx(ref Clase c);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool UnregisterClass(string n, IntPtr i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowEx(uint x, string c, string t, uint e, int a, int b, int w, int h, IntPtr p, IntPtr m, IntPtr i, IntPtr d);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr DefWindowProc(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string c, string t);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);
    [DllImport("user32.dll")] static extern bool ChangeWindowMessageFilterEx(IntPtr h, uint m, uint a, IntPtr s);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string s);
    [DllImport("user32.dll")] static extern bool SendNotifyMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint t, out IntPtr r);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CopyIcon(IntPtr h);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(uint p);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);
}

// el panel con los íconos, arriba de la flechita
class Ocultos : Form {
    readonly Bandeja b; readonly float e; readonly Func<int, int, Rectangle> donde; readonly Action alWindows; bool elige; readonly Func<Bandeja.Icono, bool> vista; readonly Action<Bandeja.Icono> cambia; readonly Action<Bandeja.Icono, MouseButtons> toca; readonly Timer t = new Timer { Interval = 60 }; readonly ToolTip ayuda = new Pista { InitialDelay = 300 }; int sobre = -1, W, H, col = 1; bool apretado = true; Rectangle lugar; List<Bandeja.Icono> l = new List<Bandeja.Icono>();
    const int Ce = 44, Bo = 10, Pie = 64;
    public Ocultos(Bandeja b, Func<int, int, Rectangle> donde, Action alWindows, Func<Bandeja.Icono, bool> vista, Action<Bandeja.Icono> cambia, Action<Bandeja.Icono, MouseButtons> toca) {
        this.b = b; this.donde = donde; this.alWindows = alWindows; this.vista = vista; this.cambia = cambia; this.toca = toca; using (Graphics g = CreateGraphics()) e = g.DpiX / 96f; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Text = "Solapita, íconos"; AutoScaleMode = AutoScaleMode.None;
        MouseMove += delegate(object o, MouseEventArgs m) { int i = Cual(m.Location); if (i == sobre) return; sobre = i; Cursor = i == -1 ? Cursors.Default : Cursors.Hand; ayuda.Hide(this); if (i >= 0 && l[i].dice != "") ayuda.Show(l[i].dice.Replace("&", "&&"), this, m.X + (int)(10 * e), m.Y - (int)(34 * e), 4000); Pintar(); };
        MouseUp += delegate(object o, MouseEventArgs m) { int i = Cual(m.Location); if (i == -2) { Close(); alWindows(); } else if (i == -3) { elige = !elige; Pintar(); } else if (i >= 0 && elige) { cambia(l[i]); Pintar(); } else if (i >= 0) { Bandeja.Icono x = l[i]; Close(); toca(x, m.Button); } };
        // un clic en otro lado lo cierra
        t.Tick += delegate { bool a = (GetAsyncKeyState(1) & 0x8000) != 0 || (GetAsyncKeyState(2) & 0x8000) != 0; if (a && !apretado && !lugar.Contains(Cursor.Position)) { Close(); return; } apretado = a; }; t.Start(); b.Cambio = delegate { if (IsHandleCreated && !IsDisposed) BeginInvoke((Action)Pintar); }; FormClosed += delegate { b.Cambio = null; t.Dispose(); ayuda.Dispose(); };
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08080088; return c; } }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }
    protected override void OnShown(EventArgs a) { base.OnShown(a); Pintar(); }
    int Cual(Point p) { if (p.Y > H - (Bo / 2 + Pie / 2) * e) return -2; if (p.Y > H - (Bo / 2 + Pie) * e) return -3; float x = p.X / e - Bo, y = p.Y / e - Bo; if (x < 0 || y < 0 || x >= col * Ce) return -1; int i = (int)(y / Ce) * col + (int)(x / Ce); return i < l.Count ? i : -1; }
    public void Pintar() {
        if (IsDisposed || !IsHandleCreated) return; l = b.Todos(); if (!elige) l.RemoveAll(x => vista(x)); int n = Math.Max(1, l.Count); col = Math.Max(4, Math.Min(6, (int)Math.Ceiling(Math.Sqrt(n * 1.4)))); W = (int)((2 * Bo + col * Ce) * e); H = (int)((2 * Bo + (n + col - 1) / col * Ce + Pie) * e);
        lugar = donde(W, H); using (Bitmap m = Dibujo()) Pestana.Subir(Handle, m, lugar.Location, 255);
    }
    public Bitmap Dibujo() {
        bool os = Solapita.Oscuro(); Bitmap m = new Bitmap(W, lugar.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); Color pasa = os ? Color.FromArgb(46, 56, 63) : Color.FromArgb(217, 226, 231), suave = os ? Color.FromArgb(160, 172, 180) : Color.FromArgb(80, 94, 104);
        using (Graphics g = Graphics.FromImage(m)) {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            using (GraphicsPath p = Inferior.Redondo(new RectangleF(.5f, .5f, W - 1, lugar.Height - 1), 13 * e)) { using (SolidBrush q = new SolidBrush(os ? Color.FromArgb(27, 33, 38) : Color.FromArgb(238, 242, 245))) g.FillPath(q, p); using (Pen f = new Pen(os ? Color.FromArgb(34, 255, 255, 255) : Color.FromArgb(44, 20, 30, 40), 1)) g.DrawPath(f, p); }
            for (int i = 0; i < l.Count; i++) { RectangleF z = new RectangleF((Bo + i % col * Ce + 2) * e, (Bo + i / col * Ce + 2) * e, (Ce - 4) * e, (Ce - 4) * e); if (i == sobre) using (GraphicsPath p = Inferior.Redondo(z, 9 * e)) using (SolidBrush q = new SolidBrush(pasa)) g.FillPath(q, p); float t = 20 * e; g.DrawImage(l[i].img, (float)Math.Round(z.X + (z.Width - t) / 2), (float)Math.Round(z.Y + (z.Height - t) / 2), t, t); if (elige) { bool si = vista(l[i]); Color viva = os ? Color.FromArgb(102, 194, 187) : Color.FromArgb(15, 116, 109); using (GraphicsPath p = Inferior.Redondo(z, 9 * e)) using (Pen q = new Pen(si ? viva : pasa, si ? 2 * e : 1)) g.DrawPath(q, p); } }
            using (Font f = new Font("Segoe UI", 12 * e, FontStyle.Regular, GraphicsUnit.Pixel)) using (StringFormat c = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter }) {
                if (l.Count == 0) using (SolidBrush q = new SolidBrush(suave)) g.DrawString(Idi.T("No hay otros íconos"), f, q, new RectangleF(0, Bo * e, W, Ce * e), c);
                for (int k = 0; k < 2; k++) { RectangleF z = new RectangleF(Bo / 2f * e, H - (Bo / 2f + Pie / 2 * (k + 1) - 2) * e, W - Bo * e, (Pie / 2 - 2) * e); if (sobre == -2 - k) using (GraphicsPath p = Inferior.Redondo(z, 8 * e)) using (SolidBrush q = new SolidBrush(pasa)) g.FillPath(q, p); using (SolidBrush q = new SolidBrush(suave)) g.DrawString(Idi.T(k == 0 ? "Ver la barra de Windows" : elige ? "Listo" : "Elegir cuáles se ven"), f, q, z, c); }
            }
        }
        return m;
    }
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
}
