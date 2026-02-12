using System;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class PlantillasForm : Form
    {
        public PlantillasForm()
        {
            InitializeComponent();
            this.Load += PlantillasForm_Load;
        }

        private void PlantillasForm_Load(object sender, System.EventArgs e)
        {
            DbHelper.EnsurePlantillasSeed();
            Cargar(null);
        }

        private int GetFirstVisibleColumnIndex()
        {
            for (int i = 0; i < dgv.Columns.Count; i++)
            {
                if (dgv.Columns[i].Visible)
                    return i;
            }
            return 0;
        }

        private void Cargar(int? seleccionarId)
        {
            DataTable dt = DbHelper.GetPlantillasTodas();
            dgv.DataSource = dt;

            if (dgv.Columns.Contains("ID"))
                dgv.Columns["ID"].Visible = false;

            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect = false;
            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;

            if (seleccionarId.HasValue)
            {
                int colVisible = GetFirstVisibleColumnIndex();

                foreach (DataGridViewRow r in dgv.Rows)
                {
                    if (r.DataBoundItem is DataRowView drv && Convert.ToInt32(drv.Row["ID"]) == seleccionarId.Value)
                    {
                        r.Selected = true;

                        // IMPORTANTE: no podemos poner CurrentCell en una celda invisible (p.ej. ID)
                        if (colVisible >= 0 && colVisible < r.Cells.Count)
                            dgv.CurrentCell = r.Cells[colVisible];

                        // Asegurar que se ve en pantalla
                        if (r.Index >= 0)
                            dgv.FirstDisplayedScrollingRowIndex = r.Index;

                        break;
                    }
                }
            }
        }

        private DataRow GetSel()
        {
            if (dgv.CurrentRow == null) return null;
            var drv = dgv.CurrentRow.DataBoundItem as DataRowView;
            return drv?.Row;
        }

        private void btnCarpeta_Click(object sender, System.EventArgs e)
        {
            string p = DbHelper.GetPlantillasPath();
            try
            {
                Process.Start(new ProcessStartInfo { FileName = p, UseShellExecute = true });
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("No se pudo abrir:\n" + ex.Message, "Plantillas",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnNuevo_Click(object sender, System.EventArgs e)
        {
            using (var f = new AltaPlantillaForm())
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                    Cargar(f.PlantillaIdCreada);
            }
        }

        private void btnEditar_Click(object sender, System.EventArgs e)
        {
            var row = GetSel();
            if (row == null) return;

            int id = Convert.ToInt32(row["ID"]);
            using (var f = new AltaPlantillaForm(id))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                    Cargar(id);
            }
        }

        private void btnActivar_Click(object sender, System.EventArgs e)
        {
            var row = GetSel();
            if (row == null) return;

            int id = Convert.ToInt32(row["ID"]);
            bool activa = row["ACTIVA"] != DBNull.Value && System.Convert.ToBoolean(row["ACTIVA"]);

            DbHelper.SetPlantillaActiva(id, !activa);
            Cargar(id);
        }

        private void btnAbrir_Click(object sender, System.EventArgs e)
        {
            var row = GetSel();
            if (row == null) return;

            string ruta = row["RUTA_FICHERO"].ToString();
            if (!File.Exists(ruta))
            {
                MessageBox.Show("No existe el fichero:\n" + ruta, "Plantillas",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo { FileName = ruta, UseShellExecute = true });
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("No se pudo abrir:\n" + ex.Message, "Plantillas",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSubir_Click(object sender, System.EventArgs e)
        {
            var row = GetSel();
            if (row == null) return;

            int idx = dgv.CurrentRow.Index;
            if (idx <= 0) return;

            var rowA = (dgv.Rows[idx - 1].DataBoundItem as DataRowView)?.Row;
            if (rowA == null) return;

            int idB = Convert.ToInt32(row["ID"]);
            int ordenB = row["ORDEN"] == DBNull.Value ? 0 : Convert.ToInt32(row["ORDEN"]);

            int idA = Convert.ToInt32(rowA["ID"]);
            int ordenA = rowA["ORDEN"] == DBNull.Value ? 0 : Convert.ToInt32(rowA["ORDEN"]);

            DbHelper.SwapOrdenPlantillas(idA, ordenA, idB, ordenB);
            Cargar(idB);
        }

        private void btnBajar_Click(object sender, System.EventArgs e)
        {
            var row = GetSel();
            if (row == null) return;

            int idx = dgv.CurrentRow.Index;
            if (idx >= dgv.Rows.Count - 1) return;

            var rowA = (dgv.Rows[idx + 1].DataBoundItem as DataRowView)?.Row;
            if (rowA == null) return;

            int idB = Convert.ToInt32(row["ID"]);
            int ordenB = row["ORDEN"] == DBNull.Value ? 0 : Convert.ToInt32(row["ORDEN"]);

            int idA = Convert.ToInt32(rowA["ID"]);
            int ordenA = rowA["ORDEN"] == DBNull.Value ? 0 : Convert.ToInt32(rowA["ORDEN"]);

            DbHelper.SwapOrdenPlantillas(idA, ordenA, idB, ordenB);
            Cargar(idB);
        }

        private void btnCerrar_Click(object sender, System.EventArgs e)
        {
            this.Close();
        }
    }
}
