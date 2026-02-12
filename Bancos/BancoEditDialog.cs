// Archivo: Bancos/BancoEditDialog.cs
using System;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Bancos
{
    public sealed class BancoEditDialog : Form
    {
        private readonly TextBox _txtCodigo = new TextBox();
        private readonly TextBox _txtNombre = new TextBox();
        private readonly TextBox _txtIban = new TextBox();
        private readonly TextBox _txtBic = new TextBox();
        private readonly TextBox _txtCuenta = new TextBox();
        private readonly CheckBox _chkActivo = new CheckBox { Text = "Activo" };

        private readonly Button _btnOk = new Button { Text = "Guardar", DialogResult = DialogResult.OK };
        private readonly Button _btnCancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel };

        public string Codigo => _txtCodigo.Text.Trim();
        public string Nombre => _txtNombre.Text.Trim();
        public string Iban => _txtIban.Text.Trim();
        public string Bic => _txtBic.Text.Trim();
        public string CuentaContable => _txtCuenta.Text.Trim();
        public bool Activo => _chkActivo.Checked;

        public BancoEditDialog(string titulo, string codigo = "", string nombre = "", string iban = "", string bic = "", string cuenta = "", bool activo = true)
        {
            Text = titulo;
            Width = 520;
            Height = 320;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            _txtCodigo.Text = codigo ?? "";
            _txtNombre.Text = nombre ?? "";
            _txtIban.Text = iban ?? "";
            _txtBic.Text = bic ?? "";
            _txtCuenta.Text = cuenta ?? "";
            _chkActivo.Checked = activo;

            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 7,
                Padding = new Padding(10),
                AutoSize = true
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            AddRow(grid, 0, "Código", _txtCodigo);
            AddRow(grid, 1, "Nombre", _txtNombre);
            AddRow(grid, 2, "IBAN", _txtIban);
            AddRow(grid, 3, "BIC", _txtBic);
            AddRow(grid, 4, "Cuenta contable", _txtCuenta);
            grid.Controls.Add(_chkActivo, 1, 5);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft };
            buttons.Controls.Add(_btnOk);
            buttons.Controls.Add(_btnCancel);

            _btnOk.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(Codigo) || string.IsNullOrWhiteSpace(Nombre))
                {
                    MessageBox.Show("Código y Nombre son obligatorios.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.None;
                    return;
                }

                var ibanNorm = BancosService.NormalizeIban(Iban);
                var bicNorm = BancosService.NormalizeBic(Bic);

                if (!string.IsNullOrWhiteSpace(ibanNorm) && !BancosService.IsValidIban(ibanNorm))
                {
                    MessageBox.Show("IBAN inválido.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.None;
                    return;
                }
                if (!BancosService.IsValidBic(bicNorm))
                {
                    MessageBox.Show("BIC inválido (8 u 11 caracteres).", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.None;
                    return;
                }
            };

            Controls.Add(grid);
            Controls.Add(buttons);

            AcceptButton = _btnOk;
            CancelButton = _btnCancel;
        }

        private static void AddRow(TableLayoutPanel grid, int row, string label, Control input)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            var lbl = new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left };
            input.Dock = DockStyle.Fill;
            grid.Controls.Add(lbl, 0, row);
            grid.Controls.Add(input, 1, row);
        }
    }
}
