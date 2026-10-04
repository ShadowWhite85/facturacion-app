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
public class CuentasPorCobrarController(FacturacionDbContext db, CobranzaService cobranza) : ControllerBase
{
    /// <summary>Cuentas por cobrar (por defecto solo las pendientes), con días de vencimiento.</summary>
    [HttpGet]
    public async Task<ActionResult<List<CuentaPorCobrarDto>>> GetAll([FromQuery] EstadoCuenta? estado, CancellationToken ct)
    {
        var filtro = estado ?? EstadoCuenta.Pendiente;
        var cuentas = await db.CuentasPorCobrar
            .AsSplitQuery()
            .Include(c => c.Factura)
            .Include(c => c.Cliente)
            .Include(c => c.Abonos)
            .Where(c => c.Estado == filtro)
            .OrderBy(c => c.FechaVencimiento)
            .ToListAsync(ct);

        var hoy = HoraEcuador.Hoy();
        return cuentas.Select(c => new CuentaPorCobrarDto(
            c.Id, c.FacturaId, c.Factura.Numero, c.Cliente.Nombre, c.Cliente.Identificacion,
            c.Valor, c.Saldo, c.FechaVencimiento,
            Math.Max(0, hoy.DayNumber - c.FechaVencimiento.DayNumber),
            c.Estado,
            c.Abonos.OrderBy(a => a.Fecha).Select(a => new AbonoDto(a.Id, a.Fecha, a.Valor, a.FormaPago, a.Usuario)).ToList()))
            .ToList();
    }

    /// <summary>Registra un abono. Cuando el saldo llega a cero la cuenta queda pagada.</summary>
    [HttpPost("{id:int}/abonos")]
    public async Task<ActionResult<AbonoDto>> RegistrarAbono(int id, CrearAbonoDto dto, CancellationToken ct)
    {
        try
        {
            var a = await cobranza.RegistrarAbonoAsync(id, dto.Valor, dto.FormaPago, UsuarioActual.Email(User), ct);
            return new AbonoDto(a.Id, a.Fecha, a.Valor, a.FormaPago, a.Usuario);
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
}
