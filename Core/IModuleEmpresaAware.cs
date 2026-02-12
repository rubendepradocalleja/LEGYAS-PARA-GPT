// Archivo: Core/IModuleEmpresaAware.cs  (o Core/Interfaces_Modules.cs)
// FIX: namespace a 'LEGYAS.Core'
namespace LEGYAS.Core
{
    public interface IModuleEmpresaAware
    {
        void SetEmpresa(int empresaId, string empresaCodigo, string empresaNombre);
    }
}

// Archivo: Core/IRefreshableModule.cs  (o en el mismo archivo)
// FIX: namespace a 'LEGYAS.Core'
namespace LEGYAS.Core
{
    public interface IRefreshableModule
    {
        void Refrescar();
    }
}
