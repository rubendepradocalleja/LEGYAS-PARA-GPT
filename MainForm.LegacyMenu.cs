using LEGYAS.Legacy;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace LEGYAS
{
    /// <summary>
    /// Construye un menú dinámico estilo VBSIR a partir de suggestions.csv (BestPerVb6Form).
    /// Compatible con .NET Framework 4.8 / C# 7.3.
    /// </summary>
    public static class LegacyMenuBuilder
    {
        public static ToolStripMenuItem BuildLegacyMenu(IEnumerable<LegacySuggestionRow> bestPerVb6, Action<Form> showInHost)
        {
            if (bestPerVb6 == null) throw new ArgumentNullException("bestPerVb6");
            if (showInHost == null) throw new ArgumentNullException("showInHost");

            var root = new ToolStripMenuItem { Text = "VBSIR (Legacy)" };

            foreach (var row in bestPerVb6.OrderBy(r => r.Vb6Caption, StringComparer.OrdinalIgnoreCase))
            {
                var path = CaptionToPath(row.Vb6Caption);
                if (path.Count == 0)
                    path.Add("(Sin categoría)");

                ToolStripMenuItem parent = root;

                for (int i = 0; i < path.Count; i++)
                {
                    var seg = path[i];

                    var existing = parent.DropDownItems
                        .OfType<ToolStripMenuItem>()
                        .FirstOrDefault(mi => string.Equals(mi.Text, seg, StringComparison.OrdinalIgnoreCase));

                    if (existing == null)
                    {
                        existing = new ToolStripMenuItem { Text = seg };
                        parent.DropDownItems.Add(existing);
                    }

                    parent = existing;
                }

                var leafText = row.Vb6Form;
                var last = LastCaptionSegment(row.Vb6Caption);
                if (!string.IsNullOrWhiteSpace(last))
                    leafText = row.Vb6Form + " – " + last;

                var item = new ToolStripMenuItem { Text = leafText };

                item.Click += (s, e) =>
                {
                    if (!string.IsNullOrWhiteSpace(row.CandidateCSharpForm))
                    {
                        var f = LegacyFormFactory.TryCreateFormByClassName(row.CandidateCSharpForm);
                        if (f != null)
                        {
                            f.StartPosition = FormStartPosition.CenterParent;
                            showInHost(f);
                            return;
                        }
                    }

                    var placeholder = new NotImplementedFeatureForm(row.Vb6Form, row.Vb6Caption, row.CandidateCSharpForm, row.Score);
                    placeholder.StartPosition = FormStartPosition.CenterParent;
                    placeholder.ShowDialog();
                };

                parent.DropDownItems.Add(item);
            }

            return root;
        }

        private static List<string> CaptionToPath(string caption)
        {
            var path = new List<string>();
            if (string.IsNullOrWhiteSpace(caption))
                return path;

            if (caption.IndexOf("->", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                path.AddRange(caption
                    .Split(new[] { "->" }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => (x ?? "").Trim())
                    .Where(x => x.Length > 0));
                return path;
            }

            if (caption.IndexOf('/') >= 0)
            {
                path.AddRange(caption
                    .Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => (x ?? "").Trim())
                    .Where(x => x.Length > 0));
                return path;
            }

            path.Add(caption.Trim());
            return path;
        }

        private static string LastCaptionSegment(string caption)
        {
            if (string.IsNullOrWhiteSpace(caption)) return "";

            if (caption.IndexOf("->", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return caption.Split(new[] { "->" }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => (x ?? "").Trim()).Where(x => x.Length > 0).LastOrDefault() ?? caption;
            }

            if (caption.IndexOf('/') >= 0)
            {
                return caption.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => (x ?? "").Trim()).Where(x => x.Length > 0).LastOrDefault() ?? caption;
            }

            return caption.Trim();
        }
    }
}
