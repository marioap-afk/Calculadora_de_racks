# I-94 — Paquete de revisión V3 (Proposal)

```text
Iniciativa: I-94, protección de ADR-0003                Arquetipo propuesto: FOUNDATION EVOLUTION (M-04, M-08)
Objeto: docs/initiatives/I-94-proposal-v3.md, en el commit que publica este paquete (SHA, blob y CI en la entrega al Owner)
Versión anterior: docs/initiatives/I-94-proposal-v2.md, blob c3162e94df838ab27ac57b6d85ab71cc901aa968, sin cambios
Base de código: origin/main 2e47ceeccd203490d5af4d57b7bacbdb2660da67
Revisor: INF-R1, la misma sesión que revisó la V1 y la V2. SEPARATE SESSION
Estado: re-revisión pedida, no realizada. Freeze: NO. Implementación: no autorizada hasta el Freeze
```

## 1. Qué se pide

Re-revisión del **Architect** sobre la Proposal V3: decidir si A-10 y A-11 quedan cerrados y si algún cambio abre un hallazgo nuevo. El Discovery sigue
aceptado, y A-01, A-02 y A-03, cerrados: no se reabren.

**La guarda no cambia.** El csproj del prototipo V3 es idéntico, byte a byte, al de la V2. Cambian el arnés, un comentario del script que lo llama, los
dos ensayos de laboratorio y los textos.

## 2. Diferencias entre la V2 y la V3

| Dónde | V2 | V3 | Por |
|---|---|---|---|
| §2, llamada al arnés | «sin capturar su error» | Añade que el arnés tiene que **lanzar** el error: con `exit 1`, quien lo llama con `&` sigue | A-11 |
| §5, introducción | — | No pedir paquetes no basta: el error propio y la ausencia de solicitudes se exigen por separado | A-10 |
| §5, INV-01 | Órdenes completas solo en otro trabajo de Actions | Dentro **y fuera** de Actions. La explicación del contexto, solo dentro. RED nuevo: m28 | A-10 |
| §5, INV-03 | `RACKCAD0302` probado solo dentro de Actions | Dentro y fuera. RED nuevo: m29 | hallazgo propio |
| §5, INV-08 | Arnés simulado | También el **arnés real** sobre una guarda rota, con control positivo. RED nuevo: el arnés termina en `exit 1` | A-11 |
| §6 | El CI no avisa si alguien quita o retrasa la llamada | Tampoco si cambia el `throw` del arnés por `exit 1` | A-11 |
| §7 | — | Alternativa descartada: mirar `$LASTEXITCODE` en vez de contar con el `throw` | A-11 |
| §8 | Ensayo de la llamada | Sus dos partes | A-11 |
| §9, nota de ADR-0003 | «cubre esa guarda y ningun otro cambio» | Cubre la guarda, su arnés y su llamada, y ningún otro cambio. Dos frases del Owner, copiadas a la letra | A-12 |

Sin cambios: alcance, no-objetivos, condiciones y mensajes de la guarda, compatibilidad, INV-02, INV-04 a INV-07, reversión, `AGENTS.md`, guía de
despliegue, aviso y P-1 a P-5.

| Archivo de laboratorio | Qué cambia respecto de la V2 |
|---|---|
| `prototipo-v3.patch` | Arnés: de 24 a 27 casos, y dice qué parte del rechazo faltó. Comentarios en el arnés y en la llamada |
| `ensayo-mutaciones-v3.ps1` | m28 y m29. Llama al arnés con `&` y solo cuenta como detectada la que detiene al llamador |
| `ensayo-llamada-v3.ps1` | Variante `exit 1` y parte 2, con el arnés real en ocho copias |

Los de la V1 y la V2 se conservan.

## 3. Disposición por ID

«Propuesto para cierre» es la opinión del autor. Solo INF-R1 cierra sus `REQUIRED`.

| ID | Nivel | Disposición | Dónde comprobarlo |
|---|---|---|---|
| **A-10** | REQUIRED | **Propuesto para cierre.** Dos órdenes completas sin contexto de GitHub exigen `RACKCAD0301`. La variante condicionada a `GITHUB_ACTIONS` pone en rojo las dos; con el arnés V2 pasaba en verde. Esa variante hace 0 solicitudes y termina en `exit 0`: queda demostrado que son cosas distintas | Proposal §5, INV-01; evidencia §4.5, m28 |
| **A-11** | REQUIRED | **Propuesto para cierre.** El ensayo une el script propuesto con el arnés real. Con la guarda rota, el trabajo falla y no llega a `Invoke-PositiveRestore`; con la guarda intacta, corren los doce controles sin restaurar nada. Si el arnés termina en `exit 1`, el llamador sigue y el ensayo lo detecta; el de la V2 decía «CUMPLE» | Proposal §5, INV-08; evidencia §4.6 |
| A-12 | OPTIONAL | Incorporado. «Revisó R1, sesión independiente de los hechos.» y «La excepción sigue vigente al incorporarla.» van literales, con sus tildes, aunque el resto del ADR no las use | Proposal §9 |
| A-01 a A-03 | REQUIRED | Cerrados por INF-R1. Sus casos y mutaciones siguen y se han repetido con el V3 | Evidencia §4.5 y §4.6 |
| A-04 a A-09, C-01 a C-05 | OPTIONAL | Aceptados por INF-R1. Sin cambios | — |
| DC-07 | — | Actualizado a `9a49e996`: solo `docs/` y se fusiona sin conflicto. Se repite en READY-04 | Evidencia DC-07 |
| m04, 3 o 4 casos | — | Reproducido: sin el paquete de WindowsDesktop en el SDK da 4 con el arnés V2, como a INF-R1 | Evidencia §4.7 |
| `GITHUB_JOB` distinto de `tests` | — | No incorporado: INF-R1 no lo cuenta como hallazgo | Evidencia §4.5 |
| P-1 a P-5 | — | Conservados como acuerdos | Proposal §10 |

Hallazgo propio: `RACKCAD0302` tenía el mismo hueco que A-10. Tiene su caso y su mutación (m29).

## 4. Dónde atacar

- **INV-01 e INV-03.** ¿Queda alguna forma de perder el error propio que el arnés no vea, dentro o fuera de Actions?
- **INV-08, parte 2.** ¿Algún final verosímil del arnés real, distinto de los ocho, deja seguir al llamador?
- **La alternativa de `$LASTEXITCODE`.** ¿Es correcto descartarla?
- **La nota de ADR-0003.** ¿Dice lo que decidió el Owner, sin ampliarlo?

## 5. Cómo repetir los ensayos

**Prohibición expresa.** Fuera del trabajo «Build Plugin without AutoCAD» del CI no se usa `UseAutoCADNuGetReferences=true` para obtener los paquetes
ni para compilar el Plugin, tampoco en sesiones en la nube.

Los ensayos de rechazo no obtienen ni usan esos paquetes y solo se hacen en un entorno desechable, sin red, sin paquetes de AutoCAD, sin cachés
compartidas y sin un origen real. No simules el trabajo autorizado para restaurar. Si no puedes garantizarlo, revisa en estático y dilo.

1. Aplica `prototipo-v3.patch` a una copia desechable de la base.
2. Arnés: `pwsh -NoProfile -File eng/ci/test-autocad-package-guard.ps1`, dentro de la copia. Sobre la base sin guarda tiene que fallar.
3. Mutaciones: `ensayo-mutaciones-v3.ps1 -Arbol <copia> -Salida <carpeta nueva>`. Con `-Solo m28,m29` se ven las nuevas. Con `-Arbol` apuntando a una
   copia del prototipo V2 se ve que su arnés no las detecta.
4. Llamada: `ensayo-llamada-v3.ps1 -Arbol <copia> -Salida <carpeta nueva>`. A diferencia del de la V2, necesita `dotnet`, porque el arnés es el real.

## 6. Qué devolver

- Veredicto del Architect: `AGREED`, `CHANGES REQUIRED` o `BLOCKED — OWNER DECISION`, sobre el commit, la ruta y el blob exactos.
- Estado de A-10 y A-11, y los hallazgos nuevos con ID, nivel, evidencia y qué los cerraría.
- Si es `AGREED`, las líneas de cabecera que puede cambiar el commit de Freeze.
- Modo de revisión, y qué ejecutaste y qué solo leíste.

El revisor no escribe código, no publica en esta rama y no integra.
