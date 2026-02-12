using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LEGYAS.Legacy
{
    public static class LegacyMatcherUtil
    {
        public static IEnumerable<string> TokenizeIdentifier(string identifier)
        {
            identifier = (identifier ?? "").Trim();
            if (identifier.Length == 0) yield break;

            // normalizamos: quitamos sufijos típicos
            identifier = StripCommonAffixes(identifier);

            // Convertimos camelCase/PascalCase a tokens
            var sb = new StringBuilder();
            for (int i = 0; i < identifier.Length; i++)
            {
                char c = identifier[i];

                if (char.IsLetterOrDigit(c))
                {
                    // si hay cambio de lower->upper, insertamos separador
                    if (i > 0 && char.IsUpper(c) && char.IsLower(identifier[i - 1]))
                        sb.Append(' ');

                    sb.Append(c);
                }
                else
                {
                    sb.Append(' ');
                }
            }

            var parts = sb.ToString()
                .ToLowerInvariant()
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var p in parts)
            {
                var t = p.Trim();
                if (t.Length <= 1) continue;
                if (IsStopWord(t)) continue;
                yield return t;
            }
        }

        public static IEnumerable<string> TokenizeCaption(string caption)
        {
            caption = (caption ?? "").Trim().ToLowerInvariant();
            if (caption.Length == 0) yield break;

            var sb = new StringBuilder();
            foreach (char c in caption)
            {
                sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
            }

            var parts = sb.ToString()
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var p in parts)
            {
                var t = p.Trim();
                if (t.Length <= 1) continue;
                if (IsStopWord(t)) continue;
                yield return t;
            }
        }

        public static int SimilarityScore(string vb6FormName, string vb6Caption, string csharpFormName)
        {
            var a = new HashSet<string>(TokenizeIdentifier(vb6FormName), StringComparer.OrdinalIgnoreCase);
            foreach (var t in TokenizeCaption(vb6Caption)) a.Add(t);

            var b = new HashSet<string>(TokenizeIdentifier(csharpFormName), StringComparer.OrdinalIgnoreCase);

            if (a.Count == 0 || b.Count == 0) return 0;

            // Jaccard
            int inter = a.Intersect(b, StringComparer.OrdinalIgnoreCase).Count();
            int uni = a.Union(b, StringComparer.OrdinalIgnoreCase).Count();

            double j = (uni == 0) ? 0.0 : (double)inter / (double)uni;

            // Bonus si el nombre "contiene" el núcleo
            double bonus = 0.0;
            var na = NormalizeKey(vb6FormName);
            var nb = NormalizeKey(csharpFormName);
            if (!string.IsNullOrEmpty(na) && !string.IsNullOrEmpty(nb))
            {
                if (nb.Contains(na) || na.Contains(nb)) bonus += 0.15;
                if (LevenshteinRatio(na, nb) >= 0.80) bonus += 0.15;
            }

            var score = (j + bonus);
            if (score > 1.0) score = 1.0;

            return (int)Math.Round(score * 100.0, MidpointRounding.AwayFromZero);
        }

        public static string NormalizeKey(string s)
        {
            s = (s ?? "").Trim().ToLowerInvariant();
            if (s.Length == 0) return "";

            s = StripCommonAffixes(s);

            var sb = new StringBuilder();
            foreach (var c in s)
            {
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            }
            return sb.ToString();
        }

        private static string StripCommonAffixes(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";

            s = s.Trim();

            // prefijos VB6 típicos
            s = StripPrefix(s, "frm");
            s = StripPrefix(s, "form");
            s = StripPrefix(s, "f");

            // sufijos C# típicos
            s = StripSuffix(s, "form");
            s = StripSuffix(s, "frm");

            return s;
        }

        private static string StripPrefix(string s, string prefix)
        {
            if (s.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && s.Length > prefix.Length + 1)
                return s.Substring(prefix.Length);
            return s;
        }

        private static string StripSuffix(string s, string suffix)
        {
            if (s.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) && s.Length > suffix.Length + 1)
                return s.Substring(0, s.Length - suffix.Length);
            return s;
        }

        private static bool IsStopWord(string t)
        {
            // stopwords básicas en ES (para captions) y genéricas
            switch (t)
            {
                case "de":
                case "del":
                case "la":
                case "el":
                case "los":
                case "las":
                case "y":
                case "en":
                case "por":
                case "para":
                case "con":
                case "a":
                case "al":
                case "the":
                case "and":
                case "of":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Ratio 0..1 basado en Levenshtein. Implementación ligera (sin libs).
        /// </summary>
        public static double LevenshteinRatio(string a, string b)
        {
            a = a ?? "";
            b = b ?? "";
            if (a.Length == 0 && b.Length == 0) return 1.0;
            if (a.Length == 0 || b.Length == 0) return 0.0;

            int dist = LevenshteinDistance(a, b);
            int max = Math.Max(a.Length, b.Length);
            if (max == 0) return 1.0;

            return 1.0 - ((double)dist / (double)max);
        }

        private static int LevenshteinDistance(string s, string t)
        {
            int n = s.Length;
            int m = t.Length;
            var d = new int[n + 1, m + 1];

            for (int i = 0; i <= n; i++) d[i, 0] = i;
            for (int j = 0; j <= m; j++) d[0, j] = j;

            for (int i = 1; i <= n; i++)
            {
                for (int j = 1; j <= m; j++)
                {
                    int cost = (s[i - 1] == t[j - 1]) ? 0 : 1;

                    int del = d[i - 1, j] + 1;
                    int ins = d[i, j - 1] + 1;
                    int sub = d[i - 1, j - 1] + cost;

                    int v = del < ins ? del : ins;
                    if (sub < v) v = sub;
                    d[i, j] = v;
                }
            }

            return d[n, m];
        }
    }
}
