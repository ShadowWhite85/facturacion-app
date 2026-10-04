using Facturacion.Api.DTOs;
using Facturacion.Api.Models;
using Facturacion.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Facturacion.Tests;

/// <summary>Formas de pago múltiples, crédito y cuentas por cobrar.</summary>
public class CobranzaTests : BaseDatosPrueba
{
    private readonly CobranzaService _cobranza;
    private readonly int _productoId;

    public CobranzaTests()
    {
        _cobranza = new CobranzaService(Db);
        _productoId = CrearBienAsync("A", 100m, 50).GetAwaiter().GetResult().Id; // 100 + 15 IVA = 115
    }

    private CrearFacturaDto VentaConPagos(int clienteId, params CrearPagoDto[] pagos)
    {
        var dto = Venta(clienteId, (_productoId, 1));
        dto.Pagos = [.. pagos];
        return dto;
    }

    [Fact]
    public async Task SinFormasDePago_SeAsumeEfectivoPorElTotal()
    {
        var f = await Facturas.EmitirAsync(Venta(ConsumidorFinal, (_productoId, 1)), "test");

        var pago = Assert.Single(f.Pagos);
        Assert.Equal(FormaPago.Efectivo, pago.FormaPago);
        Assert.Equal(115m, pago.Valor);
    }

    [Fact]
    public async Task VariasFormasDePago_DebenSumarElTotal()
    {
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => Facturas.EmitirAsync(VentaConPagos(ConsumidorFinal,
            new CrearPagoDto { FormaPago = FormaPago.Efectivo, Valor = 50m },
            new CrearPagoDto { FormaPago = FormaPago.Transferencia, Valor = 50m }), "test"));
        Assert.Contains("115.00", ex.Message);

        var f = await Facturas.EmitirAsync(VentaConPagos(ConsumidorFinal,
            new CrearPagoDto { FormaPago = FormaPago.Efectivo, Valor = 65m },
            new CrearPagoDto { FormaPago = FormaPago.DineroElectronico, Valor = 50m }), "test");
        Assert.Equal(2, f.Pagos.Count);
        Assert.Null(f.CuentaPorCobrar);
    }

    [Fact]
    public async Task CreditoAConsumidorFinal_NoSePermite()
    {
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => Facturas.EmitirAsync(VentaConPagos(ConsumidorFinal,
            new CrearPagoDto { FormaPago = FormaPago.Credito, Valor = 115m, PlazoDias = 15 }), "test"));
        Assert.Contains("Consumidor Final", ex.Message);
    }

    [Fact]
    public async Task VentaConAbonoInicialYCredito_CreaCuentaPorCobrarPorElSaldo()
    {
        var f = await Facturas.EmitirAsync(VentaConPagos(ClienteRuc,
            new CrearPagoDto { FormaPago = FormaPago.Transferencia, Valor = 15m },
            new CrearPagoDto { FormaPago = FormaPago.Credito, Valor = 100m, PlazoDias = 7 }), "test");

        var cuenta = await Db.CuentasPorCobrar.SingleAsync(c => c.FacturaId == f.Id);
        Assert.Equal(100m, cuenta.Saldo);
        Assert.Equal(HoraEcuador.Hoy().AddDays(7), cuenta.FechaVencimiento);
        Assert.Equal(EstadoCuenta.Pendiente, cuenta.Estado);
    }

    [Fact]
    public async Task Abonos_ReducenSaldo_YAlLlegarACeroLaCuentaQuedaPagada()
    {
        var cuentaId = await VentaACreditoAsync(100m);

        await _cobranza.RegistrarAbonoAsync(cuentaId, 60m, FormaPago.Efectivo, "test");
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _cobranza.RegistrarAbonoAsync(cuentaId, 50m, FormaPago.Efectivo, "test"));
        await _cobranza.RegistrarAbonoAsync(cuentaId, 40m, FormaPago.Transferencia, "test");

        var cuenta = await Db.CuentasPorCobrar.Include(c => c.Abonos).SingleAsync(c => c.Id == cuentaId);
        Assert.Equal(0m, cuenta.Saldo);
        Assert.Equal(EstadoCuenta.Pagada, cuenta.Estado);
        Assert.Equal(2, cuenta.Abonos.Count);
    }

    [Fact]
    public async Task FacturaConAbonos_NoSePuedeAnular()
    {
        var cuentaId = await VentaACreditoAsync(115m);
        var facturaId = await Db.CuentasPorCobrar.Where(c => c.Id == cuentaId).Select(c => c.FacturaId).SingleAsync();
        await _cobranza.RegistrarAbonoAsync(cuentaId, 10m, FormaPago.Efectivo, "test");

        await Assert.ThrowsAsync<ReglaNegocioException>(() => Facturas.AnularAsync(facturaId, "test"));
    }

    [Fact]
    public async Task AnularFacturaACreditoSinAbonos_AnulaLaCuenta()
    {
        var cuentaId = await VentaACreditoAsync(115m);
        var facturaId = await Db.CuentasPorCobrar.Where(c => c.Id == cuentaId).Select(c => c.FacturaId).SingleAsync();

        await Facturas.AnularAsync(facturaId, "test");

        Assert.Equal(EstadoCuenta.Anulada, (await Db.CuentasPorCobrar.FindAsync(cuentaId))!.Estado);
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _cobranza.RegistrarAbonoAsync(cuentaId, 1m, FormaPago.Efectivo, "test"));
    }

    private async Task<int> VentaACreditoAsync(decimal valorCredito)
    {
        var pagos = new List<CrearPagoDto> { new() { FormaPago = FormaPago.Credito, Valor = valorCredito, PlazoDias = 15 } };
        if (valorCredito < 115m)
            pagos.Add(new CrearPagoDto { FormaPago = FormaPago.Efectivo, Valor = 115m - valorCredito });

        var f = await Facturas.EmitirAsync(VentaConPagos(ClienteRuc, [.. pagos]), "test");
        return f.CuentaPorCobrar!.Id;
    }
}
