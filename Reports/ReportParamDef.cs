namespace LEGYAS.Reports
{
    /// <summary>
    /// Definición de un parámetro de informe.
    /// Incluye helpers usados por BuiltInReports (Empresa/Desde/Hasta/String...).
    /// </summary>
    public sealed class ReportParamDef
    {
        public string Name { get; set; }           // nombre lógico
        public string Label { get; set; }          // etiqueta UI
        public ReportParamType Type { get; set; }  // tipo
        public string Default { get; set; }        // ej: TODAY-30 / TODAY / 0 / "" / true
        public bool Required { get; set; } = true; // (hoy no se usa en la UI)

        // =========================
        // Helpers (compat)
        // =========================

        /// <summary>
        /// Empresa actual (AUTO se sustituye por AppState.EmpresaId en ReportRunnerForm).
        /// </summary>
        public static ReportParamDef Empresa()
            => new ReportParamDef
            {
                Name = "EmpresaId",
                Label = "Empresa",
                Type = ReportParamType.Int,
                Default = "AUTO",
                Required = true
            };

        public static ReportParamDef Desde(string @default = "TODAY-30")
            => new ReportParamDef
            {
                Name = "Desde",
                Label = "Desde",
                Type = ReportParamType.Date,
                Default = string.IsNullOrWhiteSpace(@default) ? "TODAY-30" : @default.Trim(),
                Required = true
            };

        public static ReportParamDef Hasta(string @default = "TODAY")
            => new ReportParamDef
            {
                Name = "Hasta",
                Label = "Hasta",
                Type = ReportParamType.Date,
                Default = string.IsNullOrWhiteSpace(@default) ? "TODAY" : @default.Trim(),
                Required = true
            };

        public static ReportParamDef String(string name, string @default = "")
            => new ReportParamDef
            {
                Name = name ?? "",
                Label = name ?? "",
                Type = ReportParamType.String,
                Default = @default ?? "",
                Required = true
            };

        // Alias por compatibilidad si tu BuiltInReports usa el nombre viejo
        public static ReportParamDef StringDef(string name, string @default = "")
            => String(name, @default);
    }
}
