using System.ComponentModel.DataAnnotations;
using Facturacion.Api.Models;

namespace Facturacion.Api.DTOs;

public record ComponenteComboDto(int ProductoId, string ProductoNombre, int Cantidad);

public record ProductoDto(
    int Id,
    string Codigo,
    string Nombre,
    string? Descripcion,
    decimal Precio,
    TipoProducto Tipo,
    int TarifaIvaId,
    string TarifaIva,
    decimal PorcentajeIva,
    /// <summary>Bienes: suma de bodegas. Combos: cuántos se pueden armar. Servicios: null.</summary>
    int? Stock,
    int StockMinimo,
    bool BajoMinimo,
    bool Activo,
    List<ComponenteComboDto> Componentes);

public class CrearProductoDto
{
    [Required, MaxLength(25)]
    public string Codigo { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Descripcion { get; set; }

    [Range(0, 999999)]
    public decimal Precio { get; set; }

    public TipoProducto Tipo { get; set; } = TipoProducto.Bien;

    /// <summary>Tarifa de IVA (ver GET /api/catalogos/tarifas-iva). Por defecto 3 = IVA 15 %.</summary>
    public int TarifaIvaId { get; set; } = 3;

    /// <summary>Solo al crear un bien: entra a la Bodega Matriz como saldo inicial del kardex.</summary>
    [Range(0, 1_000_000)]
    public int StockInicial { get; set; }

    [Range(0, 1_000_000)]
    public int StockMinimo { get; set; }

    /// <summary>Solo para combos: bienes que lo componen.</summary>
    public List<CrearComponenteDto> Componentes { get; set; } = [];
}

public class CrearComponenteDto
{
    public int ProductoId { get; set; }

    [Range(1, 1000)]
    public int Cantidad { get; set; }
}
