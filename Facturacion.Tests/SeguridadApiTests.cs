using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Facturacion.Api.DTOs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Facturacion.Tests;

/// <summary>API completa (middleware incluido) sobre un archivo SQLite temporal.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"facturacion-test-{Guid.NewGuid():N}.db");

    protected virtual int IntentosLogin => 1000;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_dbPath}");
        builder.UseSetting("Seguridad:IntentosLoginPorMinuto", IntentosLogin.ToString());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        foreach (var sufijo in new[] { "", "-wal", "-shm" })
        {
            try { File.Delete(_dbPath + sufijo); } catch { /* mejor esfuerzo */ }
        }
    }
}

public class PermisosApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<HttpClient> ClienteComoAsync(string email, string password)
    {
        var client = factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        resp.EnsureSuccessStatusCode();
        var sesion = await resp.Content.ReadFromJsonAsync<RespuestaLoginDto>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.Token);
        return client;
    }

    private static CrearProductoDto Producto(string codigo, decimal precio) =>
        new() { Codigo = codigo, Nombre = "Producto " + codigo, Precio = precio, TarifaIvaId = 3 };

    [Fact]
    public async Task Vendedor_NoPuedeCrearNiCambiarPreciosDeProductos()
    {
        var vendedor = await ClienteComoAsync("vendedor@facturacion.app", "vendedor123");

        var crear = await vendedor.PostAsJsonAsync("/api/productos", Producto("V-1", 1m));
        var editar = await vendedor.PutAsJsonAsync("/api/productos/1", Producto("HW-001", 0.01m));

        Assert.Equal(HttpStatusCode.Forbidden, crear.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, editar.StatusCode);
    }

    [Fact]
    public async Task Admin_PuedeCrearProductos()
    {
        var admin = await ClienteComoAsync("admin@facturacion.app", "admin123");

        var crear = await admin.PostAsJsonAsync("/api/productos", Producto("A-1", 3m));

        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
    }

    [Fact]
    public async Task Vendedor_PuedeFacturar()
    {
        var vendedor = await ClienteComoAsync("vendedor@facturacion.app", "vendedor123");

        var resp = await vendedor.PostAsJsonAsync("/api/facturas", new
        {
            clienteId = 1,
            detalles = new[] { new { productoId = 4, cantidad = 1 } } // servicio: no depende del stock
        });

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
    }

    [Fact]
    public async Task SinToken_Return401()
    {
        var resp = await factory.CreateClient().GetAsync("/api/productos");

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }
}

public class LimiteLoginFactory : ApiFactory
{
    protected override int IntentosLogin => 2;
}

/// <summary>El límite de login se cuenta por IP real del visitante (X-Forwarded-For del proxy de Render).</summary>
public class LimiteLoginTests(LimiteLoginFactory factory) : IClassFixture<LimiteLoginFactory>
{
    private async Task<HttpStatusCode> IntentarAsync(HttpClient client, string ip)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { email = "admin@facturacion.app", password = "incorrecta" })
        };
        req.Headers.Add("X-Forwarded-For", ip);
        return (await client.SendAsync(req)).StatusCode;
    }

    [Fact]
    public async Task Login_SuperaElLimite_Return429_SoloParaEsaIp()
    {
        var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, await IntentarAsync(client, "203.0.113.10"));
        Assert.Equal(HttpStatusCode.Unauthorized, await IntentarAsync(client, "203.0.113.10"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await IntentarAsync(client, "203.0.113.10"));

        // Otro visitante no queda bloqueado por los intentos del primero
        Assert.Equal(HttpStatusCode.Unauthorized, await IntentarAsync(client, "198.51.100.20"));
    }
}
