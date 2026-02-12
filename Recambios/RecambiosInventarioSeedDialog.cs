using System;
using System.Windows.Forms;

namespace Legyas.Recambios
{
    public sealed class RecambiosInventarioSeedDialog : Form
    {
        public sealed class Options
        {
            public int MesesSinContar { get; set; } = 6;
            public int MaxArticulos { get; set; } = 200;

            public string UbicacionFiltro { get; set; } = "";
            public string FamiliaFiltro { get; set; } = "";

            public bool SoloConStock { get; set; } = true;
            public bool OrdenarPorUbicacion { get; set; } = true;

            public string Observaciones { get; set; } = "";
        }

        private readonly bool _isRotativo;

        private NumericUpDown _numMeses, _numMax;
        private TextBox _txtUbic, _txtFam, _txtObs;
        private CheckBox _chkStock, _chkOrdenUbic;
        private Button _btnOk, _btnCancel;

        public Options Result { get; private set; }

        private RecambiosInventarioSeedDialog(bool isRotativo)
        {
            _isRotativo = isRotativo;
            Result = new Options();

            Text = isRotativo ? "Inventario ROTATIVO - Parámetros" : "Inventario GENERAL - Parámetros";
            Width = 520;
            Height = 340;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
        }

        public static bool TryShowRotativo(IWin32Window owner, out Options opt)
        {
            using (var f = new RecambiosInventarioSeedDialog(true))
            {
                if (f.ShowDialog(owner) == DialogResult.OK)
                {
                    opt = f.Result;
                    return true;
                }
            }
            opt = null;
            return false;
        }

        public static bool TryShowGeneral(IWin32Window owner, out Options opt)
        {
            using (var f = new RecambiosInventarioSeedDialog(false))
            {
                if (f.ShowDialog(owner) == DialogResult.OK)
                {
                    opt = f.Result;
                    return true;
                }
            }
            opt = null;
            return false;
        }

        private void BuildUi()
        {
            var pnl = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 8,
                Padding = new Padding(12),
                AutoSize = true
            };
            pnl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            pnl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            _numMeses = new NumericUpDown { Minimum = 1, Maximum = 60, Value = 6, Width = 120 };
            _numMax = new NumericUpDown { Minimum = 10, Maximum = 5000, Value = 200, Width = 120 };

            _txtUbic = new TextBox { Width = 260 };
            _txtFam = new TextBox { Width = 260 };
            _txtObs = new TextBox { Width = 320 };

            _chkStock = new CheckBox { Text = "Solo con stock ≠ 0", Checked = true, AutoSize = true };
            _chkOrdenUbic = new CheckBox { Text = "Ordenar por ubicación", Checked = true, AutoSize = true };

            _btnOk = new Button { Text = "Aceptar", Width = 100 };
            _btnCancel = new Button { Text = "Cancelar", Width = 100 };

            _btnOk.Click += (s, e) =>
            {
                Result.MesesSinContar = (int)_numMeses.Value;
                Result.MaxArticulos = (int)_numMax.Value;
                Result.UbicacionFiltro = (_txtUbic.Text ?? "").Trim();
                Result.FamiliaFiltro = (_txtFam.Text ?? "").Trim();
                Result.SoloConStock = _chkStock.Checked;
                Result.OrdenarPorUbicacion = _chkOrdenUbic.Checked;
                Result.Observaciones = (_txtObs.Text ?? "").Trim();

                DialogResult = DialogResult.OK;
                Close();
            };

            _btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            int r = 0;

            if (_isRotativo)
            {
                pnl.Controls.Add(new Label { Text = "Meses sin contar:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, r);
                pnl.Controls.Add(_numMeses, 1, r); r++;

                pnl.Controls.Add(new Label { Text = "Máx artículos:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, r);
                pnl.Controls.Add(_numMax, 1, r); r++;
            }

            pnl.Controls.Add(new Label { Text = "Filtro ubicación:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, r);
            pnl.Controls.Add(_txtUbic, 1, r); r++;

            pnl.Controls.Add(new Label { Text = "Filtro familia:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, r);
            pnl.Controls.Add(_txtFam, 1, r); r++;

            pnl.Controls.Add(new Label { Text = "Opciones:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, r);
            var optPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            optPanel.Controls.Add(_chkStock);
            optPanel.Controls.Add(_chkOrdenUbic);
            pnl.Controls.Add(optPanel, 1, r); r++;

            pnl.Controls.Add(new Label { Text = "Observaciones:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, r);
            pnl.Controls.Add(_txtObs, 1, r); r++;

            var btnPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
            btnPanel.Controls.Add(_btnOk);
            btnPanel.Controls.Add(_btnCancel);

            pnl.Controls.Add(new Label { Text = "", AutoSize = true }, 0, r);
            pnl.Controls.Add(btnPanel, 1, r);

            Controls.Add(pnl);
        }
    }
}
