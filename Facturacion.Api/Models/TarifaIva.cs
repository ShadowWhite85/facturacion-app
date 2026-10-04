using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturacion.Api.Models;

/// <summary>
/// Tarifa de IVA con periodo de vigencia. Cuando el SRI cambia una tarifa (ej. 12 % → 15 %
/// en abril de 2024) se cierra la anterior y se crea una nueva, sin tocar código.
/// </summary>
public class TarifaIva
{
    public int Id { get; set; }

    /// <summary>Código "codigoPorcentaje" del SRI: 0 = 0 %, 2 = 12 %, 4 = 15 %, 5 = 5 %, 6 = no objeto, 7 = exento.</summary>
    [Required, MaxLength(2)]
    public string CodigoSri { get; set; } = string.Empty;

    [Column(TypeName = "decimal(5,2)")]
    public decimal Porcentaje { get; set; }

    [Required, MaxLength(100)]
    public string Descripcion { get; set; } = string.Empty;

    public DateOnly VigenteDesde { get; set; }

    /// <summary>Último día de vigencia (inclusive). Null = vigente sin fecha de fin.</summary>
    public DateOnly? VigenteHasta { get; set; }

    public bool EstaVigente(DateOnly fecha) =>
        fecha >= VigenteDesde && (VigenteHasta is null || fecha <= VigenteHasta);
}
