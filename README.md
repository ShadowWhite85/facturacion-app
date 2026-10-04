# 📦 FacturaciónApp

[![CI](https://github.com/ShadowWhite85/facturacion-app/actions/workflows/ci.yml/badge.svg)](https://github.com/ShadowWhite85/facturacion-app/actions/workflows/ci.yml)

Sistema de **facturación e inventario para pymes** adaptado al contexto ecuatoriano
(RUC, cédula, consumidor final, IVA configurable). API REST en **.NET 10** con
frontend en **Angular 22**.

> Proyecto de portafolio — desarrollado en Riobamba, Ecuador 🇪🇨

## 🌐 Demo en vivo

| | URL |
|---|---|
| **Frontend (Angular)** | https://shadowwhite85.github.io/facturacion-app/ |
| **API (.NET)** | https://facturacion-app-8c75.onrender.com/api *(requiere token; Swagger disponible en local: `/swagger`)* |

*La API puede tardar ~50 s en despertar la primera vez (plan gratuito de Render).*


## ✨ Funcionalidades

- **Puntos de emisión SRI:** cada caja (`001-001`, `001-002`, `002-001`...) lleva su propio
  secuencial y descuenta stock de su bodega; la BD impide números duplicados
- **Tarifas de IVA con vigencia:** 0 %, 5 %, 15 %, no objeto y exento con su código SRI. Un cambio
  de tarifa del SRI (ej. 12 % → 15 %) se aplica con una sola acción: se cierra la tarifa anterior,
  los productos pasan a la nueva y las facturas emitidas conservan su IVA original
- **Inventario por bodega con kardex:** cada entrada, venta, anulación y ajuste queda registrada
  con su saldo resultante y el usuario; stock mínimo y alerta de reposición
- **Combos y servicios:** un combo (ej. "Combo Fiesta 50") descuenta el stock de sus componentes;
  los servicios no manejan inventario
- **Formas de pago y crédito:** varias formas de pago por factura (efectivo, transferencia, Deuna,
  tarjetas) con códigos SRI; la venta a crédito genera una cuenta por cobrar con vencimiento y abonos
- **Clientes:** cédula, RUC, pasaporte o consumidor final, con identificación única
- **Facturación:** IVA calculado y redondeado por línea, todo en una transacción; anulación que
  reingresa al kardex exactamente lo que salió (bloqueada si la factura ya tiene abonos)
- **Autenticación JWT con roles:** el vendedor puede facturar; solo el admin puede anular
  y eliminar productos. Contraseñas hasheadas con BCrypt
- **API REST documentada** con Swagger UI (con botón Authorize para probar con token)

## 🔑 Credenciales de demostración

| Rol | Email | Contraseña | Permisos |
|---|---|---|---|
| Admin | `admin@facturacion.app` | `admin123` | Todo + anular facturas, ajustes de inventario, cambio de tarifas |
| Vendedor | `vendedor@facturacion.app` | `vendedor123` | Emitir facturas, registrar ingresos de mercadería y abonos |
- **Base de datos con datos de demostración** al primer arranque

## 📸 Capturas

| Facturas emitidas (3 puntos de emisión, pagos y saldo por cobrar) | Nueva factura (pago mixto efectivo + crédito) |
|---|---|
| ![Facturas](docs/capturas/facturas.png) | ![Nueva factura](docs/capturas/nueva-factura.png) |

| Productos (combos, servicios, tarifa de IVA, alerta de reposición) | Inventario por bodega y kardex |
|---|---|
| ![Productos](docs/capturas/productos.png) | ![Inventario y kardex](docs/capturas/inventario.png) |

| Cuentas por cobrar y abonos | Puntos de emisión y tarifas de IVA con vigencia |
|---|---|
| ![Cobranzas](docs/capturas/cobranzas.png) | ![Configuración](docs/capturas/configuracion.png) |

## 🔒 Seguridad y diseño de datos

Decisiones tomadas tras revisar sistemas de facturación reales en producción:

| Tema | Cómo se resuelve |
|---|---|
| Secretos | La clave JWT llega por configuración (`Jwt__Key` como variable de entorno); nada sensible se guarda en la BD |
| Contraseñas | BCrypt; login limitado a 5 intentos por minuto por IP real del visitante (HTTP 429, con `X-Forwarded-For` del proxy) |
| Numeración | Índice único `(PuntoEmision, Secuencial)` + secuencial tomado dentro de la transacción |
| Integridad | Restricciones `CHECK` en la BD (stock ≥ 0, cantidades > 0, saldo entre 0 y el valor, vigencias coherentes) y sin borrados en cascada sobre documentos tributarios |
| Inventario | El kardex es la fuente de verdad: el saldo por bodega solo cambia junto a un movimiento |
| Dinero | `decimal`, IVA redondeado por línea (igual que el XML del SRI) |
| Fechas | UTC en la BD; hora de Ecuador (UTC-5) en el XML, el RIDE y la interfaz |
| Auditoría | Usuario que emite cada factura, movimiento de kardex y abono |
| Permisos | El vendedor factura y cobra; crear productos, cambiar precios o IVA, ajustar inventario y anular es solo del admin |
| Contenedor | La imagen Docker corre con el usuario sin privilegios `app`, no como root |
| Migraciones | La migración que introdujo el kardex conserva los datos existentes (stock → saldo inicial, IVA → tarifa, número → secuencial) y tiene prueba automática |

## 🛠️ Stack

| Capa | Tecnología |
|---|---|
| Backend | .NET 10, ASP.NET Core, EF Core 10, SQLite |
| Frontend | Angular 22 (standalone, signals, control flow `@if`/`@for`) |
| Docs API | Swagger / OpenAPI |
| Control de versiones | Git + GitHub |

## 🚀 Ejecutar en local

```bash
# 1. API (http://localhost:5059, Swagger en /swagger)
dotnet run --project Facturacion.Api

# 2. Frontend (http://localhost:4200)
cd facturacion-web
npm install
npx ng serve

# 3. Tests (28 pruebas: facturación, puntos de emisión, tarifas, combos, kardex, cobranzas, XML SRI y migraciones)
dotnet test
```

La base de datos **se crea automáticamente con migraciones EF Core** (datos de
demostración incluidos) — no se requiere ningún setup adicional. Nuevas
migraciones: `dotnet ef migrations add <Nombre> --project Facturacion.Api`.

## 📡 Endpoints principales

| Método | Ruta | Descripción |
|---|---|---|
| GET/POST/PUT/DELETE | `/api/productos` | Gestión de productos |
| GET/POST | `/api/clientes` | Gestión de clientes |
| GET/POST | `/api/facturas` | Emisión y consulta de facturas |
| GET | `/api/facturas/{id}/pdf` | RIDE (PDF) de la factura |
| GET | `/api/facturas/{id}/xml` | XML esquema SRI v2.1.0 con clave de acceso de 49 dígitos (módulo 11) |
| POST | `/api/facturas/{id}/anular` | Anulación con reingreso al kardex (solo admin) |
| GET | `/api/inventario/stock` · `/api/inventario/kardex/{productoId}` | Stock por bodega (con filtro de reposición) y kardex |
| POST | `/api/inventario/movimientos` | Ingreso de mercadería o ajuste por conteo (ajuste solo admin) |
| GET · POST | `/api/cuentasporcobrar` · `/api/cuentasporcobrar/{id}/abonos` | Cartera a crédito y abonos |
| GET | `/api/catalogos/tarifas-iva` · `puntos-emision` · `bodegas` | Catálogos tributarios |
| POST | `/api/catalogos/tarifas-iva/{id}/reemplazar` | Cambio de tarifa de IVA decretado por el SRI (solo admin) |

## 🗺️ Roadmap

- [x] Autenticación JWT con roles (admin / vendedor) ✅
- [x] Factura en PDF (RIDE) con QuestPDF ✅
- [x] XML según esquema SRI v2.1.0 + clave de acceso módulo 11 ✅ *(ambiente pruebas; firma XAdES y autorización SRI pendientes)*
- [ ] Firma digital XAdES-BES y autorización con el SRI
- [x] Tests de la lógica de facturación (xUnit, 28 tests ✅)
- [x] Puntos de emisión, tarifas de IVA con vigencia, kardex por bodega, combos, formas de pago y cuentas por cobrar ✅
- [x] EF Core Migrations + MigrateAsync ✅
- [x] Dockerfile (multi-stage, validado) ✅
- [x] GitHub Actions (CI: build + tests) ✅
- [x] Deploy público (Render + GitHub Pages) ✅
- [ ] Notas de crédito electrónicas

## 📄 Licencia

MIT
