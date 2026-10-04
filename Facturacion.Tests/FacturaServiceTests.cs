using Facturacion.Api.Controllers;
using Facturacion.Api.DTOs;
using Facturacion.Api.Models;
using Facturacion.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturacion.Tests;

/// <summary>Puntos de emisión, tarifas de IVA, combos y kardex.</summary>
public class FacturaServiceTests : BaseDatosPrueba
{
    // ===== Puntos de emisión =====

    [Fact]
    public async Task CadaPuntoDeEmision_LlevaSuPropioSecuencial()
    {
        var p = await CrearBienAsync("A", 1m, 10);
        await CrearBienEnSucursalAsync(p.Id, 10);

        var m1 = await Facturas.EmitirAsync(Venta(ConsumidorFinal, (p.Id, 1)), "test");
        var s1 = await Facturas.EmitirAsync(VentaEn(PuntoSucursal, ConsumidorFinal, (p.Id, 1)), "test");
        var m2 = await Facturas.EmitirAsync(Venta(ConsumidorFinal, (p.Id, 1)), "test");

        Assert.Equal("001-001-000000001", m1.Numero);
        Assert.Equal("002-001-000000001", s1.Numero);
        Assert.Equal("001-001-000000002", m2.Numero);
    }

    [Fact]
    public async Task VentaEnSucursal_DescuentaDeSuBodega()
    {
        var p = await CrearBienAsync("A", 1m, 10);
        await CrearBienEnSucursalAsync(p.Id, 3);

        await Facturas.EmitirAsync(VentaEn(PuntoSucursal, ConsumidorFinal, (p.Id, 2)), "test");

        Assert.Equal(10, await StockAsync(p.Id, BodegaMatriz));
        Assert.Equal(1, await StockAsync(p.Id, BodegaSucursal));
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            Facturas.EmitirAsync(VentaEn(PuntoSucursal, ConsumidorFinal, (p.Id, 2)), "test"));
    }

    [Fact]
    public async Task BaseDeDatos_ImpideSecuencialDuplicadoEnElMismoPunto()
    {
        var p = await CrearBienAsync("A", 1m, 10);
        var f = await Facturas.EmitirAsync(Venta(ConsumidorFinal, (p.Id, 1)), "test");

        Db.Facturas.Add(new Factura
        {
            PuntoEmisionId = PuntoMatriz, Secuencial = f.Secuencial, Numero = "001-001-X", ClienteId = ConsumidorFinal, CreadoPor = "test"
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => Db.SaveChangesAsync());
    }

    [Fact]
    public async Task BaseDeDatos_RechazaStockNegativo_PorRestriccionCheck()
    {
        var p = await CrearBienAsync("A", 1m, 1);

        await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => Db.Database.ExecuteSqlRawAsync(
            "UPDATE ProductoStocks SET Cantidad = -5 WHERE ProductoId = {0}", p.Id));
    }

    // ===== Tarifas de IVA con vigencia =====

    [Fact]
    public async Task Iva5PorCiento_UsaCodigoSri5_YRedondeaPorLinea()
    {
        var p = await CrearBienAsync("CEM", 0.35m, 10, Iva5); // 3 × 0.35 = 1.05 → IVA 0.0525 ≈ 0.05

        var f = await Facturas.EmitirAsync(Venta(ConsumidorFinal, (p.Id, 3)), "test");

        var d = Assert.Single(f.Detalles);
        Assert.Equal("5", d.CodigoPorcentajeIva);
        Assert.Equal(0.05m, d.ValorIva);
        Assert.Equal(1.10m, f.Total);
    }

    [Fact]
    public async Task ProductoConTarifaNoVigente_NoSePuedeFacturar()
    {
        var p = await CrearBienAsync("VIEJO", 10m, 10, Iva12); // IVA 12 % cerrado el 31-mar-2024

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            Facturas.EmitirAsync(Venta(ConsumidorFinal, (p.Id, 1)), "test"));
        Assert.Contains("no está vigente", ex.Message);
    }

    [Fact]
    public async Task ReemplazarTarifa_CierraLaAnterior_YMueveLosProductos()
    {
        var p = await CrearBienAsync("A", 10m, 10, Iva15);
        var f15 = await Facturas.EmitirAsync(Venta(ConsumidorFinal, (p.Id, 1)), "test");
        var controller = new CatalogosController(Db);
        var desde = HoraEcuador.Hoy();

        var resultado = await controller.ReemplazarTarifa(Iva15,
            new ReemplazarTarifaDto { CodigoSri = "8", Porcentaje = 8m, Descripcion = "IVA 8 % (prueba)", VigenteDesde = desde },
            CancellationToken.None);

        var nueva = Assert.IsType<TarifaIvaDto>(resultado.Value);
        Db.ChangeTracker.Clear();
        Assert.Equal(desde.AddDays(-1), (await Db.TarifasIva.FindAsync(Iva15))!.VigenteHasta);
        Assert.Equal(nueva.Id, (await Db.Productos.FindAsync(p.Id))!.TarifaIvaId);

        var f8 = await Facturas.EmitirAsync(Venta(ConsumidorFinal, (p.Id, 1)), "test");
        Assert.Equal(0.80m, f8.TotalIva);
        // La factura anterior conserva su IVA original
        Assert.Equal(15m, (await Db.DetallesFactura.FirstAsync(d => d.FacturaId == f15.Id)).PorcentajeIva);
    }

    // ===== Combos =====

    [Fact]
    public async Task VenderCombo_DescuentaStockDeSusComponentes()
    {
        var plato = await CrearBienAsync("P", 2m, 10);
        var vaso = await CrearBienAsync("V", 1.9m, 10);
        var combo = new Producto
        {
            Codigo = "COMBO", Nombre = "Combo", Precio = 8m, TarifaIvaId = Iva15, Tipo = TipoProducto.Combo,
            Componentes = [new() { ProductoId = plato.Id, Cantidad = 2 }, new() { ProductoId = vaso.Id, Cantidad = 1 }]
        };
        Db.Productos.Add(combo);
        await Db.SaveChangesAsync();

        // 3 combos + 1 plato suelto = 7 platos
        await Facturas.EmitirAsync(Venta(ConsumidorFinal, (combo.Id, 3), (plato.Id, 1)), "test");

        Assert.Equal(3, await StockAsync(plato.Id));
        Assert.Equal(7, await StockAsync(vaso.Id));
        Assert.Equal(1, await Db.MovimientosInventario.CountAsync(m => m.ProductoId == plato.Id && m.Tipo == TipoMovimiento.Venta));
    }

    [Fact]
    public async Task Servicio_NoConsumeInventario()
    {
        var servicio = new Producto { Codigo = "SV", Nombre = "Hora", Precio = 25m, TarifaIvaId = Iva15, Tipo = TipoProducto.Servicio };
        Db.Productos.Add(servicio);
        await Db.SaveChangesAsync();

        var f = await Facturas.EmitirAsync(Venta(ConsumidorFinal, (servicio.Id, 4)), "test");

        Assert.Equal(115m, f.Total);
        Assert.False(await Db.MovimientosInventario.AnyAsync(m => m.ProductoId == servicio.Id));
    }

    // ===== Kardex =====

    [Fact]
    public async Task Kardex_RegistraVentaYAnulacion_YElSaldoCuadraConElStock()
    {
        var p = await CrearBienAsync("K", 1m, 10);
        var f = await Facturas.EmitirAsync(Venta(ConsumidorFinal, (p.Id, 4)), "vendedor@test");
        await Facturas.AnularAsync(f.Id, "admin@test");

        var kardex = await Db.MovimientosInventario.Where(m => m.ProductoId == p.Id).OrderBy(m => m.Id).ToListAsync();

        Assert.Equal([TipoMovimiento.SaldoInicial, TipoMovimiento.Venta, TipoMovimiento.AnulacionVenta], kardex.Select(m => m.Tipo));
        Assert.Equal([10, 6, 10], kardex.Select(m => m.SaldoResultante));
        Assert.Equal(kardex.Sum(m => m.Cantidad), await StockAsync(p.Id));
        Assert.Equal("admin@test", kardex[^1].Usuario);
    }

    [Fact]
    public async Task StockInsuficiente_NoDejaCambiosNiConsumeSecuencial()
    {
        var p = await CrearBienAsync("A", 1m, 1);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => Facturas.EmitirAsync(Venta(ConsumidorFinal, (p.Id, 5)), "test"));
        var f = await Facturas.EmitirAsync(Venta(ConsumidorFinal, (p.Id, 1)), "test");

        Assert.Equal("001-001-000000001", f.Numero);
        Assert.Equal(1, await Db.Facturas.CountAsync());
    }

    private async Task CrearBienEnSucursalAsync(int productoId, int stock)
    {
        await Inventario.RegistrarAsync(productoId, BodegaSucursal, stock, TipoMovimiento.SaldoInicial, "test");
        await Db.SaveChangesAsync();
    }
}
