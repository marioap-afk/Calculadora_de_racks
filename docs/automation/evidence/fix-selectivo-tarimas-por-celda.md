# Evidencia — Selectivo: elegir en qué celdas se dibujan las tarimas

Fecha: 2026-12-29. Workflow V2, arreglo puntual (WORKFLOW §2, caso b), sin iniciativa ni commit de reclamo.

- **Unidad:** `fix-selectivo-tarimas-por-celda`. **Claim-Id:** no tiene. **Origen:** ID2 del registro del Owner.
- **Se entrega en** `fix/cambios-datos-dibujo-y-copias`, local, sobre `main` `8a95e885c`.
- **Guía de la validación:** [fix-selectivo-tarimas-por-celda-ov-guide.md](fix-selectivo-tarimas-por-celda-ov-guide.md).

## 1. Qué entra

«Mostrar tarimas» era un solo sí o no de todo el rack: no se podía dejar libre una posición, por ejemplo para un puente. Ahora cada celda
(fondo, frente y nivel) tiene «Dibujar tarimas», también la del piso y la de un medio frente.

- **Es solo dibujo.** No cambian el BOM, los largueros, los claros ni las posiciones de tarima.
- **Frontal:** quita solo las tarimas de la celda elegida. **Lateral:** en el corte entre dos frentes se sigue viendo la del vecino que sí
  la dibuja. **Cada fondo** tiene su propia elección.
- **Guardado:** el campo solo se escribe cuando es «No». Un rack que no lo usa guarda lo mismo que antes, y uno anterior se abre con todas.
- **Plantillas:** no dan ni borran la elección, y el nivel sigue vinculado a la suya.
- **Editor clásico:** no lo muestra, pero lo conserva al editar una celda.

**Fuera:** los frentes en blanco. No forman parte de esta entrega.

## 2. Evidencia previa

Focales sobre los SHA locales, anteriores al cambio de base. **Orientan; no acreditan el Candidato** (AGENTS.md, «Reutilización de evidencia»).

| SHA | Lote | Resultado |
|---|---|---|
| `c9ce612ce` | Core: tarimas por celda, lateral, frontal, largueros por lado | 85 de 85 |
| `c9ce612ce` | Core: BOM, plantillas, estado del editor, documento, tarimas | 119 de 119 |
| `c9ce612ce` | Ventana: tarimas por celda, fidelidad del editor | 27 de 27 |
| `1c090f451`, unión con los demás arreglos | Core, focales de toda la entrega | 5375 de 5375 |
| `1c090f451` | Ventana, focales de toda la entrega | 253 de 253 |

- Las tres primeras filas son lo declarado por el autor; no se conservan sus salidas. Las dos últimas tienen sus registros guardados.
- **RED:** 10 de 10 pruebas nuevas fallaban sin la implementación, según el autor.
- **Revisión independiente** de `c9ce612ce`: conforme, sin hallazgos que bloqueen.

## 3. Validación exacta: pendiente

Sobre el SHA que se declare Candidato, con el árbol limpio y con turno de máquina: builds, Core Full, UI Full, CI de la rama, cobertura y Owner
Validation.

**Sin medir:** qué hace una versión anterior de RackCad con un dibujo que lleve este campo.

## 4. Lo que no lleva un arreglo puntual

Discovery, Freeze, revisión del Architect, READY-01 a READY-09, fila en ROADMAP y tag de integración.
