using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Logica;

namespace WindowsForms_Presentacion
{
    public sealed class GraficoDashboard : Panel
    {
        private ResumenDashboard resumen;
        private ReporteDashboard reporte;

        internal void Mostrar(ResumenDashboard resumen, ReporteDashboard reporte)
        {
            this.resumen = resumen;
            this.reporte = reporte;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs evento)
        {
            base.OnPaint(evento);
            var grafico = evento.Graphics;
            grafico.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            grafico.Clear(TemaAplicacion.Actual.Superficie);
            if (resumen == null)
            {
                using (var texto = new SolidBrush(TemaAplicacion.Actual.TextoSecundario))
                using (var fuente = new Font("Segoe UI", 9F))
                    grafico.DrawString("Selecciona un periodo y actualiza la vista para ver el análisis.",
                        fuente, texto, new PointF(8, Math.Max(8, Height / 2F - 10)));
                return;
            }

            if (reporte == ReporteDashboard.Diario) DibujarSerieDiaria(grafico, ClientRectangle);
            else DibujarBarras(grafico, ClientRectangle);
        }

        private void DibujarSerieDiaria(Graphics grafico, Rectangle limites)
        {
            var dias = resumen.MarcacionesPorDia.OrderBy(dia => dia.Dia).ToArray();
            if (dias.Length == 0)
            {
                DibujarSinDatos(grafico, limites);
                return;
            }

            int izquierda = 42, derecha = 12, arriba = 8, abajo = 28;
            var area = new Rectangle(izquierda, arriba, Math.Max(1, limites.Width - izquierda - derecha),
                Math.Max(1, limites.Height - arriba - abajo));
            int maximo = Math.Max(1, dias.Max(dia => Math.Max(dia.Entradas, dia.Salidas)));
            int escala = (int)Math.Ceiling(maximo / 4.0) * 4;
            var tema = TemaAplicacion.Actual;
            using (var rejilla = new Pen(tema.LineaTabla))
            using (var etiqueta = new SolidBrush(tema.TextoSecundario))
            using (var fuente = new Font("Segoe UI", 8F))
            using (var entradas = new Pen(tema.AcentoAzul, 2.5F))
            using (var salidas = new Pen(tema.AcentoVerde, 2.5F))
            using (var puntoEntrada = new SolidBrush(tema.AcentoAzul))
            using (var puntoSalida = new SolidBrush(tema.AcentoVerde))
            {
                for (int nivel = 0; nivel <= 4; nivel++)
                {
                    int y = area.Bottom - (int)(area.Height * nivel / 4F);
                    grafico.DrawLine(rejilla, area.Left, y, area.Right, y);
                    string valor = (escala * nivel / 4).ToString("N0");
                    var medida = grafico.MeasureString(valor, fuente);
                    grafico.DrawString(valor, fuente, etiqueta, area.Left - medida.Width - 7, y - medida.Height / 2);
                }

                var puntosEntrada = new PointF[dias.Length];
                var puntosSalida = new PointF[dias.Length];
                for (int indice = 0; indice < dias.Length; indice++)
                {
                    float x = dias.Length == 1 ? area.Left + area.Width / 2F
                        : area.Left + area.Width * indice / (dias.Length - 1F);
                    puntosEntrada[indice] = new PointF(x, area.Bottom - area.Height * dias[indice].Entradas / escala);
                    puntosSalida[indice] = new PointF(x, area.Bottom - area.Height * dias[indice].Salidas / escala);
                }
                if (dias.Length > 1)
                {
                    grafico.DrawLines(entradas, puntosEntrada);
                    grafico.DrawLines(salidas, puntosSalida);
                }
                for (int indice = 0; indice < dias.Length; indice++)
                {
                    grafico.FillEllipse(puntoEntrada, puntosEntrada[indice].X - 3.5F, puntosEntrada[indice].Y - 3.5F, 7, 7);
                    grafico.DrawEllipse(entradas, puntosEntrada[indice].X - 3.5F, puntosEntrada[indice].Y - 3.5F, 7, 7);
                    grafico.FillEllipse(puntoSalida, puntosSalida[indice].X - 3.5F, puntosSalida[indice].Y - 3.5F, 7, 7);
                    grafico.DrawEllipse(salidas, puntosSalida[indice].X - 3.5F, puntosSalida[indice].Y - 3.5F, 7, 7);
                }

                int paso = Math.Max(1, (int)Math.Ceiling(dias.Length / Math.Max(1, area.Width / 90F)));
                for (int indice = 0; indice < dias.Length; indice += paso)
                    grafico.DrawString(dias[indice].Dia.ToString("dd/MM"), fuente, etiqueta,
                        Math.Max(area.Left, puntosEntrada[indice].X - 20), area.Bottom + 5);

                float leyendaX = Math.Max(area.Left + 8, area.Right - 150);
                grafico.DrawLine(entradas, leyendaX, 5, leyendaX + 16, 5);
                grafico.DrawString("Entradas", fuente, etiqueta, leyendaX + 21, -2);
                grafico.DrawLine(salidas, leyendaX + 88, 5, leyendaX + 104, 5);
                grafico.DrawString("Salidas", fuente, etiqueta, leyendaX + 109, -2);
            }
        }

        private void DibujarBarras(Graphics grafico, Rectangle limites)
        {
            string[] categorias;
            int[] valores;
            Color color;
            if (reporte == ReporteDashboard.Unidad)
            {
                var departamentos = resumen.MarcacionesPorDepartamento
                    .OrderByDescending(item => item.TotalMarcaciones).Take(7).ToArray();
                categorias = departamentos.Select(item => string.IsNullOrWhiteSpace(item.Departamento)
                    ? item.Sede : item.Departamento).ToArray();
                valores = departamentos.Select(item => item.TotalMarcaciones).ToArray();
                color = TemaAplicacion.Actual.AcentoMorado;
            }
            else
            {
                var novedades = resumen.NovedadesPorEstado.OrderByDescending(item => item.Total).Take(7).ToArray();
                categorias = novedades.Select(item => item.Estado).ToArray();
                valores = novedades.Select(item => item.Total).ToArray();
                color = TemaAplicacion.Actual.AcentoNaranja;
            }

            if (valores.Length == 0)
            {
                DibujarSinDatos(grafico, limites);
                return;
            }

            int altoFila = Math.Min(26, Math.Max(18, (limites.Height - 8) / valores.Length));
            int xEtiqueta = 4;
            int anchoEtiqueta = Math.Min(180, Math.Max(88, limites.Width / 3));
            int xBarra = anchoEtiqueta + 12;
            int anchoBarra = Math.Max(24, limites.Width - xBarra - 46);
            int maximo = Math.Max(1, valores.Max());
            var tema = TemaAplicacion.Actual;
            using (var fuente = new Font("Segoe UI", 8.5F))
            using (var numero = new SolidBrush(tema.TextoSecundario))
            using (var barra = new SolidBrush(color))
            using (var fondoBarra = new SolidBrush(tema.EncabezadoTabla))
            {
                for (int indice = 0; indice < valores.Length; indice++)
                {
                    int y = 5 + indice * altoFila;
                    var rectEtiqueta = new Rectangle(xEtiqueta, y, anchoEtiqueta, altoFila);
                    TextRenderer.DrawText(grafico, categorias[indice] ?? "Sin clasificar", fuente, rectEtiqueta,
                        tema.TextoTabla, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    int anchoValor = (int)(anchoBarra * valores[indice] / (float)maximo);
                    int altoBarra = Math.Min(12, altoFila - 6);
                    int yBarra = y + (altoFila - altoBarra) / 2;
                    grafico.FillRectangle(fondoBarra, xBarra, yBarra, anchoBarra, altoBarra);
                    grafico.FillRectangle(barra, xBarra, yBarra, Math.Max(2, anchoValor), altoBarra);
                    grafico.DrawString(valores[indice].ToString("N0"), fuente, numero,
                        xBarra + anchoBarra + 8, y + (altoFila - fuente.Height) / 2F);
                }
            }
        }

        private static void DibujarSinDatos(Graphics grafico, Rectangle limites)
        {
            using (var texto = new SolidBrush(TemaAplicacion.Actual.TextoSecundario))
            using (var fuente = new Font("Segoe UI", 9F))
                grafico.DrawString("No hay datos para este análisis en el periodo seleccionado.",
                    fuente, texto, new PointF(8, Math.Max(8, limites.Height / 2F - 10)));
        }
    }
}
