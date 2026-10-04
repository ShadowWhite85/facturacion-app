using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Facturacion.Api.Migrations
{
    /// <inheritdoc />
    public partial class PuntosEmisionTarifasPagosKardex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DetallesFactura_Productos_ProductoId",
                table: "DetallesFactura");

            migrationBuilder.DropForeignKey(
                name: "FK_Facturas_Clientes_ClienteId",
                table: "Facturas");

            // Las columnas Productos.Stock y Productos.PorcentajeIva se conservan hasta copiar sus datos
            // al kardex y a TarifaIvaId (más abajo); recién entonces se eliminan.
            migrationBuilder.AddColumn<int>(
                name: "TarifaIvaId",
                table: "Productos",
                type: "INTEGER",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<string>(
                name: "Tipo",
                table: "Productos",
                type: "TEXT",
                maxLength: 10,
                nullable: false,
                defaultValue: "Bien");

            migrationBuilder.AddColumn<string>(
                name: "CreadoPor",
                table: "Facturas",
                type: "TEXT",
                maxLength: 200,
                nullable: false,
                defaultValue: "sistema");

            migrationBuilder.AddColumn<int>(
                name: "PuntoEmisionId",
                table: "Facturas",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "Secuencial",
                table: "Facturas",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "CodigoPorcentajeIva",
                table: "DetallesFactura",
                type: "TEXT",
                maxLength: 2,
                nullable: false,
                defaultValue: "4");

            migrationBuilder.AddColumn<decimal>(
                name: "ValorIva",
                table: "DetallesFactura",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "Bodegas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Activo = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bodegas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ComponentesCombo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ComboId = table.Column<int>(type: "INTEGER", nullable: false),
                    ProductoId = table.Column<int>(type: "INTEGER", nullable: false),
                    Cantidad = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComponentesCombo", x => x.Id);
                    table.CheckConstraint("CK_ComponenteCombo_Cantidad", "Cantidad > 0");
                    table.ForeignKey(
                        name: "FK_ComponentesCombo_Productos_ComboId",
                        column: x => x.ComboId,
                        principalTable: "Productos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ComponentesCombo_Productos_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Productos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CuentasPorCobrar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FacturaId = table.Column<int>(type: "INTEGER", nullable: false),
                    ClienteId = table.Column<int>(type: "INTEGER", nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Saldo = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    FechaVencimiento = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Estado = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CuentasPorCobrar", x => x.Id);
                    table.CheckConstraint("CK_CuentaPorCobrar_Saldo", "Saldo >= 0 AND Saldo <= Valor");
                    table.ForeignKey(
                        name: "FK_CuentasPorCobrar_Clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CuentasPorCobrar_Facturas_FacturaId",
                        column: x => x.FacturaId,
                        principalTable: "Facturas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PagosFactura",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FacturaId = table.Column<int>(type: "INTEGER", nullable: false),
                    FormaPago = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PlazoDias = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PagosFactura", x => x.Id);
                    table.CheckConstraint("CK_PagoFactura_Plazo", "PlazoDias IS NULL OR PlazoDias BETWEEN 1 AND 365");
                    table.CheckConstraint("CK_PagoFactura_Valor", "Valor > 0");
                    table.ForeignKey(
                        name: "FK_PagosFactura_Facturas_FacturaId",
                        column: x => x.FacturaId,
                        principalTable: "Facturas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TarifasIva",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CodigoSri = table.Column<string>(type: "TEXT", maxLength: 2, nullable: false),
                    Porcentaje = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    Descripcion = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    VigenteDesde = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    VigenteHasta = table.Column<DateOnly>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TarifasIva", x => x.Id);
                    table.CheckConstraint("CK_TarifaIva_Porcentaje", "Porcentaje >= 0 AND Porcentaje <= 100");
                    table.CheckConstraint("CK_TarifaIva_Vigencia", "VigenteHasta IS NULL OR VigenteHasta >= VigenteDesde");
                });

            migrationBuilder.CreateTable(
                name: "MovimientosInventario",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Fecha = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ProductoId = table.Column<int>(type: "INTEGER", nullable: false),
                    BodegaId = table.Column<int>(type: "INTEGER", nullable: false),
                    Tipo = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Cantidad = table.Column<int>(type: "INTEGER", nullable: false),
                    SaldoResultante = table.Column<int>(type: "INTEGER", nullable: false),
                    FacturaId = table.Column<int>(type: "INTEGER", nullable: true),
                    Detalle = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    Usuario = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientosInventario", x => x.Id);
                    table.CheckConstraint("CK_Movimiento_Saldo", "SaldoResultante >= 0 AND Cantidad <> 0");
                    table.ForeignKey(
                        name: "FK_MovimientosInventario_Bodegas_BodegaId",
                        column: x => x.BodegaId,
                        principalTable: "Bodegas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosInventario_Facturas_FacturaId",
                        column: x => x.FacturaId,
                        principalTable: "Facturas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosInventario_Productos_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Productos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductoStocks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProductoId = table.Column<int>(type: "INTEGER", nullable: false),
                    BodegaId = table.Column<int>(type: "INTEGER", nullable: false),
                    Cantidad = table.Column<int>(type: "INTEGER", nullable: false),
                    StockMinimo = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductoStocks", x => x.Id);
                    table.CheckConstraint("CK_ProductoStock_Cantidad", "Cantidad >= 0");
                    table.CheckConstraint("CK_ProductoStock_Minimo", "StockMinimo >= 0");
                    table.ForeignKey(
                        name: "FK_ProductoStocks_Bodegas_BodegaId",
                        column: x => x.BodegaId,
                        principalTable: "Bodegas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductoStocks_Productos_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Productos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PuntosEmision",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Establecimiento = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    Codigo = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    DireccionEstablecimiento = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    BodegaId = table.Column<int>(type: "INTEGER", nullable: false),
                    SecuencialActual = table.Column<int>(type: "INTEGER", nullable: false),
                    Activo = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PuntosEmision", x => x.Id);
                    table.CheckConstraint("CK_PuntoEmision_Secuencial", "SecuencialActual >= 0");
                    table.ForeignKey(
                        name: "FK_PuntosEmision_Bodegas_BodegaId",
                        column: x => x.BodegaId,
                        principalTable: "Bodegas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Abonos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CuentaPorCobrarId = table.Column<int>(type: "INTEGER", nullable: false),
                    Fecha = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    FormaPago = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Usuario = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Abonos", x => x.Id);
                    table.CheckConstraint("CK_Abono_Valor", "Valor > 0");
                    table.ForeignKey(
                        name: "FK_Abonos_CuentasPorCobrar_CuentaPorCobrarId",
                        column: x => x.CuentaPorCobrarId,
                        principalTable: "CuentasPorCobrar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Bodegas",
                columns: new[] { "Id", "Activo", "Nombre" },
                values: new object[,]
                {
                    { 1, true, "Bodega Matriz" },
                    { 2, true, "Bodega Sucursal Mercado" }
                });

            migrationBuilder.UpdateData(
                table: "Productos",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "TarifaIvaId", "Tipo" },
                values: new object[] { 3, "Bien" });

            migrationBuilder.UpdateData(
                table: "Productos",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "TarifaIvaId", "Tipo" },
                values: new object[] { 3, "Bien" });

            migrationBuilder.UpdateData(
                table: "Productos",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "TarifaIvaId", "Tipo" },
                values: new object[] { 3, "Bien" });

            migrationBuilder.UpdateData(
                table: "Productos",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "TarifaIvaId", "Tipo" },
                values: new object[] { 3, "Servicio" });

            migrationBuilder.UpdateData(
                table: "Productos",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "TarifaIvaId", "Tipo" },
                values: new object[] { 1, "Bien" });

            migrationBuilder.InsertData(
                table: "TarifasIva",
                columns: new[] { "Id", "CodigoSri", "Descripcion", "Porcentaje", "VigenteDesde", "VigenteHasta" },
                values: new object[,]
                {
                    { 1, "0", "IVA 0 %", 0m, new DateOnly(2000, 1, 1), null },
                    { 2, "2", "IVA 12 %", 12m, new DateOnly(2000, 1, 1), new DateOnly(2024, 3, 31) },
                    { 3, "4", "IVA 15 %", 15m, new DateOnly(2024, 4, 1), null },
                    { 4, "5", "IVA 5 % (materiales de construcción)", 5m, new DateOnly(2024, 4, 1), null },
                    { 5, "6", "No objeto de IVA", 0m, new DateOnly(2000, 1, 1), null },
                    { 6, "7", "Exento de IVA", 0m, new DateOnly(2000, 1, 1), null }
                });

            // ===== Migración de datos existentes =====
            // 1) Tarifa de IVA según el porcentaje que tenía cada producto
            migrationBuilder.Sql("""
                UPDATE Productos SET TarifaIvaId = CASE
                    WHEN CAST(PorcentajeIva AS REAL) = 0 THEN 1
                    WHEN CAST(PorcentajeIva AS REAL) = 5 THEN 4
                    ELSE 3 END;
                """);

            // 2) El stock de cada bien pasa a la Bodega Matriz con su línea de saldo inicial en el kardex
            migrationBuilder.Sql("""
                INSERT INTO ProductoStocks (ProductoId, BodegaId, Cantidad, StockMinimo)
                SELECT Id, 1, MAX(Stock, 0), 0 FROM Productos WHERE Tipo = 'Bien';

                INSERT INTO MovimientosInventario (Fecha, ProductoId, BodegaId, Tipo, Cantidad, SaldoResultante, Detalle, Usuario)
                SELECT strftime('%Y-%m-%d %H:%M:%S', 'now'), Id, 1, 'SaldoInicial', Stock, Stock, 'Saldo migrado del modelo anterior', 'migración'
                FROM Productos WHERE Tipo = 'Bien' AND Stock > 0;
                """);

            // 3) Detalles: código SRI y valor de IVA por línea redondeado
            migrationBuilder.Sql("""
                UPDATE DetallesFactura SET
                    CodigoPorcentajeIva = CASE
                        WHEN CAST(PorcentajeIva AS REAL) = 0 THEN '0'
                        WHEN CAST(PorcentajeIva AS REAL) = 5 THEN '5'
                        WHEN CAST(PorcentajeIva AS REAL) = 12 THEN '2'
                        ELSE '4' END,
                    ValorIva = ROUND(CAST(Subtotal AS REAL) * CAST(PorcentajeIva AS REAL) / 100.0, 2);
                """);

            // 4) Facturas existentes: secuencial tomado del número 001-001-#########, pagadas en efectivo
            migrationBuilder.Sql("""
                UPDATE Facturas SET PuntoEmisionId = 1, Secuencial = CAST(substr(Numero, 9) AS INTEGER), CreadoPor = 'migración';

                INSERT INTO PagosFactura (FacturaId, FormaPago, Valor, PlazoDias)
                SELECT Id, 'Efectivo', Total, NULL FROM Facturas WHERE CAST(Total AS REAL) > 0;
                """);

            migrationBuilder.DropColumn(
                name: "PorcentajeIva",
                table: "Productos");

            migrationBuilder.DropColumn(
                name: "Stock",
                table: "Productos");

            // SQLite elimina Stock/PorcentajeIva al final (reconstruye la tabla), así que en este punto
            // las columnas aún existen y son NOT NULL: los productos nuevos se insertan con SQL que las incluye.
            migrationBuilder.Sql("""
                INSERT INTO Productos (Id, Activo, Codigo, Descripcion, Nombre, Precio, TarifaIvaId, Tipo, Stock, PorcentajeIva) VALUES
                    (6, 1, 'DS-P01', 'Desechables', 'Plato plástico 9" blanco x25', '2.0', 3, 'Bien', 0, '15.0'),
                    (7, 1, 'DS-V01', 'Desechables', 'Vaso plástico 7 oz x50', '1.9', 3, 'Bien', 0, '15.0'),
                    (8, 1, 'DS-C01', 'Desechables', 'Cucharas plásticas x50', '1.6', 3, 'Bien', 0, '15.0'),
                    (9, 1, 'DS-S01', 'Desechables', 'Servilletas 1 hoja x100', '1.4', 3, 'Bien', 0, '15.0'),
                    (10, 1, 'DS-T01', 'Desechables', 'Contenedor foam bisagra x25', '4.0', 3, 'Bien', 0, '15.0'),
                    (11, 1, 'DS-CF50', '2 platos x25 + vasos + cucharas + servilletas', 'Combo Fiesta 50 personas', '8.0', 3, 'Combo', 0, '15.0');
                """);

            migrationBuilder.InsertData(
                table: "PuntosEmision",
                columns: new[] { "Id", "Activo", "BodegaId", "Codigo", "DireccionEstablecimiento", "Establecimiento", "Nombre", "SecuencialActual" },
                values: new object[,]
                {
                    { 1, true, 1, "001", "Av. Daniel León Borja y Chile, Riobamba", "001", "Caja Matriz", 0 },
                    { 2, true, 1, "002", "Av. Daniel León Borja y Chile, Riobamba", "001", "Ventas por WhatsApp", 0 },
                    { 3, true, 2, "001", "Mercado La Condamine, Riobamba", "002", "Sucursal Mercado", 0 }
                });

            migrationBuilder.Sql("""
                UPDATE PuntosEmision
                SET SecuencialActual = COALESCE((SELECT MAX(Secuencial) FROM Facturas WHERE PuntoEmisionId = 1), 0)
                WHERE Id = 1;
                """);

            migrationBuilder.InsertData(
                table: "ComponentesCombo",
                columns: new[] { "Id", "Cantidad", "ComboId", "ProductoId" },
                values: new object[,]
                {
                    { 1, 2, 11, 6 },
                    { 2, 1, 11, 7 },
                    { 3, 1, 11, 8 },
                    { 4, 1, 11, 9 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Productos_TarifaIvaId",
                table: "Productos",
                column: "TarifaIvaId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Producto_Precio",
                table: "Productos",
                sql: "Precio >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_Facturas_FechaEmision",
                table: "Facturas",
                column: "FechaEmision");

            migrationBuilder.CreateIndex(
                name: "IX_Facturas_PuntoEmisionId_Secuencial",
                table: "Facturas",
                columns: new[] { "PuntoEmisionId", "Secuencial" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Factura_Secuencial",
                table: "Facturas",
                sql: "Secuencial > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Factura_Totales",
                table: "Facturas",
                sql: "Subtotal >= 0 AND TotalIva >= 0 AND Total >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DetalleFactura_Cantidad",
                table: "DetallesFactura",
                sql: "Cantidad > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DetalleFactura_Precio",
                table: "DetallesFactura",
                sql: "PrecioUnitario >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_Abonos_CuentaPorCobrarId",
                table: "Abonos",
                column: "CuentaPorCobrarId");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentesCombo_ComboId_ProductoId",
                table: "ComponentesCombo",
                columns: new[] { "ComboId", "ProductoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComponentesCombo_ProductoId",
                table: "ComponentesCombo",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_CuentasPorCobrar_ClienteId",
                table: "CuentasPorCobrar",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_CuentasPorCobrar_Estado_FechaVencimiento",
                table: "CuentasPorCobrar",
                columns: new[] { "Estado", "FechaVencimiento" });

            migrationBuilder.CreateIndex(
                name: "IX_CuentasPorCobrar_FacturaId",
                table: "CuentasPorCobrar",
                column: "FacturaId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_BodegaId",
                table: "MovimientosInventario",
                column: "BodegaId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_FacturaId",
                table: "MovimientosInventario",
                column: "FacturaId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_ProductoId_BodegaId_Fecha",
                table: "MovimientosInventario",
                columns: new[] { "ProductoId", "BodegaId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_PagosFactura_FacturaId",
                table: "PagosFactura",
                column: "FacturaId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductoStocks_BodegaId",
                table: "ProductoStocks",
                column: "BodegaId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductoStocks_ProductoId_BodegaId",
                table: "ProductoStocks",
                columns: new[] { "ProductoId", "BodegaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PuntosEmision_BodegaId",
                table: "PuntosEmision",
                column: "BodegaId");

            migrationBuilder.CreateIndex(
                name: "IX_PuntosEmision_Establecimiento_Codigo",
                table: "PuntosEmision",
                columns: new[] { "Establecimiento", "Codigo" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_DetallesFactura_Productos_ProductoId",
                table: "DetallesFactura",
                column: "ProductoId",
                principalTable: "Productos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Facturas_Clientes_ClienteId",
                table: "Facturas",
                column: "ClienteId",
                principalTable: "Clientes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Facturas_PuntosEmision_PuntoEmisionId",
                table: "Facturas",
                column: "PuntoEmisionId",
                principalTable: "PuntosEmision",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Productos_TarifasIva_TarifaIvaId",
                table: "Productos",
                column: "TarifaIvaId",
                principalTable: "TarifasIva",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Stock",
                table: "Productos",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "PorcentajeIva",
                table: "Productos",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 15m);

            migrationBuilder.Sql("""
                UPDATE Productos SET
                    Stock = COALESCE((SELECT SUM(Cantidad) FROM ProductoStocks s WHERE s.ProductoId = Productos.Id), 0),
                    PorcentajeIva = (SELECT Porcentaje FROM TarifasIva t WHERE t.Id = Productos.TarifaIvaId);
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_DetallesFactura_Productos_ProductoId",
                table: "DetallesFactura");

            migrationBuilder.DropForeignKey(
                name: "FK_Facturas_Clientes_ClienteId",
                table: "Facturas");

            migrationBuilder.DropForeignKey(
                name: "FK_Facturas_PuntosEmision_PuntoEmisionId",
                table: "Facturas");

            migrationBuilder.DropForeignKey(
                name: "FK_Productos_TarifasIva_TarifaIvaId",
                table: "Productos");

            migrationBuilder.DropTable(
                name: "Abonos");

            migrationBuilder.DropTable(
                name: "ComponentesCombo");

            migrationBuilder.DropTable(
                name: "MovimientosInventario");

            migrationBuilder.DropTable(
                name: "PagosFactura");

            migrationBuilder.DropTable(
                name: "ProductoStocks");

            migrationBuilder.DropTable(
                name: "PuntosEmision");

            migrationBuilder.DropTable(
                name: "TarifasIva");

            migrationBuilder.DropTable(
                name: "CuentasPorCobrar");

            migrationBuilder.DropTable(
                name: "Bodegas");

            migrationBuilder.DropIndex(
                name: "IX_Productos_TarifaIvaId",
                table: "Productos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Producto_Precio",
                table: "Productos");

            migrationBuilder.DropIndex(
                name: "IX_Facturas_FechaEmision",
                table: "Facturas");

            migrationBuilder.DropIndex(
                name: "IX_Facturas_PuntoEmisionId_Secuencial",
                table: "Facturas");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Factura_Secuencial",
                table: "Facturas");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Factura_Totales",
                table: "Facturas");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DetalleFactura_Cantidad",
                table: "DetallesFactura");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DetalleFactura_Precio",
                table: "DetallesFactura");

            migrationBuilder.DeleteData(
                table: "Productos",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Productos",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Productos",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Productos",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Productos",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "Productos",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DropColumn(
                name: "Tipo",
                table: "Productos");

            migrationBuilder.DropColumn(
                name: "CreadoPor",
                table: "Facturas");

            migrationBuilder.DropColumn(
                name: "PuntoEmisionId",
                table: "Facturas");

            migrationBuilder.DropColumn(
                name: "Secuencial",
                table: "Facturas");

            migrationBuilder.DropColumn(
                name: "CodigoPorcentajeIva",
                table: "DetallesFactura");

            migrationBuilder.DropColumn(
                name: "ValorIva",
                table: "DetallesFactura");

            migrationBuilder.DropColumn(
                name: "TarifaIvaId",
                table: "Productos");

            migrationBuilder.AddForeignKey(
                name: "FK_DetallesFactura_Productos_ProductoId",
                table: "DetallesFactura",
                column: "ProductoId",
                principalTable: "Productos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Facturas_Clientes_ClienteId",
                table: "Facturas",
                column: "ClienteId",
                principalTable: "Clientes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
