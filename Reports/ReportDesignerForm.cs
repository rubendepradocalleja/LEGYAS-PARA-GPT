using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace LEGYAS.Reports
{
    public sealed class ReportDesignerForm : Form
    {
        private TextBox txtKey, txtModule, txtTitle, txtDesc;
        private TextBox txtSql;
        private DataGridView gridParams;
        private Button btnTest, btnSave;

        private ReportDefinition _def;

        public ReportDesignerForm(ReportDefinition def = null)
        {
            _def = def ?? new ReportDefinition();

            Text = "Diseñador de informes";
            Width = 1200;
            Height = 820;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => LoadDef();
        }

        private void BuildUi()
        {
            var top = new TableLayoutPanel { Dock = DockStyle.Top, Height = 140, ColumnCount = 4, RowCount = 4, Padding = new Padding(10) };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));

            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));

            txtKey = new TextBox();
            txtModule = new TextBox();
            txtTitle = new TextBox();
            txtDesc = new TextBox();

            AddRow(top, 0, "Key", txtKey, "Módulo", txtModule);
            AddRow(top, 1, "Título", txtTitle, "Descripción", txtDesc);

            var mid = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 360, SplitterWidth = 8 };
            txtSql = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Both, Font = new Font("Consolas", 10f) };

            var sqlPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            sqlPanel.Controls.Add(txtSql);

            gridParams = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = true,
                AllowUserToDeleteRows = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };

            gridParams.Columns.Add("Name", "Name");
            gridParams.Columns.Add("Type", "Type (String/Int/Decimal/Date/Bool)");
            gridParams.Columns.Add("Label", "Label");
            gridParams.Columns.Add("Default", "Default");
            var colReq = new DataGridViewCheckBoxColumn { Name = "Required", HeaderText = "Required" };
            gridParams.Columns.Add(colReq);

            var paramsPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            paramsPanel.Controls.Add(gridParams);

            mid.Panel1.Controls.Add(sqlPanel);
            mid.Panel2.Controls.Add(paramsPanel);

            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(10), FlowDirection = FlowDirection.LeftToRight };
            btnTest = new Button { Text = "Test", Width = 120, Height = 30 };
            btnSave = new Button { Text = "Guardar", Width = 120, Height = 30 };

            btnTest.Click += (s, e) => TestRun();
            btnSave.Click += (s, e) => Save();

            bottom.Controls.Add(btnTest);
            bottom.Controls.Add(btnSave);

            Controls.Add(mid);
            Controls.Add(top);
            Controls.Add(bottom);
        }

        private void AddRow(TableLayoutPanel t, int row, string l1, Control c1, string l2, Control c2)
        {
            t.Controls.Add(new Label { Text = l1, TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, row);
            t.Controls.Add(c1, 1, row);
            t.Controls.Add(new Label { Text = l2, TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 2, row);
            t.Controls.Add(c2, 3, row);
        }

        private void LoadDef()
        {
            txtKey.Text = _def.Key ?? "";
            txtModule.Text = _def.Module ?? "";
            txtTitle.Text = _def.Title ?? "";
            txtDesc.Text = _def.Description ?? "";
            txtSql.Text = _def.Sql ?? "";

            gridParams.Rows.Clear();
            foreach (var p in _def.Params)
            {
                var idx = gridParams.Rows.Add();
                var r = gridParams.Rows[idx];
                r.Cells["Name"].Value = p.Name;
                r.Cells["Type"].Value = p.Type.ToString();
                r.Cells["Label"].Value = p.Label;
                r.Cells["Default"].Value = p.Default;
                r.Cells["Required"].Value = p.Required;
            }
        }

        private ReportDefinition ReadFromUi()
        {
            var d = new ReportDefinition();
            d.Key = (txtKey.Text ?? "").Trim();
            d.Module = (txtModule.Text ?? "").Trim();
            d.Title = (txtTitle.Text ?? "").Trim();
            d.Description = (txtDesc.Text ?? "").Trim();
            d.Sql = txtSql.Text ?? "";

            d.Params = new List<ReportParamDef>();
            foreach (DataGridViewRow rr in gridParams.Rows)
            {
                if (rr.IsNewRow) continue;

                var name = Convert.ToString(rr.Cells["Name"].Value) ?? "";
                if (string.IsNullOrWhiteSpace(name)) continue;

                var typeStr = Convert.ToString(rr.Cells["Type"].Value) ?? "String";
                ReportParamType t;
                if (!Enum.TryParse(typeStr, true, out t)) t = ReportParamType.String;

                var pr = new ReportParamDef
                {
                    Name = name.Trim(),
                    Type = t,
                    Label = Convert.ToString(rr.Cells["Label"].Value) ?? name.Trim(),
                    Default = Convert.ToString(rr.Cells["Default"].Value) ?? "",
                    Required = rr.Cells["Required"].Value != null && Convert.ToBoolean(rr.Cells["Required"].Value)
                };

                d.Params.Add(pr);
            }

            return d;
        }

        private void TestRun()
        {
            try
            {
                var d = ReadFromUi();
                if (string.IsNullOrWhiteSpace(d.Sql)) { MessageBox.Show("SQL vacío."); return; }
                if (string.IsNullOrWhiteSpace(d.Title)) d.Title = d.Key;

                var f = new ReportRunnerForm(d);
                f.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Test", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Save()
        {
            try
            {
                var d = ReadFromUi();

                if (string.IsNullOrWhiteSpace(d.Key)) { MessageBox.Show("Key obligatorio."); return; }
                if (string.IsNullOrWhiteSpace(d.Title)) { MessageBox.Show("Título obligatorio."); return; }
                if (string.IsNullOrWhiteSpace(d.Module)) d.Module = "General";
                if (string.IsNullOrWhiteSpace(d.Sql)) { MessageBox.Show("SQL obligatorio."); return; }

                ReportStore.Save(d);
                _def = d;

                MessageBox.Show("Guardado en ProgramData\\LEGYAS\\Reports", "Informes");
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Guardar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
