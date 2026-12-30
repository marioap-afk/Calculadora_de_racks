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

## 2. Lo que solo hacía el clásico

Estado en la rama. «Hecho» = código y pruebas de la suite, compilado por la CI; **falta AutoCAD en todos**.

| Flujo | En la ventana | Corte |
|---|---|---|
| Larguero suelto | Hecho: configura, dibuja, guarda en la biblioteca y vuelve a abrir | G1 |
| Cabecera de la biblioteca | Hecho: abre como borrador; se guarda en la biblioteca y como plantilla | G2 |
| Cabeceras por módulo de Dinámico | Hecho: editar, copiar a otros módulos y volver a la calculada | G3 |
| Largo y tipo de un módulo de Dinámico | Hecho. No estaba en la lista de ADR-0052 | G3 |
| Pieza suelta de Cantilever | Hecho: columna, brazo, separador y tensor; orden interna RACKCANTILEVERPIEZA | G4 |
| Cabeceras por línea y poste derivado de Push Back | Hecho. No estaba en la lista de ADR-0052 | G4b |
| Rack cuyas vistas tienen **diseños distintos** | Hecho en los seis sistemas con editor clásico: el clic abre el diseño de la vista elegida, avisa y conserva las otras | G7 |
| Selectivo que no se recompone al abrir | Hecho. El clásico **sí** lo repara; la ventana dice el motivo y ofrece «Corregir aquí» | G7 |
| Selectivo nuevo cuya variable cambió mientras se colocaba | Hecho: ofrece «Volver a leer del dibujo» y después «Actualizar» | G7 |

**G7 es condición para retirar RACKEDITAR.** Cómo quedó:

- **Vistas distintas.** El editor lee la vista en la que se hizo clic. Las otras no cambian hasta «Actualizar», que antes pide confirmar. Insertar otra vista está
  cerrado mientras difieran. Si la vista elegida cambió o ya no está, no se escribe y se dice. Elegir otra vista del mismo rack abre la suya, sin tirar un borrador con cambios.
- **Fuera de esa regla:** mezzanine, viga, columna y marco rígido. No tienen editor clásico y ya explican qué vistas borrar. «Actualizar todo» sigue
  saltando un rack con vistas distintas y remite a su editor.
- **Selectivo que no se recompone.** El clásico abre con el motivo y deja editar hasta que dibuja; la ventana hace lo mismo con «Corregir aquí». Un poste que falta en el
  catálogo ya lo cambian los dos por el primero, con aviso. Diferencia: con un diseño de 0 frentes el clásico pone su matriz inicial; la ventana no inventa frentes.
- **Variable movida.** Nada se relee solo. Tras releer, «Actualizar» queda encendido aunque no haya cambios propios, porque el dibujo tiene el valor anterior.

**Recuperación de `e05c21cfa`.** Los archivos propios del larguero no han cambiado en `main` desde su base; los conflictos fueron solo en listas que
crecieron. Se une a la fuente única del catálogo de perfiles y al censo de órdenes de hoy. No se trae su sección de `construido.md`, que es historia de I-64.

## 3. Un clic en un bloque (G5)

`WorkspaceSelectionReader` lee la selección de AutoCAD sin escribir. Con G5, si es de **un** rack, la ventana abre su editor. También lo abren la lista y
las pestañas. «Editar aquí» sigue presente hasta I-95-R.

- La lectura es la misma de «Editar aquí», pero corre en el siguiente reposo del dibujo, **sin lanzar una orden** (`IRackCadClickPort`): una orden puede quitar la selección.
- Un editor abierto se muestra como está, con sus cambios, sin volver a leer. Uno que se cerró solo vuelve con otro clic. Cambiar de dibujo no abre nada.
- La primera vez que se abre la ventana con un bloque ya seleccionado, muestra el rack pero no su editor.
- **Por medir en AutoCAD:** que la selección se conserve, que DBMOD y Deshacer no cambien, y que la espera de 50 ms no se note ni corra con un diálogo abierto.

### Matriz de cobertura

«Suite» = el clic abre el editor en las pruebas de ventanas (`RackCadDrawingClickTests`). «Fuente» = solo lo comprueba una guarda de código. «Falta» = sin prueba en AutoCAD.

| Sistema | Vistas seleccionables | Clic abre | Editor correcto en la ventana | AutoCAD |
|---|---|---|---|---|
| Selectivo | Frontal por fondo, lateral y cortes, planta | Suite | Editor de Selectivo | Falta |
| Dinámico | Frontal, posterior, lateral, planta | Suite | Editor de Dinámico | Falta |
| Push Back | Frontal, posterior, lateral, planta | Suite | Editor de Push Back | Falta |
| Cantilever | Frontal, lateral por estación, planta | Suite | Editor de Cantilever | Falta |
| Cabecera suelta | Lateral, frontal, planta | Suite | Editor de cabecera | Falta |
| Cama suelta | Lateral | Suite | Editor de cama | Falta |
| Mezzanine | Planta general, por piso y por línea; cortes; frontal y lateral de línea | Fuente | Página «Mezzanine» | Falta |
| Viga, columna, marco rígido | Sus vistas | Suite (viga); fuente (los otros dos) | Su página | Falta |
| Larguero, pieza Cantilever y perfil sueltos | El bloque | «No es un rack» | Ninguno: no guardan diseño (D-1) | Falta |
| Torre de picking | — | — | Fuera: I-79 no está en `main` | — |

Todas las vistas de un rack llevan el mismo identificador, y el lector no distingue cuál es: el recorrido prueba cada una. Sus nombres exactos se confirman ahí contra el registro de vistas.

| Caso | Regla que hay que comprobar |
|---|---|
| Copia enlazada | Abre el mismo diseño |
| Copia independiente | Abre el suyo |
| DWG anterior, guardar, cerrar y reabrir | Abre igual, sin escribir al abrir |
| Cambio de dibujo | El editor es del dibujo activo; una respuesta tardía no abre nada en otro |
| Selección vacía | No cierra ni cambia el editor abierto |
| Varios bloques del mismo rack | Abre ese rack |
| Varios racks, bloque ajeno, referencia externa, vista dentro de otro bloque, espacio papel | No abre nada y lo dice |
| Vistas con diseños distintos | Abre la vista elegida y avisa; las otras se conservan hasta «Actualizar» |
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

## 6. CI de los cortes

| Corte | Commit | Corrida | Resultado |
|---|---|---|---|
| G1 | `27e1ff619` | 52648703800 | Verde |
| G2 | `360682034` | 52649895913 | Verde |
| G3 | `a76bf10a5` | 52651560341 | Verde |
| G4 y G4b | `220bd97b7` | 52653233343 | 1 prueba roja: comparaba firmas sin medidas. Corregida después |

G5 y G6, `c012b136d`, corrida 52656237991: 2 rojas. Una era de G5 (se suscribía a un evento de AutoCAD fuera del puente; ahora espera con un temporizador). La otra,
`H200RenameWindowTests.ALineIsLookedAt…`, recogió errores «Cannot find source for binding with reference 'ElementName…'», el modo de fallo ya descrito en esa clase;
su ventana tiene 9 enlaces `ElementName` propios (`RackRenameWindow.xaml`); antes este documento decía, por error, que no usaba ninguno. **Origen no demostrado:** el registro
corta los mensajes y no dice qué elemento nombraban. Fuera de esta rama se reprodujo un mecanismo que da ese mismo error, los enlaces que otra prueba deja pendientes en el hilo
común, pero no consta que fuera el de esta corrida.

Con el temporizador, `23a5eda94`, corrida 52657296800, intento 1: Core y las compilaciones verdes, y 1 roja en ventanas,
`RackCadLargueroPageTests.ThePageShowsItsViewTheNameMasAndInsertarWithRealWpf` (el enlace del dibujo aún no tenía valor tras el primer acomodo). La de `H200` pasó.

**Las dos son intermitentes, y está medido:** entre `c012b136d` y `23a5eda94` no cambió la interfaz ni sus pruebas, y cada corrida falló en la que la otra pasó. La causa no
está demostrada. Las dos tocan enlaces de WPF que se completan más tarde (`INFERENCE`). La de Larguero es de esta rama: desde G7 su fallo deja escrito el estado del enlace, sin relajar lo que comprueba, para poder explicar el siguiente. La de `H200` ya corre sin paralelo y no se tocó. El intento 2 de esa corrida, mismo commit, salió verde completo. Nada se ha compilado ni probado en local.

`2d021220e`, corrida 52659119652: verde completo. G7, `9b34c9c2e`, corrida 52660901005: compila todo; 1 roja en Core (24279 pasan), una guarda que congela los
miembros públicos de la lista de racks. El dato nuevo pasó a ser interno; la guarda no cambió.
Otra roja en ventanas (parte 2): la regresión de la variable movida halló un defecto de G7, «Actualizar» quedaba apagado tras releer. Corregido.

## 7. Recorrido en AutoCAD, por pedir turno

Depende de: DLL Debug del commit verde, la biblioteca de bloques y un DWG de `main` con un rack de cada sistema, más uno guardado con una versión anterior.

1. Clic en cada vista de cada sistema de la matriz. Anotar editor abierto, selección conservada, DBMOD y Deshacer.
2. Los casos de la segunda tabla: copias, dos dibujos, selección vacía o múltiple, bloque ajeno, cambios pendientes, PICKFIRST apagado.
3. Los flujos de §2: insertar o actualizar, BOM, un solo «U», guardar, cerrar y reabrir.
4. El mismo DWG abierto con el clásico, para comparar.
5. **Vistas distintas**, en los seis sistemas. Preparar un rack con dos vistas de diseños distintos. Clic en cada una: abre su diseño, avisa, y DBMOD y Deshacer no cambian.
   Cancelar la confirmación de «Actualizar»: nada cambia. Confirmar: todas quedan con el diseño elegido y un solo «U» devuelve las dos. Repetir tras guardar y reabrir.
6. **Selectivo que no se recompone.** Clic: motivo a la vista y dibujo intacto. «Corregir aquí», cambiar el dato, «Actualizar», un «U». Repetir con «Descartar».
7. **Variable movida.** Selectivo nuevo ligado a una variable; cambiarla mientras espera el punto. Aviso, «Volver a leer del dibujo», «Actualizar»: queda con el valor vigente.

El turno de 75 minutos **no está reservado**: se pide cuando cierren los turnos vigentes y con un commit verde.

## 8. Piezas sueltas: qué haría falta para editarlas con un clic

Solo inventario. **No se ha cambiado qué guarda el dibujo ni el asiento de la ménsula**; D-1 y D-2 son del Owner.

Hoy el bloque lleva líneas y un nombre legible («RACKCAD_LARGUERO_…», «RACKCAD_SECCION_…»). El código lo declara nombre, no clave: se puede cambiar y se le añade «_2» si ya existe.

**Común a las tres:** un sobre como el de los racks en la definición del bloque: tipo, identificador, nombre, vista, versión y diseño. La viga suelta (I-88) ya funciona así y sirve de modelo.

| Pieza | Diseño mínimo | Lo que ya existe | Lo que falta |
|---|---|---|---|
| Larguero | Sección (de RackCad o AISC, con su catálogo), peralte, longitud, ménsula; si es larguero o solo perfil, su vista y su detalle | `LargueroDocument`, el de la biblioteca, con los cuatro primeros | Larguero o perfil, vista y detalle |
| Perfil (RACKSECCION) | Sección, longitud, giro, espejo, vista, modo, detalle, eje y envolvente | El estado del inspector, solo en memoria | Un documento con versión |
| Pieza Cantilever | Componente y sus datos: columna-base y altura; brazo y la columna donde se monta; perfil del separador o del tensor y su corte | Las plantillas del diseño de la línea | Un documento propio. El corte de separador y tensor sale de la línea completa: guardarlo ya resuelto o guardar la línea |

La pieza Cantilever se inserta como hasta tres bloques, uno por vista, sin nada que los una: necesitan el mismo identificador para actualizarse juntos.

**Compatibilidad**

- **DWG anteriores:** el bloque no dice qué era. Del nombre se puede leer sección y longitud, pero no la ménsula, ni si alguien lo renombró o lo editó. Reconstruirlo sería adivinar.
  Propuesta: siguen como piezas no editables, con un aviso que ofrezca insertar una nueva.
- **Versiones anteriores de RackCad con un DWG nuevo:** no conocen el tipo nuevo. Cómo lo tratan la lista, el BOM, duplicar y renombrar debe medirse antes de escribir el primero, porque el
  nombre del tipo no se puede cambiar después.
- **Efecto en el producto:** unos 65 archivos de `src` leen los sobres del dibujo. Con sobre, una pieza suelta entraría en la lista, el BOM, las copias, el cambio de nombre y las propiedades.
  Hoy el mensaje de inserción dice que no es un rack y no cuenta. **Contarla o no es parte de la decisión D-1.**
- **Asiento (D-2) antes que D-1:** al redibujar se usaría la regla vigente, así que cambiarla después movería piezas ya dibujadas. El diseño debería guardar qué regla usó.
