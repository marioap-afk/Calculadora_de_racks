# ADR-0085: Una viga suelta es un rack del dibujo, y su plantilla vive en el registro de plantillas

- **Estado:** propuesto; en `main` desde el 2026-12-23, con la página validada por el Owner. El producto lo aprobó el Owner sobre un boceto el 2026-12-21 ([decisiones de I-88](../automation/decisions/I-88.md) §10)
- **Fecha:** 2026-12-21
- **Decisores:** Owner (pidió vigas y columnas sueltas en módulos separados, y pidió la plantilla); sesión de I-88 (redactó)
- **Iniciativa relacionada:** I-88, rama `feature/i88-columnas-y-vigas`

## Contexto

RackCad dibuja un perfil AISC suelto (`RACKSECCION`), pero ese bloque no guarda datos: no se cuenta ni se reabre. El Owner pidió vigas y columnas completas,
con placas, barrenos, atiesadores y cartabones, que se inserten solas, y después marcos rígidos hechos con ellas. También pidió que una viga se pueda volver
plantilla.

## Decisión

1. **Una viga es UN rack del dibujo**, con su clase (`RackSystemKind.SteelBeam`, 9), su envoltura (`viga`), su lugar en `RackProjectDocument` y su página. Es el
   mismo camino del mezzanine (ADR-0077): la lista, el BOM, RACKEDITAR y RACKDUPLICAR la tratan como a cualquier rack. La columna, cuando llegue, tendrá su
   propia clase: el Owner las quiere separadas.
2. **Guarda la intención, no lo calculado.** El perfil va por su `sectionId` del catálogo AISC (ADR-0020). El largo de corte, las medidas automáticas del
   atiesador, las vistas y el BOM se calculan. «Automático» se guarda como ausencia, para que siga al perfil si cambia.
3. **Una sola geometría.** `SteelBeamParts` resuelve cada placa, ángulo, recorte, barreno, atiesador y cartabón en las coordenadas de la viga. El dibujo, el BOM, la vista previa y
   los avisos leen de ahí; ninguno repite la cuenta.
4. **Coordenadas de la viga:** X a lo largo, desde la cara exterior del extremo izquierdo; Y hacia arriba, con cero en lo más alto del perfil; Z hacia el
   frente. El largo se mide entre caras exteriores, con las placas de extremo incluidas.
5. **Las vistas se dibujan con líneas y círculos**, sin bloques de biblioteca: el perfil es paramétrico y hay más de mil. Lo que no se ve va en su propia capa.
   Las líneas del perfil salen de sus medidas tabuladas, sin los radios; el corte de la vista lateral es el contorno del motor de secciones (ADR-0022).
6. **La plantilla de viga es una plantilla de dibujo** (ADR-0061): el registro `RACKCAD_PLANTILLAS` gana la lista `Vigas`; cada viga guarda su copia completa y el
   `Id` de la plantilla; el enlace dura mientras el contenido coincida. **El largo y el nombre no son de la plantilla.** Un RackCad anterior conserva la lista sin
   entenderla, porque el registro ya guarda lo que no conoce.
7. **Actualizar una plantilla escribe el registro y todas sus vigas en una sola transacción:** todas o ninguna, y un solo «U».

## Alternativas consideradas

- **Una sola clase «miembro» para vigas y columnas.** Comparte más, pero el Owner pidió módulos distintos, y lo que une a las dos (placas, barrenos, espesores) ya
  se comparte sin compartir la clase.
- **Agregar los datos al bloque de `RACKSECCION`.** Mezclaría una consulta de perfiles con una pieza que se fabrica.
- **Guardar la plantilla en la biblioteca de diseños.** Un diseño de la biblioteca se copia y ya no se sigue: no podría actualizar las vigas dibujadas. La biblioteca
  sigue disponible para llevar una viga a otro proyecto.
- **Dibujar el perfil con todas las líneas del motor de secciones.** Sus vistas largas traen también las líneas ocultas y las de los radios, sin distinguirlas.

## Consecuencias

- Positivas: una viga se cuenta, se reabre y se copia como todo lo demás; la columna y el marco rígido parten de la misma geometría de placas.
- Costos aceptados: otra clase en los censos compartidos; `RACKRENOMBRAR`, `RACKPROYECTAR` y el almacén no la toman todavía y lo dicen.
- La torre y el mezzanine podrán leer una plantilla de viga del registro por su `Id`. Cómo, se decide cuando se conecten.

## Referencias

- [Contrato de I-88](../initiatives/I-88-columnas-y-vigas.md) §4.1 y [decisiones](../automation/decisions/I-88.md).
- [ADR-0020](0020-catalogo-neutral-de-secciones-estructurales.md), [ADR-0061](0061-plantillas-de-dibujo-copia-por-rack-y-enlace-por-id.md), [ADR-0077](0077-el-mezzanine-es-racks.md).
