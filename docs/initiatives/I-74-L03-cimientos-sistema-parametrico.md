---
schema: rackcad-initiative/v2
id: I-74-L03
title: Ampliación del sistema paramétrico — Lote 03, cimientos para que todo parámetro sea vinculable (Selectivo)
type: architecture
status: claimed
workflow: V2
conceptual_initiative: I-74
delivery_unit: I-74-L03 (Lote 03)
archetype: NEW ARCHITECTURE
materiality: [M-01, M-02, M-03, M-04, M-05, M-06, M-07, M-08]
branch: architecture/ampliacion-sistema-parametrico-l03
base_branch: main
priority:
size:
depends_on: [I-74, I-74-L02]
conflicts_with: [architecture/ampliacion-sistema-parametrico-l02, architecture/workspace-persistente-rackcad-t6-lg, feature/selectivo-mezzanine]
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main (merge de I-74 Lote 01), apilada sobre la rama del Lote 02 por orden del Owner (merge 8ba58229, decisiones §11); se integra después del Lote 02; las intersecciones con la rama de Largueros se presentan antes de modificar; el editor clásico no gana funciones (ADR-0052)
context_packs: [architecture-kernel, system-selective, ui-editors, persistence, autocad-plugin]
consumes: [I-74 Lote 01 (Proposal V5, Freeze d598b519, integrado en 50bac487), I-74 Lote 02 (READY FOR OWNER VALIDATION, Candidato fb59d858; consumido desde su rama por orden del Owner, merge 8ba58229, decisiones §11)]
extends: [Linked Properties, Linked Properties — extension de I-74 (`selective.postPeralte`), Linked Properties — extension de I-74 Lote 02 (la reemplaza como punto de extension)]
introduces: [Selectivo Change Review]
discovery_ref: docs/initiatives/I-74-L03-discovery-delta.md
freeze_ref: docs/initiatives/I-74-L03-proposal-v3.md (Freeze 9b907794; acordada 2be7c388, blob a98a7b20)
freeze_delta_ref:
amendment_refs: [docs/initiatives/I-74-L03-A-1.md, docs/initiatives/I-74-L03-A-2.md, docs/initiatives/I-74-L03-A-3.md]
ov_assignment_ref: docs/initiatives/I-74-L03-proposal-v3.md §16.2
decision_refs: [docs/automation/decisions/I-74-L03.md]
evidence_ref: docs/automation/evidence/I-74-L03-evidence.md
automation_state_path:
requires_ci: true
requires_plugin_build: true
requires_autocad: true
requires_owner_decision: true
requires_owner_validation: true
automation:
  enabled: false
  auto_merge: false
  max_attempts: 3
---

# I-74-L03 — Ampliación del sistema paramétrico (ID22) — Lote 03, cimientos

Estado: **G1 y G2 CERRADOS; G3 ACEPTADO con una corrección, ya hecha (`70f3bfd3`, `8a5fb2ab`); conformidad final pendiente** ([Proposal V3-R1](I-74-L03-proposal-v3.md) congelada en `9b907794`; Architect `AGREED` en R4 y
R5; Coordinador en su ronda 7; [ADR-0055](../adr/0055-propiedades-vinculables-una-fila-validador-unico-e-insercion-acreditada.md) aceptado por el Owner;
[decisiones](../automation/decisions/I-74-L03.md) §§15-30; enmiendas [A-1](I-74-L03-A-1.md), [A-2](I-74-L03-A-2.md) y [A-3](I-74-L03-A-3.md) acordadas; [evidencia](../automation/evidence/I-74-L03-evidence.md)). [Discovery delta](I-74-L03-discovery-delta.md) cerrado. Por orden del Owner (decisiones §11)
el lote va apilado sobre el Lote 02 sin esperar su Owner Validation, y se integra después de él. Todo cambio congelable va por A-n
([INITIATIVE_LIFECYCLE](../INITIATIVE_LIFECYCLE.md) §6).
IMPLEMENTATION AUTHORIZATION = G3.

## 1. Identidad

Tercera unidad de entrega de la iniciativa conceptual `I-74` (ID funcional ID22), que sigue abierta (CD-I74-09). Abierta por orden directa
del Owner en el chat (caso (d) de [WORKFLOW](../WORKFLOW.md) §2), registrada en las [decisiones](../automation/decisions/I-74-L03.md) §1.
El identificador `I-74-L03` y la rama los propone la sesión; el Coordinador puede cambiarlos.

**El nombre «Lote 03» cambia de contenido.** Las decisiones del Lote 02 (§5) dejaban para «un Lote 03» el fondo de tarima y la altura del
larguero de piso, como preferencia del Owner. Esta unidad es otra cosa: los cimientos que piden la queja y el objetivo del Owner (§2). Supuesto
de la sesión, registrado en las decisiones §3: aquel contenido pasa a la tanda de activación 2 (§5) y su pregunta pendiente (CD-L02-19) se le
presenta al Owner en esa tanda.

Una unidad no consume el Freeze de una hermana hasta que este sea alcanzable desde `origin/main` (INITIATIVE_LIFECYCLE §2). El Lote 01 lo es
desde el merge `50bac487`. **El Lote 02 no lo es**: está en READY FOR OWNER VALIDATION. Este lote reutiliza su campo vinculable genérico, el
dominio por descriptor y la guarda en todas las rutas de escritura, así que su Freeze espera a que el Lote 02 se integre o a que el Owner
decida otra cosa. **El Owner decidió otra cosa** (2026-12-11, decisiones §11): el lote consume el Lote 02 desde su rama (merge `8ba58229`)
y se integra después de él. La rama `feature/selectivo-mezzanine` (I-75) cruza `SelectivePalletDesignDocument`, el borrador, el editor y la
revisión de alturas: la unidad que integre segunda repite DC-01..06 en lo que se cruza (CD-L03-48).

Arquetipo y materialidad: **NEW ARCHITECTURE**, M-01..M-08, confirmados por el Coordinador para U1 (CD-L03-13, CD-L03-35).

## 2. Objetivo del lote (propuesto; lo confirma el Discovery delta)

El objetivo del Owner es que **todo parámetro sea vinculable** a una variable de proyecto o a una fórmula, y que cada parámetro nuevo deje de
costar un lote entero. Los Lotes 01 y 02 hicieron vinculables tres propiedades; el Selectivo tiene 94 parámetros autorados
([evidencia](../automation/evidence/I-74-L03-evidence.md) §3). Este lote construye, una sola vez, lo que falta para que activar un parámetro sea
una entrada de catálogo:

1. **Validación genérica antes y después.** Un validador puro sobre (diseño resuelto + catálogo) que devuelve todos los defectos con su lugar
   (fondo, frente, nivel, poste, cabecera). Toda escritura que cambie valores efectivos rechaza solo los defectos nuevos. Sustituye a las listas
   a mano de propiedades que disparan cada guarda.
2. **Vínculos con lugar.** Una propiedad puede vincularse en un rack, un fondo, un frente, una celda, un poste o una cabecera, con reglas para
   cuando ese elemento se agrega o se quita.
3. **Borrador y ventana desde el catálogo.** El borrador y los campos de la ventana se generan de los descriptores (valor, nombre, unidad,
   dominio, nota), sin una rama por propiedad.
4. **Vincular desde el borrador.** Un rack nuevo, una copia de «Duplicar» y una plantilla de biblioteca admiten vínculos; la inserción los
   escribe. Revierte CD-I74-08 por orden del Owner (decisiones §1).
5. **Pruebas y OV por catálogo.** Un juego de pruebas de contrato que recorre todos los descriptores, y una guía OV por familia de parámetros.

**Partición decidida por el Owner** ([decisiones](../automation/decisions/I-74-L03.md) §7, CD-L03-26): los cimientos se entregan en tres
unidades. **Esta unidad es la U1**: los objetivos 1, 3, 4 (rack nuevo y «Duplicar») y 5 de arriba. Su primer consumidor lo acotó el Owner
(decisiones §9, CD-L03-36): el saque del tope y la longitud y el primer nivel del desviador. U1 incluye además el aviso de alturas al cambiar
la holgura vertical, a mano y por variable (CD-L03-37). El objetivo 2 (vínculos por elemento) es la U2, con el fondo de tarima y la altura del larguero de piso como primer
consumidor; las plantillas con vínculos son la U3, con su ADR. U2 y U3 se reclaman con orden propia del Owner.

## 3. No-objetivos

Activar parámetros nuevos más allá del primer consumidor de U1 (eso son las tandas de §5); vínculos por elemento (U2) y plantillas con
vínculos (U3); otros sistemas (Dinámico, Push Back,
Cama, Cantilever), salvo que el Discovery muestre que el descriptor genérico debe nacer ya independiente del sistema; variables que no sean
longitudes (elecciones, sí/no, conteos); el editor clásico (ADR-0052); motor de expresiones o registro de variables nuevos.

## 4. Coordinación

Intersecciones observadas en el reclamo: [evidencia](../automation/evidence/I-74-L03-evidence.md) §2.

## 5. Plan de activación posterior (propuesta de la sesión, fuera de este lote)

Después de los cimientos, activar por tandas, cada una con un proceso ligero (decisión pendiente del Owner, decisiones §2, punto 4):
1. Las medidas por rack que faltan tras U1: el ancho de parrilla (CD-L03-36).
2. Las medidas por fondo, frente y celda; aquí entran el fondo de tarima y la altura del larguero de piso.
3. Cabecera y poste.
4. Elecciones y sí/no, si el Owner las quiere; necesitan variables que no sean longitudes.
5. Los otros sistemas, cada uno con su descriptor y un mapa de vínculos en su formato guardado.
