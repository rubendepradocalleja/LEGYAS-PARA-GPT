using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;

namespace LEGYAS.Tools
{
    public static class CsvExporter
    {
        public static void ExportDataViewToCsv(DataView view, string filePath, char separator)
        {
            using (var sw = new StreamWriter(filePath, false, Encoding.UTF8))
            {
                var cols = view.Table.Columns.Cast<DataColumn>()
                    .Select(c => c.ColumnName);

                sw.WriteLine(string.Join(separator.ToString(), cols));

                foreach (DataRowView r in view)
                {
                    var vals = r.Row.ItemArray.Select(v => v.ToString());
                    sw.WriteLine(string.Join(separator.ToString(), vals));
                }
            }
        }
    }
}
