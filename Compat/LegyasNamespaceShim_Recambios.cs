// Compat/LegyasNamespaceShim_Recambios.cs (NUEVO)
using LEGYAS.Compat;

namespace LEGYAS.Recambios
{
    public sealed class RecambiosCierresMensualForm : DynModuleShimForm
    {
        protected override string[] TargetTypeNames => new[]
        {
            "Legyas.Recambios.RecambiosCierresMensualForm",
            "LEGYAS.Recambios.RecambiosCierresMensualForm"
        };
    }

    public sealed class RecambiosCierresAnualForm : DynModuleShimForm
    {
        protected override string[] TargetTypeNames => new[]
        {
            "Legyas.Recambios.RecambiosCierresAnualForm",
            "LEGYAS.Recambios.RecambiosCierresAnualForm"
        };
    }

    public sealed class RecambiosEntradasForm : DynModuleShimForm
    {
        protected override string[] TargetTypeNames => new[]
        {
            "Legyas.Recambios.RecambiosEntradasForm",
            "LEGYAS.Recambios.RecambiosEntradasForm"
        };
    }

    public sealed class RecambiosEntradaEditorForm : DynModuleShimForm
    {
        protected override string[] TargetTypeNames => new[]
        {
            "Legyas.Recambios.RecambiosEntradaEditorForm",
            "LEGYAS.Recambios.RecambiosEntradaEditorForm"
        };
    }

    public sealed class RecambiosListaPreciosForm : DynModuleShimForm
    {
        protected override string[] TargetTypeNames => new[]
        {
            "Legyas.Recambios.RecambiosListaPreciosForm",
            "LEGYAS.Recambios.RecambiosListaPreciosForm"
        };
    }

    public sealed class RecambiosClientesProveedoresForm : DynModuleShimForm
    {
        protected override string[] TargetTypeNames => new[]
        {
            "Legyas.Recambios.RecambiosClientesProveedoresForm",
            "LEGYAS.Recambios.RecambiosClientesProveedoresForm"
        };
    }
}
