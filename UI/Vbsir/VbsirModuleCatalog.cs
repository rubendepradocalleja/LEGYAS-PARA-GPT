using System.Collections.Generic;

namespace LEGYAS.UI.Vbsir
{
    public static class VbsirModuleCatalog
    {
        public static List<ModuleInfo> All()
        {
            return new List<ModuleInfo>
            {
                new ModuleInfo
                {
                    Key="TALLER",
                    Title="Taller",
                    ImageFile="Modulo Taller.png",
                    Resultados = new List<string>
                    {
                        "Valoración de la orden de trabajo o reparación.",
                        "Emisión de facturas al contado.",
                        "Emisión de facturas a crédito.",
                        "Informe diario de actividad del taller valorado con separación por estado/tipo/actividad.",
                        "Parte diario de actividad. Consulta de ficha de taller por vehículo."
                    },
                    Caracteristicas = new List<string>
                    {
                        "Flexibilidad y gran facilidad de manejo.",
                        "Fichero de operarios, vehículos y clientes relacionados.",
                        "Integración con recambios y contabilidad.",
                        "Transfiere piezas desde recambios con actualización de stock.",
                        "Control de imputaciones y tiempos a órdenes.",
                        "Diferenciación de actividad: mecánica / chapa / pintura.",
                        "Transfiere transacciones a contabilidad previa comprobación.",
                        "Ratios de empleo, productividad y rentabilidad por operario."
                    },
                    // si quieres abrir directo:
                    OpenTypeName="LEGYAS.UI.Vbsir.TallerHubForm",
                    ReportTypeName="LEGYAS.Taller.TallerInformeDiarioValoradoForm"
                },

                new ModuleInfo
                {
                    Key="CONTABILIDAD",
                    Title="Contabilidad",
                    ImageFile=null,
                    Resultados = new List<string>
                    {
                        "Diarios oficiales.",
                        "Extractos de cuentas.",
                        "Balance de comprobación de sumas y saldos.",
                        "Cuenta de explotación y balance de situación.",
                        "Regularización y cierre automático del ejercicio.",
                        "Apertura automática de ejercicio.",
                        "Libros / listados de IVA e informes."
                    },
                    Caracteristicas = new List<string>
                    {
                        "Operativa sencilla con alto grado de prestaciones.",
                        "Plan contable flexible (hasta 6 niveles).",
                        "Apuntes en tiempo real.",
                        "Múltiples empresas (hasta 99).",
                        "Modificar apuntes en diarios de cualquier fecha.",
                        "Crear cuentas durante la introducción de apuntes.",
                        "Iniciar nuevo ejercicio sin cerrar el presente."
                    },
                    OpenTypeName="LEGYAS.UI.Vbsir.ContabilidadHubForm"
                },

                new ModuleInfo
                {
                    Key="RECAMBIOS",
                    Title="Almacén de Recambios",
                    ImageFile="Modulo Recambios.png",
                    Resultados = new List<string>
                    {
                        "Generación de documento por transacción de almacén.",
                        "Facturación / albaranes (contado y crédito).",
                        "Informes de pendientes de facturar y actividad diaria valorada.",
                        "Inventarios (rotativo y general) + valoración.",
                        "Reaprovisionamiento + propuesta de pedido."
                    },
                    Caracteristicas = new List<string>
                    {
                        "Gestión completa de entradas/salidas/ajustes/intercentro/taller.",
                        "Documento por transacción con numeración por tipo.",
                        "Integración contable mediante pre-asientos.",
                        "Inventarios con informes valorados y diferencias.",
                        "Sistema paramétrico configurable por el usuario."
                    },
                    OpenTypeName="LEGYAS.UI.Vbsir.RecambiosHubForm"
                },

                new ModuleInfo
                {
                    Key="COMERCIAL",
                    Title="Gestión Comercial",
                    ImageFile=null,
                    Resultados = new List<string>
                    {
                        "Documento por transacción.",
                        "Actividad diaria valorada por tipo y modelo.",
                        "Inventario permanente valorado.",
                        "Propuesta de operación en venta.",
                        "Análisis de beneficio por operación."
                    },
                    Caracteristicas = new List<string>
                    {
                        "Gestión de inventario de vehículos (nuevo/ocasión) y antigüedad.",
                        "Expediente de operación con análisis de beneficios.",
                        "Venta y operaciones de cambio.",
                        "Actualiza valor de inventario con mejoras."
                    },
                    OpenTypeName="LEGYAS.UI.Vbsir.ComercialHubForm"
                },

                new ModuleInfo
                {
                    Key="RECIBOS",
                    Title="Gestión de recibos",
                    ImageFile=null,
                    Resultados = new List<string>
                    {
                        "Emisión de recibos con domiciliación bancaria por concepto.",
                        "Relación de bancos por código u orden alfabético.",
                        "Informes de cartera por banco/cliente/vencimiento/número.",
                        "Impagados y vencimientos pendientes."
                    },
                    Caracteristicas = new List<string>
                    {
                        "Enlaza con facturación de recambios y taller generando recibos por factura emitida."
                    },
                    OpenTypeName="LEGYAS.UI.Vbsir.RecibosHubForm",
                    ReportTypeName="LEGYAS.Recibos.RecibosListadoForm"
                },

                new ModuleInfo
                {
                    Key="INTEGRACION",
                    Title="Integración Contable",
                    ImageFile=null,
                    Resultados = new List<string>
                    {
                        "Diario de comprobación contable por transacciones de recambios y taller.",
                        "Contabilización automática por periodo a cuentas definidas.",
                        "Libros registro de IVA de facturas emitidas y recibidas."
                    },
                    Caracteristicas = new List<string>
                    {
                        "Tabla de configuración: qué transacciones contabilizar automáticamente.",
                        "Plan contable configurable y modalidad de contabilización.",
                        "Diarios de transacciones diarios/semanales/mensuales.",
                        "Genera automáticamente registros de IVA."
                    },
                    OpenTypeName="LEGYAS.UI.Vbsir.IntegracionContableHubForm",
ReportTypeName="LEGYAS.Contabilidad.DiarioComprobacionForm"
                }
            };
        }
    }
}
