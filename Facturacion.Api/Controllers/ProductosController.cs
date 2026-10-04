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
public class ProductosController(FacturacionDbContext db, InventarioService inventario) : ControllerBase
{
    /// <summary>Lista productos con su tarifa de IVA y stock total, con búsqueda opcional por nombre o código.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ProductoDto>>> GetAll([FromQuery] string? busqueda, CancellationToken ct)
    {
        var query = ConsultaCompleta().Where(p => p.Activo);

        if (!string.IsNullOrWhiteSpace(busqueda))
            query = query.Where(p => p.Nombre.Contains(busqueda) || p.Codigo.Contains(busqueda));

        var productos = await query.OrderBy(p => p.Nombre).ToListAsync(ct);
        return productos.Select(MapearDto).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductoDto>> GetById(int id, CancellationToken ct)
    {
        var producto = await ConsultaCompleta().FirstOrDefaultAsync(p => p.Id == id, ct);
        return producto is null ? NotFound() : MapearDto(producto);
    }

    /// <summary>Crea un producto. Si es un bien con stock inicial, entra al kardex de la Bodega Matriz. Solo admin.</summary>
    [HttpPost]
    [Authorize(Roles = nameof(RolUsuario.Admin))]
    public async Task<ActionResult<ProductoDto>> Create(CrearProductoDto dto, CancellationToken ct)
    {
        if (await db.Productos.AnyAsync(p => p.Codigo == dto.Codigo, ct))
            return Conflict(new { mensaje = $"Ya existe un producto con el código '{dto.Codigo}'." });

        var producto = new Producto
        {
            Codigo = dto.Codigo,
            Nombre = dto.Nombre,
            Descripcion = dto.Descripcion,
            Precio = dto.Precio,
            Tipo = dto.Tipo,
            TarifaIvaId = dto.TarifaIvaId
        };

        try
        {
            await ValidarTarifaAsync(dto.TarifaIvaId, ct);
            producto.Componentes = await ValidarComponentesAsync(dto, ct);

            await using var transaccion = await db.Database.BeginTransactionAsync(ct);
            db.Productos.Add(producto);
            await db.SaveChangesAsync(ct);

            if (producto.Tipo == TipoProducto.Bien)
            {
                if (dto.StockInicial > 0)
                    await inventario.RegistrarAsync(producto.Id, 1, dto.StockInicial, TipoMovimiento.SaldoInicial,
                        UsuarioActual.Email(User), "Stock inicial al crear el producto", ct: ct);
                else
                    db.ProductoStocks.Add(new ProductoStock { ProductoId = producto.Id, BodegaId = 1 });

                db.ProductoStocks.Local.First(s => s.ProductoId == producto.Id).StockMinimo = dto.StockMinimo;
                await db.SaveChangesAsync(ct);
            }

            await transaccion.CommitAsync(ct);
        }
        catch (ReglaNegocioException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }

        var creado = await ConsultaCompleta().FirstAsync(p => p.Id == producto.Id, ct);
        return CreatedAtAction(nameof(GetById), new { id = producto.Id }, MapearDto(creado));
    }

    /// <summary>
    /// Actualiza datos comerciales. El stock NO se edita aquí: se mueve con ingresos o ajustes
    /// en /api/inventario para que todo quede en el kardex. Solo admin: el vendedor no cambia precios ni IVA.
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = nameof(RolUsuario.Admin))]
    public async Task<IActionResult> Update(int id, CrearProductoDto dto, CancellationToken ct)
    {
        var producto = await db.Productos.Include(p => p.Componentes).FirstOrDefaultAsync(p => p.Id == id, ct);
        if (producto is null) return NotFound();

        if (dto.Tipo != producto.Tipo)
            return BadRequest(new { mensaje = "El tipo de producto no se puede cambiar." });

        if (await db.Productos.AnyAsync(p => p.Codigo == dto.Codigo && p.Id != id, ct))
            return Conflict(new { mensaje = $"Ya existe un producto con el código '{dto.Codigo}'." });

        try
        {
            await ValidarTarifaAsync(dto.TarifaIvaId, ct);
            var componentes = await ValidarComponentesAsync(dto, ct);
            if (producto.Tipo == TipoProducto.Combo)
            {
                producto.Componentes.Clear();
                producto.Componentes.AddRange(componentes);
            }
        }
        catch (ReglaNegocioException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }

        producto.Codigo = dto.Codigo;
        producto.Nombre = dto.Nombre;
        producto.Descripcion = dto.Descripcion;
        producto.Precio = dto.Precio;
        producto.TarifaIvaId = dto.TarifaIvaId;

        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Eliminación lógica: el producto queda inactivo para no romper facturas históricas. Solo admin.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = nameof(RolUsuario.Admin))]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var producto = await db.Productos.FindAsync([id], ct);
        if (producto is null) return NotFound();

        producto.Activo = false;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task ValidarTarifaAsync(int tarifaIvaId, CancellationToken ct)
    {
        var tarifa = await db.TarifasIva.FindAsync([tarifaIvaId], ct)
            ?? throw new ReglaNegocioException("La tarifa de IVA no existe.");
        if (!tarifa.EstaVigente(HoraEcuador.Hoy()))
            throw new ReglaNegocioException($"La tarifa '{tarifa.Descripcion}' no está vigente.");
    }

    private async Task<List<ComponenteCombo>> ValidarComponentesAsync(CrearProductoDto dto, CancellationToken ct)
    {
        if (dto.Tipo != TipoProducto.Combo)
        {
            if (dto.Componentes.Count > 0)
                throw new ReglaNegocioException("Solo los combos tienen componentes.");
            return [];
        }

        if (dto.Componentes.Count == 0)
            throw new ReglaNegocioException("Un combo necesita al menos un componente.");
        if (dto.Componentes.Select(c => c.ProductoId).Distinct().Count() != dto.Componentes.Count)
            throw new ReglaNegocioException("Un componente no puede repetirse en el combo.");

        var ids = dto.Componentes.Select(c => c.ProductoId).ToList();
        var bienes = await db.Productos
            .Where(p => ids.Contains(p.Id) && p.Activo && p.Tipo == TipoProducto.Bien)
            .CountAsync(ct);
        if (bienes != ids.Count)
            throw new ReglaNegocioException("Los componentes de un combo deben ser bienes activos (no servicios ni otros combos).");

        return dto.Componentes.Select(c => new ComponenteCombo { ProductoId = c.ProductoId, Cantidad = c.Cantidad }).ToList();
    }

    private IQueryable<Producto> ConsultaCompleta() =>
        db.Productos
            .AsSplitQuery()
            .Include(p => p.TarifaIva)
            .Include(p => p.Stocks)
            .Include(p => p.Componentes).ThenInclude(c => c.Producto).ThenInclude(p => p.Stocks);

    private static ProductoDto MapearDto(Producto p)
    {
        var stock = p.Tipo switch
        {
            TipoProducto.Bien => p.Stocks.Sum(s => s.Cantidad),
            // Combos: cuántos se pueden armar con el stock total de cada componente (referencial)
            TipoProducto.Combo when p.Componentes.Count > 0 =>
                p.Componentes.Min(c => c.Producto.Stocks.Sum(s => s.Cantidad) / c.Cantidad),
            _ => (int?)null
        };
        var minimo = p.Stocks.Sum(s => s.StockMinimo);

        return new ProductoDto(
            p.Id, p.Codigo, p.Nombre, p.Descripcion, p.Precio, p.Tipo,
            p.TarifaIvaId, p.TarifaIva.Descripcion, p.TarifaIva.Porcentaje,
            stock, minimo,
            p.Tipo == TipoProducto.Bien && p.Stocks.Any(s => s.Cantidad <= s.StockMinimo && s.StockMinimo > 0),
            p.Activo,
            p.Componentes.Select(c => new ComponenteComboDto(c.ProductoId, c.Producto.Nombre, c.Cantidad)).ToList());
    }
}
