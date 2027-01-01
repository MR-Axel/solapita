// Sonido: volumen y salida, en un panel arriba del ícono
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Audio {
    public class Salida { public string id = "", n = ""; public bool esta; }
    static Guid nadie = Guid.Empty;
    static IDispositivos Todos() { return (IDispositivos)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"))); }
    static T Con<T>(Func<IVolumen, T> f, T si) {
        IDispositivos t = null; IDispositivo d = null; object v = null;
        try { t = Todos(); if (t.PorDefecto(0, 1, out d) != 0 || d == null) return si; Guid i = typeof(IVolumen).GUID; if (d.Activar(ref i, 23, IntPtr.Zero, out v) != 0) return si; return f((IVolumen)v); } catch (COMException) { return si; } finally { foreach (object o in new[] { v, d, t }) if (o != null) Marshal.ReleaseComObject(o); }
    }
    // de 0 a 100, o -1 si no hay ninguna salida
    public static int Volumen { get { return Con(v => { float x; v.Dar(out x); return (int)Math.Round(x * 100); }, -1); } set { Con(v => { v.Poner(Math.Max(0, Math.Min(100, value)) / 100f, ref nadie); return 0; }, 0); } }
    public static bool Mudo { get { return Con(v => { bool m; v.EstaMudo(out m); return m; }, false); } set { Con(v => { v.Callar(value, ref nadie); return 0; }, 0); } }
    public static List<Salida> Salidas() {
        List<Salida> r = new List<Salida>(); IDispositivos t = null; ILista l = null;
        try {
            t = Todos(); IDispositivo p; string actual = ""; if (t.PorDefecto(0, 1, out p) == 0 && p != null) { p.Id(out actual); Marshal.ReleaseComObject(p); } uint n; if (t.Listar(0, 1, out l) != 0) return r; l.Cuantos(out n);
            for (uint i = 0; i < n; i++) { IDispositivo d; l.Uno(i, out d); IDatos s = null; try { string id; d.Id(out id); d.Datos(0, out s); Clave k = new Clave { g = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), n = 14 }; Valor v; s.Dar(ref k, out v); string nom = v.tipo == 31 ? Marshal.PtrToStringUni(v.p) : ""; PropVariantClear(ref v); r.Add(new Salida { id = id, n = nom ?? "", esta = id == actual }); } finally { if (s != null) Marshal.ReleaseComObject(s); Marshal.ReleaseComObject(d); } }
        } catch (COMException) { } finally { if (l != null) Marshal.ReleaseComObject(l); if (t != null) Marshal.ReleaseComObject(t); } return r;
    }
    // lo mismo que elegirla en Windows
    public static void Elegir(string id) { object o = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9"))); try { for (int rol = 0; rol < 3; rol++) ((IPolitica)o).PorDefecto(id, rol); } finally { Marshal.ReleaseComObject(o); } }

    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct Clave { public Guid g; public int n; }
    [StructLayout(LayoutKind.Sequential)] struct Valor { public ushort tipo, a, b, c; public IntPtr p, q; }
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref Valor v);
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDispositivos { [PreserveSig] int Listar(int que, int estado, out ILista l); [PreserveSig] int PorDefecto(int que, int rol, out IDispositivo d); }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ILista { void Cuantos(out uint n); void Uno(uint i, out IDispositivo d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDispositivo { [PreserveSig] int Activar(ref Guid i, int c, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); void Datos(int modo, out IDatos d); void Id([MarshalAs(UnmanagedType.LPWStr)] out string s); }
    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDatos { void Cuantas(out uint n); void Cual(uint i, out Clave k); void Dar(ref Clave k, out Valor v); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IVolumen { void A(IntPtr p); void B(IntPtr p); void Canales(out uint n); void PonerDb(float v, ref Guid g); void Poner(float v, ref Guid g); void DarDb(out float v); void Dar(out float v); void C(uint c, float v, ref Guid g); void D(uint c, float v, ref Guid g); void E(uint c, out float v); void F(uint c, out float v); void Callar([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid g); void EstaMudo([MarshalAs(UnmanagedType.Bool)] out bool m); }
    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IPolitica { void A(); void B(); void C(); void D(); void E(); void F(); void G(); void H(); void I(); void J(); [PreserveSig] int PorDefecto([MarshalAs(UnmanagedType.LPWStr)] string id, int rol); }
}

class PanelSonido : Form {
    readonly float e; readonly int cx, piso; readonly Timer t = new Timer { Interval = 60 }; List<Audio.Salida> l = new List<Audio.Salida>(); int vol, sobre = -1, W, H, vueltas; bool mudo, mueve, apretado = true; Rectangle lugar; readonly Action alWindows; readonly Action<Exception> registra;
    const int An = 320, Arriba = 92, Fila = 40, Bo = 10, Pie = 36, X0 = 56, X1 = 262;
    public PanelSonido(int cx, int piso, Action alWindows, Action<Exception> registra) {
        this.cx = cx; this.piso = piso; this.alWindows = alWindows; this.registra = registra; using (Graphics g = CreateGraphics()) e = g.DpiX / 96f; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Text = "Solapita, sonido"; AutoScaleMode = AutoScaleMode.None;
        MouseDown += delegate(object o, MouseEventArgs m) { if (m.Button == MouseButtons.Left && Cual(m.Location) == -4) { mueve = true; Llevar(m.X); } }; MouseMove += delegate(object o, MouseEventArgs m) { if (mueve) { Llevar(m.X); return; } int i = Cual(m.Location); if (i == sobre) return; sobre = i; Cursor = i == -1 ? Cursors.Default : Cursors.Hand; Pintar(); };
        MouseUp += delegate(object o, MouseEventArgs m) { if (mueve) { mueve = false; return; } int i = Cual(m.Location); try { if (i == -2) { Close(); this.alWindows(); } else if (i == -3) { Audio.Mudo = mudo = !mudo; Pintar(); } else if (i >= 0) { Audio.Elegir(l[i].id); Leer(); Pintar(); } } catch (Exception x) { this.registra(x); } };
        MouseWheel += delegate(object o, MouseEventArgs m) { Poner(vol + (m.Delta > 0 ? 2 : -2)); }; MouseCaptureChanged += delegate { if (!Capture) mueve = false; };
        // un clic afuera lo cierra; y si el volumen cambia por otro lado, se ve
        t.Tick += delegate { bool a = ((GetAsyncKeyState(1) | GetAsyncKeyState(2)) & 0x8000) != 0; if (a && !apretado && !lugar.Contains(Cursor.Position)) { Close(); return; } apretado = a; if (!mueve && ++vueltas % 8 == 0) { int v = Audio.Volumen; bool c = Audio.Mudo; if (v != vol || c != mudo) { vol = v; mudo = c; Pintar(); } } }; t.Start(); FormClosed += delegate { t.Dispose(); };
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08080088; return c; } }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }
    protected override void OnShown(EventArgs a) { base.OnShown(a); Leer(); Pintar(); }
    public void Leer() { l = Audio.Salidas(); vol = Audio.Volumen; mudo = Audio.Mudo; }
    void Llevar(int x) { Poner((int)Math.Round((x / e - X0) * 100 / (X1 - X0))); }
    void Poner(int v) { if (vol < 0) return; v = Math.Max(0, Math.Min(100, v)); if (v == vol && !mudo) return; vol = v; try { if (mudo && v > 0) Audio.Mudo = mudo = false; Audio.Volumen = v; } catch (Exception x) { registra(x); } Pintar(); }
    // -2 pie, -3 silenciar, -4 volumen
    int Cual(Point p) { float x = p.X / e, y = p.Y / e; if (y > H / e - Bo / 2f - Pie) return -2; if (y > 36 && y < 84) return x < X0 - 8 ? -3 : x < X1 + 10 ? -4 : -1; int i = y < Arriba ? -1 : (int)((y - Arriba) / Fila); return i < l.Count ? i : -1; }
    public void Medir() { W = (int)(An * e); H = (int)((Arriba + l.Count * Fila + Bo + Pie) * e); Rectangle z = Screen.PrimaryScreen.Bounds; lugar = new Rectangle(Math.Max(z.Left + (int)(8 * e), Math.Min(cx - W / 2, z.Right - W - (int)(8 * e))), piso - H - (int)(8 * e), W, H); }
    void Pintar() { if (IsDisposed || !IsHandleCreated) return; Medir(); using (Bitmap b = Dibujo()) Pestana.Subir(Handle, b, lugar.Location, 255); }
    public Bitmap Dibujo() {
        bool os = Solapita.Oscuro(); Bitmap m = new Bitmap(W, H, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); Color pasa = os ? Color.FromArgb(46, 56, 63) : Color.FromArgb(217, 226, 231), tinta = os ? Color.FromArgb(233, 237, 239) : Color.FromArgb(26, 34, 40), suave = os ? Color.FromArgb(160, 172, 180) : Color.FromArgb(80, 94, 104), viva = os ? Color.FromArgb(102, 194, 187) : Color.FromArgb(15, 116, 109);
        using (Graphics g = Graphics.FromImage(m)) using (SolidBrush ti = new SolidBrush(tinta)) using (SolidBrush su = new SolidBrush(suave)) using (SolidBrush vi = new SolidBrush(viva)) using (SolidBrush pa = new SolidBrush(pasa)) {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            using (GraphicsPath p = Inferior.Redondo(new RectangleF(.5f, .5f, W - 1, H - 1), 13 * e)) { using (SolidBrush q = new SolidBrush(os ? Color.FromArgb(27, 33, 38) : Color.FromArgb(238, 242, 245))) g.FillPath(q, p); using (Pen f = new Pen(os ? Color.FromArgb(34, 255, 255, 255) : Color.FromArgb(44, 20, 30, 40), 1)) g.DrawPath(f, p); }
            using (Font fu = new Font("Segoe UI Semibold", 13.5f * e, FontStyle.Regular, GraphicsUnit.Pixel)) using (Font f = new Font("Segoe UI", 13 * e, FontStyle.Regular, GraphicsUnit.Pixel)) using (Font fc = new Font("Segoe UI", 12 * e, FontStyle.Regular, GraphicsUnit.Pixel)) using (StringFormat iz = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter }) using (StringFormat ce = new StringFormat(iz) { Alignment = StringAlignment.Center }) using (StringFormat de = new StringFormat(iz) { Alignment = StringAlignment.Far }) {
                g.DrawString(Idi.T("Sonido"), fu, ti, new RectangleF(16 * e, 12 * e, 200 * e, 22 * e), iz); if (sobre == -3) using (GraphicsPath p = Inferior.Redondo(new RectangleF(10 * e, 42 * e, 34 * e, 34 * e), 9 * e)) g.FillPath(pa, p); Parlante(g, 17 * e, 49 * e, 20 * e, mudo ? suave : tinta, mudo || vol <= 0);
                float y = 59 * e, x0 = X0 * e, x1 = X1 * e, x = x0 + (x1 - x0) * Math.Max(0, vol) / 100f; using (GraphicsPath p = Inferior.Redondo(new RectangleF(x0, y - 2.5f * e, x1 - x0, 5 * e), 2.5f * e)) using (SolidBrush q = new SolidBrush(os ? Color.FromArgb(62, 74, 82) : Color.FromArgb(200, 210, 216))) g.FillPath(q, p); if (x - x0 > 5 * e) using (GraphicsPath p = Inferior.Redondo(new RectangleF(x0, y - 2.5f * e, x - x0, 5 * e), 2.5f * e)) g.FillPath(mudo ? su : vi, p); float r = (sobre == -4 || mueve ? 9 : 8) * e; if (vol >= 0) g.FillEllipse(mudo ? su : vi, x - r, y - r, 2 * r, 2 * r);
                g.DrawString(vol < 0 ? "" : vol.ToString(), f, ti, new RectangleF(266 * e, 48 * e, 40 * e, 22 * e), de);
                for (int i = 0; i < l.Count; i++) { RectangleF z = new RectangleF(Bo * e, (Arriba + i * Fila) * e, (An - 2 * Bo) * e, (Fila - 2) * e); if (i == sobre) using (GraphicsPath p = Inferior.Redondo(z, 9 * e)) g.FillPath(pa, p); g.DrawString(l[i].n, f, l[i].esta ? ti : su, new RectangleF(z.X + 32 * e, z.Y, z.Width - 40 * e, z.Height), iz); if (l[i].esta) using (Pen p = new Pen(viva, 2 * e) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) { float a = z.X + 10 * e, b = z.Y + z.Height / 2; g.DrawLines(p, new[] { new PointF(a, b), new PointF(a + 4 * e, b + 4 * e), new PointF(a + 11 * e, b - 5 * e) }); } }
                RectangleF k = new RectangleF(Bo / 2f * e, H - (Bo / 2f + Pie - 4) * e, W - Bo * e, (Pie - 4) * e); if (sobre == -2) using (GraphicsPath p = Inferior.Redondo(k, 8 * e)) g.FillPath(pa, p); g.DrawString(Idi.T("Ajustes rápidos de Windows"), fc, su, k, ce);
            }
        }
        return m;
    }
    static void Parlante(Graphics g, float x, float y, float t, Color c, bool mudo) { GraphicsState s = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(t / 24, t / 24); using (Pen p = new Pen(c, 1.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) { g.DrawPolygon(p, new[] { new PointF(4, 9.5f), new PointF(4, 14.5f), new PointF(7.5f, 14.5f), new PointF(12, 18.5f), new PointF(12, 5.5f), new PointF(7.5f, 9.5f) }); if (mudo) { g.DrawLine(p, 16, 9.5f, 21, 14.5f); g.DrawLine(p, 21, 9.5f, 16, 14.5f); } else { g.DrawArc(p, 11, 8, 8, 8, -50, 100); g.DrawArc(p, 8, 5, 14, 14, -45, 90); } } g.Restore(s); }
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
}
