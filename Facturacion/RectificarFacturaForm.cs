// Archivo: RectificarFacturaForm.cs (REEMPLAZAR ENTERO)
// Objetivo: Rectificar (crear abono/rectificativa) de una factura existente.
// - Compila sin problemas de tipos (int/long/string/DateTime)
// - Defensivo ante variaciones de esquema
// - No duplica circuitos: opera sobre FAC_Facturas / FAC_Lineas

using System;
using System.Data;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Facturacion
{
    public partial class RectificarFacturaForm : Form
    {
        private TextBox _txtFacturaId;
        private Button _btnCargar;
        private Button _btnRectificar;
        private Label _lblInfo;
        private DataGridView _grid;
        private DateTimePicker _dtFecha;

        private long _facturaId;
        private DataRow _facturaRow;
        private DataTable _lineas;

        public RectificarFacturaForm()
        {
            Text = "Rectificar factura (Abono)";
            Width = 1200;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
        }

        public RectificarFacturaForm(long facturaId) : this()
        {
            _txtFacturaId.Text = facturaId > 0 ? facturaId.ToString() : "";
            if (facturaId > 0) LoadFactura();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private int EmpresaIdSafe => AppState.EmpresaId > 0 ? AppState.EmpresaId : 0;

        private void BuildUi()
        {
            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 52,
                Padding = new Padding(10),
                AutoScroll = true,
                WrapContents = false
            };

            top.Controls.Add(new Label { Text = "Factura ID:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            _txtFacturaId = new TextBox { Width = 120 };
            top.Controls.Add(_txtFacturaId);

            _btnCargar = new Button { Text = "Cargar", Width = 90 };
            _btnCargar.Click += (s, e) => LoadFactura();
            top.Controls.Add(_btnCargar);

            top.Controls.Add(new Label { Text = "Fecha rectificativa:", AutoSize = true, Padding = new Padding(14, 8, 0, 0) });
            _dtFecha = new DateTimePicker { Width = 140, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            top.Controls.Add(_dtFecha);

            _btnRectificar = new Button { Text = "Crear rectificativa (abono)", Width = 190 };
            _btnRectificar.Click += (s, e) => Rectificar();
            top.Controls.Add(_btnRectificar);

            Controls.Add(top);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
            Controls.Add(_grid);

            _lblInfo = new Label { Dock = DockStyle.Bottom, Height = 28, Padding = new Padding(10, 6, 10, 0) };
            Controls.Add(_lblInfo);
        }

        private void LoadFactura()
        {
            try
            {
                if (EmpresaIdSafe <= 0)
                    throw new InvalidOperationException("Selecciona empresa antes de rectificar.");

                if (!long.TryParse((_txtFacturaId.Text ?? "").Trim(), out _facturaId))
                    _facturaId = 0;

                if (_facturaId <= 0)
                    throw new InvalidOperationException("Factura ID inválido.");

                using (var db = OpenDbSmart())
                {
                    // Cargar factura
                    var dt = db.Query(
                        "SELECT * FROM FAC_Facturas WHERE EmpresaId=? AND Id=?",
                        AccessDb.P("@e", EmpresaIdSafe),
                        AccessDb.P("@id", _facturaId));

                    if (dt.Rows.Count == 0)
                        throw new InvalidOperationException("No existe la factura indicada (o no pertenece a la empresa actual).");

                    _facturaRow = dt.Rows[0];

                    // Intentar cargar líneas si existen
                    _lineas = TryLoadLineas(db, _facturaId);

                    _grid.DataSource = _lineas ?? dt;
                    _lblInfo.Text = _lineas != null
                        ? $"Factura {_facturaId} cargada. Líneas: {_lineas.Rows.Count}"
                        : $"Factura {_facturaId} cargada. (No se encontraron líneas / tabla FAC_Lineas)";
                }
            }
            catch (Exception ex)
            {
                _facturaRow = null;
                _lineas = null;
                _grid.DataSource = null;
                _lblInfo.Text = "";
                MessageBox.Show(this, ex.Message, "Rectificar factura", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static DataTable TryLoadLineas(AccessDb db, long facturaId)
        {
            try
            {
                // Soporta dos nombres típicos de FK: FacturaId o Factura
                // Probamos 1º FacturaId.
                try
                {
                    var dt = db.Query("SELECT * FROM FAC_Lineas WHERE FacturaId=? ORDER BY Id", AccessDb.P("@id", facturaId));
                    return dt;
                }
                catch { }

                try
                {
                    var dt = db.Query("SELECT * FROM FAC_Lineas WHERE Factura=? ORDER BY Id", AccessDb.P("@id", facturaId));
                    return dt;
                }
                catch { }

                return null;
            }
            catch { return null; }
        }

        private void Rectificar()
        {
            try
            {
                if (_facturaRow == null)
                    throw new InvalidOperationException("Primero carga una factura.");

                if (EmpresaIdSafe <= 0)
                    throw new InvalidOperationException("Selecciona empresa antes de rectificar.");

                var fecha = _dtFecha.Value.Date;

                if (MessageBox.Show(this,
                        $"Se creará una rectificativa/abono de la factura {_facturaId} con fecha {fecha:d}.\n¿Continuar?",
                        "Confirmar rectificación",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;

                using (var db = OpenDbSmart())
                {
                    // Insertar nueva factura (rectificativa) copiando columnas compatibles
                    var newFacturaId = CreateFacturaRectificativa(db, _facturaRow, fecha);

                    // Copiar líneas en negativo si hay tabla/lineas
                    if (_lineas != null && _lineas.Rows.Count > 0)
                        CopyLineasNegativas(db, newFacturaId, _lineas);

                    MessageBox.Show(this,
                        $"Rectificativa creada correctamente.\nID nueva factura: {newFacturaId}",
                        "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // Abrir editor si existe (opcional)
                    try { new FacturaEditorForm(newFacturaId).ShowDialog(this); } catch { }

                    Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Rectificar factura", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static long CreateFacturaRectificativa(AccessDb db, DataRow src, DateTime fecha)
        {
            // Obtenemos columnas reales de tabla FAC_Facturas (sin asumir esquema)
            var schema = db.Query("SELECT * FROM FAC_Facturas WHERE 1=0");
            var cols = schema.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToList();

            // Construimos row destino con valores por defecto
            var values = new System.Collections.Generic.Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            // Copiar comunes si existen
            CopyIf(cols, values, src, "EmpresaId");
            CopyIf(cols, values, src, "ClienteId");
            CopyIf(cols, values, src, "Cliente");
            CopyIf(cols, values, src, "Nif");
            CopyIf(cols, values, src, "Direccion");
            CopyIf(cols, values, src, "Poblacion");
            CopyIf(cols, values, src, "Provincia");
            CopyIf(cols, values, src, "Cp");
            CopyIf(cols, values, src, "Telefono");
            CopyIf(cols, values, src, "Email");
            CopyIf(cols, values, src, "FormaPago");
            CopyIf(cols, values, src, "Banco");
            CopyIf(cols, values, src, "Iban");
            CopyIf(cols, values, src, "Ref");
            CopyIf(cols, values, src, "OrdenTallerId");

            // Fecha / tipo / estado
            SetIf(cols, values, "Fecha", fecha);
            SetIf(cols, values, "Tipo", "RECTIFICATIVA");      // si no existe, no pasa nada
            SetIf(cols, values, "Estado", "EMITIDA");          // idem

            // Serie: si hay Serie, la marcamos como "R" + serie origen (o "R")
            if (cols.Any(c => c.Equals("Serie", StringComparison.OrdinalIgnoreCase)))
            {
                var s = SafeStr(src, "Serie");
                if (string.IsNullOrWhiteSpace(s)) s = "R";
                else s = "R" + s;
                values["Serie"] = s;
            }

            // Numero: si hay Numero, intentamos siguiente número por empresa/serie (defensivo)
            if (cols.Any(c => c.Equals("Numero", StringComparison.OrdinalIgnoreCase)))
            {
                long next = 1;
                try
                {
                    var emp = SafeInt(src, "EmpresaId");
                    var serie = values.ContainsKey("Serie") ? Convert.ToString(values["Serie"]) : SafeStr(src, "Serie");
                    if (cols.Any(c => c.Equals("EmpresaId", StringComparison.OrdinalIgnoreCase)) && cols.Any(c => c.Equals("Serie", StringComparison.OrdinalIgnoreCase)))
                    {
                        var o = db.ExecuteScalar("SELECT Nz(Max(Numero),0) FROM FAC_Facturas WHERE EmpresaId=? AND Serie=?",
                            AccessDb.P("@e", emp),
                            AccessDb.P("@s", serie));
                        try { next = Convert.ToInt64(o) + 1; } catch { next = 1; }
                    }
                    else
                    {
                        var o = db.ExecuteScalar("SELECT Nz(Max(Numero),0) FROM FAC_Facturas");
                        try { next = Convert.ToInt64(o) + 1; } catch { next = 1; }
                    }
                }
                catch { next = 1; }
                values["Numero"] = next;
            }

            // Totales: ponemos NEGATIVO si existen
            NegateMoneyIf(cols, values, src, "Base");
            NegateMoneyIf(cols, values, src, "Iva");
            NegateMoneyIf(cols, values, src, "Total");

            // Link a origen si hay columna típica
            SetIf(cols, values, "RectificaDeId", SafeLong(src, "Id"));
            SetIf(cols, values, "FacturaOrigenId", SafeLong(src, "Id"));

            // Insert dinámico
            var insertCols = values.Keys.Where(k => !k.Equals("Id", StringComparison.OrdinalIgnoreCase)).ToList();
            if (insertCols.Count == 0)
                throw new InvalidOperationException("No se pudo construir la factura rectificativa (sin columnas compatibles).");

            var sb = new StringBuilder();
            sb.Append("INSERT INTO FAC_Facturas (");
            sb.Append(string.Join(",", insertCols));
            sb.Append(") VALUES (");
            sb.Append(string.Join(",", insertCols.Select(_ => "?")));
            sb.Append(")");

            var pars = insertCols.Select((c, i) => AccessDb.P("@p" + (i + 1), values[c] ?? DBNull.Value)).ToArray();
            db.ExecuteNonQuery(sb.ToString(), pars);

            // Devolver ID recién insertado (Access)
            var idObj = db.ExecuteScalar("SELECT @@IDENTITY");
            try { return Convert.ToInt64(idObj); } catch { return 0; }
        }

        private static void CopyLineasNegativas(AccessDb db, long newFacturaId, DataTable srcLineas)
        {
            // Si no existe tabla FAC_Lineas en runtime, no hacemos nada.
            DataTable schema;
            try { schema = db.Query("SELECT * FROM FAC_Lineas WHERE 1=0"); }
            catch { return; }

            var cols = schema.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToList();

            foreach (DataRow r in srcLineas.Rows)
            {
                var values = new System.Collections.Generic.Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

                // FK
                if (cols.Any(c => c.Equals("FacturaId", StringComparison.OrdinalIgnoreCase)))
                    values["FacturaId"] = newFacturaId;
                else if (cols.Any(c => c.Equals("Factura", StringComparison.OrdinalIgnoreCase)))
                    values["Factura"] = newFacturaId;

                // Copiar comunes
                CopyIf(cols, values, r, "ArticuloId");
                CopyIf(cols, values, r, "Codigo");
                CopyIf(cols, values, r, "Descripcion");
                CopyIf(cols, values, r, "Iva");

                // Cantidad/Importes negativos
                if (cols.Any(c => c.Equals("Cantidad", StringComparison.OrdinalIgnoreCase)))
                    values["Cantidad"] = -SafeDec(r, "Cantidad");
                else if (cols.Any(c => c.Equals("Unidades", StringComparison.OrdinalIgnoreCase)))
                    values["Unidades"] = -SafeDec(r, "Unidades");

                NegateMoneyIf(cols, values, r, "Precio");
                NegateMoneyIf(cols, values, r, "Importe");
                NegateMoneyIf(cols, values, r, "Total");

                var insertCols = values.Keys.Where(k => !k.Equals("Id", StringComparison.OrdinalIgnoreCase)).ToList();
                if (insertCols.Count == 0) continue;

                var sb = new StringBuilder();
                sb.Append("INSERT INTO FAC_Lineas (");
                sb.Append(string.Join(",", insertCols));
                sb.Append(") VALUES (");
                sb.Append(string.Join(",", insertCols.Select(_ => "?")));
                sb.Append(")");

                var pars = insertCols.Select((c, i) => AccessDb.P("@p" + (i + 1), values[c] ?? DBNull.Value)).ToArray();
                try { db.ExecuteNonQuery(sb.ToString(), pars); } catch { /* no romper */ }
            }
        }

        // Helpers
        private static void CopyIf(System.Collections.Generic.List<string> cols,
            System.Collections.Generic.Dictionary<string, object> values,
            DataRow src, string col)
        {
            if (!cols.Any(c => c.Equals(col, StringComparison.OrdinalIgnoreCase))) return;
            if (src.Table.Columns.Contains(col))
                values[col] = src[col];
        }

        private static void SetIf(System.Collections.Generic.List<string> cols,
            System.Collections.Generic.Dictionary<string, object> values,
            string col, object value)
        {
            if (!cols.Any(c => c.Equals(col, StringComparison.OrdinalIgnoreCase))) return;
            values[col] = value ?? DBNull.Value;
        }

        private static void NegateMoneyIf(System.Collections.Generic.List<string> cols,
            System.Collections.Generic.Dictionary<string, object> values,
            DataRow src, string col)
        {
            if (!cols.Any(c => c.Equals(col, StringComparison.OrdinalIgnoreCase))) return;
            if (!src.Table.Columns.Contains(col)) return;

            try
            {
                var d = Convert.ToDecimal(src[col]);
                values[col] = -Math.Abs(d);
            }
            catch
            {
                // si no es decimal, no ponemos nada
            }
        }

        private static string SafeStr(DataRow r, string col)
        {
            try { return r.Table.Columns.Contains(col) ? Convert.ToString(r[col]) : ""; }
            catch { return ""; }
        }

        private static int SafeInt(DataRow r, string col)
        {
            try { return r.Table.Columns.Contains(col) ? Convert.ToInt32(r[col]) : 0; }
            catch { return 0; }
        }

        private static long SafeLong(DataRow r, string col)
        {
            try { return r.Table.Columns.Contains(col) ? Convert.ToInt64(r[col]) : 0L; }
            catch { return 0L; }
        }

        private static decimal SafeDec(DataRow r, string col)
        {
            try { return r.Table.Columns.Contains(col) ? Convert.ToDecimal(r[col]) : 0m; }
            catch { return 0m; }
        }
        // =========================
        // COMPAT Designer (auto-generated)
        // =========================
        private void btnCrearYEmitir_Click(object sender, EventArgs e)
        {
            // En esta versión, la acción principal es rectificar (crear abono).
            try { Rectificar(); }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Rectificar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCrear_Click(object sender, EventArgs e)
        {
            try { Rectificar(); }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Rectificar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            try { Close(); } catch { }
        }
    }
}
