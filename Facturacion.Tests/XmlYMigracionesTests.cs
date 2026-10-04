using System.Xml.Linq;
using Facturacion.Api.Data;
using Facturacion.Api.DTOs;
using Facturacion.Api.Models;
using Facturacion.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Facturacion.Tests;

public class XmlSriTests : BaseDatosPrueba
{
    private static readonly IConfiguration Config = new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Emisor:Ruc"] = "0601234567001",
            ["Emisor:RazonSocial"] = "Demo",
            ["Emisor:Ambiente"] = "1"
        })
        .Build();

    [Fact]
    public async Task Xml_UsaSerieDelPunto_CodigosDeTarifa_YFormasDePagoConPlazo()
    {
        var p15 = await CrearBienAsync("A", 100m, 10, Iva15);
        var p0 = await CrearBienAsync("B", 10m, 10, Iva0);
        await Inventario.RegistrarAsync(p15.Id, BodegaSucursal, 5, TipoMovimiento.SaldoInicial, "test");
        await Inventario.RegistrarAsync(p0.Id, BodegaSucursal, 5, TipoMovimiento.SaldoInicial, "test");
        await Db.SaveChangesAsync();

        var dto = VentaEn(PuntoSucursal, ClienteRuc, (p15.Id, 1), (p0.Id, 1)); // 115 + 10 = 125
        dto.Pagos =
        [
            new CrearPagoDto { FormaPago = FormaPago.TarjetaCredito, Valor = 25m },
            new CrearPagoDto { FormaPago = FormaPago.Credito, Valor = 100m, PlazoDias = 30 }
        ];
        var factura = await Facturas.EmitirAsync(dto, "test");

        var xml = XDocument.Parse(new FacturaXmlService(Config).GenerarXml(factura));
        var info = xml.Root!.Element("infoTributaria")!;

        Assert.Equal("002", info.Element("estab")!.Value);
        Assert.Equal("001", info.Element("ptoEmi")!.Value);
        Assert.Equal("000000001", info.Element("secuencial")!.Value);
        Assert.Equal(49, info.Element("claveAcceso")!.Value.Length);

        var codigos = xml.Descendants("totalImpuesto").Select(t => t.Element("codigoPorcentaje")!.Value).Order();
        Assert.Equal(["0", "4"], codigos);

        var pagos = xml.Descendants("pago").ToList();
        Assert.Equal("19", pagos[0].Element("formaPago")!.Value);
        Assert.Equal("01", pagos[1].Element("formaPago")!.Value);
        Assert.Equal("30", pagos[1].Element("plazo")!.Value);
        Assert.Equal("dias", pagos[1].Element("unidadTiempo")!.Value);
    }
}

public class MigracionesTests
{
    [Fact]
    public async Task Migraciones_SeAplicanDesdeCero_YElModeloNoTieneCambiosPendientes()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();
        await using var db = new FacturacionDbContext(new DbContextOptionsBuilder<FacturacionDbContext>().UseSqlite(conexion).Options);

        await db.Database.MigrateAsync();
        Assert.False(db.Database.HasPendingModelChanges());

        await DemoSeeder.CargarStockInicialAsync(db);
        await DemoSeeder.CargarStockInicialAsync(db); // idempotente

        // Stock migrado de los productos originales + demo de desechables, todo con su kardex
        var stocks = await db.ProductoStocks.ToListAsync();
        Assert.Equal(8, stocks.Single(s => s.ProductoId == 1 && s.BodegaId == 1).Cantidad);
        Assert.Equal(24, stocks.Single(s => s.ProductoId == 6 && s.BodegaId == 1).Cantidad);
        Assert.Equal(10, stocks.Single(s => s.ProductoId == 6 && s.BodegaId == 2).Cantidad);
        Assert.DoesNotContain(stocks, s => s.ProductoId == 4); // servicio sin inventario

        var movimientos = await db.MovimientosInventario.ToListAsync();
        foreach (var s in stocks.Where(s => s.Cantidad > 0))
            Assert.Equal(s.Cantidad, movimientos.Where(m => m.ProductoId == s.ProductoId && m.BodegaId == s.BodegaId).Sum(m => m.Cantidad));

        Assert.Equal(4, await db.ComponentesCombo.CountAsync(c => c.ComboId == 11));
        Assert.Equal(3, (await db.Productos.FindAsync(1))!.TarifaIvaId);
        Assert.Equal(1, (await db.Productos.FindAsync(5))!.TarifaIvaId);
    }
}
