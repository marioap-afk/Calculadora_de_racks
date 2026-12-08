# Cabecera estructural atornillada

Una cabecera **estructural atornillada** es una cabecera de poste de canal, con placas de celosía («placas M») soldadas al poste
y celosía de ángulo atornillada a esas placas. Convive con la cabecera **formada** de poste omega, que no cambia: la que describe
[generacion-cabecera-lateral.md](generacion-cabecera-lateral.md).

Existe como **cabecera suelta** («Cabecera N» en la lista del dibujo) y, desde I-72 A-6, como tipo de cabecera de un rack de
Selectivo, Dinámico o Push Back (§8). Se edita solo en la **ventana RackCad**, y el editor clásico no la abre
([ADR-0053](../adr/0053-cabecera-estructural-construccion-catalogo-y-frontera-de-persistencia.md),
[ADR-0054](../adr/0054-rack-con-cabeceras-estructurales-linea-de-esquema-y-entradas.md),
[ADR-0052](../adr/0052-editor-clasico-legacy-ventana-rackcad-soportada.md)).

Caso inicial: poste de canal CPS de 3 in, ángulo de 1-1/2 in, placa M de 5 × 5 in y placa base soldada de 3/8.

## 1. Cómo se arma

Lateral: X = fondo, Y = altura. El poste izquierdo va en X = 0 y el derecho, espejeado, en X = fondo.

| Pieza | Regla |
|---|---|
| Poste | Su largo es el **alto** de la cabecera, un dato que se escribe. No se deduce de la horizontal de arriba |
| Placa base | Su punto `MONTAJE_POSTE` cae sobre el origen del poste. Sus medidas son las de su bloque |
| Placa M | Una por poste en cada horizontal. Su origen va en `FIN_ALMA` del poste (donde termina el alma del canal) y a la elevación de la horizontal, que es el **borde inferior** de la placa |
| Travesaño | Del troquel 1 de la placa izquierda al troquel 1 de la placa derecha del mismo nivel |
| Diagonal | Del troquel 2 de la placa del poste de arranque al troquel 1 de la placa del poste opuesto, un nivel arriba |

- **Dirección de la diagonal.** «Auto» arranca el primer panel en el poste **derecho** y alterna. Una dirección escrita se
  respeta. La formada alterna al revés; cada construcción tiene su regla y no se mezclan.
- **Largo.** El bloque del ángulo recibe en `LONGITUD` la distancia **entre barrenos**. El largo de corte, que es el del BOM, es
  esa distancia más dos veces el **sobrante de extremo** del perfil (0.75 in en el ángulo de 1-1/2 in). Dibujo y BOM salen del
  mismo par de barrenos.
- **Lado.** El travesaño y la diagonal van en un lado de la placa: A, B o los dos. De estándar, travesaños en A y diagonales en B.
  «Ambos lados» son dos piezas físicas y así se cuentan.
- **Poste reforzado.** El refuerzo es un segundo canal espejeado contra el poste: los dos forman una caja. Dentro de la altura del
  refuerzo la placa M va en la cara plana del refuerzo; por encima, en el alma del poste.

### Elevaciones estándar

Con `a` = alto del poste y `h` = alto de la placa:

1. Ninguna placa sobresale del poste. Al ras se permite.
2. La primera placa va en el **inicio de la celosía** (8 in) y luego una cada 44 in mientras quepa entera.
3. Una placa de cierre con su borde superior 1 in bajo el tope: elevación `a − h − 1`.
4. Si entre la última del arreglo y la de cierre hay menos de `h`, no se pone cierre.
5. Si hay más de 24 in, entra una placa intermedia a la mitad de ese tramo, hacia abajo al múltiplo de 2 in.

| Alto | Elevaciones |
|---|---|
| 132 | 8, 52, 96, 110, 126 |
| 120 | 8, 52, 96, 114 |
| 104 | 8, 52, 96 |
| 100 | 8, 52, 72, 94 |

Los paneles de cierre no llevan diagonal.

## 2. Datos

Las filas las dicta el dueño; el código no las suple. Detalle de cada archivo en
[catalogos-y-plantillas.md](catalogos-y-plantillas.md).

| Archivo | Qué aporta |
|---|---|
| `secciones.csv` | Columna `construccion`: `ESTRUCTURAL` en el poste de canal y en el ángulo. Columna `sobranteExtremo` en el ángulo |
| `base-plates.csv` | Columna `construccion`: `ESTRUCTURAL` en la placa base soldada |
| `lattice-plates.csv` | Las placas de celosía, con su ancho, su alto y su espesor |
| `structural-header-templates.json` | Configuración de las plantillas: placas, perfiles de celosía, inicio, arreglo y dimensiones sugeridas |
| `connection-layout.csv` | Los puntos de cada pieza por vista (tabla de abajo) |
| `blocks.csv` | El bloque de cada pieza en LATERAL y en PLANTA |

Una pieza `ESTRUCTURAL` no aparece en los selectores de Selectivo, Dinámico, Push Back ni de la cabecera formada: va a listas
propias del catálogo.

Puntos que la regla exige. Si falta uno, la cabecera **no se resuelve**; nunca se dibuja en el origen por defecto.

| Pieza | LATERAL | PLANTA |
|---|---|---|
| Poste | `FIN_ALMA`; `FIN_PATIN` si hay refuerzo | `FIN_ALMA`; `FIN_PATIN` si hay refuerzo |
| Refuerzo | `FIN_PATIN` | `FIN_PATIN` |
| Placa M | `TROQUEL_CELOSIA_1`, `TROQUEL_CELOSIA_2` | `TROQUEL_CELOSIA`, con la misma X que los dos de LATERAL |
| Celosía | `CELOSIA` | `CELOSIA` |
| Placa base | `MONTAJE_POSTE` | `MONTAJE_POSTE` |

Una fila declarada en (0, 0) es válida. Un sobrante de extremo vacío no es cero: es un dato que falta.

## 3. En la ventana RackCad

Se crea con «Nuevo» › «Cabecera en esta ventana» y eligiendo **«Tipo de cabecera»: Estructural atornillada**. Una cabecera del
dibujo se abre con «Editar aquí».

| Pestaña | Con tipo estructural |
|---|---|
| Cabecera | «Tipo de cabecera». Plantillas y postes del tipo. «Peralte del poste» de solo lectura. «Calculado» suma «Placas M» |
| Alzado | Placas M en cada horizontal. «Lado» en panel y en horizontal. «Arreglo» con «Sin celosía» y «Diagonal simple». «Cantidad» fija en 1. «Punto de inicio» y «Punto de fin» de solo lectura |
| Postes y placas | «Placa de celosía». «Peralte de la placa» y «Punto de montaje» de solo lectura. Refuerzo y placa base del catálogo estructural |
| Avanzado | «Inicio de la celosía» en pulgadas |

Reglas del editor:

- **El alto no se recalcula.** Mover, añadir o quitar una horizontal no lo cambia. Escribir otro alto, otra plantilla u otro
  inicio de celosía genera las elevaciones de nuevo y avisa antes de lo que se pierde.
- **Operaciones que se rechazan.** «Elevación», «Desplazar», «Claro», «Agregar panel arriba», «Duplicar arriba» y «Dividir en
  dos» se rechazan si una placa quedaría por encima del tope o a menos de `h` de otra. El marco queda como estaba.
- **Claro mínimo:** el alto de la placa.
- **Cambio de tipo.** Genera la cabecera con el arreglo del tipo y su poste predeterminado. Conserva el alto, la profundidad y el
  nombre. Avisa antes.
- **«Comprobación»** muestra los motivos por los que la cabecera no se resuelve. Mientras haya uno, «Actualizar» e «Insertar»
  quedan bloqueados con ese motivo.
- **Nombre.** Una cabecera nueva sin nombre recibe «Cabecera N» al insertarse, igual que una formada.

En **Alzado** de una cabecera suelta, formada o estructural:

- Escribe el **Claro general** y elige **Aplicar claro general**. El arreglo se recalcula a la altura actual desde
  la primera horizontal. Los paneles regulares usan ese claro y el remate sigue la regla del tipo de cabecera.
- Para cambiar un tramo, selecciona un panel, escribe **Nuevo claro** y elige **Cambiar y recalcular arriba**.
  Los paneles inferiores se conservan. Arriba se usa el claro general y el número de paneles puede cambiar.
- Revisa la vista previa y elige **Aplicar recálculo** o **Cancelar**. El cambio se incorpora al borrador.
  **Actualizar** escribe las vistas. Si el panel solicitado no cabe a esa altura, el editor explica el motivo.

Dentro de un rack, el tipo lo elige el rack en «Rack → Lo esencial» y «Editar cabecera…» de un poste no muestra «Tipo de
cabecera» (§8).

## 4. Dibujo, BOM y fallo

El resolvedor devuelve la cabecera **entera** —lateral y planta— o una lista de motivos. No hay resultado parcial.

| Ruta | Qué pasa si no se resuelve |
|---|---|
| «Actualizar» e «Insertar vista…» | No se redibuja ni se inserta ninguna vista. El motivo sale en la línea de comandos |
| Cabecera nueva y vistas nuevas | La cola de vistas no coloca ninguna. El motivo sale en su diagnóstico |
| `RACKPROYECTAR` | La cabecera no se proyecta en ninguna vista |
| BOM de la cabecera y `RACKBOMTOTAL` | Una cabecera que no se resuelve **bloquea el total del dibujo**, con su motivo |

- `RACKEDITAR` sobre una cabecera estructural **avisa** de que se edita en la ventana RackCad y no abre el editor clásico.
- `RACKDUPLICAR` conserva la construcción de la copia.
- El BOM cuenta poste, refuerzo, placa base, placa de celosía (dos por nivel), horizontal y diagonal por largo de corte. La
  tornillería queda fuera: no tiene datos de catálogo.

No se admite: cantidad distinta de 1 en una horizontal; arreglos doble, en X, en K o personalizado; dos placas encimadas; una
placa por encima del tope; una placa a caballo del final del refuerzo. Para esta última el mensaje dice cómo salir: «modifica la
altura del refuerzo o el claro entre placas M».

## 5. Persistencia

Una cabecera estructural suelta viaja en una ranura propia del diseño guardado (`StructuralHeader`); `Header` no se escribe. Solo
la entrada de cabecera suelta la lee. Cualquier otra lectura de datos guardados la rechaza con su motivo, y una versión de RackCad
anterior a esta la ve como una cabecera no utilizable. Una cabecera formada se guarda con los mismos bytes que antes. Un rack de
cabeceras estructurales se guarda en la línea de esquema `3.0` (§8).

## 6. Dónde está en el código

| Qué | Dónde |
|---|---|
| Construcción y regla de dirección | `src/RackCad.Domain/RackFrames/FrameConstruction.cs`, `StructuralDiagonalRule.cs` |
| Reparto del catálogo | `src/RackCad.Application/Catalogs/CatalogConstructions.cs` |
| Plantillas | `src/RackCad.Application/RackFrames/StructuralHeaderTemplate.cs` |
| Elevaciones y fábrica | `RackFrameConfigurationFactory.TryComputeStructuralElevations`, `TryBuildStructural` |
| Resolvedor único (dibujo, BOM y editor) | `src/RackCad.Application/RackFrames/StructuralCabeceraResolver.cs` |
| Entrada de cabecera suelta | `src/RackCad.Application/RackFrames/LooseCabecera.cs` |
| BOM | `src/RackCad.Application/Bom/StructuralCabeceraBom.cs` |
| Frontera de persistencia | `src/RackCad.Application/Persistence/RackProjectStore.cs`, `RackFrameProjectDocument.cs` |
| Editor (borrador) | `src/RackCad.Application/VentanaRackCad/CabeceraDraftEditor.cs` |
| Editor (pantalla) | `src/RackCad.UI/VentanaRackCad/CabeceraEditorViewModel.cs`, `CabeceraEditorView.xaml` |
| Dibujo y canal de fallo | `StructuralCabeceraDraw` en `src/RackCad.Plugin/Drawing/LateralHeaderDrawService.cs`; `RackCabeceraCommands.Door.cs` |
| Aviso de `RACKEDITAR` | `src/RackCad.Plugin/KindHandlers/CabeceraKindHandler.cs` |

Los constructores de la formada (`LateralHeaderLayoutBuilder`, `PlantaHeaderLayoutBuilder`, `BomBuilder.Build`) no eligen por
construcción: si reciben una estructural, fallan con su motivo. Quien elige son las entradas de la cabecera suelta.

Pruebas: `tests/RackCad.Tests/Structural*.cs`, `tests/RackCad.Tests/Workspace/StructuralCabeceraDrawingGuardTests.cs` y
`tests/RackCad.UI.Tests/Workspace/StructuralCabeceraEditorUiTests.cs`.

## 7. Validación en AutoCAD

Escenarios en [validacion-manual-autocad.md](validacion-manual-autocad.md) §5.6: los de la cabecera suelta y OV-12…OV-15 de los
sistemas.

## 8. En Selectivo, Dinámico y Push Back

Desde I-72 A-6, un rack de Selectivo, Dinámico o Push Back puede ser de cabeceras estructurales atornilladas
([ADR-0054](../adr/0054-rack-con-cabeceras-estructurales-linea-de-esquema-y-entradas.md)). Se elige y se edita en la ventana
RackCad.

**Elegirlo.** En «Rack → Lo esencial» están juntos «Tipo de cabecera» y «Poste». Con «Estructural atornillada», «Poste» ofrece los
canales CPS de 3 y 4 in, y el peralte se lee del perfil. Mientras el rack está abierto, cada tipo recuerda su poste y su
peralte: al volver a un tipo, el rack los recupera; sin nada recordado toma el poste predeterminado del tipo. La barra de estado
dice qué poste y qué peralte toma el rack tras cada cambio.

**Un solo tipo por rack.**

- Todas las cabeceras de un rack son del mismo tipo, también las personalizadas. Ningún editor ofrece un tipo por línea, por
  cabecera ni por poste, y «Editar cabecera…» no muestra «Tipo de cabecera».
- Si el rack tiene cabeceras personalizadas, el cambio de tipo se rechaza con un motivo que dice qué hacer: devolverlas a la
  calculada o usar «Restaurar layout…».
- El separador une postes del mismo tipo: formado con formado o CPS con CPS.

**Qué cambia en el rack.**

| Pieza | En un rack estructural |
|---|---|
| Larguero (Selectivo) | Se propone el larguero de troquel redondo, que se atornilla al CPS. Otro larguero elegido a mano se rechaza con «Frente n: el larguero … no conecta con el poste estructural», y el rack no se actualiza ni se inserta. Al volver a formada, la celda recupera el predeterminado y conserva el elegido a mano |
| Separador | Lista estructural propia, de cinta calibre 14. En planta toma el peralte menor de los dos postes (3/3, 4/4, 3/4 y 4/3 in dan 3, 4, 3 y 3 in); en el corte lateral, su origen va en el troquel del poste |
| Poste reforzado y poste derivado | Dos canales CPS en caja sobre una placa base. En el poste derivado, el primario termina en el límite del módulo y el refuerzo arranca ahí, espejado. Los largueros intermedios, y en el Push Back el de salida de una cama, van en el origen del canal primario |
| Medio frente (Selectivo) | La frontal dibuja el poste intermedio estructural. No se coloca la cabecera a la que no llega ningún larguero |
| Troquel de arriba | Una horizontal puede llevar travesaños también en el troquel de arriba de su placa M, hasta cuatro por horizontal |
| Topes | Va el **poste tope** (`POSTE_3_1_5_8_TOPE`), anclado por su punto `TROQUEL_ESTRUCTURAL` en el `TROQUEL` del CPS, en el corte lateral, la planta y la frontal. En el Selectivo es la variante que se elige; en el Push Back es el tipo por defecto del tope posterior. El larguero tope no va en un CPS: si estaba elegido se conserva, no se dibuja ni se cuenta, y la ventana dice cuál elegir |
| Guía de entrada y desviador | En el troquel del larguero del CPS |
| Placa base soldada | Su origen está en la cara de abajo, el suelo. Su `MONTAJE_POSTE` es (0, 0.375) en la frontal y el lateral, y (0, 0) en la planta: el poste arranca en Y 0 y la placa queda debajo, como la formada. La bota, el protector lateral y la defensa apoyan en el suelo |

**Dibujos y biblioteca.**

- RackCad solo trae de la biblioteca de bloques los que faltan en el dibujo. Un dibujo que ya tiene un bloque viejo, por ejemplo
  la placa soldada antes de I-72 A-17, lo conserva. Para verlo nuevo, dibuja en un dibujo sin ese bloque.
- Un rack con cabeceras estructurales se guarda en la línea de esquema `3.0`. Una versión anterior de RackCad lo rechaza con su
  motivo; nunca lo lee como formado.
- La biblioteca de diseños no guarda ni carga un rack estructural: ese rack vive en el dibujo.
- `RACKEDITAR` sobre un rack estructural escribe un aviso que remite a la ventana RackCad y no abre el editor clásico. Sobre un
  rack formado abre como siempre.

**Qué no hace todavía.** Lo que el Owner dejó para después, como la posición de la bota a lo largo de un poste CPS y las alturas
del desviador en un canal, está en [ideas-futuras.md](../ideas-futuras.md), en la sección de I-72.

| Qué | Dónde |
|---|---|
| Un solo tipo por rack | `src/RackCad.Application/Systems/Shared/RackHeaderType.cs` |
| Reglas por tipo (puntos del poste, paso del troquel, tope, larguero de salida) | `src/RackCad.Application/RackFrames/HeaderConstructionRules.cs` |
| Cabecera del sistema en la frontal | `src/RackCad.Application/RackFrames/SystemCabecera.cs` |
| Larguero del Selectivo | `src/RackCad.Application/Systems/Selective/SelectiveStructuralBeams.cs` |
| Poste derivado | `src/RackCad.Application/Systems/Dynamic/DynamicDerivedPostGeometry.cs` |
| Larguero de salida del Push Back | `src/RackCad.Application/Systems/PushBack/PushBackHighEndBeamGeometry.cs` |
| Topes | `src/RackCad.Application/Systems/Selective/SelectiveTopePlan.cs`, `src/RackCad.Application/Systems/PushBack/PushBackRearTopeBuilder.cs` |

Pruebas: `tests/RackCad.Tests/Structural*.cs` y `tests/RackCad.UI.Tests/Workspace/Structural*.cs`.
