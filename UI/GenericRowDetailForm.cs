// Archivo: UI/GenericRowDetailForm.cs

using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS.UI
{
    public partial class GenericRowDetailForm : Form
    {
        private readonly DataRow _row;
        private readonly string _title;

        public GenericRowDetailForm(DataRow row, string title = "Detalle")
        {
            _row = row ?? throw new ArgumentNullException(nameof(row));
            _title = title ?? "Detalle";
            InitializeComponent();
        }

        private void GenericRowDetailForm_Load(object sender, EventArgs e)
        {
            Text = _title;
            list.Items.Clear();

            foreach (DataColumn col in _row.Table.Columns)
            {
                var v = _row[col];
                var s = (v == null || v == DBNull.Value) ? "" : v.ToString();

                var item = new ListViewItem(col.ColumnName);
                item.SubItems.Add(s);
                list.Items.Add(item);
            }
        }
    }
}
