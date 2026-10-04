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
public class CatalogosController(FacturacionDbContext db) : ControllerBase
{
    [HttpGet("tarifas-iva")]
    public async Task<ActionResult<List<TarifaIvaDto>>> GetTarifas([FromQuery] bool soloVigentes, CancellationToken ct)
    {
        var hoy = HoraEcuador.Hoy();
        var tarifas = await db.TarifasIva.OrderBy(t => t.Id).ToListAsync(ct);
        return tarifas
            .Where(t => !soloVigentes || t.EstaVigente(hoy))
            .Select(t => new TarifaIvaDto(t.Id, t.CodigoSri, t.Porcentaje, t.Descripcion, t.VigenteDesde, t.VigenteHasta, t.EstaVigente(hoy)))
            .ToList();
    }

    /// <summary>
    /// Cambio de tarifa decretado por el SRI (ej. IVA 12 % → 15 %): cierra la tarifa actual el día
    /// anterior a la nueva, crea la nueva y le pasa todos los productos. Las facturas ya emitidas
    /// conservan su tarifa original. Solo admin.
    /// </summary>
    [HttpPost("tarifas-iva/{id:int}/reemplazar")]
    [Authorize(Roles = nameof(RolUsuario.Admin))]
    public async Task<ActionResult<TarifaIvaDto>> ReemplazarTarifa(int id, ReemplazarTarifaDto dto, CancellationToken ct)
    {
        var actual = await db.TarifasIva.FindAsync([id], ct);
        if (actual is null) return NotFound();

        if (actual.VigenteHasta is not null)
            return BadRequest(new { mensaje = "Esa tarifa ya está cerrada." });
        if (dto.VigenteDesde <= actual.VigenteDesde)
            return BadRequest(new { mensaje = "La nueva tarifa debe empezar después del inicio de la actual." });

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);

        actual.VigenteHasta = dto.VigenteDesde.AddDays(-1);
        var nueva = new TarifaIva
        {
            CodigoSri = dto.CodigoSri,
            Porcentaje = dto.Porcentaje,
            Descripcion = dto.Descripcion,
            VigenteDesde = dto.VigenteDesde
        };
        db.TarifasIva.Add(nueva);
        await db.SaveChangesAsync(ct);

        await db.Productos.Where(p => p.TarifaIvaId == actual.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.TarifaIvaId, nueva.Id), ct);

        await transaccion.CommitAsync(ct);

        var hoy = HoraEcuador.Hoy();
        return new TarifaIvaDto(nueva.Id, nueva.CodigoSri, nueva.Porcentaje, nueva.Descripcion,
            nueva.VigenteDesde, nueva.VigenteHasta, nueva.EstaVigente(hoy));
    }

    [HttpGet("puntos-emision")]
    public async Task<ActionResult<List<PuntoEmisionDto>>> GetPuntosEmision(CancellationToken ct) =>
        await db.PuntosEmision
            .Where(p => p.Activo)
            .OrderBy(p => p.Establecimiento).ThenBy(p => p.Codigo)
            .Select(p => new PuntoEmisionDto(p.Id, p.Establecimiento + "-" + p.Codigo, p.Nombre, p.BodegaId, p.Bodega.Nombre, p.SecuencialActual))
            .ToListAsync(ct);

    [HttpGet("bodegas")]
    public async Task<ActionResult<List<BodegaDto>>> GetBodegas(CancellationToken ct) =>
        await db.Bodegas.Where(b => b.Activo).OrderBy(b => b.Id)
            .Select(b => new BodegaDto(b.Id, b.Nombre))
            .ToListAsync(ct);
}
