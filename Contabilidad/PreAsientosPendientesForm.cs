using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Contabilidad
{
    internal partial class PreAsientosPendientesForm : Form
    {
        private DataGridView grid;
        private Button btnRefrescar;
        private Button btnVerLineas;
        private Button btnContabilizar;
        private Button btnVerAsientos;

        public PreAsientosPendientesForm()
        {
            Text = "Contabilidad - Pre-Asientos Pendientes";
            Width = 1200;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => Reload();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(10, 10, 10, 6) };
            var mid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 10, 10) };

            Controls.Add(mid);
            Controls.Add(top);

            btnRefrescar = new Button { Text = "Refrescar", Width = 110, Dock = DockStyle.Left };
            btnVerLineas = new Button { Text = "Ver líneas", Width = 110, Dock = DockStyle.Left };
            btnContabilizar = new Button { Text = "Contabilizar", Width = 120, Dock = DockStyle.Left };
            btnVerAsientos = new Button { Text = "Asientos", Width = 110, Dock = DockStyle.Left };

            top.Controls.Add(btnVerAsientos);
            top.Controls.Add(btnContabilizar);
            top.Controls.Add(btnVerLineas);
            top.Controls.Add(btnRefrescar);

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            mid.Controls.Add(grid);

            btnRefrescar.Click += (s, e) => Reload();
            btnVerLineas.Click += (s, e) => OpenLineas();
            btnContabilizar.Click += (s, e) => ContabilizarSeleccionado();
            btnVerAsientos.Click += (s, e) => OpenAsientos();

            grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) OpenLineas(); };
        }

        private void Reload()
        {
            var dbPath = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(dbPath)) return;

            using (var db = new AccessDb(dbPath))
            {
                ContabilidadBootstrap.Ensure(db);

                grid.DataSource = db.Query(
                    "SELECT p.Id, p.Fecha, p.Origen, p.OrigenId, p.Descripcion, p.ImporteTotal, p.Estado " +
                    "FROM C_PreAsientos p WHERE p.Estado='PENDIENTE' ORDER BY p.Fecha DESC, p.Id DESC");
            }
        }

        private long CurrentPreId()
        {
            var row = grid.CurrentRow;
            if (row == null) return 0;
            var drv = row.DataBoundItem as DataRowView;
            if (drv == null) return 0;

            long preId = 0;
            long.TryParse(Convert.ToString(drv["Id"]), out preId);
            return preId;
        }

        private void OpenLineas()
        {
            var preId = CurrentPreId();
            if (preId <= 0) return;

            using (var f = new PreAsientoLineasForm(preId))
                f.ShowDialog(this);
        }

        private void ContabilizarSeleccionado()
        {
            var preId = CurrentPreId();
            if (preId <= 0) return;

            var ok = MessageBox.Show(
                "Vas a contabilizar el pre-asiento seleccionado y generar un asiento real.\n\n¿Continuar?",
                "LEGYAS", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (ok != DialogResult.Yes) return;

            var dbPath = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(dbPath)) return;

            try
            {
                using (var db = new AccessDb(dbPath))
                {
                    var svc = new ContabilizacionService(db);
                    var asientoId = svc.ContabilizarPreAsiento(preId);
                    MessageBox.Show("Contabilizado OK. AsientoId=" + asientoId, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error contabilizando:\n\n" + ex.Message, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            Reload();
        }

        private void OpenAsientos()
        {
            using (var f = new AsientosForm())
                f.ShowDialog(this);
        }
    }

    public sealed class PreAsientoLineasForm : Form
    {
        private readonly long _preId;
        private DataGridView grid;

        public PreAsientoLineasForm(long preId)
        {
            _preId = preId;
            Text = "Pre-Asiento - Líneas";
            Width = 900;
            Height = 600;
            StartPosition = FormStartPosition.CenterParent;

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            Controls.Add(grid);

            Load += (s, e) => Reload();
        }

        private void Reload()
        {
            var dbPath = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(dbPath)) return;

            using (var db = new AccessDb(dbPath))
            {
                ContabilidadBootstrap.Ensure(db);
                grid.DataSource = db.Query(
                    "SELECT Cuenta, Concepto, Debe, Haber FROM C_PreAsientoLineas WHERE PreAsientoId=? ORDER BY Id",
                    AccessDb.P("@p1", _preId));
            }
        }
    }
}
