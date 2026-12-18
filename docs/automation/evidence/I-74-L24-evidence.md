# Evidencia — integración de I-74-L24 (las variables de una plantilla, dentro de su tabla)

Fecha: 2026-12-18. Workflow V1 (§4.5). La escribe la sesión que hizo el lote.

## 1. Órdenes del Owner

- Owner Validation: «Listo, funciona bien» ([decisiones](../decisions/I-74-L24.md) §8).
- Integración: «Sí, intégralo» ([decisiones](../decisions/I-74-L24.md) §9).

## 2. Qué entra

La rama `feature/i74-l24-variables-en-tabla-de-plantillas`, que salió de `main` `bc4b0e80` (Claim-Id `fdbef42f-d3af-447a-8018-2280c14b0cb8`). `main` no
avanzó mientras tanto, así que no hubo rebase.

## 3. El Candidato

- `FINAL_CANDIDATE_SHA`: `b0ac955da22a14531aa3b1f6821298fdc4c6fb80`.
- **CI de push:** ejecución `50240624139` sobre ese SHA, los cuatro trabajos en verde. Core: 23 252 pruebas = 22 849 correctas, 0 fallos, 403 omitidas. UI:
  4 510 = 4 462 correctas, 0 fallos, 48 omitidas.
- **Core Full en local**, sin filtro, sobre ese SHA con árbol limpio: 23 252 pruebas = 22 849 correctas, 0 fallos, 403
  omitidas (18 min).
- **UI Full en local: no se corrió.** Es una desviación de WORKFLOW §4.5.2: la suite roba el foco y el Owner no había dejado libre la computadora. La
  reemplaza la corrida del CI sobre el mismo SHA.
- **Build Debug sobre ese SHA:** el Plugin, que compila también la UI, con 0 errores, en `D:\i74-l24-ov`. Es el DLL que validó el Owner, SHA-256
  `956B98156DA063D4C3C8E83001C6A277D07FEEEFF1C88B8F7B6E80A572AABC3D`.
- **Owner Validation** sobre ese DLL: APROBADA, sin detalle caso por caso. Smoke de la sesión: 6 de 6 ([decisiones](../decisions/I-74-L24.md) §7).

## 4. Del Candidato al cierre

Los commits posteriores al Candidato solo tocan `docs/` (`git diff --name-only b0ac955da..HEAD`).

## 5. Después

El commit de cierre, el merge en `main`, su CI y la cobertura del Candidato se registran en el tag `integration/I-74-L24` (WORKFLOW §11.6), que se crea
después de la limpieza.
