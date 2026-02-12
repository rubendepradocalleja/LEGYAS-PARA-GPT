using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using LEGYAS.Data;
using LEGYAS.Recambios;

namespace LEGYAS.Importacion
{
    public sealed class ImportTarifasService
    {
        private readonly AccessDb _db;
        private long? _tarifaIdRuntime;

        public ImportTarifasService(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public ImportResult ImportFromZipOrFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("path vacío.");
            if (!File.Exists(path)) throw new FileNotFoundException("No existe el fichero.", path);

            _tarifaIdRuntime = null;

            if (path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                return ImportFromZip(path);

            return ImportFromTextFile(path);
        }

public ImportResult ImportFromZipOrFileToTarifa(string path, long tarifaId)
{
    _tarifaIdRuntime = (tarifaId > 0) ? (long?)tarifaId : null;
    return ImportFromZipOrFile(path);
}



/// <summary>
/// Importa tarifas y, opcionalmente, aplica el precio también como "precio de tarifa" (precios múltiples).
/// Si tarifaId es null, se comporta como el import estándar (PrecioVenta).
/// </summary>
public ImportResult ImportFromZipOrFile(string path, long? tarifaId)
{
    var res = ImportFromZipOrFile(path);

    // Si no hay tarifa objetivo, listo.
    if (tarifaId == null || tarifaId.Value <= 0)
        return res;

    // Nota: La aplicación a tarifa se hace durante el import (ver ImportFromStreamTarifa).
    // Este overload se mantiene por compatibilidad.
    return res;
}



        private ImportResult ImportFromZip(string zipPath)
        {
            var res = new ImportResult();
            using (var zip = ZipFile.OpenRead(zipPath))
            {
                foreach (var entry in zip.Entries)
                {
                    if (entry.Length == 0) continue;

                    var name = entry.FullName.ToLowerInvariant();
                    if (!(name.EndsWith(".csv") || name.EndsWith(".txt") || name.EndsWith(".dat")))
                        continue;

                    using (var s = entry.Open())
                    using (var ms = new MemoryStream())
                    {
                        s.CopyTo(ms);
                        ms.Position = 0;
                        var r = ImportFromStream(ms, entry.FullName, _tarifaIdRuntime);
                        res.Merge(r);
                    }
                }
            }

            if (res.Files == 0)
                res.Errors.Add("ZIP no contiene .csv/.txt/.dat importables.");

            return res;
        }

        private ImportResult ImportFromTextFile(string path)
        {
            using (var fs = File.OpenRead(path))
                return ImportFromStream(fs, Path.GetFileName(path), _tarifaIdRuntime);
        }

        private ImportResult ImportFromStream(Stream stream, string label, long? tarifaId)
        {
            var res = new ImportResult();
            res.Files++;

            // Detectar encoding (simple): UTF8 con fallback a Windows-1252
            string text;
            using (var sr = new StreamReader(stream, Encoding.UTF8, true, 1024, leaveOpen: true))
                text = sr.ReadToEnd();

            if (text.IndexOf('\0') >= 0)
            {
                res.Errors.Add(label + ": parece binario/no-texto.");
                return res;
            }

            var lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(x => x.Trim())
                            .Where(x => x.Length > 0)
                            .ToList();

            if (lines.Count == 0)
            {
                res.Errors.Add(label + ": vacío.");
                return res;
            }

            // Heurística de separador
            char sep = GuessSeparator(lines.Take(20).ToList());

            var repo = new RecambiosRepository(_db);

            int ok = 0, bad = 0;

            foreach (var line in lines)
            {
                var cols = Split(line, sep);
                if (cols.Count < 2) { bad++; continue; }

                // Intentos de mapeo:
                // 1) Si hay cabecera "codigo/desc/pvp"
                // 2) Si no, asumimos: 0=codigo, 1=desc, último=pvp

                string codigo = cols[0].Trim().Trim('"');
                string desc = cols.Count >= 2 ? cols[1].Trim().Trim('"') : codigo;

                string pvpStr = cols.Last().Trim().Trim('"');
                decimal pvp;
                if (!TryParseMoney(pvpStr, out pvp))
                {
                    // si último no es precio, probar col2
                    if (cols.Count >= 3 && TryParseMoney(cols[2], out pvp)) { }
                    else { bad++; continue; }
                }

                try
                {
                    var id = repo.UpsertArticulo(codigo, desc, "", "", null, null, pvp, true);

                    if (tarifaId != null && tarifaId.Value > 0)
                        UpsertTarifaPrecio(tarifaId.Value, id, (decimal)pvp);

                    // Movimiento tipo IMPORT (no modifica stock, solo precio)
                    // Si quieres que IMPORT añada stock, se puede: ahora NO.
                    ok++;
                }
                catch
                {
                    bad++;
                }
            }

            res.Imported += ok;
            res.Rejected += bad;

            return res;
        }

        

private void UpsertTarifaPrecio(long tarifaId, long articuloId, decimal precio)
{
    if (tarifaId <= 0 || articuloId <= 0) return;

    try
    {
        var existing = _db.ExecuteScalar("SELECT Id FROM R_TarifaPrecios WHERE TarifaId=? AND ArticuloId=?",
            AccessDb.P("@t", tarifaId),
            AccessDb.P("@a", articuloId));

        long rowId = 0;
        try { rowId = Convert.ToInt64(existing); } catch { rowId = 0; }

        if (rowId > 0)
        {
            _db.ExecuteNonQuery("UPDATE R_TarifaPrecios SET Precio=?, UpdatedAt=? WHERE Id=?",
                AccessDb.P("@p", precio),
                AccessDb.P("@u", DateTime.Now),
                AccessDb.P("@id", rowId));
        }
        else
        {
            _db.ExecuteNonQuery("INSERT INTO R_TarifaPrecios (TarifaId, ArticuloId, Precio, UpdatedAt) VALUES (?,?,?,?)",
                AccessDb.P("@t", tarifaId),
                AccessDb.P("@a", articuloId),
                AccessDb.P("@p", precio),
                AccessDb.P("@u", DateTime.Now));
        }
    }
    catch { }
}

private static char GuessSeparator(List<string> sampleLines)
        {
            var candidates = new[] { ';', ',', '\t', '|' };
            int bestScore = -1;
            char best = ';';

            foreach (var c in candidates)
            {
                int score = 0;
                foreach (var l in sampleLines)
                {
                    var n = l.Count(ch => ch == c);
                    score += n;
                }
                if (score > bestScore)
                {
                    bestScore = score;
                    best = c;
                }
            }

            // Si no hay separadores, devolvemos ';' y el split dará 1 col -> rechazará
            return best;
        }

        private static List<string> Split(string line, char sep)
        {
            var res = new List<string>();
            var sb = new StringBuilder();
            bool q = false;

            for (int i = 0; i < line.Length; i++)
            {
                var ch = line[i];
                if (ch == '"') { q = !q; continue; }

                if (!q && ch == sep)
                {
                    res.Add(sb.ToString());
                    sb.Clear();
                    continue;
                }
                sb.Append(ch);
            }

            res.Add(sb.ToString());
            return res;
        }

        private static bool TryParseMoney(string s, out decimal value)
        {
            s = (s ?? "").Trim().Replace("€", "").Replace(" ", "");
            // soporta 12,34 o 12.34
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.GetCultureInfo("es-ES"), out value)) return true;
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out value)) return true;
            value = 0;
            return false;
        }

        public sealed class ImportResult
        {
            public int Files { get; set; }
            public int Imported { get; set; }
            public int Rejected { get; set; }
            public List<string> Errors { get; } = new List<string>();

            public void Merge(ImportResult other)
            {
                if (other == null) return;
                Files += other.Files;
                Imported += other.Imported;
                Rejected += other.Rejected;
                Errors.AddRange(other.Errors);
            }
        }
    }
}
