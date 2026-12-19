# I-81 — Freeze: RACKRENOMBRAR, renombrado secuencial de racks

Frozen: NO (borrador 1)

Unit: `I-81`. Workflow: V2. Archetype: EXTENSION. Rama `feature/i81-rackrenombrar`, base `9154ecff3`.
Contrato: [I-81-rackrenombrar.md](I-81-rackrenombrar.md). Decisiones: [decisions/I-81.md](../automation/decisions/I-81.md).
Discovery: [evidencia](../automation/evidence/I-81-evidence.md) §2.

Una vez congelado es inmutable; todo cambio posterior es una enmienda `A-n` en el registro de decisiones.

## 1. Autoridad

- El nombre lógico es `RackEmbedDocument.Name`. La orden lo cambia; no crea otro dueño. `RackLogicalNameAllocator` no se usa ni se cambia.
- El sobre nuevo lo compone `RackEmbedComposer.Compose`. Los nombres de bloque y el texto dibujado salen de `RackViewBaseName` y `BlockNaming`, los
  mismos que usa «Actualizar». Los fondos y las opciones de etiqueta salen del diseño **efectivo** de cada sistema.
- El plan es una función pura de tres cosas: lo leído del dibujo, los racks elegidos con su orden, y las opciones. La vista previa, la aplicación y la
  comprobación de que nada cambió usan **esa misma función**.

| Pieza | Lugar | Hace |
|---|---|---|
| Secuencia | Application, pura | Identificadores numéricos y alfabéticos; nombre completo |
| Orden | Application, pura | Clics, cuatro direcciones y manual, con desempates |
| Lectura | Application, pura | De las definiciones leídas a racks con su nombre, sistema, fondos y motivo de bloqueo |
| Plan | Application, pura | Nombre final de cada rack y cada escritura; avisos; huella |
| Aplicación | Application, sobre un contrato de dibujo | Releer, comparar con lo aprobado, escribir en orden |
| Dibujo | Plugin | Selección con orden de clics, lectura, transacción, escritura, refresco |
| Ventana | UI, arquetipo C de ADR-0029 | Opciones, tabla, avisos, Aplicar y Cancelar |

## 2. Comportamiento observable

### 2.1 Orden y ventana

`RACKRENOMBRAR` (atajo `RRN`). Si ya hay algo seleccionado, lo usa; si no, pide la selección. Después abre una ventana modal, «Renombrar racks».
Esc en la primera selección termina sin cambios; Enter sin elegir nada abre la ventana vacía. En la ventana, «Seleccionar racks…» empieza de nuevo y
«Agregar…» suma a lo que hay; Esc en cualquiera de las dos vuelve a la ventana como estaba. «Cancelar», Esc y la X no escriben nada.

Opciones: criterio de orden, numeración (numérica o alfabética), identificador inicial, prefijo, sufijo, «Considerar fondos de Selectivo» y, en
«Opciones avanzadas», incremento, dígitos mínimos (solo numérica) y separador. Valores al abrir: numérica, inicio `1`, sin prefijo ni sufijo, fondos
desactivado, incremento 1, un dígito, separador « - ». El orden al abrir es el de los clics si todos los racks se eligieron de uno en uno y, si no, de
izquierda a derecha.

Tabla: incluir, Orden, Nombre actual, Sistema, Fondos, Nombre nuevo y Estado. Se puede quitar y devolver un rack y moverlo arriba o abajo. Moverlo
pone el criterio en «Manual». Cada cambio recalcula todo, sin leer el dibujo. Debajo: racks incluidos, identificadores usados, racks sin cambios,
avisos y errores. «Aplicar», cuando no se puede, se ve deshabilitado con el motivo.

### 2.2 Secuencia

- **Numérica.** Enteros de 0 a 999 999 999. Incremento de 1 en adelante. Dígitos mínimos de 1 a 9, que rellenan con ceros y nunca recortan (999 →
  1000). El inicio se escribe sin ceros a la izquierda: los ceros son de «Dígitos mínimos», y la ventana lo dice.
- **Alfabética.** A…Z, AA…ZZ, AAA…, sin Ñ, hasta seis letras. El inicio se pasa a mayúsculas.
- **Nombre** = prefijo + identificadores unidos por el separador + sufijo. Prefijo, sufijo y separador se respetan letra por letra, con sus espacios.
- **Errores**, que impiden aplicar: inicio vacío o no válido, incremento o dígitos fuera de rango, secuencia que pasa del límite, caracteres de
  control, y un nombre de más de 255 caracteres. Nada se recorta ni se sustituye.
- **Aviso** si el nombre empieza o termina con espacios: se guarda así, pero los editores los quitan cuando vuelven a guardar el rack.

### 2.3 Fondos

Desactivado, cada rack usa un identificador. Activado, un Selectivo usa tantos como fondos tenga su diseño efectivo y los demás sistemas, uno. Todos
aparecen en el nombre, no solo los extremos. El incremento se aplica por identificador. Si las vistas de un Selectivo no coinciden en el número de
fondos, ese número no se sabe: con la opción activada el rack queda en error; con ella desactivada se puede renombrar.

### 2.4 Qué es un rack y qué se bloquea

- Las referencias se agrupan por RackId, sin mirar mayúsculas. Vistas hermanas y copias enlazadas son una fila; copias independientes, filas
  distintas. Se renombran **todas** las definiciones de ese RackId, elegidas o no, colocadas o no.
- Lo que no es un rack de RackCad, lo que viene de una referencia externa y un bloque sin identidad se ignoran y se cuentan en un aviso.
- **Un rack queda en error**, con su motivo, si: sus vistas declaran tipos distintos, ninguno o uno que esta versión no conoce; su diseño no se puede
  leer o una variable no le da valor; un dato suyo no se puede reescribir; o tiene cambios sin escribir en la ventana RackCad, o se está escribiendo.
- **Nada se puede renombrar** mientras el dibujo tenga un bloque con datos de RackCad ilegibles, porque podría ser una vista de cualquiera de los
  racks. Se dice qué bloque es. Es la misma regla que las propiedades personalizadas (ADR-0039 §8).
- Con un rack en error **incluido**, «Aplicar» no se puede. El usuario lo quita a mano o con «Quitar los que tienen error». Nunca se salta solo.

### 2.5 Orden

- **Clics.** El orden en que se eligió cada referencia, capturado mientras se elige. Un rack cuenta por su primer clic. Lo elegido con una ventana o
  antes de la orden no tiene orden de clic: ocupa el turno de esa ventana y dentro va de izquierda a derecha, con un aviso.
- **Direcciones.** Se ordena por el centro de la geometría de la referencia, medido en el **SCP activo** al elegir. El centro no cambia al girar ni al
  reflejar el bloque. De izquierda a derecha y de derecha a izquierda, los empates van de arriba abajo; de arriba abajo y al revés, de izquierda a
  derecha. Dos centros están empatados si difieren menos de 0.01 unidades del dibujo. Lo que siga empatado va por orden de selección.
- **Varias referencias de un rack.** Se usa una misma clase de vista para todos: planta, si todos tienen una elegida; si no, frontal; si no, lateral;
  y si no hay ninguna común, la primera de esas que tenga cada rack, con un aviso. Entre varias de la misma clase cuenta la primera en la dirección
  elegida.

### 2.6 Nombres repetidos

No se exige que sean únicos. Si un nombre nuevo coincide, sin mirar mayúsculas, con el de otro rack del dibujo que no cambia o que no está en la lista,
se avisa y se puede aplicar.

### 2.7 Qué se escribe

Para cada rack que cambia, en cada una de sus definiciones:

1. el sobre, con el nombre nuevo y todo lo demás igual;
2. la copia interna del nombre, si el sistema la tiene (Selectivo, Cabecera, Cantilever). Se cambia **solo ese texto** dentro del JSON: el resto queda
   idéntico, carácter por carácter, también lo que esta versión no conoce. Después se vuelve a leer con su almacén para confirmar;
3. la etiqueta dibujada, si la opción está activa y el texto existe. Se reconoce por el texto y, cuando puede confundirse con un número o una letra de
   lado, también por su altura. No se crean etiquetas;
4. el nombre de la definición, con la política de «Actualizar». Los choques se miran sobre el estado **final** del lote: se permiten intercambios y
   ciclos, con nombres temporales solo dentro de la transacción. Si el nombre lo tiene otro bloque que no lo suelta, o pasa de 255 caracteres, la
   definición conserva el suyo y se avisa; el nombre lógico cambia igual.

No se redibuja ni se reconstruye nada. Un rack está «sin cambios» si todos sus sobres y copias internas ya tienen el nombre final: no se toca.

### 2.8 Aplicar

1. Se vuelve a preguntar por los borradores de la ventana RackCad.
2. Con el dibujo bloqueado y dentro de **una** transacción, se vuelve a leer todo y se calcula otra vez el plan. Si no es idéntico al aprobado, no se
   escribe: la ventana enseña el plan nuevo, dice qué pasó y pide confirmar otra vez.
3. Si ningún nombre cambia, no se escribe nada.
4. Se escribe el plan. Cualquier fallo deshace todo y se dice. Al confirmar, la orden es **un solo** `U`.
5. Después de confirmar se avisa a la ventana RackCad, que cambia los nombres de su lista, y se regenera la pantalla solo si cambió alguna etiqueta.
   Un fallo en este paso no deshace lo escrito. Los editores abiertos quedan como los deja hoy cualquier orden ajena.

## 3. Compatibilidad

Sin esquema, campo ni registro nuevo. Un dibujo renombrado lo abre cualquier versión que ya abría el original. Las capas bloqueadas no impiden
cambiar la etiqueta ni refrescar las referencias, porque son parte del rack que se pidió renombrar. Un tipo de rack que se añada después queda
bloqueado hasta que se decida dónde guarda su nombre.

## 4. Invariantes

| ID | Invariante |
|---|---|
| I-01 | La vista previa no escribe. Cancelar deja el dibujo igual. |
| I-02 | Lo escrito es exactamente el plan aprobado, o nada. |
| I-03 | RackId, vista, sección, versión del esquema, propiedades y datos desconocidos quedan iguales. El diseño solo cambia en su nombre. |
| I-04 | Referencias, posición, giro, escala, capa y geometría quedan iguales. |
| I-05 | Variables, fórmulas, vínculos, plantillas y cantidades del BOM quedan iguales. |
| I-06 | Todas las definiciones del RackId terminan con el mismo nombre lógico. |
| I-07 | El motor y el plan no nombran AutoCAD ni WPF. |
| I-08 | `SyncName`, `RackLogicalNameAllocator`, `RACKDUPLICAR`, `RACKLAYOUT`, los editores y el editor clásico no cambian. |
| I-09 | Una lectura completa del dibujo por selección y otra al aplicar; ninguna por fila ni por cambio de opción. |

## 5. No-objetivos

ID81 del Excel; nombres automáticos al duplicar; plantillas de nombres y expresiones de texto; un nombre por fondo; orden en serpentina o por grupos;
resaltado entre la tabla y el dibujo; recordar las opciones entre usos; corregir la etiqueta de `RACKDUPLICAR` (evidencia, EXP-08).

## 6. Obligaciones: criterio → prueba

**U** unitaria, **W** interfaz, **D** aplicación completa sobre un dibujo simulado en memoria que exige nombres de bloque únicos y tiene transacción,
**G** guarda de fuente, **A** AutoCAD 2025. **RED** es el cambio del producto que debe poner en rojo su prueba.

| Criterio | Pruebas | RED esperado | Clases |
|---|---|---|---|
| N-1 Numérica | Inicio, incremento, dígitos, 999 → 1000, límite | Recortar o no comprobar el límite | U |
| N-2 Alfabética | Z-AA, AZ-BA, BZ-CA, ZZ-AAA; sin Ñ; minúsculas | Base 26 con cero | U |
| N-3 Texto literal | Espacios, separador vacío, caracteres de control, 255 | Recortar espacios | U |
| N-4 Fondos | 1,2,2,1 → `1`, `2 - 3`, `4 - 5`, `6`; incremento 2; 3 y 4 fondos; opción apagada; fondos por variable | Contar el literal y no el efectivo; solo extremos | U |
| N-5 Orden | Cinco criterios, giro, SCP girado, reflejo, vistas y copias, empates, varias clases de vista | Usar el punto de inserción; comparar sin tolerancia | U, A |
| N-6 Clics | Orden de clics, ventana en medio, quitar un clic, selección previa | Tomar el orden de la selección final | U, A |
| N-7 Agrupar | Hermanas, copias enlazadas, independientes, mayúsculas del RackId | Agrupar por nombre | U, A |
| N-8 Bloqueos | Cada motivo de §2.4, y el dibujo con datos ilegibles | Saltar en silencio el rack | U, D |
| N-9 Tabla | Quitar, devolver, mover, manual, recalcular | No recalcular | U, W |
| N-10 Copia interna | Los tres sistemas, cabecera estructural y antigua; datos desconocidos anidados; carácter por carácter | Reescribir el diseño con su almacén | U |
| N-11 Etiqueta | Rack «1» con frentes numerados, letra A, lado derecho, opción apagada, por variable | Elegir solo por el texto | U, D, A |
| N-12 Bloques | Intercambio, ciclo de tres, cadena, ocupado por ajeno, cadena de perdedores, más de 255 | Comprobar contra el estado inicial | U, D, A |
| N-13 Aviso de repetidos | Dentro y fuera de la lista | Tratarlo como error | U, W |
| N-14 Plan caducado | Rack borrado, renombrado, vista nueva, variable que cambia los fondos, bloque nuevo que ocupa un nombre | Aplicar sin releer | D |
| N-15 Borradores | Con cambios, escribiendo, abierto sin cambios; al abrir y al aplicar | Preguntar solo al abrir | U, W, A |
| N-16 Todo o nada | Fallo en cada punto de la escritura | Confirmar por rack | D, A |
| N-17 Nada que hacer | Todos iguales | Escribir igual | D, A |
| N-18 Un `U` | `U` deja todo como antes, también en pantalla; `REDO` | Dos transacciones o no refrescar referencias | A, G |
| N-19 Lista de la ventana | Los nombres cambian sin volver a leer; también si se vuelve al dibujo | Dejar la memoria de la lista | W, A |
| N-20 BOM y reabrir | Nombres nuevos y cantidades iguales; guardar, reabrir y actualizar desde el editor | — (ya es así; se comprueba) | U, A |
| N-21 Invariantes I-03 a I-06 | Comparación de antes y después de cada sobre y diseño | Componer el sobre a mano | U, D, A |
| N-22 Tipos futuros | Todo tipo declarado en el sobre tiene decidido dónde guarda su nombre | Añadir un tipo sin decidirlo | U |
| N-23 Rendimiento | Cientos de racks: lecturas contadas; tiempos medidos y registrados, sin umbral | Leer el dibujo por fila | D, A |
| N-24 Ventana | Censo, motivo visible de «Aplicar», Esc, foco, errores de enlace | — | W, G |

## 7. Owner Validation

Con el DLL Debug del Candidato y una guía breve. Aprueba el Owner. Todas son de la unidad `I-81`; ninguna es un hito intermedio.

| ID | Escenario | Sistemas | Resultado esperado |
|---|---|---|---|
| OV-01 | Elegir varios racks de uno en uno, prefijo `VNA `, aplicar | Selectivo | Nombres en el orden de los clics |
| OV-02 | Elegir con ventana y probar las cuatro direcciones | Mezclados | La tabla sigue la dirección |
| OV-03 | «Considerar fondos» con racks de uno y de dos fondos, en números y en letras | Selectivo | `VNA 1`, `VNA 2 - 3`…; `SEL Z - AA` |
| OV-04 | Quitar, devolver y mover filas | Mezclados | Los nombres se recalculan |
| OV-05 | Elegir solo la planta de un rack con frontal y lateral | Selectivo con «Colocar nombre de rack» | Cambian todas las vistas y su etiqueta |
| OV-06 | Intercambiar `SEL A` y `SEL B` | Selectivo | Se intercambian, también los bloques |
| OV-07 | `U` una vez y `REDO` | Mezclados | Todo vuelve y todo regresa |
| OV-08 | Con un borrador sin escribir en la ventana RackCad | Cualquiera | El rack sale con su motivo y no se pisa |
| OV-09 | Nombre repetido con un rack que no está en la lista | Cualquiera | Avisa y deja aplicar |
| OV-10 | Guardar, reabrir, editar un rack renombrado y sacar el BOM total | Mezclados | Nombre nuevo y mismas cantidades |
