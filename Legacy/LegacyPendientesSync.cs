using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LEGYAS.Legacy
{
    /// <summary>
    /// Sincroniza sugerencias desde suggestions.csv -> pendientes_legacy.csv.
    /// Usa VB6_Form como clave.
    /// </summary>
    public static class LegacyPendientesSync
    {
        public sealed class SyncResult
        {
            public int TotalPendientes;
            public int Updated;
            public int Skipped;
            public int MissingInSuggestions;
            public int SkippedByLowScore;
            public int SkippedByEmptyCandidate;
        }

        public static SyncResult ApplySuggestionsToPendientes(
            List<LegacyPendientesRow> pendientes,
            string suggestionsCsvPath,
            bool overwriteSuggestedForm,
            bool overwriteScore,
            int minScoreToApply,
            bool requireCandidateNotEmpty)
        {
            if (pendientes == null) throw new ArgumentNullException(nameof(pendientes));
            if (string.IsNullOrWhiteSpace(suggestionsCsvPath)) throw new ArgumentException("suggestionsCsvPath vacío.");
            if (!File.Exists(suggestionsCsvPath)) throw new FileNotFoundException("No existe suggestions.csv", suggestionsCsvPath);

            var allSug = LegacyCsvLoader.LoadSuggestions(suggestionsCsvPath);
            var best = LegacyCsvLoader.BestPerVb6Form(allSug);

            var map = best
                .Where(x => !string.IsNullOrWhiteSpace(x.Vb6Form))
                .ToDictionary(x => x.Vb6Form.Trim(), x => x, StringComparer.OrdinalIgnoreCase);

            int updated = 0, skipped = 0, missing = 0, low = 0, empty = 0;

            foreach (var p in pendientes)
            {
                if (p == null) continue;

                var key = (p.Vb6Form ?? "").Trim();
                if (key.Length == 0) continue;

                LegacySuggestionRow sug;
                if (!map.TryGetValue(key, out sug))
                {
                    missing++;
                    continue;
                }

                var candidate = (sug.CandidateCSharpForm ?? "").Trim();

                if (requireCandidateNotEmpty && candidate.Length == 0)
                {
                    empty++;
                    skipped++;
                    continue;
                }

                if (sug.Score < minScoreToApply)
                {
                    low++;
                    skipped++;
                    continue;
                }

                bool did = false;

                if (overwriteSuggestedForm || string.IsNullOrWhiteSpace(p.SuggestedForm))
                {
                    if (candidate.Length > 0)
                    {
                        p.SuggestedForm = candidate;
                        did = true;
                    }
                }

                if (overwriteScore || p.Score <= 0)
                {
                    p.Score = sug.Score;
                    did = true;
                }

                if (did) updated++;
                else skipped++;
            }

            return new SyncResult
            {
                TotalPendientes = pendientes.Count,
                Updated = updated,
                Skipped = skipped,
                MissingInSuggestions = missing,
                SkippedByLowScore = low,
                SkippedByEmptyCandidate = empty
            };
        }
    }
}
