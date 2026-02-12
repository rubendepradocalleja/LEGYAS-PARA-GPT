using System;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace LEGYAS.UI.Common
{
    public static class RowEditDialog
    {
        public static bool Edit(DataRow row, IWin32Window owner)
        {
            if (row == null) throw new ArgumentNullException(nameof(row));

            var form = CreateGenericRowEditForm(row);
            if (form == null)
                throw new InvalidOperationException("No se encontró un formulario 'GenericRowEditForm' cargado en la solución.");

            using (form)
            {
                var dr = owner == null ? form.ShowDialog() : form.ShowDialog(owner);
                return dr == DialogResult.OK;
            }
        }

        private static Form CreateGenericRowEditForm(DataRow row)
        {
            Type t = null;

            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    t = asm.GetTypes().FirstOrDefault(x => x != null && x.IsClass && !x.IsAbstract && x.Name == "GenericRowEditForm");
                    if (t != null) break;
                }
                catch { }
            }

            if (t == null) return null;

            // (DataRow)
            var ctor = t.GetConstructor(new[] { typeof(DataRow) });
            if (ctor != null)
                return (Form)ctor.Invoke(new object[] { row });

            // (DataRowView)
            ctor = t.GetConstructor(new[] { typeof(System.Data.DataRowView) });
            if (ctor != null)
            {
                var dt = row.Table.Clone();
                var r = dt.NewRow();
                foreach (DataColumn c in row.Table.Columns) r[c.ColumnName] = row[c.ColumnName];
                dt.Rows.Add(r);
                var drv = dt.DefaultView[0];
                return (Form)ctor.Invoke(new object[] { drv });
            }

            // (object)
            ctor = t.GetConstructor(new[] { typeof(object) });
            if (ctor != null)
                return (Form)ctor.Invoke(new object[] { row });

            // (DataRow, string)
            ctor = t.GetConstructor(new[] { typeof(DataRow), typeof(string) });
            if (ctor != null)
                return (Form)ctor.Invoke(new object[] { row, row.Table.TableName });

            // ctor vacío + set property
            ctor = t.GetConstructor(Type.EmptyTypes);
            if (ctor != null)
            {
                var f = (Form)ctor.Invoke(null);

                if (!TrySet(f, "Row", row) &&
                    !TrySet(f, "DataRow", row) &&
                    !TrySet(f, "CurrentRow", row) &&
                    !TrySet(f, "TargetRow", row))
                {
                    var mi = t.GetMethod("SetRow",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                        null, new[] { typeof(DataRow) }, null);

                    if (mi != null) mi.Invoke(f, new object[] { row });
                }

                return f;
            }

            return null;
        }

        private static bool TrySet(Form f, string propName, DataRow row)
        {
            var p = f.GetType().GetProperty(propName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (p == null || !p.CanWrite) return false;

            if (p.PropertyType.IsAssignableFrom(typeof(DataRow)))
            {
                p.SetValue(f, row, null);
                return true;
            }

            return false;
        }
    }
}
