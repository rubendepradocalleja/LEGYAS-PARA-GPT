// Compat/LegyasNamespaceShim_Taller.cs (NUEVO)
using LEGYAS.Compat;

namespace LEGYAS.Taller
{
    public sealed class PlaningTallerForm : DynModuleShimForm
    {
        protected override string[] TargetTypeNames => new[]
        {
            "Legyas.Taller.PlaningTallerForm",
            "LEGYAS.Taller.PlaningTallerForm"
        };
    }

    public sealed class TallerExpressForm : DynModuleShimForm
    {
        protected override string[] TargetTypeNames => new[]
        {
            "Legyas.Taller.TallerExpressForm",
            "LEGYAS.Taller.TallerExpressForm"
        };
    }

    public sealed class TallerGarantiasForm : DynModuleShimForm
    {
        protected override string[] TargetTypeNames => new[]
        {
            "Legyas.Taller.TallerGarantiasForm",
            "LEGYAS.Taller.TallerGarantiasForm"
        };
    }

    public sealed class TallerBaremoOperacionesForm : DynModuleShimForm
    {
        protected override string[] TargetTypeNames => new[]
        {
            "Legyas.Taller.TallerBaremoOperacionesForm",
            "LEGYAS.Taller.TallerBaremoOperacionesForm"
        };
    }
}
