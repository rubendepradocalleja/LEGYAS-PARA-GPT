// REEMPLAZAR ENTERO: Recibos/RecibosCarteraAvanzadaForm.cs
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Tools.Export;
using LEGYAS.UI;

namespace LEGYAS.Recibos
{
    public partial class RecibosCarteraAvanzadaForm : Form
    {
        private DateTimePicker _dtDesde;
        private DateTimePicker _dtHasta;
        private ComboBox _cboEstado;
        private TextBox _txtCliente;
        private CheckBox _chkSoloDomic;
        private CheckBox _chkIncluirArchivado;

        private Button _btnBuscar;
        private Button _btnExport;

        private TabControl _tabs;
        private DataGridView _gridDetalle;
        private DataGridView _gridVto;

        public RecibosCarteraAvanzadaForm()
        {
            Text = "Recibos - Cartera avanzada";
            Width = 1320;
            Height = 760;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Preset();
            Buscar();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 52,
                AutoScroll = true,
                WrapContents = false,
                Padding = new Padding(8)
            };

            _dtDesde = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };
            _dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };

            _cboEstado = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboEstado.Items.Add("TODOS");
            _cboEstado.Items.Add("PENDIENTE");
            _cboEstado.Items.Add("EMITIDO");
            _cboEstado.Items.Add("REMESADO");
            _cboEstado.Items.Add("COBRADO");
            _cboEstado.Items.Add("IMPAGADO");
            _cboEstado.Items.Add("ANULADO");
            _cboEstado.SelectedIndex = 0;

            _txtCliente = new TextBox { Width = 220 };
            _chkSoloDomic = new CheckBox { Text = "Solo domiciliados", AutoSize = true };
            _chkIncluirArchivado = new CheckBox { Text = "Incluir archivados", AutoSize = true };

            _btnBuscar = new Button { Text = "Buscar", Width = 100 };
            _btnBuscar.Click += (s, e) => Buscar();

            _btnExport = new Button { Text = "Export PDF", Width = 110 };
            _btnExport.Click += (s, e) =>
            {
                var g = _tabs.SelectedIndex == 1 ? _gridVto : _gridDetalle;
                ExportUi.ExportGridToPdf(this, g, "Recibos - Cartera avanzada", "recibos_cartera_avanzada", "RECIBOS.CARTERA.ADV", $"EmpresaId={AppState.EmpresaId}");
            };

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(10, 8, 0, 0) });
            top.Controls.Add(_dtHasta);

            top.Controls.Add(new Label { Text = "Estado:", AutoSize = true, Padding = new Padding(10, 8, 0, 0) });
            top.Controls.Add(_cboEstado);

            top.Controls.Add(new Label { Text = "Cliente contiene:", AutoSize = true, Padding = new Padding(10, 8, 0, 0) });
            top.Controls.Add(_txtCliente);

            top.Controls.Add(_chkSoloDomic);
            top.Controls.Add(_chkIncluirArchivado);
            top.Controls.Add(_btnBuscar);
            top.Controls.Add(_btnExport);

            _tabs = new TabControl { Dock = DockStyle.Fill };

            _gridDetalle = NewGrid("RECIBOS.CARTERA.ADV.DETALLE");
            _gridVto = NewGrid("RECIBOS.CARTERA.ADV.VTO");

            var tp1 = new TabPage("Detalle");
            tp1.Controls.Add(_gridDetalle);

            var tp2 = new TabPage("Agrupado por vencimiento");
            tp2.Controls.Add(_gridVto);

            _tabs.TabPages.Add(tp1);
            _tabs.TabPages.Add(tp2);

            Controls.Add(_tabs);
            Controls.Add(top);
        }

        private DataGridView NewGrid(string layoutKey)
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };

            ExportUi.AttachLayoutMenu(g, layoutKey);
            return g;
        }

        private void Preset()
        {
            var today = DateTime.Today;
            _dtDesde.Value = new DateTime(today.Year, today.Month, 1).AddMonths(-2);
            _dtHasta.Value = today.AddMonths(2);
        }

        private void Buscar()
        {
            var empresaId = AppState.EmpresaId;
            if (empresaId <= 0)
            {
                _gridDetalle.DataSource = null;
                _gridVto.DataSource = null;
                return;
            }

            using (var db = OpenDbSmart())
            {
                RecibosBootstrap.Ensure(db);

                var d1 = _dtDesde.Value.Date;
                var d2 = _dtHasta.Value.Date.AddDays(1).AddSeconds(-1);

                var estado = (Convert.ToString(_cboEstado.SelectedItem) ?? "TODOS").Trim().ToUpperInvariant();
                var cliente = (_txtCliente.Text ?? "").Trim();
                var soloDomic = _chkSoloDomic.Checked;
                var incluirArchivado = _chkIncluirArchivado.Checked;

                _gridDetalle.DataSource = QueryDetalle(db, empresaId, d1, d2, estado, cliente, soloDomic, incluirArchivado);
                _gridVto.DataSource = QueryAgrupadoVto(db, empresaId, d1, d2, estado, cliente, soloDomic, incluirArchivado);
            }
        }

        private static DataTable QueryDetalle(AccessDb db, int empresaId, DateTime d1, DateTime d2, string estado, string cliente, bool soloDomic, bool incluirArchivado)
        {
            var where = "EmpresaId=? AND FechaVencimiento>=? AND FechaVencimiento<=?";
            var ps = new System.Collections.Generic.List<System.Data.OleDb.OleDbParameter>
            {
                AccessDb.P("@e", empresaId),
                AccessDb.P("@d1", d1),
                AccessDb.P("@d2", d2)
            };

            if (!string.IsNullOrWhiteSpace(estado) && estado != "TODOS")
            {
                where += " AND UCASE(Nz(Estado,''))=?";
                ps.Add(AccessDb.P("@st", estado));
            }

            if (!string.IsNullOrWhiteSpace(cliente))
            {
                where += " AND Cliente LIKE ?";
                ps.Add(AccessDb.P("@cli", "%" + cliente + "%"));
            }

            if (soloDomic)
            {
                where += " AND Domiciliado=TRUE";
            }

            if (!incluirArchivado)
            {
                where += " AND (Archivado=FALSE OR Archivado IS NULL)";
            }

            return db.Query(
                "SELECT Id, FechaEmision, FechaVencimiento, Serie, Numero, Cliente, Importe, Estado, Banco, BancoId, MandatoId, RemesaId, FechaRemesa, FechaCobro, FechaImpago, MotivoImpago, PreAsientoId, AsientoId, Archivado " +
                "FROM REC_Recibos WHERE " + where + " ORDER BY FechaVencimiento DESC, Id DESC",
                ps.ToArray()
            );
        }

        private static DataTable QueryAgrupadoVto(AccessDb db, int empresaId, DateTime d1, DateTime d2, string estado, string cliente, bool soloDomic, bool incluirArchivado)
        {
            var where = "EmpresaId=? AND FechaVencimiento>=? AND FechaVencimiento<=?";
            var ps = new System.Collections.Generic.List<System.Data.OleDb.OleDbParameter>
            {
                AccessDb.P("@e", empresaId),
                AccessDb.P("@d1", d1),
                AccessDb.P("@d2", d2)
            };

            if (!string.IsNullOrWhiteSpace(estado) && estado != "TODOS")
            {
                where += " AND UCASE(Nz(Estado,''))=?";
                ps.Add(AccessDb.P("@st", estado));
            }

            if (!string.IsNullOrWhiteSpace(cliente))
            {
                where += " AND Cliente LIKE ?";
                ps.Add(AccessDb.P("@cli", "%" + cliente + "%"));
            }

            if (soloDomic)
            {
                where += " AND Domiciliado=TRUE";
            }

            if (!incluirArchivado)
            {
                where += " AND (Archivado=FALSE OR Archivado IS NULL)";
            }

            return db.Query(
                "SELECT DateValue([FechaVencimiento]) AS Vencimiento, " +
                "Nz(Banco,'') AS Banco, IIF(Domiciliado=TRUE,'SI','NO') AS Domiciliado, Nz(Estado,'') AS Estado, " +
                "COUNT(Id) AS Recibos, SUM(Nz(Importe,0)) AS TotalImporte " +
                "FROM REC_Recibos WHERE " + where + " " +
                "GROUP BY DateValue([FechaVencimiento]), Nz(Banco,''), IIF(Domiciliado=TRUE,'SI','NO'), Nz(Estado,'') " +
                "ORDER BY DateValue([FechaVencimiento]) DESC, Nz(Banco,'')",
                ps.ToArray()
            );
        }
    }
}
