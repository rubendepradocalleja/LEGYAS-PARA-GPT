// ===============================
// NUEVO ARCHIVO: Taller/TallerTextoPublicidadForm.cs
// ===============================
using System;
using System.Drawing;
using System.Windows.Forms;
using LEGYAS.Config;
using LEGYAS.Core;
using LEGYAS.Data;

namespace LEGYAS.Taller
{
    /// <summary>
    /// VBSIR: "Texto publicidad".
    /// En LEGYAS esto alimenta los pies/nota legal que ya usa FacturaPrintService:
    ///   - FACTURA_FOOTER_1
    ///   - FACTURA_FOOTER_2
    ///   - FACTURA_NOTA_LEGAL
    /// (por empresa / multiempresa)
    /// </summary>
    public sealed class TallerTextoPublicidadForm : Form
    {
        private TextBox _txtFooter1;
        private TextBox _txtFooter2;
        private TextBox _txtNotaLegal;
        private Button _btnGuardar;
        private Button _btnCancelar;
        private Label _lblInfo;

        public TallerTextoPublicidadForm()
        {
            Text = "Taller - Texto publicidad";
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(760, 520);

            BuildUi();

            Load += (s, e) => LoadData();
            _btnGuardar.Click += (s, e) => SaveData();
            _btnCancelar.Click += (s, e) => Close();
        }

        private void BuildUi()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12),
                ColumnCount = 1,
                RowCount = 8,
                AutoSize = true
            };

            _lblInfo = new Label
            {
                AutoSize = true,
                Text =
                    "Configura el texto que se imprime en las facturas (PDF).\r\n" +
                    "Se guarda por empresa (multiempresa).",
                Font = new Font(Font, FontStyle.Bold)
            };

            root.Controls.Add(_lblInfo);

            root.Controls.Add(MkTitle("Pie de factura 1 (publicidad / mensaje)"));
            _txtFooter1 = MkMultiline();
            root.Controls.Add(_txtFooter1);

            root.Controls.Add(MkTitle("Pie de factura 2 (opcional)"));
            _txtFooter2 = MkMultiline();
            root.Controls.Add(_txtFooter2);

            root.Controls.Add(MkTitle("Nota legal (opcional)"));
            _txtNotaLegal = MkMultiline();
            root.Controls.Add(_txtNotaLegal);

            var btns = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true
            };

            _btnGuardar = new Button { Text = "Guardar", Width = 120, Height = 34 };
            _btnCancelar = new Button { Text = "Cerrar", Width = 120, Height = 34 };

            btns.Controls.Add(_btnGuardar);
            btns.Controls.Add(_btnCancelar);
            root.Controls.Add(btns);

            Controls.Add(root);
        }

        private static Label MkTitle(string s) => new Label
        {
            AutoSize = true,
            Text = s,
            Margin = new Padding(0, 12, 0, 6)
        };

        private static TextBox MkMultiline() => new TextBox
        {
            Dock = DockStyle.Top,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Height = 90
        };

        private void LoadData()
        {
            if (AppState.EmpresaId <= 0)
            {
                MessageBox.Show(
                    "Selecciona una empresa antes de editar el texto de publicidad.",
                    "LEGYAS",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            try
            {
                using (var db = DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain())
                {
                    var ps = new ParametrosService(db);
                    ps.Ensure();

                    _txtFooter1.Text = ps.GetString(AppState.EmpresaId, "FACTURA_FOOTER_1", "");
                    _txtFooter2.Text = ps.GetString(AppState.EmpresaId, "FACTURA_FOOTER_2", "");
                    _txtNotaLegal.Text = ps.GetString(AppState.EmpresaId, "FACTURA_NOTA_LEGAL", "");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo cargar el texto de publicidad.\r\n\r\n" + ex.Message,
                    "LEGYAS",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void SaveData()
        {
            if (AppState.EmpresaId <= 0)
            {
                MessageBox.Show(
                    "Selecciona una empresa antes de guardar.",
                    "LEGYAS",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            try
            {
                using (var db = DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain())
                {
                    var ps = new ParametrosService(db);
                    ps.Ensure();

                    // Nunca duplicamos: reutilizamos exactamente las claves que ya consume FacturaPrintService
                    ps.SetString(AppState.EmpresaId, "FACTURA_FOOTER_1", (_txtFooter1.Text ?? "").Trim());
                    ps.SetString(AppState.EmpresaId, "FACTURA_FOOTER_2", (_txtFooter2.Text ?? "").Trim());
                    ps.SetString(AppState.EmpresaId, "FACTURA_NOTA_LEGAL", (_txtNotaLegal.Text ?? "").Trim());
                }

                MessageBox.Show("Guardado.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo guardar el texto de publicidad.\r\n\r\n" + ex.Message,
                    "LEGYAS",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
