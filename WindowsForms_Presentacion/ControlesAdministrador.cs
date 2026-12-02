using System;
using System.Drawing;
using System.Windows.Forms;

namespace WindowsForms_Presentacion
{
    public static class ControlesAdministrador
    {
        internal static void ConfigurarTabla(DataGridView tabla)
        {
            tabla.Dock = DockStyle.Fill;
            tabla.BackgroundColor = TemaAplicacion.Actual.Superficie;
            tabla.BorderStyle = BorderStyle.None;
            tabla.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            tabla.GridColor = TemaAplicacion.Actual.LineaTabla;
            tabla.ReadOnly = true;
            tabla.AllowUserToAddRows = false;
            tabla.AllowUserToDeleteRows = false;
            tabla.AllowUserToResizeRows = false;
            tabla.RowHeadersVisible = false;
            tabla.MultiSelect = false;
            tabla.AllowUserToResizeColumns = true;
            tabla.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            tabla.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            tabla.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            tabla.EnableHeadersVisualStyles = false;
            tabla.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            tabla.ColumnHeadersDefaultCellStyle.BackColor = TemaAplicacion.Actual.EncabezadoTabla;
            tabla.ColumnHeadersDefaultCellStyle.ForeColor = TemaAplicacion.Actual.Texto;
            tabla.ColumnHeadersDefaultCellStyle.SelectionBackColor = TemaAplicacion.Actual.EncabezadoTabla;
            tabla.ColumnHeadersDefaultCellStyle.SelectionForeColor = TemaAplicacion.Actual.Texto;
            tabla.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 6, 10, 6);
            tabla.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            tabla.DefaultCellStyle.BackColor = TemaAplicacion.Actual.Superficie;
            tabla.DefaultCellStyle.ForeColor = TemaAplicacion.Actual.TextoTabla;
            tabla.DefaultCellStyle.Padding = new Padding(8, 0, 5, 0);
            tabla.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
            tabla.DefaultCellStyle.SelectionBackColor = TemaAplicacion.Actual.SeleccionTabla;
            tabla.DefaultCellStyle.SelectionForeColor = TemaAplicacion.Actual.TextoSeleccionTabla;
            tabla.AlternatingRowsDefaultCellStyle.BackColor = TemaAplicacion.Actual.AlternanciaTabla;
            tabla.RowTemplate.Height = 35;
        }

        internal static void AgregarFecha(FlowLayoutPanel filtros, string nombre, DateTimePicker selector, DateTime fecha)
        {
            var campo = new Panel { Size = new Size(128, 49), Margin = new Padding(0, 0, 8, 0) };
            var etiqueta = new Label { Text = nombre, AutoSize = true, ForeColor = TemaAplicacion.Actual.TextoSecundario, Font = new Font("Segoe UI", 9F) };
            TemaAplicacion.DefinirRol(etiqueta, RolTema.TextoSecundario);
            campo.Controls.Add(etiqueta);
            selector.AccessibleName = nombre;
            selector.Location = new Point(0, 20);
            selector.Width = 128;
            selector.Format = DateTimePickerFormat.Short;
            selector.MaxDate = new DateTime(9998, 12, 30);
            selector.Value = fecha;
            campo.Controls.Add(selector);
            filtros.Controls.Add(campo);
        }
    }
}
