using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using LEGYAS.Services;

namespace LEGYAS
{
    public partial class AsientoManualForm : Form
    {
        private readonly int _empresaId;
        private readonly string _empresaCodigo;

        private bool _bloqueoAvisado;
        private CheckBox _chkConfirmar;

        private DataTable _dtDepartamentos;

        // Constructor usado desde DiarioContableForm
        public AsientoManualForm(int empresaId, string empresaCodigo)
        {
            _empresaId = empresaId;
            _empresaCodigo = empresaCodigo ?? "";

            InitializeComponent();

            // Confirmación (inmutabilidad antifraude base)
            _chkConfirmar = new CheckBox
            {
                AutoSize = true,
                Text = "Confirmar 🔒"
            };
            Controls.Add(_chkConfirmar);

            // Posición cerca de los botones (sin tocar Designer)
            _chkConfirmar.Left = 12;
            _chkConfirmar.Top = btnGuardar.Top + (btnGuardar.Height / 2) - (_chkConfirmar.Height / 2);

            // Configurar grid si el Designer no define columnas
            PrepararGrid();

            LoadDepartamentos();
            EnsureDepartamentoColumn();

            // Eventos
            Shown += (s, e) => AplicarBloqueoPorEstado();
            dtFecha.ValueChanged += (s, e) => AplicarBloqueoPorEstado();
            grid.CellValueChanged += (s, e) => RecalcularTotales();
            grid.RowsRemoved += (s, e) => RecalcularTotales();
            grid.UserAddedRow += (s, e) => RecalcularTotales();
            grid.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (grid.IsCurrentCellDirty) grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };

            btnGuardar.Click += (s, e) => Guardar();
            btnCancelar.Click += (s, e) => Close();

            // Defaults
            if (dtFecha.Value == DateTime.MinValue) dtFecha.Value = DateTime.Today;
            RecalcularTotales();
        }

        private void PrepararGrid()
        {
            try
            {
                grid.AllowUserToAddRows = true;
                grid.AllowUserToDeleteRows = true;
                grid.ReadOnly = false;
                grid.AutoGenerateColumns = false;

                if (grid.Columns.Count == 0)
                {
                    grid.Columns.Add(new DataGridViewTextBoxColumn
                    {
                        Name = "CUENTA",
                        HeaderText = "Cuenta",
                        Width = 120
                    });
                    grid.Columns.Add(new DataGridViewTextBoxColumn
                    {
                        Name = "NOMBRE",
                        HeaderText = "Nombre",
                        AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
                    });
                    grid.Columns.Add(new DataGridViewTextBoxColumn
                    {
                        Name = "DEBE",
                        HeaderText = "Debe",
                        Width = 110
                    });
                    grid.Columns.Add(new DataGridViewTextBoxColumn
                    {
                        Name = "HABER",
                        HeaderText = "Haber",
                        Width = 110
                    });
                }
            }
            catch
            {
                // si el grid no permite alguna propiedad en runtime, no rompemos el form
            }
        }

        private void LoadDepartamentos()
        {
            try
            {
                if (_empresaId > 0)
                    _dtDepartamentos = LEGYAS.Contabilidad.DepartamentosService.GetDepartamentosForCombo(_empresaId);
                else
                    _dtDepartamentos = null;
            }
            catch
            {
                _dtDepartamentos = null;
            }

            if (_dtDepartamentos == null ||
                !_dtDepartamentos.Columns.Contains("ID") ||
                !_dtDepartamentos.Columns.Contains("DISPLAY"))
            {
                _dtDepartamentos = new DataTable();
                _dtDepartamentos.Columns.Add("ID", typeof(int));
                _dtDepartamentos.Columns.Add("DISPLAY", typeof(string));
                _dtDepartamentos.Rows.Add(0, "(Sin asignar)");
            }
        }

        private void EnsureDepartamentoColumn()
        {
            try
            {
                if (grid.Columns.Contains("DEPARTAMENTO_ID")) return;

                var col = new DataGridViewComboBoxColumn
                {
                    Name = "DEPARTAMENTO_ID",
                    HeaderText = "Departamento",
                    Width = 190,
                    DataSource = _dtDepartamentos,
                    ValueMember = "ID",
                    DisplayMember = "DISPLAY",
                    DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton
                };

                // Insertar tras NOMBRE si existe
                int idx = grid.Columns.Contains("NOMBRE") ? grid.Columns["NOMBRE"].Index + 1 : grid.Columns.Count;
                grid.Columns.Insert(Math.Min(idx, grid.Columns.Count), col);

                // Default 0 (Sin asignar)
                foreach (DataGridViewRow r in grid.Rows)
                {
                    if (r.IsNewRow) continue;
                    if (r.Cells["DEPARTAMENTO_ID"].Value == null || r.Cells["DEPARTAMENTO_ID"].Value == DBNull.Value)
                        r.Cells["DEPARTAMENTO_ID"].Value = 0;
                }
            }
            catch
            {
                // Fail-safe: no rompemos el form por UI
            }
        }

        private void AplicarBloqueoPorEstado()
        {
            int anio = dtFecha.Value.Year;

            bool cerrado;
            try
            {
                cerrado = EjercicioEstadoService.EstaCerrado(_empresaId, anio);
            }
            catch
            {
                // si por lo que sea no se puede leer el estado, no bloqueamos (fail-safe para no romper uso)
                cerrado = false;
            }

            if (cerrado)
            {
                btnGuardar.Enabled = false;
                if (_chkConfirmar != null) _chkConfirmar.Enabled = false;

                try
                {
                    grid.ReadOnly = true;
                    grid.AllowUserToAddRows = false;
                    grid.AllowUserToDeleteRows = false;
                }
                catch { }

                if (!_bloqueoAvisado)
                {
                    _bloqueoAvisado = true;
                    MessageBox.Show(this,
                        $"El ejercicio {anio} está CERRADO. No se pueden guardar asientos manuales.\n\n" +
                        "Si necesitas modificarlo, deshaz el cierre o trabaja en el ejercicio abierto correspondiente.",
                        "Ejercicio cerrado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            else
            {
                btnGuardar.Enabled = true;
                if (_chkConfirmar != null) _chkConfirmar.Enabled = true;

                try
                {
                    grid.ReadOnly = false;
                    grid.AllowUserToAddRows = true;
                    grid.AllowUserToDeleteRows = true;
                }
                catch { }
            }
        }

        private void RecalcularTotales()
        {
            decimal debe = 0m;
            decimal haber = 0m;

            foreach (DataGridViewRow r in grid.Rows)
            {
                if (r.IsNewRow) continue;

                debe += LeerDecimal(r.Cells["DEBE"]?.Value);
                haber += LeerDecimal(r.Cells["HABER"]?.Value);
            }

            lblDebe.Text = debe.ToString("0.00");
            lblHaber.Text = haber.ToString("0.00");
            lblCuadre.Text = (debe - haber).ToString("0.00");
        }

        private static decimal LeerDecimal(object v)
        {
            if (v == null || v == DBNull.Value) return 0m;

            if (v is decimal d) return d;
            if (v is double db) return (decimal)db;
            if (v is float f) return (decimal)f;
            if (v is int i) return i;
            if (v is long l) return l;

            var s = Convert.ToString(v) ?? "";
            s = s.Trim();

            // Permitir "1.234,56" y "1234.56"
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out var cur)) return cur;
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var inv)) return inv;

            return 0m;
        }

        private void Guardar()
        {
            AplicarBloqueoPorEstado();
            if (!btnGuardar.Enabled) return;

            // Validación mínima
            decimal debe = 0m, haber = 0m;
            int lineas = 0;

            foreach (DataGridViewRow r in grid.Rows)
            {
                if (r.IsNewRow) continue;

                string cuenta = Convert.ToString(r.Cells["CUENTA"]?.Value)?.Trim() ?? "";
                decimal d = LeerDecimal(r.Cells["DEBE"]?.Value);
                decimal h = LeerDecimal(r.Cells["HABER"]?.Value);

                if (string.IsNullOrWhiteSpace(cuenta) && d == 0m && h == 0m)
                    continue;

                if (string.IsNullOrWhiteSpace(cuenta))
                {
                    MessageBox.Show(this, "Hay líneas sin cuenta. Rellena la cuenta o elimina la línea.", "Validación",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (d < 0m || h < 0m)
                {
                    MessageBox.Show(this, "No se admiten importes negativos en Debe/Haber.", "Validación",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                debe += d;
                haber += h;
                lineas++;
            }

            if (lineas == 0)
            {
                MessageBox.Show(this, "No hay líneas para guardar.", "Validación",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (Math.Round(debe, 2) != Math.Round(haber, 2))
            {
                MessageBox.Show(this, "El asiento no cuadra (Debe != Haber).", "Validación",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                long asientoId = ContabilidadService.CrearAsientoManual(
                    _empresaId,
                    dtFecha.Value.Date,
                    txtConcepto.Text,
                    _empresaCodigo,
                    _chkConfirmar != null && _chkConfirmar.Checked);

                foreach (DataGridViewRow r in grid.Rows)
                {
                    if (r.IsNewRow) continue;

                    string cuenta = Convert.ToString(r.Cells["CUENTA"]?.Value)?.Trim() ?? "";
                    string nombre = Convert.ToString(r.Cells["NOMBRE"]?.Value)?.Trim() ?? "";
                    decimal d = LeerDecimal(r.Cells["DEBE"]?.Value);
                    decimal h = LeerDecimal(r.Cells["HABER"]?.Value);

                    if (string.IsNullOrWhiteSpace(cuenta) && d == 0m && h == 0m)
                        continue;

                    var deptObj = r.Cells["DEPARTAMENTO_ID"]?.Value;
                    long? deptId = null;
                    try
                    {
                        if (deptObj != null && deptObj != DBNull.Value)
                            deptId = Convert.ToInt64(deptObj);
                    }
                    catch { deptId = null; }

                    ContabilidadService.AddApunte(_empresaId, asientoId, dtFecha.Value.Date, cuenta, nombre, d, h,
                        null, null, null, null, null, null, deptId);
                }

                MessageBox.Show(this, "Asiento guardado.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "No se pudo guardar el asiento.\n\n" + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
