# I-81 — Freeze: RACKRENOMBRAR, renombrado secuencial de racks

Frozen: YES (versión 1, 2026-12-19)

Unit: `I-81`. Workflow: V2. Archetype: EXTENSION. Rama `feature/i81-rackrenombrar`, base `f765cdad3`.
Contrato: [I-81-rackrenombrar.md](I-81-rackrenombrar.md). Decisiones: [decisions/I-81.md](../automation/decisions/I-81.md).
Discovery: [evidencia](../automation/evidence/I-81-evidence.md) §2.

Una vez congelado es inmutable; todo cambio posterior es una enmienda `A-n` en el registro de decisiones. El commit de Freeze solo cambia la línea
`Frozen`.

## 1. Autoridad

- El nombre lógico es `RackEmbedDocument.Name`. La orden lo cambia; no crea otro dueño. `RackLogicalNameAllocator` no se usa ni se cambia.
- El sobre nuevo lo compone `RackEmbedComposer.Compose`, con su política de versión. Los nombres de bloque y el texto dibujado salen de
  `RackViewBaseName` y `BlockNaming`, los mismos que usa «Actualizar». Los fondos y las opciones de etiqueta salen del diseño **efectivo** de cada
  sistema, resuelto por su mecanismo de siempre.
- Que las vistas de un rack tengan el mismo diseño lo decide `RackSiblingDesigns` (AUTH-13). Esta unidad no reconcilia diseños.
- El plan es una función pura de tres cosas: lo leído del dibujo, los racks elegidos con su orden, y las opciones. La vista previa, la aplicación y la
  comprobación de que nada cambió usan **esa misma función**.

| Pieza | Lugar | Hace |
|---|---|---|
| Secuencia | Application, pura | Identificadores numéricos y alfabéticos; nombre completo |
| Orden | Application, pura | Clics, cuatro direcciones y manual, con desempates |
| Lectura | Application, pura | De las definiciones leídas a racks con su nombre, sistema, fondos y motivo de bloqueo |
| Plan | Application, pura | Nombre final de cada rack y cada escritura; avisos; firma |
| Aplicación | Application, sobre un contrato de dibujo | Releer, comparar con lo aprobado, escribir en orden y comprobar lo escrito |
| Dibujo | Plugin | Selección con orden de clics, lectura, transacción, escritura, refresco |
| Ventana | UI, arquetipo C de ADR-0029 | Opciones, tabla, avisos, Aplicar y Cancelar |

## 2. Comportamiento observable

### 2.1 Orden y ventana

`RACKRENOMBRAR`, sin atajo. Si ya hay algo seleccionado, lo usa; si no, pide la selección. Después abre una ventana modal, «Renombrar racks». Esc en la
primera selección termina sin cambios; Enter sin elegir nada abre la ventana vacía. En la ventana, «Seleccionar racks…» empieza de nuevo y «Agregar…»
suma a lo que hay; Esc en cualquiera de las dos vuelve a la ventana como estaba. «Cancelar», Esc y la X no escriben nada.

Opciones: criterio de orden, numeración (numérica o alfabética), identificador inicial, prefijo, sufijo, «Considerar fondos de Selectivo» y, en
«Opciones avanzadas», incremento, dígitos mínimos (solo numérica) y separador. Valores al abrir: numérica, inicio `1`, sin prefijo ni sufijo, fondos
desactivado, incremento 1, un dígito, separador « - ». El orden al abrir es el de los clics si todos los racks se eligieron de uno en uno y, si no, de
izquierda a derecha.

Tabla: incluir, Orden, Nombre actual, Sistema, Fondos, Nombre nuevo y Estado. Se puede quitar y devolver un rack y moverlo arriba o abajo. Moverlo
pone el criterio en «Manual». Un rack quitado sigue en la tabla, sin nombre nuevo y sin gastar identificadores; quitarlo no cambia el orden de los
demás. Cada cambio recalcula todo, sin leer el dibujo. Debajo: racks incluidos, identificadores usados, racks sin cambios, avisos y errores.
«Aplicar», cuando no se puede, se ve deshabilitado con el motivo.

### 2.2 Secuencia

- **Numérica.** Enteros desde 0. El primer identificador sale como se escribió: `001` sigue en `002`. Los dígitos mínimos, de 1 a 19, rellenan con
  ceros y nunca recortan (999 → 1000); valen el mayor entre los pedidos y los del inicio escrito.
- **Alfabética.** A…Z, AA…ZZ, AAA…, sin Ñ. El inicio se pasa a mayúsculas.
- **Incremento.** Entero de 1 en adelante, en las dos.
- **Límite.** El de un entero de 64 bits, en las dos. Una secuencia que lo pasa es un error; no da la vuelta.
- **Nombre** = prefijo + identificadores unidos por el separador + sufijo. Prefijo, sufijo y separador se respetan letra por letra, con sus espacios.
- **Errores**, que impiden aplicar: inicio vacío o no válido, incremento o dígitos no válidos, secuencia que pasa del límite, y saltos de línea u otros
  caracteres de control, que una etiqueta de una línea no puede dibujar. Nada se recorta ni se sustituye. El nombre lógico no tiene largo máximo.
- **Aviso** si el nombre empieza o termina con espacios: se guarda así, pero la etiqueta se dibuja sin ellos y los editores los quitan cuando vuelven a
  guardar el rack.

### 2.3 Fondos

Desactivado, cada rack usa un identificador. Activado, un Selectivo usa tantos como fondos tenga su diseño efectivo y los demás sistemas, uno. Todos
aparecen en el nombre, no solo los extremos. El incremento se aplica por identificador.

### 2.4 Qué es un rack y qué se bloquea

- Las referencias se agrupan por RackId, sin mirar mayúsculas. Vistas hermanas y copias enlazadas son una fila; copias independientes, filas
  distintas. Se renombran **todas** las definiciones de ese RackId del dibujo, elegidas o no, colocadas o no.
- Lo que no es un rack de RackCad, lo que viene de una referencia externa, un bloque sin identidad y lo elegido en espacio papel se ignoran y se
  cuentan en un aviso. Las definiciones que dependen de una referencia externa no se leen, no se escriben y no bloquean.
- **Un rack queda en error**, con su motivo, si:
  1. sus vistas declaran tipos distintos, ninguno, o uno que esta versión no conoce; o una de sus vistas no se reconoce, o dibuja una parte —un fondo,
     un poste, una estación, un lado— que su diseño efectivo ya no tiene. La orden no borra ni reasigna vistas: el motivo pide «Actualizar»;
  2. su diseño no se puede leer o una variable no le da valor;
  3. sus vistas no tienen el mismo diseño, o no se puede comprobar, según `RackSiblingDesigns`. Una diferencia que solo está en el nombre también
     bloquea cuando esa autoridad la toma por divergencia: la orden no reconcilia vistas ni cambia si el rack entra en el BOM. Si para ella son el mismo
     diseño y solo sus sobres dicen nombres distintos, el rack se puede renombrar, un aviso lo dice, «Nombre actual» es el primero que no esté vacío por
     orden de creación, y al terminar todas tienen el mismo;
  4. un dato suyo no se puede reescribir sin perder otro (por ejemplo, el nombre repetido dentro del diseño);
  5. una de sus vistas está colocada en una capa bloqueada, o lo está su etiqueta. El motivo dice cuál. Es la regla de ADR-0042 al redibujar;
  6. tiene trabajo sin escribir en la ventana RackCad (§2.9).
- **Nada se puede renombrar** mientras el dibujo tenga un bloque propio cuyos datos de RackCad existen y no se pueden leer, porque podría ser una vista
  de cualquiera de los racks. Cuenta como ilegible la entrada que existe vacía, la que no es un sobre válido y la que repite un miembro del sobre. Se
  dice qué bloque es. Es la regla de las propiedades personalizadas (ADR-0039 §8). Un bloque **sin** datos no cuenta, y uno legible sin RackId tampoco.
- Con un rack en error **incluido**, «Aplicar» no se puede. El usuario lo quita a mano o con «Quitar los que tienen error». Nunca se salta solo.

### 2.5 Orden

- **Clics.** El orden en que se eligió cada referencia, capturado mientras se elige. Un rack cuenta por su primer clic. Quitar una referencia de la
  selección borra su turno; volver a elegirla le da uno nuevo. Lo elegido con una ventana o antes de la orden no tiene orden de clic: ocupa el turno
  de esa ventana y dentro va de izquierda a derecha, con un aviso.
- **Direcciones.** El punto de una referencia es el centro de la caja de las piezas de su bloque, sin textos ni cotas (si no tiene otra cosa, con ellos),
  llevado al dibujo con su giro, escala y reflejo, y medido en el **SCP activo** al elegir. No se usa el punto de inserción. De izquierda a derecha y de
  derecha a izquierda, los empates van de arriba abajo; de arriba abajo y al revés, de izquierda a derecha.
- **Empates.** Los racks se ordenan por esa coordenada y se parten en filas donde el salto con el anterior es de 0.01 unidades del dibujo o más: 0,
  0.009 y 0.018 son una sola fila. Dentro de la fila se hace lo mismo con la otra coordenada. Lo que siga igual va por turno de clic y, si no lo hay,
  por orden de creación de la referencia. El resultado no depende de cómo AutoCAD enumere la selección.
- **Varias referencias de un rack.** Se usa una misma clase de vista para todos los de la tabla, incluidos o no: planta, si todos tienen una elegida;
  si no, frontal; si no, lateral; y si no hay ninguna común, la primera de esas que tenga cada rack, con un aviso. Entre varias de la misma clase
  cuenta la primera en la dirección elegida.

### 2.6 Nombres repetidos

No se exige que sean únicos. Se comparan, sin mirar mayúsculas ni espacios de los extremos, los nombres **finales** de todos los racks del dibujo: los
que cambian, los quitados y los que no están en la tabla. Si un nombre nuevo se repite, también entre dos racks que cambian, se avisa y se puede aplicar.

### 2.7 Qué se escribe

Para cada rack que cambia, en cada una de sus definiciones:

1. el sobre, con el nombre nuevo. Lo demás queda como lo deja `Compose` en cualquier escritura de hoy: RackId, vista, sección, propiedades y datos
   desconocidos iguales; la versión de un sobre sin ella o con una que no se entiende pasa a la actual, y una más nueva se conserva;
2. la copia interna del nombre, si el sistema la tiene (Selectivo, Cabecera, Cantilever). Se cambia **solo ese texto** dentro del JSON, o se añade si
   falta: el resto queda idéntico, carácter por carácter, también lo que esta versión no conoce. Se busca como lo lee su almacén, sin mirar mayúsculas;
   si está repetido, el rack queda en error. Después se vuelve a leer con su almacén para confirmar;
3. la etiqueta dibujada, si la opción está activa. Es el texto propio de la vista igual al que esa vista dibuja para el nombre de ahora —recortado y,
   en el frontal derecho, con su lado— y, cuando puede confundirse con un número o una letra de lado, también de la altura del nombre. Si hay
   **exactamente uno**, se cambia su texto y conserva su punto, su alineación, su capa y su altura. Si no hay ninguno, o hay varios, no se toca
   ninguno y se avisa. No se crean etiquetas;
4. el nombre de la definición, con la política de «Actualizar» para esa vista. Los choques se miran sobre el estado **final** del lote: se permiten
   intercambios y ciclos, con nombres temporales solo dentro de la transacción. Si dos definiciones quieren el mismo, lo tiene la primera en el orden de
   la tabla y, dentro de un rack, la creada antes. La que no lo consigue conserva el suyo, que entonces nadie más puede tomar. También lo conserva si el
   nuevo lo tiene un bloque ajeno al lote, solo cambia mayúsculas, queda vacío al limpiarlo o pasa de 255 caracteres, el máximo de AutoCAD. Se avisa y
   el nombre lógico cambia igual.

No se redibuja ni se reconstruye nada. Un rack está «sin cambios» si todos sus sobres y copias internas ya tienen el nombre final: no se toca.

### 2.8 Aplicar

**Cuándo dos planes son el mismo.** Cuando coinciden: el dibujo; las referencias elegidas y la definición de cada una; los racks en orden, incluidos o
no, con su nombre, sistema, fondos, motivo y nombre final; las opciones; y, de cada definición de los racks incluidos, su identidad, su nombre de
bloque, la huella de su sobre completo, su etiqueta, su número de referencias y el nombre de bloque que tendrá; además de avisos y errores.

1. Con el dibujo bloqueado y dentro de **una** transacción, se pregunta otra vez por el trabajo sin escribir de la ventana RackCad, se vuelve a leer
   todo y se calcula otra vez el plan. Si no es el mismo que se aprobó, no se escribe: la ventana enseña el plan nuevo, dice que el dibujo cambió y pide
   confirmar otra vez.
2. Si ningún nombre cambia, no se escribe nada.
3. Todos los sobres nuevos se componen antes de la primera escritura. Después se escribe el plan.
4. Antes de confirmar se relee cada definición escrita y se compara con el plan: sobre, etiqueta y nombre de bloque. Si algo no coincide, es un fallo.
5. Cualquier fallo deshace todo y se dice. Al confirmar, la orden es **un solo** `U`, y `REDO` la repite.
6. Después de confirmar se avisa a la ventana RackCad (§2.9) y se regenera la pantalla solo si cambió alguna etiqueta. Un fallo en este paso no deshace
   lo escrito.

### 2.9 La ventana RackCad

- **Trabajo sin escribir.** Un rack queda en error si en la ventana, en la sesión de **ese** dibujo, tiene un editor con cambios o escribiendo, o un
  borrador del editor integrado protegido, modificado, en conflicto, aplicándose, con resultado desconocido o con error. Si la consulta falla, también:
  no saber no es permiso. Un editor abierto sin cambios no bloquea. Otro dibujo con el mismo RackId no cuenta.
- **Después de aplicar.** La lista lateral de ese dibujo cambia los nombres al momento, también la que recuerda mientras se ve otro, y el título del
  rack abierto, con ellos. La orden no barre el dibujo otra vez para eso ni añade otro paso de `U`. Lo demás que leyó antes («BOM y lista de racks», «Almacén», «Plantillas», editores abiertos sin cambios) queda marcado
  como no vigente, con su acción de volver a leer, igual que tras cualquier orden ajena.

## 3. Compatibilidad

Sin esquema, campo ni registro nuevo. Un dibujo renombrado lo abre cualquier versión que ya abría el original. Un tipo de rack que se añada después queda
bloqueado hasta que se decida dónde guarda su nombre.

## 4. Invariantes

| ID | Invariante | Lo prueban |
|---|---|---|
| I-01 | La vista previa no escribe. Cancelar deja el dibujo igual. | N-25, OV-04 |
| I-02 | Lo escrito es exactamente el plan aprobado, o nada. | N-14, N-15, N-16, N-26 |
| I-03 | RackId, vista, sección, propiedades y datos desconocidos quedan iguales; la versión sigue la política de `Compose`. El diseño solo cambia en su nombre. | N-10, N-21 |
| I-04 | Referencias, posición, giro, escala, capa y geometría quedan iguales. | N-21, N-27 |
| I-05 | Variables, fórmulas, vínculos, plantillas y cantidades del BOM quedan iguales. | N-20, N-21, N-27 |
| I-06 | Todas las definiciones del RackId terminan con el mismo nombre lógico. | N-7, N-21 |
| I-07 | El motor y el plan no nombran AutoCAD ni WPF. | N-28 |
| I-08 | `SyncName`, `RackLogicalNameAllocator`, `RACKDUPLICAR`, `RACKLAYOUT`, los editores y el editor clásico no cambian. | N-28 |
| I-09 | Una lectura completa del dibujo por selección y otra al aplicar; ninguna por fila ni por cambio de opción. Aplicar relee además solo lo que escribió. | N-23 |

## 5. No-objetivos

ID81 del Excel; nombres automáticos al duplicar; plantillas de nombres y expresiones de texto; un nombre por fondo; orden en serpentina o por grupos;
resaltado entre la tabla y el dibujo; recordar las opciones entre usos; reconciliar diseños distintos de un rack; corregir la etiqueta de `RACKDUPLICAR`
y `RACKLAYOUT` (evidencia, EXP-08).

## 6. Obligaciones: criterio → prueba

**U** unitaria, **W** interfaz, **D** aplicación completa sobre un dibujo simulado en memoria que exige nombres de bloque únicos, cuenta lecturas y
escrituras y tiene transacción, **G** guarda de fuente, **A** AutoCAD 2025 en el smoke técnico. **RED** es el cambio del producto que debe poner en rojo
su prueba. Lo que solo AutoCAD puede demostrar (escritura física, clics, refresco, `U`) lleva **A**: el dibujo simulado no lo acredita.

| Criterio | Pruebas | RED esperado | Clases |
|---|---|---|---|
| N-1 Numérica | Inicio, `001`, cero, incremento, dígitos, 999 → 1000, último entero, entradas no válidas | Recortar; no comprobar el desbordamiento | U |
| N-2 Alfabética | Z-AA, AZ-BA, BZ-CA, ZZ-AAA; sin Ñ; minúsculas; incremento 3; último entero | Base 26 con cero | U |
| N-3 Texto literal | Espacios, separador vacío, caracteres de control, nombre muy largo | Recortar espacios | U |
| N-4 Fondos | 1,2,2,1 → `1`, `2 - 3`, `4 - 5`, `6`; incremento 2; 3 y 4 fondos; opción apagada; mezcla de sistemas; fondos por variable sana y rota | Contar el literal y no el efectivo; solo extremos | U |
| N-5 Orden | Cinco criterios; 0/0.009/0.018; SCP girado; reflejo; bloque con origen descentrado; varias clases de vista; quitar una fila; misma selección enumerada al revés | Usar el punto de inserción; comparar por parejas; seguir la enumeración | U, A |
| N-6 Clics | Orden de clics, ventana en medio, quitar y volver a elegir, selección previa | Tomar el orden de la selección final | U, A |
| N-7 Agrupar | Hermanas, hermana no colocada, copias enlazadas, independientes, mayúsculas del RackId | Agrupar por nombre; renombrar solo lo elegido | U, D, A |
| N-8 Bloqueos | Cada motivo de §2.4; vista de una parte que ya no existe; dos vistas de Selectivo con nombres internos distintos, que siguen fuera del BOM; sobres con nombres distintos y el mismo diseño, que sí se renombran; entrada vacía, no válida y con miembros repetidos; referencia externa ilegible; bloque sin RackId. Cero escrituras | Saltar en silencio el rack; leer «vacío» como «sin datos»; igualar vistas que divergen | U, D |
| N-9 Tabla | Quitar, devolver, mover, manual, «Quitar los que tienen error», cuentas y avisos | No recalcular | U, W |
| N-10 Copia interna | Los tres sistemas; cabecera estructural y antigua; nombre ausente, nulo, en otras mayúsculas y repetido; datos desconocidos anidados; carácter por carácter | Reescribir el diseño con su almacén | U |
| N-11 Etiqueta | Rack «1» con frentes numerados, letra A, frontal derecho, espacios exteriores, ausente, repetida, opción apagada y por variable; alineación y capa iguales | Elegir solo por el texto; cambiar la primera | U, D, A |
| N-12 Bloques | Nombre exacto en los seis sistemas; intercambio, ciclo de tres, cadena, ocupado por ajeno, cadena de perdedores, dos que limpian al mismo nombre, solo mayúsculas, vacío, más de 255 | Comprobar contra el estado inicial; desempatar al azar | U, D, A |
| N-13 Aviso de repetidos | Con uno de fuera, con uno quitado, y entre dos nuevos (`1`+`2` y `12`) | Tratarlo como error; mirar solo los de fuera | U, W |
| N-14 Plan caducado | Rack borrado, renombrado, vista nueva, variable que cambia los fondos, bloque ajeno que ocupa un nombre, referencia elegida que se borra o cambia de bloque, otro dibujo con los mismos datos | Aplicar sin releer; comparar solo las filas | D |
| N-15 Trabajo sin escribir | Cada estado de §2.9; consulta que falla; editor sin cambios; otro dibujo con el mismo RackId; al abrir y otra vez al aplicar | Preguntar solo al abrir; mirar solo los editores | U, W, A |
| N-16 Todo o nada | Fallo en cada escritura, también después de haber escrito racks enteros; sin nombres temporales al final | Confirmar por rack | D, A |
| N-17 Nada que hacer | Todos iguales: cero escrituras y sin `U` nuevo | Escribir igual | D, A |
| N-18 Un `U` | `U` deja todo como antes, también en pantalla; `REDO` lo repite | Dos transacciones; no refrescar referencias | A, G |
| N-19 Ventana RackCad | Los nombres de la lista cambian sin volver a leer; también si se vuelve al dibujo; título del rack abierto | Dejar la memoria de la lista | W, A |
| N-20 BOM y reabrir | BOM individual y total: mismas partidas y cantidades con el nombre nuevo; guardar y reabrir conserva el nombre letra por letra, y «Actualizar» desde el editor, con el recorte de §2.2; la etiqueta igual | Dejar sin cambiar la copia interna | U, A |
| N-21 Antes y después | Cada sobre y diseño comparado entero: versión ausente, no válida, actual y más nueva; propiedades nulas y con datos; campos desconocidos; sección; hermana no elegida | Perder un campo desconocido, alterar una sección o dejar una hermana con el nombre anterior | U, D |
| N-22 Tipos futuros | Todo tipo declarado en el sobre tiene decidido dónde guarda su nombre | Añadir un tipo sin decidirlo | U |
| N-23 Rendimiento | 300 racks de los seis sistemas: lecturas contadas por selección, opción y aplicación; tiempos medidos y registrados, sin umbral | Leer el dibujo por fila | D, A |
| N-24 Ventana propia | Censo, motivo visible de «Aplicar», Esc, foco, errores de enlace | Quitar el motivo del botón | W, G |
| N-25 Sin escribir | Vista previa, cambios de opción, cancelar la selección, la reselección y la ventana: cero escrituras | Escribir en la vista previa | D, W, A |
| N-26 Comprobar lo escrito | Un dibujo que acepta la escritura y guarda otra cosa: todo se deshace | Confirmar sin releer | D |
| N-27 Hechos físicos | Antes y después: identidad, posición, giro, escala y capa de las referencias; geometría y parámetros de cada entidad de cada definición, salvo la etiqueta; contenido de los registros de variables, propiedades del proyecto y plantillas | Alterar una dimensión interna, o el valor de un registro, sin cambiar su número | A |
| N-28 Fronteras | El motor sin AutoCAD ni WPF; la orden sin `SyncName`, sin el asignador y con una transacción; los archivos de los no-objetivos sin cambios | Usar `SyncName` | G |

**Resultado del gate.** La orden completa, de la selección a la confirmación, con N-1 a N-28 en verde por sus clases, Core Full y UI Full, y la matriz
de §7 preparada para el Owner.

## 7. Owner Validation

Con el DLL Debug del Candidato y una guía breve. Aprueba el Owner. Se suma al checklist de la guía manual §§5–7; no lo sustituye. «Nuevo» es un rack
dibujado con el Candidato; «anterior», un dibujo hecho con una versión previa.

| ID | Escenario | Aplica si cambia | Sistemas | Datos | Resultado esperado | Unidad | Hito intermedio |
|---|---|---|---|---|---|---|---|
| OV-01 | Elegir varios racks de uno en uno, prefijo `VNA `, aplicar | Selección u orden | Selectivo | Nuevo | Nombres en el orden de los clics | I-81 | no |
| OV-02 | Elegir con ventana, con uno girado y otro reflejado, y probar las cuatro direcciones; repetir con el SCP girado | Orden | Mezclados | Nuevo | La tabla sigue la dirección que se ve en el SCP | I-81 | no |
| OV-03 | «Considerar fondos» con racks de uno, dos y tres fondos, en números y en letras | Secuencia | Selectivo | Nuevo | `VNA 1`, `VNA 2 - 3`…; `SEL Z - AA` | I-81 | no |
| OV-04 | Quitar, devolver y mover filas; cancelar | Ventana | Mezclados | Nuevo | Los nombres se recalculan; cancelar no cambia nada | I-81 | no |
| OV-05 | Elegir solo la planta de un rack con frontal y lateral, con los frentes numerados y el nombre «1» | Etiqueta o vistas | Selectivo con «Colocar nombre de rack» | Nuevo y anterior | Cambian todas las vistas y su etiqueta; los números siguen igual | I-81 | no |
| OV-06 | Intercambiar `SEL A` y `SEL B`; repetir con un bloque ajeno que ya tenga el nombre | Nombres de bloque | Selectivo | Nuevo | Se intercambian; con el ajeno, avisa y el nombre del rack cambia igual | I-81 | no |
| OV-07 | Con la ventana RackCad abierta: aplicar, `U` una vez y `REDO` | Escritura | Mezclados | Nuevo | Todo vuelve y todo regresa; la lista enseña los nombres nuevos al aplicar | I-81 | no |
| OV-08 | Con un borrador sin escribir en un rack y otro abierto sin cambios | Borradores | Cualquiera | Nuevo | El primero sale con su motivo y no se pisa; el segundo se renombra | I-81 | no |
| OV-09 | Nombre repetido con un rack que no está en la tabla | Repetidos | Cualquiera | Nuevo | Avisa y deja aplicar | I-81 | no |
| OV-10 | Renombrar los seis sistemas, guardar, reabrir, editar uno y sacar el BOM de un rack y el total | Persistencia | Los seis | Anterior | Nombre nuevo y las mismas partidas y cantidades | I-81 | no |
