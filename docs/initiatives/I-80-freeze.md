# I-80 — Freeze: posición, tamaño y monitores de la ventana RackCad

Frozen: NO (versión 2, en revisión)

Unit: `I-80`. Workflow: V2. Archetype: EXTENSION. Rama `feature/i80-gestion-multimonitor-rackcad`, base `a2be103d0`.
Contrato: [I-80-gestion-multimonitor-rackcad.md](I-80-gestion-multimonitor-rackcad.md). Decisiones: [decisions/I-80.md](../automation/decisions/I-80.md).
Discovery y mediciones en AutoCAD 2025: [evidencia](../automation/evidence/I-80-evidence.md) §2 a §4.

Una vez congelado es inmutable; todo cambio posterior es una enmienda `A-n` en el registro de decisiones.

## 1. Autoridad

- `WorkspacePaletteHost` sigue siendo el único que nombra `PaletteSet`. Se conservan la paleta, su GUID y lo que AutoCAD guarda de ella. RackCad no
  guarda la geometría en ningún archivo.
- Las reglas de colocación son de Application (`VentanaRackCad`), puras y en píxeles de pantalla, sin AutoCAD ni WPF.
- El anfitrión solo lee la paleta y ejecuta tres gestos para el menú: salir del acoplamiento, colocar y acoplar. `Show()` sigue siendo suyo.
- El menú y la recuperación al mostrar usan la misma lectura y la misma forma de colocar.
- La interfaz solo muestra el estado y pide acciones.

| Pieza | Lugar | Hace |
|---|---|---|
| `RackCadPaletteLayout` | Application, pura | Monitores y sus nombres, monitor de un rectángulo, mover, maximizar, mitades, centrar, restablecer, marco exterior |
| `RackCadPlacementController` | Application | Qué acción se puede y por qué no; plan de cada acción; memoria de la geometría normal |
| `IRackCadPaletteSurface` | Application, contrato | Lectura y gestos de la paleta; la implementan el anfitrión y el doble de las pruebas |
| `RackCadPalettePlacement.KeepOnScreen` | Application, pura | Recuperación al mostrar (H175) |
| `RackCadPlacementMenu` | UI | Botón y panel «Posición y tamaño» |

## 2. Comportamiento observable

Un botón con icono en la cabecera, «Posición y tamaño», siempre visible aunque la ventana esté en su ancho mínimo. Abre y cierra un panel **en línea**
bajo la cabecera (no un `Popup`: cae desplazado con monitores de distinta escala, UT-S01), por encima de la página, que no se vuelve a acomodar. Se
cierra con el botón, con Esc si el teclado está en el panel o en el botón, con un clic en el resto de la ventana y al **cumplirse** una acción. Si la
acción no se cumple, queda abierto y lo dice. El estado se lee al abrirlo y otra vez al ejecutar.

| ID | Acción | Regla |
|---|---|---|
| A-01 | Mover a «Monitor n» | Conserva el tamaño si cabe y, si no, lo ajusta al área útil. Conserva la posición relativa dentro del monitor. Maximizada o a media pantalla, sigue así en el destino. Desde acoplada, va con su geometría normal. |
| A-02 | Mover al siguiente monitor | A-01 al siguiente en orden, y del último al primero. |
| A-03 | Maximizar | Toda el área útil del monitor actual, sin tapar la barra de tareas. Sigue siendo la misma paleta, con su barra de título. |
| A-04 | Restaurar tamaño anterior | Vuelve a la geometría normal. Si ese sitio ya no se alcanza, la lleva a uno visible. Si se movió maximizada a otro monitor, vuelve a su tamaño **en ese monitor**. Acoplada, es lo mismo que desacoplar. |
| A-05 | Mitad izquierda / Mitad derecha | Media área útil del monitor **donde está la ventana**, sin mirar dónde está AutoCAD. |
| A-06 | Centrar en pantalla | En su monitor, con el tamaño que tiene. Acoplada o maximizada, con el tamaño normal. |
| A-07 | Acoplar a la izquierda / derecha de AutoCAD | La acopla al marco de AutoCAD. Maximizada o a media pantalla, recupera antes su tamaño normal, para no tapar el dibujo. |
| A-08 | Desacoplar | Vuelve a flotar en su geometría normal. |
| A-09 | Restablecer posición y tamaño | Flotando, centrada en el monitor donde está, con el tamaño inicial (600×600 por la escala), y olvida la geometría normal. |

Reglas comunes:

- **Monitores.** Se leen cada vez. Se numeran de izquierda a derecha y de arriba abajo. El nombre dice su número, cuál es el principal, hacia dónde
  queda y en cuál está la ventana. No lleva resolución: dentro de AutoCAD, Windows da una resolución escalada (un 1920×1080 al 125 % se lee
  1536×864) y sería un dato falso. El monitor actual es el que tiene más superficie de la ventana o, si no toca ninguno, el más cercano.
- **Acciones que no aplican** se ven deshabilitadas, con el motivo: A-01 y A-02 con un solo monitor; A-01 hacia el monitor donde la ventana ya está
  entera; A-04 sin nada que restaurar; A-08 si flota. Si el monitor elegido desaparece entre abrir el panel y pulsar, no se mueve nada y se dice.
- **Geometría normal.** Se recuerda en memoria, por proceso. La guardan A-03, A-05 y A-07 antes de actuar, solo si la ventana flota y **no** está ya
  maximizada ni a media pantalla. Eso se reconoce por su geometría o porque sigue como AutoCAD la dejó al maximizarla, así que maximizar dos veces no
  la pierde, tampoco tras reiniciar ni si cambia la barra de tareas. Al salir de acoplada sin geometría recordada, la normal es el tamaño flotante
  que da AutoCAD, centrado en su monitor (o el inicial, si ese tamaño llena el monitor). Volver a la normal la **gasta**: lo que el usuario haga
  después a mano es lo que cuenta. Maximizada tras reiniciar no hay normal: A-04 queda deshabilitada, y A-06, A-07 y A-08 usan el tamaño inicial.
- **Desde acoplada**, toda acción flotante la desacopla primero. «Acoplada» incluye la paleta anclada, que es lo que AutoCAD hace con «Auto-hide».
- **`LOCKUI`.** AutoCAD no frena a un programa que mueve una ventana bloqueada, así que RackCad la lee y la respeta. El bit 8 bloquea lo flotante y
  el bit 2 lo acoplado. Una acción exige libres los estados de salida y de llegada. Bloqueada, se ve deshabilitada con el motivo. Si no se puede
  leer, no se mueve nada y se dice. RackCad nunca escribe esa variable.
- **«Allow Docking»** apagado en la paleta: acoplar se ve deshabilitado con el motivo.
- **Fallos.** Si AutoCAD rechaza una acción, o deja la ventana en otro sitio o con otro tamaño, se dice en el panel, que sigue abierto. Si quedó
  flotando fuera de alcance, se trae con la regla de §3. Un fallo nunca sale de la ventana.

## 3. H175: recuperar al mostrar

`Show()` sigue haciendo lo mismo: muestra y, si flota, comprueba. Cambia la regla, porque la barra de título de una paleta es **vertical**, a la
izquierda o a la derecha según diga la propia paleta (`TitleBarLocation`, solo lectura). La ventana se queda donde está si se cumple **todo**:

1. su barra de título se alcanza: se ve al menos 120 de su largo, con todo su ancho salvo el borde;
2. se ve un trozo utilizable: el tamaño mínimo 300×320, o el suyo si es menor;
3. no excede a su monitor, cuando solo está en uno. Compartida entre varios puede ser mayor que cada uno.

«Se ve» se mide sobre la **unión** de las áreas útiles, sin contar dos veces lo que se solape. El hueco que Windows deja entre dos monitores
contiguos de distinta escala cuenta como visible: en este equipo el secundario acaba en -384 para AutoCAD, y en la mesa toca al principal.

Si no se cumple, se recupera como hasta ahora: si excede al único monitor que toca, se recorta dentro de él; si no, va al principal, a 80 de la
esquina y recortada si hace falta.

Una paleta anclada no se toca. Una enrollada por «Auto-hide» se desenrolla antes de medirla, porque enrollada da una esquina falsa aunque su tamaño
cuadre; desenrollada, la lectura es buena en el acto (evidencia §4). Si la lectura no cuadra con el marco de una paleta, no se decide nada sobre ella.
La recuperación no depende de `LOCKUI`: evita perder la ventana.

Se invierten dos casos fijados por `RackCadShortcutTests`: `(-450,10,600,600)` con el monitor a la derecha se recupera (se veían 150 de 600), y
`(100,-20,600,600)` se queda (su barra está a mano).

## 4. Invariantes

| ID | Invariante |
|---|---|
| I-01 | Un `PaletteSet`, el mismo GUID, las mismas tres suscripciones y `DockEnabled` izquierda y derecha. |
| I-02 | Sin temporizadores, hilos, trabajo diferido, P/Invoke, ganchos, registro ni archivos. Nada **nuevo** reacciona a mover o redimensionar a mano (la lista lateral ya se ocultaba sola por debajo de 520). |
| I-03 | `LOCKUI` y las demás variables del sistema no se escriben. |
| I-04 | Ninguna acción cierra, reconstruye ni recarga un editor, ni toca borradores, selección o dibujo. |
| I-05 | `PaletteSet.Location` solo se escribe. Su lectura es defectuosa en AutoCAD 2025. |
| I-06 | Application y UI no nombran AutoCAD, y Application no nombra WPF. |
| I-07 | El constructor de `RackCadWindowViewModel`, los editores y el editor clásico no cambian. |

## 5. No-objetivos

Ventana WPF independiente, sustituir `PaletteSet`, AutoCAD 2027 y .NET 10, barra de título propia, Snap Layouts, marco de redimensionamiento propio,
perfiles por monitor, persistencia propia de la geometría, rediseño de la ventana y cambios en los editores (ID79, diferido). Sin atajos ni órdenes
nuevas.

## 6. Obligaciones: criterio → prueba

Clases: **U** unitaria, **W** interfaz automatizada, **S** simulación multimonitor (unitaria con monitores inventados), **A** física en AutoCAD 2025
(smoke técnico y Owner Validation). Un caso con solo U, W o S no se declara validado físicamente. **RED** es el cambio del producto que debe poner en
rojo su prueba; donde dice «base», ya falla con la regla de `a2be103d0`.

| Criterio | Pruebas | RED esperado | Clases |
|---|---|---|---|
| 1 Un solo monitor | Mover y siguiente deshabilitados con motivo; lo demás funciona | No mirar cuántos monitores hay | U, W, A |
| 2 Mover entre monitores | Directo y siguiente, con vuelta al primero | Quitar la vuelta | S, A |
| 3 Coordenadas negativas | Monitor a la izquierda y arriba | Recortar a cero | S, A |
| 4 Escalas DPI distintas | Tamaños inicial y mínimo por la escala; el hueco virtual entre monitores | No escalar; no contar el hueco | S, A |
| 5 Vertical y tamaños distintos | Ajuste al mover a 1080×1920 y a uno menor | No ajustar al área útil | S (no hay monitor vertical aquí) |
| 6 y 7 Maximizar, repetir y restaurar | Una y tres veces; movida maximizada; arrastrada a mano; memoria vacía; barra de tareas cambiada | Guardar como normal la ya maximizada | U, A |
| 8 Mitades | Área útil con la barra de tareas en cada borde; ancho impar; mínimo | Usar el monitor entero | U, A |
| 9 Centrar | Flotando, maximizada y acoplada | Usar el tamaño maximizado | U, A |
| 10 Acoplar y desacoplar | También anclada, y la acción flotante desde acoplada; la normal se gasta | No desacoplar antes de colocar; no gastar la normal | U, A |
| 11 Desconectar un monitor | Restaurar y mostrar con el monitor quitado | Restaurar sin comprobar | S (no se cambia la configuración del Owner) |
| 12 y 13 Reabrir y reiniciar | Cerrar, reabrir y reiniciar AutoCAD en el segundo monitor y a caballo | — (la persistencia es de AutoCAD) | A |
| 14 Borrador con cambios | El mismo editor, con sus cambios y su pestaña, tras todas las acciones; y la ventana se sigue actualizando tras desacoplar | — (se comprueba la identidad del editor) | W, A |
| 15 Cambiar de dibujo | La ventana sigue a su dibujo después de moverla | — | A |
| 16 `LOCKUI` y preferencias | Bits 2 y 8 por estado; guarda de que solo se lee | No mirar el estado de salida | U, A |
| 17 Ventana estrecha | Botón entero y panel con desplazamiento en el tamaño mínimo | Poner el botón al final de la cabecera | W, A |
| 18 Binding y foco | Sin errores de enlace en ningún estado; Esc | Enlazar un motivo nulo | W, A |
| H175 | La tabla de la evidencia §3, las distribuciones a caballo y el hueco virtual | base | U, S, A |
| Fallos | AutoCAD no la coloca, la deja fuera o con otro tamaño, o lanza | Dar por hecha la acción sin comprobar | U, W |
| Enrollada y anclada | La lectura falsa no se usa; con «Auto-hide» real | Medir sin desenrollar | U, A |
| I-01 a I-06 | Guardas de fuente, reapuntadas con la misma dureza | Escribir la geometría en otro método | U |
| I-07 | El diff de la unidad, en la conformidad | — | revisión |

Las guardas que cambian son las que fijan **dónde** se escribe la geometría de la paleta. Pasan de un par de métodos a una tabla exacta: miembro,
método y número de veces. Las demás prohibiciones quedan como están. El encargo del Owner pide estas acciones, y es la autorización para reapuntarlas.

## 7. Owner Validation

Con el DLL Debug del Candidato y una guía breve. Aprueba el Owner. Todas son de la unidad `I-80`.

| ID | Escenario |
|---|---|
| OV-01 | Abrir el menú; mover a cada monitor y al siguiente, flotando y maximizada |
| OV-02 | Maximizar dos veces y restaurar |
| OV-03 | Mitad izquierda, mitad derecha y centrar |
| OV-04 | Acoplar a la izquierda y a la derecha, desacoplar, y maximizar desde acoplada |
| OV-05 | Dejar la ventana casi fuera de la pantalla, cerrarla y pedir `RACKCAD`; y dejarla a caballo entre los dos monitores y hacer lo mismo (H175) |
| OV-06 | Con un borrador con cambios abierto, recorrer las acciones y cambiar de dibujo |
| OV-07 | Cerrar AutoCAD con la ventana en el segundo monitor, abrirlo y pedir `RACKCAD` |
| OV-08 | Estrechar la ventana al mínimo, usar el menú y «Restablecer posición y tamaño» |
