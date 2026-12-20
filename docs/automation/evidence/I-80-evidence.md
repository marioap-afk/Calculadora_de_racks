# I-80 — Evidencia

Unidad `I-80`, workflow V2, arquetipo EXTENSION. Rama `feature/i80-gestion-multimonitor-rackcad`, base
`a2be103d0e765eb881f5fb39a0b9e7e08a03fb48`.

## 1. Reclamo

Commit de reclamo `2d393fdaf210b90b652ee9384c0c62d28a8bbddc`, Claim-Id `ee74e7a0-05c9-4354-8a57-5be4d4cb0503`. Antes del reclamo no había rama, tag ni
documento con I-80, ID78 o H175.

## 2. Discovery Core

| ID | Resultado |
|---|---|
| DC-01 | La ventana es un `PaletteSet` con un solo `AddVisual`. Flota al crearse (600×600 en 80,80) y admite acoplarse a izquierda y derecha. Al mostrarla, si flota, `KeepOnScreen` la devuelve al monitor principal cuando su franja superior de 32 no se ve al menos 120 en un monitor. No hay mover, maximizar, repartir, acoplar ni restablecer. Pruebas: `WorkspacePaletteHostSourceGuardTests`, `RackCadShortcutTests`. |
| DC-02 | `WorkspacePaletteHost` es el único que nombra `PaletteSet`. `RackCadPalettePlacement` es dueño de la regla de colocación. La ventana es de I-64 ([ADR-0052](../../adr/0052-ventana-rackcad-y-editor-clasico.md)). |
| DC-03 | RackCad no guarda la geometría. La guarda AutoCAD en su perfil, por el GUID de la paleta. Nada en el DWG ni en la configuración de RackCad. |
| DC-04 | `RACKCAD`, `RK` o `RACKPANEL` → `WorkspacePanelCommand` → `WorkspacePaletteHost.Show()` → `Visible` y `KeepOnScreen()`. |
| DC-05 | Llaman al anfitrión solo `WorkspacePanelCommand` y él mismo. Los accesos de tabla y tabla de precios preguntan `IsCreated`. Ningún otro lector de la geometría. |
| DC-06 | Las guardas fijan una clase, un `PaletteSet`, tres suscripciones, la superficie pública (`GetOrCreate`, `IsCreated`, `Show`), dónde se escribe la geometría, que `Location` no se lee y que no hay temporizadores, hilos, P/Invoke, registro ni cambios de variables del sistema. Huecos: ninguna prueba ejecuta el `PaletteSet` real, y las pruebas de `KeepOnScreen` fijaban el defecto de H175. |
| DC-07 | Ramas activas vistas: I-78-L05, I-79, I-64 Largueros e I-74-L25 y L26. Ninguna toca el anfitrión, la colocación ni la cabecera de la ventana. Choque textual probable solo en filas de ROADMAP. |
| DC-08 | Se consumen la ventana RackCad y sus puertos, comprobados en la base contra el código y las pruebas citadas. |
| DC-09 | M-01: no, la colocación sigue teniendo un dueño. M-02: no, nada persistido. M-03: no, lo observable que cambia es lo pedido (H175 está en el encargo). M-04: no. M-05: no, sin consumidores en otros sistemas. M-06: no, el puerto nuevo es interno de la ventana. M-07: no. M-08: no, ADR-0052 se conserva. Arquetipo: **EXTENSION**. |

Expansiones: EXP-01, 02, 03, 04, 06, 07 y 09, negativas. EXP-05 se atiende probando las operaciones reales de la paleta en AutoCAD antes del Freeze
(§4). EXP-08 es H175 (§3).

## 3. H175, reproducido

Con la regla real de `a2be103d0` (`RackCadPalettePlacement.KeepOnScreen` compilada sin cambios):

| Caso | Visible | Resultado |
|---|---|---|
| Un monitor 1920×1032, paleta 900×900, asoman 120 de ancho | 13.3 % | se queda |
| Igual, asoman 32 de alto | 3.6 % | se queda |
| Igual, asoma una esquina de 120×32 | 0.5 % | se queda |
| Igual, asoman 119 de ancho | 13.2 % | pasa a 80,80 |
| Dos monitores, a caballo 450 y 450 | 100 % | se queda (correcto) |
| Dos monitores, a caballo, 2400 de ancho | 100 % | **se mueve y se recorta** (defecto inverso) |

La regla supone que el asa es una franja horizontal arriba. La barra de título de una paleta de AutoCAD es vertical, a la izquierda o a la derecha
(`PaletteSetTitleBarLocation` solo tiene esos dos valores). Necesita corrección.

## 4. Qué hace de verdad `PaletteSet` en AutoCAD 2025

Sonda propia (DLL de diagnóstico fuera del repositorio, con otro GUID) en una instancia propia de AutoCAD 2025, el 2026-12-18. Dos monitores: principal
1920×1080 en 0,0 y secundario en -1920,0, físico 1920×1080 al 125 %. El perfil del Owner quedó respaldado, y el estado guardado de la ventana RackCad no
cambió. `LOCKUI` volvió a 0.

| Medición | Resultado |
|---|---|
| DPI del proceso | Consciente de DPI **de sistema**. El secundario se ve en -1920,0 como 1536×864, con área útil 1536×816: acaba en -384, aunque en la mesa toca al principal. |
| `Size` y luego `Location`, flotando | Exacto e inmediato en los dos monitores, con coordenadas negativas y a caballo. Igual desde una orden y en contexto de aplicación. |
| `Size` | Es el marco exterior: contenido, 6 de borde por lado y una barra de título **vertical** de 19. |
| Mínimo y máximo | AutoCAD sube 200×200 a 325×326 y baja 2000 de alto a 1100. |
| `Dock`, leído acoplada | Da los cuatro lados juntos: sirve para saber si está acoplada, no dónde. |
| `Dock = None` | Recupera el tamaño flotante, pero no la posición. |
| `Size`, escrito acoplada | La estira sobre el dibujo: hay que desacoplar antes. |
| Acoplar una ventana grande | Toma el ancho que tenía flotando: 1515 sobre un marco de 1920. |
| Acoplar con «Auto-hide» | Queda **anclada**: `Anchored`, `Dock = None`, tamaño 0×0 y enrollada. La recuperación de hoy la mandaría a 80,80. |
| Enrollada | La esquina del contenido es falsa (3,3). Salir con `Dock = None`, `RolledUp = false`, `Size` y `Location` da la geometría pedida. |
| Desenrollar y leer | Tras `RolledUp = false`, el tamaño, la esquina y el contenido cuadran en el mismo instante (641×786, contenido 610×774). Sin desenrollar, la esquina sigue siendo falsa aunque el tamaño cuadre (640×620 pedido en 600,250 y leído en -300,-53). |
| `LOCKUI` de 1 a 15 | No frena a la API: la paleta se mueve, se acopla y se desacopla igual. |
| `DockEnabled = None` | Tampoco frena a `Dock`. |
| `RolledUp` sin «Auto-hide» | No hace nada. |

## 5. Sensibilidad de las pruebas

Cada RED del Freeze §6 se provocó de verdad, en una copia aparte de los tres archivos puros y de `RackCadPlacementTests`:

- 25 cambios sobre `2c90fea0f`, uno por regla: los 25 dan rojo, cada uno en la prueba de su regla, y el control queda en verde. Con la regla de
  `a2be103d0` fallan nueve casos de H175.
- Ronda correctiva (§6): 19 cambios sobre la versión corregida. A la primera, 17 dieron rojo y 2 quedaron en verde: ninguna prueba miraba que una
  maximizada arrastrada siguiera siéndolo al moverla o centrarla, ni que volver a la normal gastara lo guardado. Se añadieron las dos pruebas y los
  19 dan rojo.
- Segunda vuelta (§6.1): 20 cambios sobre la versión corregida, cinco de ellos por R-3, R-4 y C-6. Los 20 dan rojo y el control, verde (100 casos).
- Tercera vuelta (§6.2): 9 cambios. A la primera, 2 quedaron en verde (restaurar sin olvidar la marca, y gastar lo guardado al mover). Con sus
  pruebas, los 9 dan rojo y el control, verde (105 casos).

El CI de `2c90fea0f` (corrida 50439796193) falló en 17 pruebas de la ventana que no eran del menú: hasta que el anfitrión le da su colocación, el menú
heredaba el contexto de la ventana y sus enlaces fallaban. Corregido con un contexto propio y vacío desde el principio, y con su prueba.

## 6. Revisión independiente del código

Un agente que no escribió el código revisó `2c90fea0f` contra la base, el Freeze y las mediciones de §4. Veredicto: **NO CONFORME**, con dos REQUIRED y
cinco RECOMMENDED. Se atendieron los siete:

| Hallazgo | Corrección |
|---|---|
| R-1 Mover una ventana grande a un monitor más chico destruía su tamaño anterior | Enmienda [A-1](../../initiatives/I-80-A-1.md) §3.1, puntos 1, 3, 4 y 5 |
| R-2 Arrastrar a mano una maximizada la hacía pasar por la normal | A-1 §3.1, punto 2 |
| C-1 Tras una acción no cumplida, el teclado salía del panel | El foco se pone después de ejecutar, con prueba en una ventana real fuera de pantalla |
| C-2 Manejadores sin contener | Todos pasan por el contenedor de errores de la ventana |
| C-3 Empate entre monitores solapados | Gana el principal (A-1 §3.2). Es una deducción, no hay un equipo así para medirlo |
| C-4 La recuperación dependía de leer `LOCKUI` | Si no se puede leer, el menú no mueve nada y lo dice; la recuperación sigue |
| C-5 Salir a mano del acoplamiento con otro tamaño | A-1 §3.1, punto 6 |

### 6.1 Segunda vuelta

Sobre `aa41941c4`, el revisor confirmó cerrados C-1 a C-5 y volvió a dar **NO CONFORME**: buscó en todas las secuencias de hasta cinco pasos (menú,
arrastres y acoplar o soltar a mano, sin cambiar el tamaño) y encontró otros dos caminos que perdían el tamaño del usuario. El Architect señaló el
primero por separado (CC-1).

| Hallazgo | Corrección |
|---|---|
| R-3 / CC-1 Centrar una mitad, o arrastrar una recortada y moverla, olvidaba que el tamaño lo dio RackCad | La marca dura mientras la ventana tenga ese tamaño, en su sitio o no |
| R-4 Acoplar desde un monitor donde el tamaño normal no cabe lo destruía al soltarla | Lo que se coloca recortado antes de acoplar lleva la marca |
| C-6 Si AutoCAD no suelta la ventana, su tamaño acoplado podía pisar el normal | No se escribe ningún tamaño y se dice; con prueba |
| C-7 Sin ninguna opción activa, el teclado salía del panel | Se queda en el botón, y Esc lo cierra; con prueba |
| N-1 La guía debía decir con qué tamaño centra | [A-2](../../initiatives/I-80-A-2.md) §3, punto 2 |
| N-2 Restaurar tras llevarla a mano a otro monitor | Se queda en ese monitor, como dice A-1 §3.1, punto 3; con prueba |

La búsqueda del revisor queda como prueba de la suite (`NoSequenceThatDoesNotResizeByHandLosesTheSizeOfTheUser`): todas las secuencias de hasta cuatro
pasos con tres tamaños.

### 6.2 Tercera vuelta

Sobre `de9b28cb7`, con el CI en verde (corrida 50465486797), el Architect dio su acuerdo a A-2 (blob `5abc85893a96fa154bdc8eabfd13a1b1b534503a`) y
declaró el código **NON-CONFORMING** por CC-2 y CC-3. El revisor cerró R-3, R-4, C-6 y C-7 y dio **NO CONFORME** por R-5. Se atendió todo:

| Hallazgo | Corrección |
|---|---|
| R-5 Restaurar en un monitor donde no cabe guardaba como normal la ventana que reemplazaba | Solo guardan las acciones que conservan el tamaño (mover y centrar). Con prueba |
| CC-2 Una ventana mayor que el único monitor que toca, casi fuera, iba al principal; el Freeze §3 dice recortarla en el suyo | Como el Freeze y la base. Con prueba |
| CC-3 / C-9 La guarda de `DockEnabled` no veía todas las lecturas | Exige una sola aparición |
| C-8 Un tamaño del usuario igual al de una mitad perdía «Restaurar» | Restaurar y restablecer no dejan marca. Con prueba |
| C-10 Soltarla con «Auto-hide» le daba otro tamaño | §7.2 |
| C-11 Si AutoCAD la deja en otro sitio con el tamaño pedido, ese tamaño contaba como del usuario | Lleva la marca también entonces. Con prueba |
| N-1 Si AutoCAD lanza un error al colocarla justo después de soltarla, no se comprueba su sitio | Se deja: el panel dice el fallo y el siguiente `RACKCAD` la recupera |
| N-2 El contrato solo remitía a A-1 | Remite también a A-2 |

La búsqueda ampliada del revisor (cambios de tamaño a mano, restablecer, y quitar y poner el monitor) da 0 fallos en 52 316 estados. Quedan dos
clases de caso, aceptadas: un tamaño propio idéntico al de una mitad o al del monitor, soltado a mano justo en ese sitio, que no se distingue; y un
AutoCAD que no obedece a una colocación, que no se ha visto nunca.

### 6.3 Después de la tercera vuelta

Sobre `f3fb708b1`, el Architect dio **CONFORMING** y el revisor **CONFORME**, sin nada exigido. Al seguir el smoke, el reinicio de AutoCAD encontró
otro fallo que ninguna prueba automatizada podía ver, y ese SHA no llegó a ser Candidato: la ventana volvía donde estaba antes de usar el menú
(§7.3).

## 7. «Allow Docking»: lo que AutoCAD 2025 deja leer

Medido el 2026-12-18 en el smoke técnico, sobre la paleta real de RackCad y en un AutoCAD abierto para esto. Tras escribir `PaletteSet.DockEnabled`
con cada valor, se leyó en el acto:

| Escrito | Leído |
|---|---|
| `None`, `Left`, `Right`, `Top`, `Bottom`, `Left, Right` y los cuatro | `Top` (8192), siempre |

Con la regla del Freeze, «Acoplar a la izquierda» y «Acoplar a la derecha» salían apagadas siempre, con el motivo «Esta ventana tiene apagado
«Allow Docking» en AutoCAD.», que era falso. Ninguna prueba automatizada podía verlo: la lectura solo existe dentro de AutoCAD. Se corrige con la
enmienda [A-2](../../initiatives/I-80-A-2.md).

### 7.1 Precisión

La tabla es con la paleta **flotando**. Acoplada, la misma lectura da el lado donde está (`Left`, 4096). En ningún caso da la preferencia, que es lo
que A-2 necesita.

### 7.2 Soltar la ventana con «Auto-hide»

Con una paleta de 700×650, acoplada con «Auto-hide» (anclada y enrollada):

| Camino | Tamaño al flotar |
|---|---|
| `Dock = None` y después `RolledUp = false` | 701×786: el alto es el del marco de AutoCAD |
| `RolledUp = false` y después `Dock = None` | 700×650, el suyo. Igual a la derecha, con 640×900 |
| «Auto-hide» apagado antes, o acoplada sin él | El suyo |

El anfitrión usaba el primer camino, y la regla de A-1 §3.1, punto 6, tomaba ese tamaño por uno elegido por el usuario: «Desacoplar» la devolvía en
701×786. Ahora la abre antes de soltarla, y la guarda del anfitrión fija ese orden.

### 7.3 Lo que AutoCAD recuerda para su siguiente sesión

Medido el 2026-12-19 con 22 paletas de prueba: cada una se colocó de una forma, se cerró AutoCAD y se leyó lo que guardó en su perfil.

| Forma de colocarla | ¿Guarda la esquina? |
|---|---|
| `Size` y después `Location` (la de la base) | No: guarda el tamaño nuevo con la esquina anterior |
| `Location` sola, o `Location` y el mismo `Size` | No |
| `FloatControl(Point)` | La primera vez; la segunda, con el mismo tamaño, no |
| `FloatControl(Rect)` | Sí, pero la ventana queda 21 px más ancha y 2 más alta |
| `Location` y después un `Size` distinto | Sí |
| `Location`, un píxel más de alto y el `Size` pedido | Sí, con la esquina y el tamaño exactos |

La guarda cuando cambia el tamaño. Por eso `PlacePalette` pone la esquina, después un píxel más de alto y por último el tamaño pedido. La base colocaba
la ventana solo para rescatarla (H175); con el menú pasa a ser lo normal, y por eso cuenta ahora. La guarda del anfitrión fija los tres pasos.

Límite observado dos veces: si se cierra el último dibujo y después el programa, AutoCAD no guarda nada de la paleta en esa sesión. RackCad no
escribe ese perfil.

## 8. Final Candidate (2026-12-19)

```text
Candidate SHA:         84a670f3870d6ea44c8a95589e8ba4aed32098ab
Arbol limpio:          SI (0 cambios antes de los builds y despues de cada suite)
SDK resuelto:          8.0.423 (%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe)
Core Full local:       PASS  23007 superadas, 0 fallos, 403 omitidas, 23410 total (03:33:21-03:46:44 UTC-6, 12 m 44 s de pruebas)
UI Full local:         PASS  4476 superadas, 0 fallos, 48 omitidas, 4524 total (03:54:29-04:07:25 UTC-6, 12 m 20 s de pruebas)
Debug UI build:        PASS  0 errores, 0 avisos
Debug Plugin build:    PASS  0 errores, 0 avisos
CI exact SHA:          GREEN run 50471200420, event=push, head_sha=84a670f38, 4 jobs success (Tests, Build UI, UI Tests, Build Plugin)
Owner validation:      required; pending
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg (override de settings.json), 525149 bytes, 2026-12-08 14:10:28,
                       SHA-256 2AE197D09E7B82F47DA609908BA556AB97E8835A98E9358BEBD20548858E35A1
```

DLL de la validación: `D:\i80-ov\RackCad.Plugin.dll`, `ProductVersion 1.0.0+84a670f3870d6ea44c8a95589e8ba4aed32098ab`, SHA-256
`9AB0231FDFC2F024F75F7D86EA6E708A386FAC2BD59EEE324473F6C5A543B11A`. Es el mismo archivo del smoke (§9).

| ID | Estado |
|---|---|
| READY-01 | cumplido: Freeze congelado en `ef943fbc1`, A-1 y A-2 versionadas; sin diferimientos |
| READY-02 | cumplido: decisiones, enmiendas y documentos de producto versionados antes del Candidato |
| READY-03 | cumplido: sin REQUIRED abierto del Architect ni del revisor independiente |
| READY-04 | cumplido: `origin/main` = `a2be103d0`, la base de la rama, sin commits nuevos (fetch tras la Core Full) |
| READY-05 | cumplido: suites y CI de arriba, sobre el SHA exacto |
| READY-06 | cumplido: Architect `CONFORMING` y Coordinator `CONFORMING` sobre `84a670f38` ([decisiones](../decisions/I-80.md) §9) |
| READY-07 | cumplido: árbol limpio y sin cambio de producto pendiente |
| READY-08 | cumplido: OV-01 a OV-08 (A-1 §3.3, con OV-03 de A-2) asignados a I-80 y preparados para este SHA; ninguno retirado |
| READY-09 | cumplido: los blobs de Freeze, A-1 y A-2 son los acordados (`4609cfe9b`, `d877aedbe`, `5abc85893`) |

El revisor independiente dio **CONFORME** sobre el mismo SHA. Los commits posteriores de la rama solo tocan documentos.

## 9. Smoke técnico en AutoCAD 2025 sobre `84a670f38`

En una instancia propia, abierta para esto, con dibujos vacíos. Monitores: principal 1920×1080 al 100 % y secundario a su izquierda, 1920×1080 al 125 %.
Las acciones se pulsaron por accesibilidad, sin ratón físico; lo que haría la mano (arrastrar, estirar, cerrar) lo hizo un lector de diagnóstico.

| Caso | Resultado observado |
|---|---|
| Mover al otro monitor, directo y siguiente; maximizada | Exacto: 600×600 en 660,216 y en -1452,108. De mitad derecha a mitad derecha del otro monitor |
| Mayor que el otro monitor | 1700×1000 queda en 1536×816 y, arrastrada y devuelta, vuelve a 1700×1000 |
| Maximizar dos veces y restaurar | 1536×816 y 1920×1032, sin tapar la barra de tareas; restaura tamaño y sitio |
| Mitades y centrar | 768×816 y 960×1032; centrar conserva el tamaño |
| Acoplar, desacoplar, maximizar desde acoplada y acoplar maximizada | Vuelve siempre a 700×650 en 610,191 |
| Con «Auto-hide» | Desacopla a 700×650 (§7.2). `RACKCAD` no la suelta |
| H175 | A caballo (-700,100) se queda. Casi fuera (900,1010) vuelve a 80,80. 1600×600 en -3300,100 vuelve a -1920,100 1536×600 |
| `LOCKUI` 2 y 8 | 2 apaga acoplar; 8, todo, con su motivo. Con 0 vuelve todo. Al terminar, 0 |
| Estrecha, 325×400 | Botón entero y menú con desplazamiento. `Esc` lo cierra y el teclado entra en la primera opción |
| Borrador Selectivo con nombre y niveles cambiados | Los conserva tras todas las acciones y al ir a otro dibujo y volver |
| Cerrar y abrir AutoCAD, colocada con el menú en el segundo monitor | Guardó y reabrió en -1602,108 900×600, sin deriva |
| Cerrar y abrir AutoCAD, a caballo | AutoCAD la guardó entera en el monitor donde se veía más (-1284,100) y ahí reabrió |

Cerrar AutoCAD con la ventana acoplada y abrirlo se comprobó con la compilación previa al commit, con el mismo código: reabre acoplada y se desacopla.

**Solo simulado, en pruebas unitarias:** un solo monitor, monitor vertical, monitor que desaparece, otras escalas y otras posiciones de la barra de
tareas. No se cambió la configuración de monitores del Owner. **Sin probar:** el clic físico del ratón sobre el menú, que recorre la Owner Validation.

Observado aparte: tras cualquier orden enviada por automatización, AutoCAD no atendió la petición de cerrarse. Pasa igual con `main` y sin RackCad
cargado, así que no es de esta unidad.

## 10. El Candidato `84a670f38` no pasó OV-02 (2026-12-19)

El Owner maximizó la ventana en su laptop, 1920×1080 al 125 %, con AutoCAD en el monitor principal, al 100 %. Quedó en unos 1535×815 píxeles. **Ese
Candidato queda invalidado**, y con él su DLL y los resultados de §8 y §9 que hablan del tamaño en el segundo monitor.

El smoke de §9 anotó «1536×816» en ese monitor y lo dio por bueno: comparó el tamaño de la ventana con el área útil que lee AutoCAD, y las dos medidas
estaban reducidas. No miró los píxeles de la pantalla.

### 10.1 Lo medido

Cuatro sondas propias en una instancia propia de AutoCAD 2025, con una paleta de un color liso. Cada fila se comprobó con una captura de la pantalla,
contando los píxeles de ese color. Con AutoCAD en el monitor principal, salvo donde se indica.

| Medición | Resultado |
|---|---|
| Paleta de 1536×816 en la laptop | Se ven 1536×816 píxeles: Windows **no** la estira. Es el fallo del Owner |
| AutoCAD en la laptop | Windows estira la paleta ×1,25 en **los dos** monitores, desde la esquina de la laptop: en 100,100 se ve en 605,125 |
| Paleta que tapa entero el monitor de otra escala | Pasa a estirarse por él: 1920×1020 se ven como 2400×1275 |
| Lo mismo con una unidad menos a la izquierda | No se estira: 1919×1020 exactos |
| `Location` y después `Size`, en la mitad derecha de la laptop | AutoCAD la lleva de -960 a -1344, donde acaba el monitor que él cree |
| `Location`, `Size` y otra vez `Location` | Exacta, en los dos monitores y con AutoCAD en cada uno |
| `FloatControl`, `InitializeFloatingPosition` y mover la ventana con Windows | Ninguna la deja mejor: no hace falta tocar ventanas nativas |
| `GetWindowRect` con la lectura por monitor | Da los píxeles reales en todas las filas |
| `Screen.AllScreens` de .NET | Da siempre las medidas reducidas, también con la lectura por monitor |
| Cerrar y abrir la paleta, cambiar el foco, enrollar y desenrollar | Conservan el sitio |

Un monitor tapado entero no siempre estira la ventana: 1536×864 exactos no se estiraron, y depende de lo que la ventana hizo antes. Por eso se evita el caso
en lugar de contar con él.

### 10.2 El arreglo en AutoCAD

El controlador y el anfitrión reales, en una instancia propia y con los monitores del Owner. Las posiciones se leyeron en píxeles reales. Corrida con el
código corregido tras la primera vuelta de la revisión (§10.4): **242 comprobaciones, ninguna mal**. La acción más lenta tardó medio segundo. La corrida
sobre el Candidato está en §11.

- **192 parejas ordenadas** de maximizar, mitades y centrar en los dos monitores, con AutoCAD en el principal, en la laptop, y maximizado en la laptop.
  Maximizada en la laptop queda en 1919×1020 de 1920×1020 con AutoCAD en el principal, y en 1920×1020 con AutoCAD en la laptop. En el principal, con
  AutoCAD en la laptop, queda en 1920×1031 de 1920×1032, por el redondeo de las unidades.
- **En cada una de esas tres situaciones:** `RACKCAD` de nuevo, restaurar, acoplar y soltar, maximizar desde acoplada, ir y volver, a caballo, y casi
  perdida, que vuelve a 80,80.
- **AutoCAD de un monitor al otro, en los dos sentidos.** Acoplar, mover AutoCAD y desacoplar devuelve 700×650 en 610,191. Maximizada en la laptop, mover
  AutoCAD no la cambia; al moverla después se ve a 2399×1275, o a 1536×816 en el otro sentido. «Maximizar» la deja otra vez llena y «Restaurar» devuelve
  700×650 en su sitio.
- **Con «Auto-hide»,** en los dos sentidos: queda anclada, `RACKCAD` no la suelta, y desacoplar devuelve 700×650 en su sitio.

Al reiniciar AutoCAD, con AutoCAD en el principal y cerrado con un dibujo abierto, en siete sesiones:

| Al cerrar, en la laptop | Al volver a abrir |
|---|---|
| Maximizada, -1919,0 1919×1020 | -1920,0 1919×1020. El contenido se ve en 1888×1008 píxeles, contados en la pantalla: sin estirar. El menú dice «Maximizada», y al moverla no cambia de tamaño |
| Mitad derecha, -960,0 960×1020 | -1344,0 960×1020: en la laptop y entera, pero corrida a la izquierda (A-3 §4) |
| Centrada, -1440,0 960×1020 | Igual |

El perfil del Owner se respaldó antes y se devolvió después, sin otro AutoCAD abierto.

**Un solo monitor:** con el otro monitor desconectado por el Owner, la laptop queda como única pantalla y principal, al 125 %. Con AutoCAD maximizado y en
ventana, 40 comprobaciones sin fallos: maximizar, mitades y centrar en todos los órdenes, restaurar, y acoplar y desacoplar. Maximizada llena
1920×1020, contados en la pantalla. «Mover al siguiente monitor» dice «Solo hay un monitor». La casi perdida vuelve a 80,80.

**Solo simulado, en pruebas unitarias:** tres monitores, vertical, desconectar un monitor con AutoCAD abierto, y escalas de 100, 125, 150 y 200 % mezcladas de nueve formas, con
AutoCAD en cada uno de los monitores menos en una combinación. Esa y otra más son el límite de A-3 §4. Entre ellas, dos monitores y la laptop.

### 10.3 Sensibilidad

Cada regla se rompió a propósito en una copia, y alguna prueba debía ponerse en rojo:

- **17 cambios en las reglas puras,** todos en rojo y el control en verde (152 casos): escribir la esquina o el tamaño sin traducir; quitar la unidad
  libre, o dejarla solo a la izquierda; recortar también una ventana compartida; insistir con la misma petición; un solo intento; aceptar cualquier
  marco; comparar en píxeles los tamaños recordados; dar por «en su sitio» una ventana de otro tamaño; rescatar solo si falla la esquina; no actualizar
  las unidades al acoplar; y cinco sobre de quién es el tamaño que queda cuando AutoCAD no cumple.
- **5 cambios en el anfitrión y en `RackCadScreen`,** todos en rojo: no volver a escribir la esquina, leer la escala o el tamaño sin lo que Windows estira,
  no devolver la forma de leer la pantalla, y añadir una llamada que mueve ventanas.

A la primera, cinco quedaron en verde: la ventana compartida, «en su sitio», y tres de los tamaños que quedan tras un fallo. Se añadieron sus pruebas.

### 10.4 Revisión independiente

**Primera vuelta.** Sobre `a6066d931`, un revisor que no escribió el código dio **NO CONFORME** y el Architect **NOT CONFORMING**, con la enmienda aceptada con cambios. Los
dos encontraron por separado el mismo fallo:

| Hallazgo | Corrección |
|---|---|
| REQUIRED. Si AutoCAD cambiaba de monitor, el menú tomaba por tamaño del usuario el que había cambiado Windows, y se perdía el anterior | Los tamaños recordados se comparan en unidades de AutoCAD (A-3 §3, punto 9) |
| REQUIRED. Con el tamaño mal y la esquina bien, la ventana podía quedar fuera de alcance | Se rescata también entonces (A-3 §3, punto 10) |
| REQUIRED. El límite no es «tres escalas distintas», y faltaban otros dos, cláusulas por citar y precisiones | A-3 §2 a §5 y la guía |
| REQUIRED. Medir con captura la ventana maximizada tras reiniciar, y repetir «Auto-hide» | §10.2 |
| El comentario de `UseWindowsForms` hablaba de código retirado | Corregido. Quitarlo da dos avisos de referencias, porque `AcMgd` lo usa |

**Segunda vuelta.** Sobre `edc0f12b4`, los dos dieron por cerrado lo anterior y encontraron, otra vez por separado, una rama que faltaba:

| Hallazgo | Corrección |
|---|---|
| REQUIRED. Maximizar, llevar AutoCAD al otro monitor, acoplar y desacoplar perdía el sitio, y a veces el tamaño | Al acoplar se guardan las unidades nuevas del tamaño normal |
| Si fallan a la vez la esquina y el tamaño, el que deja Windows pasaba por ser del usuario | Un tamaño que sale de una acción no cumplida no es del usuario (A-3 §3, punto 10) |

En lugar de añadir los casos sueltos, la prueba recorre las 3750 secuencias de cinco pasos entre maximizar, media pantalla, acoplar, llevar AutoCAD al otro
monitor y arrastrar, que empiezan por una acción del menú, con AutoCAD en cada uno de los dos monitores.

**Tercera vuelta.** Sobre `1e4cd70a8`, revisor **CONFORME** y Architect **CONFORMING**, con A-3 **ACEPTADA**. Cada uno recorrió por su cuenta, en
simulación, muchas más secuencias que la prueba del repositorio, también con «Restaurar» y «Desacoplar» en medio. El revisor ejecutó la DLL de ese commit:
5788 vueltas comprobadas sin fallos en cuatro escritorios. Quedan anotados, sin corregir:

- Si AutoCAD no cumple «Centrar» o «Mover» sobre una ventana del usuario y la deja con otro tamaño, «Restaurar» no devuelve el anterior. El fallo se dice y
  la ventana queda al alcance. Con los monitores del Owner no apareció en la simulación.
- A-3 §4 habla de tapar «otro monitor de otra escala». En la simulación del revisor también se corre la ventana al tapar uno de la misma escala que el de
  AutoCAD, si el principal tiene otra. Solo simulado.
- A-3 §5 dice «cualquier secuencia de cinco pasos». Son las que empiezan por una acción del menú.

## 11. Final Candidate (2026-12-19)

```text
Candidate SHA:         07bbbbfe8076e77c64d4116b5f56c6e41b14ec02
Arbol limpio:          SI (0 cambios antes de los builds y despues de cada suite)
SDK resuelto:          8.0.423 (%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe)
Core Full local:       PASS  23093 superadas, 0 fallos, 403 omitidas, 23496 total (20:37:43-21:22:34 UTC-6, 42 m 55 s, con el equipo cargado por otras sesiones)
UI Full local:         PASS  4485 superadas, 0 fallos, 48 omitidas, 4533 total (22:07:40-22:31:58 UTC-6, 23 m 40 s). Segundo intento, ver abajo
Debug UI build:        PASS  0 errores, 0 avisos
Debug Plugin build:    PASS  0 errores, 0 avisos
CI exact SHA:          GREEN run 50570543574, event=push, head_sha=07bbbbfe8
Owner validation:      required; pending
```

DLL de la validación: `D:\i80-ov2\RackCad.Plugin.dll`, `ProductVersion 1.0.0+07bbbbfe8076e77c64d4116b5f56c6e41b14ec02`, SHA-256
`1DDA7F1A087D84840D04BD53B862B1D72943EA7E983F0D2288CAD30927DDB8AE`.

El primer intento de la UI Full se quedó sin avanzar ni consumir CPU, sin ningún fallo anotado, mientras otra sesión corría pruebas de ventanas en el mismo
escritorio. Se detuvo a los 40 minutos y se repitió sobre los mismos binarios, con el detector de atascos de `dotnet test`. No se sabe qué prueba se paró.
La CI del mismo SHA pasó las cuatro tareas a la primera.

| ID | Estado |
|---|---|
| READY-01 | cumplido: Freeze congelado en `ef943fbc1`, A-1, A-2 y A-3 versionadas; sin diferimientos |
| READY-02 | cumplido: decisiones, enmiendas y documentos de producto versionados antes del Candidato |
| READY-03 | cumplido: sin REQUIRED abierto del Architect ni del revisor independiente |
| READY-04 | cumplido: `origin/main` sin commits nuevos respecto a la rama (fetch tras el smoke) |
| READY-05 | cumplido: suites y CI de arriba y smoke de §11.1, sobre el SHA exacto |
| READY-06 | cumplido: Architect `CONFORMING` y Coordinator `CONFORMING` sobre `07bbbbfe8`. El revisor independiente dio `CONFORME` sobre `1e4cd70a8`, con el mismo `src` y `tests` |
| READY-07 | cumplido: árbol limpio y sin cambio de producto pendiente |
| READY-08 | cumplido: OV-01 a OV-08 asignados a I-80 y preparados para este SHA, con OV-01 a OV-03 dos veces (A-3 §5); ninguno retirado |
| READY-09 | cumplido: los blobs de Freeze, A-1, A-2 y A-3 son los acordados (`4609cfe9b`, `d877aedbe`, `5abc85893`, `8cf1e1489`) |

Los commits posteriores de la rama solo tocan documentos.

### 11.1 Smoke técnico en AutoCAD 2025 con ese DLL

**Un monitor, la laptop al 125 % como única pantalla:** 42 comprobaciones, ninguna mal. Con AutoCAD maximizado y en ventana: maximizar, mitades y centrar en
todos los órdenes, restaurar, acoplar y desacoplar. Con un borrador de Selectivo con cambios: el mismo borrador, con sus cambios, tras todas las acciones y
tras cambiar de dibujo y volver. Con `LOCKUI` en 2 no acopla y sí maximiza; en 8 no hace ninguna, y lo dice.

**Dos monitores, laptop al 125 % y principal al 100 %:** 248 comprobaciones, ninguna mal (23:02-23:07 UTC-6). La acción más lenta tardó 447 ms.

- La corrida de §10.2 entera, con los mismos resultados: las parejas de maximizar, mitades y centrar con AutoCAD en el principal, en la laptop y maximizado
  en la laptop; AutoCAD de un monitor al otro en los dos sentidos; «Auto-hide»; a caballo; y casi perdida.
- El caso del fallo: con AutoCAD en el principal, «Maximizar» deja la ventana en la laptop en -1919,0 1919×1020, y el contenido se ve en 1888×1008 píxeles,
  contados en la pantalla.
- Las secuencias que pidió el Architect: maximizar, llevar AutoCAD al otro monitor, acoplar y desacoplar, devolviendo o no AutoCAD antes de desacoplar, y
  saliendo de cada uno de los dos monitores. Las cuatro devuelven 700×650 en 610,191.
- El borrador de Selectivo con cambios y `LOCKUI`, con los mismos resultados que con un monitor.

Los reinicios de §10.2 no se repitieron con este DLL: la forma de escribir la posición y el tamaño en AutoCAD no ha cambiado desde `a6066d931`. El anfitrión
solo añade desde entonces un dato a lo que lee.

**FINAL_CANDIDATE_SHA: `07bbbbfe8076e77c64d4116b5f56c6e41b14ec02`, READY. Owner Validation: APROBADA (§12).**

## 12. Owner Validation (2026-12-20)

**APROBADA.** A la pregunta «¿Cómo salió la validación: todo bien, o algo falló?», el Owner respondió en el chat: «Todo bien».

```text
Fecha y zona:          2026-12-20, UTC-6 (registro a las 10:24)
Validador:             el Owner
Commit:                07bbbbfe8076e77c64d4116b5f56c6e41b14ec02
DLL entregado:         D:\i80-ov2\RackCad.Plugin.dll
SHA-256 del DLL:       1DDA7F1A087D84840D04BD53B862B1D72943EA7E983F0D2288CAD30927DDB8AE (igual al registrar)
Version de AutoCAD:    2025 (R25.0.171.0.0)
Biblioteca de bloques: D:\Base_de_datos_AutoCAD_V.0.dwg (override de settings.json)
                       SHA-256 C16A2044E28CB14E3483AEEC9B594DA1B6FDE5DD34C74AA8F581C9C7CE11E4FD
Guia:                  ocho casos, OV-01 a OV-08 (I-80-ov-guide.md)
Resultado global:      aprobado, declarado en conjunto y sin detalle caso por caso
Duracion activa:       UNKNOWN (no declarada)
```

- La biblioteca es la que había al registrar, con fecha 2026-12-19 17:38. Esta iniciativa no dibuja ni usa bloques.
- El Owner no dijo si conectó un tercer monitor. Tres monitores, uno vertical, desconectar uno con AutoCAD abierto y las escalas de 150 y 200 % **siguen solo
  simulados**.
- La validación vale para `07bbbbfe8`. Al registrarla, `origin/main` ya iba por `036969902`, con cambios de Push Back, de la CI y de las pruebas Legacy. No comparte
  ningún archivo con esta rama, y la mezcla de prueba sale sin conflictos. Integrar exige traer ese `main`, un Candidato nuevo con toda su evidencia, y que el
  Owner decida si repite la validación (AGENTS.md, «Reutilización de evidencia»).

## 13. Candidato de la integración `4ba802c28` (2026-12-20)

Une `main` `036969902` a la rama, por la orden del Owner ([decisiones](../decisions/I-80.md) §12). Reemplaza a `07bbbbfe8`, el que validó el Owner. La mezcla no
tuvo conflictos y ningún archivo cambió en los dos lados. Ese `main` sí cambia código de la ventana RackCad, pero no de su colocación: el cálculo del editor de Push
Back (`PushBackDraftEditor`) y la lectura de variables (`LinkedRackDesign`). Por eso el smoke añade un borrador de Push Back.

```text
Candidate SHA:         4ba802c285fd0729cc29e999c81abe9d7a52e986
Arbol limpio:          SI (0 cambios al empezar y al terminar cada suite)
SDK resuelto:          8.0.423 (%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe)
Core Full local:       PASS  23094 superadas, 0 fallos, 403 omitidas, 23497 total (10:33:14-10:50:11 UTC-6, 15 m 22 s)
UI Full local:         PASS  4048 superadas, 0 fallos, 34 omitidas, 4082 total (10:33:13-10:50:40 UTC-6, 17 m 6 s)
Debug UI build:        PASS  0 errores, 0 avisos
Debug Plugin build:    PASS  0 errores, 0 avisos
CI exact SHA:          GREEN run 50650422826, event=push, head_sha=4ba802c28, todos los jobs success; mismos totales
Cobertura:             run 50651067620, workflow_dispatch; measured-sha=4ba802c28; 87075/94070 lineas, 42436/52798 ramas
Owner validation:      APROBADA sobre 07bbbbfe8 y aceptada por el Owner para este Candidato (§12 y decisiones §12)
```

Full corre con `--filter "Category!=Legacy"`, como pide el `main` nuevo (ADR-0084): por eso los totales bajan respecto a los de §11, sin que falte ninguna
prueba de I-80. DLL: `D:\i80-ov3\RackCad.Plugin.dll`, `ProductVersion
1.0.0+4ba802c285fd0729cc29e999c81abe9d7a52e986`, SHA-256 `0ECD1BDE626F4FF75E8709C6A2D489F7322E14CB210A73C216E50C7B948F6EFE`.

**Smoke técnico en AutoCAD 2025 con ese DLL,** en una instancia propia y con los dos monitores del Owner (laptop al 125 % y principal al 100 %): **250
comprobaciones, ninguna mal** (hasta las 10:54 UTC-6). La acción más lenta tardó 298 ms. Es la corrida de dos monitores de §11.1 entera, con los mismos
resultados, más un borrador de Push Back con cambios: sigue el mismo tras mover la ventana y tras ir a otro dibujo y volver. No se repitieron la corrida con la
laptop sola ni los reinicios de AutoCAD: el producto de I-80 es igual, archivo por archivo, al de `07bbbbfe8`. El perfil de AutoCAD del Owner no cambió.

| ID | Estado |
|---|---|
| READY-01 | cumplido: Freeze congelado en `ef943fbc1`, A-1, A-2 y A-3 versionadas; sin diferimientos |
| READY-02 | cumplido: la orden del Owner y los documentos de producto, versionados antes del Candidato |
| READY-03 | cumplido: sin REQUIRED abierto del Architect ni del revisor independiente |
| READY-04 | cumplido: `main` unido a la rama; `origin/main` sin commits nuevos (fetch antes del cierre) |
| READY-05 | cumplido: las suites y la CI de arriba, sobre el SHA exacto |
| READY-06 | cumplido: Architect `CONFORMING`, revisor independiente `CONFORME` y Coordinator `CONFORMING` sobre `4ba802c28` |
| READY-07 | cumplido: árbol limpio y sin cambio de producto pendiente |
| READY-08 | cumplido por excepción del Owner: OV-01 a OV-08 se hicieron sobre `07bbbbfe8`, no sobre este SHA, y el Owner los aceptó para esta unión; ninguno retirado |
| READY-09 | cumplido: los blobs de Freeze, A-1, A-2 y A-3 son los acordados (`4609cfe9b`, `d877aedbe`, `5abc85893`, `8cf1e1489`) |

### 13.1 Desviaciones

1. **Owner Validation no repetida** sobre este Candidato (AGENTS.md, «Validación del dueño»; WORKFLOW §4.5.3 y §6; INITIATIVE_LIFECYCLE §8), por decisión del
   Owner. Cubre solo la unión con `main` `036969902`: cualquier otro avance de `main` se le pregunta.
2. **Merge en vez de rebase** al tomar `main`, por la misma orden: la rama está publicada y el encargo prohíbe forzar la subida.

### 13.2 Métricas (INITIATIVE_LIFECYCLE §11)

| Métrica | Valor |
|---|---|
| Arquetipo inicial / final y disparadores | EXTENSION / EXTENSION; sin materialidad |
| Rondas de Discovery y EXP | 1; sin EXP |
| Rondas Architect y modo | Diseño del Freeze y de las tres enmiendas, y código en cada vuelta (§6, §10.4 y esta sección). Un agente que no escribió el código |
| Gates totales / verificables | 1 / 1 |
| Full locales | Core: 3, una por Candidato. UI: 3, una por Candidato, más un intento atascado en el segundo (§11) |
| Intentos de Candidato e invalidaciones | 3: `84a670f38`, que no pasó OV-02; `07bbbbfe8`, validado por el Owner; y `4ba802c28`, que une `main` |
| Intentos de CI y rojos no leídos | 17 corridas de push hasta el Candidato; 1 roja (`2c90fea0f`), leída y corregida |
| Rondas del Owner | 2 de producto. La primera encontró que «Maximizar» no llenaba la laptop; la segunda, sin hallazgos |
| Desviaciones | Las de §13.1 |
| Invalidaciones de Freeze | 0; tres enmiendas (A-1, A-2 y A-3) |
| Hallazgos escapados después del merge | UNKNOWN al cerrar |
| Duración activa del Owner | UNKNOWN (no declarada) |

El cierre, su CI, el merge en `main`, su CI y la cobertura del Candidato se registran en el tag `integration/I-80` (WORKFLOW §11.6).
