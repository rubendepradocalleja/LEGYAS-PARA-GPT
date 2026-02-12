using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class InicioForm : Form
    {
        private const string MDB = "SAMOA.MDB";

        private int _empresaId;
        private string _empresaCodigo;
        private string _empresaNombre;

        public InicioForm()
        {
            InitializeComponent();

            btnRefrescar.Click += (s, e) => Refrescar();

            // UX: doble click copia ruta (o abre documento)
            dgvPendientes.CellDoubleClick += (s, e) => TryCopiarRuta(dgvPendientes, "RUTA_CARPETA");
            dgvAgenda.CellDoubleClick += (s, e) => TryCopiarRuta(dgvAgenda, "RUTA_CARPETA");
            dgvDocs.CellDoubleClick += (s, e) => TryAbrirDocumento();

            Shown += (s, e) => Refrescar();
        }

        public void SetEmpresa(int empresaId, string empresaCodigo, string empresaNombre)
        {
            _empresaId = empresaId;
            _empresaCodigo = empresaCodigo ?? "";
            _empresaNombre = empresaNombre ?? "";
            lblEmpresa.Text = (_empresaId <= 0) ? "Empresa: (no seleccionada)" : $"Empresa: {_empresaId} - {_empresaNombre}";
        }

        public void Refrescar()
        {
            if (_empresaId <= 0)
            {
                BindInfo(dgvPendientes, "Selecciona una empresa para ver Pendientes.");
                BindInfo(dgvAgenda, "Selecciona una empresa para ver Agenda.");
                BindInfo(dgvFacturas, "Selecciona una empresa para ver Facturas recientes.");
                BindInfo(dgvDocs, "Selecciona una empresa para ver Documentos recientes.");
                lblPendientesInfo.Text = "â";
                lblAgendaInfo.Text = "â";
                lblFacturasInfo.Text = "â";
                lblDocsInfo.Text = "â";
                return;
            }

            CargarPendientes();
            CargarAgenda();
            CargarFacturas();
            CargarDocumentos();
        }

        private void CargarPendientes()
        {
            try
            {
                // Nota: si tus tablas/campos cambian, ajusta SOLO esta query.
                var dt = DbHelper.ExecuteQuery(MDB,
                    "SELECT TOP 200 CODIGO, CLIENTE, ASUNTO, ESTADO, FECHA_PROXIMA, PROXIMA_ACTUAC, RUTA_CARPETA " +
                    "FROM PENDIENTES WHERE EMPRESA_ID=? ORDER BY FECHA_PROXIMA ASC",
                    new System.Data.OleDb.OleDbParameter("@p1", _empresaId));

                dgvPendientes.DataSource = dt;
                lblPendientesInfo.Text = $"{dt.Rows.Count} items";
            }
            catch (Exception ex)
            {
                BindError(dgvPendientes, "Pendientes: " + ex.Message);
                lblPendientesInfo.Text = "ERROR";
            }
        }

        private void CargarAgenda()
        {
            try
            {
                var dt = DbHelper.ExecuteQuery(MDB,
                    "SELECT TOP 200 CODIGO, CLIENTE, ASUNTO, ESTADO, FECHA_PROXIMA, PROXIMA_ACTUAC, RUTA_CARPETA " +
                    "FROM AGENDA WHERE EMPRESA_ID=? ORDER BY FECHA_PROXIMA ASC",
                    new System.Data.OleDb.OleDbParameter("@p1", _empresaId));

                dgvAgenda.DataSource = dt;
                lblAgendaInfo.Text = $"{dt.Rows.Count} items";
            }
            catch (Exception ex)
            {
                BindError(dgvAgenda, "Agenda: " + ex.Message);
                lblAgendaInfo.Text = "ERROR";
            }
        }

        // InicioForm.cs (REEMPLAZAR ENTERO CargarFacturas)
        private void CargarFacturas()
        {
            try
            {
                using (var db = LEGYAS.Data.DbSession.IsReady ? LEGYAS.Data.DbSession.OpenDb() : LEGYAS.Data.AccessDb.OpenMain())
                {
                    LEGYAS.Facturacion.FacturacionBootstrap.Ensure(db);

                    var dt = db.Query(
                        "SELECT TOP 50 Id, Numero, Fecha, Serie, Cliente, Base, Iva, Total, Estado " +
                        "FROM FAC_Facturas WHERE EmpresaId=? ORDER BY Fecha DESC, Id DESC",
                        LEGYAS.Data.AccessDb.P("@p1", _empresaId)
                    );

                    dgvFacturas.DataSource = dt;
                    lblFacturasInfo.Text = $"{dt.Rows.Count} recientes";
                }
            }
            catch (Exception ex)
            {
                BindError(dgvFacturas, "Facturas: " + ex.Message);
                lblFacturasInfo.Text = "ERROR";
            }
        }


        private void CargarDocumentos()
        {
            try
            {
                var dt = DbHelper.ExecuteQuery(MDB,
                    "SELECT TOP 50 EXPEDIENTE_ID, NOMBRE, TIPO, RUTA_FICHERO, FECHA_ALTA " +
                    "FROM DOCUMENTOS WHERE EMPRESA_ID=? ORDER BY FECHA_ALTA DESC",
                    new System.Data.OleDb.OleDbParameter("@p1", _empresaId));

                dgvDocs.DataSource = dt;
                lblDocsInfo.Text = $"{dt.Rows.Count} recientes";
            }
            catch (Exception ex)
            {
                BindError(dgvDocs, "Documentos: " + ex.Message);
                lblDocsInfo.Text = "ERROR";
            }
        }

        private void TryCopiarRuta(DataGridView dgv, string colName)
        {
            try
            {
                if (dgv.CurrentRow == null) return;
                if (!dgv.Columns.Contains(colName)) return;
                var ruta = Convert.ToString(dgv.CurrentRow.Cells[colName].Value);
                if (string.IsNullOrWhiteSpace(ruta)) return;

                Clipboard.SetText(ruta);
                MessageBox.Show("Ruta copiada:\r\n" + ruta, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch { }
        }

        private void TryAbrirDocumento()
        {
            try
            {
                if (dgvDocs.CurrentRow == null) return;
                if (!dgvDocs.Columns.Contains("RUTA_FICHERO")) return;

                var ruta = Convert.ToString(dgvDocs.CurrentRow.Cells["RUTA_FICHERO"].Value);
                if (string.IsNullOrWhiteSpace(ruta)) return;

                if (System.IO.File.Exists(ruta))
                {
                    System.Diagnostics.Process.Start(ruta);
                }
                else
                {
                    Clipboard.SetText(ruta);
                    MessageBox.Show("No existe el fichero.\r\nRuta copiada:\r\n" + ruta, "LEGYAS",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Abrir documento", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ---------------- helpers de binding ----------------
        private static void BindError(DataGridView dgv, string msg)
        {
            var dt = new DataTable();
            dt.Columns.Add("ERROR", typeof(string));
            var r = dt.NewRow();
            r["ERROR"] = msg;
            dt.Rows.Add(r);
            dgv.DataSource = dt;
        }

        private static void BindInfo(DataGridView dgv, string msg)
        {
            var dt = new DataTable();
            dt.Columns.Add("INFO", typeof(string));
            var r = dt.NewRow();
            r["INFO"] = msg;
            dt.Rows.Add(r);
            dgv.DataSource = dt;
        }
    }
}
