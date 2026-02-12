using System;

public sealed class ColumnInfo
{
    // Nombre de columna
    public string Name { get; set; } = "";
    public string ColumnName { get => Name; set => Name = value ?? ""; }

    // Tipo (texto “TEXT”, “LONG”, “DOUBLE”, “DATETIME”…)
    public string DataType { get; set; } = "";

    // Posición
    public int Ordinal { get; set; }
    public int OrdinalPosition { get => Ordinal; set => Ordinal = value; }

    // Tamaños / precisión
    public int? Size { get; set; }
    public int? MaxLength { get => Size; set => Size = value; }

    public int? NumericPrecision { get; set; }
    public int? Precision { get => NumericPrecision; set => NumericPrecision = value; }

    public int? NumericScale { get; set; }
    public int? Scale { get => NumericScale; set => NumericScale = value; }

    // Flags típicos de schema
    public bool IsNullable { get; set; }
    public bool AllowDBNull { get => IsNullable; set => IsNullable = value; }

    public bool IsPrimaryKey { get; set; }
    public bool IsIdentity { get; set; }  // autonumérico
    public bool IsAutoIncrement { get => IsIdentity; set => IsIdentity = value; }

    public bool IsReadOnly { get; set; }
    public bool IsComputed { get; set; }

    public object DefaultValue { get; set; }

    public string Remarks { get; set; } = "";

    public override string ToString()
    {
        var sz = Size.HasValue ? $"({Size.Value})" : "";
        return $"{Name} {DataType}{sz}";
    }
}
