// Archivo: Bancos/MandatosForm.cs
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Bancos
{
    public partial class MandatosForm : Form
    {
        private DataGridView _grid;
        private TextBox _txtFiltro;
        private CheckBox _chkSoloActivos;
        private Button _btnNuevo, _btnEditar, _btnBorrar, _btnRefrescar, _btnCerrar;

        public MandatosForm()
        {
            Text = "Bancos - Mandatos (por empresa)";
            Width = 1180;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += delegate { RefreshGrid(); };
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private int EmpresaId { get { return AppState.EmpresaId; } }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(8), WrapContents = false, AutoScroll = true };

            _txtFiltro = new TextBox { Width = 280 }; // sin PlaceholderText en net48
            _chkSoloActivos = new CheckBox { Text = "Solo activos", Checked = true, AutoSize = true };

            _btnRefrescar = new Button { Text = "Refrescar" };
            _btnNuevo = new Button { Text = "Nuevo" };
            _btnEditar = new Button { Text = "Editar" };
            _btnBorrar = new Button { Text = "Borrar" };
            _btnCerrar = new Button { Text = "Cerrar" };

            _btnRefrescar.Click += delegate { RefreshGrid(); };
            _txtFiltro.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) RefreshGrid(); };

            _btnNuevo.Click += delegate { AddMandato(); };
            _btnEditar.Click += delegate { EditMandato(); };
            _btnBorrar.Click += delegate { DeleteMandato(); };
            _btnCerrar.Click += delegate { Close(); };

            top.Controls.Add(new Label { Text = "Filtro:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(_txtFiltro);
            top.Controls.Add(_chkSoloActivos);
            top.Controls.Add(_btnRefrescar);
            top.Controls.Add(_btnNuevo);
            top.Controls.Add(_btnEditar);
            top.Controls.Add(_btnBorrar);
            top.Controls.Add(_btnCerrar);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };

            _grid.DoubleClick += delegate { EditMandato(); };

            Controls.Add(_grid);
            Controls.Add(top);
        }

        private void RefreshGrid()
        {
            using (var db = OpenDbSmart())
            {
                var svc = new BancosService(db);
                var dt = svc.ListMandatos(EmpresaId, _txtFiltro.Text, _chkSoloActivos.Checked);
                _grid.DataSource = dt;
            }
        }

        private long SelectedId()
        {
            var drv = _grid.CurrentRow != null ? _grid.CurrentRow.DataBoundItem as DataRowView : null;
            if (drv != null) return Convert.ToInt64(drv.Row["Id"]);
            return 0;
        }

        private void AddMandato()
        {
            using (var db = OpenDbSmart())
            {
                var dlg = new MandatoEditDialog(db, EmpresaId, "Nuevo mandato");
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                var svc = new BancosService(db);
                svc.UpsertMandato(
                    0,
                    EmpresaId,
                    dlg.Cliente,
                    dlg.BancoId,
                    dlg.IBAN,
                    dlg.Titular,
                    dlg.NIF,
                    dlg.FechaFirma,
                    dlg.RefMandato,
                    dlg.Activo
                );

                RefreshGrid();
            }
        }

        private void EditMandato()
        {
            var id = SelectedId();
            if (id <= 0) return;

            using (var db = OpenDbSmart())
            {
                var dt = db.Query("SELECT * FROM B_Mandatos WHERE Id=?", AccessDb.P("@p1", id));
                if (dt.Rows.Count == 0) return;
                var r = dt.Rows[0];

                var dlg = new MandatoEditDialog(db, EmpresaId, "Editar mandato",
                    SafeStr(r, "Cliente"),
                    SafeLong(r, "BancoId"),
                    SafeStr(r, "IBAN"),
                    SafeStr(r, "Titular"),
                    SafeStr(r, "NIF"),
                    SafeDate(r, "FechaFirma"),
                    SafeStr(r, "RefMandato"),
                    SafeBool(r, "Activo", true)
                );

                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                var svc = new BancosService(db);
                svc.UpsertMandato(
                    id,
                    EmpresaId,
                    dlg.Cliente,
                    dlg.BancoId,
                    dlg.IBAN,
                    dlg.Titular,
                    dlg.NIF,
                    dlg.FechaFirma,
                    dlg.RefMandato,
                    dlg.Activo
                );

                RefreshGrid();
            }
        }

        private void DeleteMandato()
        {
            var id = SelectedId();
            if (id <= 0) return;

            if (MessageBox.Show("¿Borrar mandato seleccionado?", "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            using (var db = OpenDbSmart())
            {
                try { db.ExecuteNonQuery("DELETE FROM B_Mandatos WHERE Id=?", AccessDb.P("@p1", id)); } catch { }
            }

            RefreshGrid();
        }

        private static string SafeStr(DataRow r, string col)
        {
            try { return r[col] == DBNull.Value ? "" : Convert.ToString(r[col]); } catch { return ""; }
        }
        private static long SafeLong(DataRow r, string col)
        {
            try { return r[col] == DBNull.Value ? 0 : Convert.ToInt64(r[col]); } catch { return 0; }
        }
        private static DateTime? SafeDate(DataRow r, string col)
        {
            try { return r[col] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r[col]); } catch { return null; }
        }
        private static bool SafeBool(DataRow r, string col, bool def)
        {
            try { return r[col] == DBNull.Value ? def : Convert.ToBoolean(r[col]); } catch { return def; }
        }
    }
}
