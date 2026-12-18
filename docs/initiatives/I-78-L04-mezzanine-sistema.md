---
schema: rackcad-initiative/v2
id: I-78-L04
title: Mezzanines — el mezzanine es un rack del dibujo, con su BOM
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-78
delivery_unit: I-78 Lote 4 (el mezzanine insertado es un rack del dibujo, con su tipo, su nombre y su identidad; sale en la lista de la ventana y en el BOM, y se copia con RACKDUPLICAR; la página lo sigue reabriendo y actualizando)
archetype: EXTENSION
materiality: [persistence, drawing-format]
branch: feature/i78-l04-mezzanine-sistema
base_branch: feature/i78-l03-mezzanine-guardado
priority:
size:
depends_on: [I-78-L03, I-79-L04]
conflicts_with: []
hot_files: [src/RackCad.Domain/Systems/Shared/RackSystemKind.cs, src/RackCad.Application/Systems/Shared/SystemRegistry.Default.cs, src/RackCad.Application/Persistence/RackEmbedDocument.cs, src/RackCad.Application/Persistence/RackProjectDocument.cs, src/RackCad.Application/Systems/Shared/AuthoredRawReader.cs, src/RackCad.Plugin/KindHandlers/KindHandlerRegistry.cs, docs/ROADMAP.md]
coordination_strategy: rama sobre la punta del Lote 3 (80ec304bb) con un merge --no-ff de los commits publicados del Lote 4 de I-79 (8dfc9315a y fb335dd55), que hacen de la torre un rack; el mezzanine se agrega DESPUÉS de la torre en cada registro compartido (PickTower = 7, Mezzanine = 8). Se integra después del Lote 3 de I-78 y del Lote 4 de I-79, o junto con ellos.
context_packs: [persistence, autocad-plugin, ui-editors]
consumes: [I-79 Lote 4 (la torre guardada; commits publicados 8dfc9315a y fb335dd55 de feature/i79-l04-la-torre-guardada)]
extends: [I-78-L03]
introduces: ["RackSystemKind.Mezzanine", "Envoltura «mezzanine» con la vista «mezzanine-planta»", "MezzanineDocument 1.0", "BOM del mezzanine", "Nombre automático «Mezzanine N»", "ADR-0075"]
discovery_ref: docs/automation/decisions/I-78-L03.md §4
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/automation/decisions/I-78-L04.md §6
decision_refs: [docs/automation/decisions/I-78-L04.md, docs/adr/0075-el-mezzanine-es-un-rack-guardado.md]
evidence_ref: docs/initiatives/I-78-L04-mezzanine-sistema.md §7
---

# I-78 Lote 4 — El mezzanine es un rack del dibujo, con su BOM

## 1. Por qué

Es la misma orden del Owner que en los Lotes 2 y 3: avanzar toda la noche hacia el módulo de mezzanines completo. La cita literal está en las
[decisiones](../automation/decisions/I-78-L04.md) §1.

El Lote 3 dejó pendiente «el mezzanine como `RackSystemKind`», con la lista de racks y el BOM, para después del Lote 4 de I-79 (la torre
guardada), que hace lo mismo con la torre y toca los mismos archivos. Ese lote ya está publicado; este toma sus commits y su patrón.

## 2. Qué hace

1. **El mezzanine es un rack del dibujo** ([ADR-0075](../adr/0075-el-mezzanine-es-un-rack-guardado.md)). Al insertarlo, su bloque lleva los
   datos de rack de RackCad: su tipo (`RackSystemKind.Mezzanine`), su identidad, su nombre y su diseño.
2. **Su nombre.** El de la página; si se deja en blanco o con el del ejemplo («MEZZANINE 1»), el automático: «Mezzanine 1», «Mezzanine 2»…
   El título dibujado y el nombre del bloque llevan ese nombre.
3. **Sale en la lista de la ventana** como «Mezzanine», con su nombre.
4. **Sale en el BOM** (la página «BOM» y RACKBOMTOTAL): un componente «Mezzanine» por piso, con las piezas que la página lista: piso,
   estructura, barandal, escaleras, puertas y escalas. Sin pesos ni precios.
5. **Se copia** con RACKDUPLICAR: la copia es otro mezzanine, con otra identidad y otro nombre, también en su título.
6. **La página lo sigue reabriendo y actualizando** («Traer del dibujo…» y «Actualizar en el dibujo»). Actualizar conserva sus propiedades
   personalizadas y su nombre.
7. **Los bloques del Lote 3 se siguen abriendo.** Al actualizarlos se vuelven racks y su clave vieja se borra.
8. **Lo que todavía no hace dice por qué:** RACKEDITAR dice dónde se cambia, y el almacén y RACKLAYOUT dicen que el mezzanine es un piso sobre
   los racks.

## 3. Qué no hace (lotes siguientes)

- No dimensiona perfiles ni revisa cargas (diferido por el Owner); el BOM cuenta piezas.
- No entra a la biblioteca de diseños ni a RACKPROYECTAR.
- Solo pisos rectangulares y escaleras rectas.

## 4. Lo que no cambia

- Los racks y sus archivos: el lugar nuevo del contenedor de proyecto solo se escribe para un mezzanine, y los demás tipos conservan sus bytes.
- Los números de los tipos anteriores (la torre sigue en 7).
- Los dibujos existentes: un bloque del Lote 3 solo cambia cuando el usuario lo actualiza.

## 5. Pruebas

- **Núcleo**, en `RackCad.Tests`: el documento campo por campo, sus nombres en disco, lo que no se lee, la envoltura, el nombre, el lector de
  lo que guarda un bloque (rack o Lote 3), la copia, el BOM contra la página y las guardas del Plugin por su código.
- **La página y la ventana**, en `RackCad.UI.Tests` (las que abren ventanas corren en CI).
- **El motor de AutoCAD sin pantalla:** un `accoreconsole` propio con perfil aislado.

## 6. Validación del Owner

La guía corta está en las [decisiones](../automation/decisions/I-78-L04.md) §6, con el DLL Debug de su propia carpeta. La Owner
Validation y la integración a `main` son solo del Owner.

## 7. Resultado

**NO APROBADO por el Owner (2026-12-18). No integrar.** El Owner pidió un mezzanine **modulado**: filas de racks hechas con cabeceras y
largueros, que cargan los pisos, con elementos estructurales (HSS o IPR) solo en ciertas zonas. Este lote hace otra cosa: una plataforma
rectangular con sus accesos. No se siguió lo ya aprendido en `docs/guias/entrepiso-selectivo.md`. La rama se conserva sin integrar y el
módulo se replantea sobre el rack Selectivo. Lo que sigue queda como registro de lo que se entregó.

- **Candidato:** `baa0ab2b2`.
  - CI 50283798269: las cuatro tareas en verde.
  - Suite completa del núcleo: 23 122 correctas, 0 con error.
- **Revisión independiente:** sin hallazgos que dañen dibujos. Lo corregido está en las
  [decisiones](../automation/decisions/I-78-L04.md) §3.
- **Smoke en el motor de AutoCAD sin pantalla:** ALL PASS.
- **DLL:** `D:\i78-l04-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`.
  - SHA-256 `4ED219C554E8115B06943D599F9D117C5B650C16D2C426DC4DD37DC74A758BBA`.
  - Guía: [decisiones](../automation/decisions/I-78-L04.md) §6. Trae también los Lotes 2 y 3.
