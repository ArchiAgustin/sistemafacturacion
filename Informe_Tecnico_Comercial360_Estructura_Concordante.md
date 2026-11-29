# Informe técnico de diseño y arquitectura de software
## Caso desarrollado: Comercial360 — ventas, inventario y facturación electrónica en Perú

**Versión:** 1.0  
**Responsable documental:** equipo de arquitectura (caso didáctico)  
**Fecha de referencia:** 21/10/2026  
**Estado:** propuesta de diseño ilustrativa, pendiente de validación funcional, tributaria y técnica  
**Tecnología prevista:** C#, ASP.NET Core MVC para el frontend, ASP.NET Core Web API para el backend, .NET 10, Entity Framework Core y SQL Server  
**Propósito:** mostrar cómo un informe técnico se convierte en una guía verificable para una arquitectura cliente-servidor: frontend MVC en capas y backend API con arquitectura hexagonal.

> **Nota de alcance:** Comercial360 es un caso ficticio para capacitación. Los contratos y fragmentos C# son una base didáctica, no una integración productiva con SUNAT. Los requisitos aplicables dependen del tipo de comprobante y del Sistema de Emisión Electrónica (SEE) elegido. Antes de producción deben revisarse las guías técnicas vigentes de SUNAT, los procedimientos de homologación que correspondan, las obligaciones del contribuyente y el asesoramiento tributario pertinente.

---

# 1. ¿Para qué sirven estos informes en el mundo laboral?

En empresas de software el documento puede llamarse *Software Architecture Document*, *Solution Design*, *High-Level Design (HLD)*, *Technical Design*, *Architecture Decision Record (ADR)* o *RFC técnico*. Su propósito es registrar el problema, el alcance, las decisiones significativas, las dependencias, los riesgos y la evidencia con la que se comprobará la solución.

| Situación laboral | Qué se documenta | Para qué sirve |
|---|---|---|
| Lanzamiento de un sistema de ventas | Flujo de venta, inventario, clientes, impuestos, comprobantes y permisos | Alinear negocio, desarrollo, QA y soporte antes de construir |
| Integración de facturación electrónica | Esquema SEE, contratos del proveedor, estados, reintentos, certificados y formatos | Evitar acoplamiento con un solo proveedor y errores operativos |
| Modernización de un ERP o POS | Arquitectura actual/objetivo, datos maestros y plan de migración | Reducir riesgos de interrupción y pérdida de información |
| Auditoría o cumplimiento | Accesos, trazabilidad, conservación de comprobantes y controles | Explicar cómo se implementan los controles y qué evidencias existen |
| Incidentes de emisión | Flujo de envío, identificadores, respuestas, reintentos y monitoreo | Distinguir un rechazo de negocio de una falla de conectividad o una respuesta pendiente |
| Cambio de proveedor PSE/OSE | Abstracciones, contratos, formatos almacenados y pruebas de contrato | Reducir el costo del cambio y evitar rehacer el módulo de ventas |

## 1.1 Ejemplo laboral concreto

Una empresa distribuidora vende productos desde una caja o desde un portal comercial. El equipo solicita agregar emisión de facturas y boletas electrónicas. Si se empieza a programar sin documentar las decisiones, pueden aparecer preguntas críticas demasiado tarde: ¿el precio se obtiene del servidor o del navegador?, ¿qué sucede con el stock si la emisión queda pendiente?, ¿cómo se evita duplicar una venta cuando el usuario reintenta?, ¿qué comprobantes requieren envío individual o resumen?, ¿quién genera y conserva el XML?, ¿qué se muestra si el proveedor no responde?, ¿qué roles pueden anular o consultar un comprobante?

El informe convierte estas preguntas en elementos verificables:

- **Requisito:** el sistema no debe duplicar una venta o un envío cuando se repite la misma solicitud técnica.
- **Decisión:** utilizar una clave de idempotencia para la operación de venta y un patrón de salida transaccional (*outbox*) para coordinar el envío posterior del comprobante.
- **Integración:** definir un contrato `IElectronicInvoicingGateway` y ocultar detrás de un adaptador los detalles del SEE seleccionado o del proveedor autorizado contratado.
- **Prueba:** repetir una solicitud con la misma clave y verificar que se recupera la misma operación; simular desconexión y reintento del proveedor.
- **Evidencia:** prueba automatizada, registro de correlación, estado guardado del comprobante y respuesta recibida.

El informe no sustituye al código, las pruebas ni la revisión normativa. Hace explícitas las decisiones que deben entender cliente, desarrollo, QA, operaciones y soporte.

## 1.2 Diferencia entre documentos frecuentes

| Artefacto | Pregunta principal | Cuándo se usa |
|---|---|---|
| Informe de diseño/arquitectura | ¿Qué construiremos y por qué? | Decisiones de estructura, calidad, riesgos e integraciones |
| HLD | ¿Cuáles son los bloques principales y cómo colaboran? | Alineamiento temprano y aprobación de solución |
| LLD | ¿Cómo se implementa una parte concreta? | Contratos, clases, validaciones, datos y algoritmos |
| ADR | ¿Por qué elegimos una alternativa específica? | Registrar una decisión arquitectónica relevante |
| Contrato de API | ¿Qué operación, datos, respuesta y errores expone la API? | Integración entre frontend, backend y proveedores |
| Código fuente | ¿Qué comportamiento quedó implementado? | Construcción y mantenimiento |
| Pruebas/evidencias | ¿Qué se comprobó y con qué resultado? | Verificación de requisitos y regresión |

No es obligatorio incluir todos los diagramas ni usar siempre el mismo índice. El criterio es documentar aquello que resuelve dudas arquitectónicas reales.

---

# 2. Informe técnico desarrollado

> **Nota de correspondencia con el PPT: la diapositiva «Estructura sugerida para un informe breve» resume diez apartados. Este Word los desarrolla en las secciones 2.1–2.17 y amplía datos, API, estados y seguridad; las secciones 3–4 conectan las decisiones con el código C#/.NET y las pruebas. La diapositiva «Ejemplo resuelto» del PPT muestra solo un extracto del resumen ejecutivo.**


## 2.1 Datos generales

| Campo | Descripción |
|---|---|
| Nombre de la solución | Comercial360 |
| Tipo | Sistema web comercial de ventas, inventario y facturación electrónica |
| Contexto | Empresa distribuidora peruana con ventas de mostrador y ventas registradas por usuarios comerciales |
| Versión del documento | 1.0 |
| Estado | Propuesta de arquitectura para un MVP didáctico |
| Alcance | Registrar venta, actualizar stock, gestionar el ciclo técnico del comprobante y consultar su estado |
| Arquitectura | Cliente-servidor: aplicación web MVC en capas que consume una API backend hexagonal |
| Plataforma prevista | ASP.NET Core MVC + ASP.NET Core Web API, .NET 10, EF Core y SQL Server |
| Integración tributaria | Adaptador configurable según el SEE habilitado: integración propia del contribuyente o proveedor de servicios/operador aplicable |

### 2.1.1 Marco de referencia y criterios aplicados

Este caso adopta selectivamente buenas prácticas de documentación; **no declara conformidad formal ni certificación** con las referencias que se mencionan. La intención es que el informe pueda revisarse con criterios reconocibles y que cada decisión contribuya a comprender, construir o verificar el sistema.

| Referencia | Característica aplicada en el caso | Dónde se refleja |
|---|---|---|
| ISO/IEC/IEEE 42010:2022 | Describir la arquitectura desde los interesados, sus preocupaciones y las vistas que responden a esas preocupaciones. | Interesados y preocupaciones (2.6); vistas de contexto, componentes y flujo (2.10); decisiones arquitectónicas (2.11). |
| ISO/IEC/IEEE 29148:2018 | Requisitos identificables, claros y verificables, con trazabilidad a criterios de aceptación. | Requisitos funcionales y de calidad con IDs, prioridad, medida y evidencia (2.7–2.8); matriz de trazabilidad (2.17). |
| ISO/IEC 25010:2023 | Usar un modelo de calidad como referencia para seleccionar qué propiedades evaluar. | Escenarios medibles de rendimiento, integridad, resiliencia, seguridad, mantenibilidad y observabilidad (2.8). |
| arc42 (guía práctica) | Organizar propósito, restricciones, contexto, estrategia, vistas, decisiones, calidad y riesgos con profundidad ajustada. | Estructura general del informe y sus secciones, adaptadas a un MVP didáctico. |
| C4 model (guía de diagramación) | Seleccionar niveles de zoom para explicar contexto, aplicaciones/almacenes y componentes; usar secuencia/dinámica cuando aporta. | Diagramas de contexto cliente-servidor, componentes MVC/API hexagonal y flujo de venta/emisión (2.10). |

**Cómo leer esta alineación:** se toman características útiles de estas referencias, no todos sus requisitos. No se afirma cumplimiento total, auditoría ni certificación. La selección de vistas responde a las preguntas de los interesados; las cifras de calidad son metas ilustrativas y deben validarse con responsables funcionales, QA y operación.

## 2.2 Resumen ejecutivo

Comercial360 permitirá registrar ventas de productos, validar precios y disponibilidad de inventario, calcular importes mediante una política tributaria configurada y gestionar la emisión de comprobantes electrónicos. El sistema conservará el estado de la venta y del comprobante, la referencia de envío y los artefactos técnicos que correspondan (por ejemplo, XML generado y respuesta/constancia del esquema seleccionado). También podrá generar una representación legible para el cliente, como un PDF, sin tratar ese archivo como sustituto del comprobante electrónico requerido.

Se propone una arquitectura **cliente-servidor con dos aplicaciones .NET**. El frontend `Comercial360.WebMvc` es una aplicación ASP.NET Core MVC tradicional organizada en capas: presentación (Controllers, Views y ViewModels), servicios de aplicación de interfaz e infraestructura de consumo HTTP. No accede directamente a SQL Server ni a SUNAT; consume el backend mediante un cliente HTTP tipado. El backend `Comercial360.Api` es una ASP.NET Core Web API cuyo núcleo sigue arquitectura hexagonal: adaptadores de entrada HTTP y de procesamiento en segundo plano, casos de uso de Application, reglas de Domain y puertos de salida implementados por adaptadores de persistencia y de emisión electrónica. SQL Server y el SEE/PSE/OSE solo son accesibles a través de esos adaptadores. El flujo se diseñará para distinguir estados como pendiente, aceptado, aceptado con observaciones cuando aplique, rechazado y error técnico.

La venta y el trabajo pendiente de emisión deben registrarse de manera consistente. Para reducir duplicados y tolerar fallos externos, el diseño propone una clave de idempotencia y un *outbox* transaccional procesado por un trabajador de fondo. Esta elección no elimina la necesidad de comprender los estados y procedimientos tributarios aplicables: los detalles exactos del envío, formato, firma, plazos, notas y conservación deben validarse contra la modalidad de emisión efectivamente elegida.

## 2.3 Problema y oportunidad

Cuando ventas, existencias y emisión electrónica se manejan en aplicaciones separadas o procesos manuales, pueden ocurrir inconsistencias: una venta se registra pero el stock no se descuenta, se emite más de un comprobante por reintento, se desconoce si el documento fue aceptado, se pierden respuestas del proveedor o se expone información sensible en los logs.

Comercial360 centraliza el flujo comercial y proporciona trazabilidad entre venta, detalle, cliente, movimiento de stock y comprobante electrónico. La arquitectura trata al proveedor externo como una dependencia no confiable desde el punto de vista de disponibilidad: puede responder tarde, rechazar un documento, estar fuera de línea o requerir cambios técnicos.

## 2.4 Objetivos

### Objetivo general

Diseñar una solución mantenible y verificable para registrar ventas con control de inventario y orquestar el ciclo de emisión de comprobantes electrónicos, evitando que la lógica comercial dependa directamente de un proveedor externo.

### Objetivos específicos

1. Registrar una venta con detalle, cantidades, precios y totales calculados en el servidor.
2. Comprobar y actualizar existencias con una operación consistente.
3. Crear una operación de emisión asociada a la venta y guardar su estado.
4. Encapsular el envío mediante un adaptador reemplazable.
5. Registrar identificadores de correlación, errores técnicos y respuestas del proveedor sin revelar secretos.
6. Definir pruebas que conecten los requisitos del informe con el comportamiento implementado.

## 2.5 Alcance y exclusiones

**Incluido en el MVP propuesto:**

- Consultar productos activos y existencias disponibles.
- Registrar una venta con uno o varios productos.
- Obtener precios y reglas de cálculo desde el servidor; no confiar en importes enviados por el navegador.
- Validar stock y persistir la venta y los movimientos relacionados mediante una transacción.
- Crear una solicitud de emisión del comprobante electrónico con estado inicial `Pending`.
- Procesar la emisión mediante un adaptador y registrar la respuesta aceptada/rechazada/error técnico.
- Consultar venta, comprobante y estado de emisión.
- Registrar eventos técnicos de correlación para diagnóstico.

**Fuera del alcance del MVP didáctico:**

- Implementación completa de todos los tipos de CPE, notas de crédito/débito, guías, resúmenes, bajas, contingencias y reglas tributarias especiales.
- Homologación, puesta en producción o certificación real de una integración con SUNAT, PSE u OSE.
- Determinación automática de obligaciones tributarias del contribuyente.
- Contabilidad completa, cuentas por cobrar, compras, logística, multiempresa y multi-moneda avanzada.
- Administración completa de roles, integración corporativa de identidad y alta disponibilidad empresarial; se documentan como controles necesarios antes de producción.

> El sistema debe ser revisado por responsables funcionales y tributarios antes de convertir este MVP en una solución de facturación real. Los requisitos difieren según modalidad, tipo de comprobante, contribuyente y normativa vigente.

## 2.6 Stakeholders y preocupaciones

| Interesado | Necesidad | Preocupación arquitectónica |
|---|---|---|
| Cajero / vendedor | Registrar ventas sin duplicarlas | Flujo sencillo, respuesta clara y operación idempotente |
| Supervisor comercial | Revisar ventas y anulaciones autorizadas | Roles, auditoría y trazabilidad |
| Almacén | Existencias actualizadas | Consistencia entre venta, stock y reversas autorizadas |
| Contabilidad | Consultar comprobantes y su estado | Exactitud de datos, documentos conservados y estados inequívocos |
| Cliente | Recibir su comprobante | Entrega por canal permitido y acceso controlado a sus documentos |
| Equipo de desarrollo | Evolucionar reglas y proveedores | Límites claros, pruebas y bajo acoplamiento |
| Operaciones / soporte | Resolver rechazos y caídas | Correlación, métricas, alertas y reintentos controlados |
| Proveedor de facturación / SUNAT según modalidad | Recibir documentos estructurados | Contrato técnico, seguridad, formatos y respuesta del esquema aplicado |

## 2.7 Requisitos funcionales

| ID | Requisito | Prioridad | Criterio de aceptación de ejemplo |
|---|---|---|---|
| RF-01 | Registrar una venta con productos y cantidades | Alta | Una solicitud válida crea la venta y sus líneas, con identificador único |
| RF-02 | Validar productos activos, precio y stock | Alta | Un producto inactivo o una cantidad superior al stock disponible no genera una venta confirmada |
| RF-03 | Mantener consistencia entre venta e inventario | Crítica | Si falla el registro transaccional, no queda una venta parcial ni un descuento de stock huérfano |
| RF-04 | Solicitar emisión de un comprobante electrónico | Alta | La venta persistida genera una solicitud de emisión identificable y en estado inicial |
| RF-05 | Procesar respuesta del proveedor/esquema de emisión | Alta | Se almacena un estado normalizado y el resultado técnico sin perder la referencia del documento |
| RF-06 | Consultar estado de venta y comprobante | Alta | El usuario autorizado puede conocer si está pendiente, aceptado, rechazado o requiere revisión |
| RF-07 | Prevenir duplicados por repetición técnica | Crítica | Repetir la misma operación con la misma clave de idempotencia no crea otra venta ni otro trabajo de emisión |
| RF-08 | Registrar auditoría de eventos relevantes | Media | Se correlacionan venta, comprobante, intentos y errores sin almacenar claves ni contraseñas |

## 2.8 Requisitos de calidad: escenarios verificables

Los siguientes valores son **metas didácticas**. En un proyecto real deben acordarse con negocio y probarse en un entorno representativo.

| ID | Atributo | Escenario verificable | Evidencia prevista |
|---|---|---|---|
| RNF-01 | Rendimiento | Con 100 ventas concurrentes, el percentil 95 de registro de venta (sin esperar la respuesta externa de emisión) es menor o igual a 2 segundos bajo la carga de prueba acordada | Prueba de carga y métricas del endpoint |
| RNF-02 | Integridad | Si dos solicitudes repiten la misma clave de idempotencia, el sistema devuelve la misma operación y no duplica venta, stock ni emisión | Prueba API concurrente y verificación de base de datos |
| RNF-03 | Resiliencia | Si el proveedor externo no responde, la venta ya registrada conserva estado trazable y el envío puede reintentarse sin duplicar la operación comercial | Prueba de desconexión, outbox y política de reintento |
| RNF-04 | Seguridad | Solo usuarios autenticados con permisos comerciales pueden registrar ventas; configuración, certificados y credenciales no aparecen en logs ni respuestas | Pruebas de autorización y revisión de secretos/logs |
| RNF-05 | Mantenibilidad | El servicio de ventas puede probarse con dobles de repositorio y el adaptador de emisión puede sustituirse sin cambiar el dominio | Pruebas unitarias, grafo de dependencias y prueba de contrato |
| RNF-06 | Observabilidad | Para una emisión rechazada o fallida, el soporte puede localizar venta, intento y respuesta a partir de un identificador de correlación | Consulta de logs/métricas y simulación de error |

## 2.9 Supuestos y restricciones

- La empresa ya cuenta con catálogo de productos y reglas de precio acordadas.
- El precio y los valores tributarios se calculan en el backend usando reglas versionadas/configurables; nunca se aceptan ciegamente desde el frontend.
- La selección del SEE y de un posible proveedor PSE/OSE queda pendiente de validación contractual, técnica y tributaria.
- La estructura, firma, envío, plazos, resúmenes y tratamiento de respuestas deben corresponder al esquema de emisión aplicable y a su documentación actual.
- Los certificados, tokens, claves y contraseñas se almacenan en un gestor de secretos o configuración segura, no en repositorio ni en código fuente.
- El MVP usa una sola empresa y una sola moneda para reducir el alcance; una expansión debe reflejarse en el modelo y en las pruebas.
- El flujo de envío puede ser asíncrono para hacer la venta robusta ante latencia o caída del sistema externo.

## 2.10 Arquitectura propuesta

### Estilo arquitectónico

La solución adopta el estilo **cliente-servidor** y se divide en dos aplicaciones .NET con responsabilidades distintas:

- **Frontend — `Comercial360.WebMvc` (ASP.NET Core MVC en capas):** entrega páginas HTML mediante Razor. Su capa de presentación contiene Controllers, Views y ViewModels; una capa de aplicación de interfaz coordina pantallas y navegación; y una capa de infraestructura utiliza un cliente HTTP tipado para consumir el backend. La aplicación MVC no contiene la regla comercial definitiva ni accede directamente a la base de datos o al sistema de emisión.
- **Backend — `Comercial360.Api` (ASP.NET Core Web API hexagonal):** expone contratos HTTP y ejecuta los casos de uso. Los adaptadores de entrada traducen HTTP o eventos de trabajo en solicitudes a Application. Los casos de uso dependen de entidades de dominio y de puertos de salida; los adaptadores de persistencia y de emisión implementan esos puertos.
- **Persistencia e integración externa:** SQL Server se alcanza mediante adaptadores de repositorio/EF Core; el esquema de emisión elegido se alcanza mediante `IElectronicInvoicingGateway` y un adaptador específico. La interfaz MVC no debe llamar directamente a SUNAT, PSE u OSE.

La dirección de dependencias del backend apunta hacia el núcleo: los controladores y los adaptadores externos dependen de contratos y casos de uso, mientras que `Domain` no conoce ASP.NET Core, EF Core, SQL Server ni SDK externos. La arquitectura hexagonal describe los límites internos del backend; no reemplaza el estilo cliente-servidor entre el navegador, la aplicación MVC y la API.

La emisión se procesa mediante un adaptador intercambiable. Según la modalidad habilitada, la integración real puede comunicarse con el sistema del contribuyente o con un PSE/OSE que participe en el flujo. No debe asumirse que todas las empresas invocan una única “API SUNAT” idéntica: la arquitectura del adaptador depende del SEE configurado y de los procedimientos que correspondan.

Las vistas se seleccionan por las preguntas que deben resolver: contexto para fronteras e interesados, componentes para responsabilidades y dependencias, y flujo/secuencia para entender el orden de una operación. No se dibujan diagramas solo para completar una lista; se eligen los que reducen ambigüedades.

### Vista de contexto cliente-servidor

```mermaid
flowchart LR
  User[Usuario comercial] --> Browser[Navegador]
  Browser -->|HTTPS / HTML| MVC[Comercial360.WebMvc\nASP.NET Core MVC en capas]
  MVC -->|HTTPS / JSON| API[Comercial360.Api\nASP.NET Core Web API hexagonal]
  API --> DB[(SQL Server)]
  API --> Gateway[Adaptador de emisión]
  Gateway --> SEE[SEE seleccionado\nSistema del contribuyente o PSE/OSE]
```

El navegador interactúa con MVC. MVC coordina la experiencia de usuario y consume la API. El backend es dueño de las reglas comerciales, la persistencia y el estado de emisión. El navegador y MVC nunca deben conectarse directamente a SQL Server.

### Vista de componentes: MVC en capas + API hexagonal

```mermaid
flowchart LR
  subgraph WEB[Frontend: Comercial360.WebMvc — ASP.NET Core MVC por capas]
    direction TB
    WebPresentation[Presentación\nControllers / Views / ViewModels]
    WebApplication[Servicios de aplicación de UI]
    WebInfrastructure[Infraestructura\nHttpClient tipado / token]
    WebPresentation --> WebApplication --> WebInfrastructure
  end
  subgraph BACK[Backend: Comercial360.Api — arquitectura hexagonal]
    direction LR
    Inbound[Adaptadores de entrada\nHTTP Controllers / Background Worker]
    App[Application\nCasos de uso]
    Domain[Domain\nSale / Stock / ElectronicDocument]
    Ports[Puertos de salida\nIRepository / IStock / IElectronicInvoicingGateway / IOutbox]
    Inbound --> App
    App --> Domain
    App --> Ports
  end
  WebInfrastructure -->|HTTPS REST / JSON| Inbound
  Persistence[Adaptador de persistencia\nEF Core / repositorios]
  DB[(SQL Server)]
  InvoiceAdapter[Adaptador de emisión\nSEE / PSE / OSE]
  SEE[Servicio externo de emisión]
  Persistence -. implementa .-> Ports
  InvoiceAdapter -. implementa .-> Ports
  Persistence --> DB
  InvoiceAdapter --> SEE
```

**Cómo leer la vista:** el frontend mantiene la presentación y la experiencia de usuario; solo llama a la API a través de un cliente HTTP. En el backend, Application define y utiliza puertos; los adaptadores de persistencia y emisión implementan esos contratos. El dominio no depende de dichos adaptadores. El `Background Worker` actúa como adaptador de entrada secundario para procesar tareas pendientes y llamar a los mismos casos de uso.

### Flujo de registro y emisión

```mermaid
sequenceDiagram
  actor V as Vendedor
  participant B as Navegador
  participant MVC as Comercial360.WebMvc
  participant Client as Cliente HTTP tipado
  participant API as API: adaptador HTTP
  participant APP as RegisterSaleHandler
  participant DB as SQL Server
  participant Worker as Adaptador background / Outbox Worker
  participant SEE as SEE / proveedor elegido
  V->>B: Completa formulario de venta
  B->>MVC: POST /Sales/Create (formulario + antiforgery)
  MVC->>Client: RegistrarAsync + Idempotency-Key
  Client->>API: POST /api/sales (HTTPS/JSON)
  API->>APP: Comando de registro
  APP->>APP: Validar cliente, precio, impuestos y stock
  APP->>DB: Venta + stock + documento pendiente + outbox (transacción)
  DB-->>APP: Operación persistida
  APP-->>API: SaleId + estado Pending
  API-->>Client: 202 Accepted + estado
  Client-->>MVC: Resultado de la API
  MVC-->>B: Redirección a la vista de detalle/estado
  Worker->>DB: Reclamar evento outbox pendiente
  Worker->>SEE: Enviar mediante adaptador configurado
  SEE-->>Worker: Aceptación / rechazo / respuesta incierta
  Worker->>DB: Guardar estado, artefactos y correlación
  B->>MVC: Consultar estado
  MVC->>Client: GetStatusAsync
  Client->>API: GET /api/electronic-documents/{id}
  API-->>MVC: Estado autorizado del comprobante
  MVC-->>B: Vista de estado
```

El diagrama es una secuencia lógica. El contrato del proveedor puede requerir pasos, estados o mecanismos diferentes; el adaptador específico implementa y prueba esas particularidades. La persistencia de venta, movimiento de stock y mensaje outbox debe ser coherente. La emisión externa puede ocurrir después y su estado debe consultarse.

## 2.11 Decisiones de arquitectura (ADR)

### ADR-01: cliente-servidor con frontend MVC y backend API

| Campo | Decisión documentada |
|---|---|
| Contexto | Se requiere una interfaz web tradicional para personal comercial y un backend que centralice reglas, persistencia e integración tributaria |
| Decisión | Separar `Comercial360.WebMvc` (ASP.NET Core MVC en capas) de `Comercial360.Api` (ASP.NET Core Web API) y comunicarlos por HTTPS/JSON |
| Alternativas | MVC con acceso directo a la base de datos; SPA independiente; una sola aplicación con UI y reglas mezcladas |
| Justificación | El frontend puede evolucionar sin duplicar reglas; la API mantiene un único punto de validación para otros clientes y la interfaz web |
| Consecuencias positivas | Límites visibles, contratos HTTP comprobables, opción de agregar otros consumidores y menor exposición de la base de datos |
| Consecuencias negativas | Hay un salto de red adicional; deben gestionarse autenticación, latencia, errores, versionado y disponibilidad entre aplicaciones |
| Revisión | Revisar si las necesidades de experiencia de usuario, canales, latencia o operación cambian sustancialmente |

### ADR-02: arquitectura hexagonal en el backend

| Campo | Decisión documentada |
|---|---|
| Contexto | Los casos de uso de ventas no deben depender de SQL Server ni del protocolo concreto de facturación electrónica |
| Decisión | La API utiliza adaptadores de entrada HTTP/background, casos de uso en Application, reglas en Domain y puertos de salida implementados por adaptadores externos |
| Alternativas | Controladores con lógica y SQL inline; capa de servicios fuertemente ligada a EF Core; invocar al proveedor desde el dominio |
| Justificación | Los casos de uso pueden probarse sin red ni base de datos real; los adaptadores se prueban por contrato y pueden sustituirse |
| Consecuencias | La estructura agrega interfaces y disciplina de dependencias, pero mejora la prueba aislada y la sustitución de detalles externos |
| Regla de dependencia | Domain no referencia proyectos externos; Application depende de Domain y declara los puertos; adaptadores dependen de los contratos hacia dentro |

### ADR-03: emisión electrónica detrás de un puerto y un adaptador

| Campo | Decisión documentada |
|---|---|
| Contexto | Las condiciones y protocolos dependen de la modalidad SEE y del proveedor, si se utiliza uno |
| Decisión | Definir `IElectronicInvoicingGateway` en Application; implementar un adaptador específico en el borde del backend |
| Alternativas | Llamar al proveedor desde el controlador; dispersar lógica de protocolo por todo el dominio; acoplar ventas a un SDK concreto |
| Justificación | Centraliza autenticación técnica, serialización, transporte, mapeo de respuestas y observabilidad |
| Consecuencias | Cambiar proveedor no debería modificar reglas comerciales, aunque exige configuración y pruebas de contrato nuevas |
| Advertencia | Este contrato abstracto no equivale a una integración homologada ni implementa por sí solo los requisitos de SUNAT |

### ADR-04: persistir venta y evento antes de enviar

| Campo | Decisión documentada |
|---|---|
| Contexto | El proveedor puede estar fuera de línea o responder con demora después de que la venta se valida |
| Decisión | Guardar venta, movimiento de stock, documento pendiente y evento outbox en una transacción; enviar fuera de la solicitud web |
| Alternativas | Llamada externa bloqueante dentro de la transacción; guardar la venta y enviar sin una cola persistida |
| Justificación | Reduce el acoplamiento a la disponibilidad externa y deja evidencia recuperable de trabajo pendiente |
| Consecuencias | Se requieren trabajador, política de reintentos, idempotencia y conciliación ante resultados inciertos |

## 2.12 Modelo de datos inicial

| Entidad | Datos representativos | Responsabilidad |
|---|---|---|
| Customer | Id, tipo/número de documento, nombre/razón social, dirección según necesidad | Mantener datos del adquirente con validaciones por tipo de documento |
| Product | Id, código, descripción, precio vigente, indicador activo, stock | Catálogo y disponibilidad comercial |
| Sale | Id, fecha, usuario, cliente, moneda, subtotal, impuestos, total, estado | Cabecera de operación comercial |
| SaleLine | SaleId, ProductId, descripción/precio/impuesto aplicados, cantidad, total de línea | Conservar una fotografía de los datos utilizados en la venta |
| StockMovement | Id, ProductId, SaleId, tipo, cantidad, fecha | Registrar el cambio de inventario y permitir auditoría |
| ElectronicDocument | Id, SaleId, tipo, serie/número asignados según regla, estado, fecha, referencia externa | Gestionar el ciclo de emisión y su trazabilidad |
| ElectronicArtifact | Id, ElectronicDocumentId, tipo de artefacto, ubicación/bytes, hash, fecha | Conservar XML generado y respuesta/constancia cuando corresponda, con acceso protegido |
| OutboxMessage | Id, evento, payload mínimo, intentos, próxima ejecución, estado | Garantizar que la solicitud de emisión se publique tras persistir la venta |

Los tipos tributarios, series, correlativos, firma, formato electrónico, moneda y plazos no deben resolverse con valores improvisados. Deben implementarse según la modalidad seleccionada y revisarse con el responsable funcional/tributario. Los datos de una venta emitida no se deben modificar silenciosamente; la corrección debe seguir el procedimiento que corresponda al comprobante emitido y a las reglas vigentes.

## 2.13 Contrato de API propuesto

### `POST /api/sales`

**Objetivo:** registrar una venta y crear el trabajo de emisión. La solicitud debe llevar una clave de idempotencia (`Idempotency-Key`) administrada por el servidor para evitar duplicados debidos a reintentos técnicos.

Ejemplo ilustrativo de solicitud:

```json
{
  "customerId": "3b808915-6254-4e6a-9aa0-39ad29c7a101",
  "documentType": "Invoice",
  "items": [
    { "productId": "d5a0a634-3fa0-4dd3-8df1-47aa08e0ea21", "quantity": 2 },
    { "productId": "40c54c54-4915-4b57-b5dd-3e37856e5c25", "quantity": 1 }
  ]
}
```

El cliente no envía precios finales, impuesto calculado ni estado tributario como fuente de verdad. El servidor consulta catálogo y reglas autorizadas, vuelve a calcular y valida los importes.

Respuesta ilustrativa de operación aceptada para procesamiento asíncrono:

```json
{
  "saleId": "c1a7d6f8-2c4b-4f8c-8c70-c43d9c87bc1e",
  "saleStatus": "Registered",
  "electronicDocumentStatus": "Pending",
  "statusUrl": "/api/electronic-documents/ed-123"
}
```

Los identificadores son ficticios. El código real puede responder `201 Created` o `202 Accepted` según el contrato definitivo; debe documentar claramente si la venta ya fue persistida y si el comprobante aún está pendiente de respuesta externa.

| Código | Uso posible |
|---|---|
| 201 / 202 | Venta registrada o procesamiento aceptado, según el contrato de API elegido |
| 400 | Solicitud con datos inválidos |
| 401 / 403 | Usuario no autenticado o sin permisos |
| 404 | Cliente o producto no encontrado, cuando corresponda |
| 409 | Conflicto de stock, idempotencia con contenido distinto u operación no compatible con el estado actual |
| 422 | Regla funcional que impide procesar la operación, si la API adopta esta convención |
| 500 | Error inesperado de la aplicación, con detalle técnico oculto al consumidor |

### `GET /api/electronic-documents/{id}`

Devuelve el estado de emisión autorizado para el usuario, las fechas de intentos, una referencia al resultado y mensajes normalizados que se pueden mostrar al operador. No debe exponer credenciales, certificados, encabezados de autenticación ni respuestas que contengan datos que el usuario no está autorizado a consultar.

## 2.14 Estados del proceso electrónico

El modelo interno puede normalizar respuestas del adaptador a estados de negocio como:

- `Pending`: guardado localmente, pendiente de envío o de respuesta.
- `Submitted`: el adaptador confirma que el envío fue realizado, pero aún no hay resultado final conocido.
- `Accepted`: el esquema de emisión informa aceptación.
- `AcceptedWithObservations`: cuando la modalidad utilizada devuelve un estado equivalente con observaciones.
- `Rejected`: el documento no pasó las validaciones aplicables; se debe registrar el motivo y seguir un proceso autorizado de corrección.
- `TechnicalError`: fallo de conectividad, transporte o procesamiento que requiere reintento o revisión.
- `NeedsReconciliation`: hubo timeout sin resultado concluyente; antes de reenviar, consultar el estado o aplicar la política de conciliación para evitar duplicados.

Los nombres son estados internos propuestos, no una reproducción literal de todos los estados que podría devolver cada sistema externo. El adaptador traduce las respuestas oficiales al contrato interno y conserva el artefacto original protegido cuando corresponda.

## 2.15 Seguridad y operación

- Aplicar autenticación y autorización por roles/permisos para registrar ventas, revisar comprobantes, corregir datos y ejecutar operaciones administrativas.
- Validar todos los datos en el servidor. El frontend no es fuente confiable de precio, impuestos, stock ni estado de emisión.
- Administrar tokens, credenciales y certificados en un gestor de secretos; renovar certificados antes del vencimiento y monitorear su vigencia.
- Cifrar las comunicaciones, restringir acceso a XML/constancias/representaciones y establecer retención conforme a la obligación aplicable.
- Registrar usuario, fecha, correlación, identificador de venta, documento, intento y resultado; nunca registrar secretos o material criptográfico.
- Definir métricas: ventas registradas, documentos pendientes, rechazos, fallos técnicos, antigüedad de la cola y reintentos agotados.
- Usar una política de reintento limitada con espera incremental; no repetir ciegamente un envío cuyo resultado sea incierto.
- Implementar reconciliación para operaciones cuyo timeout no permita saber si el comprobante fue recibido.
- Proteger endpoints administrativos y descarga de documentos; verificar autorización en cada consulta.

## 2.16 Riesgos y mitigaciones

| Riesgo | Impacto | Mitigación propuesta | Cómo verificarlo |
|---|---|---|---|
| El sistema externo no responde | El comprobante queda pendiente y el operador desconoce su situación | Outbox, estado visible, reintentos limitados y conciliación antes de reenviar | Simular timeout y verificar trazabilidad sin duplicado |
| Respuesta de rechazo | El documento no se considera aceptado conforme al esquema aplicable | Guardar respuesta, mostrar motivo útil y derivar a una corrección autorizada | Pruebas de mapeo de estados y documentos rechazados |
| Reintento duplica venta o emisión | Diferencia de caja, stock o comprobantes | Clave idempotente, identificador de operación y diseño de reintentos seguro | Enviar la misma solicitud varias veces, incluso en paralelo |
| Precio/IGV calculado en frontend | Importes manipulables y documentos inconsistentes | Calcular en backend con reglas tributarias configuradas y revisadas | Alterar importes cliente y comprobar que son ignorados |
| Certificado/credencial expira | La emisión se interrumpe | Secret management, alertas de vencimiento, pruebas de renovación y procedimiento operativo | Prueba de configuración inválida y alerta previa |
| Venta y stock quedan inconsistentes | Sobreventa o pérdida de stock | Transacción y control de concurrencia en la persistencia | Prueba simultánea de venta para las últimas unidades |
| Cambia el proveedor o modalidad | Cambios propagados por todo el código | Puerto/adaptador, configuración aislada y pruebas de contrato | Sustituir implementación de prueba sin cambiar dominio |
| Se registran datos sensibles en logs | Exposición de información personal/credenciales | Redacción de logs, políticas de acceso y revisión automatizada | Escanear logs y salidas de error |

## 2.17 Matriz de trazabilidad

| Requisito / decisión | Implementación esperada | Prueba/evidencia |
|---|---|---|
| RF-01: registrar venta | `RegisterSaleHandler` + `Sale` + repositorio | Solicitud válida crea venta y líneas con total calculado en servidor |
| RF-02: validar stock | `IStockService` y transacción de inventario | Stock insuficiente no deja operación parcial |
| RF-03: consistencia de venta e inventario | `ISaleUnitOfWork` / transacción y movimientos | Prueba de rollback y concurrencia para las últimas unidades |
| RF-04: crear solicitud de emisión | `ElectronicDocument` + evento outbox | Al registrar venta, existe estado pendiente y un solo evento |
| ADR-02: integrar mediante gateway | `IElectronicInvoicingGateway` y adaptador de infraestructura | Prueba de contrato y sustitución por fake en unit tests |
| RF-05: conservar respuesta | `ElectronicArtifact` y actualización de estado | Respuesta aceptada/rechazada se correlaciona con la venta correcta |
| RF-07: idempotencia | Middleware/servicio de idempotencia y restricción de persistencia | Dos solicitudes concurrentes iguales generan una operación |
| RNF-04: seguridad | `[Authorize]`, policies, secret manager y logs saneados | Pruebas de rol, escaneo de repositorio y revisión de configuración |
| RNF-06: observabilidad | `CorrelationId`, logs estructurados, métricas y alertas | Se puede rastrear una emisión rechazada de punta a punta |

---

# 3. De la documentación al programa: implementación por capas en C#/.NET

Los siguientes fragmentos muestran la relación entre las decisiones y la estructura del código. Son un esqueleto didáctico: no incluyen todos los mapeos tributarios, la generación completa de XML, firma, homologación ni comunicación real con SUNAT/PSE/OSE.

## 3.1 Estructura de solución sugerida

```text
Comercial360/
├── Comercial360.sln
├── src/
│   ├── Comercial360.WebMvc/                   # Frontend ASP.NET Core MVC en capas
│   │   ├── Controllers/SalesController.cs     # Presentación
│   │   ├── ViewModels/RegisterSaleViewModel.cs
│   │   ├── Views/Sales/Create.cshtml
│   │   ├── Views/Sales/Details.cshtml
│   │   ├── Application/SalesPageService.cs    # Orquestación de pantallas
│   │   ├── Application/ISalesApiClient.cs     # Puerto de salida HTTP
│   │   ├── Application/ApiModels.cs           # Contratos consumidos de la API
│   │   ├── Infrastructure/ApiClients/SalesApiClient.cs
│   │   └── Program.cs
│   ├── Comercial360.Api/                      # Backend ASP.NET Core Web API
│   │   ├── Adapters/In/Http/SalesController.cs
│   │   ├── Adapters/In/Http/ElectronicDocumentsController.cs
│   │   ├── Adapters/In/Background/OutboxWorker.cs
│   │   └── Program.cs
│   ├── Comercial360.Application/              # Casos de uso + puertos de salida
│   │   ├── Sales/RegisterSaleHandler.cs
│   │   ├── ElectronicDocuments/ProcessElectronicDocumentHandler.cs
│   │   └── Ports/Out/IElectronicInvoicingGateway.cs
│   ├── Comercial360.Domain/                   # Núcleo del negocio
│   │   ├── Entities/Sale.cs
│   │   ├── Entities/SaleLine.cs
│   │   └── Entities/ElectronicDocument.cs
│   ├── Comercial360.Adapters.Persistence/     # Adaptador SQL Server / EF Core
│   │   ├── AppDbContext.cs
│   │   ├── EfSaleRepository.cs
│   │   └── OutboxRepository.cs
│   └── Comercial360.Adapters.ElectronicInvoicing/
│       └── ConfiguredElectronicInvoicingGateway.cs
└── tests/
    ├── Comercial360.Domain.Tests/
    ├── Comercial360.Application.Tests/
    ├── Comercial360.Api.IntegrationTests/
    └── Comercial360.WebMvc.Tests/
```

El frontend y el backend son aplicaciones desplegables separadas. El proyecto MVC no referencia `Domain`, `Application` ni `Adapters.Persistence`: llama a la API usando HTTP. El backend puede organizarse en varios proyectos para hacer visible la arquitectura hexagonal, aunque también podría agruparse en menos ensamblados si se conserva el mismo límite de dependencias.

## 3.2 Responsabilidad de cada parte

| Parte | Qué contiene | Qué no debería hacer |
|---|---|---|
| MVC — Presentación | Controllers, Views Razor, ViewModels, validación de forma, antiforgery y navegación | Guardar directamente en SQL Server, calcular impuestos como fuente de verdad o llamar a SUNAT |
| MVC — Aplicación de interfaz | Servicios que coordinan pantallas y mapean respuestas a modelos de vista | Reimplementar reglas comerciales del backend |
| MVC — Infraestructura | Cliente HTTP tipado, serialización, configuración de base URL y mecanismo autorizado para obtener/reenviar credenciales | Contener reglas de venta o almacenar secretos en el código |
| API — Adaptadores de entrada | Controladores HTTP y worker que traduce eventos pendientes a comandos/casos de uso | Ejecutar SQL manual o incluir lógica central de negocio en el controlador |
| Application del backend | Casos de uso, puertos de salida, coordinación, política de idempotencia y transacciones | Depender de EF Core o de un SDK de proveedor concreto |
| Domain | Entidades, value objects, estados e invariantes comerciales | Conocer ASP.NET Core, MVC, HTTP, SQL Server, EF Core o certificados externos |
| Adaptadores de salida | Implementaciones de repositorios, outbox, transporte e integración SEE/PSE/OSE | Filtrar tipos concretos de proveedor hacia Domain |

### Dependencias que deben respetarse

- `WebMvc` conoce el contrato HTTP público de la API, no el modelo de base de datos.
- `Api` compone los casos de uso y los adaptadores; es la entrada del backend, no el lugar donde deben vivir todas las reglas.
- `Application` declara puertos, como `ISaleRepository` e `IElectronicInvoicingGateway`.
- Los adaptadores implementan los puertos y dependen de `Application` y, cuando corresponda, de `Domain`.
- `Domain` no tiene referencias a proyectos técnicos ni al frontend.
- Ningún secreto, certificado o token de proveedor se debe enviar al navegador ni almacenar en vistas/ViewModels.

## 3.3 Frontend MVC: controlador de presentación

El controlador MVC recibe el formulario, valida el modelo de vista, invoca el cliente de la API y decide la navegación. No consulta el `DbContext`, no descuenta stock y no implementa el cálculo tributario. La clave de idempotencia debe conservarse en el formulario para que un reenvío de la misma operación no cree una venta distinta.

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Comercial360.WebMvc.Application;
using Comercial360.WebMvc.Infrastructure.ApiClients;
using Comercial360.WebMvc.ViewModels;

namespace Comercial360.WebMvc.Controllers;

[Authorize(Roles = "Cashier,SalesSupervisor")]
public sealed class SalesController : Controller
{
    private readonly ISalesApiClient _api;

    public SalesController(ISalesApiClient api) => _api = api;

    [HttpGet]
    public IActionResult Create()
        => View(new RegisterSaleViewModel { IdempotencyKey = Guid.NewGuid().ToString("N") });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        RegisterSaleViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var request = new RegisterSaleApiRequest(
            model.CustomerId,
            model.Items.Select(i => new RegisterSaleItemApiRequest(i.ProductId, i.Quantity)).ToArray());

        // El cliente HTTP envía la solicitud a la API; no se accede a SQL desde MVC.
        var result = await _api.RegisterAsync(
            request, model.IdempotencyKey, cancellationToken);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.UserSafeMessage);
            return View(model);
        }

        return RedirectToAction(nameof(Details), new { id = result.SaleId });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var result = await _api.GetSaleAsync(id, cancellationToken);
        return result is null ? NotFound() : View(result);
    }
}
```

El fragmento omite los ViewModels completos y la implementación de vistas para concentrarse en la responsabilidad arquitectónica. La autenticación de sesión de MVC y la autorización del backend deben configurarse correctamente; el backend no debe confiar solo en el rol indicado por un formulario. Si se usa OpenID Connect, la llamada servidor-a-servidor debe obtener y enviar el token de acceso mediante un mecanismo seguro, nunca desde un campo editable del navegador.

## 3.4 Frontend MVC: cliente HTTP tipado hacia la API

```csharp
using System.Net;
using System.Net.Http.Json;

namespace Comercial360.WebMvc.Infrastructure.ApiClients;

public interface ISalesApiClient
{
    Task<ApiOperationResult> RegisterAsync(
        RegisterSaleApiRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken);

    Task<SaleDetailsViewModel?> GetSaleAsync(
        Guid saleId,
        CancellationToken cancellationToken);
}

public sealed class SalesApiClient(HttpClient http) : ISalesApiClient
{
    public async Task<ApiOperationResult> RegisterAsync(
        RegisterSaleApiRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "api/sales")
        {
            Content = JsonContent.Create(request)
        };
        message.Headers.Add("Idempotency-Key", idempotencyKey);

        using var response = await http.SendAsync(message, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<ApiOperationResult>(
                cancellationToken: cancellationToken);
            return result ?? ApiOperationResult.Failure("La API devolvió una respuesta vacía.");
        }

        // En producción mapear ProblemDetails/códigos de error a mensajes seguros.
        if (response.StatusCode == HttpStatusCode.Conflict)
            return ApiOperationResult.Failure("La operación requiere revisión antes de continuar.");

        return ApiOperationResult.Failure("No se pudo registrar la venta. Intente nuevamente o consulte su estado.");
    }

    public async Task<SaleDetailsViewModel?> GetSaleAsync(
        Guid saleId,
        CancellationToken cancellationToken)
        => await http.GetFromJsonAsync<SaleDetailsViewModel>(
            $"api/sales/{saleId}", cancellationToken);
}
```

El cliente no debe ocultar códigos HTTP importantes ni reintentar automáticamente un `POST` no idempotente. La base URL viene de configuración protegida por ambiente. La política de autenticación hacia la API se implementa mediante un handler de `HttpClient` o una integración OIDC apropiada; se omite aquí porque depende del proveedor de identidad.

## 3.5 Dominio: entidad de venta simplificada

```csharp
namespace Comercial360.Domain.Entities;

public sealed class Sale
{
    private readonly List<SaleLine> _lines = new();

    // EF Core puede asignar el estado durante la materialización.
    private Sale() { }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal TaxTotal { get; private set; }
    public decimal Total { get; private set; }
    public IReadOnlyCollection<SaleLine> Lines => _lines.AsReadOnly();

    public static Sale Create(
        Guid customerId,
        IEnumerable<SaleLine> lines,
        DateTimeOffset createdAtUtc)
    {
        if (customerId == Guid.Empty)
            throw new ArgumentException("Debe indicarse un cliente válido.", nameof(customerId));

        var items = lines?.ToList() ?? throw new ArgumentNullException(nameof(lines));
        if (items.Count == 0)
            throw new ArgumentException("La venta debe contener al menos un producto.", nameof(lines));

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            CreatedAtUtc = createdAtUtc.ToUniversalTime()
        };

        sale._lines.AddRange(items);
        sale.Subtotal = items.Sum(x => x.NetAmount);
        sale.TaxTotal = items.Sum(x => x.TaxAmount);
        sale.Total = sale.Subtotal + sale.TaxTotal;
        return sale;
    }
}
```

**Lectura arquitectónica:** el dominio expresa invariantes simples. En una implementación completa, el cálculo de impuestos debe provenir de una política/servicio tributario revisado y versionado; no se codifica un porcentaje universal como constante ni se acepta el total calculado por el navegador.

## 3.6 Dominio: línea de venta

```csharp
namespace Comercial360.Domain.Entities;

public sealed class SaleLine
{
    private SaleLine() { }

    public Guid ProductId { get; private set; }
    public string DescriptionSnapshot { get; private set; } = string.Empty;
    public decimal Quantity { get; private set; }
    public decimal UnitNetPrice { get; private set; }
    public decimal NetAmount { get; private set; }
    public decimal TaxAmount { get; private set; }

    public static SaleLine Create(
        Guid productId,
        string description,
        decimal quantity,
        decimal unitNetPrice,
        decimal taxAmount)
    {
        if (productId == Guid.Empty) throw new ArgumentException("Producto inválido.");
        if (string.IsNullOrWhiteSpace(description)) throw new ArgumentException("Descripción obligatoria.");
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (unitNetPrice < 0 || taxAmount < 0) throw new ArgumentOutOfRangeException(nameof(unitNetPrice));

        return new SaleLine
        {
            ProductId = productId,
            DescriptionSnapshot = description.Trim(),
            Quantity = quantity,
            UnitNetPrice = unitNetPrice,
            NetAmount = decimal.Round(quantity * unitNetPrice, 2, MidpointRounding.AwayFromZero),
            TaxAmount = decimal.Round(taxAmount, 2, MidpointRounding.AwayFromZero)
        };
    }
}
```

**Observación:** el ejemplo simplifica redondeo y distribución de impuestos. La implementación tributaria real debe ajustarse a las reglas técnicas y contables vigentes para cada tipo de operación.

## 3.7 Dominio: estado de documento electrónico

```csharp
namespace Comercial360.Domain.Entities;

public enum ElectronicDocumentStatus
{
    Pending,
    Submitted,
    Accepted,
    AcceptedWithObservations,
    Rejected,
    TechnicalError,
    NeedsReconciliation
}

public sealed class ElectronicDocument
{
    private ElectronicDocument() { }

    public Guid Id { get; private set; }
    public Guid SaleId { get; private set; }
    public string DocumentType { get; private set; } = string.Empty;
    public string? Series { get; private set; }
    public string? Number { get; private set; }
    public ElectronicDocumentStatus Status { get; private set; }
    public string? ExternalReference { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? LastAttemptAtUtc { get; private set; }

    public static ElectronicDocument Create(Guid saleId, string documentType, DateTimeOffset nowUtc)
    {
        if (saleId == Guid.Empty) throw new ArgumentException("Venta inválida.");
        if (string.IsNullOrWhiteSpace(documentType)) throw new ArgumentException("Tipo obligatorio.");
        return new ElectronicDocument
        {
            Id = Guid.NewGuid(), SaleId = saleId, DocumentType = documentType,
            Status = ElectronicDocumentStatus.Pending,
            CreatedAtUtc = nowUtc.ToUniversalTime()
        };
    }

    public void MarkAccepted(string? externalReference, DateTimeOffset nowUtc)
    {
        Status = ElectronicDocumentStatus.Accepted;
        ExternalReference = externalReference;
        LastAttemptAtUtc = nowUtc.ToUniversalTime();
    }

    public void MarkRejected(string? externalReference, DateTimeOffset nowUtc)
    {
        Status = ElectronicDocumentStatus.Rejected;
        ExternalReference = externalReference;
        LastAttemptAtUtc = nowUtc.ToUniversalTime();
    }

    public void MarkTechnicalError(DateTimeOffset nowUtc)
    {
        Status = ElectronicDocumentStatus.TechnicalError;
        LastAttemptAtUtc = nowUtc.ToUniversalTime();
    }
}
```

En producción, las transiciones de estado necesitan reglas más completas, historial de intentos y mapeo del estado nativo del proveedor. No debe reemplazarse la evidencia original de una respuesta sin conservar la trazabilidad necesaria.

## 3.8 Application: contrato para la integración externa

```csharp
namespace Comercial360.Application.Ports.Out;

public sealed record ElectronicDocumentPayload(
    Guid ElectronicDocumentId,
    string DocumentType,
    string? Series,
    string? Number,
    string ContentXml,
    string CorrelationId);

public sealed record ElectronicSubmissionResult(
    string ProviderStatus,
    bool IsAccepted,
    bool IsRejected,
    string? ExternalReference,
    string? ResponseXml,
    string? Message);

public interface IElectronicInvoicingGateway
{
    // Infrastructure implementa este contrato para el SEE/proveedor configurado.
    // El contrato no sustituye las especificaciones técnicas ni la homologación.
    Task<ElectronicSubmissionResult> SubmitAsync(
        ElectronicDocumentPayload payload,
        CancellationToken cancellationToken);
}
```

El módulo Application no conoce la URL real, autenticación ni SDK de un proveedor. Esto permite probar los casos de uso con un doble de prueba y sustituir el adaptador sin propagar cambios por todo el dominio.

## 3.9 Application: orquestación de registro de venta

```csharp
namespace Comercial360.Application.Sales;

public sealed record RegisterSaleItem(Guid ProductId, decimal Quantity);
public sealed record RegisterSaleCommand(
    Guid CustomerId,
    IReadOnlyCollection<RegisterSaleItem> Items,
    string IdempotencyKey,
    string RequestedBy);

public sealed record RegisterSaleResult(
    Guid SaleId,
    Guid ElectronicDocumentId,
    string SaleStatus,
    string ElectronicDocumentStatus);

public interface ISaleRegistrationService
{
    Task<RegisterSaleResult> HandleAsync(
        RegisterSaleCommand command,
        CancellationToken cancellationToken);
}

// Diseño de dependencia (la implementación completa coordina estos contratos):
// - ICustomerRepository: comprueba el cliente y recupera sus datos documentarios.
// - IProductCatalog: obtiene productos, precios vigentes y estado activo.
// - IStockService: reserva/descuenta stock bajo control transaccional.
// - ITaxCalculator: aplica reglas tributarias configuradas y aprobadas.
// - ISaleUnitOfWork: guarda venta, líneas, movimientos, documento pendiente y outbox.
// - IIdempotencyStore: devuelve la operación existente para una clave repetida.
//
// El método debe validar, calcular en el servidor y realizar la escritura atómica.
// Nunca debe llamar directamente a un SDK HTTP de SUNAT/PSE/OSE desde aquí.
```

Este diseño evita presentar una clase extensa como si fuera toda la solución. La responsabilidad de aplicación coordina el caso de uso; los detalles de SQL Server, la cola/outbox y la comunicación externa viven en infraestructura.

## 3.10 API: endpoint de registro

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Comercial360.Application.Sales;

namespace Comercial360.Api.Adapters.In.Http;

[ApiController]
[Route("api/sales")]
[Authorize(Policy = "CanRegisterSales")]
public sealed class SalesController : ControllerBase
{
    private readonly ISaleRegistrationService _service;

    public SalesController(ISaleRegistrationService service) => _service = service;

    [HttpPost]
    [ProducesResponseType(typeof(RegisterSaleResult), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegisterSaleResult>> Register(
        [FromBody] RegisterSaleRequest request,
        [FromHeader(Name = "Idempotency-Key")] string idempotencyKey,
        CancellationToken cancellationToken)
    {
        // Se debe tomar el usuario de los claims autenticados, no de un campo libre del JSON.
        var userId = User.Identity?.Name ?? "authenticated-user";
        var command = request.ToCommand(idempotencyKey, userId);
        var result = await _service.HandleAsync(command, cancellationToken);
        return AcceptedAtAction(nameof(GetById), new { id = result.SaleId }, result);
    }

    [HttpGet("{id:guid}")]
    public IActionResult GetById(Guid id)
    {
        // El caso de consulta debe verificar acceso al registro y devolver DTO autorizado.
        return Ok(new { saleId = id, status = "Consultar mediante el servicio de aplicación" });
    }
}
```

El controlador de API es un **adaptador de entrada**: transforma HTTP en un comando de Application. El frontend MVC tiene su propio controlador (sección 3.3) que solo consume el API y no debe confundirse con este controlador backend. El ejemplo omite el DTO completo y la implementación del servicio para mantener visible el límite arquitectónico. En una aplicación real `GetById` debe usar un caso de consulta y devolver información real; no debe conservar la respuesta ilustrativa.

## 3.11 Infrastructure: implementación del gateway

```csharp
namespace Comercial360.Adapters.ElectronicInvoicing;

using Comercial360.Application.Ports.Out;

public sealed class ConfiguredElectronicInvoicingGateway : IElectronicInvoicingGateway
{
    private readonly IConfiguredElectronicTransport _transport;

    public ConfiguredElectronicInvoicingGateway(IConfiguredElectronicTransport transport)
        => _transport = transport;

    public Task<ElectronicSubmissionResult> SubmitAsync(
        ElectronicDocumentPayload payload,
        CancellationToken cancellationToken)
    {
        // TODO: implementar el protocolo vigente del SEE/proveedor seleccionado:
        // validación del XML, firma si corresponde, autenticación, transporte,
        // interpretación de CDR/respuesta, almacenamiento de artefactos y timeout.
        // No poner credenciales, certificados ni endpoints sensibles en el código.
        return _transport.SubmitAsync(payload, cancellationToken);
    }
}

public interface IConfiguredElectronicTransport
{
    Task<ElectronicSubmissionResult> SubmitAsync(
        ElectronicDocumentPayload payload,
        CancellationToken cancellationToken);
}
```

`IConfiguredElectronicTransport` representa el adaptador específico que debe desarrollarse y probarse para la modalidad elegida. Un mock o un fake solo sirve para pruebas; no emite comprobantes reales.

## 3.12 Program.cs de la API: composición hexagonal

El host Web API es el punto de composición del backend. Los métodos de registro mostrados son extensiones de ejemplo que deben implementarse en los proyectos de adaptadores.

```csharp
using Comercial360.Application.Ports.Out;
using Comercial360.Adapters.ElectronicInvoicing;
using Comercial360.Adapters.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddAuthentication(/* esquema/token validado para el entorno */);
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("CanRegisterSales", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Cashier", "SalesSupervisor"));
});

// Núcleo de Application: casos de uso y coordinadores.
builder.Services.AddApplicationUseCases();
// Adaptadores de salida: repositorios, unidad de trabajo, EF Core y outbox.
builder.Services.AddPersistence(builder.Configuration);
// Adaptador externo configurado según el SEE/proveedor aprobado.
builder.Services.AddElectronicInvoicing(builder.Configuration);
// Adaptador de entrada en segundo plano para procesar el outbox.
builder.Services.AddHostedService<OutboxWorker>();

var app = builder.Build();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
```

Para el frontend, `Program.cs` configura MVC, cookies/OIDC y el cliente HTTP tipado. No registra `AppDbContext` ni repositorios de negocio:

```csharp
using Comercial360.WebMvc.Infrastructure.ApiClients;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(); // En producción completar OIDC/SSO y políticas de sesión.
builder.Services.AddAuthorization();
builder.Services.AddHttpClient<ISalesApiClient, SalesApiClient>(client =>
{
    var baseUrl = builder.Configuration["BackendApi:BaseUrl"]
        ?? throw new InvalidOperationException("Falta BackendApi:BaseUrl");
    client.BaseAddress = new Uri(baseUrl);
});

var app = builder.Build();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();
```

Los ejemplos son composición didáctica: se debe completar la validación de tokens, el flujo OIDC, las extensiones DI, la configuración de secretos, los DTO y las estrategias de error/timeouts. No se deben guardar tokens ni claves de proveedor en el navegador.

## 3.13 Comandos iniciales de estructura

```bash
dotnet new sln -n Comercial360
# Frontend de páginas HTML con Razor y MVC.
dotnet new mvc -n Comercial360.WebMvc -o src/Comercial360.WebMvc -f net10.0
# Backend HTTP que compone el núcleo hexagonal.
dotnet new webapi -n Comercial360.Api -o src/Comercial360.Api -f net10.0 --use-controllers
dotnet new classlib -n Comercial360.Domain -o src/Comercial360.Domain -f net10.0
dotnet new classlib -n Comercial360.Application -o src/Comercial360.Application -f net10.0
dotnet new classlib -n Comercial360.Adapters.Persistence -o src/Comercial360.Adapters.Persistence -f net10.0
dotnet new classlib -n Comercial360.Adapters.ElectronicInvoicing -o src/Comercial360.Adapters.ElectronicInvoicing -f net10.0
dotnet new xunit -n Comercial360.Domain.Tests -o tests/Comercial360.Domain.Tests -f net10.0
dotnet new xunit -n Comercial360.Application.Tests -o tests/Comercial360.Application.Tests -f net10.0

# Añadir los proyectos a la solución.
dotnet sln add src/Comercial360.WebMvc/Comercial360.WebMvc.csproj
dotnet sln add src/Comercial360.Api/Comercial360.Api.csproj
dotnet sln add src/Comercial360.Domain/Comercial360.Domain.csproj
dotnet sln add src/Comercial360.Application/Comercial360.Application.csproj
dotnet sln add src/Comercial360.Adapters.Persistence/Comercial360.Adapters.Persistence.csproj
dotnet sln add src/Comercial360.Adapters.ElectronicInvoicing/Comercial360.Adapters.ElectronicInvoicing.csproj
dotnet sln add tests/Comercial360.Domain.Tests/Comercial360.Domain.Tests.csproj
dotnet sln add tests/Comercial360.Application.Tests/Comercial360.Application.Tests.csproj

# Dependencias apuntan hacia el núcleo, nunca del dominio hacia infraestructura.
dotnet add src/Comercial360.Application/Comercial360.Application.csproj reference src/Comercial360.Domain/Comercial360.Domain.csproj
dotnet add src/Comercial360.Adapters.Persistence/Comercial360.Adapters.Persistence.csproj reference src/Comercial360.Application/Comercial360.Application.csproj
dotnet add src/Comercial360.Adapters.Persistence/Comercial360.Adapters.Persistence.csproj reference src/Comercial360.Domain/Comercial360.Domain.csproj
dotnet add src/Comercial360.Adapters.ElectronicInvoicing/Comercial360.Adapters.ElectronicInvoicing.csproj reference src/Comercial360.Application/Comercial360.Application.csproj
dotnet add src/Comercial360.Api/Comercial360.Api.csproj reference src/Comercial360.Application/Comercial360.Application.csproj
dotnet add src/Comercial360.Api/Comercial360.Api.csproj reference src/Comercial360.Adapters.Persistence/Comercial360.Adapters.Persistence.csproj
dotnet add src/Comercial360.Api/Comercial360.Api.csproj reference src/Comercial360.Adapters.ElectronicInvoicing/Comercial360.Adapters.ElectronicInvoicing.csproj
```

El frontend `WebMvc` no agrega referencias a `Domain`, `Application` ni a los adaptadores; su integración es por HTTP. Los proyectos de pruebas de Application deben usar dobles de los puertos para verificar los casos de uso sin SQL Server ni conexión tributaria real.

## 3.14 Pruebas mínimas

| Caso | Resultado esperado |
|---|---|
| Venta válida y con stock | Persiste cabecera, líneas, stock y un evento outbox coherente |
| Cantidad mayor al stock | Se rechaza sin dejar venta parcial ni descuento |
| Producto inactivo | Se rechaza antes de crear el comprobante |
| Precio alterado por el navegador | Se ignora el importe enviado; el servidor calcula con reglas configuradas |
| Clave idempotente repetida | Se devuelve la misma operación y no se vuelve a afectar el stock |
| Dos compras de las últimas unidades | La estrategia de concurrencia impide vender stock inexistente |
| Proveedor acepta documento | Estado normalizado pasa a `Accepted` y conserva la evidencia requerida |
| Proveedor rechaza documento | Se conserva respuesta y estado `Rejected`; no se informa como aceptado |
| Timeout al enviar | Se registra `NeedsReconciliation` o estado equivalente y se verifica antes de reenviar |
| Reintento tras error temporal | No se duplican venta, comprobante ni movimiento de stock |
| Usuario sin rol comercial | API devuelve 403 sin ejecutar el caso de uso |
| Cambio de adaptador | Pruebas de dominio/aplicación continúan funcionando con fake, y el adaptador nuevo supera sus pruebas de contrato |

## 3.15 Matriz para comparar informe, código y pruebas

| En el informe | En el programa | En las pruebas |
|---|---|---|
| “Una venta se registra una sola vez” | Clave de idempotencia + almacenamiento atómico | Repetición concurrente y verificación de conteos |
| “Stock y venta son consistentes” | Transacción/unidad de trabajo y control de concurrencia | Rollback y ventas paralelas sobre stock limitado |
| “La emisión no acopla al dominio” | `IElectronicInvoicingGateway` en Application | Fake en pruebas y sustitución de adaptador |
| “El proveedor puede fallar” | Outbox, reintentos, estados y reconciliación | Timeout, caída y recuperación simulada |
| “Solo roles autorizados venden” | Políticas de autorización y usuario de claims | Pruebas 401/403 y acceso correcto |
| “La emisión es verificable” | Artefactos, estado nativo/normalizado e identificador de correlación | Prueba de mapping aceptado/rechazado y búsqueda de logs |
| “Importes confiables” | Cálculo servidor, catálogo y política tributaria configurada | Manipulación de payload y validación de importes |

---

# 4. Cómo comparar el informe técnico con el programa durante el taller

1. **Leer la afirmación del informe:** “la venta no se duplica ante un reintento técnico”.
2. **Ubicar la responsabilidad:** idempotencia en la API/aplicación y persistencia atómica en infraestructura.
3. **Inspeccionar el código:** buscar `Idempotency-Key`, el registro de la clave y la escritura de la venta + outbox.
4. **Ejecutar una prueba:** enviar la misma solicitud dos veces y luego dos solicitudes paralelas con la misma clave.
5. **Revisar evidencia:** ambas llamadas se refieren a la misma venta, no se descuenta dos veces el stock y existe un único trabajo de emisión.
6. **Encontrar brechas:** si la API documenta idempotencia pero el servicio solo guarda las ventas, el informe y el programa no están alineados.

## Preguntas de discusión

- Si el informe dice que el envío es asíncrono pero el controlador hace una llamada HTTP bloqueante al proveedor, ¿qué brecha existe?
- Si se implementa un estado `Accepted` sin conservar la referencia o respuesta del esquema, ¿qué dificultad tendría soporte para investigar un reclamo?
- Si la tasa tributaria está fija en el código, ¿qué ocurre cuando cambie una regla o exista un tratamiento distinto para un producto?
- ¿Qué puede hacer el sistema cuando el envío termina en timeout y no sabe si el proveedor procesó el documento?
- ¿Qué decisiones deberían revisarse antes de pasar del adaptador de pruebas a una integración real?

## Mini rúbrica formativa (10 puntos)

| Criterio | Puntaje |
|---|---:|
| Contexto, alcance y actores claros | 2 |
| Requisitos de calidad verificables | 2 |
| Diagramas coherentes con capas e integraciones | 2 |
| ADR con alternativa, justificación y consecuencias | 2 |
| Riesgos, evidencia y límites reconocidos | 2 |
| **Total** | **10** |

---

# 5. Referencias de consulta

1. **ISO/IEC/IEEE 42010:2022 — Architecture description.** Referencia para estructurar descripciones de arquitectura mediante interesados, preocupaciones, puntos de vista y vistas: https://www.iso.org/standard/74393.html
2. **ISO/IEC/IEEE 29148:2018 — Requirements engineering.** Referencia para procesos y elementos de información de requisitos claros, verificables y trazables: https://www.iso.org/standard/72089.html
3. **ISO/IEC 25010:2023 — Product quality model.** Modelo de características para especificar y evaluar la calidad del producto de software: https://www.iso.org/standard/78176.html
4. **arc42 — Architecture documentation template.** Guía abierta para organizar la documentación de arquitectura; no es una norma ISO: https://arc42.org/overview/
5. **C4 model — Diagrams.** Guía para seleccionar diagramas de contexto, contenedores y componentes según el nivel de zoom requerido: https://c4model.com/diagrams
6. **SUNAT — Sistema de Emisión del Contribuyente (SEE).** Descripción de emisión desde sistemas propios y reglas de envío para esa modalidad: https://cpe.sunat.gob.pe/sistema_emision/see_contribuyente
7. **SUNAT — PSE y OSE.** Concepto y funciones de proveedores y operadores según la modalidad: https://cpe.sunat.gob.pe/aliados/pse · https://cpe.sunat.gob.pe/aliados/ose
8. **SUNAT — Guías y manuales de comprobantes electrónicos.** Consultar los documentos vigentes del esquema escogido: https://cpe.sunat.gob.pe/guias-y-manuales
9. **Microsoft Learn — Common web application architectures.** Arquitecturas por capas y Clean Architecture en .NET: https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures
10. **Microsoft Learn — .NET releases and support.** Versiones y soporte de la plataforma: https://learn.microsoft.com/en-us/dotnet/core/releases-and-support

## Cierre

El informe técnico explica **qué solución se propone, por qué se elige y cómo se verificará**. El código revela qué se implementó realmente y las pruebas aportan evidencia. En facturación electrónica, además, se debe separar explícitamente la regla comercial del protocolo tributario externo y confirmar la modalidad y la normativa vigentes antes de utilizar el sistema en producción.
