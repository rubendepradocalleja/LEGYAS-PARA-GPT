using System;
using System.Data;
using ClosedXML.Excel;

namespace LEGYAS.Utils
{
    public static class ExcelExport
    {
        public static void ExportDataTableToXlsx(DataTable dt, string filePath, string sheetName = "Datos")
        {
            if (dt == null) throw new ArgumentNullException(nameof(dt));
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentNullException(nameof(filePath));

            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add(string.IsNullOrWhiteSpace(sheetName) ? "Datos" : sheetName);

                // Cabeceras
                for (int c = 0; c < dt.Columns.Count; c++)
                {
                    ws.Cell(1, c + 1).SetValue(dt.Columns[c].ColumnName);
                    ws.Cell(1, c + 1).Style.Font.Bold = true;
                }

                // Datos
                for (int r = 0; r < dt.Rows.Count; r++)
                {
                    for (int c = 0; c < dt.Columns.Count; c++)
                    {
                        object v = dt.Rows[r][c];
                        var cell = ws.Cell(r + 2, c + 1);

                        if (v == null || v == DBNull.Value)
                        {
                            cell.SetValue(string.Empty);
                        }
                        else if (v is DateTime)
                        {
                            cell.SetValue((DateTime)v);
                        }
                        else if (v is bool)
                        {
                            cell.SetValue((bool)v);
                        }
                        else if (IsNumber(v))
                        {
                            cell.SetValue(Convert.ToDouble(v));
                        }
                        else
                        {
                            cell.SetValue(Convert.ToString(v) ?? string.Empty);
                        }
                    }
                }

                ws.Columns().AdjustToContents();
                wb.SaveAs(filePath);
            }
        }

        private static bool IsNumber(object v)
        {
            return v is byte || v is sbyte ||
                   v is short || v is ushort ||
                   v is int || v is uint ||
                   v is long || v is ulong ||
                   v is float || v is double ||
                   v is decimal;
        }
    }
}
