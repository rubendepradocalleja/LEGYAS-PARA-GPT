using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.UI
{
    /// <summary>
    /// Editor genérico para UNA fila (Nuevo/Editar).
    /// Compatible con C# 7.3.
    /// </summary>
    public partial class GenericRowEditForm : Form
    {
        private readonly string _table;
        private readonly DataRow _original; // null => alta nueva
        private readonly List<string> _keys;
        private readonly GenericCrudRepository _crud;
        private readonly DataTable _edit;

        public bool Saved { get; private set; }

        private GenericRowEditForm(string table, DataRow originalOrNull, DataRow schema, IEnumerable<string> keys, string connectionString)
        {
            if (string.IsNullOrWhiteSpace(table)) throw new ArgumentException("table vacío", "table");
            if (schema == null) throw new ArgumentNullException("schema");
            if (keys == null) throw new ArgumentNullException("keys");
            if (string.IsNullOrWhiteSpace(connectionString)) throw new ArgumentException("connectionString vacío", "connectionString");

            InitializeComponent();

            _table = table;
            _original = originalOrNull; // puede ser null (referencia)
            _keys = keys.Where(k => !string.IsNullOrWhiteSpace(k)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            _crud = new GenericCrudRepository(connectionString);

            _edit = schema.Table.Clone();
            var r = _edit.NewRow();

            if (_original != null)
            {
                foreach (DataColumn c in _edit.Columns)
                    r[c.ColumnName] = _original[c.ColumnName];
                Text = "Editar - " + _table;
            }
            else
            {
                Text = "Nuevo - " + _table;
            }

            _edit.Rows.Add(r);
            grid.DataSource = _edit;

            // Si editamos y tenemos PK, la bloqueamos
            if (_original != null && _keys.Count > 0)
            {
                foreach (DataGridViewColumn c in grid.Columns)
                {
                    if (_keys.Contains(c.DataPropertyName, StringComparer.OrdinalIgnoreCase))
                        c.ReadOnly = true;
                }
            }

            btnSave.Click += (s, e) => SaveRow();
            btnCancel.Click += (s, e) => Close();
        }

        public static GenericRowEditForm CreateNew(string table, DataRow schema, IEnumerable<string> keys, string connectionString)
        {
            return new GenericRowEditForm(table, null, schema, keys, connectionString);
        }

        public static GenericRowEditForm CreateEdit(string table, DataRow row, IEnumerable<string> keys, string connectionString)
        {
            if (row == null) throw new ArgumentNullException("row");
            return new GenericRowEditForm(table, row, row, keys, connectionString);
        }

        private void SaveRow()
        {
            try
            {
                grid.EndEdit();

                var row = _edit.Rows[0];
                var values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

                foreach (DataColumn c in _edit.Columns)
                {
                    var v = row[c.ColumnName];
                    values[c.ColumnName] = v == DBNull.Value ? null : v;
                }

                if (_original == null)
                {
                    _crud.Insert(_table, values);
                }
                else
                {
                    var keyVals = BuildKeyDictionary(_original);
                    _crud.Update(_table, values, keyVals);
                }

                Saved = true;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Guardar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private Dictionary<string, object> BuildKeyDictionary(DataRow source)
        {
            var keysToUse = (_keys != null && _keys.Count > 0)
                ? _keys
                : new List<string> { source.Table.Columns[0].ColumnName };

            var keyVals = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            foreach (var k in keysToUse)
            {
                if (!source.Table.Columns.Contains(k)) continue;
                var v = source[k];
                keyVals[k] = v == DBNull.Value ? null : v;
            }

            if (keyVals.Count == 0)
                throw new InvalidOperationException("No se pudo determinar clave para actualizar/borrar.");

            return keyVals;
        }
    }
}
