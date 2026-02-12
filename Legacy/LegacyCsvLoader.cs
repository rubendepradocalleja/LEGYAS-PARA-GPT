using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace LEGYAS.Legacy
{
    public sealed class LegacySuggestionRow
    {
        public string Vb6Form { get; set; }
        public string Vb6Caption { get; set; }
        public string CandidateCSharpForm { get; set; }
        public string CSharpText { get; set; }
        public int Score { get; set; }

        public LegacySuggestionRow()
        {
            Vb6Form = "";
            Vb6Caption = "";
            CandidateCSharpForm = "";
            CSharpText = "";
            Score = 0;
        }
    }

    public static class LegacyCsvLoader
    {
        /// <summary>
        /// Carga suggestions.csv generado por el comparador (V2).
        /// Cabecera esperada:
        /// VB6_Form,VB6_Caption,Candidate_CSharpForm,CSharp_Text,Score(0-100)
        ///
        /// IMPORTANTE:
        ///  - Muchos .frm VB6 guardan textos en Windows-1252.
        ///  - Si el CSV viene con acentos raros ( ), esta lectura lo arregla.
        /// </summary>
        public static List<LegacySuggestionRow> LoadSuggestions(string csvPath)
        {
            if (string.IsNullOrWhiteSpace(csvPath))
                throw new ArgumentException("csvPath vacío.");

            if (!File.Exists(csvPath))
                throw new FileNotFoundException("No se encuentra suggestions.csv", csvPath);

            var rows = new List<LegacySuggestionRow>();

            // Intento 1: UTF-8 (lo normal)
            try
            {
                rows = LoadWithEncoding(csvPath, Encoding.UTF8);
                // Si vemos muchos ' ' en captions, reintentamos 1252
                if (LooksLikeBadEncoding(rows))
                    rows = LoadWithEncoding(csvPath, Encoding.GetEncoding(1252));
                return rows;
            }
            catch
            {
                // Intento 2: Windows-1252 (muy típico VB6)
                return LoadWithEncoding(csvPath, Encoding.GetEncoding(1252));
            }
        }

        private static bool LooksLikeBadEncoding(List<LegacySuggestionRow> rows)
        {
            if (rows == null || rows.Count == 0) return false;

            int sample = Math.Min(50, rows.Count);
            int bad = 0;

            for (int i = 0; i < sample; i++)
            {
                var c = rows[i].Vb6Caption ?? "";
                if (c.IndexOf(' ') >= 0) bad++;
            }

            // Si más del 20% de la muestra contiene ' ', seguramente es encoding incorrecto
            return bad >= Math.Max(3, (int)(sample * 0.2));
        }

        private static List<LegacySuggestionRow> LoadWithEncoding(string csvPath, Encoding enc)
        {
            var rows = new List<LegacySuggestionRow>();

            using (var sr = new StreamReader(csvPath, enc, true))
            {
                var header = sr.ReadLine();
                if (header == null)
                    return rows;

                char sep = (header.IndexOf(';') >= 0 && header.IndexOf(',') < 0) ? ';' : ',';

                var headerCols = SplitCsvLine(header, sep);
                var cols = headerCols
                    .Select((c, i) => new { c = (c ?? "").Trim(), i })
                    .ToDictionary(x => x.c, x => x.i, StringComparer.OrdinalIgnoreCase);

                int Col(string name)
                {
                    int i;
                    return cols.TryGetValue(name, out i) ? i : -1;
                }

                int iVb6Form = Col("VB6_Form");
                int iVb6Caption = Col("VB6_Caption");
                int iCandidate = Col("Candidate_CSharpForm");
                int iCSharpText = Col("CSharp_Text");
                int iScore = Col("Score(0-100)");

                if (iVb6Form < 0 || iCandidate < 0 || iScore < 0)
                    throw new InvalidDataException("Cabecera de suggestions.csv no coincide con lo esperado.");

                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    var parts = SplitCsvLine(line, sep);

                    string Get(int idx)
                    {
                        return (idx >= 0 && idx < parts.Count) ? (parts[idx] ?? "") : "";
                    }

                    int score = 0;
                    int.TryParse(Get(iScore), NumberStyles.Integer, CultureInfo.InvariantCulture, out score);

                    rows.Add(new LegacySuggestionRow
                    {
                        Vb6Form = Get(iVb6Form).Trim(),
                        Vb6Caption = Get(iVb6Caption).Trim(),
                        CandidateCSharpForm = Get(iCandidate).Trim(),
                        CSharpText = Get(iCSharpText).Trim(),
                        Score = score
                    });
                }
            }

            return rows;
        }

        public static List<LegacySuggestionRow> BestPerVb6Form(IEnumerable<LegacySuggestionRow> all)
        {
            return all
                .Where(r => r != null && !string.IsNullOrWhiteSpace(r.Vb6Form))
                .GroupBy(r => r.Vb6Form, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.OrderByDescending(x => x.Score).First())
                .OrderByDescending(x => x.Score)
                .ThenBy(x => x.Vb6Form, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static List<string> SplitCsvLine(string line, char sep)
        {
            var result = new List<string>();
            var cur = "";
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];

                if (ch == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        cur += '"';
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                    continue;
                }

                if (!inQuotes && ch == sep)
                {
                    result.Add(cur);
                    cur = "";
                    continue;
                }

                cur += ch;
            }

            result.Add(cur);
            return result;
        }
    }
}
