<# 
Archivo: tools/ScaffoldModules.ps1
Propósito:
- Genera automáticamente Forms WinForms (Form.cs + .Designer.cs) heredando de Legyas.Core.LegyasModuleForm
- Compatible con .NET Framework (NO usa PlaceholderText)

Uso:
1) Copia este script dentro de tu repo (por ejemplo: tools\ScaffoldModules.ps1)
2) Copia el JSON de módulos a tools\modules_taller_recambios.json
3) Ejecuta en PowerShell desde la raíz del proyecto (donde está el .csproj):
   powershell -ExecutionPolicy Bypass -File .\tools\ScaffoldModules.ps1 -ProjectRoot . -BaseNamespace "Legyas"
#>

param(
  [Parameter(Mandatory=$true)]
  [string]$ProjectRoot,
  [Parameter(Mandatory=$true)]
  [string]$BaseNamespace,
  [string]$ModulesJsonPath = ".\tools\modules_taller_recambios.json"
)

function Ensure-Dir([string]$Path) {
  if (-not (Test-Path $Path)) { New-Item -ItemType Directory -Path $Path | Out-Null }
}

function Write-FileUtf8NoBom([string]$Path, [string]$Content) {
  $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
  [System.IO.File]::WriteAllText($Path, $Content, $utf8NoBom)
}

$fullRoot = Resolve-Path $ProjectRoot
$modulesPath = Join-Path $fullRoot $ModulesJsonPath

if (-not (Test-Path $modulesPath)) {
  throw "No existe el JSON de módulos: $modulesPath"
}

$modules = Get-Content $modulesPath -Raw | ConvertFrom-Json

foreach ($m in $modules) {
  $folder = [string]$m.folder
  $name   = [string]$m.name
  $title  = [string]$m.title

  if ([string]::IsNullOrWhiteSpace($folder) -or [string]::IsNullOrWhiteSpace($name)) {
    Write-Host "Saltando entrada inválida: $($m | ConvertTo-Json -Compress)"
    continue
  }

  $targetDir = Join-Path $fullRoot $folder
  Ensure-Dir $targetDir

  $ns = "$BaseNamespace.$folder"
  $formPath = Join-Path $targetDir "$name.cs"
  $designerPath = Join-Path $targetDir "$name.Designer.cs"

  if (Test-Path $formPath) {
    Write-Host "Existe (no se toca): $formPath"
  } else {
    $formCs = @"
using System;
using System.Windows.Forms;
using Legyas.Core;

namespace $ns
{
    public partial class $name : LegyasModuleForm
    {
        public $name()
        {
            InitializeComponent();
        }

        protected override void OnEmpresaChanged()
        {
            lblEmpresa.Text = `"Empresa: {EmpresaCodigo} - {EmpresaNombre} (ID={EmpresaId})`";
            Refrescar();
        }

        public override void Refrescar()
        {
            // TODO: implementar carga real
            dgv.Rows.Clear();
        }

        private void btnAccion_Click(object sender, EventArgs e)
        {
            // TODO: acción principal (buscar/nuevo/ver según módulo)
            Refrescar();
        }
    }
}
"@
    Write-FileUtf8NoBom $formPath $formCs
    Write-Host "Creado: $formPath"
  }

  if (Test-Path $designerPath) {
    Write-Host "Existe (no se toca): $designerPath"
  } else {
    $designerCs = @"
using System.Windows.Forms;

namespace $ns
{
    partial class $name
    {
        private Label lblTitulo;
        private Label lblEmpresa;
        private Button btnAccion;
        private DataGridView dgv;

        private void InitializeComponent()
        {
            lblTitulo = new Label();
            lblEmpresa = new Label();
            btnAccion = new Button();
            dgv = new DataGridView();

            SuspendLayout();

            lblTitulo.AutoSize = true;
            lblTitulo.Font = new System.Drawing.Font(`"Segoe UI`", 12F, System.Drawing.FontStyle.Bold);
            lblTitulo.Location = new System.Drawing.Point(16, 12);
            lblTitulo.Text = `"$title`";

            lblEmpresa.AutoSize = true;
            lblEmpresa.Location = new System.Drawing.Point(18, 42);
            lblEmpresa.Text = `"Empresa: -`";

            btnAccion.Location = new System.Drawing.Point(18, 68);
            btnAccion.Text = `"Acción`";
            btnAccion.Click += btnAccion_Click;

            dgv.Location = new System.Drawing.Point(18, 104);
            dgv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            dgv.Width = 900;
            dgv.Height = 520;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.ReadOnly = true;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            Controls.Add(lblTitulo);
            Controls.Add(lblEmpresa);
            Controls.Add(btnAccion);
            Controls.Add(dgv);

            Text = `"$name`";
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(960, 650);

            ResumeLayout(false);
            PerformLayout();
        }
    }
}
"@
    Write-FileUtf8NoBom $designerPath $designerCs
    Write-Host "Creado: $designerPath"
  }
}

Write-Host "DONE. Revisa el Explorador de Soluciones y compila."
