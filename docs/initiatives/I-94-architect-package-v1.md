# I-94 — Paquete de revisión V1 (Discovery y Proposal)

```text
Iniciativa: I-94, protección de ADR-0003                Arquetipo propuesto: FOUNDATION EVOLUTION (M-04, M-08)
Objeto: docs/initiatives/I-94-proposal-v1.md, en el commit que publica este paquete (SHA, blob y CI en la entrega al Owner)
Base de código: origin/main 2e47ceeccd203490d5af4d57b7bacbdb2660da67
Modo: SEPARATE SESSION. El autor no se atribuye ninguna de las dos revisiones
Estado: revisión pedida, no realizada. Freeze: NO. Implementación: no autorizada hasta el Freeze
```

## 1. Qué se pide

Dos revisiones, por este orden y con veredictos separados. Si las hace la misma sesión, lo declara.

1. **Coordinator, sobre el Discovery** ([INITIATIVE_LIFECYCLE](../INITIATIVE_LIFECYCLE.md) §3 y §4): DC-01..09, las EXP positivas y negativas, qué
   expansión debió abrirse y no se abrió, materialidad y arquetipo. EXP-01 (b) necesita además la confirmación de clase B de los dos roles.
2. **Architect, adversarial, sobre la Proposal** (§5): autoridad, semántica de fallo, invariantes, pruebas, límites, gate y textos normativos.

El prototipo se escribió antes de la revisión del Discovery, como instrumento de medida. No condiciona el diseño: el revisor puede pedir otro.

## 2. Qué leer

| Documento | Para qué |
|---|---|
| [Decisión del Owner](../automation/decisions/I-94.md) | alcance, prohibiciones y lo que exige volver a preguntarle |
| [ADR-0003](../adr/0003-referencias-autocad-para-ci.md) | las catorce restricciones y la reversión |
| [Evidencia](../automation/evidence/I-94-evidence.md) | Discovery y mediciones |
| [Proposal V1](I-94-proposal-v1.md) | el diseño y los puntos P-1 a P-5 |
| [Guarda](../automation/evidence/I-94/prototipo-guarda.patch), [arnés](../automation/evidence/I-94/prototipo-test-autocad-package-guard.ps1) | el prototipo. Para ensayarlo: aplica el parche a una copia desechable y pasa al arnés `-RepositoryRoot` |
| [Relevo de Windows](../automation/evidence/I-94/relevo-windows.md), [inventario](../automation/evidence/I-94/inventario-paquetes-autocad.ps1) | lo que hará la sesión local |
| `src/RackCad.Plugin/RackCad.Plugin.csproj`, `eng/ci/verify-autocad-references.ps1`, `.github/workflows/ci.yml` | el flujo real, sin modificar |

## 3. Dónde atacar

- ¿Hay otra orden, propiedad o herramienta que llegue a `RestoreTask` o a `ResolvePackageAssets` sin pasar por la guarda? Por ejemplo, Visual Studio o
  proyectos que referencien al Plugin.
- ¿Algún contexto accidental y verosímil cumple todas las condiciones sin ser el trabajo autorizado?
- ¿Puede la guarda romper `build-plugin` en alguna de sus órdenes? El script pasa siempre `RestorePackagesPath`; conviene comprobarlo.
- ¿Cambia algo del modo normal en Windows que no se vea en Linux?
- ¿El arnés podría descargar algo si la guarda estuviera rota? ¿Es aceptable ensayar los rechazos en el runner (P-2)?
- ¿Los textos dicen exactamente lo que decidió el Owner, sin ampliarlo ni dar por resuelto lo jurídico?
- ¿Es la corrección mínima? Mira en especial `RACKCAD0302` (P-1).

## 4. Aislamiento del revisor

No uses `UseAutoCADNuGetReferences=true` con salida de red, con un origen real ni con una carpeta de paquetes compartida, y no simules el trabajo
autorizado para restaurar. Si quieres ensayar un rechazo: contenedor desechable, red cortada y origen local vacío. Si no puedes garantizarlo, revisa
en estático y dilo.

## 5. Qué devolver

- Veredicto del Coordinator sobre el Discovery, con el arquetipo y la clase de EXP-01 (b).
- Veredicto del Architect: `AGREED`, `CHANGES REQUIRED` o `BLOCKED — OWNER DECISION`, sobre el commit, la ruta y el blob exactos.
- Hallazgos con ID, `REQUIRED` u `OPTIONAL`, evidencia y qué los cerraría.
- Respuesta a P-1 a P-5.
- Si es `AGREED`, las líneas de cabecera que puede cambiar el commit de Freeze: `Frozen`, y la de arquetipo si procede.
- Modo de revisión, si el revisor y el autor son la misma persona o el mismo modelo, y qué ejecutaste o solo leíste.

El revisor no escribe código, no publica en esta rama y no integra.
