using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace LEGYAS.Facturacion
{
    public partial class EnviosFiscalesForm : Form
    {
        private Button btnSiiProcesar;
        private Button btnTbaiProcesar;

        private void EnsureProcesarButtons()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;

            if (btnSiiProcesar == null)
            {
                btnSiiProcesar = new Button();
                btnSiiProcesar.Text = "Procesar";
                btnSiiProcesar.Size = new Size(90, 28);
                btnSiiProcesar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btnSiiProcesar.Click += BtnSiiProcesar_Click;

                tabSii.Controls.Add(btnSiiProcesar);
                ReposicionarBotonesSii();
            }

            if (btnTbaiProcesar == null)
            {
                btnTbaiProcesar = new Button();
                btnTbaiProcesar.Text = "Procesar";
                btnTbaiProcesar.Size = new Size(90, 28);
                btnTbaiProcesar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btnTbaiProcesar.Click += BtnTbaiProcesar_Click;

                tabTbai.Controls.Add(btnTbaiProcesar);
                ReposicionarBotonesTbai();
            }

            this.Resize -= EnviosFiscalesForm_Resize_ForProcesar;
            this.Resize += EnviosFiscalesForm_Resize_ForProcesar;
        }

        private void EnviosFiscalesForm_Resize_ForProcesar(object sender, EventArgs e)
        {
            ReposicionarBotonesSii();
            ReposicionarBotonesTbai();
        }

        private void ReposicionarBotonesSii()
        {
            if (btnSiiProcesar == null) return;

            int top = 8;
            int right = tabSii.ClientSize.Width - 8;

            btnSiiVerDetalle.Location = new Point(right - btnSiiVerDetalle.Width, top);
            right -= btnSiiVerDetalle.Width + 6;

            btnSiiMarcarEnviado.Location = new Point(right - btnSiiMarcarEnviado.Width, top);
            right -= btnSiiMarcarEnviado.Width + 6;

            btnSiiReintentar.Location = new Point(right - btnSiiReintentar.Width, top);
            right -= btnSiiReintentar.Width + 6;

            btnSiiRefrescar.Location = new Point(right - btnSiiRefrescar.Width, top);
            right -= btnSiiRefrescar.Width + 6;

            btnSiiProcesar.Location = new Point(right - btnSiiProcesar.Width, top);
        }

        private void ReposicionarBotonesTbai()
        {
            if (btnTbaiProcesar == null) return;

            int top = 8;
            int right = tabTbai.ClientSize.Width - 8;

            btnTbaiVerDetalle.Location = new Point(right - btnTbaiVerDetalle.Width, top);
            right -= btnTbaiVerDetalle.Width + 6;

            btnTbaiMarcarEnviado.Location = new Point(right - btnTbaiMarcarEnviado.Width, top);
            right -= btnTbaiMarcarEnviado.Width + 6;

            btnTbaiReintentar.Location = new Point(right - btnTbaiReintentar.Width, top);
            right -= btnTbaiReintentar.Width + 6;

            btnTbaiRefrescar.Location = new Point(right - btnTbaiRefrescar.Width, top);
            right -= btnTbaiRefrescar.Width + 6;

            btnTbaiProcesar.Location = new Point(right - btnTbaiProcesar.Width, top);
        }

        private void BtnSiiProcesar_Click(object sender, EventArgs e)
        {
            try
            {
                var r = FiscalProcesadorService.ProcesarPendientesSii(50);
                MessageBox.Show("Procesado SII (simulado): " + r, "SII", MessageBoxButtons.OK, MessageBoxIcon.Information);

                if (btnSiiRefrescar != null) btnSiiRefrescar.PerformClick();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "SII", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnTbaiProcesar_Click(object sender, EventArgs e)
        {
            try
            {
                var r = FiscalProcesadorService.ProcesarPendientesTbai(50);
                MessageBox.Show("Procesado TicketBAI (simulado): " + r, "TicketBAI", MessageBoxButtons.OK, MessageBoxIcon.Information);

                if (btnTbaiRefrescar != null) btnTbaiRefrescar.PerformClick();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "TicketBAI", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
