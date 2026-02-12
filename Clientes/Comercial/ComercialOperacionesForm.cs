using System;
using System.Data;
using System.Diagnostics;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Utils;

namespace LEGYAS.Comercial
{
    public partial class ComercialOperacionesForm : Form
    {
        private DataGridView _grid;
        private Button _btnNuevo, _btnEditar, _btnFacturar, _btnDocumento, _btnFicha, _btnRefrescar, _btnXlsx, _btnPdf;

        public ComercialOperacionesForm()
        {
            Text = "Comercial - Operaciones";
            Width = 1150;
            Height = 700;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, AutoScroll = true };

            _btnNuevo = new Button { Text = "Nuevo", Width = 90 };
            _btnEditar = new Button { Text = "Editar", Width = 90 };
            _btnFacturar = new Button { Text = "Facturar", Width = 90 };
            _btnDocumento = new Button { Text = "Documento", Width = 110 };
            _btnFicha = new Button { Text = "Ficha contable", Width = 110 };
            _btnRefrescar = new Button { Text = "Refrescar", Width = 90 };
            _btnXlsx = new Button { Text = "Export XLSX", Width = 110 };
            _btnPdf = new Button { Text = "Export PDF", Width = 110 };

            _btnNuevo.Click += (s, e) => AbrirEditor(0);
            _btnEditar.Click += (s, e) => AbrirEditor(GetSelectedId());
            _btnFacturar.Click += (s, e) => FacturarSeleccionada();
            _btnDocumento.Click += (s, e) => EmitirDocumento();
            _btnFicha.Click += (s, e) => EmitirFichaContable();
            _btnRefrescar.Click += (s, e) => LoadData();
            _btnXlsx.Click += (s, e) => ExportXlsx();
            _btnPdf.Click += (s, e) => ExportPdf();

            top.Controls.Add(_btnNuevo);
            top.Controls.Add(_btnEditar);
            top.Controls.Add(_btnFacturar);
            top.Controls.Add(_btnDocumento);
            top.Controls.Add(_btnFicha);
            top.Controls.Add(_btnRefrescar);
            top.Controls.Add(_btnXlsx);
            top.Controls.Add(_btnPdf);

            _grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells };
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.MultiSelect = false;

            Controls.Add(_grid);
            Controls.Add(top);
        }

        private static long ToLong(object v)
        {
            if (v == null || v == DBNull.Value) return 0;
            long x;
            return long.TryParse(Convert.ToString(v), out x) ? x : 0;
        }

        private void LoadData()
        {
            try
            {
                int empresaId = LEGYAS.Core.EmpresaScope.EmpresaIdSafe;

                using (var db = DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain())
                {
                    LEGYAS.Comercial.ComercialBootstrap.Ensure(db);

                    var dt = db.Query(
                        "SELECT O.Id, O.Fecha, O.Tipo, O.Estado, O.Total, O.Margen, O.FacturaId, " +
                        "V.Matricula, V.Marca, V.Modelo, O.ClienteId " +
                        "FROM (V_Operaciones O LEFT JOIN V_Vehiculos V ON V.Id = O.VehiculoId AND V.EmpresaId=?) " +
                        "WHERE O.EmpresaId=? ORDER BY O.Id DESC",
                        AccessDb.P("@p1", empresaId),
                        AccessDb.P("@p2", empresaId)
                    );

                    _grid.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Operaciones", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        long GetSelectedId()
        {
            if (_grid.CurrentRow == null) return 0;
            return ToLong(_grid.CurrentRow.Cells["Id"].Value);
        }

        private void AbrirEditor(long opId)
        {
            using (var f = new ComercialOperacionEditorForm(opId))
                f.ShowDialog(this);

            LoadData();
        }

        private void FacturarSeleccionada()
        {
            var id = GetSelectedId();
            if (id <= 0) return;

            using (var f = new ComercialOperacionEditorForm(id, facturarDirecto: true))
                f.ShowDialog(this);

            LoadData();
        }

        private void EmitirDocumento()
        {
            var id = GetSelectedId();
            if (id <= 0) return;

            int empresaId = LEGYAS.Core.EmpresaScope.EmpresaIdSafe;
            if (empresaId <= 0)
            {
                MessageBox.Show(this, "Selecciona una empresa.", "Documento", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                var ruta = LEGYAS.Clientes.Comercial.ComercialOperacionReportService.EmitirDocumentoOperacionPdf(id, empresaId);
                AbrirFichero(ruta);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Documento", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void EmitirFichaContable()
        {
            var id = GetSelectedId();
            if (id <= 0) return;

            int empresaId = LEGYAS.Core.EmpresaScope.EmpresaIdSafe;
            if (empresaId <= 0)
            {
                MessageBox.Show(this, "Selecciona una empresa.", "Ficha contable", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                var ruta = LEGYAS.Clientes.Comercial.ComercialOperacionReportService.EmitirFichaContableOperacionPdf(id, empresaId);
                AbrirFichero(ruta);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ficha contable", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void AbrirFichero(string ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta) || !System.IO.File.Exists(ruta))
            {
                MessageBox.Show("No existe el fichero.", "Abrir", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try { Process.Start(new ProcessStartInfo { FileName = ruta, UseShellExecute = true }); }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir:\n" + ex.Message, "Abrir", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportXlsx()
        {
            var dt = _grid.DataSource as DataTable;
            if (dt == null || dt.Rows.Count == 0) return;

            using (var sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = "comercial_operaciones.xlsx" })
            {
                if (sfd.ShowDialog(this) == DialogResult.OK)
                    ExcelExport.ExportDataTableToXlsx(dt, sfd.FileName, "Operaciones");
            }
        }

        private void ExportPdf()
        {
            var dt = _grid.DataSource as DataTable;
            if (dt == null || dt.Rows.Count == 0) return;

            using (var sfd = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = "comercial_operaciones.pdf" })
            {
                if (sfd.ShowDialog(this) == DialogResult.OK)
                    PdfExport.ExportDataTableToPdf(dt, sfd.FileName, "Operaciones");
            }
        }
    }
}
