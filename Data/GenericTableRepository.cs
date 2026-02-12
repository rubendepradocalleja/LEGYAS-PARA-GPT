// Archivo: Data/GenericTableRepository.cs

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Linq;

namespace LEGYAS.Data
{
    public sealed class GenericTableRepository
    {
        private readonly AccessDb _db;
        private readonly DbSchemaReader _schema;

        public GenericTableRepository(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _schema = new DbSchemaReader(_db);
        }

        public List<ColumnInfo> GetColumns(string tableOrView)
            => _schema.GetColumns(tableOrView);

        public string DetectKeyColumn(string tableOrView)
        {
            var cols = GetColumns(tableOrView).Select(c => c.Name).ToList();
            if (cols.Count == 0) return null;

            string pick(params string[] patterns)
            {
                foreach (var p in patterns)
                {
                    var hit = cols.FirstOrDefault(n => n.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (!string.IsNullOrWhiteSpace(hit)) return hit;
                }
                return null;
            }

            return pick("ID", "COD", "CODI", "CODIGO", "NORDEN", "ORDEN", "OT", "NUM", "REF", "CLAVE")
                   ?? cols[0];
        }

        public DataTable Top(string tableOrView, int top = 200, string orderBy = null, bool desc = true)
        {
            if (top < 1) top = 1;
            if (top > 5000) top = 5000;

            var sql = $"SELECT TOP {top} * FROM [{tableOrView}]";
            if (!string.IsNullOrWhiteSpace(orderBy))
                sql += $" ORDER BY [{orderBy}] {(desc ? "DESC" : "ASC")}";

            return _db.Query(sql);
        }

        public DataTable Search(string tableOrView, string query, int top = 200, string orderBy = null, bool desc = true)
        {
            query = (query ?? "").Trim();
            if (string.IsNullOrWhiteSpace(query))
                return Top(tableOrView, top, orderBy, desc);

            var textCols = GuessTextColumns(tableOrView).Take(8).ToList();
            if (textCols.Count == 0)
            {
                var key = DetectKeyColumn(tableOrView);
                var sql2 = $"SELECT TOP {top} * FROM [{tableOrView}] WHERE [{key}] LIKE ?"
                         + (string.IsNullOrWhiteSpace(orderBy) ? "" : $" ORDER BY [{orderBy}] {(desc ? "DESC" : "ASC")}");
                return _db.Query(sql2, new OleDbParameter("@p1", "%" + query + "%"));
            }

            var where = string.Join(" OR ", textCols.Select(c => $"[{c}] LIKE ?"));
            var sql = $"SELECT TOP {top} * FROM [{tableOrView}] WHERE {where}"
                    + (string.IsNullOrWhiteSpace(orderBy) ? "" : $" ORDER BY [{orderBy}] {(desc ? "DESC" : "ASC")}");

            var pars = textCols.Select(_ => new OleDbParameter("@p", "%" + query + "%")).ToArray();
            return _db.Query(sql, pars);
        }

        // ============================================================
        // Multiempresa helpers (NO ROMPEN llamadas existentes)
        // ============================================================
        public DataTable TopByEmpresa(string tableOrView, int empresaId, int top = 200, string empresaColumn = "EmpresaId", string orderBy = null, bool desc = true)
        {
            if (top < 1) top = 1;
            if (top > 5000) top = 5000;

            var sql = $"SELECT TOP {top} * FROM [{tableOrView}] WHERE [{empresaColumn}]=?";
            if (!string.IsNullOrWhiteSpace(orderBy))
                sql += $" ORDER BY [{orderBy}] {(desc ? "DESC" : "ASC")}";

            return _db.Query(sql, new OleDbParameter("@p1", empresaId));
        }

        public DataTable SearchByEmpresa(string tableOrView, int empresaId, string query, int top = 200, string empresaColumn = "EmpresaId", string orderBy = null, bool desc = true)
        {
            query = (query ?? "").Trim();
            if (string.IsNullOrWhiteSpace(query))
                return TopByEmpresa(tableOrView, empresaId, top, empresaColumn, orderBy, desc);

            var textCols = GuessTextColumns(tableOrView).Take(8).ToList();
            var pEmpresa = new OleDbParameter("@e1", empresaId);

            if (textCols.Count == 0)
            {
                var key = DetectKeyColumn(tableOrView);
                var sql2 = $"SELECT TOP {top} * FROM [{tableOrView}] WHERE [{empresaColumn}]=? AND [{key}] LIKE ?"
                         + (string.IsNullOrWhiteSpace(orderBy) ? "" : $" ORDER BY [{orderBy}] {(desc ? "DESC" : "ASC")}");
                return _db.Query(sql2, pEmpresa, new OleDbParameter("@p2", "%" + query + "%"));
            }

            var where = string.Join(" OR ", textCols.Select(c => $"[{c}] LIKE ?"));
            var sql = $"SELECT TOP {top} * FROM [{tableOrView}] WHERE [{empresaColumn}]=? AND (" + where + ")"
                    + (string.IsNullOrWhiteSpace(orderBy) ? "" : $" ORDER BY [{orderBy}] {(desc ? "DESC" : "ASC")}");

            var ps = new List<OleDbParameter>();
            ps.Add(pEmpresa);
            for (int i = 0; i < textCols.Count; i++)
                ps.Add(new OleDbParameter("@p" + (i + 2), "%" + query + "%"));

            return _db.Query(sql, ps.ToArray());
        }

        private IEnumerable<string> GuessTextColumns(string tableOrView)
        {
            var cols = GetColumns(tableOrView);
            foreach (var c in cols)
            {
                var dt = (c.DataType ?? "").Trim();
                if (dt == "130" || dt == "202" || dt == "203" || dt == "129")
                    yield return c.Name;
                else
                {
                    var n = c.Name.ToLowerInvariant();
                    if (n.Contains("desc") || n.Contains("nombre") || n.Contains("obs") || n.Contains("text"))
                        yield return c.Name;
                }
            }
        }
    }
}