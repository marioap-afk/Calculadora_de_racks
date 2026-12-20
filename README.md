# RackCad — diseño y dibujo de racks industriales

RackCad es un plugin de AutoCAD 2025 desarrollado en .NET 8, C# y WPF. Permite diseñar, dibujar,
editar y obtener el BOM de cabeceras, racks selectivos, sistemas dinámicos y camas de rodamiento.
Cada rack conserva su diseño e identidad dentro del DWG para soportar edición round-trip y vistas
ligadas.

## Inicio rápido

Requisitos: Windows, AutoCAD 2025 completo y .NET 8 SDK. Los bloques reales viven en el
`blocks-library.dwg` del dueño y no se versionan.

```powershell
dotnet test tests/RackCad.Tests/RackCad.Tests.csproj
dotnet build src/RackCad.UI/RackCad.UI.csproj -c Debug
dotnet build src/RackCad.Plugin/RackCad.Plugin.csproj -c Debug
```

Pruebas: las dos suites corren con `--filter "Category!=Legacy"`; los comandos están en [AGENTS.md](AGENTS.md).
El editor clásico es Legacy ([ADR-0052](docs/adr/0052-editor-clasico-legacy-ventana-rackcad-soportada.md)): al abrirlo desde RACKMENU, RACKNUEVO, RACKBIBLIOTECA, RACKEDITAR, RACKSELECTIVO, RACKPUSHBACK o RACKCANTILEVER, la línea de comandos avisa que la edición soportada está en la ventana RACKCAD.

Con AutoCAD cerrado durante el build, carga mediante `NETLOAD`:

```text
src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
```

Después ejecuta `RACKCAD`. El procedimiento completo y el formato de evidencia están en la
[guía de validación manual](docs/guias/validacion-manual-autocad.md); instalación y Autoloader, en
[despliegue](docs/guias/despliegue.md).

## Comandos

| Comando | Uso |
|---|---|
| `RACKCAD` / `RK` | Abre la ventana RackCad, que no bloquea AutoCAD: las secciones (Nuevo, Variables, BOM y lista de racks, Biblioteca de diseños, Configuración) y la lista de los racks del dibujo, con buscador y filtros. El botón «Posición y tamaño de la ventana», en su cabecera, la mueve entre monitores, la maximiza, la pone a media pantalla o la acopla. `RACKPANEL` abre la misma ventana. |
| `RACKMENU` | El menú clásico de RackCad (modal), mientras las secciones de la ventana se migran. |
| `RACKNUEVO` | Abre el editor de un sistema nuevo por su palabra clave (Selectivo, PushBack, Dinamico, Cantilever, Cabecera, Cama, Larguero), por la misma ruta del menú; lo usa «Nuevo» de la ventana. |
| `RACKBIBLIOTECA` | Abre la biblioteca de diseños y el editor del diseño elegido, por la misma ruta del menú. |
| `RACKCABECERA` / `QUICKCABECERA` | Diseñar una cabecera. `RACKCABECERA` abre la ventana RackCad en «Nuevo» › «Cabecera en esta ventana»; el configurador clásico está en `RACKMENU` › «Diseñar cabecera». |
| `RACKSISTEMADINAMICO` | Dibujar el sistema dinámico predeterminado. |
| `QUICKCAMA` | Dibujar una cama de rodamiento. |
| `RACKSELECTIVO` | Diseñar un rack selectivo. |
| `RACKEDITAR` | Reabrir y actualizar un rack existente, o insertar una o varias vistas nuevas ligadas al mismo rack. |
| `RACKVARIABLES` | Administrar variables del dibujo, literales o fórmulas; alias `RVA`. |
| `RACKDUPLICAR` | Copiar uno o varios racks seleccionados como racks independientes (GUID nuevo), al estilo COPY. |
| `RACKRENOMBRAR` | Renombrar varios racks en secuencia (números o letras, prefijo, sufijo, un identificador por fondo en el Selectivo), con vista previa. |
| `RACKPROYECTAR` / `RPY` | Proyectar racks ya dibujados a otra clase de vista (Frontal, Lateral o Planta) como vistas enlazadas del mismo rack, no copias. |
| `RACKPROPIEDADES` | Administrar propiedades personalizadas (nombre y valor) de un rack o del Proyecto; alias `RPR`. |
| `RACKLISTA` | Listar racks, vistas y copias del dibujo. |
| `RACKBOMTOTAL` | Generar el BOM consolidado. |
| `RACKLAYOUT` / `RACKRELLENAR` | Colocar racks en una rejilla o sitio. |
| `RACKSECCION` | Ver una sección estructural del catálogo AISC e insertarla como geometría. Abre la página «Nuevo» › «Perfil estructural» de la ventana RackCad, sin bloquear AutoCAD; la ventana clásica sigue en `RACKMENU` → «Generar perfil estructural». |
| `RACKRAMPAQUETE` | Exportar una estación de un rack Cantilever como paquete de construcción para RAM Elements (equivalencia de transferencia; sin análisis ni resultados). Usa la tabla de secciones y materiales que viaja junto al Plugin (salida de compilación y bundle del Autoloader). |
| `RACKAYUDA` | Consultar comandos y alias dentro de AutoCAD. |

Cómo elegir la primera vista, insertar varias vistas de una vez y proyectar racks se explica en la
[guía de vistas ligadas y proyección](docs/guias/vistas-ligadas-y-proyeccion.md).

Cómo exportar a RAM Elements, construir y volcar el modelo y comparar con una referencia manual se explica en la
[guía de interoperabilidad con RAM Elements](docs/guias/interoperabilidad-ram-elements.md).

Las variables y fórmulas que consumen las propiedades vinculables de `RACKEDITAR` se explican en la
[guía de variables de proyecto y fórmulas](docs/guias/variables-y-formulas.md).

## Documentación

- [HANDOFF](docs/HANDOFF.md): estado vivo, última evidencia, riesgos y siguiente acción.
- [ARCHITECTURE](docs/ARCHITECTURE.md): arquitectura vigente y objetivo.
- [AGENTS](AGENTS.md): convenciones obligatorias y definición de terminado.
- [WORKFLOW](docs/WORKFLOW.md): ramas, worktrees, revisión e integración.
- [ROADMAP](docs/ROADMAP.md): iniciativas y dependencias.
- [Guías](docs/guias/): catálogos, datos, despliegue, generación y validación.
- [Context Packs](docs/context-packs/README.md): selección ligera de contexto por iniciativa.
- [ADRs](docs/adr/README.md): decisiones aceptadas.
- [Archivo](docs/archivo/): transición e historia; no es fuente vigente.

Los catálogos versionados están en `assets/catalogs/`. Consulta
[catálogos y plantillas](docs/guias/catalogos-y-plantillas.md) y el
[modelo de datos](docs/guias/modelo-de-datos.md) antes de editarlos.
