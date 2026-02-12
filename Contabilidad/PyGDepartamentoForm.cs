using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace LEGYAS.Contabilidad
{
    public sealed class PyGDepartamentoForm : Form
    {
        private readonly int _empresaId;

        private DateTimePicker _dtDesde, _dtHasta;
        private ComboBox _cmbDept;
        private Button _btnCargar, _btnCsv;
        private DataGridView _grid;
        private Label _lblTotal;

        public PyGDepartamentoForm(int empresaId)
        {
            _empresaId = empresaId;

            Text = "Pérdidas y Ganancias - Por Departamento";
            Width = 1100;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => Init();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(8), AutoScroll = true, WrapContents = false };

            _dtDesde = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };
            _dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };
            _cmbDept = new ComboBox { Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };

            _btnCargar = new Button { Text = "Cargar", Width = 120 };
            _btnCsv = new Button { Text = "Exportar CSV", Width = 120 };

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(new Label { Text = "Departamento:", AutoSize = true, Padding = new Padding(10, 8, 0, 0) });
            top.Controls.Add(_cmbDept);
            top.Controls.Add(_btnCargar);
            top.Controls.Add(_btnCsv);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };

            _lblTotal = new Label { Dock = DockStyle.Bottom, Height = 28, Padding = new Padding(10, 6, 0, 0) };

            Controls.Add(_grid);
            Controls.Add(_lblTotal);
            Controls.Add(top);

            _btnCargar.Click += (s, e) => Cargar();
            _btnCsv.Click += (s, e) => ExportCsv();
        }

        private void Init()
        {
            int year = DateTime.Today.Year;
            _dtDesde.Value = new DateTime(year, 1, 1);
            _dtHasta.Value = new DateTime(year, 12, 31);

            try
            {
                var dt = DepartamentosService.GetDepartamentosForCombo(_empresaId);
                _cmbDept.DataSource = dt;
                _cmbDept.ValueMember = "ID";
                _cmbDept.DisplayMember = "DISPLAY";
            }
            catch { }

            Cargar();
        }

        private void Cargar()
        {
            try
            {
                long depId = 0;
                try { depId = Convert.ToInt64(_cmbDept.SelectedValue); } catch { depId = 0; }

                var dt = PyGDepartamentoService.ObtenerPyGPorDepartamento(_empresaId, _dtDesde.Value.Date, _dtHasta.Value.Date, depId == 0 ? (long?)null : depId);
                _grid.DataSource = dt;
                UpdateTotal(dt);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "PyG por departamento", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateTotal(DataTable dt)
        {
            decimal total = 0m;
            if (dt != null)
            {
                foreach (DataRow r in dt.Rows)
                {
                    try { total += Convert.ToDecimal(r["RESULTADO"]); } catch { }
                }
            }
            _lblTotal.Text = "Resultado total: " + total.ToString("N2", CultureInfo.CurrentCulture);
        }

        private void ExportCsv()
        {
            var dt = _grid.DataSource as DataTable;
            if (dt == null || dt.Rows.Count == 0) return;

            using (var sfd = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "PyG_Departamento.csv" })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                using (var sw = new StreamWriter(sfd.FileName))
                {
                    // header
                    for (int i = 0; i < dt.Columns.Count; i++)
                    {
                        if (i > 0) sw.Write(";");
                        sw.Write(dt.Columns[i].ColumnName);
                    }
                    sw.WriteLine();

                    foreach (DataRow r in dt.Rows)
                    {
                        for (int i = 0; i < dt.Columns.Count; i++)
                        {
                            if (i > 0) sw.Write(";");
                            var v = Convert.ToString(r[i]) ?? "";
                            v = v.Replace(";", ",");
                            sw.Write(v);
                        }
                        sw.WriteLine();
                    }
                }
            }
        }
    }
}