// Archivo: Tools/MultiEmpresaAuditService.cs
using System;
using System.Collections.Generic;
using System.Data;
using LEGYAS.Data;

namespace LEGYAS.Tools
{
    public static class MultiEmpresaAuditService
    {
        public static DataTable Scan(AccessDb db)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            var res = new DataTable();
            res.Columns.Add("Tabla", typeof(string));
            res.Columns.Add("TieneEmpresaId", typeof(bool));
            res.Columns.Add("FilasTotal", typeof(int));
            res.Columns.Add("FilasEmpresaIdNull0", typeof(int));
            res.Columns.Add("Notas", typeof(string));

            List<string> tables = GetUserTables(db);

            foreach (var t in tables)
            {
                bool has = false;
                int total = -1;
                int bad = -1;
                string notes = "";

                try
                {
                    has = AccessSchema.ColumnExists(db, t, "EmpresaId");
                }
                catch (Exception ex)
                {
                    notes = "Schema: " + ex.Message;
                }

                try
                {
                    total = ToInt(db.ExecuteScalar("SELECT COUNT(*) FROM " + t));
                }
                catch
                {
                    total = -1;
                }

                if (has)
                {
                    try
                    {
                        bad = ToInt(db.ExecuteScalar("SELECT COUNT(*) FROM " + t + " WHERE EmpresaId IS NULL OR EmpresaId=0"));
                    }
                    catch
                    {
                        bad = -1;
                        if (notes.Length == 0) notes = "No se pudo contar NULL/0.";
                    }
                }
                else
                {
                    bad = -1;
                }

                var row = res.NewRow();
                row["Tabla"] = t;
                row["TieneEmpresaId"] = has;
                row["FilasTotal"] = total;
                row["FilasEmpresaIdNull0"] = bad;
                row["Notas"] = notes;
                res.Rows.Add(row);
            }

            return res;
        }

        public static void EnsureEmpresaIdColumn(AccessDb db, string table, int defaultEmpresaId)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (string.IsNullOrWhiteSpace(table)) return;

            AccessSchema.TryEnsureEmpresaId(db, table, defaultEmpresaId);
        }

        public static int FillEmpresaIdNullOrZero(AccessDb db, string table, int empresaId)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (string.IsNullOrWhiteSpace(table)) return 0;

            try
            {
                return db.ExecuteNonQuery(
                    "UPDATE " + table + " SET EmpresaId=? WHERE EmpresaId IS NULL OR EmpresaId=0",
                    AccessDb.P("@p1", empresaId)
                );
            }
            catch
            {
                return 0;
            }
        }

        private static List<string> GetUserTables(AccessDb db)
        {
            var list = new List<string>();

            try
            {
                var dt = db.GetSchema("Tables");
                foreach (DataRow r in dt.Rows)
                {
                    var type = Convert.ToString(r["TABLE_TYPE"]) ?? "";
                    if (!type.Equals("TABLE", StringComparison.OrdinalIgnoreCase)) continue;

                    var name = Convert.ToString(r["TABLE_NAME"]) ?? "";
                    if (string.IsNullOrWhiteSpace(name)) continue;

                    if (name.StartsWith("MSys", StringComparison.OrdinalIgnoreCase)) continue;
                    if (name.StartsWith("USys", StringComparison.OrdinalIgnoreCase)) continue;
                    if (name.StartsWith("~", StringComparison.OrdinalIgnoreCase)) continue;

                    list.Add(name);
                }
            }
            catch { }

            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        private static int ToInt(object o)
        {
            if (o == null || o == DBNull.Value) return 0;
            int n;
            if (int.TryParse(Convert.ToString(o), out n)) return n;
            try { return Convert.ToInt32(o); } catch { return 0; }
        }
    }
}
