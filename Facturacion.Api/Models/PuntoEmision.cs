using System.ComponentModel.DataAnnotations;

namespace Facturacion.Api.Models;

/// <summary>
/// Punto de emisión SRI (caja). Cada uno lleva su propio secuencial:
/// 001-001 (matriz, caja 1), 001-002 (matriz, ventas en línea), 002-001 (sucursal)...
/// </summary>
public class PuntoEmision
{
    public int Id { get; set; }

    /// <summary>Código del establecimiento (3 dígitos).</summary>
    [Required, MaxLength(3)]
    public string Establecimiento { get; set; } = "001";

    /// <summary>Código del punto de emisión (3 dígitos).</summary>
    [Required, MaxLength(3)]
    public string Codigo { get; set; } = "001";

    [Required, MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? DireccionEstablecimiento { get; set; }

    /// <summary>Bodega de la que se descuenta el stock al facturar en este punto.</summary>
    public int BodegaId { get; set; }
    public Bodega Bodega { get; set; } = null!;

    /// <summary>Último secuencial usado. Se incrementa dentro de la transacción de emisión.</summary>
    public int SecuencialActual { get; set; }

    public bool Activo { get; set; } = true;

    public string Serie => $"{Establecimiento}-{Codigo}";
}
