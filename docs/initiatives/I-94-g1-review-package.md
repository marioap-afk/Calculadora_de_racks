# I-94 — Paquete de revisión de G1 (implementación)

```text
Iniciativa: I-94, protección de ADR-0003                Arquetipo: FOUNDATION EVOLUTION (M-04, M-08)
Objeto: commit d17a6eeae154c99d1b9ecceae5efc59f3bdd78b1, «I-94 G1»
Freeze: commit 7df99c2e1fe873098c2c791a278620afd1836a52, docs/initiatives/I-94-proposal-v3.md, blob 3b632ed20a0d647b974c425677db240b813479d1
Base de código: origin/main 2e47ceeccd203490d5af4d57b7bacbdb2660da67
CI del objeto: https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51857255347, con la guarda aplicada
Revisor: INF-R1, la misma sesión que acordó el diseño. SEPARATE SESSION
Estado: revisión pedida, no realizada. G1 implementado, NO cerrado
```

## 1. Qué se pide

- **Coordinator:** la revisión que pide el lifecycle §7, punto 5: el diff contra el Freeze, los hallazgos y las desviaciones.
- **Architect:** si la implementación se aparta del diseño acordado y si A-13 queda cerrado.

No se pide la conformidad final (READY-06) ni el cierre del gate. Falta la validación en Windows con AutoCAD 2025 (§5), que esta sesión no puede hacer.

## 2. El Freeze

Cambian solo las líneas 3 y 5, con el texto del dictamen §6. El blob congelado es el que resulta de aplicar esos dos cambios al acordado.

## 3. Diferencias entre lo acordado y lo aplicado

| Archivo | Frente al prototipo V3 y a la Proposal §9 |
|---|---|
| `src/RackCad.Plugin/RackCad.Plugin.csproj` | idéntico |
| `eng/ci/verify-autocad-references.ps1` | idéntico |
| `AGENTS.md`, `docs/guias/despliegue.md`, ADR-0003 | textos de §9, a la letra |
| `eng/ci/test-autocad-package-guard.ps1` | **un cambio, A-13** |

```powershell
    # Only inside Actions, RACKCAD0301 also says which context it saw. Outside, that line must not appear.
    $explained = if ($Context['GITHUB_ACTIONS'] -ne 'true') {
        $result.Text -notmatch 'contexto recibido'
    } else {
        $Code -ne 'RACKCAD0301' -or $result.Text -match "contexto recibido: .*GITHUB_JOB='$($Context['GITHUB_JOB'])'"
    }
```

Los casos siguen siendo 27. El diseño ya decía «solo dentro de Actions» (§2 e INV-01), así que el autor entiende que no hace falta una enmienda.

`.github/`, `RackCad.sln`, las pruebas y la configuración de NuGet no cambian.

## 4. Disposición por ID

«Propuesto para cierre» es la opinión del autor.

| ID | Nivel | Disposición | Dónde comprobarlo |
|---|---|---|---|
| **A-13** | OPTIONAL | **Propuesto para cierre.** Quitar la condición del mensaje pone en rojo dos casos (m30). El arnés del prototipo V3, sobre esa misma copia, da 27 de 27 | Evidencia §9.2 |
| A-14 | OPTIONAL | Registrado, sin cambio. La llamada sigue siendo con `&` | Freeze §2 |
| A-01 a A-12 | — | Cerrados o aceptados. Sus casos y mutaciones siguen y se han repetido | Evidencia §9.2 |
| Límite de INF-R1: m18 a m29 sin `docs/` | — | Repetidas las 30 con el árbol completo | Evidencia §9.2 |
| **Corrección del autor** | — | Las copias de laboratorio de las tres rondas de diseño tampoco llevaban `docs/`, y la evidencia no lo decía. Está corregido y medido | Evidencia §4.8 |

## 5. Qué queda acreditado y qué no

La evidencia §9 trae el detalle.

| Punto de la Proposal §8 | Estado |
|---|---|
| 1. Laboratorio sobre el código de G1: arnés, RED de la base, mutaciones y las dos partes de la llamada | hecho, con `docs/` |
| 2. Las cuatro clases Core que leen el csproj | 155 de 155 |
| 3. CI del SHA, y en el log el arnés **antes** de la restauración | hecho y leído. El arnés tarda 20,6 s en Windows |
| 4. Core Full, UI Full y Debug **en Windows, con AutoCAD 2025** | **pendiente.** Necesita una orden aparte del Owner |

El rechazo en el CI real se ha visto con el arnés en verde. Que un arnés en rojo detenga `build-plugin` solo se ha ensayado en el laboratorio, con la
restauración simulada.

## 6. Dónde atacar

- **A-13.** ¿La comprobación ve cualquier forma de mostrar el contexto fuera de Actions, o solo la del texto actual?
- **El log.** ¿Hay algo antes del arnés que pueda pedir los paquetes? El control negativo corre antes, con la propiedad apagada.
- **Las normas.** ¿`AGENTS.md`, la guía y la nota de ADR-0003 dicen lo mismo que la guarda que se ha aplicado?
- **La evidencia §9.4.** ¿Acredita de más?

## 7. Cómo repetirlo

**Prohibición expresa.** Fuera del trabajo «Build Plugin without AutoCAD» del CI no se usa `UseAutoCADNuGetReferences=true` para obtener los paquetes
ni para compilar el Plugin, tampoco en sesiones en la nube.

Los ensayos de rechazo no obtienen ni usan esos paquetes, y solo se hacen en un entorno desechable, sin red, sin paquetes de AutoCAD, sin cachés
compartidas y sin un origen real. No simules el trabajo autorizado para restaurar. Si no puedes garantizarlo, revisa en estático y dilo.

1. Saca el árbol completo del commit, con `docs/`: `git archive d17a6eea`.
2. Arnés: `pwsh -NoProfile -File eng/ci/test-autocad-package-guard.ps1`, dentro de la copia.
3. Mutaciones: `ensayo-mutaciones-g1.ps1 -Arbol <copia> -Salida <carpeta nueva>`. Con `-Solo m30` se ve A-13. Las 30 copias ocupan unos 14 GB y no se
   borran; `-Solo` permite hacerlas por partes.
4. Llamada: `ensayo-llamada-v3.ps1 -Arbol <copia> -Salida <carpeta nueva>`. Ocupa unos 4 GB.

## 8. Qué devolver

- Coordinator: conforme con el diff de G1, o qué desviaciones hay y de qué clase (lifecycle §9).
- Architect: estado de A-13, y los hallazgos nuevos con ID, nivel, evidencia y qué los cerraría.
- Si algo exige cambiar el diseño congelado, dilo: iría en una enmienda A-n.
- Modo de revisión, y qué ejecutaste y qué solo leíste.

El revisor no escribe código, no publica en esta rama y no integra.
