// DynamicTableCrudForm.cs (COMPLETO)
// - Listado + búsqueda + Alta/Edición/Baja para cualquier tabla (Access/OleDb).
// - NO depende de la firma de constructor de GenericRowEditForm.
//   Usa RowEditDialog.Edit(...) (por reflexión) para abrir el editor genérico.
// C# 7.3 compatible.

using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Repository;
using LEGYAS.UI.Theming;

namespace LEGYAS.UI.Common
{
    public partial class DynamicTableCrudForm : ThemedForm
    {
        private readonly string _cs;
        private readonly LookupProfile _profile;
        private readonly DynamicTableCrudService _svc;

        public DynamicTableCrudForm(string connectionString, LookupProfile profile)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("connectionString vacío", nameof(connectionString));

            if (profile == null)
                throw new ArgumentNullException(nameof(profile));

            if (string.IsNullOrWhiteSpace(profile.Table))
                throw new ArgumentException("profile.Table vacío", nameof(profile));

            if (string.IsNullOrWhiteSpace(profile.PrimaryKey))
                throw new ArgumentException("profile.PrimaryKey vacío", nameof(profile));

            _cs = connectionString;
            _profile = profile;
            _svc = new DynamicTableCrudService(_cs);

            InitializeComponent();

            Text = string.IsNullOrWhiteSpace(profile.Title) ? profile.Table : profile.Title;

            btnBuscar.Click += (s, e) => Reload();
            txtBuscar.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    Reload();
                }
            };

            btnNuevo.Click += (s, e) => Nuevo();
            btnEditar.Click += (s, e) => Editar();
            btnEliminar.Click += (s, e) => Eliminar();
            btnCerrar.Click += (s, e) => Close();

            grid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0) Editar();
            };

            Reload();
        }

        private void Reload()
        {
            try
            {
                var q = (txtBuscar.Text ?? "").Trim();

                DataTable dt = string.IsNullOrWhiteSpace(q)
                    ? _svc.LoadTop(_profile.Table, 300, _profile.OrderBy ?? _profile.PrimaryKey)
                    : _svc.SearchTop(_profile.Table, 300, _profile.OrderBy ?? _profile.PrimaryKey, q, _profile.SearchColumns);

                grid.DataSource = dt;
                lblEstado.Text = "Registros: " + dt.Rows.Count;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Cargar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private DataRowView CurrentRowView()
        {
            return grid.CurrentRow != null ? grid.CurrentRow.DataBoundItem as DataRowView : null;
        }

        private object CurrentPkValue()
        {
            var drv = CurrentRowView();
            if (drv == null) return null;

            if (!drv.Row.Table.Columns.Contains(_profile.PrimaryKey))
                return null;

            return drv.Row[_profile.PrimaryKey];
        }

        private void Nuevo()
        {
            try
            {
                // Estructura de tabla (1 fila para obtener columnas)
                var dt = _svc.LoadTop(_profile.Table, 1, _profile.PrimaryKey);

                // Si la tabla está vacía, dt tendrá 0 rows pero SÍ columnas; NewRow funciona igual.
                var row = dt.NewRow();
                dt.Rows.Add(row);

                // Editar
                if (!RowEditDialog.Edit(row, this))
                    return;

                // Convertir a diccionario (Insert omitirá PK si es autonum)
                var values = RowToDictionary(row);

                _svc.Insert(_profile.Table, _profile.PrimaryKey, values);

                Reload();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Nuevo", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Editar()
        {
            try
            {
                var pk = CurrentPkValue();
                if (pk == null || pk == DBNull.Value)
                {
                    MessageBox.Show(this, "Selecciona un registro.", "Editar", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var row = _svc.GetById(_profile.Table, _profile.PrimaryKey, pk);
                if (row == null)
                {
                    MessageBox.Show(this, "No se encontró el registro.", "Editar", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (!RowEditDialog.Edit(row, this))
                    return;

                var values = RowToDictionary(row);

                _svc.Update(_profile.Table, _profile.PrimaryKey, pk, values);

                Reload();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Editar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Eliminar()
        {
            try
            {
                var pk = CurrentPkValue();
                if (pk == null || pk == DBNull.Value)
                {
                    MessageBox.Show(this, "Selecciona un registro.", "Eliminar", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                if (MessageBox.Show(this, "¿Eliminar el registro seleccionado?", "Eliminar",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;

                _svc.Delete(_profile.Table, _profile.PrimaryKey, pk);

                Reload();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Eliminar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Dictionary<string, object> RowToDictionary(DataRow row)
        {
            var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            foreach (DataColumn c in row.Table.Columns)
                dict[c.ColumnName] = row[c.ColumnName];

            return dict;
        }
    }
}
