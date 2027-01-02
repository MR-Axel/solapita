// Mover las partes de Solapita con el mouse mientras Configuración está abierta, y las reglas de quién va en cada borde
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

partial class Solapita {
    // el panel va a la izquierda o a la derecha. Dos partes nunca comparten borde: si se elige uno ocupado, cambian de lugar
    bool izq; bool Izq { get { return izq && !Tienda.Es; } } int LadoPanel { get { return Izq ? 0 : 2; } }
    void LeerLado() { try { string f = Path.Combine(datos, "lado.txt"); izq = File.Exists(f) && File.ReadAllText(f).Trim() == "izquierda"; } catch (IOException x) { Registrar(x); } if (Reemplaza && !general["compacta"] && borde == LadoPanel) { izq = borde == 2; GuardarLado(); } Pestana.Izq = Izq; sitioDe = ""; }
    void GuardarLado() { Escribir("lado.txt", Encoding.UTF8.GetBytes(izq ? "izquierda" : "derecha")); }
    void PonerLado(string v) {
        if (v == "hora") { if (!Compacta && inf != null) CambiarGeneral("compacta"); return; } bool antes = izq; izq = v == "izquierda"; GuardarLado(); Pestana.Izq = Izq; if (tira != null) { tira.Dispose(); tira = null; }
        if (inf != null && borde == LadoPanel) { borde = borde == 0 ? 2 : 0; Escribir("posicion.txt", Encoding.UTF8.GetBytes(Bordes[borde])); PonerInferior(); } if (general["compacta"]) CambiarGeneral("compacta"); sitioDe = ""; Ubicar(); if (inf != null) { DatosInferior(); inf.CambioForma(); } AvisarGeneral(); if (antes != izq && solapas != null) solapas.Repintar();
    }
    void CambiarGeneral(string k) { Mensaje(new Dictionary<string, object> { { "op", "gen" }, { "k", k } }); }
    // con Configuración abierta se ven las manijas; en el modo edición, además, los íconos se arrastran
    bool editando; bool Acomodando { get { return editando && Visible && !yendose && inf != null; } } bool Editando { get { return (configurando || editando) && Visible && !yendose && inf != null; } }
    void Editar(bool si) { if (inf == null) si = false; if (si && GetForegroundWindow() != Handle) Traer(true); editando = si; Mandar(new { op = "editar", v = si }); if (!si && Visible && Oculta && !porBorde) Acomodar(); DatosInferior2(); } void DatosInferior2() { if (inf == null) return; DatosInferior(); foreach (Inferior b in Barras) b.Repintar(); Enseguida(); }

    // ---- arrastrar
    System.Windows.Forms.Timer muda; Destino destino; public static bool? BotonDePrueba;
    static bool Apretado { get { return BotonDePrueba ?? (GetAsyncKeyState(1) & 0x8000) != 0; } }
    // que: 0 panel, 7 barra de programas, 6 barra superior (esa no se mueve: solo abre sus ajustes)
    void Mudar(int que) {
        if (muda != null) return; if (que == 6) { Mandar(new { op = "config", n = 6 }); return; } Point ini = Programa.MouseDePrueba ?? Cursor.Position; bool movio = false; int va = -1; muda = new System.Windows.Forms.Timer { Interval = 15 };
        Action fin = delegate { muda.Dispose(); muda = null; if (destino != null) { destino.Close(); destino = null; } };
        muda.Tick += delegate {
            Point p = Programa.MouseDePrueba ?? Cursor.Position; if ((GetAsyncKeyState(0x1B) & 0x8000) != 0) { fin(); return; }
            if (Apretado) { if (!movio && Math.Abs(p.X - ini.X) + Math.Abs(p.Y - ini.Y) < 10) return; movio = true; int b = MasCerca(p, que); if (b == va) return; va = b; if (destino == null) destino = new Destino(); destino.Poner(Hueco(que, b), Idi.T(b == 0 ? "Izquierda" : b == 1 ? "Arriba" : b == 2 ? "Derecha" : "Abajo") + (Ocupa(que, b) ? "  ·  " + Idi.T("cambian de lugar") : "")); return; }
            fin(); if (!movio) { if (que != 0) Mandar(new { op = "config", n = que }); } else if (va >= 0) { if (que == 0) PonerLado(Bordes[va]); else PonerBorde(Bordes[va]); }
        }; muda.Start();
    }
    bool Ocupa(int que, int b) { return que == 0 ? inf != null && !SinInf && BordeDe == b : !Compacta && b == LadoPanel; }
    int MasCerca(Point p, int que) {
        Rectangle s = Screen.PrimaryScreen.Bounds; double x = (p.X - s.X) / (double)s.Width, y = (p.Y - s.Y) / (double)s.Height; if (que == 0) return x < .5 ? 0 : 2; double[] d = { x, tope != null ? 9 : y, 1 - x, 1 - y }; int m = 3; for (int i = 0; i < 4; i++) if (d[i] < d[m]) m = i; return m;
    }
    Rectangle Hueco(int que, int b) {
        Rectangle s = Screen.PrimaryScreen.Bounds; float e = Escala(); int m = (int)(8 * e), t = tope != null ? tope.Total : 0; if (que == 0) { int n = (int)(332 * anchoBarra / 100.0 * e); return new Rectangle(b == 0 ? s.X + m : s.Right - n - m, s.Y + t + m, n, s.Height - t - 2 * m); }
        int l = Math.Max(inf.Lugar.Width, inf.Lugar.Height), g = (int)((b % 2 == 0 ? 56 : 48) * e); l = Math.Min(l, (b % 2 == 0 ? s.Height - t : s.Width) - 2 * m);
        return b % 2 == 0 ? new Rectangle(b == 0 ? s.X + m : s.Right - g - m, s.Y + t + (s.Height - t - l) / 2, g, l) : new Rectangle(s.X + (s.Width - l) / 2, b == 1 ? s.Y + m : s.Bottom - g - m, l, g);
    }
}

// dónde quedaría al soltar
class Destino : Form {
    readonly float e; public Destino() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Text = "Solapita, destino"; using (Graphics g = CreateGraphics()) e = g.DpiX / 96f; }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x080800A8; return c; } } // sin foco y el mouse la atraviesa
    // un cartelito al lado del mouse: qué se lleva y dónde cae
    public void Cartelito(Point p, string dice, bool bien) {
        if (!Visible) Show(); bool os = Solapita.Oscuro(); Color viva = os ? Color.FromArgb(102, 194, 187) : Color.FromArgb(15, 116, 109); using (Font f = new Font("Segoe UI Semibold", 13 * e, FontStyle.Regular, GraphicsUnit.Pixel)) {
            Size t = TextRenderer.MeasureText(dice, f); int w = t.Width + (int)(22 * e), h = (int)(32 * e); using (Bitmap b = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) { using (Graphics g = Graphics.FromImage(b)) using (GraphicsPath c = Inferior.Redondo(new RectangleF(1, 1, w - 2, h - 2), 10 * e)) using (SolidBrush q = new SolidBrush(bien ? viva : os ? Color.FromArgb(54, 66, 74) : Color.FromArgb(200, 210, 216))) using (SolidBrush k = new SolidBrush(bien ? os ? Color.FromArgb(20, 28, 32) : Color.White : os ? Color.FromArgb(233, 237, 239) : Color.FromArgb(26, 34, 40))) using (StringFormat m = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) { g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; g.FillPath(q, c); g.DrawString(dice, f, k, new RectangleF(0, 0, w, h), m); }
                Rectangle s = Screen.PrimaryScreen.Bounds; Pestana.Subir(Handle, b, new Point(Math.Max(s.X, Math.Min(p.X + (int)(14 * e), s.Right - w)) + Programa.Corrida, Math.Max(s.Y, Math.Min(p.Y + (int)(18 * e), s.Bottom - h - (int)(60 * e)))), 255); }
        }
    }
    public void Poner(Rectangle r, string dice) {
        if (!Visible) Show(); bool os = Solapita.Oscuro(); Color viva = os ? Color.FromArgb(102, 194, 187) : Color.FromArgb(15, 116, 109);
        using (Bitmap b = new Bitmap(r.Width, r.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) {
            using (Graphics g = Graphics.FromImage(b)) using (GraphicsPath p = Inferior.Redondo(new RectangleF(1.5f, 1.5f, r.Width - 3, r.Height - 3), 13 * e)) using (SolidBrush q = new SolidBrush(Color.FromArgb(90, viva))) using (Pen l = new Pen(viva, 2 * e)) {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; g.FillPath(q, p); g.DrawPath(l, p); using (Font f = new Font("Segoe UI Semibold", 15 * e, FontStyle.Regular, GraphicsUnit.Pixel)) using (StringFormat c = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) {
                    if (r.Width < 120 * e) { g.TranslateTransform(r.Width / 2f, r.Height / 2f); g.RotateTransform(-90); g.DrawString(dice, f, Brushes.White, new RectangleF(-r.Height / 2f, -r.Width / 2f, r.Height, r.Width), c); } else g.DrawString(dice, f, Brushes.White, new RectangleF(0, 0, r.Width, r.Height), c);
                }
            }
            Pestana.Subir(Handle, b, new Point(r.X + Programa.Corrida, r.Y), 255);
        }
    }
}
