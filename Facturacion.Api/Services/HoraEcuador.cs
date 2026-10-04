namespace Facturacion.Api.Services;

/// <summary>
/// Las fechas se guardan en UTC; el SRI y el usuario las ven en hora de Ecuador continental
/// (UTC-5, sin horario de verano).
/// </summary>
public static class HoraEcuador
{
    private static readonly TimeSpan Desfase = TimeSpan.FromHours(-5);

    public static DateTime DesdeUtc(DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).Add(Desfase);

    public static DateOnly Fecha(DateTime utc) => DateOnly.FromDateTime(DesdeUtc(utc));

    public static DateOnly Hoy() => Fecha(DateTime.UtcNow);
}
