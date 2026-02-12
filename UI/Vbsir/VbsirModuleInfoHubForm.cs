using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Core;

namespace LEGYAS.UI.Vbsir
{
    public sealed class VbsirModuleInfoHubForm : VbsirHubBaseForm
    {
        private PictureBox _pic;
        private Label _title;
        private ListBox _lstResultados;
        private ListBox _lstCaract;
        private Button _btnAbrirModulo;
        private Button _btnAbrirInforme;

        private ModuleInfo _current;

        public VbsirModuleInfoHubForm()
        {
            Text = "Información de módulos (VBSIR)";
            TitleLabel.Text = "INFORMACIÓN DE MÓDULOS";

            BuildRightPanel();

            // Botones de módulos
            foreach (var m in VbsirModuleCatalog.All())
            {
                var b = AddMenuButton(m.Title, "MOD.INFO");
                b.Click += (s, e) => ShowModule(m);
            }

            ApplyPermissions();

            var first = VbsirModuleCatalog.All().FirstOrDefault();
            if (first != null) ShowModule(first);
        }

        private void BuildRightPanel()
        {
            _title = new Label
            {
                Dock = DockStyle.Top,
                Height = 36,
                Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 12f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _pic = new PictureBox
            {
                Dock = DockStyle.Top,
                Height = 260,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.White
            };

            var actions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(0), WrapContents = false };

            _btnAbrirModulo = new Button { Text = "Abrir módulo", Width = 140, Height = 30 };
            _btnAbrirModulo.Click += (s, e) => TryOpenType(_current?.OpenTypeName);

            _btnAbrirInforme = new Button { Text = "Abrir informe clave", Width = 160, Height = 30 };
            _btnAbrirInforme.Click += (s, e) => TryOpenType(_current?.ReportTypeName);

            actions.Controls.Add(_btnAbrirModulo);
            actions.Controls.Add(_btnAbrirInforme);

            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 520,
                SplitterWidth = 8
            };

            var g1 = new GroupBox { Dock = DockStyle.Fill, Text = "Resultados" };
            var g2 = new GroupBox { Dock = DockStyle.Fill, Text = "Características" };

            _lstResultados = new ListBox { Dock = DockStyle.Fill };
            _lstCaract = new ListBox { Dock = DockStyle.Fill };

            g1.Controls.Add(_lstResultados);
            g2.Controls.Add(_lstCaract);

            split.Panel1.Controls.Add(g1);
            split.Panel2.Controls.Add(g2);

            RightPanel.Controls.Add(split);
            RightPanel.Controls.Add(actions);
            RightPanel.Controls.Add(_pic);
            RightPanel.Controls.Add(_title);
        }

        private void ShowModule(ModuleInfo m)
        {
            _current = m;
            _title.Text = m.Title;

            _lstResultados.Items.Clear();
            foreach (var x in m.Resultados) _lstResultados.Items.Add("• " + x);

            _lstCaract.Items.Clear();
            foreach (var x in m.Caracteristicas) _lstCaract.Items.Add("• " + x);

            // imagen
            _pic.Image = null;
            if (!string.IsNullOrWhiteSpace(m.ImageFile))
            {
                AppPaths.EnsureImagesDir();
                var img = ImageLoader.TryLoad(m.ImageFile);
                if (img != null) _pic.Image = img;
            }

            _btnAbrirModulo.Enabled = !string.IsNullOrWhiteSpace(m.OpenTypeName);
            _btnAbrirInforme.Enabled = !string.IsNullOrWhiteSpace(m.ReportTypeName);
        }

        private void TryOpenType(string fullTypeName)
        {
            if (string.IsNullOrWhiteSpace(fullTypeName))
            {
                MessageBox.Show("No hay formulario asociado.");
                return;
            }

            try
            {
                var t = FindType(fullTypeName);
                if (t == null)
                {
                    MessageBox.Show("No encontrado: " + fullTypeName);
                    return;
                }

                // ✅ robustez: exige ctor vacío
                var ctor = t.GetConstructor(Type.EmptyTypes);
                if (ctor == null)
                {
                    MessageBox.Show(
                        "Este formulario requiere parámetros y no puede abrirse directamente.\n\n" +
                        "Ábrelo desde el Hub del módulo correspondiente.",
                        "Abrir",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                var obj = ctor.Invoke(null);
                var f = obj as Form;
                if (f == null)
                {
                    MessageBox.Show("El tipo no es un Form: " + fullTypeName);
                    return;
                }

                RequestOpen(f);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Abrir", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Type FindType(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(fullName, false, true);
                if (t != null) return t;
            }
            return null;
        }
    }
}
