# I-72 — Evidencia de la unidad (cabecera estructural atornillada)

Unit / Initiative / Workflow: `I-72` / I-72 / V2. Claim-Id `35247a67-2e2f-4082-9742-98474ede1679`.
Reclamo `f3bd52fdf4dd79c07616559277a43ae37bc710c1`, base `origin/main` `a0e12832f636eebf8787171d81db420641a67561`.

Cada afirmación se etiqueta `MEASURED`, `RECONSTRUCTED`, `INFERENCE` o `UNKNOWN` (LIFECYCLE §4).

## 1. Reclamo y clasificación

- MEASURED: `git fetch` el 2026-11-29; `origin/main` = `a0e12832` (merge de I-71).
- MEASURED: antes del reclamo, `I-72` no tenía rama, contrato, evidencia ni tag en `origin`. La búsqueda de `I-72` como palabra dio
  cero resultados en `origin/main` y uno en las cinco ramas remotas: una fila de tabla ficticia dentro de una prueba de la herramienta
  de I-62 (`architecture/portabilidad-coordinador-principal`, `test_bmin_facts.py`), que no reclama nada.
- MEASURED: el push del reclamo fue aceptado sin force (`[new branch]`).
- MEASURED: `integration/I-56` es un tag anotado con `WORKFLOW_V2_EFFECTIVE_SHA` y la pausa terminada (`end=2026-09-17T22:30:00Z`);
  `8a021fb6` es ancestro de la base.
- **Clasificación T4**: reclamo posterior a la activación, base que contiene el SHA efectivo, sin pausa. Si el Discovery muestra que
  la unidad consume un diseño V1 integrado, pasa a T7; en los dos casos es V2.
- Sesión: `claude-fable-5-2`, effort `xhigh` (observado con `get_session("self")`; ver [decisiones](../decisions/I-72.md) §2).

## 2. Ramas activas e intersecciones observadas en G0 (preliminar, no es DC-07)

MEASURED sobre `origin` el 2026-11-29, con `git diff --name-only origin/main...origin/<rama>`:

| Rama | Unidad | Toca `assets/catalogs/` | Otras intersecciones con el alcance de I-72 |
|---|---|---|---|
| `feature/selectivo-catalogo-componentes` | I-69 | no en su punta (solo su evidencia) | su alcance pendiente (seguridad y renombres) usa los mismos catálogos |
| `architecture/workspace-persistente-rackcad-t6-lg` | Largueros (I-64 T6) | no | ventana RackCad (`RackCadWindowView.xaml`, `RackCadWindowViewModel*.cs`, `RackCadLibraryViewModel.cs`) y `Plugin/Drawing/StructuralSections/LargueroPieceMaterializer.cs` |
| `architecture/portabilidad-coordinador-principal` | I-62 | no | `docs/ROADMAP.md` |
| `feature/rackmirror-espejo-semantico` | I-52 | no | `docs/ROADMAP.md`, `docs/HANDOFF.md` |
| `fix/placedclone-copia-anotaciones` | I-66 | no | `docs/ROADMAP.md` |

Ninguna rama activa lleva cambios sin integrar en `assets/catalogs/`. La intersección con Largueros es de producto y se resuelve
antes de implementar, no en G0.
