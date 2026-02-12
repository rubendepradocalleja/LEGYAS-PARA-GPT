// Archivo: Tools/Cierre100Form.cs
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Utils;

namespace LEGYAS.Tools
{
    public partial class Cierre100Form : Form
    {
        private Button _btnRun;
        private Button _btnExcel;
        private DataGridView _grid;
        private DataTable _last;

        public Cierre100Form()
        {
            Text = "Cierre 100% (QA)";
            Width = 900;
            Height = 560;

            BuildUi();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, WrapContents = false };

            _btnRun = new Button { Text = "Ejecutar verificación", Width = 160, Height = 28 };
            _btnRun.Click += (s, e) => Run();

            _btnExcel = new Button { Text = "Exportar Excel", Width = 120, Height = 28 };
            _btnExcel.Click += (s, e) => Export();

            top.Controls.Add(_btnRun);
            top.Controls.Add(_btnExcel);

            _grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };

            Controls.Add(_grid);
            Controls.Add(top);
        }

        private void Run()
        {
            try
            {
                var dbPath = AppDb.ResolveMainDbPath();
                if (string.IsNullOrWhiteSpace(dbPath))
                {
                    MessageBox.Show("No se encontró la BD principal.");
                    return;
                }

                using (var db = new AccessDb(dbPath))
                {
                    var empresaId = AppState.EmpresaId > 0 ? AppState.EmpresaId : 0;
                    _last = Cierre100Service.Run(db, empresaId);
                }

                _grid.DataSource = _last;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "QA", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Export()
        {
            try
            {
                if (_last == null || _last.Rows.Count == 0) return;

                using (var sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = "LEGYAS_Cierre100_QA.xlsx" })
                {
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                        ExcelExport.ExportDataTableToXlsx(_last, sfd.FileName, "QA");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Export", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
