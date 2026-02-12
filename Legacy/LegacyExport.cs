using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace LEGYAS.Legacy
{
    /// <summary>
    /// Exportadores para acelerar la migración (roadmap automático).
    /// Compatible con .NET Framework 4.8 / C# 7.3
    /// </summary>
    public static class LegacyExport
    {
        public sealed class LegacyPendingItem
        {
            public string Vb6Form { get; set; }
            public string Caption { get; set; }
            public string SuggestedForm { get; set; }
            public int Score { get; set; }
            public string Status { get; set; }
            public string Module { get; set; }

            public LegacyPendingItem()
            {
                Vb6Form = "";
                Caption = "";
                SuggestedForm = "";
                Status = "";
                Module = "";
            }
        }

        /// <summary>
        /// Exporta a CSV (UTF-8 sin BOM).
        /// Columnas: VB6_Form,Module,Caption,SuggestedForm,Score,Status
        /// </summary>
        public static void ExportPendingCsv(string filePath, IEnumerable<LegacyPendingItem> items)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("filePath vacío.");

            var list = (items ?? Enumerable.Empty<LegacyPendingItem>())
                .Where(x => x != null)
                .OrderByDescending(x => x.Score)
                .ThenBy(x => x.Module, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.Vb6Form, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("VB6_Form,Module,Caption,SuggestedForm,Score,Status");

            foreach (var it in list)
            {
                sb.AppendLine(string.Join(",", new[]
                {
                    Csv(it.Vb6Form),
                    Csv(it.Module),
                    Csv(it.Caption),
                    Csv(it.SuggestedForm),
                    it.Score.ToString(CultureInfo.InvariantCulture),
                    Csv(it.Status)
                }));
            }

            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(false));
        }

        /// <summary>
        /// Intenta deducir el módulo desde el Caption VB6.
        /// Soporta formatos tipo:
        ///  - "Recambios / Informes"
        ///  - "TALLER -> OPERARIOS -> ..."
        ///  - "Contabilidad / ..."
        /// </summary>
        public static string GetModuleFromCaption(string caption)
        {
            if (string.IsNullOrWhiteSpace(caption))
                return "";

            var c = caption.Trim();

            // Formato "AAA / BBB / CCC"
            if (c.IndexOf('/') >= 0)
            {
                var first = c.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries)
                             .Select(x => x.Trim())
                             .FirstOrDefault();
                return first ?? "";
            }

            // Formato "AAA -> BBB -> CCC"
            if (c.IndexOf("->", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var first = c.Split(new[] { "->" }, StringSplitOptions.RemoveEmptyEntries)
                             .Select(x => x.Trim())
                             .FirstOrDefault();
                return first ?? "";
            }

            return c;
        }

        private static string Csv(string s)
        {
            if (s == null) return "";
            var mustQuote = s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\n') >= 0 || s.IndexOf('\r') >= 0;
            if (!mustQuote) return s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }
    }
}
