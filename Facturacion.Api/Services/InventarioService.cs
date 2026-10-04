using Facturacion.Api.Data;
using Facturacion.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Facturacion.Api.Services;

/// <summary>
/// Único punto que modifica el stock. Cada cambio actualiza el saldo de <see cref="ProductoStock"/>
/// y deja una línea en el kardex con el saldo resultante, así ambos nunca se descuadran.
/// No llama a SaveChanges: el que invoca decide la transacción.
/// </summary>
public class InventarioService(FacturacionDbContext db)
{
    public async Task<MovimientoInventario> RegistrarAsync(
        int productoId, int bodegaId, int cantidad, TipoMovimiento tipo, string usuario,
        string? detalle = null, Factura? factura = null, CancellationToken ct = default)
    {
        if (cantidad == 0)
            throw new ReglaNegocioException("La cantidad del movimiento no puede ser cero.");

        var stock = db.ProductoStocks.Local.FirstOrDefault(s => s.ProductoId == productoId && s.BodegaId == bodegaId)
            ?? await db.ProductoStocks.FirstOrDefaultAsync(s => s.ProductoId == productoId && s.BodegaId == bodegaId, ct);

        if (stock is null)
        {
            stock = new ProductoStock { ProductoId = productoId, BodegaId = bodegaId };
            db.ProductoStocks.Add(stock);
        }

        if (stock.Cantidad + cantidad < 0)
        {
            var nombre = await db.Productos.Where(p => p.Id == productoId).Select(p => p.Nombre).FirstAsync(ct);
            throw new ReglaNegocioException($"Stock insuficiente para '{nombre}'. Disponible: {stock.Cantidad}.");
        }

        stock.Cantidad += cantidad;

        var movimiento = new MovimientoInventario
        {
            ProductoId = productoId,
            BodegaId = bodegaId,
            Tipo = tipo,
            Cantidad = cantidad,
            SaldoResultante = stock.Cantidad,
            Factura = factura,
            Detalle = detalle,
            Usuario = usuario
        };
        db.MovimientosInventario.Add(movimiento);
        return movimiento;
    }

    /// <summary>Unidades de bienes que consume una venta: los combos se expanden en sus componentes.</summary>
    public static Dictionary<int, int> ExpandirConsumo(IEnumerable<(Producto Producto, int Cantidad)> lineas)
    {
        var consumo = new Dictionary<int, int>();
        foreach (var (producto, cantidad) in lineas)
        {
            switch (producto.Tipo)
            {
                case TipoProducto.Bien:
                    consumo[producto.Id] = consumo.GetValueOrDefault(producto.Id) + cantidad;
                    break;
                case TipoProducto.Combo:
                    foreach (var c in producto.Componentes)
                        consumo[c.ProductoId] = consumo.GetValueOrDefault(c.ProductoId) + c.Cantidad * cantidad;
                    break;
                // Servicio: no consume inventario
            }
        }
        return consumo;
    }
}
