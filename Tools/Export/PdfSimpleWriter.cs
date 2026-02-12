using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LEGYAS.Tools.Export
{
    internal sealed class PdfSimpleWriter
    {
        private readonly List<string> _objects = new List<string>();

        public int AddObject(string body)
        {
            _objects.Add(body);
            return _objects.Count; // object number (1-based)
        }

        public void Save(string path, int catalogObjNum)
        {
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (var bw = new BinaryWriter(fs, Encoding.ASCII))
            {
                bw.Write(Encoding.ASCII.GetBytes("%PDF-1.4\n"));

                var offsets = new List<long> { 0 }; // xref requires obj 0
                for (int i = 0; i < _objects.Count; i++)
                {
                    offsets.Add(fs.Position);
                    var n = i + 1;

                    WriteAscii(bw, $"{n} 0 obj\n");
                    WriteAscii(bw, _objects[i]);
                    if (!_objects[i].EndsWith("\n")) WriteAscii(bw, "\n");
                    WriteAscii(bw, "endobj\n");
                }

                var xrefPos = fs.Position;
                WriteAscii(bw, "xref\n");
                WriteAscii(bw, $"0 {_objects.Count + 1}\n");
                WriteAscii(bw, "0000000000 65535 f \n");
                for (int i = 1; i < offsets.Count; i++)
                    WriteAscii(bw, offsets[i].ToString("0000000000") + " 00000 n \n");

                WriteAscii(bw, "trailer\n");
                WriteAscii(bw, $"<< /Size {_objects.Count + 1} /Root {catalogObjNum} 0 R >>\n");
                WriteAscii(bw, "startxref\n");
                WriteAscii(bw, xrefPos.ToString() + "\n");
                WriteAscii(bw, "%%EOF\n");
            }
        }

        private static void WriteAscii(BinaryWriter bw, string s)
        {
            bw.Write(Encoding.ASCII.GetBytes(s));
        }
    }

    internal static class PdfText
    {
        public static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        }
    }
}
