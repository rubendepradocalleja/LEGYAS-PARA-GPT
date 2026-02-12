// Archivo: Recambios/RecambiosMovimientosExportForm.cs  (NUEVO)
using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using LEGYAS.Core;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    public sealed class RecambiosMovimientosExportForm : Form
    {
        private readonly string _mode;

        private DateTimePicker _dtDesde;
        private DateTimePicker _dtHasta;
        private CheckBox _chkSoloEmpresa;
        private Button _btnExport;
        private DataGridView _grid;

        public RecambiosMovimientosExportForm(string mode)
        {
            _mode = string.IsNullOrWhiteSpace(mode) ? "GENERIC" : mode.Trim().ToUpperInvariant();

            Text = $"Recambios - Export movimientos ({_mode})";
            Width = 1200;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => LoadPreview();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 56,
                Padding = new Padding(8),
                AutoScroll = true,
                WrapContents = false
            };

            _dtDesde = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddMonths(-1) };
            _dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            _chkSoloEmpresa = new CheckBox { Text = "Solo empresa actual", AutoSize = true, Checked = true };

            _btnExport = new Button { Text = "Export CSV...", Width = 120 };
            _btnExport.Click += (s, e) => ExportCsv();

            var btnRefrescar = new Button { Text = "Previsualizar", Width = 120 };
            btnRefrescar.Click += (s, e) => LoadPreview();

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(12, 8, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(_chkSoloEmpresa);
            top.Controls.Add(btnRefrescar);
            top.Controls.Add(_btnExport);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AutoGenerateColumns = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false
            };

            Controls.Add(_grid);
            Controls.Add(top);
        }

        private int EmpresaIdSafe()
        {
            try { return AppStateCompat.GetEmpresaIdSafe(); } catch { return 0; }
        }

        private DataTable LoadMovimientos()
        {
            using (var db = DbSession.OpenDb())
            {
                try { RecambiosBootstrap.Ensure(db); } catch { }

                var desde = _dtDesde.Value.Date;
                var hasta = _dtHasta.Value.Date.AddDays(1).AddSeconds(-1);
                var empresaId = EmpresaIdSafe();

                var sql = "SELECT * FROM R_Movimientos WHERE Fecha>=? AND Fecha<=?";
                var p1 = AccessDb.P("@p1", desde);
                var p2 = AccessDb.P("@p2", hasta);

                if (_chkSoloEmpresa.Checked && empresaId > 0)
                {
                    sql += " AND EmpresaId=" + empresaId;
                }

                sql += " ORDER BY Fecha DESC, Id DESC";
                return db.Query(sql, p1, p2);
            }
        }

        private void LoadPreview()
        {
            try
            {
                var dt = LoadMovimientos();
                _grid.DataSource = dt;
                _grid.AutoResizeColumns();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Export movimientos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportCsv()
        {
            DataTable dt;
            try
            {
                dt = LoadMovimientos();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Export movimientos", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (dt == null || dt.Rows.Count == 0)
            {
                MessageBox.Show(this, "No hay movimientos en el rango seleccionado.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var defaultName = $"movimientos_{_mode.ToLowerInvariant()}_{DateTime.Today:yyyyMMdd}.csv";
            using (var sfd = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = defaultName })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                WriteCsv(dt, sfd.FileName, delimiter: ';');
                MessageBox.Show(this, "Export realizado.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private static void WriteCsv(DataTable dt, string filePath, char delimiter)
        {
            using (var sw = new StreamWriter(filePath, false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)))
            {
                for (int i = 0; i < dt.Columns.Count; i++)
                {
                    if (i > 0) sw.Write(delimiter);
                    sw.Write(Escape(dt.Columns[i].ColumnName, delimiter));
                }
                sw.WriteLine();

                var ci = CultureInfo.GetCultureInfo("es-ES");
                foreach (DataRow r in dt.Rows)
                {
                    for (int i = 0; i < dt.Columns.Count; i++)
                    {
                        if (i > 0) sw.Write(delimiter);

                        var v = r[i];
                        if (v == null || v == DBNull.Value)
                        {
                            sw.Write("");
                            continue;
                        }

                        string s;
                        if (v is DateTime d) s = d.ToString("dd/MM/yyyy HH:mm:ss", ci);
                        else s = Convert.ToString(v, ci) ?? "";

                        sw.Write(Escape(s, delimiter));
                    }
                    sw.WriteLine();
                }
            }
        }

        private static string Escape(string s, char delimiter)
        {
            s = s ?? "";
            var mustQuote =
                s.IndexOf(delimiter) >= 0 ||
                s.IndexOf('"') >= 0 ||
                s.IndexOf('\n') >= 0 ||
                s.IndexOf('\r') >= 0;

            if (!mustQuote) return s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }
    }
}
