# ADR-0064: Variables en Dinámico y Push Back: un catálogo de campos por sistema sobre las piezas comunes

- **Estado:** aceptado (2026-12-15, por el Owner en el chat; literal en [decisiones](../automation/decisions/I-74-L14.md) §5)
- **Fecha:** 2026-12-15
- **Decisores:** Owner del repositorio. Redactado por la sesión de I-74-L14 (Claude).
- **Iniciativa relacionada:** I-74-L14 — `architecture/ampliacion-sistema-parametrico-l14`
  ([contrato](../initiatives/I-74-L14-variables-dinamico-push-back.md), [decisiones](../automation/decisions/I-74-L14.md)).
- **Extiende a:** ADR-0055 y ADR-0056 (catálogo de propiedades vinculables y vínculo por elemento), ADR-0058, ADR-0059 y ADR-0060 (tipos
  de variable). No reemplaza a ninguno.

## En pocas palabras

- **Hoy** solo el Selectivo tiene campos que se vinculan a una variable. En Dinámico y Push Back todo se escribe a mano.
- **Con esta decisión** cada campo de Dinámico y de Push Back en la ventana RackCad tendrá debajo su «Variable de…», igual que el Selectivo,
  con las mismas reglas: la variable manda, tiene que casar con el catálogo como a mano, y lo que se quita se lleva sus vínculos.
- **Se hace por lotes**, como el Selectivo: primero la base y «Lo esencial» de Dinámico; después sus frentes, celdas, cama y seguridad; y
  después Push Back, que reutiliza la estructura de Dinámico.

## Contexto

Inventario de la ventana RackCad sobre la punta del Lote 13 (`2a930997`); detalle en el contrato del lote, §3:

- **Dinámico**: unos 45 campos más la seguridad. Rack (3 listas), «Lo esencial» (11), poste y anotaciones (8), celda (7), frente (7),
  avanzado (5), cama y pendiente por frente (4), y la seguridad (guía, bota, lateral, desviador y defensa).
- **Push Back**: unos 52 campos más la seguridad. Su estructura es un diseño de Dinámico (`PushBackDesign.Structure` es un
  `DynamicRackDesign`), con lo suyo: dos sentidos, lados A y B por celda, tope posterior, camas de la celda y posiciones de fondo.
- **La fontanería del Selectivo es del Selectivo.** Los vínculos se guardan en el documento del rack (`PropertyValues`); el catálogo, el
  resolvedor que aplica las variables antes de dibujar, el borrador del editor, las puertas de lectura y escritura y las filas de la
  ventana están escritos sobre el documento del Selectivo. Varias piezas rechazan otros sistemas a propósito: el barrido de variables los
  marca como ajenos, los manejadores de Dinámico y Push Back ignoran el registro, y el ejecutor de cambios solo escribe sobres del Selectivo.
- **Lo común ya existe**: `PropertyId`, los tipos de variable, el registro, la sesión y el estado de edición de un vínculo, el control
  `LinkedPropertyEditor` y la forma del valor guardado.
- **Un riesgo de guardado**: el documento de Dinámico no conserva los campos que no conoce (no tiene `[JsonExtensionData]`); el de Push Back
  sí. Una versión anterior que reescriba un Dinámico con vínculos los perdería en silencio.

## Decisión

1. **Un catálogo de campos por sistema**, con una fila por propiedad, como ADR-0055: `dynamic.*` para Dinámico y `pushback.*` para Push
   Back. Push Back reutiliza las filas de la estructura de Dinámico sobre su `Structure`, y añade las suyas.
2. **Cada elemento su vínculo** (ADR-0056): por frente, por celda (fondo, frente y nivel) y, en Push Back, por lado A o B. El campo del
   rack gobierna todos sus elementos, como en el Selectivo.
3. **Los mismos tipos de variable**: longitud, número y conteo (ADR-0060), Sí/No (ADR-0058) y lista (ADR-0059). Lo que el catálogo limita
   (peraltes, rodillos, largueros) se juzga como a mano.
4. **Un resolvedor por sistema** que aplica las variables al diseño antes de dibujar, del BOM, de las métricas y del editor, como el del
   Selectivo. Las piezas que hoy rechazan otros sistemas dejan de hacerlo solo para el sistema que ya tiene catálogo.
5. **Guardado seguro**: los vínculos se guardan en el documento de su sistema. Antes del primer vínculo de Dinámico, su documento conserva
   lo que no conoce, y el primer vínculo sube su versión de esquema, como el Selectivo, para que una versión anterior no lo pise.
6. **Lo que no cambia**: el editor clásico (ADR-0052), el Selectivo, y Cantiléver, que no está en la ventana RackCad.
   *Nota del 2026-12-15:* Cantiléver sí está en la ventana RackCad. El Owner puso sus variables al final, con las de las piezas sueltas
   ([decisiones del Lote 15](../automation/decisions/I-74-L15.md) §5); este ADR sigue siendo solo de Dinámico y Push Back.

## Preguntas al Owner, contestadas

El Owner aceptó las cinco recomendaciones (2026-12-15).

| # | Pregunta | Respuesta |
|---|---|---|
| Q-1 | ¿Se empieza por Dinámico y después Push Back, o por los dos a la vez? | Dinámico primero: Push Back usa su estructura. |
| Q-2 | En Push Back, una celda con lado A y B: ¿cada lado su vínculo? | Sí: cada elemento su vínculo; «Ambos» vincula los dos. |
| Q-3 | Los campos opcionales (largo manual, altura manual de cabecera, posiciones de fondo de la celda): ¿la variable puede dejarlos «automático»? | No: vincular pone el valor; para volver a automático, se desvincula. |
| Q-4 | El rodillo y su paso: ¿lista de rodillos del catálogo? | Sí, una variable de lista con los rodillos del catálogo. |
| Q-5 | Las preguntas del Selectivo que se repiten aquí (tipo de cabecera, estilo de cota, lado de las botas, desviador por poste, textos): ¿una sola respuesta para todos los sistemas? | Sí: se contestan una vez, y Dinámico y Push Back las siguen. |

## Consecuencias

- Cada sistema tendrá su catálogo, su resolvedor y sus pruebas: es la misma cantidad de trabajo que el Selectivo, unos cinco o seis lotes
  por sistema.
- Las piezas comunes se quedan como están; si al programar sale una que conviene compartir, se comparte en ese lote, con sus pruebas.
- Un dibujo con vínculos en Dinámico no se puede reescribir con una versión anterior sin perderlos; la subida de esquema lo impide.

## Alternativas descartadas

- **Un catálogo único para todos los sistemas.** Los campos no se parecen: el Selectivo tiene fondos, Dinámico tiene camas y rodillos,
  Push Back tiene lados. Uno único obligaría a filas que no aplican.
- **Reescribir el Selectivo para compartirlo todo antes de empezar.** Arriesga lo que ya funciona y está en validación.
- **Guardar los vínculos de Dinámico en el envoltorio del proyecto.** El Selectivo los guarda en su documento; dos lugares distintos
  serían dos formas de leer lo mismo.
