# I-80 — Freeze: posición, tamaño y monitores de la ventana RackCad

Frozen: NO (versión 1, en revisión)

Unit: `I-80`. Workflow: V2. Archetype: EXTENSION. Rama `feature/i80-gestion-multimonitor-rackcad`, base `a2be103d0`.
Contrato: [I-80-gestion-multimonitor-rackcad.md](I-80-gestion-multimonitor-rackcad.md). Decisiones: [decisions/I-80.md](../automation/decisions/I-80.md).
Discovery y mediciones en AutoCAD 2025: [evidencia](../automation/evidence/I-80-evidence.md) §2 a §4.

Una vez congelado es inmutable; todo cambio posterior es una enmienda `A-n` en el registro de decisiones.

## 1. Autoridad

- `WorkspacePaletteHost` sigue siendo el único que nombra `PaletteSet`. Se conservan la paleta, su GUID y lo que AutoCAD guarda de ella. RackCad no
  guarda la geometría en ningún archivo.
- Las reglas de colocación son de Application (`VentanaRackCad`), puras y en píxeles de pantalla, sin AutoCAD ni WPF.
- El anfitrión solo lee la paleta y ejecuta cuatro gestos: salir del acoplamiento, colocar, acoplar y mostrar.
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
bajo la cabecera (no un `Popup`: cae desplazado con monitores de distinta escala, UT-S01). Se cierra con el botón, con Esc o al hacer una acción.
El estado se lee al abrirlo y otra vez al ejecutar.

| ID | Acción | Regla |
|---|---|---|
| A-01 | Mover a «Monitor n» | Conserva el tamaño si cabe y, si no, lo ajusta al área útil. Conserva la posición relativa dentro del monitor. Maximizada o a media pantalla, sigue así en el destino. |
| A-02 | Mover al siguiente monitor | A-01 al siguiente en orden, y del último al primero. |
| A-03 | Maximizar | Toda el área útil del monitor actual, sin tapar la barra de tareas. Sigue siendo la misma paleta, con su barra de título. |
| A-04 | Restaurar tamaño anterior | Vuelve a la última geometría normal. Si ese sitio ya no existe, la lleva a un sitio visible. |
| A-05 | Mitad izquierda / Mitad derecha | Media área útil del monitor **donde está la ventana**, sin mirar dónde está AutoCAD. |
| A-06 | Centrar en pantalla | En su monitor, con el tamaño que tiene. Acoplada o maximizada, con el tamaño normal. |
| A-07 | Acoplar a la izquierda / derecha de AutoCAD | La acopla al marco de AutoCAD. Maximizada o a media pantalla, recupera antes su tamaño normal, para no tapar el dibujo. |
| A-08 | Desacoplar | Vuelve a flotar en su geometría normal, o centrada en su monitor con el tamaño que dé AutoCAD. |
| A-09 | Restablecer posición y tamaño | Flotando, centrada en el monitor donde está, con el tamaño inicial (600×600 por la escala), y olvida la geometría normal. |

Reglas comunes:

- **Monitores.** Se leen cada vez. Se numeran de izquierda a derecha y de arriba abajo. El nombre dice su número, cuál es el principal, hacia dónde
  queda y en cuál está la ventana. No lleva resolución: dentro de AutoCAD, Windows da una resolución escalada (un 1920×1080 al 125 % se lee
  1536×864) y sería un dato falso. El monitor actual es el que tiene más superficie de la ventana o, si no toca ninguno, el más cercano.
- **Con un solo monitor**, A-01 y A-02 se ven deshabilitadas, con el motivo.
- **Geometría normal.** Se recuerda en memoria, por proceso. La guardan A-03, A-05 y A-07 antes de actuar, solo si la ventana flota y **no** está ya
  maximizada ni a media pantalla; eso se reconoce por su geometría, no por una marca. Por eso maximizar dos veces no la pierde, tampoco tras
  reiniciar. Sin geometría recordada, A-04 se ve deshabilitada, con el motivo.
- **Desde acoplada**, toda acción flotante la desacopla primero. «Acoplada» incluye la paleta anclada, que es lo que AutoCAD hace con «Auto-hide».
- **`LOCKUI`.** AutoCAD no frena a un programa que mueve una ventana bloqueada, así que RackCad la lee y la respeta. El bit 8 bloquea lo flotante y
  el bit 2 lo acoplado. Una acción exige libres los estados de salida y de llegada. Bloqueada, se ve deshabilitada con el motivo. RackCad nunca
  escribe esa variable.
- **«Allow Docking»** apagado en la paleta: acoplar se ve deshabilitado con el motivo.
- **Fallos.** Si AutoCAD rechaza una acción o deja la ventana en otro sitio, se dice en el panel. Un fallo nunca sale de la ventana.

## 3. H175: recuperar al mostrar

`Show()` sigue haciendo lo mismo: muestra y, si flota, comprueba. Cambia la regla, porque la barra de título de una paleta es **vertical**. La ventana
se queda donde está si:

1. se ve entera (99 % o más) sumando todos los monitores, aunque sea más grande que cualquiera de ellos; o
2. su barra de título se ve al menos 120 de largo, **y** en algún monitor se ve un trozo utilizable (el tamaño mínimo 300×320, o el suyo si es menor),
   **y** no excede a su monitor cuando solo toca uno.

Si no, se recupera como hasta ahora: si excede al único monitor que toca, se recorta dentro de él; si no, va al principal, a 80 de la esquina y
recortada si hace falta. Una paleta anclada no se toca, y una enrollada se desenrolla antes de medirla: enrollada, AutoCAD da una esquina falsa. La
recuperación no depende de `LOCKUI`: evita perder la ventana.

## 4. Invariantes

| ID | Invariante |
|---|---|
| I-01 | Un `PaletteSet`, el mismo GUID, las mismas tres suscripciones y `DockEnabled` izquierda y derecha. |
| I-02 | Sin temporizadores, hilos, trabajo diferido, P/Invoke, ganchos, registro ni archivos. Nada reacciona a mover o redimensionar a mano. |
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
(smoke técnico y Owner Validation). Un caso con solo U, W o S no se declara validado físicamente.

| Criterio | Pruebas | Clases |
|---|---|---|
| 1 Un solo monitor | Mover y siguiente deshabilitados con motivo; lo demás funciona | U, W |
| 2 Mover entre monitores | Directo y siguiente, con vuelta al primero | S, A |
| 3 Coordenadas negativas | Monitor a la izquierda y arriba | S, A |
| 4 Escalas DPI distintas | Tamaños inicial y mínimo por la escala; áreas virtualizadas | S, A |
| 5 Vertical y tamaños distintos | Ajuste al mover a 1080×1920 y a uno menor | S (no hay monitor vertical aquí) |
| 6 y 7 Maximizar, repetir y restaurar | Una y tres veces; tras mover maximizada; tras arrastrar a mano; con la memoria vacía | U, A |
| 8 Mitades | Área útil con la barra de tareas en cada borde; ancho impar; mínimo | U, A |
| 9 Centrar | Flotando, maximizada y acoplada | U, A |
| 10 Acoplar y desacoplar | También anclada con «Auto-hide», y la acción flotante desde acoplada | U, A |
| 11 Desconectar un monitor | Restaurar y mostrar con el monitor quitado | S (no se cambia la configuración del Owner) |
| 12 y 13 Reabrir y reiniciar | Cerrar, reabrir y reiniciar AutoCAD en el segundo monitor y a caballo | A |
| 14 Borrador con cambios | El borrador sigue igual tras todas las acciones | W, A |
| 15 Cambiar de dibujo | La ventana sigue a su dibujo después de moverla | A |
| 16 `LOCKUI` y preferencias | Bits 2 y 8 por estado; guarda de que no se escribe | U, A |
| 17 Ventana estrecha | Botón y panel enteros y con desplazamiento a 300×320 | W, A |
| 18 Binding y foco | Sin errores de enlace; Esc devuelve el foco al botón | W |
| H175 | La tabla de la evidencia §3 y las distribuciones a caballo | U, S, A |
| I-01 a I-07 | Guardas de fuente, reapuntadas con la misma dureza | U |

Las guardas que cambian son las que fijan **dónde** se escribe la geometría de la paleta y la lista de lo que usa el anfitrión. Pasan a enumerar los
gestos nuevos; todas las demás prohibiciones quedan como están.

## 7. Owner Validation

Guía breve con el DLL Debug del Candidato: un caso por acción del menú, H175, reinicio, borrador abierto y cambio de dibujo. Aprueba el Owner.
