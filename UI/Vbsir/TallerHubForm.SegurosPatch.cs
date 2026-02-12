// Archivo: UI/Vbsir/TallerHubForm.SegurosPatch.cs
// Añade acceso a la pantalla 1:1 VBSIR: Relación de Seguros (TL_Seguros)
// Sin tocar el constructor del HUB (evita reemplazo grande).

using System;
using LEGYAS.Taller;

namespace LEGYAS.UI.Vbsir
{
    public sealed partial class TallerHubForm
    {
        private bool _segPatchAdded;

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            if (_segPatchAdded) return;
            _segPatchAdded = true;

            // OJO: AddMenuButton inserta arriba (índice 0). Es intencional para no alterar el orden existente.
            var bSeguros = AddMenuButton("Relación de Seguros", "MOD.TALLER");
            bSeguros.Click += (s, ee) => RequestOpen(new TallerRelacionSegurosForm());

            ApplyPermissions();
        }
    }
}
