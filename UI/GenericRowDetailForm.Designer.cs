// Archivo: UI/GenericRowDetailForm.Designer.cs

using System.Windows.Forms;

namespace LEGYAS.UI
{
    partial class GenericRowDetailForm
    {
        private ListView list;

        private void InitializeComponent()
        {
            list = new ListView();
            SuspendLayout();

            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.GridLines = true;
            list.Columns.Add("Campo", 240);
            list.Columns.Add("Valor", 700);

            Controls.Add(list);

            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(980, 640);
            StartPosition = FormStartPosition.CenterParent;

            Load += GenericRowDetailForm_Load;

            ResumeLayout(false);
        }
    }
}
