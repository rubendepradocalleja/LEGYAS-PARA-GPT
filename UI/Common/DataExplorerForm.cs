// DataExplorerForm.cs (COMPLETO)
// Explorador de base de datos:
// - Lista tablas
// - Muestra columnas y PK
// - Abre CRUD universal (DynamicTableCrudForm) para la tabla seleccionada
// C# 7.3 compatible.

using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Repository;
using LEGYAS.UI.Theming;

namespace LEGYAS.UI.Common
{
    public partial class DataExplorerForm : ThemedForm
    {
        private readonly string _cs;
        private readonly SchemaInspector _schema;
        private readonly DynamicTableCrudService _crud;
        private readonly TableProfileBuilder _profileBuilder;

        public DataExplorerForm(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("connectionString vacío", nameof(connectionString));

            _cs = connectionString;

            _schema = new SchemaInspector(_cs);
            _crud = new DynamicTableCrudService(_cs);
            _profileBuilder = new TableProfileBuilder(_cs);

            InitializeComponent();

            btnReload.Click += (s, e) => LoadTables();
            btnOpenCrud.Click += (s, e) => OpenCrudForSelected();
            btnClose.Click += (s, e) => Close();

            lstTables.SelectedIndexChanged += (s, e) => RefreshSelectedTableInfo();
            lstTables.DoubleClick += (s, e) => OpenCrudForSelected();

            txtFilter.TextChanged += (s, e) => ApplyFilter();

            LoadTables();
        }

        private List<string> _allTables = new List<string>();

        private void LoadTables()
        {
            try
            {
                _allTables = new List<string>(_schema.GetUserTables());
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Cargar tablas", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplyFilter()
        {
            var f = (txtFilter.Text ?? "").Trim();
            lstTables.BeginUpdate();
            lstTables.Items.Clear();

            foreach (var t in _allTables)
            {
                if (f.Length == 0 || t.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0)
                    lstTables.Items.Add(t);
            }

            lstTables.EndUpdate();

            if (lstTables.Items.Count > 0 && lstTables.SelectedIndex < 0)
                lstTables.SelectedIndex = 0;
            else
                RefreshSelectedTableInfo();
        }

        private string SelectedTable()
        {
            return lstTables.SelectedItem as string;
        }

        private void RefreshSelectedTableInfo()
        {
            try
            {
                var table = SelectedTable();
                if (string.IsNullOrWhiteSpace(table))
                {
                    txtPk.Text = "";
                    gridCols.DataSource = null;
                    gridSample.DataSource = null;
                    return;
                }

                var pk = _schema.TryGetPrimaryKey(table) ?? "";
                txtPk.Text = pk;

                // Columns table
                var cols = _schema.GetColumns(table);
                var dtCols = new DataTable();
                dtCols.Columns.Add("Column");
                foreach (var c in cols)
                    dtCols.Rows.Add(c);

                gridCols.DataSource = dtCols;

                // Sample
                var sample = _crud.LoadTop(table, 50, pk);
                gridSample.DataSource = sample;

                lblStatus.Text = "Tabla: " + table + " | Columnas: " + cols.Count + " | Muestra: " + sample.Rows.Count;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Info tabla", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenCrudForSelected()
        {
            try
            {
                var table = SelectedTable();
                if (string.IsNullOrWhiteSpace(table))
                {
                    MessageBox.Show(this, "Selecciona una tabla.", "Abrir", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var profile = _profileBuilder.BuildForTable(table, "CRUD: " + table);
                if (profile == null || string.IsNullOrWhiteSpace(profile.PrimaryKey))
                {
                    MessageBox.Show(this,
                        "No se pudo detectar una PK para esta tabla.\n\nEl CRUD universal requiere PK para editar/eliminar.\n(Se puede ampliar a modo solo-lectura si lo quieres).",
                        "Abrir", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                using (var f = new DynamicTableCrudForm(_cs, profile))
                    f.ShowDialog(this);

                // refrescar por si han cambiado datos
                RefreshSelectedTableInfo();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Abrir CRUD", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
