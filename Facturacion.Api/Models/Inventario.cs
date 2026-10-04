using System.ComponentModel.DataAnnotations;

namespace Facturacion.Api.Models;

public class Bodega
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    public bool Activo { get; set; } = true;
}

/// <summary>Saldo de un bien en una bodega. Solo lo modifica <c>InventarioService</c>, siempre junto a un movimiento de kardex.</summary>
public class ProductoStock
{
    public int Id { get; set; }

    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;

    public int BodegaId { get; set; }
    public Bodega Bodega { get; set; } = null!;

    public int Cantidad { get; set; }

    /// <summary>Por debajo de este nivel el producto aparece como "por reponer".</summary>
    public int StockMinimo { get; set; }
}

public enum TipoMovimiento
{
    /// <summary>Compra o entrada de mercadería.</summary>
    Ingreso,
    /// <summary>Salida por factura emitida.</summary>
    Venta,
    /// <summary>Reingreso por factura anulada.</summary>
    AnulacionVenta,
    /// <summary>Corrección por conteo físico (positiva o negativa). Solo admin.</summary>
    Ajuste,
    /// <summary>Saldo con el que arranca el kardex (carga inicial o migración).</summary>
    SaldoInicial
}

/// <summary>Línea del kardex: cada cambio de stock queda registrado con su saldo resultante.</summary>
public class MovimientoInventario
{
    public int Id { get; set; }

    public DateTime Fecha { get; set; } = DateTime.UtcNow;

    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;

    public int BodegaId { get; set; }
    public Bodega Bodega { get; set; } = null!;

    public TipoMovimiento Tipo { get; set; }

    /// <summary>Positivo = entrada, negativo = salida.</summary>
    public int Cantidad { get; set; }

    public int SaldoResultante { get; set; }

    public int? FacturaId { get; set; }
    public Factura? Factura { get; set; }

    [MaxLength(300)]
    public string? Detalle { get; set; }

    [Required, MaxLength(200)]
    public string Usuario { get; set; } = string.Empty;
}
