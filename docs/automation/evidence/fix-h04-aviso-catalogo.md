# fix/h04-aviso-catalogo · H04, parcial

**Base:** `955f12240`. **Estado:** preparado en local, sin compilar ni probar sobre esta base. No está publicado.

**Unidad:** `fix-h04-aviso-catalogo`, un `fix/` puntual (WORKFLOW §2, caso b), sin iniciativa ni commit de reclamo. **Claim-Id:** no tiene.

## Fallo

Si el catálogo no se podía leer o llegaba vacío, la ventana RackCad mostraba listas de piezas vacías sin decir por qué. Además, una cabecera
abierta en «Plantillas de dibujo» conservaba esas listas vacías aunque el catálogo ya estuviera reparado (H04-R1).

## Arreglo

- El fallo de carga queda en el registro, una vez por causa.
- «Nuevo», «Variables» y «Plantillas de dibujo» avisan con un texto por causa, sin rutas: no se pudo leer, está vacío o no trae perfiles.
- «Variables» vuelve a llenar sus listas al leer de nuevo, y una cabecera abierta en «Plantillas de dibujo», al volver a entrar en la página.
  Conserva sus cambios, y un catálogo malo no sustituye a uno bueno.
- No cambia `assets/`, el Plugin, el formato guardado ni ningún dibujo.

## Fuera de alcance

- **«Editar aquí»:** abrir un rack existente con el catálogo mal sigue sin avisar. Depende de I-95. **Por eso esta unidad no cierra H04.**
- Mientras la cabecera ocupa la página, el aviso no se ve.
- Si falta un solo tipo de perfil no hay aviso.
- Si al abrir la cabecera faltaba toda la carpeta del catálogo, sus plantillas de cabecera no se releen hasta cerrarla y abrirla.

## Antecedente, que no acredita esta base

Los mismos cambios de `src/` y `tests/` pasaron un turno focal el 2026-12-30 sobre `3a401de9a`, en el commit local `5d9ca0b53`: RED de tres
pruebas y de una, por el motivo esperado; Core 206/0/0, UI 203/0/0 y tres pruebas de ventana. Revisión independiente conforme.

## Evidencia sobre esta base

Pendiente: RED, focales, Core y UI completas con y sin `Legacy`, builds Debug de UI y de Plugin, CI de push, cobertura, revisión y recorrido en
AutoCAD. Se anota en el cierre documental, con el SHA del Candidato.

## Lo que no lleva un arreglo puntual

Discovery, Freeze, revisión del Architect, READY-01 a READY-09, fila en ROADMAP y tag de integración, como los `fix/` puntuales anteriores.
