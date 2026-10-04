using System.ComponentModel.DataAnnotations;
using Facturacion.Api.Models;

namespace Facturacion.Api.DTOs;

// ===== Catálogos =====
public record TarifaIvaDto(int Id, string CodigoSri, decimal Porcentaje, string Descripcion,
    DateOnly VigenteDesde, DateOnly? VigenteHasta, bool Vigente);

public record PuntoEmisionDto(int Id, string Serie, string Nombre, int BodegaId, string Bodega, int SecuencialActual);

public record BodegaDto(int Id, string Nombre);

/// <summary>Cambio de tarifa del SRI: cierra la tarifa actual y mueve sus productos a la nueva.</summary>
public class ReemplazarTarifaDto
{
    [Required, MaxLength(2)]
    public string CodigoSri { get; set; } = string.Empty;

    [Range(0, 100)]
    public decimal Porcentaje { get; set; }

    [Required, MaxLength(100)]
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>Primer día de la nueva tarifa. La anterior queda vigente hasta el día previo.</summary>
    public DateOnly VigenteDesde { get; set; }
}

// ===== Inventario =====
public record MovimientoDto(int Id, DateTime Fecha, string Bodega, TipoMovimiento Tipo, int Cantidad,
    int SaldoResultante, string? Factura, string? Detalle, string Usuario);

public record StockBodegaDto(int ProductoId, string Codigo, string Producto, int BodegaId, string Bodega,
    int Cantidad, int StockMinimo, bool BajoMinimo);

public class CrearMovimientoDto
{
    public int ProductoId { get; set; }

    public int BodegaId { get; set; } = 1;

    /// <summary>Ingreso (compra, siempre positivo) o Ajuste (conteo físico, ±; solo admin).</summary>
    public TipoMovimiento Tipo { get; set; } = TipoMovimiento.Ingreso;

    [Range(-1_000_000, 1_000_000)]
    public int Cantidad { get; set; }

    [MaxLength(300)]
    public string? Detalle { get; set; }
}

public class ActualizarMinimoDto
{
    public int BodegaId { get; set; } = 1;

    [Range(0, 1_000_000)]
    public int StockMinimo { get; set; }
}

// ===== Cobranzas =====
public record AbonoDto(int Id, DateTime Fecha, decimal Valor, FormaPago FormaPago, string Usuario);

public record CuentaPorCobrarDto(int Id, int FacturaId, string Factura, string Cliente, string ClienteIdentificacion,
    decimal Valor, decimal Saldo, DateOnly FechaVencimiento, int DiasVencida, EstadoCuenta Estado, List<AbonoDto> Abonos);

public class CrearAbonoDto
{
    [Range(0.01, 1_000_000)]
    public decimal Valor { get; set; }

    public FormaPago FormaPago { get; set; } = FormaPago.Efectivo;
}
