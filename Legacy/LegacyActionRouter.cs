using System;
using System.Windows.Forms;

namespace LEGYAS.Legacy
{
    public static class LegacyActionRouter
    {
        public static void Open(LegacyFeature feature, Action<Form> hostShowInHost, IWin32Window owner)
        {
            if (feature == null) return;

            if (!string.IsNullOrWhiteSpace(feature.SuggestedForm))
            {
                try
                {
                    var real = LegacyFormFactory.TryCreateFormByClassName(feature.SuggestedForm);
                    if (real != null)
                    {
                        if (hostShowInHost != null)
                        {
                            hostShowInHost(real);
                            return;
                        }

                        real.StartPosition = FormStartPosition.CenterParent;
                        real.ShowDialog(owner);
                        return;
                    }
                }
                catch
                {
                }
            }

            using (var f = new LegacyPlaceholderForm(
                feature.Vb6Form ?? "",
                feature.Caption ?? "",
                feature.Module ?? "",
                feature.SuggestedForm ?? "",
                feature.Score.ToString(),
                feature.Status ?? "Pendiente"))
            {
                f.StartPosition = FormStartPosition.CenterParent;
                f.ShowDialog(owner);
            }
        }
    }
}
