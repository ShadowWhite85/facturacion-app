using System.ComponentModel.DataAnnotations;
using Facturacion.Api.Models;

namespace Facturacion.Api.DTOs;

public record DetalleFacturaDto(
    int ProductoId,
    string ProductoNombre,
    int Cantidad,
    decimal PrecioUnitario,
    decimal PorcentajeIva,
    decimal Subtotal,
    decimal ValorIva);

public record PagoFacturaDto(FormaPago FormaPago, decimal Valor, int? PlazoDias);

public record FacturaDto(
    int Id,
    string Numero,
    string PuntoEmision,
    DateTime FechaEmision,
    string ClienteNombre,
    string ClienteIdentificacion,
    List<DetalleFacturaDto> Detalles,
    List<PagoFacturaDto> Pagos,
    decimal Subtotal,
    decimal TotalIva,
    decimal Total,
    EstadoFactura Estado,
    decimal? SaldoPendiente,
    string CreadoPor);

public class CrearFacturaDto
{
    [Required]
    public int ClienteId { get; set; }

    /// <summary>Punto de emisión (caja). Por defecto 1 = 001-001 Caja Matriz.</summary>
    public int PuntoEmisionId { get; set; } = 1;

    [Required, MinLength(1, ErrorMessage = "La factura debe tener al menos un detalle.")]
    public List<CrearDetalleFacturaDto> Detalles { get; set; } = [];

    /// <summary>Formas de pago; deben sumar el total. Vacío = todo en efectivo.</summary>
    public List<CrearPagoDto> Pagos { get; set; } = [];
}

public class CrearDetalleFacturaDto
{
    [Required]
    public int ProductoId { get; set; }

    [Range(1, 10000)]
    public int Cantidad { get; set; }
}

public class CrearPagoDto
{
    public FormaPago FormaPago { get; set; }

    [Range(0.01, 1_000_000)]
    public decimal Valor { get; set; }

    /// <summary>Solo crédito: días de plazo (1–365).</summary>
    [Range(1, 365)]
    public int? PlazoDias { get; set; }
}
