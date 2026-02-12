using System;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Facturacion
{
    // Esta clase asume que ya existe AlbaranBorradorForm en tu proyecto
    public partial class AlbaranBorradorForm
    {
        private Button _btnFacturar;

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            if (_btnFacturar != null) return;

            _btnFacturar = new Button { Text = "Facturar", Width = 110, Height = 28 };
            _btnFacturar.Click += (s, ev) => FacturarAlbaranActual();

            // Intento 1: buscar un FlowLayoutPanel en el form (barra de botones típica)
            var flp = this.Controls.Find("panelButtons", true).FirstOrDefault() as FlowLayoutPanel
                   ?? this.Controls.OfType<FlowLayoutPanel>().FirstOrDefault();

            if (flp != null)
            {
                flp.Controls.Add(_btnFacturar);
            }
            else
            {
                // fallback: lo ponemos arriba
                _btnFacturar.Left = this.ClientSize.Width - _btnFacturar.Width - 12;
                _btnFacturar.Top = 8;
                _btnFacturar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                this.Controls.Add(_btnFacturar);
                _btnFacturar.BringToFront();
            }
        }

        private void FacturarAlbaranActual()
        {
            try
            {
                // Necesitamos el Id del albarán. Asumimos que el form lo tiene (normalmente _albaranId o propiedad).
                // Buscamos por reflexión algo típico: campo "_albaranId" o "AlbaranId".
                long albaranId = 0;

                var t = this.GetType();
                var f = t.GetField("_albaranId", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                     ?? t.GetField("AlbaranId", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);

                if (f != null)
                {
                    var v = f.GetValue(this);
                    if (v != null) albaranId = Convert.ToInt64(v);
                }

                if (albaranId <= 0)
                {
                    MessageBox.Show("No se pudo detectar el Id del albarán en este formulario.", "Facturar");
                    return;
                }

                long facturaId;
                using (var db = DbSession.OpenDb())
                {
                    var svc = new FacturasService(db);
                    facturaId = svc.CreateFromAlbaran(this.EmpresaId, albaranId);
                }

                MessageBox.Show("Factura creada: " + facturaId, "Facturar");

                var frm = new FacturaEditorForm(facturaId);
                frm.StartPosition = FormStartPosition.CenterParent;
                frm.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Facturar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
