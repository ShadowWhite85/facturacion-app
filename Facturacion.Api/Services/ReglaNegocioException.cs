namespace Facturacion.Api.Services;

/// <summary>Violación de una regla de negocio. Los controladores la traducen a 400 Bad Request.</summary>
public class ReglaNegocioException(string mensaje) : Exception(mensaje);
