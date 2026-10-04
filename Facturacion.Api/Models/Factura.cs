using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturacion.Api.Models;

public enum EstadoFactura
{
    Emitida,
    Anulada
}

public class Factura
{
    public int Id { get; set; }

    public int PuntoEmisionId { get; set; }
    public PuntoEmision PuntoEmision { get; set; } = null!;

    /// <summary>Secuencial dentro del punto de emisión. Único por (PuntoEmisionId, Secuencial).</summary>
    public int Secuencial { get; set; }

    /// <summary>Número de factura formato ecuatoriano: 001-001-000000001</summary>
    [Required, MaxLength(17)]
    public string Numero { get; set; } = string.Empty;

    /// <summary>Fecha y hora en UTC. Para el SRI se convierte a hora de Ecuador.</summary>
    public DateTime FechaEmision { get; set; } = DateTime.UtcNow;

    public int ClienteId { get; set; }
    public Cliente Cliente { get; set; } = null!;

    public List<DetalleFactura> Detalles { get; set; } = [];

    public List<PagoFactura> Pagos { get; set; } = [];

    public CuentaPorCobrar? CuentaPorCobrar { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Subtotal { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalIva { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Total { get; set; }

    public EstadoFactura Estado { get; set; } = EstadoFactura.Emitida;

    /// <summary>Auditoría: email del usuario que emitió la factura.</summary>
    [Required, MaxLength(200)]
    public string CreadoPor { get; set; } = string.Empty;
}
