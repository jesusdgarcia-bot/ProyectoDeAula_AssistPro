using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WindowsForms_Presentacion
{
    public sealed class AccesoButton : Button
    {
        public bool Principal { get; set; }
        public bool Plano { get; set; }
        public string Icono { get; set; }
        public AccesoButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            ForeColor = TemaAplicacion.Actual.Texto;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var paleta = TemaAplicacion.Actual;
            e.Graphics.Clear(Parent?.BackColor ?? paleta.Fondo);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(1, 1, Width - 3, Height - 3);
            if (rect.Width <= 0 || rect.Height <= 0) return;
            using (var path = DibujoAcceso.Redondeado(rect, 8 * DeviceDpi / 96f))
            {
                bool hover = Enabled && ClientRectangle.Contains(PointToClient(MousePosition));
                Color fill = !Enabled ? paleta.Entrada : Principal ? paleta.PrimarioFin : BackColor;
                if (hover) fill = ControlPaint.Light(fill, .12f);
                if (Plano || !Enabled)
                {
                    using (var brush = new SolidBrush(fill))
                        e.Graphics.FillPath(brush, path);
                }
                else
                {
                    using (var brush = new LinearGradientBrush(rect, Principal ? paleta.PrimarioInicio : ControlPaint.Light(fill, .08f), fill, 90f))
                        e.Graphics.FillPath(brush, path);
                }
                using (var pen = new Pen(Focused ? paleta.BordeFoco : Principal && Enabled ? fill : paleta.Borde, Focused ? 2 : 1))
                    e.Graphics.DrawPath(pen, path);
            }
            var texto = Rectangle.Inflate(ClientRectangle, -12, -4);
            if (!string.IsNullOrEmpty(Icono))
            {
                if (!Plano)
                {
                    using (var circulo = new SolidBrush(paleta.FondoIcono))
                        e.Graphics.FillEllipse(circulo, 9, Height / 2 - 16, 32, 32);
                }
                DibujoAcceso.Icono(e.Graphics, Icono, new Rectangle(14, Height / 2 - 11, 22, 22));
                texto.X = 46;
                texto.Width = Math.Max(1, Width - 54);
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, texto,
                Enabled ? (Principal ? paleta.TextoPrimario : ForeColor) : paleta.TextoSecundario,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    }
}


namespace WindowsForms_Presentacion
{
    public static class DibujoAcceso
    {
        public static GraphicsPath Redondeado(RectangleF r, float radio)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radio * 2, Math.Min(r.Width, r.Height));
            path.AddArc(r.Left, r.Top, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void Icono(Graphics g, string nombre, Rectangle r)
        {
            var state = g.Save();
            g.TranslateTransform(r.X, r.Y);
            g.ScaleTransform(r.Width / 32f, r.Height / 32f);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = new Pen(TemaAplicacion.Actual.Icono, 2))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                switch (nombre)
                {
                    case "buscar":
                        g.DrawEllipse(p, 4, 4, 16, 16);
                        g.DrawLine(p, 18, 18, 28, 28);
                        break;
                    case "usuario":
                        g.DrawEllipse(p, 11, 2, 10, 10);
                        g.DrawArc(p, 4, 18, 24, 22, 180, 180);
                        g.DrawLine(p, 4, 29, 28, 29);
                        break;
                    case "candado":
                        g.DrawArc(p, 9, 2, 14, 20, 180, 180);
                        g.DrawRectangle(p, 5, 13, 22, 17);
                        g.DrawLine(p, 16, 19, 16, 24);
                        break;
                    case "huella":
                        for (int i = 0; i < 4; i++)
                        {
                            int inset = 3 + i * 3;
                            g.DrawArc(p, inset, inset, 32 - 2 * inset, 34 - 2 * inset, 160, 270);
                        }
                        g.DrawBezier(p, 15, 16, 17, 25, 12, 26, 10, 31);
                        g.DrawBezier(p, 21, 17, 24, 26, 20, 29, 18, 31);
                        break;
                    case "rostro":
                        g.DrawLines(p, new Point[] { new Point(2, 10), new Point(2, 2), new Point(10, 2) });
                        g.DrawLines(p, new Point[] { new Point(22, 2), new Point(30, 2), new Point(30, 10) });
                        g.DrawLines(p, new Point[] { new Point(2, 22), new Point(2, 30), new Point(10, 30) });
                        g.DrawLines(p, new Point[] { new Point(22, 30), new Point(30, 30), new Point(30, 22) });
                        g.DrawLine(p, 10, 11, 10, 14);
                        g.DrawLine(p, 22, 11, 22, 14);
                        g.DrawArc(p, 10, 16, 12, 9, 0, 180);
                        break;
                }
            }
            g.Restore(state);
        }
    }

    public sealed class CampoAcceso : Panel
    {
        internal static Color Superficie => TemaAplicacion.Actual.Entrada;
        public string Icono { get; set; }

        public CampoAcceso() { DoubleBuffered = true; ResizeRedraw = true; }

        protected override void OnEnter(EventArgs e)
        {
            base.OnEnter(e);
            Invalidate();
        }

        protected override void OnLeave(EventArgs e)
        {
            base.OnLeave(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float grosor = (ContainsFocus ? 2.5F : 1F) * DeviceDpi / 96F;
            float margen = grosor / 2F + .5F;
            using (var path = DibujoAcceso.Redondeado(new RectangleF(margen, margen,
                Width - margen * 2F, Height - margen * 2F), 12))
            using (var relleno = new SolidBrush(Superficie))
            using (var pen = new Pen(ContainsFocus ? TemaAplicacion.Actual.BordeFoco : TemaAplicacion.Actual.LineaTabla, grosor))
            {
                e.Graphics.FillPath(relleno, path);
                e.Graphics.DrawPath(pen, path);
            }
            DibujoAcceso.Icono(e.Graphics, Icono, new Rectangle(11, (Height - 22) / 2, 22, 22));
        }
    }

    public sealed class OjoAcceso : CheckBox
    {
        internal OjoAcceso()
        {
            AutoSize = false;
            Appearance = Appearance.Button;
            FlatStyle = FlatStyle.Flat;
            CausesValidation = false;
            Cursor = Cursors.Hand;
            AccessibleName = "Mostrar contraseña";
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnCheckedChanged(EventArgs e)
        {
            AccessibleName = Checked ? "Ocultar contraseña" : "Mostrar contraseña";
            base.OnCheckedChanged(e);
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var paleta = TemaAplicacion.Actual;
            e.Graphics.Clear(paleta.Entrada);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float escala = DeviceDpi / 96F;
            float ancho = 20 * escala;
            float x = (Width - ancho) / 2;
            float y = Height / 2F;
            Color color = Enabled ? paleta.Icono : paleta.TextoSecundario;
            using (var linea = new Pen(color, 1.6F * escala))
            using (var ojo = new GraphicsPath())
            {
                linea.StartCap = LineCap.Round;
                linea.EndCap = LineCap.Round;
                ojo.AddBezier(x, y, x + ancho * .25F, y - ancho * .45F,
                    x + ancho * .75F, y - ancho * .45F, x + ancho, y);
                ojo.AddBezier(x + ancho, y, x + ancho * .75F, y + ancho * .45F,
                    x + ancho * .25F, y + ancho * .45F, x, y);
                e.Graphics.DrawPath(linea, ojo);
                e.Graphics.DrawEllipse(linea, x + ancho * .36F, y - ancho * .14F, ancho * .28F, ancho * .28F);
                if (!Checked)
                    e.Graphics.DrawLine(linea, x + escala, y - ancho * .42F, x + ancho - escala, y + ancho * .42F);
            }

            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -3, -3),
                    paleta.BordeFoco, paleta.Entrada);
        }
    }

    public sealed class MarcaAcceso : Control
    {
        public MarcaAcceso()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Color.Transparent;
            DoubleBuffered = true;
            ResizeRedraw = true;
            TabStop = false;
            Font = new Font("Segoe UI Semibold", 17F);
            AccessibleName = "AssistPRO";
            AccessibleRole = AccessibleRole.Graphic;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            float escala = DeviceDpi / 96F;
            int lado = Math.Min((int)(36 * escala), Math.Min(Width, Height));
            if (lado <= 0) return;

            var paleta = TemaAplicacion.Actual;
            DibujarEmblema(e.Graphics, new RectangleF(0, (Height - lado) / 2F, lado, lado), paleta);
            int inicioNombre = lado + (int)(9 * escala);
            if (inicioNombre < Width)
                DibujarNombre(e.Graphics, new Rectangle(inicioNombre, 0, Width - inicioNombre, Height), Font, paleta);
        }

        private static void DibujarEmblema(Graphics grafico, RectangleF limites, PaletaTema paleta)
        {
            const float unidad = 64F;
            var estado = grafico.Save();
            grafico.TranslateTransform(limites.X, limites.Y);
            grafico.ScaleTransform(limites.Width / unidad, limites.Height / unidad);
            grafico.SmoothingMode = SmoothingMode.AntiAlias;

            var fondoEmblema = new RectangleF(1, 1, 62, 62);
            using (var contorno = DibujoAcceso.Redondeado(fondoEmblema, 16))
            using (var fondo = new LinearGradientBrush(fondoEmblema, paleta.PrimarioInicio, paleta.PrimarioFin, 50F))
            using (var borde = new Pen(Color.FromArgb(85, paleta.TextoPrimario), 1.2F))
            {
                grafico.FillPath(fondo, contorno);
                grafico.DrawPath(borde, contorno);
            }

            using (var monograma = new Pen(paleta.TextoPrimario, 5.4F)
            {
                StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round
            })
            {
                grafico.DrawLines(monograma, new[] { new PointF(17, 47), new PointF(31, 17), new PointF(36, 28) });
                grafico.DrawLine(monograma, 42, 40.5F, 45, 47);
            }

            using (var verificacion = new Pen(Color.FromArgb(168, 250, 230), 5.4F)
            {
                StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round
            })
            {
                grafico.DrawLines(verificacion, new[] { new PointF(26.5F, 34), new PointF(32.5F, 40), new PointF(48, 24.5F) });
            }

            grafico.Restore(estado);
        }

        private static void DibujarNombre(Graphics grafico, Rectangle limites, Font fuente, PaletaTema paleta)
        {
            const TextFormatFlags formato = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix
                | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
            int anchoAssist = TextRenderer.MeasureText(grafico, "Assist", fuente,
                new Size(int.MaxValue, limites.Height), formato).Width;
            TextRenderer.DrawText(grafico, "Assist", fuente, limites, paleta.Texto, formato);
            if (anchoAssist < limites.Width)
            {
                limites.X += anchoAssist;
                limites.Width -= anchoAssist;
                TextRenderer.DrawText(grafico, "PRO", fuente, limites, paleta.AcentoMorado, formato);
            }
        }
    }

    public sealed class TarjetaAcceso : TableLayoutPanel
    {
        public TarjetaAcceso() { DoubleBuffered = true; ResizeRedraw = true; }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? TemaAplicacion.Actual.Fondo);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(1, 1, Width - 3, Height - 3);
            if (r.Width <= 0 || r.Height <= 0) return;
            using (var path = DibujoAcceso.Redondeado(r, 18))
            using (var fill = new SolidBrush(BackColor))
            using (var edge = new Pen(TemaAplicacion.Actual.LineaTabla, 1F))
            {
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(edge, path);
            }
        }
    }

    public sealed class FondoAcceso : Panel
    {
        public FondoAcceso() { DoubleBuffered = true; ResizeRedraw = true; BackColor = TemaAplicacion.Actual.Fondo; }
    }
}
