using Facturacion.Api.Data;
using Facturacion.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Facturacion.Api.Services;

public class CobranzaService(FacturacionDbContext db)
{
    /// <summary>Registra un abono a una cuenta por cobrar; al llegar a saldo cero queda pagada.</summary>
    public async Task<Abono> RegistrarAbonoAsync(int cuentaId, decimal valor, FormaPago formaPago, string usuario, CancellationToken ct = default)
    {
        var cuenta = await db.CuentasPorCobrar.FirstOrDefaultAsync(c => c.Id == cuentaId, ct)
            ?? throw new KeyNotFoundException();

        if (cuenta.Estado != EstadoCuenta.Pendiente)
            throw new ReglaNegocioException($"La cuenta está {cuenta.Estado.ToString().ToLowerInvariant()}: no admite abonos.");

        if (formaPago == FormaPago.Credito)
            throw new ReglaNegocioException("Un abono no puede pagarse a crédito.");

        valor = FacturaService.Redondear(valor);
        if (valor <= 0)
            throw new ReglaNegocioException("El abono debe ser mayor a cero.");
        if (valor > cuenta.Saldo)
            throw new ReglaNegocioException(FormattableString.Invariant(
                $"El abono (${valor:F2}) supera el saldo pendiente (${cuenta.Saldo:F2})."));

        var abono = new Abono { Valor = valor, FormaPago = formaPago, Usuario = usuario };
        cuenta.Abonos.Add(abono);
        cuenta.Saldo -= valor;
        if (cuenta.Saldo == 0)
            cuenta.Estado = EstadoCuenta.Pagada;

        await db.SaveChangesAsync(ct);
        return abono;
    }
}
