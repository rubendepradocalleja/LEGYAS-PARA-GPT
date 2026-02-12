using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class SeleccionarPlantillaForm : Form
    {
        public int? PlantillaIdSeleccionada { get; private set; }

        public SeleccionarPlantillaForm()
        {
            InitializeComponent();
            this.Load += SeleccionarPlantillaForm_Load;
        }

        private void SeleccionarPlantillaForm_Load(object sender, EventArgs e)
        {
            DataTable dt = DbHelper.GetPlantillasActivas();
            lstPlantillas.DisplayMember = "NOMBRE";
            lstPlantillas.ValueMember = "ID";
            lstPlantillas.DataSource = dt;
        }

        private void btnAceptar_Click(object sender, EventArgs e)
        {
            if (lstPlantillas.SelectedValue == null)
            {
                MessageBox.Show("Seleccione una plantilla.", "Plantillas",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            PlantillaIdSeleccionada = Convert.ToInt32(lstPlantillas.SelectedValue);
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void lstPlantillas_DoubleClick(object sender, EventArgs e)
        {
            btnAceptar_Click(sender, e);
        }
    }
}
