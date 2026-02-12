namespace LEGYAS.Config
{
    /// <summary>
    /// Centraliza nombres de tablas/columnas. Ajusta aquí si tu BD usa otros nombres.
    /// </summary>
    public static class CatalogTables
    {
        // Órdenes
        public const string OrdenTabla = "RORDEN";
        public const string OrdenPk = "IDORDEN";

        public const string OrdenLineasTabla = "RORDENLI";
        public const string OrdenLineasFk = "IDORDEN";

        // Clientes (AJUSTAR SI ES NECESARIO)
        public const string ClienteTabla = "RCLIENTE";
        public const string ClientePk = "IDCLIENTE";
        public const string ClienteNombre = "NOMBRE";

        // Vehículos (AJUSTAR SI ES NECESARIO)
        public const string VehiculoTabla = "RVEHICULO";
        public const string VehiculoPk = "IDVEHICULO";
        public const string VehiculoNombre = "MATRICULA";

        // Facturas (AJUSTAR A TUS TABLAS REALES)
        public const string FacturaTabla = "RFACT";
        public const string FacturaPk = "IDFACT";
        public const string FacturaLineasTabla = "RFACTLI";
        public const string FacturaLineasFk = "IDFACT";
    }
}
