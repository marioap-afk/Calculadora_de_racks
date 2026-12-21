# I-85 — evidencia

## 1. Identidad

- Unit / Initiative: I-85 (frente D del encargo nocturno). Workflow: V2, proceso corto.
- Rama: `codex/i85-textos-lista`, desde `659ca8e61` (`origin/main`).
- Claim-Id: `73d98875-d1dd-4fd1-8512-5f6d763b5824`; reclamo `474eb9676`, primer push aceptado.
- Freeze: el contrato, §4 (sin documento de Freeze aparte, proceso corto).

## 2. Discovery

- `RackListBuilder.KindLabel` solo lo consume RACKLISTA (`RackInventarioCommands`). La página BOM usa `RackListBuilder.Build` para el nombre y las
  vistas, pero la etiqueta del tipo sale de su propia tabla (`RackBomPage.KindLabelOf`), que ya decía «Push Back».
- El tipo guardado de un Push Back es `RackEmbedDocument.KindPushBack` = `pushback`.
- `RACKCABECERANUEVO` (`RackCadCabeceraDoorCommands.InsertNewCabecera`) responde con `RackDoorRules.AnswerForNewRack`, y le pasa `null` como nombre
  cuando no colocó nada.
- I-79 (`feature/i79-l13-largueros-redondos-y-dinamico`, `f5c93d8f7`) añade una línea en `KindLabel` (la torre, antes de Mezzanine) y un método en
  `RackCadRackDoor.cs` (`PickTowerWriteRefusal`). No toca `RackCadCabeceraDoorCommands.cs` ni las pruebas que cambia I-85.

## 3. Rondas del Candidato

Pendiente.

## Validación conjunta del 2026-12-21

Tipo «Push Back» en RACKLISTA y aviso al cancelar una cabecera nueva.

Versión individual 8f83c6d43. Prevalece el [registro de validación conjunta](I-82-I-87-conjunta.md) para el candidato final y la autorización de integración.
