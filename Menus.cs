// los menús de Solapita: un solo estilo para la barra, el lanzador y la bandeja
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Menus {
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    const int Alto = 34, Icono = 42, Aire = 5;
    static bool Once { get { return Programa.Compilado >= 22000; } }
    static Color Fondo { get { return Solapita.Oscuro() ? Color.FromArgb(31, 37, 42) : Color.FromArgb(252, 253, 253); } }
    static Color Encima { get { return Solapita.Oscuro() ? Color.FromArgb(50, 60, 67) : Color.FromArgb(232, 238, 240); } }
    static Color Raya { get { return Solapita.Oscuro() ? Color.FromArgb(55, 65, 72) : Color.FromArgb(218, 225, 228); } }
    static Color Texto { get { return Solapita.Oscuro() ? Color.FromArgb(233, 237, 239) : Color.FromArgb(26, 34, 40); } }
    static Color Suave { get { return Solapita.Oscuro() ? Color.FromArgb(160, 174, 181) : Color.FromArgb(92, 106, 114); } }
    static Color Acento { get { return Solapita.Oscuro() ? Color.FromArgb(104, 195, 183) : Color.FromArgb(28, 126, 114); } }
    static readonly Dictionary<string, string> dibujos = new Dictionary<string, string> {
        { "Abrir", "\uE8A7" }, { "Fijar en Inicio", "\uE718" }, { "Abrir su carpeta", "\uE8B7" }, { "Copiar la ruta", "\uE8C8" }, { "Quitar de Inicio", "\uE77A" }, { "Poner primero", "\uE74A" }, { "Abrir otra", "\uE710" }, { "Poner en una carpeta", "\uE8B7" }, { "Carpeta nueva", "\uE8F4" }, { "Sacar de la carpeta", "\uE8DE" }, { "Deshacer la carpeta", "\uE74D" }, { "Cambiar el nombre", "\uE8AC" },
        { "Mover a la izquierda", "\uE72B" }, { "Mover a la derecha", "\uE72A" }, { "Fijar a la barra", "\uE718" }, { "Desfijar de la barra", "\uE77A" }, { "Cerrar la ventana", "\uE711" }, { "Cerrar la aplicación", "\uE7E8" }, { "Editar barras y panel", "\uE70F" }, { "Cerrar todas las ventanas", "\uE711" },
        { "Configuración", "\uE713" }, { "Administrador de tareas", "\uE9D9" }, { "Volver a la barra de Windows", "\uE7A7" }, { "Bloquear", "\uE72E" }, { "Suspender", "\uE708" }, { "Reiniciar la PC", "\uE72C" }, { "Apagar", "\uE7E8" },
        { "Traer al frente (Ctrl+Alt+B)", "\uE8A7" }, { "Salir", "\uE711" } };
    static string letra; static string Letra { get { if (letra == null) { letra = "Segoe MDL2 Assets"; using (InstalledFontCollection f = new InstalledFontCollection()) foreach (FontFamily x in f.Families) if (x.Name == "Segoe Fluent Icons") letra = x.Name; } return letra; } }

    public static ContextMenuStrip Nuevo() { ContextMenuStrip c = new ContextMenuStrip(); c.Opening += delegate { Vestir(c); }; return c; }
    // se llama con todo ya agregado: mide el texto más largo y deja todos los renglones iguales
    public static void Vestir(ToolStripDropDownMenu c) {
        float e; using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) e = g.DpiX / 96f;
        if (!(c.Renderer is Pintor)) { c.Renderer = new Pintor(); c.Font = new Font("Segoe UI", 9.75f); c.ShowImageMargin = c.ShowCheckMargin = false; c.DropShadowEnabled = true; if (c.IsHandleCreated) Redondo(c); else c.HandleCreated += delegate { Redondo(c); }; }
        else if (c.IsHandleCreated) Redondo(c); // pudo cambiar el tema
        c.BackColor = Fondo; int ai = (int)(Aire * e), y = 2 * ai; c.Padding = new Padding(0, ai, 0, ai); c.SuspendLayout(); int an = (int)(170 * e);
        foreach (ToolStripItem i in c.Items) { ToolStripMenuItem m = i as ToolStripMenuItem; if (m != null) an = Math.Max(an, (int)((Icono + (m.HasDropDownItems ? 40 : 20)) * e) + TextRenderer.MeasureText(m.Text, c.Font, Size.Empty, TextFormatFlags.NoPrefix).Width); }
        foreach (ToolStripItem i in c.Items) {
            i.AutoSize = false; i.Margin = Padding.Empty; i.Size = new Size(an + 2 * ai, (int)((i is ToolStripSeparator ? 9 : Alto) * e)); y += i.Height; ToolStripMenuItem m = i as ToolStripMenuItem;
            if (m != null && m.HasDropDownItems) Vestir((ToolStripDropDownMenu)m.DropDown);
        }
        c.AutoSize = false; c.MaximumSize = Size.Empty; c.Size = new Size(an + 2 * ai, y); c.ResumeLayout(true);
    }
    static void Redondo(Control c) { if (!Once) return; int r = 2, b = ColorTranslator.ToWin32(Raya); DwmSetWindowAttribute(c.Handle, 33, ref r, 4); DwmSetWindowAttribute(c.Handle, 34, ref b, 4); }
    static string Dibujo(ToolStripMenuItem m) { foreach (KeyValuePair<string, string> d in dibujos) if (Idi.T(d.Key) == m.Text) return d.Value; return m.OwnerItem != null ? "\uE8B7" : ""; }

    class Pintor : ToolStripRenderer {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs a) { a.Graphics.Clear(Fondo); }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs a) { if (!Once) using (Pen p = new Pen(Raya)) a.Graphics.DrawRectangle(p, 0, 0, a.ToolStrip.Width - 1, a.ToolStrip.Height - 1); }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs a) { }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs a) { }
        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs a) { }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs a) { float e = a.Graphics.DpiX / 96; using (Pen p = new Pen(Raya)) a.Graphics.DrawLine(p, 13 * e, a.Item.Height / 2, a.Item.Width - 13 * e, a.Item.Height / 2); }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs a) {
            ToolStripMenuItem m = a.Item as ToolStripMenuItem; if (m == null || !m.Enabled || !(m.Selected || m.Pressed)) return; float e = a.Graphics.DpiX / 96, d = 12 * e; RectangleF r = new RectangleF(Aire * e, e, m.Width - 2 * Aire * e - 1, m.Height - 2 * e - 1);
            a.Graphics.SmoothingMode = SmoothingMode.AntiAlias; using (GraphicsPath p = new GraphicsPath()) using (Brush b = new SolidBrush(Encima)) { p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); a.Graphics.FillPath(b, p); }
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs a) {
            ToolStripMenuItem m = a.Item as ToolStripMenuItem; if (m == null) return; Graphics g = a.Graphics; float e = g.DpiX / 96; int al = m.Height, ic = (int)(18 * e); bool va = m.Selected || m.Pressed;
            if (m.Image != null) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(m.Image, new Rectangle((int)(16 * e), (al - ic) / 2, ic, ic)); }
            else { string t = m.Checked ? "\uE73E" : Dibujo(m); if (t != "") Signo(g, t, 11, new Rectangle((int)(11 * e), 0, (int)(28 * e), al), va || m.Checked ? Acento : Suave); }
            TextRenderer.DrawText(g, m.Text, m.Font, new Rectangle((int)((Icono + Aire) * e), 0, m.Width - (int)((Icono + Aire) * e), al), m.Enabled ? Texto : Suave, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            if (m.HasDropDownItems) Signo(g, "\uE76C", 7.5f, new Rectangle(m.Width - (int)(33 * e), 0, (int)(24 * e), al), Suave);
        }
        static void Signo(Graphics g, string t, float pt, Rectangle r, Color c) { using (Font f = new Font(Letra, pt)) TextRenderer.DrawText(g, t, f, r, c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding); }
    }
}

// la ayuda que sale al dejar el mouse quieto, con el mismo estilo
class Pista : ToolTip {
    public Pista() { OwnerDraw = true; Popup += Mide; Draw += Pinta; }
    static Font Letra { get { return new Font("Segoe UI", 9f); } }
    void Mide(object o, PopupEventArgs a) { float e; string t = GetToolTip(a.AssociatedControl); using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) e = g.DpiX / 96f; if (string.IsNullOrEmpty(t)) { a.ToolTipSize = new Size(a.ToolTipSize.Width + (int)(14 * e), a.ToolTipSize.Height + (int)(9 * e)); return; } using (Font f = Letra) { Size s = TextRenderer.MeasureText(t, f, Size.Empty, TextFormatFlags.NoPrefix); a.ToolTipSize = new Size(s.Width + (int)(16 * e), s.Height + (int)(11 * e)); } }
    void Pinta(object o, DrawToolTipEventArgs a) {
        bool os = Solapita.Oscuro(); Color fondo = os ? Color.FromArgb(40, 49, 55) : Color.White, tinta = os ? Color.FromArgb(233, 237, 239) : Color.FromArgb(26, 34, 40), raya = os ? Color.FromArgb(62, 74, 82) : Color.FromArgb(214, 222, 226); IntPtr dc = a.Graphics.GetHdc(), h; try { h = WindowFromDC(dc); } finally { a.Graphics.ReleaseHdc(dc); }
        bool once = Programa.Compilado >= 22000; if (once && h != IntPtr.Zero) { int r = 3, b = ColorTranslator.ToWin32(raya); DwmSetWindowAttribute(h, 33, ref r, 4); DwmSetWindowAttribute(h, 34, ref b, 4); }
        a.Graphics.Clear(fondo); if (!once) using (Pen p = new Pen(raya)) a.Graphics.DrawRectangle(p, 0, 0, a.Bounds.Width - 1, a.Bounds.Height - 1); using (Font f = Letra) TextRenderer.DrawText(a.Graphics, a.ToolTipText, f, a.Bounds, tinta, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
    [DllImport("user32.dll")] static extern IntPtr WindowFromDC(IntPtr d);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
}
