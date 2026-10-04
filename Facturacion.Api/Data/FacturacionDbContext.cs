using Facturacion.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Facturacion.Api.Data;

public class FacturacionDbContext(DbContextOptions<FacturacionDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<ComponenteCombo> ComponentesCombo => Set<ComponenteCombo>();
    public DbSet<TarifaIva> TarifasIva => Set<TarifaIva>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Factura> Facturas => Set<Factura>();
    public DbSet<DetalleFactura> DetallesFactura => Set<DetalleFactura>();
    public DbSet<PagoFactura> PagosFactura => Set<PagoFactura>();
    public DbSet<CuentaPorCobrar> CuentasPorCobrar => Set<CuentaPorCobrar>();
    public DbSet<Abono> Abonos => Set<Abono>();
    public DbSet<PuntoEmision> PuntosEmision => Set<PuntoEmision>();
    public DbSet<Bodega> Bodegas => Set<Bodega>();
    public DbSet<ProductoStock> ProductoStocks => Set<ProductoStock>();
    public DbSet<MovimientoInventario> MovimientosInventario => Set<MovimientoInventario>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Todas las fechas se guardan en UTC. SQLite no guarda la zona, así que al leerlas se marcan
        // como UTC: el JSON sale con "Z" y el navegador las muestra en hora local (Ecuador).
        configurationBuilder.Properties<DateTime>().HaveConversion<FechaUtcConverter>();
    }

    private class FechaUtcConverter() : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Ningún borrado en cascada por defecto: un documento tributario no debe desaparecer
        // porque se borró su cliente o producto. Solo las partes de un mismo documento van en cascada.
        foreach (var fk in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;

        // ===== Productos =====
        modelBuilder.Entity<Producto>(e =>
        {
            e.HasIndex(p => p.Codigo).IsUnique();
            e.Property(p => p.Tipo).HasConversion<string>().HasMaxLength(10);
            e.ToTable(t => t.HasCheckConstraint("CK_Producto_Precio", "Precio >= 0"));
            e.HasMany(p => p.Componentes).WithOne(c => c.Combo)
                .HasForeignKey(c => c.ComboId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ComponenteCombo>(e =>
        {
            e.HasOne(c => c.Producto).WithMany().HasForeignKey(c => c.ProductoId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(c => new { c.ComboId, c.ProductoId }).IsUnique();
            e.ToTable(t => t.HasCheckConstraint("CK_ComponenteCombo_Cantidad", "Cantidad > 0"));
        });

        modelBuilder.Entity<TarifaIva>(e =>
        {
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_TarifaIva_Porcentaje", "Porcentaje >= 0 AND Porcentaje <= 100");
                t.HasCheckConstraint("CK_TarifaIva_Vigencia", "VigenteHasta IS NULL OR VigenteHasta >= VigenteDesde");
            });
        });

        // ===== Clientes y usuarios =====
        modelBuilder.Entity<Cliente>().HasIndex(c => c.Identificacion).IsUnique();
        modelBuilder.Entity<Usuario>().HasIndex(u => u.Email).IsUnique();

        // ===== Facturación =====
        modelBuilder.Entity<Factura>(e =>
        {
            e.HasIndex(f => f.Numero).IsUnique();
            // Garantía en la BD: nunca dos facturas con el mismo secuencial en un punto de emisión
            e.HasIndex(f => new { f.PuntoEmisionId, f.Secuencial }).IsUnique();
            e.HasIndex(f => f.FechaEmision);
            e.HasMany(f => f.Detalles).WithOne(d => d.Factura).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(f => f.Pagos).WithOne(p => p.Factura).OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Factura_Secuencial", "Secuencial > 0");
                t.HasCheckConstraint("CK_Factura_Totales", "Subtotal >= 0 AND TotalIva >= 0 AND Total >= 0");
            });
        });

        modelBuilder.Entity<DetalleFactura>(e => e.ToTable(t =>
        {
            t.HasCheckConstraint("CK_DetalleFactura_Cantidad", "Cantidad > 0");
            t.HasCheckConstraint("CK_DetalleFactura_Precio", "PrecioUnitario >= 0");
        }));

        modelBuilder.Entity<PagoFactura>(e =>
        {
            e.Property(p => p.FormaPago).HasConversion<string>().HasMaxLength(20);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_PagoFactura_Valor", "Valor > 0");
                t.HasCheckConstraint("CK_PagoFactura_Plazo", "PlazoDias IS NULL OR PlazoDias BETWEEN 1 AND 365");
            });
        });

        modelBuilder.Entity<PuntoEmision>(e =>
        {
            e.HasIndex(p => new { p.Establecimiento, p.Codigo }).IsUnique();
            e.Ignore(p => p.Serie);
            e.ToTable(t => t.HasCheckConstraint("CK_PuntoEmision_Secuencial", "SecuencialActual >= 0"));
        });

        // ===== Cobranzas =====
        modelBuilder.Entity<CuentaPorCobrar>(e =>
        {
            e.HasOne(c => c.Factura).WithOne(f => f.CuentaPorCobrar)
                .HasForeignKey<CuentaPorCobrar>(c => c.FacturaId).OnDelete(DeleteBehavior.Restrict);
            e.Property(c => c.Estado).HasConversion<string>().HasMaxLength(10);
            e.HasIndex(c => new { c.Estado, c.FechaVencimiento });
            e.HasMany(c => c.Abonos).WithOne(a => a.CuentaPorCobrar).OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t => t.HasCheckConstraint("CK_CuentaPorCobrar_Saldo", "Saldo >= 0 AND Saldo <= Valor"));
        });

        modelBuilder.Entity<Abono>(e =>
        {
            e.Property(a => a.FormaPago).HasConversion<string>().HasMaxLength(20);
            e.ToTable(t => t.HasCheckConstraint("CK_Abono_Valor", "Valor > 0"));
        });

        // ===== Inventario =====
        modelBuilder.Entity<ProductoStock>(e =>
        {
            e.HasIndex(s => new { s.ProductoId, s.BodegaId }).IsUnique();
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_ProductoStock_Cantidad", "Cantidad >= 0");
                t.HasCheckConstraint("CK_ProductoStock_Minimo", "StockMinimo >= 0");
            });
        });

        modelBuilder.Entity<MovimientoInventario>(e =>
        {
            e.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(m => new { m.ProductoId, m.BodegaId, m.Fecha });
            e.ToTable(t => t.HasCheckConstraint("CK_Movimiento_Saldo", "SaldoResultante >= 0 AND Cantidad <> 0"));
        });

        SembrarDatosDemo(modelBuilder);
    }

    /// <summary>
    /// Datos de demostración realistas (Ecuador). Los hashes son fijos (no BCrypt.HashPassword en runtime)
    /// porque HasData debe ser determinístico o EF falla con PendingModelChangesWarning.
    /// El stock inicial no va aquí: lo carga <c>DemoSeeder</c> como movimiento de kardex.
    /// </summary>
    private static void SembrarDatosDemo(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>().HasData(
            new Usuario { Id = 1, Email = "admin@facturacion.app", Nombre = "Administrador Demo", Rol = RolUsuario.Admin, PasswordHash = "$2a$11$kSg0JBib7cgq.yS9QbDwf.iy5dEAA0WjyWYLjmEh.S9qm//nqIg4S" },
            new Usuario { Id = 2, Email = "vendedor@facturacion.app", Nombre = "Vendedor Demo", Rol = RolUsuario.Vendedor, PasswordHash = "$2a$11$qcx6yyVjcElKjcrbM/KIO.vThaVt9l.BNDTUJqDRf8DvcZRgyTj6C" }
        );

        modelBuilder.Entity<TarifaIva>().HasData(
            new TarifaIva { Id = 1, CodigoSri = "0", Porcentaje = 0m, Descripcion = "IVA 0 %", VigenteDesde = new DateOnly(2000, 1, 1) },
            new TarifaIva { Id = 2, CodigoSri = "2", Porcentaje = 12m, Descripcion = "IVA 12 %", VigenteDesde = new DateOnly(2000, 1, 1), VigenteHasta = new DateOnly(2024, 3, 31) },
            new TarifaIva { Id = 3, CodigoSri = "4", Porcentaje = 15m, Descripcion = "IVA 15 %", VigenteDesde = new DateOnly(2024, 4, 1) },
            new TarifaIva { Id = 4, CodigoSri = "5", Porcentaje = 5m, Descripcion = "IVA 5 % (materiales de construcción)", VigenteDesde = new DateOnly(2024, 4, 1) },
            new TarifaIva { Id = 5, CodigoSri = "6", Porcentaje = 0m, Descripcion = "No objeto de IVA", VigenteDesde = new DateOnly(2000, 1, 1) },
            new TarifaIva { Id = 6, CodigoSri = "7", Porcentaje = 0m, Descripcion = "Exento de IVA", VigenteDesde = new DateOnly(2000, 1, 1) }
        );

        modelBuilder.Entity<Bodega>().HasData(
            new Bodega { Id = 1, Nombre = "Bodega Matriz" },
            new Bodega { Id = 2, Nombre = "Bodega Sucursal Mercado" }
        );

        modelBuilder.Entity<PuntoEmision>().HasData(
            new PuntoEmision { Id = 1, Establecimiento = "001", Codigo = "001", Nombre = "Caja Matriz", BodegaId = 1, DireccionEstablecimiento = "Av. Daniel León Borja y Chile, Riobamba" },
            new PuntoEmision { Id = 2, Establecimiento = "001", Codigo = "002", Nombre = "Ventas por WhatsApp", BodegaId = 1, DireccionEstablecimiento = "Av. Daniel León Borja y Chile, Riobamba" },
            new PuntoEmision { Id = 3, Establecimiento = "002", Codigo = "001", Nombre = "Sucursal Mercado", BodegaId = 2, DireccionEstablecimiento = "Mercado La Condamine, Riobamba" }
        );

        modelBuilder.Entity<Producto>().HasData(
            new Producto { Id = 1, Codigo = "HW-001", Nombre = "Hot Wheels Nissan Skyline GT-R (BNR34)", Descripcion = "Car Culture - Japan Historics", Precio = 12.50m, TarifaIvaId = 3 },
            new Producto { Id = 2, Codigo = "HW-002", Nombre = "Hot Wheels '70 Dodge Charger", Descripcion = "Boulevard - STH", Precio = 25.00m, TarifaIvaId = 3 },
            new Producto { Id = 3, Codigo = "HW-003", Nombre = "Hot Wheels Porsche 911 GT3 RS", Descripcion = "Premium - Euro Speed", Precio = 9.99m, TarifaIvaId = 3 },
            new Producto { Id = 4, Codigo = "SV-001", Nombre = "Servicio de desarrollo de software (hora)", Precio = 25.00m, TarifaIvaId = 3, Tipo = TipoProducto.Servicio },
            new Producto { Id = 5, Codigo = "LB-001", Nombre = "Novela digital - Capítulos compilados", Precio = 4.99m, TarifaIvaId = 1 },
            new Producto { Id = 6, Codigo = "DS-P01", Nombre = "Plato plástico 9\" blanco x25", Descripcion = "Desechables", Precio = 2.00m, TarifaIvaId = 3 },
            new Producto { Id = 7, Codigo = "DS-V01", Nombre = "Vaso plástico 7 oz x50", Descripcion = "Desechables", Precio = 1.90m, TarifaIvaId = 3 },
            new Producto { Id = 8, Codigo = "DS-C01", Nombre = "Cucharas plásticas x50", Descripcion = "Desechables", Precio = 1.60m, TarifaIvaId = 3 },
            new Producto { Id = 9, Codigo = "DS-S01", Nombre = "Servilletas 1 hoja x100", Descripcion = "Desechables", Precio = 1.40m, TarifaIvaId = 3 },
            new Producto { Id = 10, Codigo = "DS-T01", Nombre = "Contenedor foam bisagra x25", Descripcion = "Desechables", Precio = 4.00m, TarifaIvaId = 3 },
            new Producto { Id = 11, Codigo = "DS-CF50", Nombre = "Combo Fiesta 50 personas", Descripcion = "2 platos x25 + vasos + cucharas + servilletas", Precio = 8.00m, TarifaIvaId = 3, Tipo = TipoProducto.Combo }
        );

        modelBuilder.Entity<ComponenteCombo>().HasData(
            new ComponenteCombo { Id = 1, ComboId = 11, ProductoId = 6, Cantidad = 2 },
            new ComponenteCombo { Id = 2, ComboId = 11, ProductoId = 7, Cantidad = 1 },
            new ComponenteCombo { Id = 3, ComboId = 11, ProductoId = 8, Cantidad = 1 },
            new ComponenteCombo { Id = 4, ComboId = 11, ProductoId = 9, Cantidad = 1 }
        );

        modelBuilder.Entity<Cliente>().HasData(
            new Cliente { Id = 1, TipoIdentificacion = TipoIdentificacion.ConsumidorFinal, Identificacion = "9999999999999", Nombre = "Consumidor Final" },
            new Cliente { Id = 2, TipoIdentificacion = TipoIdentificacion.Ruc, Identificacion = "0601234567001", Nombre = "Comercial Riobamba S.A.", Email = "compras@comercialriobamba.ec", Telefono = "032950123", Direccion = "Av. Daniel León Borja y Chile, Riobamba" },
            new Cliente { Id = 3, TipoIdentificacion = TipoIdentificacion.Cedula, Identificacion = "0603456789", Nombre = "María Fernanda Quizhpi", Email = "mafe.quizhpi@mail.com", Telefono = "0987654321", Direccion = "Calbay y Primera Constituyente, Riobamba" }
        );
    }
}
