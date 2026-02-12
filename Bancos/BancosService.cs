// Archivo: Bancos/BancosService.cs
using System;
using System.Data;
using LEGYAS.Data;
using LEGYAS.Recibos;

namespace LEGYAS.Bancos
{
    public sealed class BancosService
    {
        private readonly AccessDb _db;

        public BancosService(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            RecibosBootstrap.Ensure(_db);
            EnsureBancosSchema();
        }

        // =========================================================
        // Schema (best-effort) - no rompe BDs antiguas
        // =========================================================
        private void EnsureBancosSchema()
        {
            // B_Bancos (en RecibosBootstrap original falta IBAN/CuentaContable/Activo/EmpresaId)
            TryAddColumn("B_Bancos", "EmpresaId", "LONG");
            TryAddColumn("B_Bancos", "IBAN", "TEXT(34)");
            TryAddColumn("B_Bancos", "CuentaContable", "TEXT(20)");
            TryAddColumn("B_Bancos", "Activo", "YESNO");

            // B_Mandatos (algunos campos pueden no existir en DBs viejas)
            TryAddColumn("B_Mandatos", "BIC", "TEXT(11)");
            TryAddColumn("B_Mandatos", "Referencia", "TEXT(35)");
            // (mantienes RefMandato por compat)
        }

        private void TryAddColumn(string table, string col, string type)
        {
            try { _db.ExecuteNonQuery("ALTER TABLE " + table + " ADD COLUMN " + col + " " + type); }
            catch { }
        }

        private bool HasColumn(string table, string col)
        {
            try
            {
                _db.Query("SELECT TOP 1 " + col + " FROM " + table);
                return true;
            }
            catch { return false; }
        }

        // =========================================================
        // -------------------- Bancos --------------------
        // =========================================================

        // (API original)
        public DataTable ListBancos(string filtro = "")
        {
            return ListBancos(AppState.EmpresaId, filtro);
        }

        // (overload para multiempresa)
        public DataTable ListBancos(int empresaId, string filtro = "")
        {
            filtro = (filtro ?? "").Trim();

            bool hasEmpresa = HasColumn("B_Bancos", "EmpresaId");
            bool hasActivo = HasColumn("B_Bancos", "Activo");
            bool hasIban = HasColumn("B_Bancos", "IBAN");
            bool hasCuenta = HasColumn("B_Bancos", "CuentaContable");

            string cols =
                "Id, Codigo, Nombre, BIC, Notas" +
                (hasEmpresa ? ", EmpresaId" : "") +
                (hasIban ? ", IBAN" : "") +
                (hasCuenta ? ", CuentaContable" : "") +
                (hasActivo ? ", Activo" : "");

            string where = "";
            if (hasEmpresa)
                where = " WHERE (EmpresaId=? OR EmpresaId IS NULL OR EmpresaId=0) ";
            else
                where = " WHERE 1=1 ";

            if (!string.IsNullOrWhiteSpace(filtro))
                where += " AND (Nombre LIKE ? OR Codigo LIKE ?) ";

            // Orden
            string sql = "SELECT " + cols + " FROM B_Bancos " + where + " ORDER BY Nombre";

            if (!string.IsNullOrWhiteSpace(filtro))
            {
                string like = "%" + filtro + "%";
                if (hasEmpresa)
                    return _db.Query(sql, AccessDb.P("@p1", empresaId), AccessDb.P("@p2", like), AccessDb.P("@p3", like));
                return _db.Query(sql, AccessDb.P("@p1", like), AccessDb.P("@p2", like));
            }

            if (hasEmpresa)
                return _db.Query(sql, AccessDb.P("@p1", empresaId));
            return _db.Query(sql);
        }

        // (API original)
        public long UpsertBanco(long id, string codigo, string nombre, string bic, string notas)
        {
            // llama a versión extendida con defaults
            return UpsertBanco(id, AppState.EmpresaId, codigo, nombre, "", bic, "", true, notas);
        }

        // Versión extendida (para cierre circuito: IBAN/Cuenta/Activo/Empresa)
        public long UpsertBanco(long id, int empresaId, string codigo, string nombre, string iban, string bic, string cuentaContable, bool activo, string notas)
        {
            codigo = (codigo ?? "").Trim();
            nombre = (nombre ?? "").Trim();
            iban = NormalizeIban(iban);
            bic = (bic ?? "").Trim();
            cuentaContable = (cuentaContable ?? "").Trim();
            notas = notas ?? "";

            if (string.IsNullOrWhiteSpace(nombre))
                throw new InvalidOperationException("Nombre de banco obligatorio.");

            bool hasEmpresa = HasColumn("B_Bancos", "EmpresaId");
            bool hasIban = HasColumn("B_Bancos", "IBAN");
            bool hasCuenta = HasColumn("B_Bancos", "CuentaContable");
            bool hasActivo = HasColumn("B_Bancos", "Activo");

            if (id > 0)
            {
                // UPDATE dinámico según columnas existentes
                string sql =
                    "UPDATE B_Bancos SET Codigo=?, Nombre=?, BIC=?, Notas=?" +
                    (hasEmpresa ? ", EmpresaId=?" : "") +
                    (hasIban ? ", IBAN=?" : "") +
                    (hasCuenta ? ", CuentaContable=?" : "") +
                    (hasActivo ? ", Activo=?" : "") +
                    " WHERE Id=?";

                var p = new System.Collections.Generic.List<System.Data.OleDb.OleDbParameter>();
                p.Add(AccessDb.P("@p1", codigo));
                p.Add(AccessDb.P("@p2", nombre));
                p.Add(AccessDb.P("@p3", bic));
                p.Add(AccessDb.P("@p4", notas));

                if (hasEmpresa) p.Add(AccessDb.P("@p5", empresaId));
                if (hasIban) p.Add(AccessDb.P("@p6", iban));
                if (hasCuenta) p.Add(AccessDb.P("@p7", cuentaContable));
                if (hasActivo) p.Add(AccessDb.P("@p8", activo));

                p.Add(AccessDb.P("@p9", id));

                _db.ExecuteNonQuery(sql, p.ToArray());
                return id;
            }

            // INSERT dinámico
            string fields = "Codigo, Nombre, BIC, Notas";
            string values = "?,?,?,?";
            var pars = new System.Collections.Generic.List<System.Data.OleDb.OleDbParameter>();
            pars.Add(AccessDb.P("@p1", codigo));
            pars.Add(AccessDb.P("@p2", nombre));
            pars.Add(AccessDb.P("@p3", bic));
            pars.Add(AccessDb.P("@p4", notas));

            if (hasEmpresa) { fields += ", EmpresaId"; values += ",?"; pars.Add(AccessDb.P("@p5", empresaId)); }
            if (hasIban) { fields += ", IBAN"; values += ",?"; pars.Add(AccessDb.P("@p6", iban)); }
            if (hasCuenta) { fields += ", CuentaContable"; values += ",?"; pars.Add(AccessDb.P("@p7", cuentaContable)); }
            if (hasActivo) { fields += ", Activo"; values += ",?"; pars.Add(AccessDb.P("@p8", activo)); }

            _db.ExecuteNonQuery("INSERT INTO B_Bancos (" + fields + ") VALUES (" + values + ")", pars.ToArray());
            return LastIdentity();
        }

        // Wrappers para código que llame Create/Update/Delete/List
        public DataTable List() => ListBancos(AppState.EmpresaId, "");
        public long Create(string codigo, string nombre, string bic, string notas) => UpsertBanco(0, codigo, nombre, bic, notas);
        public long Update(long id, string codigo, string nombre, string bic, string notas) => UpsertBanco(id, codigo, nombre, bic, notas);

        public void Delete(long bancoId)
        {
            try
            {
                // si está en uso, soft delete (Activo=false)
                if (HasColumn("B_Bancos", "Activo"))
                {
                    _db.ExecuteNonQuery("UPDATE B_Bancos SET Activo=FALSE WHERE Id=?", AccessDb.P("@p1", bancoId));
                    return;
                }
            }
            catch { }

            try { _db.ExecuteNonQuery("DELETE FROM B_Bancos WHERE Id=?", AccessDb.P("@p1", bancoId)); } catch { }
        }

        // =========================================================
        // -------------------- Mandatos --------------------
        // =========================================================

        // Overload para llamadas que no pasan empresaId
        public DataTable ListMandatos(string filtroCliente = "", bool soloActivos = true)
        {
            return ListMandatos(AppState.EmpresaId, filtroCliente, soloActivos);
        }

        // (API original)
        public DataTable ListMandatos(int empresaId, string filtroCliente = "", bool soloActivos = true)
        {
            filtroCliente = (filtroCliente ?? "").Trim();

            string sql =
                "SELECT Id, EmpresaId, Cliente, BancoId, IBAN, Titular, NIF, FechaFirma, RefMandato, Activo " +
                "FROM B_Mandatos WHERE (EmpresaId=? OR EmpresaId IS NULL OR EmpresaId=0) ";

            if (soloActivos) sql += "AND Activo=TRUE ";
            if (filtroCliente.Length > 0) sql += "AND Cliente LIKE ? ";

            sql += "ORDER BY Cliente, Activo DESC, FechaFirma DESC, Id DESC";

            if (filtroCliente.Length > 0)
                return _db.Query(sql, AccessDb.P("@p1", empresaId), AccessDb.P("@p2", "%" + filtroCliente + "%"));

            return _db.Query(sql, AccessDb.P("@p1", empresaId));
        }

        // (API original)
        public long UpsertMandato(
            long id,
            int empresaId,
            string cliente,
            long bancoId,
            string iban,
            string titular,
            string nif,
            DateTime? fechaFirma,
            string refMandato,
            bool activo)
        {
            cliente = (cliente ?? "").Trim();
            titular = (titular ?? "").Trim();
            nif = (nif ?? "").Trim();
            refMandato = (refMandato ?? "").Trim();
            iban = NormalizeIban(iban);

            if (empresaId <= 0) throw new InvalidOperationException("EmpresaId inválido.");
            if (cliente.Length == 0) throw new InvalidOperationException("Cliente obligatorio.");
            if (iban.Length < 10) throw new InvalidOperationException("IBAN inválido.");
            if (bancoId <= 0) throw new InvalidOperationException("Banco obligatorio.");

            object ff = (fechaFirma.HasValue ? (object)fechaFirma.Value : (object)DBNull.Value);

            if (id > 0)
            {
                _db.ExecuteNonQuery(
                    "UPDATE B_Mandatos SET EmpresaId=?, Cliente=?, BancoId=?, IBAN=?, Titular=?, NIF=?, FechaFirma=?, RefMandato=?, Activo=? WHERE Id=?",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", cliente),
                    AccessDb.P("@p3", bancoId),
                    AccessDb.P("@p4", iban),
                    AccessDb.P("@p5", titular),
                    AccessDb.P("@p6", nif),
                    AccessDb.P("@p7", ff),
                    AccessDb.P("@p8", refMandato),
                    AccessDb.P("@p9", activo),
                    AccessDb.P("@p10", id)
                );
                return id;
            }

            _db.ExecuteNonQuery(
                "INSERT INTO B_Mandatos (EmpresaId, Cliente, BancoId, IBAN, Titular, NIF, FechaFirma, RefMandato, Activo) VALUES (?,?,?,?,?,?,?,?,?)",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", cliente),
                AccessDb.P("@p3", bancoId),
                AccessDb.P("@p4", iban),
                AccessDb.P("@p5", titular),
                AccessDb.P("@p6", nif),
                AccessDb.P("@p7", ff),
                AccessDb.P("@p8", refMandato),
                AccessDb.P("@p9", activo)
            );
            return LastIdentity();
        }

        public void SetMandatoActivo(long mandatoId, bool activo)
        {
            _db.ExecuteNonQuery(
                "UPDATE B_Mandatos SET Activo=? WHERE Id=?",
                AccessDb.P("@p1", activo),
                AccessDb.P("@p2", mandatoId)
            );
        }

        /// <summary>Devuelve el mandato “preferente”: último activo por cliente/empresa.</summary>
        public DataRow GetMandatoPreferente(int empresaId, string cliente)
        {
            cliente = (cliente ?? "").Trim();
            if (cliente.Length == 0) return null;

            try
            {
                var dt = _db.Query(
                    "SELECT TOP 1 Id, BancoId, IBAN, Titular, NIF, RefMandato " +
                    "FROM B_Mandatos WHERE (EmpresaId=? OR EmpresaId IS NULL OR EmpresaId=0) AND Cliente=? AND Activo=TRUE " +
                    "ORDER BY FechaFirma DESC, Id DESC",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", cliente)
                );
                return dt.Rows.Count > 0 ? dt.Rows[0] : null;
            }
            catch { return null; }
        }

        // Overload por si lo llaman sin empresaId
        public DataRow GetMandatoPreferente(string cliente)
        {
            return GetMandatoPreferente(AppState.EmpresaId, cliente);
        }

        public string GetBancoNombre(long bancoId)
        {
            try
            {
                var o = _db.ExecuteScalar("SELECT Nombre FROM B_Bancos WHERE Id=?", AccessDb.P("@p1", bancoId));
                return Convert.ToString(o) ?? "";
            }
            catch { return ""; }
        }

        public static string NormalizeIban(string iban)
        {
            var s = (iban ?? "").Replace(" ", "").Replace("-", "").Trim().ToUpperInvariant();
            return s;
        }

        private long LastIdentity()
        {
            try
            {
                var dt = _db.Query("SELECT @@IDENTITY AS NewId");
                if (dt.Rows.Count > 0 && long.TryParse(Convert.ToString(dt.Rows[0]["NewId"]), out var x))
                    return x;
            }
            catch { }
            return 0;
        }
        // =======================
        // Overloads que pide BancosForm
        // Create(6 args) / Update(7 args)
        // =======================
        public long Create(string codigo, string nombre, string iban, string bic, string cuentaContable, bool activo)
        {
            return UpsertBanco(0, AppState.EmpresaId, codigo, nombre, iban, bic, cuentaContable, activo, "");
        }

        public long Update(long id, string codigo, string nombre, string iban, string bic, string cuentaContable, bool activo)
        {
            return UpsertBanco(id, AppState.EmpresaId, codigo, nombre, iban, bic, cuentaContable, activo, "");
        }

        // =======================
        // Normalización/validación (para BancoEditDialog)
        // =======================
        public static string NormalizeBic(string bic)
        {
            if (string.IsNullOrWhiteSpace(bic)) return "";
            var s = bic.Trim().ToUpperInvariant();
            s = s.Replace(" ", "").Replace("-", "");
            return s;
        }

        public static bool IsValidBic(string bic)
        {
            bic = NormalizeBic(bic);
            if (string.IsNullOrWhiteSpace(bic)) return true; // opcional
            if (bic.Length != 8 && bic.Length != 11) return false;

            for (int i = 0; i < bic.Length; i++)
            {
                char c = bic[i];
                if (!(char.IsLetterOrDigit(c))) return false;
            }
            return true;
        }

        public static bool IsValidIban(string iban)
        {
            iban = NormalizeIban(iban);
            if (iban.Length < 15 || iban.Length > 34) return false;

            // 2 letras + 2 dígitos mínimo
            if (!char.IsLetter(iban[0]) || !char.IsLetter(iban[1])) return false;
            if (!char.IsDigit(iban[2]) || !char.IsDigit(iban[3])) return false;

            // MOD97
            string rearranged = iban.Substring(4) + iban.Substring(0, 4);

            int mod = 0;
            for (int i = 0; i < rearranged.Length; i++)
            {
                char c = rearranged[i];
                if (char.IsDigit(c))
                {
                    mod = (mod * 10 + (c - '0')) % 97;
                }
                else if (char.IsLetter(c))
                {
                    int v = (char.ToUpperInvariant(c) - 'A') + 10; // 10..35
                                                                   // v puede ser 2 dígitos
                    mod = (mod * 10 + (v / 10)) % 97;
                    mod = (mod * 10 + (v % 10)) % 97;
                }
                else
                {
                    return false;
                }
            }
            return mod == 1;
        }
    }
}
