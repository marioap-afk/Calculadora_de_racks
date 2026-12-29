# ADR-0061: Plantillas de dibujo: copia en cada rack, registro en el dibujo y enlace por identificador

- **Estado:** aceptado (2026-12-15, por el Owner en el chat; literal en [decisiones](../automation/decisions/I-74-L15.md) §5)
- **Fecha:** 2026-12-14
- **Decisores:** dueño del repo; redactado por la sesión de I-75 e I-76 al integrarlas
- **Iniciativa relacionada:** I-76 (`feature/plantillas-cabecera`), que sustituye la «cabecera tipo» de I-75 (`feature/selectivo-mezzanine`)

## Contexto

I-75 dio al Selectivo una «cabecera tipo del dibujo» (`CabeceraType`). Los postes la seguían por nombre, y la orden
`RACKCABECERATIPO` la llevaba a los demás racks del dibujo. El 2026-12-12 el Owner dijo que esa forma no le parecía intuitiva y
pidió «Plantillas de dibujo»: elementos con nombre, dónde se usan, modificarlos y actualizar todos los racks que los usan.

I-76 lo hizo para tres cosas:
- cabeceras: en Selectivo, por poste; en Dinámico y Push Back, una por rack;
- frentes y niveles del Selectivo;
- parrilla y tope en cada nivel de esas plantillas.

La forma en que las plantillas quedan guardadas en el DWG es cara de revertir: es el criterio 2 del [README](README.md). Además
restringe el trabajo futuro sobre el editor Selectivo, que es el criterio 1. Las dos ramas fueron «rápidas», sin contrato ni
Architect. Por eso este ADR se redacta al integrar, y no antes de implementar como pide el README.

## Decisión

1. **Cada rack guarda una copia completa de las plantillas que usa**, dentro de su propio diseño:
   - en el Selectivo, `CabeceraTemplates`, `PostCabeceraTemplates` y `SystemTemplates`;
   - en Dinámico y Push Back, `CabeceraTemplate`.

   Un rack se dibuja y se cotiza solo, sin leer nada fuera de su sobre (ADR-0009).
2. **El enlace es por identificador interno (`Id`), no por nombre:**
   - `PostCabeceraTemplates`, por poste;
   - `FrenteTemplateId`, por frente;
   - `NivelTemplateId`, por celda.

   Renombrar una plantilla no rompe ningún enlace.
3. **El dibujo tiene además un registro**, la entrada `RACKCAD_PLANTILLAS` del diccionario de objetos con nombre. Es un JSON con
   `SchemaVersion`, `Cabeceras` y `Sistemas`.
   - La página «Plantillas de dibujo» muestra el registro más las copias de los racks (`DrawingTemplatesRules.Read`).
   - El registro guarda la versión editada y las plantillas que ya no usa ningún rack.
4. **Lo que da una plantilla de frente o de nivel se escribe en el frente o en la celda.** El resolvedor y los builders no saben
   de plantillas, y el enlace dura mientras el contenido coincida con la plantilla. La plantilla de frente manda sobre todos sus
   niveles: no se anidan plantillas de nivel dentro de una de frente.
5. **Parrilla y tope por nivel: «Con», «Sin» o «Cada rack».**
   - La pieza sigue siendo la que eligió cada rack.
   - La plantilla se impone en cada recomposición (`SelectiveSystemTemplateSafety`).
   - Si dos plantillas se contradicen en un larguero, se rechaza.
6. **«Actualizar» redibuja de una vez todos los racks que usan la plantilla:** todos o ninguno, con un solo Deshacer
   (`RackUpdateAllScope`).
7. **Un dibujo con la `CabeceraType` de I-75 se abre igual.** Al leerlo, el tipo se convierte en una plantilla de cabecera con
   el mismo nombre (`SelectivePalletDesignDocument.ToDomain`). `RACKCABECERATIPO` deja de existir.

## Alternativas consideradas

- **Guardar la plantilla solo en el registro, y en el rack solo el `Id`.** Descartada: un rack copiado a otro dibujo, insertado
  desde la biblioteca o leído sin el registro no podría dibujarse ni cotizarse.
- **Enlazar por nombre, como la cabecera tipo de I-75.** Descartada: renombrar rompería los enlaces, y dos dibujos pueden usar el
  mismo nombre para cosas distintas.
- **Plantilla de sistema completo.** La descartó el Owner el 2026-12-14: un sistema se guarda como diseño en la biblioteca. Las
  plantillas de frente y de nivel, las variables de I-74 y las copias enlazadas cubren el resto.
- **Plantillas de largueros.** Las descartó el Owner el 2026-12-14 («Sí, biblioteca»): un larguero es una pieza y se guarda en la
  biblioteca.
- **Elegir la plantilla cabecera por cabecera en Dinámico y Push Back.** Descartado por ahora: el Owner eligió «Todo el rack».

## Consecuencias

- Positivas:
  - cada rack se basta solo;
  - renombrar no cuesta nada;
  - el resolvedor no cambió;
  - actualizar muchos racks se deshace con una sola «U»;
  - un plano de I-75 se abre igual.
- Negativas / costos aceptados:
  - **Pueden convivir dos versiones de una plantilla con el mismo `Id`.** Pasa, por ejemplo, al insertar un diseño de la
    biblioteca con una copia vieja donde la plantilla ya cambió. El conflicto de versiones entre dibujos queda fuera
    ([ideas-futuras](../ideas-futuras.md)).
  - **No hay promoción de esquema.** Un RackCad anterior que reescriba un rack pierde los campos que no conoce del frente y de la
    celda: `FrenteTemplateId`, `NivelTemplateId` y el `BackBeamId` de I-75. `JsonExtensionData` no es recursiva, así que solo
    sobreviven los campos de la raíz.
  - **El editor clásico (LEGACY, ADR-0052) puede cambiar lo que da una plantilla.** El editor de la ventana la vuelve a imponer al
    abrir el rack.

## Referencias

- Fila de I-76 en el [ROADMAP](../ROADMAP.md) y [evidencia de I-75 e I-76](../automation/evidence/I-76-evidence.md).
- Guía [entrepiso-selectivo.md](../guias/entrepiso-selectivo.md) §6: las plantillas aplicadas a un plano real de 46 racks.
- Código:
  - `RackCad.Plugin/DrawingTemplatesData.cs`, el registro;
  - `RackCad.Application/VentanaRackCad/DrawingTemplatesRules*.cs`, la lista y la actualización;
  - `RackCad.Application/Systems/Selective/SelectiveSystemTemplates.cs`, `SelectiveCabeceraTemplates.cs` y
    `SelectiveSystemTemplateSafety.cs`;
  - `RackCad.Application/RackFrames/DrawingCabeceraTemplates.cs`;
  - `RackCad.Plugin/Systems/Shared/RackUpdateAllScope.cs`.
- [ADR-0009](0009-identidad-guid-embebida-en-dwg.md) (identidad del rack) y [ADR-0052](0052-editor-clasico-legacy-ventana-rackcad-soportada.md)
  (editor clásico LEGACY).

## Notas posteriores

**2026-12-29 — nota aprobada por el Owner. El registro sigue aceptado.**

**Una plantilla del registro que no se puede leer no impide usar las demás (H264).** Se nombra con su motivo y no se modifica: no se
ofrece a otros racks ni aparece en la página; el rack que ya la usa conserva su copia. Toda escritura del registro la conserva con el
texto que tenía. Su identificador, si se puede leer, queda reservado: la copia de un rack no la sustituye en el registro ni se ofrece en
su lugar, tampoco como origen de un mezzanine. Si el registro completo no se puede leer, no hay reserva y las copias de los racks se
siguen ofreciendo. Dos plantillas con el mismo identificador siguen bloqueando el registro completo, se puedan leer o no.
