// Facturacion/FiscalWorkerMonitorForm.cs
using System;
using System.Windows.Forms;

namespace LEGYAS.Facturacion
{
    public partial class FiscalWorkerMonitorForm : Form
    {
        private readonly FiscalWorkerHost _worker = new FiscalWorkerHost();
        private TextBox _txtLog;
        private NumericUpDown _numInterval;
        private NumericUpDown _numBatch;
        private Button _btnStart;
        private Button _btnStop;

        public FiscalWorkerMonitorForm()
        {
            Text = "Fiscal Worker (SII / TicketBAI / LROE)";
            Width = 900;
            Height = 520;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();

            _worker.Log += AppendLog;
            _worker.EmpresaFiltro = null; // empresa actual
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 52 };
            Controls.Add(top);

            var lbl1 = new Label { Left = 12, Top = 18, AutoSize = true, Text = "Intervalo (seg):" };
            _numInterval = new NumericUpDown { Left = 110, Top = 14, Width = 80, Minimum = 10, Maximum = 3600, Value = 60 };

            var lbl2 = new Label { Left = 220, Top = 18, AutoSize = true, Text = "Batch máx:" };
            _numBatch = new NumericUpDown { Left = 290, Top = 14, Width = 80, Minimum = 1, Maximum = 500, Value = 50 };

            _btnStart = new Button { Left = 400, Top = 12, Width = 120, Height = 28, Text = "START" };
            _btnStop = new Button { Left = 530, Top = 12, Width = 120, Height = 28, Text = "STOP" };

            _btnStart.Click += (s, e) =>
            {
                _worker.IntervalSeconds = (int)_numInterval.Value;
                _worker.MaxBatch = (int)_numBatch.Value;
                _worker.Start();
                AppendLog("UI: START solicitado");
            };

            _btnStop.Click += (s, e) =>
            {
                _worker.Stop();
                AppendLog("UI: STOP solicitado");
            };

            top.Controls.Add(lbl1);
            top.Controls.Add(_numInterval);
            top.Controls.Add(lbl2);
            top.Controls.Add(_numBatch);
            top.Controls.Add(_btnStart);
            top.Controls.Add(_btnStop);

            _txtLog = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ScrollBars = ScrollBars.Both,
                ReadOnly = true
            };
            Controls.Add(_txtLog);
        }

        private void AppendLog(string s)
        {
            if (IsDisposed) return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(AppendLog), s);
                return;
            }

            _txtLog.AppendText(s + Environment.NewLine);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try { _worker.Stop(); _worker.Dispose(); } catch { }
            base.OnFormClosed(e);
        }
    }
}
