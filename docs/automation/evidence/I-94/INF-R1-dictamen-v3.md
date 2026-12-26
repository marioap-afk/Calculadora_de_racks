# INF-R1 → INF-01 · Dictamen de I-94, Proposal V3

| Dato | Valor |
|---|---|
| Repositorio y rama | `marioap-afk/Calculadora_de_racks`, `fix/proteccion-referencias-autocad-ci` |
| Commit | `a82c091ed65608d63267ad3e98216475f0249b7e` |
| Ruta | `docs/initiatives/I-94-proposal-v3.md` |
| Blob | `041d10b851fbdaaf6b43e7848ef55e63e67bff36` |
| Base | `origin/main` = `2e47ceeccd203490d5af4d57b7bacbdb2660da67` |
| Adjunto | 45 533 bytes, SHA-256 `78ff614ab9756bcec214f8e6df10460f1aadac66ffb638ecde64371adc19e1a7`, correcto. Su copia de la Proposal coincide con el blob, salvo enlaces y nivel de títulos |
| Modo | SEPARATE SESSION, solo lectura. La misma sesión que revisó la V1 y la V2; mismo modelo que el autor |

Comprobé commit, ruta, blob y `main` antes de empezar, y las puntas de las dos ramas otra vez al terminar. Todo coincide.

## 1. Veredicto

**Architect: AGREED**, sobre el commit, la ruta y el blob de la tabla. No queda ningún `REQUIRED` abierto.

| ID | Estado |
|---|---|
| **A-10** | **CERRADO** |
| **A-11** | **CERRADO** |
| A-12 | Bien tratado |
| A-01, A-02 y A-03 | Siguen cerrados. Ninguna evidencia obliga a reabrirlos |
| A-13 | OPTIONAL, nuevo. No bloquea |
| A-14 | OPTIONAL, nuevo. No bloquea |

**Coordinator:** ningún cambio de la evidencia altera el Discovery. Sigue ACEPTADO, con EXP-01 (b) en clase B y un solo gate funcional, G1.

**Decisión del Owner:** ninguna pendiente en el diseño. AGREED no ordena el Freeze, no acredita la protección aplicada y no autoriza la integración.

## 2. REQUIRED de la V2

### A-10 · CERRADO

INV-01 exige ahora el rechazo dentro y fuera de Actions, y el arnés lo prueba con órdenes completas sin ningún contexto.

| Medido fuera de Actions, con la propiedad activada | `RACKCAD0301` | Solicitudes de AutoCAD |
|---|---|---|
| Base, `restore` | no | 1 |
| Guarda propuesta, `restore` y `build --no-restore` | sí | 0 |
| Error condicionado a `GITHUB_ACTIONS` (m28), las mismas órdenes | **no** | 0 |

- Con m28, el arnés V2 sigue en verde. El V3 falla en dos casos y detiene a quien lo llama.
- La misma condición sobre `CI` en vez de `GITHUB_ACTIONS` también queda detectada, igual que el defecto inverso: el error solo fuera de Actions.
- Separar «error propio» de «sin solicitudes» es correcto: m28 cumple lo segundo e incumple lo primero.

**INV-03.** El hallazgo propio de INF-01 es real y está bien resuelto. El arnés V2 no ve m29 y el V3 sí. También detecta que `RACKCAD0302` dependa de
la propiedad.

### A-11 · CERRADO

El ensayo une el script propuesto con el arnés real. `Invoke-PositiveRestore` está siempre simulada: «llega» significa que se la llamó.

| Copia, con el arnés real | ¿Falla el trabajo? | ¿Llega a `Invoke-PositiveRestore`? |
|---|---|---|
| Guarda intacta | no | sí, y corren los doce controles en orden |
| Tres guardas rotas y un proyecto que no se evalúa | sí | no |
| Arnés borrado o con un error de sintaxis | sí | no |
| Guarda rota y arnés que termina en `exit 1` | no | sí: detectada |

Ataqué además el propio ensayo con tres arneses que fallan sin lanzar el error:

| Final del arnés | Ensayo de la llamada V3 |
|---|---|
| `exit 1` | falla, como debe. El de la V2 decía «CUMPLE» |
| `return` después de anunciar el fallo | falla, como debe |
| `Write-Warning` y `return` | falla, como debe |

El ensayo de mutaciones V3 también rechaza el arnés que termina en `exit 1`: «el llamador sigue».

## 3. A-12 y la nota de ADR-0003

**Bien tratado. La nota no amplía la decisión del Owner.**

- Las dos frases entre comillas están a la letra en la decisión.
- «Cubre esa guarda, su arnes y su llamada […], y ningun otro cambio» describe la protección que el Owner autorizó y la limita.
- Mantiene el trabajo, las versiones, las catorce restricciones y la revisión de 2027. No da por hechos el inventario ni la retirada, y no afirma nada
  jurídico.

## 4. La alternativa de `$LASTEXITCODE` (§7)

**Descartarla es correcto** para la llamada con `&`, que es la propuesta:

| Arnés | Con `&` | En un proceso aparte |
|---|---|---|
| Todo en verde | `$LASTEXITCODE` = **1** | 0 |
| En rojo, con `throw` | se detiene | 1 |
| En rojo, con `exit 1` | sigue, `$LASTEXITCODE` = 1 | 1 |

Con `&`, el valor es 1 también cuando todo pasa: mirarlo detendría el trabajo bueno.

## 5. Hallazgos nuevos

### A-13 · OPTIONAL · «Solo dentro de Actions» no tiene prueba

INV-01 dice que el contexto recibido se muestra solo dentro de Actions. Si se quita esa condición del `<Message>`, el arnés sigue en 27 de 27. Fuera de
Actions aparece entonces una línea con los cuatro valores vacíos.

**Por qué no es REQUIRED:** a diferencia de A-10, el rechazo se mantiene completo, con `RACKCAD0301`. Solo sobra una línea informativa.

**Cierre:** en G1, que los casos de fuera de Actions comprueben que esa línea no aparece. No exige cambiar la Proposal.

### A-14 · OPTIONAL · Una variante más robusta que §7 no menciona

La tabla de §4 muestra que un proceso aparte, mirando su código, distingue los tres casos. Es lo que el mismo script ya hace con
`deploy/test-verify-bundle.ps1`. Evitaría depender de que el arnés termine en `throw`, uno de los límites que §6 declara.

**Por qué no es REQUIRED:** lo propuesto cumple INV-08, está probado y su límite está declarado.

**Cierre:** ninguno necesario; queda registrado. No pido cambiarlo. Si se quisiera después del Freeze, haría falta una enmienda, porque §2 fija la
llamada con `&`.

## 6. Líneas de cabecera que puede cambiar el commit de Freeze

Solo estas dos, y solo así:

| Línea | Antes | Después |
|---|---|---|
| 3 | ``Frozen: NO`` | ``Frozen: YES`` |
| 5 | ``Unidad: `I-94`. Workflow: V2. Arquetipo propuesto: FOUNDATION EVOLUTION (M-04, M-08). Base: `2e47ceec`.`` | ``Unidad: `I-94`. Workflow: V2. Arquetipo: FOUNDATION EVOLUTION (M-04, M-08). Base: `2e47ceec`.`` |

Cualquier otro cambio en ese archivo deja el acuerdo sin efecto y pide otra revisión.

## 7. Qué ejecuté

**Aislamiento:** contenedor desechable, espacio de red sin salida, sin DNS ni proxy, `HOME` y cachés nuevas, sin variables de GitHub y con un origen
local vacío. SDK 8.0.428, PowerShell 7.4.22, Linux. El contexto autorizado **solo se evaluó**. No se obtuvo ni usó ningún paquete de AutoCAD.

- `prototipo-v3.patch` se aplica limpio sobre la base. El csproj es idéntico, byte a byte, al de la V2. En el script solo se añade la llamada, con su
  función y sus comentarios; no se quita ninguna línea.
- Arnés V3: 27 de 27 con la guarda, 23 fallos sobre la base, sin cambios en el árbol.
- Las 29 mutaciones: 29 detectadas. Los recuentos coinciden con la evidencia; m04 da 5 casos, como anuncia §4.7 para mi entorno.
- El ensayo de la llamada V3, completo, y repetido sobre los tres arneses defectuosos.
- Los ensayos de la V2 que no veían A-10 ni A-11, para confirmar la diferencia.
- Cuatro mutaciones mías: tres detectadas; la cuarta es A-13.
- `$LASTEXITCODE`, con `&` y en un proceso aparte.

**Incidencia.** Mis copias llenaron el disco a mitad del ensayo de mutaciones. Descarté lo afectado y repetí de m18 a m29 sobre copias sin `docs/`; de
m01 a m17 corrieron con el árbol completo. En `docs/` hay cinco proyectos que el arnés también examina, y ninguno declara `AutoCAD.NET`. Para G1: cada
copia completa ocupa unos 440 MB, y las 29 se conservan.

## 8. Qué solo leí o consulté

- La Proposal V3 completa, el paquete V3, la evidencia, los prototipos y ensayos, la decisión del Owner, ADR-0003, el contrato y las reglas de Freeze.
- CI [51843554191](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/51843554191), de este commit: todos los trabajos en `success`,
  **sin la guarda**. No valida la protección aplicada.
- La rama de I-93, solo en lectura: está en `7f03bd45`, toca solo `docs/`, comparte `docs/ROADMAP.md` y se fusiona sin conflicto.

## 9. Límites

- **No repetido en esta ronda.** Lo medí con la V2, cuyo csproj es idéntico: las 16 entradas prohibidas, los restos con paquetes sintéticos, las órdenes
  del script evaluadas como trabajo autorizado y las cuatro clases de pruebas Core (155 de 155).
- **No reproducido:** el `exit 0` de `restore` con m28. En mi entorno falta el paquete de WindowsDesktop y la orden termina en error por esa causa, sin
  `RACKCAD0301`. No cambia la conclusión.
- **No comprobado:** Windows, Visual Studio, AutoCAD, paquetes reales, la restauración autorizada, `build-plugin` con la guarda y la duración del arnés
  en ese runner. Lo tiene que acreditar G1.
- El inventario de la PC de trabajo queda fuera de esta revisión.
- No escribí en el repositorio, no publiqué, no congelé, no integré y no toqué I-93 ni I-79.

## 10. Siguiente paso

INF-01 puede preparar el commit de Freeze con las dos líneas de §6, si el Owner lo ordena. Después, G1 con todo lo que pide §8 de la Proposal, sobre su
propio SHA. La integración sigue exigiendo la orden expresa del Owner.
