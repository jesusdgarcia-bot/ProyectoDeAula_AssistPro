using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Logica
{
    public static class DiasDelTurno
    {
        internal const string Formato = "Usa días como Lun-Vie, Lun,Mié,Sáb o Todos.";
        private static readonly Regex Espacios = new Regex(@"\s+");
        private static readonly Regex SeparadoresRango = new Regex(@"\s+(?:A|AL)\s+|\s*[-–—]\s*");
        private static readonly Regex SeparadoresDias = new Regex(@"[,;/\s]+");

        internal static HashSet<DayOfWeek> Interpretar(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;

            string dias = Normalizar(texto);
            switch (dias)
            {
                case "*":
                case "TODOS":
                case "TODOS LOS DIAS":
                case "DIARIO":
                case "24/7":
                    return new HashSet<DayOfWeek>(Enum.GetValues(typeof(DayOfWeek)).Cast<DayOfWeek>());
                case "FIN DE SEMANA":
                case "FINES DE SEMANA":
                    return new HashSet<DayOfWeek> { DayOfWeek.Saturday, DayOfWeek.Sunday };
            }

            var resultado = new HashSet<DayOfWeek>();
            string[] partes = SeparadoresDias.Split(SeparadoresRango.Replace(dias, "-"));
            foreach (string parte in partes)
            {
                if (parte.Length == 0 || parte == "Y") continue;

                string[] extremos = parte.Split('-');
                if (extremos.Length > 2 || !BuscarDia(extremos[0], out var inicio) ||
                    !BuscarDia(extremos[extremos.Length - 1], out var fin)) return null;

                // Después del sábado (6) se vuelve al domingo (0).
                for (var dia = inicio; dia != fin; dia = (DayOfWeek)(((int)dia + 1) % 7))
                    resultado.Add(dia);
                resultado.Add(fin);
            }
            return resultado.Count > 0 ? resultado : null;
        }

        private static string Normalizar(string texto)
        {
            var sinTildes = new StringBuilder();
            foreach (char caracter in texto.Trim().ToUpperInvariant().Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(caracter) != UnicodeCategory.NonSpacingMark)
                    sinTildes.Append(caracter);
            }
            return Espacios.Replace(sinTildes.ToString(), " ");
        }

        private static bool BuscarDia(string texto, out DayOfWeek dia)
        {
            switch (texto.TrimEnd('.'))
            {
                case "L":
                case "LU":
                case "LUN":
                case "LUNES":
                    dia = DayOfWeek.Monday;
                    return true;
                case "M":
                case "MA":
                case "MAR":
                case "MARTES":
                    dia = DayOfWeek.Tuesday;
                    return true;
                case "X":
                case "MI":
                case "MIE":
                case "MIER":
                case "MIERCOLES":
                    dia = DayOfWeek.Wednesday;
                    return true;
                case "J":
                case "JU":
                case "JUE":
                case "JUEVES":
                    dia = DayOfWeek.Thursday;
                    return true;
                case "V":
                case "VI":
                case "VIE":
                case "VIERNES":
                    dia = DayOfWeek.Friday;
                    return true;
                case "S":
                case "SA":
                case "SAB":
                case "SABADO":
                    dia = DayOfWeek.Saturday;
                    return true;
                case "D":
                case "DO":
                case "DOM":
                case "DOMINGO":
                    dia = DayOfWeek.Sunday;
                    return true;
                default:
                    dia = default;
                    return false;
            }
        }
    }
}
