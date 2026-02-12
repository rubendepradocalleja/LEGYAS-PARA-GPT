// NUEVO: Recibos/RecibosHistoricoForm.cs
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Tools.Export;

namespace LEGYAS.Recibos
{
    /// <summary>
    /// Pantalla VBSIR: Histórico recibos.
    /// - Archivado (flag) para no "borrar" ni duplicar.
    /// - Acciones: Archivar cobrados/anulados hasta fecha, ver archivados, desarchivar selección.
    /// </summary>
    public sealed class RecibosHistoricoForm : Form
    {
        private DateTimePicker _dtHasta;
        private Button _btnArchivarCobrado;
        private Button _btnArchivarAnulado;
        private Button _btnRecargar;
        private Button _btnDesarchivar;
        private Button _btnPdf;

        private DataGridView _grid;
        private Label _lblInfo;

        public RecibosHistoricoForm()
        {
            Text = "Recibos - Histórico (archivo)";
            Width = 1300;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            _dtHasta.Value = DateTime.Today.AddMonths(-6);

            Load += (s, e) => Cargar();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, AutoScroll = true, WrapContents = false, Padding = new Padding(8) };

            _dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };

            _btnArchivarCobrado = new Button { Text = "Archivar COBRADOS hasta", Width = 190 };
            _btnArchivarCobrado.Click += (s, e) => Archivar("COBRADO");

            _btnArchivarAnulado = new Button { Text = "Archivar ANULADOS hasta", Width = 190 };
            _btnArchivarAnulado.Click += (s, e) => Archivar("ANULADO");

            _btnRecargar = new Button { Text = "Recargar", Width = 110 };
            _btnRecargar.Click += (s, e) => Cargar();

            _btnDesarchivar = new Button { Text = "Desarchivar selección", Width = 170 };
            _btnDesarchivar.Click += (s, e) => DesarchivarSeleccion();

            _btnPdf = new Button { Text = "Export PDF", Width = 110 };
            _btnPdf.Click += (s, e) => ExportUi.ExportGridToPdf(this, _grid, "Recibos - Histórico", "recibos_historico", "RECIBOS.HISTORICO", $"EmpresaId={AppState.EmpresaId}");

            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(_btnArchivarCobrado);
            top.Controls.Add(_btnArchivarAnulado);
            top.Controls.Add(_btnRecargar);
            top.Controls.Add(_btnDesarchivar);
            top.Controls.Add(_btnPdf);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };
            ExportUi.AttachLayoutMenu(_grid, "RECIBOS.HISTORICO");

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 28 };
            _lblInfo = new Label { Dock = DockStyle.Fill, TextAlign = System.Drawing.ContentAlignment.MiddleLeft };
            bottom.Controls.Add(_lblInfo);

            Controls.Add(_grid);
            Controls.Add(bottom);
            Controls.Add(top);
        }

        private void Archivar(string modo)
        {
            if (AppState.EmpresaId <= 0)
            {
                MessageBox.Show(this, "Selecciona una empresa.", "Histórico", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var hasta = _dtHasta.Value.Date;

            if (MessageBox.Show(this, $"¿Archivar recibos {modo} hasta {hasta:dd/MM/yyyy}?", "Histórico", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            using (var db = OpenDbSmart())
            {
                var rs = new RecibosService(db);
                int n = 0;
                if (modo == "COBRADO") n = rs.ArchivarCobradoHasta(AppState.EmpresaId, hasta);
                else if (modo == "ANULADO") n = rs.ArchivarAnuladoHasta(AppState.EmpresaId, hasta);

                MessageBox.Show(this, $"Archivados: {n}", "Histórico", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            Cargar();
        }

        private void Cargar()
        {
            if (AppState.EmpresaId <= 0)
            {
                _grid.DataSource = null;
                _lblInfo.Text = "Empresa no seleccionada.";
                return;
            }

            using (var db = OpenDbSmart())
            {
                RecibosBootstrap.Ensure(db);

                DataTable dt;
                try
                {
                    dt = db.Query(
                        "SELECT Id, FechaEmision, FechaVencimiento, Serie, Numero, Cliente, Importe, Estado, Banco, FechaCobro, FechaImpago, MotivoImpago, FechaArchivo " +
                        "FROM REC_Recibos " +
                        "WHERE EmpresaId=? AND Archivado=TRUE " +
                        "ORDER BY Nz(FechaArchivo, FechaVencimiento) DESC, Id DESC",
                        AccessDb.P("@e", AppState.EmpresaId)
                    );
                }
                catch
                {
                    dt = new DataTable();
                }

                _grid.DataSource = dt;
                _lblInfo.Text = $"Archivados: {dt.Rows.Count}";
            }
        }

        private void DesarchivarSeleccion()
        {
            if (_grid.SelectedRows == null || _grid.SelectedRows.Count == 0)
            {
                MessageBox.Show(this, "Selecciona uno o varios recibos archivados.", "Desarchivar", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var ids = new System.Collections.Generic.List<long>();
            foreach (DataGridViewRow rr in _grid.SelectedRows)
            {
                try
                {
                    var id = Convert.ToInt64(rr.Cells["Id"].Value);
                    if (id > 0) ids.Add(id);
                }
                catch { }
            }

            if (ids.Count == 0) return;

            if (MessageBox.Show(this, $"¿Desarchivar {ids.Count} recibo(s)?", "Desarchivar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            using (var db = OpenDbSmart())
            {
                var rs = new RecibosService(db);
                var n = rs.Desarchivar(ids);
                MessageBox.Show(this, $"Desarchivados: {n}", "Desarchivar", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            Cargar();
        }
    }
}
