# I-95 · Inventario del editor clásico y matriz de cobertura

Unidad I-95, Workflow V2, Claim-Id `216a3833-b13e-4a03-8f1d-9fe85a58e2c1`. Base: `main` `8a95e885c`, con su CI de `push` verde (corrida 52628000343).
Todo es `MEASURED` por lectura de esa base, salvo lo que diga otra cosa. **Nada de la selección ni del dibujo se ha probado todavía en AutoCAD.**

## 1. Rutas que abren el clásico

Todas las que escriben el aviso Legacy: `git grep -n "RackLegacyEditorAdvisory.Write" -- src` (13 lugares).

| Entrada | Abre hoy | Ruta en la ventana | Destino propuesto |
|---|---|---|---|
| RACKMENU | Menú clásico | «Nuevo» y las secciones | Eliminar, sin alias |
| RACKEDITAR, RED | Editor clásico; mezzanine, viga, columna y marco ya van a su página | El clic (G5) | Eliminar, sin alias. RED es solo su alias |
| RACKNUEVO y las tarjetas de «Nuevo» | Editor clásico vacío | «… en esta ventana» | Abrir el borrador de la ventana |
| RACKBIBLIOTECA y RACKBIBLIOTECAABRIR | Biblioteca clásica y su editor | «Biblioteca de diseños» | RACKBIBLIOTECA abre esa sección; la otra sobra tras G1 y G2 |
| RACKSELECTIVO (RS), RACKPUSHBACK (RPB), RACKCANTILEVER (RCT) | Su editor clásico | Borrador nuevo de cada sistema | Conservar el nombre, hacia la ventana |

- Dentro de RACKMENU están además las ventanas clásicas de variables, propiedades y perfiles. Sus páginas ya existen; se comparan en G6.
- RACKCABECERA (RCB), RACKVARIABLES, RACKPROPIEDADES, RACKSECCION, RACKLISTA y RACKBOMTOTAL ya abren la ventana.
- RACKSISTEMADINAMICO (RSD), QUICKCABECERA y QUICKCAMA dibujan desde la línea de órdenes, sin ventana clásica. Quedan fuera.
- **No son clásicos aunque lo parezcan:** la ventana usa `SelectiveSafetyWindow` y sus rejillas como diálogos (`RackCadModalDialogs`). No se pueden borrar.

## 2. Lo que solo hace el clásico

| Flujo | Hoy en la ventana | Código compartido que ya existe |
|---|---|---|
| Larguero suelto | Página en construcción: no guarda ni dibuja | `e05c21cfa`, que no llegó a `main`; el plan de RACKSECCION |
| Cabecera de la biblioteca | «Abrir» va al configurador clásico | `CreateCabeceraDraft`, `RackLibrarySourceDesign` y `HeaderInsertionRequest.SourceProject` |
| Cabeceras por módulo de Dinámico | Los módulos solo se ven | `DynamicHeaderBatch`, `DynamicHeaderBatchState` y la cabecera por poste de Selectivo |
| Pieza suelta de Cantilever | No existe | `CantileverComponentInsertionRequest` y `DrawCantileverComponent` |

**Recuperación de `e05c21cfa`.** Los archivos propios del larguero no han cambiado en `main` desde su base; los conflictos fueron solo en listas que
crecieron. Se une a la fuente única del catálogo de perfiles y al censo de órdenes de hoy. No se trae su sección de `construido.md`, que es historia de I-64.

## 3. Qué pasa hoy al hacer clic en un bloque

`WorkspaceSelectionReader` lee la selección de AutoCAD sin escribir, y la ventana activa el rack en la lista. **Todavía no abre el editor:** muestra la
oferta con «Editar aquí», que lanza una orden `…ABRIR`.

**Riesgo principal de G5** (`INFERENCE`): lanzar esa orden desde un clic puede quitar la selección y estorbar el uso normal de AutoCAD. G5 debe leer sin
lanzar una orden, o demostrar en AutoCAD que la selección se conserva.

### Matriz de cobertura

«Lista» = el clic solo activa el rack. «Falta» = sin prueba en AutoCAD para esta iniciativa.

| Sistema | Vistas seleccionables | Clic hoy | Editor correcto en la ventana | AutoCAD |
|---|---|---|---|---|
| Selectivo | Frontal por fondo, lateral y cortes, planta | Lista | Editor de Selectivo | Falta |
| Dinámico | Frontal, posterior, lateral, planta | Lista | Editor de Dinámico | Falta |
| Push Back | Frontal, posterior, lateral, planta | Lista | Editor de Push Back | Falta |
| Cantilever | Frontal, lateral por estación, planta | Lista | Editor de Cantilever | Falta |
| Cabecera suelta | Lateral, frontal, planta | Lista | Editor de cabecera | Falta |
| Cama suelta | Lateral | Lista | Editor de cama | Falta |
| Mezzanine | Planta general, por piso y por línea; cortes; frontal y lateral de línea | Lista | Página «Mezzanine» | Falta |
| Viga, columna, marco rígido | Sus vistas | Lista | Su página | Falta |
| Larguero, pieza Cantilever y perfil sueltos | El bloque | «No es un rack» | Ninguno: no guardan diseño (D-1) | Falta |
| Torre de picking | — | — | Fuera: I-79 no está en `main` | — |

Las vistas exactas de cada sistema se confirman en G5 contra su registro de vistas.

| Caso | Regla que hay que comprobar |
|---|---|
| Copia enlazada | Abre el mismo diseño |
| Copia independiente | Abre el suyo |
| DWG anterior, guardar, cerrar y reabrir | Abre igual, sin escribir al abrir |
| Cambio de dibujo | El editor es del dibujo activo; una respuesta tardía no abre nada en otro |
| Selección vacía | No cierra ni cambia el editor abierto |
| Varios bloques del mismo rack | Abre ese rack |
| Varios racks, bloque ajeno, referencia externa, vista dentro de otro bloque, espacio papel | No abre nada y lo dice |
| Rack ya abierto con cambios | Muestra su borrador; no lo vuelve a leer |
| Otro rack con cambios pendientes | Conserva los dos borradores |
| Otra petición en curso | No la interrumpe |
| PICKFIRST apagado | No hay selección previa; se dice, sin cambiar la variable |
| Solo clic | El DWG no queda modificado ni con pasos de Deshacer |

## 4. Referencias que la retirada tendrá que limpiar

| Zona | Archivos | Líneas con RACKMENU o RACKEDITAR |
|---|---|---|
| `src` | 150 | 327 |
| `tests` | 123 | 265 |
| Guías, paridad, README e instalador | 14 | 74 |

«Editar aquí» es un botón en la página de los diez sistemas, y está también en textos, avisos y ayuda. Una parte de estas menciones son comentarios
históricos; las que ve el usuario deben quedar en cero.

## 5. Pruebas de la ventana vieja

| | Core | Ventanas |
|---|---|---|
| Archivos de la suite | 959 | 367 |
| Archivos con alguna marca Legacy | 12 | 85 |
| Marcas `Category=Legacy` (de clase o de prueba) | 19 | 275 |
| Archivos que nombran una ventana clásica | 36 | 158 |
| Archivos que contienen su construcción | 7 | 85 |
| De esos, sin ninguna marca Legacy | 7 | 34 |

- La cuenta es por texto. En Core los 7 leen el código fuente; no abren ventanas. El conteo de casos ejecutados se hará con el listado de cada suite.
- Entre los 34 hay pruebas de los diálogos de seguridad que la ventana sigue usando: **esas se conservan**. También hay dos soportes compartidos,
  `SelectiveWindowTestSupport` y `DynamicHeaderBatchTestSupport`.
- Consumidores del filtro Legacy: `.github/workflows/ci.yml` (`SIN_LEGACY`), `eng/ci/verify-ui-test-partes.ps1`, `AGENTS.md`, `CLAUDE.md`, `README.md`, el glosario
  y la guía de validación manual.

En I-95-R cada prueba recibe uno de tres destinos, anotado: exclusiva del clásico, se elimina; lógica compartida, su comprobación pasa a Core o a la ventana
nueva; o se conserva con su motivo.
