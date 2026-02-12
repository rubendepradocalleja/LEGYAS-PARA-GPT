// REEMPLAZAR ENTERO
using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Tools;

namespace LEGYAS.UI.Masters
{
    public partial class OperariosForm : Form
    {
        private SimpleTableEditor _editor;
        private DataTable _table;
        private string _tableName;

        public OperariosForm()
        {
            InitializeComponent();

            _tableName = TableAutoDetect.DetectOperariosTable();
            if (string.IsNullOrWhiteSpace(_tableName))
                _tableName = "TL_Operarios"; // fallback típico

            _editor = new SimpleTableEditor(_tableName);
        }

        private string BuildEmpresaWhereOrNull()
        {
            try
            {
                int emp = AppState.EmpresaId;
                if (emp <= 0) return null;

                using (var db = DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain())
                {
                    var cols = new DbSchemaReader(db).GetColumns(_tableName);
                    bool hasEmpresa = cols.Any(c => string.Equals(c.Name, "EmpresaId", StringComparison.OrdinalIgnoreCase));
                    if (!hasEmpresa) return null;
                }

                return "EmpresaId=" + emp;
            }
            catch { return null; }
        }

        private void btnCargar_Click(object sender, EventArgs e)
        {
            try
            {
                var where = BuildEmpresaWhereOrNull();
                _table = _editor.Load(300, where);
                grid.DataSource = _table;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Operarios", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            try
            {
                if (_table == null) return;
                grid.EndEdit();
                _editor.Save(_table);
                _table.AcceptChanges();
                MessageBox.Show(this, "Guardado OK.", "Operarios");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Operarios", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
