---
schema: rackcad-initiative/v2
id: I-78-L02
title: Mezzanines — piezas de acceso compartidas y página «Mezzanine»
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-78
delivery_unit: I-78 Lote 2 (piezas de acceso y orilla compartidas con I-79, y la página «Nuevo › Mezzanine» que calcula las piezas de un piso y dibuja su planta como esquema suelto)
archetype: FEATURE
materiality: [M-04]
branch: feature/i78-l02-mezzanine
base_branch: main
priority:
size:
depends_on: []
conflicts_with: []
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama propia desde main (bc4b0e80), independiente del Lote 1 (feature/i78-larguero-de-un-lado) para que I-79 pueda tomar las piezas compartidas con merge --no-ff sin llevarse el larguero de un solo lado; la fila de ROADMAP choca con la del Lote 1 al integrar (conflicto de una línea)
context_packs: [ui-editors]
consumes: []
extends: []
introduces: ["Systems/Shared/Access", "Página «Mezzanine» (RACKMEZZANINE)", "ADR-0072"]
discovery_ref: docs/ideas-futuras.md (I-78 — hacia un módulo de mezzanine, en la rama del Lote 1)
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-78-L02-mezzanine-piso-y-accesos.md §6
decision_refs: [docs/automation/decisions/I-78-L02.md, docs/adr/0072-piezas-de-acceso-compartidas.md]
evidence_ref: docs/initiatives/I-78-L02-mezzanine-piso-y-accesos.md §7
---

# I-78 Lote 2 — Piezas de acceso compartidas y página «Mezzanine»

## 1. Por qué

Orden del Owner del 2026-12-17: avanzar toda la noche hacia el módulo de mezzanines completo, sin esperar su aprobación (cita literal en
[decisiones](../automation/decisions/I-78-L02.md) §1). El Lote 1 (larguero de un solo lado) quedó en READY FOR OWNER VALIDATION. Este lote
es el segundo paso de la propuesta del módulo: el piso, sus orillas y sus accesos.

## 2. Qué hace

1. **Piezas compartidas** (ADR-0072), en `Systems/Shared/Access`: barandal por tramos, escalera recta con descansos, escala marina con jaula,
   piso por paneles, puerta de tarima y los bloques provisionales de planta. La torre de picking (I-79) las reutiliza.
2. **Página «Nuevo › Mezzanine»** (orden `RACKMEZZANINE`), como la de «Perfil estructural» y la de la torre: un piso rectangular con su
   altura, su tipo de piso y sus paneles, su apoyo (sobre racks o estructura propia con columnas, vigas y vigas secundarias), el barandal por
   lado y una tabla de accesos (escalera, puerta de tarima, escala marina, hueco) por lado y posición. La página revisa las reglas, lista las
   piezas y dibuja la planta.
3. **«Insertar en el dibujo…»** (`RACKMEZZANINEINSERTAR`): pide el punto y dibuja la planta como un **esquema suelto** (un bloque, un «U» lo
   deshace), con los postes, las puertas, las escalas y las columnas como bloques con el nombre del catálogo.

## 3. Qué no hace (lotes siguientes)

- No se guarda como sistema (`RackSystemKind`), no se reabre con RACKEDITAR y no entra al BOM calculado: Lote 3.
- No dimensiona perfiles ni revisa cargas (diferido por el Owner).
- No une el piso con los racks del dibujo (filas que conocen sus pasillos): lote posterior.
- Solo pisos rectangulares y escaleras rectas.

## 4. Lo que no cambia

Nada guardado cambia: la página no escribe datos de rack. Los dibujos existentes no se tocan.

## 5. Pruebas

Núcleo (piezas, reglas, lista de piezas, planta, puerta) en `RackCad.Tests`; la página en `RackCad.UI.Tests` (corre en CI).

## 6. Validación del Owner

Guía corta en [decisiones](../automation/decisions/I-78-L02.md) §6, con el DLL Debug de su propia carpeta. La Owner Validation y la
integración a `main` son solo del Owner.

## 7. Resultado

**NO APROBADO por el Owner (2026-12-18). No integrar.** El Owner pidió un mezzanine **modulado**: filas de racks hechas con cabeceras y
largueros, que cargan los pisos, con elementos estructurales (HSS o IPR) solo en ciertas zonas. Este lote hace otra cosa: una plataforma
rectangular con sus accesos. No se siguió lo ya aprendido en `docs/guias/entrepiso-selectivo.md`. La rama se conserva sin integrar y el
módulo se replantea sobre el rack Selectivo. Lo que sigue queda como registro de lo que se entregó.

- **Candidato `b154fa494`**: CI verde en los cuatro trabajos (ejecución 50257799133). Commits de la rama: `1964ccabd` (reclamo),
  `c59d43874` (piezas compartidas), `003fd15fd` (la página) y `b154fa494` (correcciones de la revisión). Encima, solo documentos.
- **Pruebas:** Core completa local 22 868 correctas, 0 fallos (403 omitidas, como siempre); la suite de ventana corrió en CI, no en
  este equipo, para no robar el foco.
- **Revisión independiente:** 3 hallazgos medios y 5 bajos, todos corregidos ([decisiones](../automation/decisions/I-78-L02.md) §3).
- **Prueba en el motor de AutoCAD, sin pantalla:** un `accoreconsole` propio, con perfil aislado, dibujó el ejemplo, un piso con
  accesos en los cuatro lados y un SCP girado; todo pasó (decisiones §3). La ventana, el punto en pantalla y el «U» no se probaron en un
  AutoCAD con este DLL.
- **DLL Debug:** `D:\i78-l02-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll` (worktree separado, detached en
  `b154fa494`; ProductVersion `1.0.0+b154fa494…`), SHA-256 `1823FDCD73133C3635B64E0E8BFCA8CBE6702601DB05096D84E2EF4D6CC7AD0E`.
- **Guía:** [decisiones](../automation/decisions/I-78-L02.md) §6, ocho casos.
- **Bloques simulados:** cuatro, en la [lista de bloques provisionales](../automation/evidence/I-78-bloques-provisionales.md).
- **Compartido con I-79:** las piezas de `Systems/Shared/Access`; la torre de picking las toma con `merge --no-ff` de esta rama.
