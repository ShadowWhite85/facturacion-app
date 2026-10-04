using Facturacion.Api.Data;
using Facturacion.Api.Models;
using Facturacion.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Facturacion.Tests;

/// <summary>
/// SQLite en memoria (a diferencia de InMemory, soporta transacciones, índices únicos y CHECK reales).
/// Trae los datos semilla: tarifas, bodegas, puntos de emisión 001-001/001-002/002-001 y clientes.
/// </summary>
public abstract class BaseDatosPrueba : IDisposable
{
    private readonly SqliteConnection _conexion;
    protected readonly FacturacionDbContext Db;
    protected readonly InventarioService Inventario;
    protected readonly FacturaService Facturas;

    protected const int ConsumidorFinal = 1;
    protected const int ClienteRuc = 2;
    protected const int BodegaMatriz = 1;
    protected const int BodegaSucursal = 2;
    protected const int PuntoMatriz = 1;      // 001-001
    protected const int PuntoSucursal = 3;    // 002-001
    protected const int Iva0 = 1, Iva12 = 2, Iva15 = 3, Iva5 = 4;

    protected BaseDatosPrueba()
    {
        _conexion = new SqliteConnection("Data Source=:memory:");
        _conexion.Open();

        Db = new FacturacionDbContext(new DbContextOptionsBuilder<FacturacionDbContext>().UseSqlite(_conexion).Options);
        Db.Database.EnsureCreated();

        Inventario = new InventarioService(Db);
        Facturas = new FacturaService(Db, Inventario);
    }

    /// <summary>Crea un bien con stock inicial (vía kardex) en la bodega indicada.</summary>
    protected async Task<Producto> CrearBienAsync(string codigo, decimal precio, int stock,
        int tarifaIvaId = Iva15, int bodegaId = BodegaMatriz)
    {
        var producto = new Producto { Codigo = codigo, Nombre = $"Producto {codigo}", Precio = precio, TarifaIvaId = tarifaIvaId };
        Db.Productos.Add(producto);
        await Db.SaveChangesAsync();

        if (stock > 0)
        {
            await Inventario.RegistrarAsync(producto.Id, bodegaId, stock, TipoMovimiento.SaldoInicial, "test");
            await Db.SaveChangesAsync();
        }
        return producto;
    }

    protected async Task<int> StockAsync(int productoId, int bodegaId = BodegaMatriz) =>
        await Db.ProductoStocks.Where(s => s.ProductoId == productoId && s.BodegaId == bodegaId)
            .Select(s => s.Cantidad).FirstOrDefaultAsync();

    protected static Facturacion.Api.DTOs.CrearFacturaDto Venta(int clienteId, params (int ProductoId, int Cantidad)[] lineas) => new()
    {
        ClienteId = clienteId,
        Detalles = lineas.Select(l => new Facturacion.Api.DTOs.CrearDetalleFacturaDto { ProductoId = l.ProductoId, Cantidad = l.Cantidad }).ToList()
    };

    protected static Facturacion.Api.DTOs.CrearFacturaDto VentaEn(int puntoEmisionId, int clienteId, params (int ProductoId, int Cantidad)[] lineas)
    {
        var dto = Venta(clienteId, lineas);
        dto.PuntoEmisionId = puntoEmisionId;
        return dto;
    }

    public void Dispose()
    {
        Db.Dispose();
        _conexion.Dispose();
        GC.SuppressFinalize(this);
    }
}
