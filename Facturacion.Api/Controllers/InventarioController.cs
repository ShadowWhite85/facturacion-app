using Facturacion.Api.Data;
using Facturacion.Api.DTOs;
using Facturacion.Api.Models;
using Facturacion.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturacion.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InventarioController(FacturacionDbContext db, InventarioService inventario) : ControllerBase
{
    /// <summary>Stock por bodega. Con soloBajoMinimo=true devuelve solo lo que hay que reponer.</summary>
    [HttpGet("stock")]
    public async Task<ActionResult<List<StockBodegaDto>>> GetStock([FromQuery] bool soloBajoMinimo, CancellationToken ct)
    {
        var query = db.ProductoStocks.Where(s => s.Producto.Activo);
        if (soloBajoMinimo)
            query = query.Where(s => s.StockMinimo > 0 && s.Cantidad <= s.StockMinimo);

        return await query
            .OrderBy(s => s.Producto.Nombre).ThenBy(s => s.BodegaId)
            .Select(s => new StockBodegaDto(s.ProductoId, s.Producto.Codigo, s.Producto.Nombre, s.BodegaId, s.Bodega.Nombre,
                s.Cantidad, s.StockMinimo, s.StockMinimo > 0 && s.Cantidad <= s.StockMinimo))
            .ToListAsync(ct);
    }

    /// <summary>Kardex de un producto: cada entrada y salida con su saldo resultante.</summary>
    [HttpGet("kardex/{productoId:int}")]
    public async Task<ActionResult<List<MovimientoDto>>> GetKardex(int productoId, [FromQuery] int? bodegaId, CancellationToken ct)
    {
        var query = db.MovimientosInventario.Where(m => m.ProductoId == productoId);
        if (bodegaId is not null)
            query = query.Where(m => m.BodegaId == bodegaId);

        return await query
            .OrderBy(m => m.Id)
            .Select(m => new MovimientoDto(m.Id, m.Fecha, m.Bodega.Nombre, m.Tipo, m.Cantidad, m.SaldoResultante,
                m.Factura != null ? m.Factura.Numero : null, m.Detalle, m.Usuario))
            .ToListAsync(ct);
    }

    /// <summary>Registra un ingreso de mercadería (compra) o un ajuste por conteo físico (solo admin).</summary>
    [HttpPost("movimientos")]
    public async Task<ActionResult<MovimientoDto>> RegistrarMovimiento(CrearMovimientoDto dto, CancellationToken ct)
    {
        if (dto.Tipo is not (TipoMovimiento.Ingreso or TipoMovimiento.Ajuste))
            return BadRequest(new { mensaje = "Solo se registran manualmente ingresos y ajustes; las ventas salen de las facturas." });
        if (dto.Tipo == TipoMovimiento.Ingreso && dto.Cantidad <= 0)
            return BadRequest(new { mensaje = "Un ingreso debe ser una cantidad positiva." });
        if (dto.Tipo == TipoMovimiento.Ajuste && !User.IsInRole(nameof(RolUsuario.Admin)))
            return Forbid();
        if (dto.Tipo == TipoMovimiento.Ajuste && string.IsNullOrWhiteSpace(dto.Detalle))
            return BadRequest(new { mensaje = "Un ajuste necesita un motivo." });

        var producto = await db.Productos.FirstOrDefaultAsync(p => p.Id == dto.ProductoId && p.Activo, ct);
        if (producto is null) return NotFound(new { mensaje = "El producto no existe." });
        if (producto.Tipo != TipoProducto.Bien)
            return BadRequest(new { mensaje = "Solo los bienes manejan inventario (los combos usan el stock de sus componentes)." });
        if (!await db.Bodegas.AnyAsync(b => b.Id == dto.BodegaId && b.Activo, ct))
            return BadRequest(new { mensaje = "La bodega no existe." });

        try
        {
            var m = await inventario.RegistrarAsync(dto.ProductoId, dto.BodegaId, dto.Cantidad, dto.Tipo,
                UsuarioActual.Email(User), dto.Detalle, ct: ct);
            await db.SaveChangesAsync(ct);

            var bodega = await db.Bodegas.Where(b => b.Id == m.BodegaId).Select(b => b.Nombre).FirstAsync(ct);
            return new MovimientoDto(m.Id, m.Fecha, bodega, m.Tipo, m.Cantidad, m.SaldoResultante, null, m.Detalle, m.Usuario);
        }
        catch (ReglaNegocioException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    /// <summary>Define el stock mínimo de un producto en una bodega (para alertas de reposición).</summary>
    [HttpPut("minimo/{productoId:int}")]
    public async Task<IActionResult> ActualizarMinimo(int productoId, ActualizarMinimoDto dto, CancellationToken ct)
    {
        var stock = await db.ProductoStocks.FirstOrDefaultAsync(s => s.ProductoId == productoId && s.BodegaId == dto.BodegaId, ct);
        if (stock is null) return NotFound(new { mensaje = "El producto no tiene registro en esa bodega." });

        stock.StockMinimo = dto.StockMinimo;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
