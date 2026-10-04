using Facturacion.Api.Controllers;
using Facturacion.Api.DTOs;
using Facturacion.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturacion.Tests;

/// <summary>Flujo básico de facturación a través del controlador.</summary>
public class FacturasControllerTests : BaseDatosPrueba
{
    private readonly FacturasController _controller;
    private readonly int _productoTestId;

    public FacturasControllerTests()
    {
        _productoTestId = CrearBienAsync("TEST-01", 10m, 5).GetAwaiter().GetResult().Id;
        _controller = new FacturasController(Db, Facturas, null!, null!);
    }

    [Fact]
    public async Task EmitirFactura_CalculaIva15PorCiento()
    {
        var factura = ExtraerFactura(await _controller.Create(Venta(ConsumidorFinal, (_productoTestId, 2)), CancellationToken.None));

        Assert.Equal(20m, factura.Subtotal);   // 2 × 10
        Assert.Equal(3m, factura.TotalIva);    // 15%
        Assert.Equal(23m, factura.Total);      // 20 + 3
    }

    [Fact]
    public async Task EmitirFactura_DescuentaStock()
    {
        await _controller.Create(Venta(ConsumidorFinal, (_productoTestId, 2)), CancellationToken.None);

        Assert.Equal(3, await StockAsync(_productoTestId)); // 5 - 2
    }

    [Fact]
    public async Task EmitirFactura_StockInsuficiente_RetornaBadRequest()
    {
        var resultado = await _controller.Create(Venta(ConsumidorFinal, (_productoTestId, 99)), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(resultado.Result);
        Assert.Equal(5, await StockAsync(_productoTestId)); // nada cambió
    }

    [Fact]
    public async Task AnularFactura_DevuelveStockYMarcaAnulada()
    {
        var creada = ExtraerFactura(await _controller.Create(Venta(ConsumidorFinal, (_productoTestId, 2)), CancellationToken.None));

        await _controller.Anular(creada.Id, CancellationToken.None);

        var factura = await Db.Facturas.FirstAsync(f => f.Id == creada.Id);
        Assert.Equal(5, await StockAsync(_productoTestId));
        Assert.Equal(EstadoFactura.Anulada, factura.Estado);
    }

    [Fact]
    public async Task EmitirFactura_NumeracionSecuencialFormatoEcuatoriano()
    {
        var f1 = ExtraerFactura(await _controller.Create(Venta(ConsumidorFinal, (_productoTestId, 1)), CancellationToken.None));
        var f2 = ExtraerFactura(await _controller.Create(Venta(ConsumidorFinal, (_productoTestId, 1)), CancellationToken.None));

        Assert.Equal("001-001-000000001", f1.Numero);
        Assert.Equal("001-001-000000002", f2.Numero);
    }

    private static FacturaDto ExtraerFactura(ActionResult<FacturaDto> resultado)
    {
        var created = Assert.IsType<CreatedAtActionResult>(resultado.Result);
        return Assert.IsType<FacturaDto>(created.Value);
    }
}
