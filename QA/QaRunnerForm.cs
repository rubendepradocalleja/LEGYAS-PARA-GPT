using System;
using System.Linq;
using System.Windows.Forms;

namespace LEGYAS.QA
{
    public sealed class QaRunnerForm : Form
    {
        private readonly Button _btnRun;
        private readonly CheckBox _chkCleanup;
        private readonly DataGridView _grid;
        private readonly TextBox _txt;

        public QaRunnerForm()
        {
            Text = "LEGYAS - QA Runner (Circuitos)";
            Width = 1000;
            Height = 600;
            StartPosition = FormStartPosition.CenterParent;

            _btnRun = new Button { Text = "Run QA", Dock = DockStyle.Top, Height = 40 };
            _chkCleanup = new CheckBox { Text = "Cleanup (anular datos QA al final)", Dock = DockStyle.Top, Height = 24, Checked = true };

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            _txt = new TextBox
            {
                Dock = DockStyle.Bottom,
                Height = 140,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical
            };

            Controls.Add(_grid);
            Controls.Add(_txt);
            Controls.Add(_chkCleanup);
            Controls.Add(_btnRun);

            _btnRun.Click += (s, e) => Run();
        }

        private void Run()
        {
            try
            {
                _btnRun.Enabled = false;
                _txt.Clear();

                var svc = new QaRunnerService();
                var results = svc.RunAll(_chkCleanup.Checked);

                _grid.DataSource = results.Select(r => new
                {
                    Circuito = r.Circuito,
                    Ok = r.Ok,
                    Mensaje = r.Mensaje,
                    Ref1 = r.Ref1,
                    Ref2 = r.Ref2
                }).ToList();

                int ok = results.Count(r => r.Ok);
                int fail = results.Count(r => !r.Ok);

                _txt.AppendText("QA finalizado.\r\n");
                _txt.AppendText("PASS: " + ok + " / FAIL: " + fail + "\r\n\r\n");

                foreach (var r in results)
                {
                    _txt.AppendText((r.Ok ? "[PASS] " : "[FAIL] ") + r.Circuito + "\r\n");
                    if (!r.Ok) _txt.AppendText("   " + r.Mensaje + "\r\n");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "QA Runner", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _btnRun.Enabled = true;
            }
        }
    }
}
