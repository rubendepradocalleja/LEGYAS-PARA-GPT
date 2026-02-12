using System;

namespace LEGYAS.Crud
{
    /// <summary>
    /// Definición mínima de una pantalla CRUD para una tabla Access.
    /// Esto NO es "azar": cada definición corresponde a una función real del VBSIR (normalmente mantenimiento).
    /// </summary>
    public sealed class CrudDefinition
    {
        public string Key { get; set; }              // Identificador interno (ej: "Taller.Clientes")
        public string Title { get; set; }            // Título para mostrar
        public string TableName { get; set; }        // Tabla Access
        public string PrimaryKey { get; set; }       // Campo PK (opcional; si vacío usamos OleDbCommandBuilder)
        public string DefaultFilter { get; set; }    // WHERE opcional (sin "WHERE")
    }
}
