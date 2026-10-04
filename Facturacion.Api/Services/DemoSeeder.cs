using Facturacion.Api.Data;
using Facturacion.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Facturacion.Api.Services;

/// <summary>
/// Carga el stock inicial de los productos demo como movimientos de kardex ("SaldoInicial"),
/// solo para los que aún no tienen saldo en esa bodega. Es idempotente.
/// </summary>
public static class DemoSeeder
{
    private static readonly (int ProductoId, int BodegaId, int Cantidad, int Minimo)[] StockInicial =
    [
        (1, 1, 8, 2), (2, 1, 3, 1), (3, 1, 15, 3), (5, 1, 500, 10),
        (6, 1, 24, 12), (7, 1, 24, 12), (8, 1, 18, 9), (9, 1, 24, 12), (10, 1, 12, 6),
        (6, 2, 10, 5), (7, 2, 10, 5), (9, 2, 6, 3)
    ];

    public static async Task CargarStockInicialAsync(FacturacionDbContext db, CancellationToken ct = default)
    {
        var inventario = new InventarioService(db);
        var existentes = await db.ProductoStocks
            .Select(s => new { s.ProductoId, s.BodegaId })
            .ToListAsync(ct);

        foreach (var (productoId, bodegaId, cantidad, minimo) in StockInicial)
        {
            if (existentes.Any(e => e.ProductoId == productoId && e.BodegaId == bodegaId))
                continue;
            if (!await db.Productos.AnyAsync(p => p.Id == productoId && p.Tipo == TipoProducto.Bien, ct))
                continue;

            await inventario.RegistrarAsync(productoId, bodegaId, cantidad, TipoMovimiento.SaldoInicial,
                "sistema", "Inventario inicial de demostración", ct: ct);
            db.ProductoStocks.Local.First(s => s.ProductoId == productoId && s.BodegaId == bodegaId).StockMinimo = minimo;
        }

        await db.SaveChangesAsync(ct);
    }
}
