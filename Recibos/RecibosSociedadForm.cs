// NUEVO: Recibos/RecibosSociedadForm.cs
using System;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Recibos
{
    /// <summary>
    /// Pantalla VBSIR: Sociedad (Presentador/Ordenante SEPA + IBAN origen).
    /// Guarda en ParametrosService usando RecibosRemesasService.
    /// </summary>
    public sealed class RecibosSociedadForm : Form
    {
        private TextBox _txtPNif;
        private TextBox _txtPNombre;
        private TextBox _txtONif;
        private TextBox _txtONombre;
        private TextBox _txtIban;

        private Button _btnCargar;
        private Button _btnGuardar;
        private Button _btnCerrar;

        public RecibosSociedadForm()
        {
            Text = "Recibos - Sociedad (SEPA)";
            Width = 760;
            Height = 360;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();

            Load += (s, e) => Cargar();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private void BuildUi()
        {
            var p = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 7,
                Padding = new Padding(16)
            };
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            _txtPNif = new TextBox { Width = 420 };
            _txtPNombre = new TextBox { Width = 420 };
            _txtONif = new TextBox { Width = 420 };
            _txtONombre = new TextBox { Width = 420 };
            _txtIban = new TextBox { Width = 420 };

            Add(p, 0, "Presentador NIF:", _txtPNif);
            Add(p, 1, "Presentador Nombre:", _txtPNombre);
            Add(p, 2, "Ordenante NIF:", _txtONif);
            Add(p, 3, "Ordenante Nombre:", _txtONombre);
            Add(p, 4, "IBAN Origen (acreedor):", _txtIban);

            var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(16) };

            _btnCargar = new Button { Text = "Cargar", Width = 120 };
            _btnCargar.Click += (s, e) => Cargar();

            _btnGuardar = new Button { Text = "Guardar", Width = 120 };
            _btnGuardar.Click += (s, e) => Guardar();

            _btnCerrar = new Button { Text = "Cerrar", Width = 120 };
            _btnCerrar.Click += (s, e) => Close();

            bar.Controls.Add(_btnCargar);
            bar.Controls.Add(_btnGuardar);
            bar.Controls.Add(_btnCerrar);

            Controls.Add(bar);
            Controls.Add(p);
        }

        private void Add(TableLayoutPanel p, int row, string label, Control ctrl)
        {
            p.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            var lbl = new Label { Text = label, AutoSize = true, Padding = new Padding(0, 8, 0, 0) };
            p.Controls.Add(lbl, 0, row);
            p.Controls.Add(ctrl, 1, row);
        }

        private void Cargar()
        {
            if (AppState.EmpresaId <= 0)
            {
                MessageBox.Show(this, "Selecciona una empresa.", "Sociedad", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var db = OpenDbSmart())
            {
                var svc = new RecibosRemesasService(db);
                var cfg = svc.LoadConfig(AppState.EmpresaId);

                _txtPNif.Text = cfg.PresentadorNif ?? "";
                _txtPNombre.Text = cfg.PresentadorNombre ?? "";
                _txtONif.Text = cfg.OrdenanteNif ?? "";
                _txtONombre.Text = cfg.OrdenanteNombre ?? "";
                _txtIban.Text = cfg.OrigenIban ?? "";
            }
        }

        private void Guardar()
        {
            if (AppState.EmpresaId <= 0)
            {
                MessageBox.Show(this, "Selecciona una empresa.", "Sociedad", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var db = OpenDbSmart())
            {
                var svc = new RecibosRemesasService(db);

                var cfg = new SepaConfig
                {
                    PresentadorNif = _txtPNif.Text,
                    PresentadorNombre = _txtPNombre.Text,
                    OrdenanteNif = _txtONif.Text,
                    OrdenanteNombre = _txtONombre.Text,
                    OrigenIban = _txtIban.Text
                };

                try
                {
                    svc.SaveConfig(AppState.EmpresaId, cfg);
                    MessageBox.Show(this, "Guardado OK.", "Sociedad", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Guardar", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
