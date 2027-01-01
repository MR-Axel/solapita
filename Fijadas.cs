// La última captura copiada y las imágenes fijadas en pantalla
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

// imagen siempre encima: la rueda acerca, la esquina cambia el tamaño y abajo está la transparencia.
// Con zoom, arrastrar recorre la imagen y la franja de arriba mueve la ventana
class Fijada : Form, IFija {
    public static readonly List<Fijada> Todas = new List<Fijada>();
    readonly Image imagen; readonly float e; readonly System.Windows.Forms.Timer afina = new System.Windows.Forms.Timer { Interval = 140 }; Bitmap lista; bool dentro; int modo; Point desde; Rectangle antes; // modo: 1 mover, 2 agrandar, 3 transparencia, 4 recorrer
    double opaca = Fijas.Normal, zoom = 1; PointF origen, origenAntes; // origen: la esquina de la imagen que se ve, en sus propios píxeles
    public static string Recuerdo = ""; public static Action<string> Guardar;
    string juego = Fijas.Juego; readonly DateTime nacio = DateTime.Now; public DateTime Nacio { get { return nacio; } } public void Asociar(string j) { juego = j; Fijas.Tocar(); } public string Juego { get { return juego; } } public Image Imagen { get { return imagen; } } public readonly string Archivo = "img-" + Guid.NewGuid().ToString("N") + ".png";
    public Puesto Estado() { if (queda != null) sitio = queda.Location; return new Puesto { tipo = "imagen", archivo = Archivo, opaca = (int)Math.Round(opaca * 100), zoom = (int)Math.Round(zoom * 100), x = Left - Programa.Corrida, y = Top, ancho = Width, alto = Height, ox = (int)origen.X, oy = (int)origen.Y, min = ficho != null, lugar = ficho != null || sitio != null, bx = ficho != null ? ficho.Left - Programa.Corrida : sitio != null ? sitio.Value.X - Programa.Corrida : 0, by = ficho != null ? ficho.Top : sitio != null ? sitio.Value.Y : 0 }; }
    public void Mostrar(Puesto p) { opaca = Fijas.Nivel(p.opaca); Fijas.Poner(this, opaca); zoom = Math.Max(1, Math.Min(12, p.zoom / 100.0)); Bounds = new Rectangle(new Point(p.x + Programa.Corrida, p.y), Medida(p.ancho)); Fijas.ALaVista(this); Ubicar(p.ox, p.oy); if (p.min || p.lugar) sitio = new Point(p.bx + Programa.Corrida, p.by); if (p.min) { IntPtr h = Handle; Achicar(new Point(p.bx + Programa.Corrida, p.by)); } else { Show(); Quedar(); Encima(); } }
    public Fijada(Image i, Puesto p) : this(i) { if (p.archivo != "") Archivo = Path.GetFileName(p.archivo); }
    public Fijada(Image i) {
        imagen = i; using (Graphics g = CreateGraphics()) e = g.DpiX / 96f;
        Text = "Solapita, imagen fijada"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; DoubleBuffered = true; ResizeRedraw = true; BackColor = Color.FromArgb(24, 29, 33);
        Rectangle s = Screen.PrimaryScreen.WorkingArea; double k = Math.Min(1, Math.Min(s.Width * .34 / i.Width, s.Height * .5 / i.Height)); Size t = Medida(i.Width * k);
        int n = Todas.Count % 6 * (int)(28 * e); Point l = new Point(s.Left + (int)(24 * e), s.Top + (int)(s.Height * .16));
        // la próxima sale como quedó la última: transparencia, tamaño y lugar
        string[] r = Recuerdo.Split(','); int o, a, x, y; if (r.Length == 4 && int.TryParse(r[0], out o) && int.TryParse(r[1], out a) && int.TryParse(r[2], out x) && int.TryParse(r[3], out y)) { opaca = Fijas.Nivel(o); t = Medida(Math.Sqrt((double)a * i.Width / i.Height)); l = new Point(x, y); Rectangle v = SystemInformation.VirtualScreen; if (!v.Contains(new Point(x + 30, y + 30))) l = new Point(s.Left + (int)(24 * e), s.Top + (int)(24 * e)); }
        Fijas.Poner(this, opaca); Bounds = new Rectangle(new Point(l.X + n + Programa.Corrida, l.Y + n), t);
        afina.Tick += delegate { afina.Stop(); Preparar(); Invalidate(); }; Preparar(); Todas.Add(this); mini = Miniatura(); Fijas.Todas.Add(this); Fijas.Avisar();
        FormClosed += delegate { Todas.Remove(this); Fijas.Todas.Remove(this); Fijas.Avisar(); if (ficho != null) { ficho.Close(); ficho.Dispose(); } if (queda != null) { queda.Close(); queda.Dispose(); } afina.Dispose(); if (lista != null) lista.Dispose(); imagen.Dispose(); };
    }
    Size Medida(double ancho) { Rectangle s = Screen.PrimaryScreen.Bounds; double p = (double)imagen.Height / imagen.Width, a = Math.Max(150 * e, Math.Min(ancho, s.Width * .95)); if (a * p > s.Height * .95) a = s.Height * .95 / p; if (a * p < 60 * e) a = 60 * e / p; return new Size((int)a, Math.Max(1, (int)(a * p))); }
    void Preparar() { Bitmap b = new Bitmap(ClientSize.Width, ClientSize.Height); using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(imagen, new Rectangle(Point.Empty, b.Size), Vista, GraphicsUnit.Pixel); } if (lista != null) lista.Dispose(); lista = b; }
    RectangleF Vista { get { return new RectangleF(origen.X, origen.Y, (float)(imagen.Width / zoom), (float)(imagen.Height / zoom)); } }
    void Recordar() { Recuerdo = (int)Math.Round(opaca * 100) + "," + Width * Height + "," + (Left - Programa.Corrida) + "," + Top; if (Guardar != null) Guardar(Recuerdo); Fijas.Tocar(); }
    void Ubicar(double x, double y) { origen = new PointF((float)Math.Max(0, Math.Min(x, imagen.Width - imagen.Width / zoom)), (float)Math.Max(0, Math.Min(y, imagen.Height - imagen.Height / zoom))); Suelta(); }
    void Suelta() { if (lista != null) { lista.Dispose(); lista = null; } afina.Stop(); afina.Start(); Invalidate(); Fijas.Tocar(); }
    void Acercar(double z, Point p) { z = Math.Max(1, Math.Min(12, z)); if (z == zoom) return; double ix = origen.X + p.X / (double)Width * imagen.Width / zoom, iy = origen.Y + p.Y / (double)Height * imagen.Height / zoom; zoom = z; Ubicar(ix - p.X / (double)Width * imagen.Width / z, iy - p.Y / (double)Height * imagen.Height / z); }
    Rectangle Franja { get { return new Rectangle(0, 0, Width, (int)(36 * e)); } }
    Rectangle Cierra { get { int n = (int)(26 * e); return new Rectangle(Width - n - (int)(8 * e), (int)(8 * e), n, n); } }
    Rectangle Baja { get { Rectangle c = Cierra; c.X -= c.Width + (int)(6 * e); return c; } }
    readonly int id = Fijas.Numero(); Bitmap mini; public int Id { get { return id; } } public string Tipo { get { return "imagen"; } } public string Nombre { get { return Idi.T("Imagen ") + imagen.Width + " × " + imagen.Height; } } public bool Minimizada { get { return ficho != null; } } public Image Mini { get { return mini; } }
    public void Abrir() { if (ficho != null) Volver(); Fijas.ALaVista(this); Encima(); } public void Cerrar() { Close(); } public void Centrar() { Fijas.AlCentro(this); } public bool Reservada { get { return false; } }
    // con zoom, la IA recibe la parte que se está mirando
    public Task<Lectura> Leer() { if (ficho != null) return Task.FromResult<Lectura>(null); RectangleF v = Vista; using (Bitmap b = new Bitmap(Math.Max(1, (int)v.Width), Math.Max(1, (int)v.Height))) { using (Graphics g = Graphics.FromImage(b)) g.DrawImage(imagen, new Rectangle(Point.Empty, b.Size), v, GraphicsUnit.Pixel); return Task.FromResult(new Lectura { nombre = Nombre, foto = Solapita.Achicar(b, 1400, 82) }); } }
    Bitmap Miniatura() { int n = Math.Min(imagen.Width, imagen.Height); Bitmap b = new Bitmap(64, 64); using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(imagen, new Rectangle(0, 0, 64, 64), new Rectangle((imagen.Width - n) / 2, (imagen.Height - n) / 2, n, n), GraphicsUnit.Pixel); } return b; }
    Ficho ficho;
    void Minimizar() { Achicar(Fijas.EnElMouse(e)); } public void Esconder() { Achicar(Fijas.EnLaEsquina(this, e)); }
    Point? sitio;
    public Form Cara { get { return ficho != null ? (Form)ficho : this; } } public Form Queda { get { return queda; } } Ficho queda; void Alternar() { if (ficho != null) Volver(); else Esconder(); }
    void Quedar() { if (sitio == null || ficho != null || queda != null) return; queda = Boton(Fijas.Sitio(sitio, this, e)); queda.Abierto = true; }
    Ficho Boton(Point donde) { Ficho b = new Ficho(id, Idi.T("Imagen"), donde, delegate { BeginInvoke((Action)Alternar); }, delegate { BeginInvoke((Action)Close); }); b.Poner(new Bitmap(mini)); b.Show(); return b; }
    public void Llevar(Func<Rectangle, Point> f) { Location = f(Bounds); int n = (int)(46 * e); if (ficho != null) ficho.Location = f(ficho.Bounds); else if (queda != null) queda.Location = f(queda.Bounds); else if (sitio != null) sitio = f(new Rectangle(sitio.Value, new Size(n, n))); Fijas.Tocar(); }
    void Achicar(Point donde) { if (ficho != null) return; modo = 0; Capture = false; if (queda != null) { ficho = queda; queda = null; ficho.Abierto = false; } else ficho = Boton(Fijas.Sitio(sitio, this, e)); Hide(); Fijas.Avisar(); }
    void Volver() { if (ficho == null) return; queda = ficho; ficho = null; queda.Abierto = true; sitio = queda.Location; dentro = false; Show(); Encima(); Fijas.Avisar(); }
    Rectangle Esquina { get { int n = (int)(24 * e); return new Rectangle(Width - n, Height - n, n, n); } }
    Rectangle Barra { get { int a = Math.Min((int)(150 * e), Width - (int)(60 * e)); return new Rectangle((int)(12 * e), Height - (int)(32 * e), a, (int)(24 * e)); } }
    protected override void OnPaint(PaintEventArgs a) {
        Graphics g = a.Graphics; if (lista != null && lista.Size == ClientSize) g.DrawImageUnscaled(lista, 0, 0); else { g.InterpolationMode = InterpolationMode.Low; g.DrawImage(imagen, ClientRectangle, Vista.X, Vista.Y, Vista.Width, Vista.Height, GraphicsUnit.Pixel); }
        if (!dentro && modo == 0) return; g.SmoothingMode = SmoothingMode.AntiAlias; Color v = Color.FromArgb(102, 194, 187);
        using (SolidBrush f = new SolidBrush(Color.FromArgb(205, 20, 25, 29))) using (Pen b = new Pen(Color.White, 1.8f * e) { StartCap = LineCap.Round, EndCap = LineCap.Round }) {
            Rectangle c = Cierra; g.FillEllipse(f, c); float m = 9 * e; g.DrawLine(b, c.Left + m, c.Top + m, c.Right - m, c.Bottom - m); g.DrawLine(b, c.Right - m, c.Top + m, c.Left + m, c.Bottom - m);
            Fijas.Raya(g, Baja, e); int tk = Fijas.Tecla(id); if (tk > 0) Fijas.Chapa(g, tk, Baja.X - 22 * e, Baja.Y + 5 * e, e);
            Rectangle r = Barra; using (GraphicsPath p = new GraphicsPath()) { int d = r.Height; p.AddArc(r.Left, r.Top, d, d, 90, 180); p.AddArc(r.Right - d, r.Top, d, d, 270, 180); p.CloseFigure(); g.FillPath(f, p); }
            float x0 = r.Left + 13 * e, x1 = r.Right - 13 * e, y = r.Top + r.Height / 2f, x = x0 + (x1 - x0) * (float)((opaca - Fijas.Piso) / (1 - Fijas.Piso));
            using (Pen q = new Pen(Color.FromArgb(120, 255, 255, 255), 3 * e)) g.DrawLine(q, x0, y, x1, y); using (Pen q = new Pen(v, 3 * e)) g.DrawLine(q, x0, y, x, y); using (SolidBrush q = new SolidBrush(v)) g.FillEllipse(q, x - 6 * e, y - 6 * e, 12 * e, 12 * e);
            if (zoom > 1) { string tz = "×" + zoom.ToString("0.#"); using (Font ft = new Font("Segoe UI Semibold", 9f)) { SizeF m2 = g.MeasureString(tz, ft); using (SolidBrush q = new SolidBrush(Color.FromArgb(120, 20, 25, 29))) g.FillRectangle(q, Franja); g.DrawString(tz, ft, Brushes.White, 12 * e, (Franja.Height - m2.Height) / 2); float gx = Width / 2f; using (Pen q = new Pen(Color.FromArgb(170, 255, 255, 255), 3 * e) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(q, gx - 16 * e, Franja.Height / 2f, gx + 16 * e, Franja.Height / 2f); } }
            Rectangle z = Esquina; g.FillPolygon(f, new[] { new Point(z.Right, z.Top), new Point(z.Right, z.Bottom), new Point(z.Left, z.Bottom) }); for (int k = 1; k < 3; k++) g.DrawLine(b, z.Right - k * 5 * e, z.Bottom - 3 * e, z.Right - 3 * e, z.Bottom - k * 5 * e);
        }
    }
    void Aclarar(int x) { Rectangle r = Barra; double p = (x - r.Left - 13 * e) / (r.Width - 26 * e); opaca = Fijas.Piso + (1 - Fijas.Piso) * Math.Max(0, Math.Min(1, p)); Fijas.Suave(this, opaca); Invalidate(); }
    void Tamano(double ancho, Point centro) { Size t = Medida(ancho); if (t == Size) return; double k = (double)t.Width / Width; Bounds = new Rectangle(new Point(Left + (int)(centro.X - centro.X * k), Top + (int)(centro.Y - centro.Y * k)), t); afina.Stop(); afina.Start(); }
    protected override void OnMouseDown(MouseEventArgs m) {
        if (m.Button == MouseButtons.Middle || m.Button == MouseButtons.Left && Cierra.Contains(m.Location)) { Close(); return; } if (m.Button != MouseButtons.Left) return; if (Baja.Contains(m.Location)) { BeginInvoke((Action)Minimizar); return; }
        modo = Barra.Contains(m.Location) ? 3 : Esquina.Contains(m.Location) ? 2 : zoom > 1 && !Franja.Contains(m.Location) ? 4 : 1; origenAntes = origen; desde = Cursor.Position; antes = Bounds; Capture = true; if (modo == 3) Aclarar(m.X);
    }
    protected override void OnMouseMove(MouseEventArgs m) {
        if (!dentro) { dentro = true; Invalidate(); } Point p = Cursor.Position;
        if (modo == 0) Cursor = Cierra.Contains(m.Location) || Baja.Contains(m.Location) || Barra.Contains(m.Location) ? Cursors.Hand : Esquina.Contains(m.Location) ? Cursors.SizeNWSE : zoom > 1 && !Franja.Contains(m.Location) ? Cursors.Hand : Cursors.SizeAll;
        else if (modo == 4) Ubicar(origenAntes.X - (p.X - desde.X) * imagen.Width / zoom / Width, origenAntes.Y - (p.Y - desde.Y) * imagen.Height / zoom / Height);
        else if (modo == 1) Location = new Point(antes.X + p.X - desde.X, antes.Y + p.Y - desde.Y); else if (modo == 2) Tamano(Math.Max(antes.Width + p.X - desde.X, (antes.Height + p.Y - desde.Y) * (double)imagen.Width / imagen.Height), Point.Empty); else Aclarar(m.X);
    }
    protected override void OnMouseUp(MouseEventArgs m) { modo = 0; Capture = false; Rectangle s = SystemInformation.VirtualScreen; s.X += Programa.Corrida; Location = new Point(Math.Max(s.Left - Width + 60, Math.Min(Left, s.Right - 60)), Math.Max(s.Top, Math.Min(Top, s.Bottom - 60))); Recordar(); }
    protected override void OnMouseDoubleClick(MouseEventArgs m) { if (Barra.Contains(m.Location) || Esquina.Contains(m.Location)) return; modo = 0; zoom = 1; Ubicar(0, 0); }
    protected override void OnMouseLeave(EventArgs a) { if (modo == 0) { dentro = false; Invalidate(); } }
    protected override void OnMouseWheel(MouseEventArgs m) { Acercar(zoom * (m.Delta > 0 ? 1.2 : 1 / 1.2) < 1.05 ? 1 : zoom * (m.Delta > 0 ? 1.2 : 1 / 1.2), m.Location); }
    public void Encima() { if (ficho != null) { ficho.Encima(); return; } SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x213); if (queda != null) queda.Encima(); }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08000088; return c; } }
    protected override void OnHandleCreated(EventArgs a) { base.OnHandleCreated(a); int r = 2; DwmSetWindowAttribute(Handle, 33, ref r, 4); }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } base.WndProc(ref m); }
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
}

partial class Solapita {
    byte[] ultima; bool esperandoCopia; DateTime copiaPropia, repasoFijas;
    // cuando se copia una imagen (un recorte de pantalla, por ejemplo) se ofrece fijarla. Queda en memoria, no se guarda en disco
    async void Copiaron() {
        if (esperandoCopia || !general["capturas"] || DateTime.UtcNow < copiaPropia) return; esperandoCopia = true;
        try {
            await Task.Delay(250);
            for (int i = 0; i < 4; i++) {
                try {
                    if (!Clipboard.ContainsImage()) { if (Clipboard.ContainsText()) Direccion(Clipboard.GetText()); return; }
                    using (Image m = Clipboard.GetImage()) { if (m == null || m.Width < 24 || m.Height < 24) return; Recibir(m); } return;
                } catch (ExternalException) { } await Task.Delay(200);
            }
        } catch (Exception x) { Registrar(x); } finally { esperandoCopia = false; }
    }
    // una dirección copiada se ofrece para fijar. No se abre nada hasta que la persona lo pide
    string direccion = "";
    void Direccion(string t) {
        t = t.Trim(); if (t.Length > 2000 || t.IndexOfAny(new[] { ' ', '\n', '\r', '\t' }) >= 0 || !Pagina.Sirve(t)) return; Uri u = new Uri(t);
        if (u.AbsolutePath.StartsWith("/calendar/ical/") || Video.IsMatch(u.Host)) return; // las direcciones secretas y las reuniones no
        direccion = u.AbsoluteUri; ultima = null; Mandar(new { op = "pagina", sitio = u.Host.StartsWith("www.") ? u.Host.Substring(4) : u.Host }); Copiado();
    }
    void Copiado() { if (!porCopia) copiaDesde = DateTime.UtcNow; MostrarCopia(); }
    void FijarPagina() {
        if (direccion == "") return; foreach (Pagina p in Pagina.Todas) if (p.Destino == direccion) { Fijas.Soltar(p); p.Abrir(); return; } PrepararFijas(); PrepararPaginas();
        new Pagina(direccion, Path.Combine(datos, "pagina")).Show(); if (PantallaCompleta()) Pagina.Todas[Pagina.Todas.Count - 1].ConJuego(true);
    }
    void Recibir(Image m) {
        using (Bitmap b = new Bitmap(m.Width, m.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb)) {
            using (Graphics g = Graphics.FromImage(b)) { g.Clear(Color.Black); g.DrawImage(m, 0, 0, m.Width, m.Height); } using (MemoryStream s = new MemoryStream()) { b.Save(s, System.Drawing.Imaging.ImageFormat.Png); ultima = s.ToArray(); direccion = ""; }
            Mandar(new { op = "captura", mini = "data:image/jpeg;base64," + Convert.ToBase64String(Achicar(b, 200, 82)), ancho = b.Width, alto = b.Height }); Copiado();
        }
    }
    void Fijar() {
        if (ultima == null) { FijarPagina(); return; } PrepararFijas();
        if (Fijada.Guardar == null) { string f = Path.Combine(datos, "fijada.txt"); try { if (File.Exists(f)) Fijada.Recuerdo = File.ReadAllText(f); } catch (IOException x) { Registrar(x); } Fijada.Guardar = t => { try { Escribir("fijada.txt", System.Text.Encoding.UTF8.GetBytes(t)); } catch (IOException x) { Registrar(x); } }; }
        using (MemoryStream s = new MemoryStream(ultima)) using (Image i = Image.FromStream(s)) new Fijada(new Bitmap(i)).Show(); }
    void AvisarFijas() {
        List<object> l = new List<object>(); foreach (IFija f in Fijas.Todas) { string i = ""; try { if (f.Mini != null) using (Bitmap b = new Bitmap(f.Mini, new Size(48, 48))) using (MemoryStream s = new MemoryStream()) { b.Save(s, System.Drawing.Imaging.ImageFormat.Png); i = "data:image/png;base64," + Convert.ToBase64String(s.ToArray()); } } catch (Exception x) { Registrar(x); } l.Add(new { id = f.Id, nombre = f.Nombre, tipo = f.Tipo, min = f.Minimizada, reservada = f.Reservada, atajo = Fijas.Atajo(f.Id), icono = i }); }
        Mandar(new { op = "fijas", lista = l });
    }
    void ConFija(string id, bool cierra) { int n; if (!int.TryParse(id, out n)) return; IFija f = Fijas.Todas.Find(x => x.Id == n); if (f == null) return; if (cierra) f.Cerrar(); else { bool m = f.Minimizada; if (Fijas.Soltar(f) && !m) return; f.Abrir(); if (!m) f.Centrar(); } }
    // un juego que vuelve adelante no las tapa
    void RepasarFijas() { if (VentanaMod.Todas.Count == 0 && Fijada.Todas.Count == 0 && Pagina.Todas.Count == 0 && Recorte.Abierto == null || DateTime.UtcNow < repasoFijas) return; repasoFijas = DateTime.UtcNow.AddMilliseconds(500); bool j = PantallaCompleta(); foreach (Pagina p in Pagina.Todas) p.ConJuego(j); if (j && Recorte.Abierto != null) { Recorte.Abierto.Encima(); return; } if (j) { foreach (Fijada f in Fijada.Todas) f.Encima(); foreach (VentanaMod v in VentanaMod.Todas) v.Encima(); Cartel.Subir(); } }
    [DllImport("user32.dll")] static extern bool AddClipboardFormatListener(IntPtr h);
}
