// Archivo: Tools/MultiEmpresaAuditForm.cs
using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Core;
using LEGYAS.Data;

namespace LEGYAS.Tools
{
    public partial class MultiEmpresaAuditForm : Form
    {
        private DataGridView _grid;
        private Button _btnScan;
        private Button _btnEnsureColumn;
        private Button _btnFillNulls;
        private Button _btnRunEnforcer;
        private Button _btnClose;
        private Label _lbl;

        public MultiEmpresaAuditForm()
        {
            Text = "Auditor Multiempresa";
            Width = 1100;
            Height = 700;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Shown += (s, e) => Scan();
        }

        private int EmpresaId { get { return AppState.EmpresaId; } }

        private static AccessDb OpenDbSmart()
        {
            return DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(8), WrapContents = false, AutoScroll = true };

            _btnScan = new Button { Text = "Escanear" };
            _btnRunEnforcer = new Button { Text = "Aplicar Enforcer (tablas conocidas)" };
            _btnEnsureColumn = new Button { Text = "Añadir EmpresaId (seleccionadas)" };
            _btnFillNulls = new Button { Text = "Rellenar EmpresaId NULL/0 (seleccionadas)" };
            _btnClose = new Button { Text = "Cerrar" };

            _lbl = new Label { AutoSize = true, Padding = new Padding(10, 10, 0, 0) };

            _btnScan.Click += (s, e) => Scan();

            _btnRunEnforcer.Click += (s, e) =>
            {
                if (EmpresaId <= 0)
                {
                    MessageBox.Show("Selecciona una empresa.", "Auditor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                try
                {
                    MultiEmpresaEnforcer.EnsureAllBusinessTables(EmpresaId);
                    Scan();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Enforcer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };

            _btnEnsureColumn.Click += (s, e) => EnsureColumnsForSelection();
            _btnFillNulls.Click += (s, e) => FillNullsForSelection();
            _btnClose.Click += (s, e) => Close();

            top.Controls.Add(_btnScan);
            top.Controls.Add(_btnRunEnforcer);
            top.Controls.Add(_btnEnsureColumn);
            top.Controls.Add(_btnFillNulls);
            top.Controls.Add(_btnClose);
            top.Controls.Add(_lbl);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = true
            };

            Controls.Add(_grid);
            Controls.Add(top);
        }

        private void Scan()
        {
            try
            {
                using (var db = OpenDbSmart())
                {
                    var dt = MultiEmpresaAuditService.Scan(db);

                    var view = dt.DefaultView;
                    view.Sort = "TieneEmpresaId ASC, FilasEmpresaIdNull0 DESC, Tabla ASC";
                    _grid.DataSource = view;

                    int missing = 0;
                    int bad = 0;

                    foreach (DataRow r in dt.Rows)
                    {
                        bool tiene = false;
                        int null0 = 0;

                        try { tiene = Convert.ToBoolean(r["TieneEmpresaId"]); } catch { }
                        try { null0 = Convert.ToInt32(r["FilasEmpresaIdNull0"]); } catch { }

                        if (!tiene) missing++;
                        if (tiene && null0 > 0) bad++;
                    }

                    _lbl.Text = "Tablas: " + dt.Rows.Count + " | Sin EmpresaId: " + missing + " | Con NULL/0: " + bad;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Auditor", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string[] GetSelectedTables()
        {
            try
            {
                return _grid.SelectedRows
                    .Cast<DataGridViewRow>()
                    .Select(r => Convert.ToString(r.Cells["Tabla"].Value) ?? "")
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
            catch { return new string[0]; }
        }

        private void EnsureColumnsForSelection()
        {
            if (EmpresaId <= 0)
            {
                MessageBox.Show("Selecciona una empresa.", "Auditor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var tables = GetSelectedTables();
            if (tables.Length == 0) return;

            try
            {
                using (var db = OpenDbSmart())
                {
                    foreach (var t in tables)
                        MultiEmpresaAuditService.EnsureEmpresaIdColumn(db, t, EmpresaId);
                }
                Scan();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Auditor", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FillNullsForSelection()
        {
            if (EmpresaId <= 0)
            {
                MessageBox.Show("Selecciona una empresa.", "Auditor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var tables = GetSelectedTables();
            if (tables.Length == 0) return;

            int total = 0;

            try
            {
                using (var db = OpenDbSmart())
                {
                    foreach (var t in tables)
                        total += MultiEmpresaAuditService.FillEmpresaIdNullOrZero(db, t, EmpresaId);
                }

                MessageBox.Show("Filas actualizadas: " + total, "Auditor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Scan();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Auditor", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
