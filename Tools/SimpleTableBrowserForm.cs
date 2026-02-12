using System;
using System.Data;
using System.IO;
using System.Windows.Forms;
using ClosedXML.Excel;
using LEGYAS.Data;

namespace LEGYAS.Tools
{
    public sealed class SimpleTableBrowserForm : Form
    {
        private readonly string _table;
        private readonly bool _useSamoa;
        private DataTable _dt;

        private DataGridView _grid;
        private TextBox _txtSearch;
        private Button _btnRefresh;
        private Button _btnExport;

        public SimpleTableBrowserForm(string table, bool useSamoa, string title = null)
        {
            _table = (table ?? "").Trim();
            _useSamoa = useSamoa;

            Text = string.IsNullOrWhiteSpace(title) ? ("Tabla: " + _table) : title;
            Width = 1100;
            Height = 700;
            StartPosition = FormStartPosition.CenterScreen;

            BuildUi();
            Load += (s, e) => RefreshData();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 42 };

            _txtSearch = new TextBox { Left = 10, Top = 10, Width = 360, Anchor = AnchorStyles.Left | AnchorStyles.Top };
            _txtSearch.Text = "";
            _txtSearch.TextChanged += (s, e) => ApplySearch();

            _btnRefresh = new Button { Left = 380, Top = 8, Width = 110, Height = 26, Text = "Refrescar" };
            _btnRefresh.Click += (s, e) => RefreshData();

            _btnExport = new Button { Left = 500, Top = 8, Width = 140, Height = 26, Text = "Exportar Excel…" };
            _btnExport.Click += (s, e) => ExportExcel();

            top.Controls.Add(_txtSearch);
            top.Controls.Add(_btnRefresh);
            top.Controls.Add(_btnExport);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };

            Controls.Add(_grid);
            Controls.Add(top);
        }

        private void RefreshData()
        {
            if (string.IsNullOrWhiteSpace(_table))
            {
                MessageBox.Show(this, "Tabla vacía.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var db = OpenDb())
                {
                    // filtro empresa si existe columna típica
                    string empresaCol = null;
                    if (AccessSchema.ColumnExists(db, _table, "EmpresaId")) empresaCol = "EmpresaId";
                    else if (AccessSchema.ColumnExists(db, _table, "EMPRESA_ID")) empresaCol = "EMPRESA_ID";

                    var sql = "SELECT * FROM [" + _table + "]";
                    if (!string.IsNullOrWhiteSpace(empresaCol) && LEGYAS.AppState.EmpresaId > 0)
                    {
                        sql += " WHERE [" + empresaCol + "]=?";
                        _dt = db.Query(sql, AccessDb.P("@p1", LEGYAS.AppState.EmpresaId));
                    }
                    else
                    {
                        _dt = db.Query(sql);
                    }
                }

                _grid.DataSource = _dt;
                ApplySearch();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "No se pudo abrir la tabla:\n" + _table + "\n\n" + ex.Message,
                    "LEGYAS",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private AccessDb OpenDb()
        {
            // SAMOA: para maestros multiempresa/usuarios/etc.
            if (_useSamoa)
                return new AccessDb().Open("SAMOA.MDB");

            // principal: circuito (facturación/recambios/taller/recibos/conta)
            if (!DbSession.IsReady)
                throw new InvalidOperationException("DbSession no está lista (BD principal).");

            return DbSession.OpenDb();
        }

        private void ApplySearch()
        {
            try
            {
                if (_dt == null) return;

                var q = (_txtSearch.Text ?? "").Trim();
                if (string.IsNullOrWhiteSpace(q))
                {
                    _dt.DefaultView.RowFilter = "";
                    return;
                }

                // filtro simple: OR sobre columnas string
                q = q.Replace("'", "''");
                var parts = new System.Collections.Generic.List<string>();
                foreach (DataColumn c in _dt.Columns)
                {
                    if (c.DataType == typeof(string))
                        parts.Add("[" + c.ColumnName + "] LIKE '%" + q + "%'");
                }

                _dt.DefaultView.RowFilter = (parts.Count == 0) ? "" : string.Join(" OR ", parts);
            }
            catch
            {
                // si el RowFilter falla por tipos/columnas raras, no rompemos
            }
        }

        private void ExportExcel()
        {
            try
            {
                if (_dt == null || _dt.Rows.Count == 0)
                {
                    MessageBox.Show(this, "No hay datos para exportar.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (var sfd = new SaveFileDialog())
                {
                    sfd.Filter = "Excel (*.xlsx)|*.xlsx";
                    sfd.FileName = (_table ?? "export") + ".xlsx";

                    if (sfd.ShowDialog(this) != DialogResult.OK) return;

                    using (var wb = new XLWorkbook())
                    {
                        wb.Worksheets.Add(_dt, _table.Length > 25 ? _table.Substring(0, 25) : _table);
                        wb.SaveAs(sfd.FileName);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "No se pudo exportar:\n" + ex.Message, "LEGYAS",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
