// Archivo: Recibos/RecibosRemesasForm.cs
using System;
using System.Windows.Forms;
using LEGYAS.Forms;

namespace LEGYAS.Recibos
{
    public partial class RecibosRemesasForm : Form
    {
        private Button _btnWizard;
        private Button _btnParametros;
        private Button _btnCerrar;

        public RecibosRemesasForm()
        {
            Text = "Recibos - Remesas SEPA";
            Width = 620;
            Height = 220;
            StartPosition = FormStartPosition.CenterParent;
            BuildUi();
        }

        private int EmpresaId { get { return AppState.EmpresaId; } }

        private void BuildUi()
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(12)
            };
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 10));

            var lbl = new Label
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                Text = "Acceso directo al circuito definitivo de Remesas SEPA (pain.008).\r\n\r\n" +
                       "1) Configura Parámetros SEPA\r\n" +
                       "2) Genera y registra la remesa desde el Wizard."
            };

            var btns = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };

            _btnWizard = new Button { Text = "Abrir Wizard pain.008", Width = 180 };
            _btnParametros = new Button { Text = "Parámetros SEPA", Width = 140 };
            _btnCerrar = new Button { Text = "Cerrar", Width = 100 };

            _btnWizard.Click += (s, e) =>
            {
                if (EmpresaId <= 0)
                {
                    MessageBox.Show("Selecciona una empresa antes de generar remesas.", "Remesas", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (var f = new RecibosRemesasWizardForm())
                    f.ShowDialog(this);
            };

            _btnParametros.Click += (s, e) =>
            {
                if (EmpresaId <= 0)
                {
                    MessageBox.Show("Selecciona una empresa antes de configurar parámetros.", "Parámetros", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                try { new ParametrosForm(EmpresaId).ShowDialog(this); }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Parámetros", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };

            _btnCerrar.Click += (s, e) => Close();

            btns.Controls.Add(_btnWizard);
            btns.Controls.Add(_btnParametros);
            btns.Controls.Add(_btnCerrar);

            panel.Controls.Add(lbl, 0, 0);
            panel.Controls.Add(btns, 0, 1);

            Controls.Add(panel);
        }
    }
}
