// Archivo: Bancos/BancosHubForm.cs
using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Bancos;
using LEGYAS.Data;

namespace LEGYAS.UI
{
    public sealed class BancosHubForm : Form
    {
        private TabControl _tabs;

        // Bancos
        private TextBox _txtFiltroBanco;
        private DataGridView _gridBancos;
        private TextBox _txtBCod, _txtBNom, _txtBBic, _txtBNotas;
        private Button _btnBNuevo, _btnBGuardar, _btnBRefrescar;

        // Mandatos
        private TextBox _txtFiltroCliente;
        private DataGridView _gridMandatos;
        private ComboBox _cboBanco;
        private TextBox _txtMCliente, _txtMIban, _txtMTitular, _txtMNif, _txtMRef;
        private DateTimePicker _dtMFirma;
        private CheckBox _chkMActivo;
        private Button _btnMNuevo, _btnMGuardar, _btnMDesactivar, _btnMRefrescar;

        private long _bancoIdSel = 0;
        private long _mandatoIdSel = 0;

        private int EmpresaIdSafe => (AppState.EmpresaId > 0) ? AppState.EmpresaId : 0;

        public BancosHubForm()
        {
            Text = "Bancos y Mandatos";
            Width = 1200;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            LoadAll();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private void BuildUi()
        {
            _tabs = new TabControl { Dock = DockStyle.Fill };

            _tabs.TabPages.Add(BuildTabBancos());
            _tabs.TabPages.Add(BuildTabMandatos());

            Controls.Add(_tabs);
        }

        private TabPage BuildTabBancos()
        {
            var tab = new TabPage("Bancos");

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, AutoScroll = true, WrapContents = false };
            _txtFiltroBanco = new TextBox { Width = 260 };
            _btnBRefrescar = new Button { Text = "Buscar", Width = 90 };
            _btnBRefrescar.Click += (s, e) => LoadBancos();

            _btnBNuevo = new Button { Text = "Nuevo", Width = 90 };
            _btnBNuevo.Click += (s, e) => ClearBancoEditor();

            _btnBGuardar = new Button { Text = "Guardar", Width = 90 };
            _btnBGuardar.Click += (s, e) => SaveBanco();

            top.Controls.Add(new Label { Text = "Filtro:", AutoSize = true, Padding = new Padding(6, 10, 0, 0) });
            top.Controls.Add(_txtFiltroBanco);
            top.Controls.Add(_btnBRefrescar);
            top.Controls.Add(_btnBNuevo);
            top.Controls.Add(_btnBGuardar);

            _gridBancos = new DataGridView
            {
                Dock = DockStyle.Left,
                Width = 640,
                ReadOnly = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };
            _gridBancos.SelectionChanged += (s, e) => OnBancoSelected();

            var editor = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };

            var f = new TableLayoutPanel { Dock = DockStyle.Top, Height = 240, ColumnCount = 2, RowCount = 8 };
            f.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            f.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            _txtBCod = new TextBox();
            _txtBNom = new TextBox();
            _txtBBic = new TextBox();
            _txtBNotas = new TextBox { Multiline = true, Height = 90, ScrollBars = ScrollBars.Vertical };

            AddRow(f, 0, "Código", _txtBCod);
            AddRow(f, 1, "Nombre", _txtBNom);
            AddRow(f, 2, "BIC", _txtBBic);
            AddRow(f, 3, "Notas", _txtBNotas);

            editor.Controls.Add(f);

            tab.Controls.Add(editor);
            tab.Controls.Add(_gridBancos);
            tab.Controls.Add(top);
            return tab;
        }

        private TabPage BuildTabMandatos()
        {
            var tab = new TabPage("Mandatos");

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, AutoScroll = true, WrapContents = false };
            _txtFiltroCliente = new TextBox { Width = 260 };
            _btnMRefrescar = new Button { Text = "Buscar", Width = 90 };
            _btnMRefrescar.Click += (s, e) => LoadMandatos();

            _btnMNuevo = new Button { Text = "Nuevo", Width = 90 };
            _btnMNuevo.Click += (s, e) => ClearMandatoEditor();

            _btnMGuardar = new Button { Text = "Guardar", Width = 90 };
            _btnMGuardar.Click += (s, e) => SaveMandato();

            _btnMDesactivar = new Button { Text = "Activar/Desactivar", Width = 140 };
            _btnMDesactivar.Click += (s, e) => ToggleMandato();

            top.Controls.Add(new Label { Text = "Cliente:", AutoSize = true, Padding = new Padding(6, 10, 0, 0) });
            top.Controls.Add(_txtFiltroCliente);
            top.Controls.Add(_btnMRefrescar);
            top.Controls.Add(_btnMNuevo);
            top.Controls.Add(_btnMGuardar);
            top.Controls.Add(_btnMDesactivar);

            _gridMandatos = new DataGridView
            {
                Dock = DockStyle.Left,
                Width = 820,
                ReadOnly = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };
            _gridMandatos.SelectionChanged += (s, e) => OnMandatoSelected();

            var editor = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };

            _cboBanco = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _txtMCliente = new TextBox();
            _txtMIban = new TextBox();
            _txtMTitular = new TextBox();
            _txtMNif = new TextBox();
            _txtMRef = new TextBox();
            _dtMFirma = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            _chkMActivo = new CheckBox { Text = "Activo", Checked = true, AutoSize = true };

            var f = new TableLayoutPanel { Dock = DockStyle.Top, Height = 330, ColumnCount = 2, RowCount = 9 };
            f.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            f.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            AddRow(f, 0, "Cliente", _txtMCliente);
            AddRow(f, 1, "Banco", _cboBanco);
            AddRow(f, 2, "IBAN", _txtMIban);
            AddRow(f, 3, "Titular", _txtMTitular);
            AddRow(f, 4, "NIF", _txtMNif);
            AddRow(f, 5, "Fecha firma", _dtMFirma);
            AddRow(f, 6, "Ref mandato", _txtMRef);
            AddRow(f, 7, "", _chkMActivo);

            editor.Controls.Add(f);

            tab.Controls.Add(editor);
            tab.Controls.Add(_gridMandatos);
            tab.Controls.Add(top);
            return tab;
        }

        private void LoadAll()
        {
            LoadBancos();
            LoadBancosCombo();
            LoadMandatos();
        }

        private void LoadBancos()
        {
            using (var db = OpenDbSmart())
            {
                var svc = new BancosService(db);
                _gridBancos.DataSource = svc.ListBancos(_txtFiltroBanco.Text);
            }
        }

        private void LoadBancosCombo()
        {
            using (var db = OpenDbSmart())
            {
                var svc = new BancosService(db);
                var dt = svc.ListBancos("");
                _cboBanco.DataSource = dt;
                _cboBanco.DisplayMember = "Nombre";
                _cboBanco.ValueMember = "Id";
            }
        }

        private void LoadMandatos()
        {
            if (EmpresaIdSafe <= 0) return;

            using (var db = OpenDbSmart())
            {
                var svc = new BancosService(db);
                _gridMandatos.DataSource = svc.ListMandatos(EmpresaIdSafe, _txtFiltroCliente.Text, soloActivos: false);
            }
        }

        private void OnBancoSelected()
        {
            if (_gridBancos.SelectedRows.Count == 0) return;
            var r = _gridBancos.SelectedRows[0];
            _bancoIdSel = SafeLong(r.Cells["Id"]?.Value);

            _txtBCod.Text = Convert.ToString(r.Cells["Codigo"]?.Value) ?? "";
            _txtBNom.Text = Convert.ToString(r.Cells["Nombre"]?.Value) ?? "";
            _txtBBic.Text = Convert.ToString(r.Cells["BIC"]?.Value) ?? "";
            _txtBNotas.Text = Convert.ToString(r.Cells["Notas"]?.Value) ?? "";
        }

        private void OnMandatoSelected()
        {
            if (_gridMandatos.SelectedRows.Count == 0) return;
            var r = _gridMandatos.SelectedRows[0];
            _mandatoIdSel = SafeLong(r.Cells["Id"]?.Value);

            _txtMCliente.Text = Convert.ToString(r.Cells["Cliente"]?.Value) ?? "";
            _txtMIban.Text = Convert.ToString(r.Cells["IBAN"]?.Value) ?? "";
            _txtMTitular.Text = Convert.ToString(r.Cells["Titular"]?.Value) ?? "";
            _txtMNif.Text = Convert.ToString(r.Cells["NIF"]?.Value) ?? "";
            _txtMRef.Text = Convert.ToString(r.Cells["RefMandato"]?.Value) ?? "";
            _chkMActivo.Checked = SafeBool(r.Cells["Activo"]?.Value, true);

            var bancoId = SafeLong(r.Cells["BancoId"]?.Value);
            if (bancoId > 0) _cboBanco.SelectedValue = bancoId;

            var ff = r.Cells["FechaFirma"]?.Value;
            if (ff != null && ff != DBNull.Value && DateTime.TryParse(Convert.ToString(ff), out var d))
                _dtMFirma.Value = d;
        }

        private void ClearBancoEditor()
        {
            _bancoIdSel = 0;
            _txtBCod.Text = "";
            _txtBNom.Text = "";
            _txtBBic.Text = "";
            _txtBNotas.Text = "";
        }

        private void SaveBanco()
        {
            using (var db = OpenDbSmart())
            {
                var svc = new BancosService(db);
                _bancoIdSel = svc.UpsertBanco(_bancoIdSel, _txtBCod.Text, _txtBNom.Text, _txtBBic.Text, _txtBNotas.Text);
            }
            LoadBancos();
            LoadBancosCombo();
        }

        private void ClearMandatoEditor()
        {
            _mandatoIdSel = 0;
            _txtMCliente.Text = "";
            _txtMIban.Text = "";
            _txtMTitular.Text = "";
            _txtMNif.Text = "";
            _txtMRef.Text = "";
            _dtMFirma.Value = DateTime.Today;
            _chkMActivo.Checked = true;
        }

        private void SaveMandato()
        {
            if (EmpresaIdSafe <= 0)
            {
                MessageBox.Show(this, "Empresa activa inválida.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            long bancoId = 0;
            try { bancoId = Convert.ToInt64(_cboBanco.SelectedValue); } catch { bancoId = 0; }

            using (var db = OpenDbSmart())
            {
                var svc = new BancosService(db);
                _mandatoIdSel = svc.UpsertMandato(
                    _mandatoIdSel,
                    EmpresaIdSafe,
                    _txtMCliente.Text,
                    bancoId,
                    _txtMIban.Text,
                    _txtMTitular.Text,
                    _txtMNif.Text,
                    _dtMFirma.Value,
                    _txtMRef.Text,
                    _chkMActivo.Checked
                );
            }

            LoadMandatos();
        }

        private void ToggleMandato()
        {
            if (_mandatoIdSel <= 0) return;
            using (var db = OpenDbSmart())
            {
                var svc = new BancosService(db);
                svc.SetMandatoActivo(_mandatoIdSel, !_chkMActivo.Checked);
            }
            LoadMandatos();
        }

        private static void AddRow(TableLayoutPanel f, int row, string label, Control ctrl)
        {
            if (f.RowStyles.Count < f.RowCount)
                f.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

            var lab = new Label { Text = label, AutoSize = true, Padding = new Padding(0, 8, 0, 0) };
            f.Controls.Add(lab, 0, row);

            ctrl.Dock = DockStyle.Fill;
            f.Controls.Add(ctrl, 1, row);
        }

        private static long SafeLong(object v)
        {
            try
            {
                if (v == null || v == DBNull.Value) return 0;
                return long.TryParse(Convert.ToString(v), out var x) ? x : 0;
            }
            catch { return 0; }
        }

        private static bool SafeBool(object v, bool def)
        {
            try
            {
                if (v == null || v == DBNull.Value) return def;
                if (v is bool b) return b;
                var s = (Convert.ToString(v) ?? "").Trim();
                if (s == "1" || s.Equals("TRUE", StringComparison.OrdinalIgnoreCase)) return true;
                if (s == "0" || s.Equals("FALSE", StringComparison.OrdinalIgnoreCase)) return false;
                return def;
            }
            catch { return def; }
        }
    }
}
