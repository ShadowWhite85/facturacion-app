using Facturacion.Api.Data;
using Facturacion.Api.DTOs;
using Facturacion.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Facturacion.Api.Services;

/// <summary>Reglas de emisión y anulación de facturas.</summary>
public class FacturaService(FacturacionDbContext db, InventarioService inventario)
{
    public static decimal Redondear(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Emite una factura en una sola transacción: valida tarifas de IVA vigentes, calcula IVA por línea,
    /// descuenta stock (expandiendo combos) con su kardex, toma el siguiente secuencial del punto de
    /// emisión, registra las formas de pago y, si hay crédito, crea la cuenta por cobrar.
    /// </summary>
    public async Task<Factura> EmitirAsync(CrearFacturaDto dto, string usuario, CancellationToken ct = default)
    {
        if (dto.Detalles.Count == 0)
            throw new ReglaNegocioException("La factura debe tener al menos un detalle.");

        var cliente = await db.Clientes.FirstOrDefaultAsync(c => c.Id == dto.ClienteId && c.Activo, ct)
            ?? throw new ReglaNegocioException("El cliente no existe.");

        var punto = await db.PuntosEmision.FirstOrDefaultAsync(p => p.Id == dto.PuntoEmisionId && p.Activo, ct)
            ?? throw new ReglaNegocioException("El punto de emisión no existe o está inactivo.");

        var productoIds = dto.Detalles.Select(d => d.ProductoId).Distinct().ToList();
        var productos = await db.Productos
            .Include(p => p.TarifaIva)
            .Include(p => p.Componentes)
            .Where(p => productoIds.Contains(p.Id) && p.Activo)
            .ToDictionaryAsync(p => p.Id, ct);

        var fechaEmision = DateTime.UtcNow;
        var hoy = HoraEcuador.Fecha(fechaEmision);

        var detalles = new List<DetalleFactura>();
        foreach (var d in dto.Detalles)
        {
            if (!productos.TryGetValue(d.ProductoId, out var producto))
                throw new ReglaNegocioException($"El producto {d.ProductoId} no existe o está inactivo.");

            if (!producto.TarifaIva.EstaVigente(hoy))
                throw new ReglaNegocioException(
                    $"La tarifa '{producto.TarifaIva.Descripcion}' de '{producto.Nombre}' no está vigente. Actualice la tarifa del producto.");

            var subtotal = Redondear(producto.Precio * d.Cantidad);
            detalles.Add(new DetalleFactura
            {
                ProductoId = producto.Id,
                Producto = producto,
                Cantidad = d.Cantidad,
                PrecioUnitario = producto.Precio,
                PorcentajeIva = producto.TarifaIva.Porcentaje,
                CodigoPorcentajeIva = producto.TarifaIva.CodigoSri,
                Subtotal = subtotal,
                ValorIva = Redondear(subtotal * producto.TarifaIva.Porcentaje / 100m)
            });
        }

        var subtotalFactura = detalles.Sum(d => d.Subtotal);
        var totalIva = detalles.Sum(d => d.ValorIva);
        var total = subtotalFactura + totalIva;

        var pagos = ValidarPagos(dto.Pagos, total, cliente);

        // Stock suficiente en la bodega del punto de emisión (los combos se expanden en sus componentes)
        var consumo = InventarioService.ExpandirConsumo(detalles.Select(d => (d.Producto, d.Cantidad)));
        var idsConsumo = consumo.Keys.ToList();
        var disponibles = await db.ProductoStocks
            .Where(s => s.BodegaId == punto.BodegaId && idsConsumo.Contains(s.ProductoId))
            .ToDictionaryAsync(s => s.ProductoId, s => s.Cantidad, ct);
        foreach (var (productoId, cantidad) in consumo)
        {
            var disponible = disponibles.GetValueOrDefault(productoId);
            if (disponible < cantidad)
            {
                var nombre = await db.Productos.Where(p => p.Id == productoId).Select(p => p.Nombre).FirstAsync(ct);
                throw new ReglaNegocioException($"Stock insuficiente para '{nombre}'. Disponible: {disponible}.");
            }
        }

        var factura = new Factura
        {
            PuntoEmisionId = punto.Id,
            PuntoEmision = punto,
            FechaEmision = fechaEmision,
            ClienteId = cliente.Id,
            Cliente = cliente,
            Detalles = detalles,
            Pagos = pagos,
            Subtotal = subtotalFactura,
            TotalIva = totalIva,
            Total = total,
            CreadoPor = usuario
        };

        var credito = pagos.FirstOrDefault(p => p.FormaPago == FormaPago.Credito);
        if (credito is not null)
        {
            factura.CuentaPorCobrar = new CuentaPorCobrar
            {
                ClienteId = cliente.Id,
                Valor = credito.Valor,
                Saldo = credito.Valor,
                FechaVencimiento = hoy.AddDays(credito.PlazoDias!.Value)
            };
        }

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        try
        {
            punto.SecuencialActual++;
            factura.Secuencial = punto.SecuencialActual;
            factura.Numero = $"{punto.Establecimiento}-{punto.Codigo}-{punto.SecuencialActual:D9}";
            db.Facturas.Add(factura);

            foreach (var (productoId, cantidad) in consumo)
                await inventario.RegistrarAsync(productoId, punto.BodegaId, -cantidad, TipoMovimiento.Venta,
                    usuario, $"Factura {factura.Numero}", factura, ct);

            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return factura;
        }
        catch
        {
            // Si la transacción no se confirmó, el contexto no debe quedar con cambios a medias
            db.ChangeTracker.Clear();
            throw;
        }
    }

    /// <summary>Anula la factura: reingresa al kardex exactamente lo que salió y anula su cuenta por cobrar.</summary>
    public async Task AnularAsync(int facturaId, string usuario, CancellationToken ct = default)
    {
        var factura = await db.Facturas
            .Include(f => f.CuentaPorCobrar).ThenInclude(c => c!.Abonos)
            .FirstOrDefaultAsync(f => f.Id == facturaId, ct)
            ?? throw new KeyNotFoundException();

        if (factura.Estado == EstadoFactura.Anulada)
            throw new ReglaNegocioException("La factura ya está anulada.");

        if (factura.CuentaPorCobrar is { Abonos.Count: > 0 })
            throw new ReglaNegocioException("La factura tiene abonos registrados: emita una nota de crédito en lugar de anularla.");

        var salidas = await db.MovimientosInventario
            .Where(m => m.FacturaId == facturaId && m.Tipo == TipoMovimiento.Venta)
            .ToListAsync(ct);

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);

        factura.Estado = EstadoFactura.Anulada;
        if (factura.CuentaPorCobrar is not null)
            factura.CuentaPorCobrar.Estado = EstadoCuenta.Anulada;

        foreach (var salida in salidas)
            await inventario.RegistrarAsync(salida.ProductoId, salida.BodegaId, -salida.Cantidad,
                TipoMovimiento.AnulacionVenta, usuario, $"Anulación factura {factura.Numero}", factura, ct);

        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
    }

    private static List<PagoFactura> ValidarPagos(List<CrearPagoDto> pagosDto, decimal total, Cliente cliente)
    {
        // Sin formas de pago explícitas: todo en efectivo (el caso típico de mostrador)
        if (pagosDto.Count == 0)
            return [new PagoFactura { FormaPago = FormaPago.Efectivo, Valor = total }];

        var pagos = pagosDto.Select(p => new PagoFactura
        {
            FormaPago = p.FormaPago,
            Valor = Redondear(p.Valor),
            PlazoDias = p.FormaPago == FormaPago.Credito ? p.PlazoDias : null
        }).ToList();

        if (pagos.Any(p => p.Valor <= 0))
            throw new ReglaNegocioException("Cada forma de pago debe tener un valor mayor a cero.");

        var suma = pagos.Sum(p => p.Valor);
        if (suma != total)
            throw new ReglaNegocioException(FormattableString.Invariant(
                $"Las formas de pago suman ${suma:F2} pero el total de la factura es ${total:F2}."));

        var creditos = pagos.Where(p => p.FormaPago == FormaPago.Credito).ToList();
        if (creditos.Count > 1)
            throw new ReglaNegocioException("Solo se admite una forma de pago a crédito por factura.");

        if (creditos.Count == 1)
        {
            if (cliente.TipoIdentificacion == TipoIdentificacion.ConsumidorFinal)
                throw new ReglaNegocioException("No se puede vender a crédito a Consumidor Final: registre al cliente.");
            if (creditos[0].PlazoDias is null or < 1 or > 365)
                throw new ReglaNegocioException("El crédito necesita un plazo entre 1 y 365 días.");
        }

        return pagos;
    }
}
