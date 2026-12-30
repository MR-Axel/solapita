// Botón flotante de algo minimizado: un clic lo devuelve como estaba, arrastrando se mueve, y el clic con la rueda lo cierra
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class Ficho : Form {
    Image imagen; readonly string letra; readonly Action abrir, cerrar; readonly float e; bool dentro, movio; Point desde; Point? antes; readonly ToolTip pista = new ToolTip();
    public Ficho(string nombre, Point lugar, Action alAbrir, Action alCerrar) {
        abrir = alAbrir; cerrar = alCerrar; letra = nombre == "" ? "?" : nombre.Substring(0, 1).ToUpperInvariant(); using (Graphics g = CreateGraphics()) e = g.DpiX / 96f; int n = (int)(46 * e);
        Text = "Solapita, minimizada"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; DoubleBuffered = true; BackColor = Color.FromArgb(36, 44, 50); Bounds = new Rectangle(lugar, new Size(n, n)); Opacity = .9; Cursor = Cursors.Hand; pista.SetToolTip(this, nombre + "\nClic para abrir, con la rueda se cierra");
    }
    public void Poner(Image i) { Image v = imagen; imagen = i; if (v != null) v.Dispose(); Invalidate(); }
    protected override void OnPaint(PaintEventArgs a) {
        Graphics g = a.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; if (dentro) using (SolidBrush q = new SolidBrush(Color.FromArgb(54, 66, 74))) g.FillRectangle(q, ClientRectangle);
        if (imagen != null) { float m = Math.Min(26 * e / imagen.Width, 26 * e / imagen.Height), w = imagen.Width * m, h = imagen.Height * m; g.DrawImage(imagen, (Width - w) / 2, (Height - h) / 2, w, h); }
        else using (Font f = new Font("Segoe UI Semibold", 15f)) TextRenderer.DrawText(g, letra, f, ClientRectangle, Color.FromArgb(102, 194, 187), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        using (Pen p = new Pen(Color.FromArgb(70, 102, 194, 187), 2 * e)) g.DrawLine(p, Width * .3f, Height - 3 * e, Width * .7f, Height - 3 * e);
    }
    protected override void OnMouseDown(MouseEventArgs m) { if (m.Button == MouseButtons.Middle) { cerrar(); return; } if (m.Button != MouseButtons.Left) return; desde = Cursor.Position; antes = Location; movio = false; Capture = true; }
    protected override void OnMouseMove(MouseEventArgs m) { if (!dentro) { dentro = true; Invalidate(); } if (antes == null) return; Point p = Cursor.Position; int dx = p.X - desde.X, dy = p.Y - desde.Y; if (!movio && Math.Abs(dx) + Math.Abs(dy) < 6 * e) return; movio = true; Location = new Point(antes.Value.X + dx, antes.Value.Y + dy); }
    protected override void OnMouseUp(MouseEventArgs m) { if (antes == null) return; antes = null; Capture = false; if (!movio) { abrir(); return; } Location = Dentro(Location, Size); }
    protected override void OnMouseLeave(EventArgs a) { dentro = false; Invalidate(); }
    public static Point Dentro(Point p, Size t) { Rectangle s = SystemInformation.VirtualScreen; s.X += Programa.Corrida; return new Point(Math.Max(s.Left, Math.Min(p.X, s.Right - t.Width)), Math.Max(s.Top, Math.Min(p.Y, s.Bottom - t.Height))); }
    public void Encima() { SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13); }
    protected override void Dispose(bool d) { if (d) { if (imagen != null) imagen.Dispose(); pista.Dispose(); } base.Dispose(d); }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08000088; return c; } }
    protected override void OnHandleCreated(EventArgs a) { base.OnHandleCreated(a); int r = 2; DwmSetWindowAttribute(Handle, 33, ref r, 4); }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
}
