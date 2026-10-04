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
public class FacturasController(
    FacturacionDbContext db,
    FacturaService facturaService,
    FacturaPdfService pdfService,
    FacturaXmlService xmlService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<FacturaDto>>> GetAll(CancellationToken ct)
    {
        var facturas = await ConsultaCompleta()
            .OrderByDescending(f => f.FechaEmision)
            .ToListAsync(ct);
        return facturas.Select(MapearDto).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<FacturaDto>> GetById(int id, CancellationToken ct)
    {
        var factura = await ConsultaCompleta().FirstOrDefaultAsync(f => f.Id == id, ct);
        return factura is null ? NotFound() : MapearDto(factura);
    }

    /// <summary>
    /// Emite una factura: secuencial propio del punto de emisión, IVA por línea según la tarifa vigente,
    /// descuento de stock con kardex (combos incluidos) y formas de pago (crédito → cuenta por cobrar).
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<FacturaDto>> Create(CrearFacturaDto dto, CancellationToken ct)
    {
        try
        {
            var factura = await facturaService.EmitirAsync(dto, UsuarioActual.Email(User), ct);
            return CreatedAtAction(nameof(GetById), new { id = factura.Id }, MapearDto(factura));
        }
        catch (ReglaNegocioException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    /// <summary>Descarga el RIDE (PDF) de la factura.</summary>
    [HttpGet("{id:int}/pdf")]
    public async Task<IActionResult> GetPdf(int id, CancellationToken ct)
    {
        var factura = await ConsultaCompleta().FirstOrDefaultAsync(f => f.Id == id, ct);
        if (factura is null) return NotFound();

        var pdf = pdfService.GenerarPdf(factura);
        return File(pdf, "application/pdf", $"factura-{factura.Numero}.pdf");
    }

    /// <summary>Descarga el XML del comprobante según esquema SRI v2.1.0 (ambiente pruebas).</summary>
    [HttpGet("{id:int}/xml")]
    public async Task<IActionResult> GetXml(int id, CancellationToken ct)
    {
        var factura = await ConsultaCompleta().FirstOrDefaultAsync(f => f.Id == id, ct);
        if (factura is null) return NotFound();

        var xml = xmlService.GenerarXml(factura);
        return File(System.Text.Encoding.UTF8.GetBytes(xml), "application/xml", $"factura-{factura.Numero}.xml");
    }

    /// <summary>Anula la factura: reingresa el stock al kardex y anula su cuenta por cobrar. Solo admin.</summary>
    [HttpPost("{id:int}/anular")]
    [Authorize(Roles = nameof(RolUsuario.Admin))]
    public async Task<IActionResult> Anular(int id, CancellationToken ct)
    {
        try
        {
            await facturaService.AnularAsync(id, UsuarioActual.Email(User), ct);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (ReglaNegocioException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    private IQueryable<Factura> ConsultaCompleta() =>
        db.Facturas
            .AsSplitQuery()
            .Include(f => f.Cliente)
            .Include(f => f.PuntoEmision)
            .Include(f => f.Detalles).ThenInclude(d => d.Producto)
            .Include(f => f.Pagos)
            .Include(f => f.CuentaPorCobrar);

    private static FacturaDto MapearDto(Factura f) => new(
        f.Id,
        f.Numero,
        f.PuntoEmision.Nombre,
        f.FechaEmision,
        f.Cliente.Nombre,
        f.Cliente.Identificacion,
        f.Detalles.Select(d => new DetalleFacturaDto(
            d.ProductoId, d.Producto.Nombre, d.Cantidad, d.PrecioUnitario, d.PorcentajeIva, d.Subtotal, d.ValorIva)).ToList(),
        f.Pagos.Select(p => new PagoFacturaDto(p.FormaPago, p.Valor, p.PlazoDias)).ToList(),
        f.Subtotal,
        f.TotalIva,
        f.Total,
        f.Estado,
        f.CuentaPorCobrar?.Estado == EstadoCuenta.Pendiente ? f.CuentaPorCobrar.Saldo : null,
        f.CreadoPor);
}
