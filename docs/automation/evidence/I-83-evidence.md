# I-83 — evidencia

## 1. Identidad

- Unit / Initiative: I-83 (H81 y H82 del Owner). Workflow: V2, proceso corto.
- Rama: `codex/i83-bom-excel`, desde `659ca8e61` (`origin/main`).
- Claim-Id: `7538ff58-2108-4fdd-b37d-bec7eafac31a`; reclamo `5a5c162b9`, primer push aceptado.
- Freeze: el contrato, §4 (sin documento de Freeze aparte, proceso corto).

## 2. Discovery

- La clave del total es `ConsolidatedBomBuilder.KeyOf`: categoría + longitud redondeada a 4 decimales + firma de la receta (categoría, perfil,
  longitud a 2 decimales y cantidad de cada pieza, ordenadas). No entran el perfil ni la descripción del componente, ni la descripción de las piezas.
- La misma clave la usan `ConsolidatedBomBuilder.Provenance` (página BOM, «Sale de» y la nota de descripciones juntadas) y `RackBomItems.Join`
  (I-77: une una partida con la pieza que el rack dibuja). Esta última no es el total del dibujo y queda fuera.
- El CSV consolidado, la hoja «Total del dibujo» del Excel y la pestaña de la página leen todos `ConsolidatedBom.GrandTotal`.
- El Excel de un rack (`BomXlsxExporter.ToXlsx`) es una hoja sin tabla. `XlsxWriter` ya escribe tablas nativas (I-68), también vacías.

## 3. Rondas del Candidato

Pendiente.

## Validación conjunta del 2026-12-21

BOM consolidado por identidad de partida y tabla nativa de Excel para un rack.

Versión individual d3c91b812. Prevalece el [registro de validación conjunta](I-82-I-87-conjunta.md) para el candidato final y la autorización de integración.
