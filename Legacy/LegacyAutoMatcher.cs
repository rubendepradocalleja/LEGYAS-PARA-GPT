using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace LEGYAS.Legacy
{
    /// <summary>
    /// Rellena automáticamente suggestions.csv proponiendo Candidate_CSharpForm y Score
    /// basándose en coincidencias por nombre/caption contra Forms existentes en LEGYAS.
    /// </summary>
    public static class LegacyAutoMatcher
    {
        public sealed class MatchResult
        {
            public int TotalRows;
            public int UpdatedRows;
            public int SkippedRows;
            public string OutputCsvPath;
        }

        /// <summary>
        /// Autocompleta suggestions.csv (en el directorio del EXE por defecto).
        /// Solo rellena filas que estén vacías o con score 0, salvo force=true.
        /// </summary>
        public static MatchResult AutoFillSuggestions(string baseDir, bool force = false, int minScoreToWrite = 60)
        {
            if (string.IsNullOrWhiteSpace(baseDir))
                baseDir = AppDomain.CurrentDomain.BaseDirectory;

            var csvPath = Path.Combine(baseDir, "suggestions.csv");
            if (!File.Exists(csvPath))
                throw new FileNotFoundException("No existe suggestions.csv en: " + csvPath);

            var forms = LegacyFormIndex.GetAllForms();

            var rows = LegacyCsvLoader.LoadSuggestions(csvPath);
            int updated = 0;
            int skipped = 0;

            foreach (var r in rows)
            {
                bool hasCandidate = !string.IsNullOrWhiteSpace(r.CandidateCSharpForm);
                bool hasScore = r.Score > 0;

                // Si ya está relleno y no forzamos, no tocamos
                if (!force && hasCandidate && hasScore)
                {
                    skipped++;
                    continue;
                }

                var best = FindBestMatch(forms, r.Vb6Form, r.Vb6Caption);

                // OJO: best es una tupla, nunca es null. Hay que comprobar best.form
                if (best.form != null && best.score >= minScoreToWrite)
                {
                    r.CandidateCSharpForm = best.form.FullName;
                    r.Score = best.score;

                    // Texto auxiliar opcional
                    if (string.IsNullOrWhiteSpace(r.CSharpText))
                        r.CSharpText = best.form.Name;

                    updated++;
                }
                else
                {
                    // Si no hay match, no pisamos candidate existente salvo force
                    if (force)
                    {
                        r.CandidateCSharpForm = "";
                        r.CSharpText = r.CSharpText ?? "";
                        r.Score = 0;
                        updated++;
                    }
                    else
                    {
                        skipped++;
                    }
                }
            }

            WriteSuggestions(csvPath, rows);

            return new MatchResult
            {
                TotalRows = rows.Count,
                UpdatedRows = updated,
                SkippedRows = skipped,
                OutputCsvPath = csvPath
            };
        }

        private static (LegacyFormIndex.FormInfo form, int score) FindBestMatch(List<LegacyFormIndex.FormInfo> forms, string vb6Form, string vb6Caption)
        {
            LegacyFormIndex.FormInfo best = null;
            int bestScore = 0;

            foreach (var f in forms)
            {
                int sc = LegacyMatcherUtil.SimilarityScore(vb6Form, vb6Caption, f.Name);
                if (sc > bestScore)
                {
                    bestScore = sc;
                    best = f;
                }
            }

            if (best == null)
                return (null, 0);

            return (best, bestScore);
        }

        private static void WriteSuggestions(string path, List<LegacySuggestionRow> rows)
        {
            // Cabecera EXACTA que espera LegacyCsvLoader
            var sb = new StringBuilder();
            sb.AppendLine("VB6_Form,VB6_Caption,Candidate_CSharpForm,CSharp_Text,Score(0-100)");

            foreach (var r in rows.OrderBy(x => x.Vb6Form ?? "", StringComparer.OrdinalIgnoreCase))
            {
                sb.Append(E(r.Vb6Form)).Append(",");
                sb.Append(E(r.Vb6Caption)).Append(",");
                sb.Append(E(r.CandidateCSharpForm)).Append(",");
                sb.Append(E(r.CSharpText)).Append(",");
                sb.Append((r.Score).ToString(CultureInfo.InvariantCulture)).AppendLine();
            }

            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        private static string E(string v)
        {
            v = v ?? "";
            bool mustQuote = v.IndexOf(',') >= 0 || v.IndexOf(';') >= 0 || v.IndexOf('"') >= 0 || v.IndexOf('\n') >= 0 || v.IndexOf('\r') >= 0;
            if (!mustQuote) return v;
            return "\"" + v.Replace("\"", "\"\"") + "\"";
        }
    }
}
