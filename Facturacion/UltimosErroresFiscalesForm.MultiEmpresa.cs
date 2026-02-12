using System;
using System.Reflection;
using System.Windows.Forms;

namespace LEGYAS.Facturacion
{
    // HOTFIX 003: solo métodos (sin redeclarar campos).
    // Asume que el form ya tiene: ComboBox _cmbEmpresaFiltro; int? _empresaFiltro;
    public partial class UltimosErroresFiscalesForm
    {
        private void BuildEmpresaFiltroUi()
        {
            try
            {
                if (_cmbEmpresaFiltro != null) return;

                int empActual = GetEmpresaActualSafe();
                if (empActual <= 0) empActual = 1;

                _empresaFiltro = empActual;

                _cmbEmpresaFiltro = new ComboBox
                {
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Width = 160
                };
                _cmbEmpresaFiltro.Items.Add("(Empresa actual)");
                _cmbEmpresaFiltro.Items.Add("1");
                _cmbEmpresaFiltro.Items.Add("2");
                _cmbEmpresaFiltro.Items.Add("3");
                _cmbEmpresaFiltro.Items.Add("4");
                _cmbEmpresaFiltro.Items.Add("(Todas)");
                _cmbEmpresaFiltro.SelectedIndex = 0;

                var lbl = new Label { Text = "Empresa:", AutoSize = true };
                Controls.Add(lbl);
                Controls.Add(_cmbEmpresaFiltro);

                lbl.Left = 12;
                lbl.Top = 12;
                _cmbEmpresaFiltro.Left = lbl.Right + 6;
                _cmbEmpresaFiltro.Top = 8;

                _cmbEmpresaFiltro.SelectedIndexChanged += (s, e) =>
                {
                    _empresaFiltro = ParseEmpresaFiltro(_cmbEmpresaFiltro.SelectedItem as string, empActual);
                    InvokeIfExists("Cargar");
                };
            }
            catch { }
        }

        // En este form el SQL ya tiene WHERE ... y solo necesitamos AND EMPRESA_ID=...
        private string BuildEmpresaWhere(string col)
        {
            if (_empresaFiltro.HasValue && _empresaFiltro.Value > 0)
                return " AND " + col + "=" + _empresaFiltro.Value;
            return "";
        }

        private static int? ParseEmpresaFiltro(string v, int empActual)
        {
            if (string.IsNullOrWhiteSpace(v)) return empActual;
            v = v.Trim();
            if (v.StartsWith("(") && v.IndexOf("Todas", StringComparison.OrdinalIgnoreCase) >= 0) return null;
            if (v.StartsWith("(") && v.IndexOf("actual", StringComparison.OrdinalIgnoreCase) >= 0) return empActual;
            if (int.TryParse(v, out int n) && n > 0) return n;
            return empActual;
        }

        private bool InvokeIfExists(string methodName)
        {
            try
            {
                var mi = GetType().GetMethod(methodName,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (mi == null) return false;
                mi.Invoke(this, null);
                return true;
            }
            catch { return false; }
        }

        private static int GetEmpresaActualSafe()
        {
            try
            {
                var t = FindType("LEGYAS.Core.AppState") ?? FindType("AppState");
                if (t != null)
                {
                    var p = t.GetProperty("EmpresaId", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (p != null)
                    {
                        var v = p.GetValue(null, null);
                        if (v is int i && i > 0) return i;
                        if (v != null && int.TryParse(v.ToString(), out i) && i > 0) return i;
                    }
                }
            }
            catch { }
            return 1;
        }

        private static Type FindType(string fullName)
        {
            try
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    try
                    {
                        var t = asm.GetType(fullName, false, true);
                        if (t != null) return t;
                    }
                    catch { }
                }
            }
            catch { }
            return null;
        }
    }
}
