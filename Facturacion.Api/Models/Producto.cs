using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturacion.Api.Models;

public enum TipoProducto
{
    /// <summary>Producto físico: controla stock por bodega y deja rastro en el kardex.</summary>
    Bien,
    /// <summary>Servicio: no maneja inventario.</summary>
    Servicio,
    /// <summary>Paquete de bienes (ej. "Combo Fiesta 50"): al venderlo descuenta el stock de sus componentes.</summary>
    Combo
}

public class Producto
{
    public int Id { get; set; }

    [Required, MaxLength(25)]
    public string Codigo { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Descripcion { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Precio { get; set; }

    public TipoProducto Tipo { get; set; } = TipoProducto.Bien;

    /// <summary>Tarifa de IVA vigente que aplica al producto (15 %, 5 %, 0 %...).</summary>
    public int TarifaIvaId { get; set; }
    public TarifaIva TarifaIva { get; set; } = null!;

    public bool Activo { get; set; } = true;

    /// <summary>Saldo por bodega (solo bienes). La fuente de verdad es el kardex.</summary>
    public List<ProductoStock> Stocks { get; set; } = [];

    /// <summary>Componentes cuando el producto es un combo.</summary>
    public List<ComponenteCombo> Componentes { get; set; } = [];

    public List<DetalleFactura> Detalles { get; set; } = [];
}

/// <summary>Un bien que forma parte de un combo, con la cantidad que se descuenta por cada combo vendido.</summary>
public class ComponenteCombo
{
    public int Id { get; set; }

    public int ComboId { get; set; }
    public Producto Combo { get; set; } = null!;

    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;

    public int Cantidad { get; set; }
}
