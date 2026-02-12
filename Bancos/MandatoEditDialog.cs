// Archivo: Bancos/MandatoEditDialog.cs
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Bancos
{
    public sealed class MandatoEditDialog : Form
    {
        private readonly AccessDb _db;
        private readonly int _empresaId;

        private readonly TextBox _txtCliente = new TextBox();
        private readonly ComboBox _cboBanco = new ComboBox();
        private readonly TextBox _txtIban = new TextBox();
        private readonly TextBox _txtTitular = new TextBox();
        private readonly TextBox _txtNif = new TextBox();
        private readonly DateTimePicker _dtFirma = new DateTimePicker { Format = DateTimePickerFormat.Short };
        private readonly TextBox _txtRef = new TextBox();
        private readonly CheckBox _chkActivo = new CheckBox { Text = "Activo" };

        private readonly Button _btnOk = new Button { Text = "Guardar", DialogResult = DialogResult.OK };
        private readonly Button _btnCancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel };

        public string Cliente { get { return (_txtCliente.Text ?? "").Trim(); } }
        public long BancoId
        {
            get
            {
                if (_cboBanco.SelectedValue is long) return (long)_cboBanco.SelectedValue;
                if (_cboBanco.SelectedValue is int) return (int)_cboBanco.SelectedValue;
                return 0;
            }
        }
        public string IBAN { get { return (_txtIban.Text ?? "").Trim(); } }
        public string Titular { get { return (_txtTitular.Text ?? "").Trim(); } }
        public string NIF { get { return (_txtNif.Text ?? "").Trim(); } }
        public DateTime? FechaFirma { get { return _dtFirma.Value; } }
        public string RefMandato { get { return (_txtRef.Text ?? "").Trim(); } }
        public bool Activo { get { return _chkActivo.Checked; } }

        public MandatoEditDialog(
            AccessDb db, int empresaId, string titulo,
            string cliente = "",
            long bancoId = 0,
            string iban = "",
            string titular = "",
            string nif = "",
            DateTime? fechaFirma = null,
            string refMandato = "",
            bool activo = true)
        {
            _db = db;
            _empresaId = empresaId;

            Text = titulo;
            Width = 640;
            Height = 380;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            _txtCliente.Text = cliente ?? "";
            _txtIban.Text = iban ?? "";
            _txtTitular.Text = titular ?? "";
            _txtNif.Text = nif ?? "";
            _txtRef.Text = refMandato ?? "";
            _chkActivo.Checked = activo;

            if (fechaFirma.HasValue) _dtFirma.Value = fechaFirma.Value;

            LoadBancos(bancoId);

            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 8,
                Padding = new Padding(10)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            AddRow(grid, 0, "Cliente", _txtCliente);
            AddRow(grid, 1, "Banco", _cboBanco);
            AddRow(grid, 2, "IBAN", _txtIban);
            AddRow(grid, 3, "Titular", _txtTitular);
            AddRow(grid, 4, "NIF", _txtNif);
            AddRow(grid, 5, "Fecha firma", _dtFirma);
            AddRow(grid, 6, "Ref. mandato", _txtRef);
            grid.Controls.Add(_chkActivo, 1, 7);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft };
            buttons.Controls.Add(_btnOk);
            buttons.Controls.Add(_btnCancel);

            _btnOk.Click += delegate
            {
                if (string.IsNullOrWhiteSpace(Cliente))
                {
                    MessageBox.Show("Cliente obligatorio.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.None;
                    return;
                }
                if (BancoId <= 0)
                {
                    MessageBox.Show("Banco obligatorio.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.None;
                    return;
                }
                var ibanNorm = BancosService.NormalizeIban(IBAN);
                if (ibanNorm.Length < 10)
                {
                    MessageBox.Show("IBAN inválido.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.None;
                    return;
                }
            };

            Controls.Add(grid);
            Controls.Add(buttons);

            AcceptButton = _btnOk;
            CancelButton = _btnCancel;
        }

        private void LoadBancos(long bancoId)
        {
            var svc = new BancosService(_db);
            var dt = svc.ListBancos(_empresaId, "");

            _cboBanco.DisplayMember = dt.Columns.Contains("Nombre") ? "Nombre" : dt.Columns[0].ColumnName;
            _cboBanco.ValueMember = dt.Columns.Contains("Id") ? "Id" : dt.Columns[0].ColumnName;
            _cboBanco.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboBanco.DataSource = dt;

            if (bancoId > 0)
            {
                try { _cboBanco.SelectedValue = bancoId; } catch { }
            }
            else if (dt.Rows.Count > 0)
            {
                _cboBanco.SelectedIndex = 0;
            }
        }

        private static void AddRow(TableLayoutPanel grid, int row, string label, Control input)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            var lbl = new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left };
            input.Dock = DockStyle.Fill;
            grid.Controls.Add(lbl, 0, row);
            grid.Controls.Add(input, 1, row);
        }
    }
}
