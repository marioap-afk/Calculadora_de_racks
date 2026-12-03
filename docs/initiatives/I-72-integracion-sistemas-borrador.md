# Cabeceras estructurales en Selectivo, Dinámico y Push Back

Borrador para revisión. Decisiones del Owner en I-72 §17.

> **Nota del 2026-12-03.** [A-8](I-72-A-8.md) retira la mezcla de tipos dentro de un rack. De este borrador ya no aplican las
> excepciones por cabecera, el frente mixto ni la unión entre cabeceras de tipos distintos. El texto se conserva como registro del
> pedido original ([decisiones §§17, 20 y 22](../automation/decisions/I-72.md)).

## Comportamiento pedido

- Cada rack tiene un tipo de cabecera predeterminado. En Avanzadas, cada cabecera puede heredar ese tipo o elegir Formada o Estructural atornillada de forma explícita. Se usa la línea, el fondo y el poste que identifica actualmente cada editor.
- En Selectivo, si uno o ambos extremos de un frente usan cabecera estructural, el larguero predeterminado de ese frente es `LARGUERO_ESCALON_TROQUEL_REDONDO`. El Owner confirmó que su ménsula de troquel redondo sirve en ambos extremos de un frente mixto. El predeterminado se aplica a niveles que heredan el perfil. Una elección manual se valida según los anclajes del frente.
- El separador de cabecera estructural se incorpora cuando exista su ficha y sus bloques. En configuraciones que requieren unir cabeceras se comprueba el perfil de separador y los puntos de conexión en ambos extremos. Si faltan, el editor muestra qué conexión está pendiente y protege la salida del dibujo y el BOM. Los casos sin separador se validan por separado.

## Contratos que cambian

ADR-0053 §4 y Proposal V6 §4 admiten hoy la estructural solo como cabecera suelta. La adopción en diseños de rack requiere ampliar deliberadamente las entradas de los tres tipos, con validación explícita de esquema y conservación de los diseños formados existentes. Un valor ausente de tipo predeterminado sigue representando Formada. Un valor ausente en la excepción significa heredar del rack. Cambiar el predeterminado no reemplaza las excepciones explícitas.

| Sistema | Dirección avanzada y autoridad de tamaño |
|---|---|
| Selectivo | Fondo y poste de `SelectiveCabeceraAuthority`. Conserva el fondo del rack y las alturas por poste. La geometría del frente obtiene el anclaje de cada extremo y el perfil efectivo del nivel. |
| Dinámico | Módulo de cabecera y línea de poste de `DynamicHeaderLineOverride`. Conserva la altura que resuelve `DynamicFrontGeometry` para esa zona y su cobertura por línea. |
| Push Back | Línea y cabecera del sistema compuesto. Se resuelve la cabecera física desde su lado y zona de procedencia. El separador central y la estructura común salen una sola vez. |

La cabecera resuelta por dirección alimenta la vista previa, frontal, lateral, planta y BOM. El resolvedor estructural de I-72 ya produce lateral y planta. Los constructores frontales actuales consultan los puntos y parámetros de la formada. La extensión necesita un frontal estructural que use `LONGITUD` del canal e incluya su placa base con el peralte correspondiente, con los desplazamientos y espejos que use el sistema.

## Datos comprobados

- En la biblioteca configurada, los canales CPS de 3 y 4 in tienen un bloque frontal con `LONGITUD`. Sus bloques de planta tienen geometría fija. El largo y el peralte de la placa base se resuelven por vista según sus parámetros.
- La biblioteca incluye el larguero escalón de troquel redondo en frontal, lateral y planta. El bloque frontal expone `LONGITUD` y `PERALTE`. La planta expone `LONGITUD` y la lateral, `PERALTE`.
- En frontal, los centros medidos del primer troquel de los CPS están a Y = 0.875 in y el siguiente a 4.875 in. Las columnas están en X = ±0.75 in para el CPS de 3 in y ±1.25 in para el de 4 in. La primera fila de barrenos de la ménsula se inserta a Y = 0 respecto del origen del bloque de larguero. El Selectivo formado ubica sus niveles con la rejilla que parte del `TROQUEL_LARGUERO` del Omega. La altura y el enganche de los dos extremos del frente mixto requieren una prueba con bloques reales. La compatibilidad de la ménsula está confirmada por el Owner.
- El CSV asigna a los canales estructurales los puntos `TROQUEL`, `FIN_ALMA` y `FIN_PATIN`. Los constructores de sistema buscan `TROQUEL_LARGUERO` y `TROQUEL_SEPARADOR` para ubicar las uniones. Hay que validar la correspondencia real y sus offsets por vista antes de habilitar la salida. El separador estructural de cinta calibre 14 ya declara `TROQUEL_CABECERA` en `(0, 0)` en FRONTAL y PLANTA. El corte lateral usa el bloque FRONTAL y alinea su origen con el troquel del poste. En planta, los orígenes del separador y del poste coinciden.
- En planta, el peralte de la placa del separador depende del poste al que se une, según el Owner. El bloque tiene un solo parámetro transversal, `Distance1`, con 3 in de origen, y un parámetro longitudinal independiente, `LONGITUD`. Se conserva el anclaje local `(0, 0)`. El Owner confirmó que `Distance1` toma el menor peralte entre los dos postes de la unión. Para una pareja de 3 y 4 in, la placa mide 3 in en planta, en cualquier orden. Para parejas de 3 y 3 in o 4 y 4 in se aplica su peralte común.
- Selectivo y Dinámico agrupan hoy separadores por longitud con el id de la pieza formada. La extensión debe producir un separador resuelto por unión y agrupar por pieza y longitud. Push Back consume esa geometría compartida.

## Validación propuesta

1. En cada sistema, comprobar una configuración totalmente estructural sin separador, aplicar una excepción, restablecer la herencia y guardar y reabrir. Verificar la coincidencia entre vista previa, vistas del dibujo y BOM.
2. En Selectivo, comprobar frentes formada–formada, estructural–estructural y mixtos. Verificar el perfil predeterminado y el anclaje real del larguero en ambos extremos, incluidos los cambios de peralte donde apliquen.
3. En Dinámico y Push Back, incluir alturas y fondos distintos por zona. Verificar que el tipo local y las vistas ligadas siguen a la cabecera física.
4. Probar una configuración que sí necesita el nuevo separador. Antes de aportar la pieza, comprobar el motivo y el bloqueo de salida. Con la pieza, comprobar el peralte de la placa en planta para parejas 3/3, 4/4 y 3/4 in, cambiando el orden de los postes en la pareja mixta, el montaje en el origen o el troquel según la vista, el largo y el conteo.
5. Abrir, redibujar y volver a guardar diseños formados existentes. Verificar compatibilidad de los datos y del dibujo, incluyendo los campos desconocidos.
