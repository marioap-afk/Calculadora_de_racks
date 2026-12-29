# I-62 · E1 — Evidencia de la unidad de entrega

```text
Unit / Initiative: I-62-E1 / I-62      Workflow: V2
Claim-Id: 60e8c527-0460-47cd-845a-be7c3417684e
Reclamo: 7eec96cf44414bbafec48b8abd17bf9527e3b87d
Base: origin/main 3a401de9a5dc304ce89dc8b28e2f76c79e0238d9
Rama: architecture/i62-e1-estado-reanudable
Diseño: docs/initiatives/I-62-A-8.md, blob d2b319ff10fd5b83bd997865a840daebf99ca654, AGREED
Freeze de I-62: en su rama, blob 0f6b860837e2478db8525e1fb30a485bc4646816; esta unidad no lo cambia
Gate E1: GATE PASS sobre a08afecc17ee69ed95c7a85508dad47e788a35b4, en la rama de I-62
Ronda 1: 9c32dac7f8455b02c327abead811d1b1c42e6622, sustituida para versionar D-1 y PF-1
Ronda 2: fafb8095c482e0ece796998e42dc1a6360010a88
FINAL_CANDIDATE_SHA: fafb8095c482e0ece796998e42dc1a6360010a88, declarado el 2026-12-29
Conformidad: Architect CONFORMING y Coordinator conforme, sobre ese SHA
OV-I62-E1: aprobada por el Owner sobre ese SHA, 2026-12-29
Tag: integration/I-62-E1, con el merge, su CI y la cobertura
```

[Diseño](../../initiatives/I-62-A-8.md) · [Decisiones, con las palabras del Owner](../decisions/I-62-E1.md)

## Alcance

Seis archivos frente a `main`, solo con líneas añadidas. Nada en `src/`, catálogos ni CI. Tres son idénticos a los del cierre de E1:

| Archivo | Blob |
|---|---|
| `eng/automation/initiative-state.ps1` | `f3516784e8b1e67ef298087ea1f0ccd30bed6f12` |
| `tests/RackCad.Tests/InitiativeStateScriptTests.cs` | `55bf4a2cf19a44757e03fd94dd0ad350079d87b8` |
| `docs/initiatives/I-62-A-8.md` | `d2b319ff10fd5b83bd997865a840daebf99ca654` |

`CLAUDE.md` y `docs/AUTOMATION_PLAN.md` reciben los textos exactos de A-8 §2 (h). El sexto es el registro de decisiones.

## Evidencia sobre el Candidato

Árbol limpio, Windows, SDK 8.0.423.

| Comprobación | Resultado |
|---|---|
| Focales de E1 | 21 de 21 |
| Core Full local | 24 258 superadas, 0 fallos, 403 omitidas. TRX `fce9271b563756846e5f38c0a0bf4e50ff4ba80391443bd085f682c004fceae0` |
| UI Full local | Segunda corrida: 4 438 superadas, 0 fallos, 34 omitidas. Abajo, las dos |
| Compilación Debug de UI y Plugin | 0 errores, 0 advertencias. `RackCad.Plugin.dll`: `b986c660ecf32e21fb81a969ea8e82b21e81c2da2de869fba030e823ac7ffab9` |
| CI de `push` | [52373035559](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/52373035559), primer intento, seis trabajos en verde |
| Cobertura | [52373052940](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/52373052940), medida sobre este SHA: 93.12 % de líneas y 81.49 % de ramas |
| PF-1 | PASS en I-62, I-66 e I-52, y en tres worktrees adicionales. **I-64 e I-65 ya no existen y no se probaron** |

Las huellas son SHA-256. Los TRX y los registros se conservan fuera del repositorio.

## UI Full: dos corridas

| | Corrida 1 | Corrida 2, la aceptada |
|---|---|---|
| Horario, 2026-12-28 | 13:59:14 a 14:31:55 | 14:40:34 a 15:02:37 |
| Resultado | 4 437 superadas, **1 fallo**, 34 omitidas | 4 438 superadas, **0 fallos**, 34 omitidas |
| TRX | `108ba1608487998ca9898c90f0e0c8bc8d71514cef6c12cc8f079552019de271` | `85868042e086aeaf241c296799e93e59dc98d8c650a31c7c6e35cb76c23859fd` |
| Otra actividad en el equipo | Focales y Core Full | Otro proceso de pruebas en 8 de 63 muestras, de 14:56 a 15:02 |

- **El fallo:** `RackCadLargueroWorkbenchTests.AnEmptyListOfMensulasLooksActiveAndAsksForOne` no encontró la sección AISC `C10X15.3`. Esta unidad no toca
  esa prueba ni su página.
- **La corrida 2 coincide con el CI** del mismo SHA en las 4 472 pruebas, comparadas por nombre y resultado.
- **Diagnóstico:** 60 repeticiones de la prueba sola y 150 junto a siete clases que coincidieron con el fallo, sin ninguno. Dos condiciones provocadas dan el
  mismo síntoma: que el catálogo AISC no se pueda leer, o que la prueba entre a mitad de un cálculo de diseño del hilo de ventanas compartido.
- **Causa no demostrada.** Nada prueba que ocurriera alguna de las dos. La carga de Core Full es posible, no probada.
- **Aislamiento:** las corridas fueron en un escritorio de Windows aparte. El muestreo, cada medio segundo, no vio ventanas de prueba en el del Owner.

## Desviaciones y límites

- **D-1, NON-MATERIAL, aceptada:** el script no distingue mayúsculas en `state` y `gate`.
- **PF-1** cubre tres de los cinco worktrees que nombra A-8, con la aceptación del Owner.
- **PF-2:** la sesión la abrió Orca y no el Owner; aceptado.
- **La fila de ROADMAP se crea en el cierre.** WORKFLOW §2 la pide al abrir, y A-8 limitaba la entrega a unos registros mínimos.
- **Sin validación en AutoCAD:** no cambia ningún dibujo.

## Métricas

| Rondas de Candidato | Fallos de Full local | Tiempo activo | Coste de agentes |
|---|---|---|---|
| 2 | 1, no determinista | UNKNOWN | UNKNOWN |

## Cierre

El commit de cierre solo toca `docs/` y se acredita con su propia CI
([ADR-0083](../../adr/0083-el-cierre-documental-se-acredita-con-su-ci.md)). El merge, su CI y la cobertura posterior van en el tag.
