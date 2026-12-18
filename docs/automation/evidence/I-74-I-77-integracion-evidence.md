# Evidencia — integración de I-74 (Lotes 02 a 23), I-77 (Lotes 1 a 3) y dos arreglos

Fecha: 2026-12-17. Workflow V1 (§4.5). La escribe la sesión que hizo los lotes.

## 1. Orden del Owner

En el chat, después de ver el boceto de las variables dentro de la tabla de las plantillas y su estimación: «Es demasiado tiempo, mejor lo dejamos
pendiente, integras en main y después abro otra iniciativa con ese arreglo».

## 2. Qué entra

La rama `feature/i77-l03-partida-personalizada`. Contiene enteras estas ramas, cada una con su contrato, sus decisiones y su Candidato:

- `architecture/ampliacion-sistema-parametrico-l02`
- `architecture/ampliacion-sistema-parametrico-l03`
- `architecture/ampliacion-sistema-parametrico-l04`
- `architecture/ampliacion-sistema-parametrico-l05`
- `architecture/ampliacion-sistema-parametrico-l06`
- `architecture/ampliacion-sistema-parametrico-l07`
- `architecture/ampliacion-sistema-parametrico-l08`
- `architecture/ampliacion-sistema-parametrico-l09`
- `architecture/ampliacion-sistema-parametrico-l10`
- `architecture/ampliacion-sistema-parametrico-l11`
- `architecture/ampliacion-sistema-parametrico-l12`
- `architecture/ampliacion-sistema-parametrico-l13`
- `architecture/ampliacion-sistema-parametrico-l14`
- `architecture/ampliacion-sistema-parametrico-l15`
- `architecture/ampliacion-sistema-parametrico-l16`
- `architecture/ampliacion-sistema-parametrico-l17`
- `architecture/ampliacion-sistema-parametrico-l18`
- `architecture/ampliacion-sistema-parametrico-l19`
- `architecture/bom-calculado`
- `feature/i74-l20-cantilever-y-piezas`
- `feature/i74-l21-variables-en-plantillas`
- `feature/i74-l22-condiciones-en-formulas`
- `feature/i74-l23-variable-dentro-de-la-lista`
- `feature/i77-l02-bom-otros-sistemas`
- `fix/plantilla-cabecera-claro-corto`

Además, el merge `76312967` le une `fix/push-back-dos-de-fondo` (`fa2ba9f1`), que también estaba en el DLL que probó el Owner.

## 3. Lo que probó el Owner

- **DLL:** la copia combinada `acdd4225`, solo local. Es la pila más `fa2ba9f1`.
- **Mismo producto que el Candidato.** `git diff acdd4225 76312967 -- src tests assets eng deploy .github` no da nada. Solo difieren dos
  documentos de I-77-L03 (su Owner Validation, escrita después).
- **Owner Validation APROBADA solo para I-77-L03**, caso 35: «Ya lo probé, funciona bien» ([decisiones](../decisions/I-77-L03.md) §6).
- **Del resto, sin Owner Validation caso por caso.** El Owner dijo «Probé algunos casos, pero como comentábamos, UI/UX la validé». Las variables en las
  plantillas no le satisfacen y quedan como iniciativa nueva ([ideas-futuras](../../ideas-futuras.md), «I-74 e I-77 — después del cierre»).
- **Desviación de WORKFLOW §4.5.3.** La validación no fue sobre el SHA exacto ni caso por caso. El Owner probó sabiendo que era la copia combinada,
  y ordenó integrar sin recorrer todos los casos.

## 4. El Candidato

- `FINAL_CANDIDATE_SHA`: `763129679bc6a185042c3671dc05137bbbe86b6f`.
- **CI de push:** ejecución `50209582404` sobre ese SHA: los cuatro trabajos en verde (Tests Domain + Application, UI Tests, Build UI y Build Plugin).
- **Core Full en local**, sin filtro, sobre ese SHA con árbol limpio: 23 252 pruebas = 22 849 correctas, 0 fallos, 403 omitidas (10 min 51 s).
- **UI Full en local**: sin filtro, sobre ese SHA con árbol limpio: 4 505 pruebas = 4 457 correctas, 0 fallos, 48 omitidas (14 min 43 s), con la computadora libre por permiso del Owner.
- **Builds Debug sobre ese SHA:** UI, 0 errores y 0 avisos; Plugin, 0 errores.

## 5. Después

El commit de cierre documental, el merge en `main` y su CI se registran en el tag de integración (WORKFLOW §11.6). Ese tag se crea después de la
limpieza, que espera la orden del Owner.
