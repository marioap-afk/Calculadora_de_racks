---
schema: rackcad-initiative/v2
id: I-78-L03
title: Mezzanines — el mezzanine guarda su diseño y se actualiza en su lugar
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-78
delivery_unit: I-78 Lote 3 (el bloque del mezzanine guarda su diseño; «Traer del dibujo…» lo vuelve a abrir en la página y «Actualizar en el dibujo» lo redibuja en su lugar)
archetype: FEATURE
materiality: [M-04]
branch: feature/i78-l03-mezzanine-guardado
base_branch: feature/i78-l02-mezzanine
priority:
size:
depends_on: [I-78-L02]
conflicts_with: []
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama sobre la punta del Lote 2 (f9fd560a6), que sigue en READY FOR OWNER VALIDATION; se integra después del Lote 2 o junto con él. La fila de ROADMAP va debajo de la del Lote 2.
context_packs: [ui-editors]
consumes: []
extends: [I-78-L02]
introduces: ["RACKMEZZANINEABRIR", "RACKMEZZANINEACTUALIZAR", "Xrecord RACKCAD_MEZZANINE", "ADR-0074"]
discovery_ref: docs/initiatives/I-78-L02-mezzanine-piso-y-accesos.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-78-L03-mezzanine-guardado.md §6
decision_refs: [docs/automation/decisions/I-78-L03.md, docs/adr/0074-el-mezzanine-guarda-su-diseno-en-su-bloque.md]
evidence_ref: docs/initiatives/I-78-L03-mezzanine-guardado.md §7
---

# I-78 Lote 3 — El mezzanine guarda su diseño y se actualiza en su lugar

## 1. Por qué

Es la misma orden del Owner que en el Lote 2: avanzar toda la noche hacia el módulo de mezzanines completo. La cita literal está en las
[decisiones](../automation/decisions/I-78-L03.md) §1.

En el Lote 2, un mezzanine dibujado ya no se podía cambiar. Este lote lo vuelve editable.

## 2. Qué hace

1. **El bloque guarda el diseño.** Al insertar, la definición del bloque guarda el diseño del piso con la clave propia
   `RACKCAD_MEZZANINE` ([ADR-0074](../adr/0074-el-mezzanine-guarda-su-diseno-en-su-bloque.md)).
2. **«Traer del dibujo…»** (`RACKMEZZANINEABRIR`) pide elegir un mezzanine en AutoCAD y pasa su diseño a la página. El dibujo no cambia.
3. **«Actualizar en el dibujo»** (`RACKMEZZANINEACTUALIZAR`) redibuja en su lugar el bloque al que está ligada la página:
   - todas sus copias cambian;
   - los bloques del usuario no se tocan;
   - un «U» lo deshace.
4. **La página dice a qué bloque está ligada.** Es el último que insertó, trajo o actualizó, y solo en ese dibujo.

## 3. Qué no hace (lotes siguientes)

- No es un `RackSystemKind`: no sale en la lista de racks, no se abre con RACKEDITAR y no entra al BOM calculado.
- No dimensiona perfiles ni revisa cargas (diferido por el Owner).
- Solo pisos rectangulares y escaleras rectas.

## 4. Lo que no cambia

- Los racks y sus datos no cambian: la clave del mezzanine es otra.
- `RackBlockData` gana una sobrecarga con la clave, y la de los racks sigue igual.
- Los dibujos existentes no se tocan. Un bloque sin diseño nunca se redibuja.

## 5. Pruebas

- **Núcleo**, en `RackCad.Tests`: el formato y la puerta, y las guardas del Plugin por su código.
- **La página**, en `RackCad.UI.Tests` (corre en CI).
- **El motor de AutoCAD sin pantalla:** un `accoreconsole` propio con perfil aislado.

## 6. Validación del Owner

La guía corta está en las [decisiones](../automation/decisions/I-78-L03.md) §6, con el DLL Debug de su propia carpeta. La Owner
Validation y la integración a `main` son solo del Owner.

## 7. Resultado

**NO APROBADO por el Owner (2026-12-18). No integrar.** El Owner pidió un mezzanine **modulado**: filas de racks hechas con cabeceras y
largueros, que cargan los pisos, con elementos estructurales (HSS o IPR) solo en ciertas zonas. Este lote hace otra cosa: una plataforma
rectangular con sus accesos. No se siguió lo ya aprendido en `docs/guias/entrepiso-selectivo.md`. La rama se conserva sin integrar y el
módulo se replantea sobre el rack Selectivo. Lo que sigue queda como registro de lo que se entregó.

- **Candidato:** `df31841a7`.
  - CI 50265818591: las cuatro tareas en verde.
  - Suite completa del núcleo: 22 901 correctas, 0 con error.
- **Revisión independiente:** sin hallazgos que dañen dibujos. Lo corregido está en las
  [decisiones](../automation/decisions/I-78-L03.md) §3.
- **Smoke en el motor de AutoCAD sin pantalla:** ALL PASS.
- **DLL:** `D:\i78-l03-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`.
  - SHA-256 `33D1D32B1F73B5C3340C37703B18C9719CA088AC97E0E2169F3EE7520EEBE15A`.
  - Guía: [decisiones](../automation/decisions/I-78-L03.md) §6.
