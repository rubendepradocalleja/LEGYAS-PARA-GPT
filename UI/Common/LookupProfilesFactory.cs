using System;
using System.Collections.Generic;
using LEGYAS.Data;

namespace LEGYAS.UI.Common
{
    /// <summary>
    /// Fábrica de perfiles de lookup (Cliente / Vehículo / Artículo / Proveedor).
    /// Intenta adaptarse a la BD real (LEGYAS o VBSIR antigua) detectando:
    /// - Tabla existente
    /// - PK real (SchemaInspector.TryGetPrimaryKey)
    /// - Columnas típicas para búsqueda
    /// C# 7.3 compatible.
    /// </summary>
    public sealed class LookupProfilesFactory
    {
        private readonly SchemaInspector _schema;

        public LookupProfilesFactory(string connectionString)
        {
            _schema = new SchemaInspector(connectionString);
        }

        public LookupProfile BuildClienteProfile()
        {
            var table = PickFirstExisting(new[] { "RCLIENTE", "CLIENTES", "CLIENTE", "TCLIENTE", "CLIENTES_OLD" });
            if (table == null) return null;

            var cols = _schema.GetColumns(table);
            var pk = _schema.TryGetPrimaryKey(table) ?? PickFirst(cols, "IDCLIENTE", "ID", "CODIGO", "COD", "CLIENTEID");

            var nombre = PickFirst(cols, "NOMBRE", "RAZONSOCIAL", "DENOMINACION", "NOM", "CLIENTE");
            var nif = PickFirst(cols, "NIF", "CIF", "DNI");

            var search = new List<string>();
            AddIf(search, pk);
            AddIf(search, nombre);
            AddIf(search, nif);

            return new LookupProfile
            {
                Title = "Seleccionar cliente",
                Table = table,
                PrimaryKey = pk,
                OrderBy = pk,
                SearchColumns = search.ToArray()
            };
        }

        public LookupProfile BuildVehiculoProfile()
        {
            var table = PickFirstExisting(new[] { "RVEHICULO", "VEHICULOS", "VEHICULO", "TVEHICULO", "VEHICULOS_OLD" });
            if (table == null) return null;

            var cols = _schema.GetColumns(table);
            var pk = _schema.TryGetPrimaryKey(table) ?? PickFirst(cols, "IDVEHICULO", "ID", "CODIGO", "COD", "VEHICULOID");

            var matricula = PickFirst(cols, "MATRICULA", "PLACA", "MAT");
            var bastidor = PickFirst(cols, "BASTIDOR", "VIN");
            var marca = PickFirst(cols, "MARCA");
            var modelo = PickFirst(cols, "MODELO");

            var search = new List<string>();
            AddIf(search, pk);
            AddIf(search, matricula);
            AddIf(search, bastidor);
            AddIf(search, marca);
            AddIf(search, modelo);

            return new LookupProfile
            {
                Title = "Seleccionar vehículo",
                Table = table,
                PrimaryKey = pk,
                OrderBy = pk,
                SearchColumns = search.ToArray()
            };
        }

        public LookupProfile BuildArticuloProfile()
        {
            var table = PickFirstExisting(new[] { "RART", "ARTICULOS", "ARTICULO", "TARTICULO", "RPIEZAS", "RRECAMB", "RECAMBIOS" });
            if (table == null) return null;

            var cols = _schema.GetColumns(table);
            var pk = _schema.TryGetPrimaryKey(table) ?? PickFirst(cols, "IDART", "IDARTICULO", "ID", "CODIGO", "COD", "ARTICULOID");

            var referencia = PickFirst(cols, "REFERENCIA", "REF", "CODIGO", "COD", "CODBARRAS", "EAN");
            var desc = PickFirst(cols, "DESCRIPCION", "DESC", "NOMBRE", "ARTICULO", "DENOMINACION");

            var search = new List<string>();
            AddIf(search, pk);
            AddIf(search, referencia);
            AddIf(search, desc);

            return new LookupProfile
            {
                Title = "Seleccionar artículo",
                Table = table,
                PrimaryKey = pk,
                OrderBy = pk,
                SearchColumns = search.ToArray()
            };
        }

        public LookupProfile BuildProveedorProfile()
        {
            var table = PickFirstExisting(new[] { "RPROV", "PROVEEDORES", "PROVEEDOR", "TPROVEEDOR", "RPROVEEDOR" });
            if (table == null) return null;

            var cols = _schema.GetColumns(table);
            var pk = _schema.TryGetPrimaryKey(table) ?? PickFirst(cols, "IDPROV", "IDPROVEEDOR", "ID", "CODIGO", "COD", "PROVEEDORID");

            var nombre = PickFirst(cols, "NOMBRE", "RAZONSOCIAL", "DENOMINACION", "PROVEEDOR");
            var nif = PickFirst(cols, "NIF", "CIF");

            var search = new List<string>();
            AddIf(search, pk);
            AddIf(search, nombre);
            AddIf(search, nif);

            return new LookupProfile
            {
                Title = "Seleccionar proveedor",
                Table = table,
                PrimaryKey = pk,
                OrderBy = pk,
                SearchColumns = search.ToArray()
            };
        }

        private string PickFirstExisting(string[] candidates)
        {
            foreach (var t in candidates)
            {
                if (_schema.TableExists(t))
                    return t;
            }
            return null;
        }

        private static string PickFirst(HashSet<string> cols, params string[] prefer)
        {
            if (cols == null) return null;

            foreach (var p in prefer)
            {
                if (!string.IsNullOrWhiteSpace(p) && cols.Contains(p))
                    return p;
            }
            return null;
        }

        private static void AddIf(List<string> list, string value)
        {
            if (list == null) return;
            if (string.IsNullOrWhiteSpace(value)) return;
            if (!list.Contains(value))
                list.Add(value);
        }
    }
}
