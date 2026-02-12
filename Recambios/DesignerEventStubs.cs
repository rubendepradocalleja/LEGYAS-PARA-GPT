using System;
using System.Reflection;
using System.Windows.Forms;

namespace Legyas
{
    internal static class DesignerStubHelper
    {
        internal static void TryInvokeRefrescar(object instance)
        {
            if (instance == null) return;

            try
            {
                var t = instance.GetType();
                var m = t.GetMethod("Refrescar", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (m != null && m.GetParameters().Length == 0)
                {
                    m.Invoke(instance, null);
                    return;
                }
            }
            catch { }

            try { (instance as Control)?.Refresh(); } catch { }
        }

        internal static void TryInvokeReload(object instance)
        {
            if (instance == null) return;

            try
            {
                var t = instance.GetType();
                var m = t.GetMethod("Reload", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (m != null && m.GetParameters().Length == 0)
                {
                    m.Invoke(instance, null);
                    return;
                }
            }
            catch { }

            TryInvokeRefrescar(instance);
        }
    }
}

namespace Legyas.Recambios
{
    // Stubs SOLO de Recambios (si algún form NO tiene el handler que el Designer exige)
    public partial class RecambiosBajaGlobalArticulosForm
    { private void btnAccion_Click(object s, EventArgs e) => Legyas.DesignerStubHelper.TryInvokeReload(this); }

    public partial class RecambiosCambioClavesForm
    { private void btnAccion_Click(object s, EventArgs e) => Legyas.DesignerStubHelper.TryInvokeReload(this); }

    public partial class RecambiosCampanasMarketingForm
    { private void btnAccion_Click(object s, EventArgs e) => Legyas.DesignerStubHelper.TryInvokeReload(this); }

    public partial class RecambiosCierresAnualForm
    { private void btnAccion_Click(object s, EventArgs e) => Legyas.DesignerStubHelper.TryInvokeReload(this); }

    public partial class RecambiosCierresMensualForm
    { private void btnAccion_Click(object s, EventArgs e) => Legyas.DesignerStubHelper.TryInvokeReload(this); }

    public partial class RecambiosClientesProveedoresForm
    { private void btnAccion_Click(object s, EventArgs e) => Legyas.DesignerStubHelper.TryInvokeReload(this); }

    public partial class RecambiosListaPreciosForm
    { private void btnAccion_Click(object s, EventArgs e) => Legyas.DesignerStubHelper.TryInvokeReload(this); }

    public partial class RecambiosOtrosForm
    { private void btnAccion_Click(object s, EventArgs e) => Legyas.DesignerStubHelper.TryInvokeReload(this); }

    public partial class RecambiosPedidosAcuseForm
    { private void btnAccion_Click(object s, EventArgs e) => Legyas.DesignerStubHelper.TryInvokeReload(this); }

    public partial class RecambiosPreciosConsolidadosForm
    { private void btnAccion_Click(object s, EventArgs e) => Legyas.DesignerStubHelper.TryInvokeReload(this); }

    public partial class RecambiosPropuestaPiezasForm
    { private void btnAccion_Click(object s, EventArgs e) => Legyas.DesignerStubHelper.TryInvokeReload(this); }

    public partial class RecambiosSalidasATallerForm
    { private void btnAccion_Click(object s, EventArgs e) => Legyas.DesignerStubHelper.TryInvokeReload(this); }

    public partial class RecambiosTablasForm
    { private void btnAccion_Click(object s, EventArgs e) => Legyas.DesignerStubHelper.TryInvokeReload(this); }
}