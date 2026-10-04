using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturacion.Api.Models;

public enum FormaPago
{
    Efectivo,
    Transferencia,
    TarjetaDebito,
    TarjetaCredito,
    /// <summary>Billeteras móviles (Deuna, etc.).</summary>
    DineroElectronico,
    /// <summary>Venta a crédito: genera una cuenta por cobrar.</summary>
    Credito
}

/// <summary>Forma en que se pagó (o se pagará) una parte de la factura. Una factura puede tener varias.</summary>
public class PagoFactura
{
    public int Id { get; set; }

    public int FacturaId { get; set; }
    public Factura Factura { get; set; } = null!;

    public FormaPago FormaPago { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Valor { get; set; }

    /// <summary>Solo para crédito: días de plazo.</summary>
    public int? PlazoDias { get; set; }
}

public enum EstadoCuenta
{
    Pendiente,
    Pagada,
    Anulada
}

/// <summary>Saldo pendiente de una venta a crédito.</summary>
public class CuentaPorCobrar
{
    public int Id { get; set; }

    public int FacturaId { get; set; }
    public Factura Factura { get; set; } = null!;

    public int ClienteId { get; set; }
    public Cliente Cliente { get; set; } = null!;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Valor { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Saldo { get; set; }

    public DateOnly FechaVencimiento { get; set; }

    public EstadoCuenta Estado { get; set; } = EstadoCuenta.Pendiente;

    public List<Abono> Abonos { get; set; } = [];
}

public class Abono
{
    public int Id { get; set; }

    public int CuentaPorCobrarId { get; set; }
    public CuentaPorCobrar CuentaPorCobrar { get; set; } = null!;

    public DateTime Fecha { get; set; } = DateTime.UtcNow;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Valor { get; set; }

    public FormaPago FormaPago { get; set; }

    [Required, MaxLength(200)]
    public string Usuario { get; set; } = string.Empty;
}
