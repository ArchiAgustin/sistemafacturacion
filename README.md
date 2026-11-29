# Comercial360 — MVP .NET

Implementación demostrativa basada en el informe técnico de Comercial360. El frontend MVC y la API backend son soluciones independientes y se comunican exclusivamente por HTTP/JSON. El backend persiste ventas, líneas, movimientos de stock, comprobantes pendientes y eventos outbox en SQL Server.

## Estructura

- `Frontend\Comercial360.Frontend.sln`: aplicación web ASP.NET Core MVC.
- `Backend\Comercial360.Backend.sln`: API, dominio, casos de uso, puertos y adaptadores.
- `Database\Comercial360.Database.sql`: script independiente para ejecutar sobre una base SQL Server seleccionada.

## Preparar la base de datos

1. En SQL Server Management Studio, selecciona la base donde guardar Comercial360 (o crea una, por ejemplo `Comercial360`).
2. Abre y ejecuta `Database\Comercial360.Database.sql` en esa base. El script crea las tablas que no existan y agrega un cliente y dos productos de demostración, sin borrar tablas ni registros.
3. Actualiza `ConnectionStrings:Comercial360` en `Backend\src\Comercial360.Api\appsettings.json` para apuntar al servidor y base elegidos. Ajusta autenticación SQL o Windows según tu instalación. No guardes contraseñas reales en archivos versionados.

## Ejecutar por separado

Requiere .NET SDK 10.

Terminal 1 — backend:

```powershell
dotnet run --project Backend\src\Comercial360.Api\Comercial360.Api.csproj --launch-profile http
```

La API queda en `http://localhost:5279`; en Development, la documentación interactiva de Swagger está en `http://localhost:5279/swagger` y la comprobación simple en `/health`.

Terminal 2 — frontend:

```powershell
dotnet run --project Frontend\src\Comercial360.WebMvc\Comercial360.WebMvc.csproj --launch-profile http
```

Abre `http://localhost:5194`. El frontend usa `BackendApi:BaseUrl` en su `appsettings.json`; configura ese valor si cambias el puerto de la API.

## Organización por capas

- El frontend mantiene `Controllers`, `Views` y `ViewModels` como presentación; `Application` coordina las pantallas y define el contrato del cliente HTTP, implementado en `Infrastructure`.
- En el backend, `Api\Adapters\In\Http` contiene los adaptadores HTTP; `Application\Sales` contiene los casos de uso y `Application\Ports\Out` sus contratos de salida.
- `Adapters.Persistence` implementa los puertos con EF Core y SQL Server. `Adapters.ElectronicInvoicing` contiene el puerto/adaptador para el transporte externo que debe configurarse según el proveedor elegido.
- El MVP todavía no registra un trabajador del outbox ni un transporte tributario real. Por eso los comprobantes permanecen `Pending`; el adaptador sin transporte configurado falla explícitamente y no se debe interpretar como una conexión activa a SUNAT/PSE/OSE.

Para compilar independientemente:

```powershell
dotnet build Backend\Comercial360.Backend.sln
dotnet build Frontend\Comercial360.Frontend.sln
```

## Funcionalidad incluida y límites

- Consulta de clientes/productos activos y registro de ventas.
- Validación y descuento de stock, cálculo de importes desde los precios/tasas guardados en la base de datos y escritura transaccional.
- Clave `Idempotency-Key`: repetir la misma solicitud devuelve la venta existente; reutilizar la clave con datos diferentes responde conflicto.
- Consulta de venta y estado de comprobante. La venta crea un comprobante `Pending` y un evento outbox.
- La emisión real no está conectada: el MVP no genera XML tributario, no firma documentos, no ejecuta el outbox y no llama a SUNAT/PSE/OSE. Los datos de producto/tasa de ejemplo en el SQL no son asesoría ni configuración tributaria.
- No se ha integrado autenticación/autorización; úsalo únicamente en desarrollo y no lo expongas a una red o entorno productivo sin implementar identidad, permisos y controles operativos del informe.

El script SQL debe ejecutarse sobre la base destino antes de iniciar la aplicación. Si ya existe una versión previa de las tablas con otra estructura, revisa y migra el esquema en lugar de confiar en la creación condicional.

## RF02: logs de seguridad

Cada nueva venta o factura confirmada genera un registro de auditoría en la misma transacción. Incluye fecha UTC, venta, comprobante, evento, actor, IP y trazabilidad de la solicitud. Reintentar la misma operación no duplica el log. El reporte se abre desde **Logs de seguridad** en la navegación y permite consultar fechas inclusivas de Perú (UTC-5), con páginas de 50 registros.

Ejecuta `Database/002_RF02_SecurityLogs.sql` en la base existente antes de iniciar esta versión. Para una instalación nueva, ejecuta primero el script base `Database/Comercial360.Database.sql` y después el script RF02. Las ventas históricas no se modifican ni generan logs retroactivos.

Consulta [la guía RF02](docs/RF02.md) para los pasos de revisión, el endpoint, las pruebas y las evidencias.
