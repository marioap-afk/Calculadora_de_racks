# I-94 — Paquete de revisión V2 (Proposal)

```text
Iniciativa: I-94, protección de ADR-0003                Arquetipo propuesto: FOUNDATION EVOLUTION (M-04, M-08)
Objeto: docs/initiatives/I-94-proposal-v2.md, en el commit que publica este paquete (SHA, blob y CI en la entrega al Owner)
Versión anterior: docs/initiatives/I-94-proposal-v1.md, blob f86a8addee7a6ad136b9a3e7491bc7f9b7e528ab, sin cambios
Base de código: origin/main 2e47ceeccd203490d5af4d57b7bacbdb2660da67
Revisor: INF-R1, la misma sesión que revisó la V1. SEPARATE SESSION
Estado: re-revisión pedida, no realizada. Freeze: NO. Implementación: no autorizada hasta el Freeze
```

## 1. Qué se pide

Re-revisión del **Architect** sobre la Proposal V2: decidir si A-01, A-02 y A-03 quedan cerrados y si algún cambio de la V2 abre un hallazgo nuevo. El
Discovery ya está aceptado; el Coordinator solo tiene que mirarlo si considera que un cambio de la evidencia lo altera.

El diseño de la guarda no cambia: mismas condiciones, mismos puntos de entrada, mismos dos errores. Cambian las pruebas, los mensajes y los textos.

## 2. Diferencias entre la V1 y la V2

| Dónde | V1 | V2 | Por |
|---|---|---|---|
| §1 | «ningún paquete» | «ningún paquete **de AutoCAD**», y un párrafo: la guarda no responde de otras dependencias | A-04 |
| §2, llamada al arnés | «si la guarda no funciona, el trabajo falla sin haberlos pedido», sin prueba | Remite a INV-08. La llamada va escrita en el prototipo | A-02 |
| §2, contexto | Tabla de condiciones | La misma, con la ruta **normalizada** y las propiedades internas no forzables dichas de forma expresa | A-01 |
| §2, mensajes | `RACKCAD0301` y `RACKCAD0302` | `RACKCAD0301` dice «ningun paquete de AutoCAD». Dentro de Actions se añade una línea con el contexto recibido | A-04, A-09 |
| §3 | No decía a quién más detiene `RACKCAD0302` | Con restos antiguos detiene también `clean`, `publish --no-build` y la evaluación de diseño de Visual Studio, con su remedio | A-05 |
| §5, INV-01 | Antes de la primera solicitud | Lo mismo, precisando «por esos paquetes» y el contexto recibido | A-04, A-09 |
| §5, INV-02 | Diez contextos | Catorce: los tres de A-01 y «todo menos `RUNNER_TEMP`» | A-01 |
| §5, INV-04 e INV-06 | Una mutación | Se añaden las de `PrivateAssets`, `ExcludeAssets` y comillas simples | A-07 y barrido propio |
| §5, INV-07 | Revisión del diff | También el orden de las doce llamadas, medido | A-02 |
| §5, **INV-08** | No existía | **Arnés en rojo: el trabajo falla y `Invoke-PositiveRestore` no se ejecuta** | A-02 |
| §6 | Citaba «el encargo» | Cita la decisión del Owner. Límite nuevo: nada en el CI avisa si más adelante alguien quita la llamada | A-02, P-1 |
| §7 | — | Alternativa descartada: llamar al arnés desde un paso de `ci.yml` | A-02 |
| §8 | Tres clases Core; el arnés, sin lugar definido | Cuatro clases; el arnés solo en `build-plugin` y en el laboratorio, y su RED sobre la base solo en el laboratorio | C-01, A-08 |
| §9, `AGENTS.md` | La prohibición, en los contratos «que incluya compilar el Plugin» | En **todos** los contratos y encargos nuevos | A-03 |
| §9, guía | `RACKCAD0302` sin decir a qué órdenes afecta | Lo dice | A-05 |
| §9, nota del ADR | Incompleta | Quién revisó, la prohibición en los contratos, el inventario pendiente y la salida en el rollback | A-06 |
| §10 | Preguntas P-1 a P-5 | Acuerdos P-1 a P-5. P-1 cita la condición 1 de la decisión | P-1 |

Sin cambios: alcance, no-objetivos, condiciones de la guarda, `RACKCAD0302`, reversión y aviso para las demás sesiones.

Archivos de laboratorio nuevos: `prototipo-v2.patch`, `ensayo-mutaciones-v2.ps1` y `ensayo-llamada-v2.ps1`. Los de la V1 se conservan.

## 3. Disposición por ID

«Propuesto para cierre» es la opinión del autor. Solo INF-R1 cierra sus `REQUIRED`.

| ID | Nivel | Disposición | Dónde comprobarlo |
|---|---|---|---|
| **A-01** | REQUIRED | **Propuesto para cierre.** Tres contextos nuevos, solo evaluados, y sus tres mutaciones en rojo: m15, m16 y m17, cada una detectada por su caso. Con el arnés V1 las tres pasan en verde | Proposal §5, INV-02; evidencia §4.5 |
| **A-02** | REQUIRED | **Propuesto para cierre.** INV-08, con funciones simuladas y sin restaurar. El script propuesto cumple; la llamada tardía, el error ignorado (en dos formas) y la llamada ausente quedan detectados | Proposal §5, INV-08 y §6; evidencia §4.6 |
| **A-03** | REQUIRED | **Propuesto para cierre.** «Todos los contratos y encargos nuevos incluyen expresamente esta prohibicion.» Sin limitarla a los que compilan el Plugin y sin ampliar la decisión | Proposal §9 |
| A-04 | OPTIONAL | Incorporado en el resultado, el mensaje y `AGENTS.md`. La evidencia cuenta aparte las solicitudes de AutoCAD y las de otros | Proposal §1, §2 y §9; evidencia §4.2 |
| A-05 | OPTIONAL | Incorporado y medido. Visual Studio, sin probar | Proposal §3 y §9; evidencia §4.3 |
| A-06 | OPTIONAL | Incorporado. La nota no da por hechos el inventario ni la retirada | Proposal §9 |
| A-07 | OPTIONAL | Incorporado, con su mutación m25 | Evidencia §4.5 |
| A-08 | OPTIONAL | Incorporado en la cabecera del arnés y en G1 | Proposal §8; parche |
| A-09 | OPTIONAL | Incorporado de otra forma: el mensaje muestra el contexto recibido, no la condición concreta. Dice los cuatro valores y, si son los correctos, señala la carpeta de paquetes. Señalar cada condición exigiría repetirlas todas | Proposal §2; m27 |
| C-01 | OPTIONAL | Corregido | Evidencia DC-06; Proposal §8 |
| C-02 | OPTIONAL | Corregido | Evidencia EXP-01 |
| C-03 | OPTIONAL | Corregido; se repite en READY-04 | Evidencia DC-07 |
| C-04 | OPTIONAL | Explicado: el laboratorio llevaba ese paquete de Microsoft dentro del SDK. Sin él se reproduce lo que midió INF-R1 | Evidencia §4.1 |
| C-05 | OPTIONAL | Corregido | Evidencia EXP-05 |
| P-1 a P-5 | — | Conservados como acuerdos | Proposal §10 |

Hallazgo propio: el arnés tampoco vigilaba la condición de que exista `RUNNER_TEMP`. No abría la vía, porque falla cerrada; ahora tiene su caso (m22).

## 4. Dónde atacar

- **INV-08.** ¿Hay otra forma verosímil de que un arnés en rojo no detenga el trabajo? El ensayo cubre cuatro.
- **El límite de §6.** Quitar la llamada más adelante solo lo ven la revisión y el log. ¿Es aceptable, o hace falta algo más dentro del alcance?
- **La línea de contexto de `RACKCAD0301`.** Muestra cuatro variables públicas de GitHub y ninguna ruta. ¿Sobra o falta algo?
- **Los textos de §9.** ¿Dicen exactamente lo que decidió el Owner, sin ampliarlo?
- **Los 24 casos.** ¿Queda alguna condición de §2 que se pueda quitar sin que el arnés lo note?

## 5. Cómo repetir los ensayos

**Prohibición expresa.** Fuera del trabajo «Build Plugin without AutoCAD» del CI no se usa `UseAutoCADNuGetReferences=true` para obtener los paquetes
ni para compilar el Plugin, tampoco en sesiones en la nube.

Los ensayos de rechazo no obtienen ni usan esos paquetes y solo se hacen en un entorno desechable, sin red, sin paquetes de AutoCAD, sin cachés
compartidas y sin un origen real. No simules el trabajo autorizado para restaurar. Si no puedes garantizarlo, revisa en estático y dilo.

1. Aplica `prototipo-v2.patch` a una copia desechable de la base.
2. Arnés: `pwsh -NoProfile -File eng/ci/test-autocad-package-guard.ps1`, dentro de la copia. Sobre la base sin guarda tiene que fallar.
3. Mutaciones: `ensayo-mutaciones-v2.ps1 -Arbol <copia> -Salida <carpeta nueva>`. Con `-Solo m15,m16,m17` se ven las de A-01.
4. Llamada: `ensayo-llamada-v2.ps1 -Arbol <copia> -Salida <carpeta nueva>`, con `dotnet` fuera del `PATH`.

## 6. Qué devolver

- Veredicto del Architect: `AGREED`, `CHANGES REQUIRED` o `BLOCKED — OWNER DECISION`, sobre el commit, la ruta y el blob exactos.
- Estado de A-01, A-02 y A-03, uno por uno, y los hallazgos nuevos con ID, nivel, evidencia y qué los cerraría.
- Si es `AGREED`, las líneas de cabecera que puede cambiar el commit de Freeze.
- Modo de revisión, y qué ejecutaste y qué solo leíste.

El revisor no escribe código, no publica en esta rama y no integra.
