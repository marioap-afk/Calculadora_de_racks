# ADR — Architecture Decision Records

Registro de decisiones de arquitectura de RackCad. Cada ADR captura UNA decisión con su contexto,
para que nunca vuelva a re-litigarse sin saber por qué se tomó (el HANDOFF ya necesitaba avisos
"NO re-proponer": los ADR son la solución estructural a eso).

## Formato y numeración

- Archivo: `NNNN-slug-en-kebab.md` (4 dígitos, secuencial, **nunca se reutiliza un número**, ni
  siquiera el de un ADR rechazado).
- Plantilla: [plantilla.md](plantilla.md). Secciones: Estado, Contexto, Decisión, Alternativas
  consideradas, Consecuencias, Referencias.
- Estados: `propuesto` → `aceptado` | `rechazado`; un aceptado puede pasar a
  `reemplazado por ADR-NNNN` u `obsoleto`. **Solo el dueño del repo acepta o rechaza.**
  Los agentes pueden redactar ADRs en estado `propuesto`.

## Cuándo crear un ADR

Crear uno ANTES de implementar cuando la decisión cumpla al menos uno:

1. **Restringe trabajo futuro** en más de un módulo o capa (contratos, registros, formatos de
   persistencia, esquema de catálogos, unidades).
2. **Es cara de revertir** (formatos en disco/DWG, nombres públicos, dependencias).
3. **Cierra un debate recurrente** o una opción que alguien volvería a proponer (validación de
   cargas, SQLite, optimizador IA…).
4. **Es una excepción a una convención** de AGENTS.md (p. ej. permitir un paquete NuGet de build).

No crear ADR para: elecciones locales de implementación, nombres internos, decisiones reversibles
en una sesión. Esas van en comentarios de código o en el cuerpo del commit.

## Cuándo modificar / reemplazar

- Un ADR `aceptado` es **inmutable** en su contenido: solo cambian su Estado y sus enlaces. Se
  permiten correcciones tipográficas y una sección final "Notas posteriores" con fecha.
- Para cambiar la decisión: escribir un ADR nuevo que la reemplace y marcar el viejo como
  `reemplazado por ADR-NNNN`. **Nunca borrar un ADR**: la historia de decisiones es el valor.
- Un `propuesto` sí puede editarse libremente hasta que el dueño lo acepte o rechace.

## Índice

| # | Título | Estado |
|---|---|---|
| [0001](0001-ramas-por-iniciativa.md) | Ramas por iniciativa técnica, no por herramienta | aceptado |
| [0002](0002-secuencia-dinamico-modular.md) | Secuencia de integración de la rama del dinámico modular | aceptado |
| [0003](0003-referencias-autocad-para-ci.md) | Referencias AutoCAD para compilación en CI | aceptado |
| [0004](0004-estrategia-de-versiones-de-autocad.md) | Estrategia de versiones de AutoCAD | aceptado |
| [0005](0005-estrategia-de-unidades.md) | Estrategia de unidades | aceptado |
| [0006](0006-autocad-solo-en-plugin.md) | AutoCAD solo en RackCad.Plugin | aceptado |
| [0007](0007-catalogos-csv-excel-first.md) | Catálogos CSV Excel-first sin base de datos | aceptado |
| [0008](0008-secciones-unificadas-por-rol.md) | Perfiles estructurales unificados en secciones.csv por rol | reemplazado por [ADR-0020](0020-catalogo-neutral-de-secciones-estructurales.md) |
| [0009](0009-identidad-guid-embebida-en-dwg.md) | Identidad de rack mediante GUID embebido en el DWG | aceptado |
| [0010](0010-actualizar-redibuja-insertar-liga-vistas.md) | Actualizar redibuja e Insertar agrega una vista ligada | aceptado |
| [0011](0011-parametros-dinamicos-con-patron-array.md) | Parámetros dinámicos mediante definiciones compartidas con patrón ARRAY | aceptado |
| [0012](0012-producto-sin-dependencias-nuget.md) | Código de producto sin dependencias NuGet | aceptado |
| [0013](0013-parrilla-una-por-tarima.md) | Parrilla una por tarima, contada en `SelectiveFrontalBuilder.ParrillaRow` | aceptado |
| [0014](0014-copia-central-seguridad-selectivo.md) | Copia centralizada de la selección de seguridad del selectivo en `DeepCopy` | aceptado |
| [0015](0015-entrada-numerica-localizada.md) | Entrada numérica localizada sin separador de miles | aceptado |
| [0016](0016-cantidad-parrilla-acotada.md) | Cantidad de parrilla acotada por la UI y por el builder | aceptado |
| [0017](0017-validacion-cargas-diferida-ram-elements.md) | Validación estructural de cargas diferida a RAM Elements | aceptado |
| [0018](0018-optimizador-layout-ia-diferido.md) | Optimizador de layout con IA diferido; `RACKLAYOUT` determinista vigente | aceptado |
| [0019](0019-shell-visual-de-editores-por-composicion.md) | Shell visual de editores por composición y slots, agnóstico al sistema | aceptado |
| [0020](0020-catalogo-neutral-de-secciones-estructurales.md) | Catálogo neutral de secciones estructurales | aceptado |
| [0021](0021-identidad-unidades-y-presentacion-de-secciones.md) | Identidad, unidades y presentación de secciones estructurales | aceptado |
| [0022](0022-geometria-parametrica-de-secciones-estructurales.md) | Geometría paramétrica y representación prismática de secciones estructurales | aceptado |
| [0023](0023-geometria-visual-derivada-perfiles-s.md) | Geometría visual derivada para los perfiles S (IPS) | aceptado |
| [0024](0024-fundacion-cantilever-base-columna.md) | Fundación Cantilever: diseño en Domain, resolución en Application y autoridad compartida base–columna | aceptado |
| [0025](0025-brazo-cantilever-cuerpo-compuesto-y-conexion.md) | El brazo Cantilever: cuerpo simple o compuesto, y su conexión a la columna | aceptado |
| [0026](0026-estacion-cantilever-niveles-altura-y-bom.md) | La estación Cantilever: caras, niveles, altura y BOM por componentes | aceptado |
| [0027](0027-linea-cantilever-intervalos-y-arriostramiento.md) | La línea Cantilever: intervalos, distribución de paneles y arriostramiento | aceptado |
| [0028](0028-cantilever-persistencia-vistas-editor-y-dibujo.md) | Cantilever visible: persistencia, registro, vistas, editor y materialización | aceptado |
| [0029](0029-contrato-funcional-comun-de-ventanas-wpf.md) | Contrato funcional común de ventanas WPF | aceptado |
| [0030](0030-fondo-por-celda-push-back-y-envolvente-derivada.md) | El fondo de Push Back es de la celda; el del frente es una envolvente derivada | aceptado |
| [0031](0031-push-back-compuesto-estructura-unica-y-configuracion-por-lado.md) | El Push Back compuesto tiene UNA estructura física y DOS configuraciones funcionales | aceptado |
| [0032](0032-selectivo-pendiente-comprometido-y-autoridades-por-fondo.md) | El editor Selectivo separa valor pendiente de estado comprometido, y cada propiedad tiene una autoridad por fondo | aceptado |
| [0033](0033-validacion-por-clase-de-evidencia-y-sha-exacto.md) | La validación se organiza por clase de evidencia y por SHA exacto, no por equivalencia de contenido | propuesto |
| [0034](0034-project-variables-autoridad-drawing-level.md) | Variables de proyecto como autoridad persistente de nivel dibujo y referencias tipadas por VariableId | aceptado |
| [0035](0035-visibilidad-de-cotas-por-tipo-de-vista.md) | Visibilidad de cotas por tipo de vista del rack | aceptado |
| [0037](0037-reutilizacion-de-cabecera-por-copia-y-distribucion-por-lotes.md) | Reutilizar una configuración de cabecera es copiarla y distribuirla por lotes: destinos por sistema, preparación todo-o-nada y autoridades de normalización propias | aceptado |
| [0038](0038-motor-expresiones-parametricas-y-edicion-formula-aware.md) | Motor de expresiones paramétricas (ID22B, Expression Engine) y edición de fórmulas | reemplazado por [ADR-0040](0040-motor-expresiones-parametricas-y-guarda-de-complejidad-sintactica.md) |
| [0039](0039-custom-properties-persistencia-autoridad.md) | Contrato de persistencia y autoridad de Custom Properties | aceptado |
| [0040](0040-motor-expresiones-parametricas-y-guarda-de-complejidad-sintactica.md) | Motor de expresiones paramétricas (ID22B, Expression Engine), edición de fórmulas y guarda de complejidad sintáctica | reemplazado por [ADR-0041](0041-motor-expresiones-parametricas-identidad-textual-y-cualificador-clave-exacta.md) |
| [0041](0041-motor-expresiones-parametricas-identidad-textual-y-cualificador-clave-exacta.md) | Motor de expresiones paramétricas, edición de fórmulas e identidad textual con cualificador de clave exacta | reemplazado por [ADR-0043](0043-motor-expresiones-parametricas-causas-multiples-y-recuperacion-segura.md) |
| [0042](0042-preparacion-de-vistas-antes-de-materializar.md) | Preparar la vista antes de materializarla: primera vista libre, varias vistas de un rack en un flujo y colocación de grupo que conserva la identidad | aceptado |
| [0043](0043-motor-expresiones-parametricas-causas-multiples-y-recuperacion-segura.md) | Motor de expresiones paramétricas, edición de fórmulas, identidad textual y recuperación segura con causas múltiples | aceptado |
| [0045](0045-workflow-v2-ciclo-evidencia-e-integracion.md) | Workflow V2 — Initiative lifecycle, evidence and integration governance | aceptado |
| [0044](0044-hechos-neutrales-de-vistas-compartidas.md) | Hechos neutrales de vistas compartidas y consumo desde main | aceptado |
| [0046](0046-protocolo-de-ejecucion-delegada-de-agentes.md) | Protocolo de ejecución delegada de agentes (Controller Codex, Worker y entrega estructurada) | aceptado |
| [0051](0051-exportacion-excel-nativa-sobre-la-plataforma.md) | Exportación Excel nativa (Table y PivotTable) sobre la plataforma, sin biblioteca externa | aceptado |
| [0049](0049-parametros-calculados-namespace-rack-y-resumen-de-proyecto.md) | Parámetros calculados de solo lectura, namespace built-in `rack` del motor de expresiones y resumen de proyecto (sucesor parcial de ADR-0043) | aceptado |
| [0052](0052-editor-clasico-legacy-ventana-rackcad-soportada.md) | El editor clásico queda como legacy; la ventana RackCad es el editor soportado | aceptado |
| [0053](0053-cabecera-estructural-construccion-catalogo-y-frontera-de-persistencia.md) | La cabecera declara su construcción; el catálogo legado reparte por `construccion` y una estructural se rechaza por defecto | aceptado |
| [0054](0054-rack-con-cabeceras-estructurales-linea-de-esquema-y-entradas.md) | Un rack con cabeceras estructurales vive en una línea de esquema propia; las entradas que no lo conocen lo rechazan o avisan | aceptado |
| [0055](0055-propiedades-vinculables-una-fila-validador-unico-e-insercion-acreditada.md) | Una propiedad vinculable del Selectivo es una fila de catálogo; un solo validador compara antes y después, y un rack nuevo se inserta con sus vínculos acreditados | aceptado |
| [0056](0056-vinculos-por-elemento-del-selectivo.md) | Cada fondo, frente, celda o poste del Selectivo guarda su propio vínculo, identificado por su posición | aceptado |
| [0057](0057-plantillas-de-la-biblioteca-con-vinculos.md) | Las plantillas del Selectivo guardan sus vínculos, y al abrirlas cada uno busca su variable por el nombre | aceptado |
| [0058](0058-variables-si-no.md) | Variables de proyecto Sí/No, y los sí/no del Selectivo se vinculan a ellas por referencia directa | aceptado |
| [0059](0059-variables-de-lista.md) | Variables de proyecto de lista, y las elecciones de lista del Selectivo se vinculan a ellas por referencia directa | aceptado |
| [0060](0060-variables-de-numero-y-conteos.md) | Variables de proyecto de número, y los números y conteos del Selectivo se vinculan a ellas, también los que cambian su estructura | aceptado |
| [0061](0061-plantillas-de-dibujo-copia-por-rack-y-enlace-por-id.md) | Plantillas de dibujo: copia en cada rack, registro en el dibujo y enlace por identificador | aceptado |
| [0062](0062-vinculos-en-la-rejilla-de-seguridad.md) | El tope y la parrilla de cada celda se vinculan en la casilla de la rejilla de seguridad, y cada vista de «Mostrar cotas en» es un sí/no | aceptado |
| [0063](0063-partidas-calculadas-del-bom.md) | Partidas calculadas del BOM: cantidades con fórmula sobre las métricas del rack | aceptado |
| [0064](0064-variables-en-dinamico-y-push-back.md) | Variables en Dinámico y Push Back: un catálogo de campos por sistema sobre las piezas comunes | aceptado |
| [0065](0065-variables-de-texto-y-propiedades-que-las-siguen.md) | Variables de texto, y propiedades personalizadas de racks y proyecto que las siguen | aceptado |
| [0066](0066-variables-en-las-plantillas-de-dibujo.md) | Variables en las plantillas de dibujo: los vínculos en el registro del dibujo y solo números en cada rack | aceptado |
| [0067](0067-condiciones-en-las-formulas.md) | Condiciones en las fórmulas: comparaciones, SI, Y, O y NO, y dos clases de resultado, número y condición | aceptado |
| [0068](0068-variable-dentro-de-la-lista.md) | La variable de una lista o de un sí/no se pide dentro de la lista: la opción «Variable…» y un botón junto a cada casilla | aceptado |
| [0069](0069-partida-personalizada-del-bom.md) | Una partida del BOM puede ser una pieza personalizada: una descripción libre en vez de una pieza del catálogo | aceptado |
| [0070](0070-variables-en-la-tabla-de-las-plantillas.md) | Las variables de una plantilla de frente o de nivel se escriben en su tabla: «=» en los números, «Variable…» en las listas y un renglón «Todos» | aceptado |
| [0071](0071-larguero-de-un-solo-lado-por-celda.md) | El larguero de una celda del Selectivo puede ir de un solo lado, y cada fondo tiene una frontal por lado | aceptado |
| [0073](0073-la-torre-de-picking-como-rack-guardado.md) | La torre de picking es un rack guardado, con su tipo, su envoltura en cada vista y su documento | aceptado |
| [0076](0076-la-torre-de-picking-por-frente.md) | La torre de picking se describe frente por frente y se arma con los bloques que ya existen; esquema 2.0 | aceptado |
| [0078](0078-peralte-de-los-postes-en-la-plantilla-de-cabecera.md) | El peralte de los postes en una plantilla de cabecera: «El de cada rack» (lo de siempre, con variable del rack) o «El de la plantilla» (con número o variable en la plantilla) | aceptado |
| [0079](0079-la-torre-de-picking-se-edita-como-los-demas-racks.md) | La torre de picking se edita como los demás racks: altura calculada, variables, plantillas de cabecera y «Actualizar» | aceptado |
| [0080](0080-un-solo-tipo-de-numero-y-unidades-entre-corchetes.md) | Un solo tipo de variable de número, en pulgadas en una medida y sin unidad en una cantidad, y unidades entre corchetes, también [cm] y [m] | aceptado |
| [0081](0081-seguridad-y-pestanas-de-la-torre-de-picking.md) | La torre de picking lleva elementos de seguridad, y su página tiene las pestañas de los demás editores | aceptado |
| [0082](0082-el-troquel-del-poste-elige-el-larguero-de-los-pisos-de-pasillo.md) | Los pasillos de la torre llevan piso, el troquel del poste elige sus largueros y cada cabecera puede tener su altura | aceptado |
| [0083](0083-el-cierre-documental-se-acredita-con-su-ci.md) | El cierre documental se acredita con la CI de su propio SHA | aceptado |
| [0084](0084-las-pruebas-del-editor-clasico-no-son-obligatorias.md) | Las pruebas del editor clásico no son obligatorias | aceptado |
| [0085](0085-la-viga-suelta-es-un-rack-del-dibujo.md) | Una viga suelta es un rack del dibujo, y su plantilla vive en el registro de plantillas | propuesto |
| [0086](0086-la-columna-suelta-es-un-rack-del-dibujo.md) | Una columna suelta es un rack del dibujo, y guarda la viga que recibe | propuesto |
| [0087](0087-un-marco-rigido-es-un-rack-del-dibujo.md) | Un marco rígido es un rack del dibujo que une una columna y una viga hechas por sus motores | propuesto |
| [0088](0088-el-acero-de-los-tuneles-de-la-torre.md) | El acero de los túneles de la torre son marcos rígidos y vigas de I-88, puestos por la torre | propuesto |

Iniciativa `docs/adr-retroactivos` (I-07): los ADR-0006…0018 retro-documentan las trece decisiones de la
antigua tabla de HANDOFF §7, una por ADR, y fueron **aceptados por el dueño el 2026-07-22** («Sí,
apruebo»; decisión versionada en
[`docs/automation/decisions/I-07.md`](../automation/decisions/I-07.md)). Con la integración de I-07 esas
decisiones dejan de conservarse en HANDOFF §7 y pasan a estos registros; la matriz decisión → ADR vive en
el [contrato de I-07](../initiatives/I-07-adr-retroactivos.md). El ADR-0002 histórico
(`0002-secuencia-dinamico-modular.md`) conserva su archivo de evidencia hermano
(`0002-paso0-evidencia.md`), no indexado por ser un apéndice de la misma decisión, no un ADR aparte. Los
ADR-0017 y 0018 registran diferimientos por decisión del dueño con respaldo documental; su limitación de
evidencia queda escrita en cada registro.

Iniciativa I-36A (`architecture/catalogo-secciones-estructurales`): **ADR-0020 reemplaza a ADR-0008**.
El reemplazo es de **autoridad conceptual** —`StructuralSection` pasa a ser la autoridad neutral de la
sección transversal, sin rol de miembro—, **no de comportamiento**: `secciones.csv` y su división por
`rol` siguen operando sin cambio como catálogo legado de los miembros actuales hasta que las
migraciones futuras, una por configurador, las retiren. **ADR-0021 NO reemplaza a ADR-0005**: la
pulgada sigue siendo la unidad geométrica interna y la política del DWG no cambia; ADR-0005 solo
recibió una nota posterior con el enlace. Ambos ADRs recogen decisiones vinculantes del dueño
versionadas en [`docs/automation/decisions/I-36A.md`](../automation/decisions/I-36A.md).

**ADR-0021 quedó `aceptado` el 2026-07-28**, junto con el gate `owner-validation` de I-36A y sus siete
puntos. Estuvo deliberadamente en `propuesto` durante tres rondas —su decisión central, la política
exacta de IDs, seguía bajo gate y el dueño la había rechazado parcialmente en la primera—, y pasó a
`aceptado` solo cuando la aceptación fue expresa: identidad
`{ID_NAMESPACE}-{FAMILIA}-{EDI_NORMALIZADO}`, `ID_NAMESPACE` como autoridad explícita declarada por la
fuente, `AISC-SHAPES` con namespace `AISC`, la revisión fuera del ID, y para `HSS4X4X1/4` su Manual
Label visible con EDI `HSS4X4X.250` e ID `AISC-HSS-RECT-HSS4X4X_250`.

Iniciativa I-36B (`architecture/geometria-secciones-estructurales`): **ADR-0022 quedó `aceptado` el
2026-07-28** y no reabre a ADR-0020 ni a ADR-0021. Nació `propuesto` a propósito: sus decisiones
—origen en el centroide tabulado, Z longitudinal, sección frente a instancia prismática, radios solo
derivables de forma documentada, wireframe sin líneas ocultas y bloque interno en vez de biblioteca por
designación— son **verificables sobre el dibujo real**, y el gate `owner-validation` de I-36B incluía
AutoCAD, así que aceptarlas antes de que el dueño las mirase habría dicho lo contrario de lo que
ocurría. El dueño ejecutó el smoke focalizado y el checklist completo y aprobó los doce puntos.

Dos apuntes que el registro deja explícitos y conviene no perder. **Los canales C son
`TabulatedDerived`, no una geometría idéntica a la de una librería comercial**: al compararlos, el dueño
constató que les falta la conicidad de los patines, los redondeos de punta y las transiciones del
laminado, y que esa diferencia es justamente la que explica el error de área conocido del 5.545 %. La
aceptó sin bloquear, con la condición expresa de **no inventar** esas dimensiones aquí. Y la **mejora
visual de perfiles laminados junto con los perfiles IPS/S** queda **diferida como requisito futuro
obligatorio** a una iniciativa separada, que deberá mantener apartada la geometría visual de la
tabulada y **no alterar** esta última.

Iniciativa I-36D (`feature/perfiles-aisc-s`): **ADR-0023 quedó `aceptado` el 2026-07-28** y es esa iniciativa
separada. **No reemplaza** a ADR-0020, ADR-0021 ni ADR-0022: los **extiende** para el caso que
ADR-0022 difirió por nombre. Introduce la primera geometría de RackCad que **no** es trazable punto a
punto a un dato publicado, y por eso separa dos autoridades: la **tabulada** (AISC conserva identidad,
dimensiones, `A`, peso, propiedades y centroide tabulado) y la **visual derivada** (RackCad declara
como propias la pendiente `1:6`, la interpretación de `tf` como espesor medio del vuelo libre, el
radio visual del filete, la terminación de punta y las advertencias). El motivo está medido, no
supuesto: la AISC Shapes Database v16.0 **no publica pendiente de patín ni ningún radio explícito**, y
una S sin pendiente se lee como una **W** —una pérdida de familia, no de detalle, que es lo que la
distingue del caso ya aceptado de los canales C—. La regla **degenera exactamente** en la de ADR-0022
cuando la pendiente es cero, así que no bifurca el modelo geométrico. La autoridad viaja en un eje
**ortogonal** a `SectionFidelity` (`TabulatedConstrained` frente a `VisualDerived`), que no cambia.
Como en I-36B, **solo el dueño podía aceptarla y solo después de ver el dibujo real**: ejecutó la
validación manual en AutoCAD 2025 y **ADR-0023 quedó `aceptado` el 2026-07-28**, con los nueve puntos
de su sección de aceptación y sin observaciones. La aceptación **no amplía** el alcance: no autoriza
extender la convención a otras familias, ni radio de punta, ni sólidos 3D, ni que I-37 defina geometría
de S por su cuenta.

Iniciativa I-37A (`architecture/cantilever-base-columna`): **ADR-0024 quedó `aceptado` el 2026-07-29**. Es el primer ADR
del lado **consumidor** del catálogo neutral y fija cuatro cosas que condicionan todo lo que Cantilever
construya encima: el **diseño vive en Domain con el id de sección como texto** (Domain no puede referenciar
Application, y `StructuralSectionId` tiene constructor privado y ningún `JsonConverter`, así que el DTO
guardaría texto de todos modos); el **resultado es híbrido**, con un tipo por **naturaleza física** —perfil
del catálogo, placa, cartabón, troquel— y el rol como enum dentro del plan de miembro, en vez de una
jerarquía por rol que multiplicaría los `switch`; el **patrón de conexión base–columna tiene una sola
autoridad**, y su coincidencia se comprueba sobre un **datum lógico** (X, Z y eje) y nunca comparando
centros 3D separados por el espesor de una placa; y **`NominalCutLength` existe, es igual a la longitud
geométrica y no está liberada para fabricación**. Toda dimensión exterior se deriva de
`StructuralSectionGeometry.Bounds`, nunca de `d`/`bf`/`tw`/`tf`, lo que mantiene intacta la frontera que
ADR-0020 y ADR-0022 fijaron. **No decide** vistas, persistencia, registros, BOM ni peso: cada una es una
decisión de su propia iniciativa.

A diferencia de ADR-0022 y ADR-0023, cuyo gate era **ver el dibujo**, ADR-0024 se aceptó **sobre el
código**: I-37A no dibuja nada —sin vistas, editor, persistencia ni Plugin—, así que lo verificable de sus
contratos son las invariantes y las guardas, no una captura. Veredicto normativo
`OWNER_APPROVED_ADR_0024` sobre el SHA técnico `1552367`. La aceptación **no** autoriza vistas, UI,
AutoCAD, persistencia de proyecto, brazos, estaciones, separadores, arriostres, BOM, peso, cálculo,
fabricación ni cambios a I-36.

Iniciativa I-37B (`architecture/cantilever-brazo`): **ADR-0025 quedó `aceptado` el 2026-07-29**. Extiende ADR-0024 de
forma **aditiva** y decide las cuatro cosas que la base no tenía: que el cuerpo del brazo es una
**colección** de miembros con el arreglo como enum —y no una subclase por arreglo, que multiplicaría los
`switch` de tipo—; que la longitud capturada es el **corte del perfil** y no incluye placas, así que cambiar
un espesor **mueve** el brazo en vez de acortarlo; que el brazo **selecciona** troqueles ya resueltos de la
columna y **observa** su pitch en vez de recalcularlo; y que un perfil demasiado aperaltado para sus filas
**se rechaza** en lugar de estirar la placa en silencio. La orientación canónica del canal se **leyó** de
`ChannelSectionGeometryBuilder` —dorso a −X, patines abriendo a +X— y de ahí salen los dos arreglos dobles
sin leer una sola dimensión tabulada.

Se aceptó **sobre el código**, como ADR-0024 y por la misma razón: I-37B no dibuja. Veredicto normativo
`OWNER_APPROVED_ADR_0025_WITH_CURRENT_DATUM` sobre el SHA técnico `00d8126`. El sufijo del veredicto no es
adorno: la aceptación **conserva expresamente el datum actual**, según el cual la cara exterior de la placa
de conexión es el **origen del plano de corte**. Con pendiente y corte a escuadra eso **no** es quedar a
ras —una zona del perfil penetra visualmente la placa y la opuesta deja holgura, y las dos magnitudes se
reportan **por separado**—, así que lo aceptado es una **aproximación visual declarada** y no una geometría
exacta; el **corte inclinado** y la **preparación de extremo** siguen fuera de alcance. La aceptación **no**
autoriza estación, niveles, doble cara, separadores, arriostres, línea, BOM, peso, persistencia,
`RackSystemKind`, registros, editor, preview, vistas, AutoCAD, bloques, fabricación, cálculo resistente ni
cambios funcionales en I-36 o I-37A.

Iniciativa I-37C (`architecture/cantilever-estacion-bom`): **ADR-0026 quedó `aceptado` el 2026-07-29**. Extiende ADR-0024 y
ADR-0025 hacia el primer **compositor**, y decide las cinco cosas que ninguna de las dos piezas tenía: que
una **góndola doble** es **una** columna con **dos** bases espejadas y no dos estaciones —modelarla como dos
subensambles duplicaría la columna y el BOM contaría mal—; que los **templates** de estación no llevan los
valores que la estación gobierna, para que no exista una altura o un índice dormidos; que la dependencia
circular **altura → troqueles → niveles → altura** se resuelve con una **secuencia explícita** sobre una
**autoridad única de retícula** que I-37A también consume, y con un **pase final verificado** que falla
cerrado si difiere; que el **claro libre** se mide cuerpo a cuerpo en el plano de conexión y el ajuste es
**obligatorio hacia arriba** a un índice de troquel; y que el **componente del BOM** es lo atornillable —una
columna con su base o bases, y cada brazo—, con los troqueles fuera y con un brazo idéntico en los dos lados
contando como **el mismo** componente.

Se aceptó **sobre el código**, como las dos anteriores de la línea y por la misma razón: I-37C todavía no
dibuja. Veredicto normativo `OWNER_APPROVED_ADR_0026` sobre el SHA técnico `e1c3cab`, con **dos
caracterizaciones previas** —la retícula regular y las métricas de conexión del brazo— y **veintitrés**
regresiones comprobadas en rojo. Sus veintidós puntos aceptados están enumerados en su propia sección, y
**no se reabren en I-37D**: la iniciativa final del MVP compone la estación, no vuelve a decidir cómo se
resuelve.

Dos de esos puntos merecen leerse juntos, porque son la respuesta a una circularidad real. La **retícula
regular** tiene una sola autoridad, que I-37A también consume, y **acumula** —no multiplica— para preservar
exactamente lo que I-37A enviaba; su **dominio** es numérico y derivado de la precisión del `double`, no un
límite comercial. Con eso la dependencia altura→troqueles→niveles→altura se resuelve como una secuencia de
once pasos cuyo pase final se **verifica** contra el layout previo y **falla cerrado** si difiere.

Iniciativa I-37D (`feature/cantilever-mvp-final`): **ADR-0027 y ADR-0028 nacieron `propuestos` y quedaron
`aceptados` el 2026-08-03**, tras la validación manual del Owner en AutoCAD 2025
(`OWNER_APPROVED_I37D_MANUAL_VALIDATION`, sin defectos bloqueantes). Entre los dos cierran el MVP. **ADR-0027** decide la geometría de la línea: que un intervalo es del **par** de estaciones
adyacentes —y no de una de ellas, que es lo que convertiría a la primera o la última en un caso especial y
haría contar un separador dos veces—; que la cantidad de paneles arriostrados es una **regla**,
`max(1, ceil((H − 72)/60))`, que reproduce las doce filas de la tabla de producto y sigue respondiendo en la
altura trece; que los paneles se agrupan **desde abajo en bloques de dos** con el bloque incompleto arriba y
sólo el remanente repartido a los extremos; que el **corte de un separador** lo dictan los **agujeros de las
placas de columna** y nunca la separación entre centros, porque restar un ancho de columna cableado deja de
valer al cambiar de sección; y que un tensor **cold rolled** necesita **adaptadores**, porque una varilla no se
taladra y atornilla como un perfil y sin ellos el BOM no se puede comprar.

**ADR-0028** decide cómo se hace visible: se persiste la **intención** versionada y nunca el resultado
resuelto; el sistema entra en el **registro vigente** y ningún string de kind vive fuera de él; las tres vistas
son **planes puros** que sólo el Plugin materializa, de modo que una vista se puede probar sin AutoCAD; el
editor va **sobre el shell visual común** y una operación de matriz produce **una** regeneración y no una por
celda; y la materialización **reutiliza** el Drawing vigente en vez de copiar otro sistema. Su gate es el
**veredicto manual del Owner en AutoCAD 2025**: CI verde es necesario y **no** suficiente, porque las pruebas
no ven los bloques DWG reales.

Iniciativa I-39A (`architecture/contrato-funcional-ventanas-wpf`): **ADR-0029 nació `propuesto` y quedó
`aceptado` el 2026-08-07** por el dueño, con el veredicto `OWNER_APPROVED_I39A_MANUAL_VALIDATION` sobre el
candidato validado en AutoCAD 2025 — el mismo criterio de ADR-0023 en I-36D: un ADR que gobierna lo que se ve
no se acepta a ciegas, sino después de ver la ventana real. **No reemplaza a ninguna ADR: complementa
ADR-0019**, que decide cómo se compone lo visual, mientras
ADR-0029 decide cómo se comporta lo funcional —estado, transacción, acciones y motivos de bloqueo, validación,
preview, dirty, cierre, teclado, foco, ownership, tamaño, diagnóstico y recomputación observable—. ADR-0019
permanece `aceptado` e inmutable y ninguna de sus seis reglas se reabre. Sus decisiones de fondo: el inventario
de ventanas se hace **por tipo y nunca por `x:Name`**; cuatro arquetipos con asignación obligatoria; estados
**ortogonales** en vez de un enum lineal; el preview con **dos ejes**, autoridad y frescura; cinco grados en un
valor capturado, donde una entrada inválida **no** sobrescribe en silencio un valor aplicado válido; acciones
que declaran semántica y **motivo visible al bloquearse**; Escape que **no** puede perder cambios en silencio y
un único camino de cierre para botón, Escape, `Alt+F4` y botón de sistema; dirty como propiedad de un **ámbito**
y no de la ventana; y el contrato de tamaño **por arquetipo**, de modo que el arquetipo B no hereda los mínimos
del editor rico A. **No** decide MVVM, **no** unifica los mecanismos de recomputación, **no** fija resolución ni
DPI mínimos y **no** autoriza corregir el defecto de Escape de Push Back, que espera a I-39B. Decisiones
vinculantes del Owner en [`docs/automation/decisions/I-39.md`](../automation/decisions/I-39.md).

Iniciativa I-54 (`architecture/propiedades-personalizadas`): **ADR-0039 nació `propuesto` y quedó `aceptado` el
2026-09-13**, con el consenso técnico del Coordinador y del Arquitecto sobre la Proposal V5 de I-54 y la aceptación
explícita del Owner (“Acepto”). Con ella se completa el Consensus Freeze de I-54; no inicia la implementación. El
número 0037 ya figura en este índice, desde la integración de I-53 (E1) en `main`; 0036 y 0038 siguen tomados por
I-52 e I-49 en sus ramas y aún no figuran en él. Registro en
[`docs/automation/decisions/I-54.md`](../automation/decisions/I-54.md).

Iniciativa I-55 (`feature/creacion-de-vistas`): **ADR-0042 nació `propuesto` el 2026-09-14 y quedó `aceptado` el
2026-09-21**. La aceptación recae sobre Proposal V5 y la reconciliación G2I, después de `Coordinator = AGREED`,
`Architect = AGREED`, M-01/OD-1..OD-8 aceptadas y [ADR-0044](0044-hechos-neutrales-de-vistas-compartidas.md) integrado
mediante `integration/I-57`. Es un ADR de producto y no redefine los hechos neutrales de Shared View Foundation.
**Complementa a ADR-0010**, que sigue `aceptado` y recibió una nota posterior fechada; no lo reemplaza. La aceptación
completa el Consensus Freeze y abre únicamente G3 de I-55, caracterización de producto sin cambios de producción.
Registro en [`docs/automation/decisions/I-55.md`](../automation/decisions/I-55.md).

Iniciativa I-72 (`feature/cabecera-estructural-atornillada`): **ADR-0053 nació `propuesto` el 2026-11-29 y quedó `aceptado` ese
mismo día** por el Owner («Acepto el Adr»), después del Consensus Freeze de la Proposal V6 y antes de cualquier código. Es una
proyección de esa Proposal. **No reemplaza a ningún ADR:** delimita la decisión 4 de ADR-0020 —`secciones.csv` recibe una familia
nueva de miembros con bloque y una columna que cambia su reparto— y extiende las decisiones 4 y 5 de ADR-0049 solo para el kind
`cabecera`. ADR-0020 y ADR-0049 recibieron una nota posterior fechada. Registro en
[`docs/automation/decisions/I-72.md`](../automation/decisions/I-72.md) §9.

**ADR-0054 nació `propuesto` el 2026-12-03** con la enmienda A-7 de I-72 **y quedó `aceptado` ese mismo día** por el Owner («Sí, lo
acepto»). Antes de aceptarse se revisó con la enmienda A-8: un rack usa un solo tipo de cabecera (decisión 7). Amplía las
decisiones 2, 4 y 6 de ADR-0053 para los racks de Selectivo, Dinámico y Push Back que llevan cabeceras estructurales: línea de
esquema `3.0`, aviso de `RACKEDITAR`, frontera de la biblioteca de diseños y puerta de salida única. **No reemplaza a ADR-0053**,
que recibió una nota posterior fechada. Registro en [`docs/automation/decisions/I-72.md`](../automation/decisions/I-72.md) §§21–23.

**ADR-0056 nació `propuesto` el 2026-12-12** con el Lote 04 de I-74 **y quedó `aceptado` ese mismo día** por el Owner («Sí, la acepto»).
Extiende ADR-0055 a las medidas que viven en un fondo, una separación, un frente, una celda o un poste. No reemplaza a ningún ADR. Registro en
[`docs/automation/decisions/I-74-L04.md`](../automation/decisions/I-74-L04.md) §5.

**ADR-0057 nació `propuesto` el 2026-12-13** con el Lote 05 de I-74 **y quedó `aceptado` ese mismo día** por el Owner («Sí, lo acepto»): las plantillas del Selectivo guardan sus vínculos y, al abrirlas en la
ventana RackCad, cada uno busca su variable por el nombre; si falta, la medida entra con el número y avisa. **Reemplaza en parte ADR-0043 D11**
(la exportación a biblioteca, P24.9); ADR-0043 sigue `aceptado` y recibió una nota posterior fechada. Registro en
[`docs/automation/decisions/I-74-L05.md`](../automation/decisions/I-74-L05.md) §5.

**ADR-0058 nació `propuesto` el 2026-12-13** con el Lote 06 de I-74 **y quedó `aceptado` ese mismo día** por el Owner («Sí, lo acepto»): un tipo de variable nuevo, Sí/No, y los sí/no del Selectivo se vinculan
a una variable Sí/No por su nombre, sin condiciones. Una versión anterior no lee el registro de un dibujo que tenga una. Extiende ADR-0055 a
ADR-0057; no reemplaza a ningún ADR. Registro en [`docs/automation/decisions/I-74-L06.md`](../automation/decisions/I-74-L06.md) §5.

**ADR-0059 nació `propuesto` el 2026-12-14** con el Lote 07 de I-74 **y quedó `aceptado` ese mismo día** por el Owner («Acepto el adr»): un tipo de variable por lista (Larguero, Poste, Cotas, la variante de
cada familia de seguridad), que guarda el texto de la opción, y las elecciones de lista del Selectivo se vinculan a una variable de su lista
por su nombre, sin condiciones. Una versión anterior no lee el registro de un dibujo que tenga una. Extiende ADR-0055 a ADR-0058; no
reemplaza a ningún ADR. Registro en [`docs/automation/decisions/I-74-L07.md`](../automation/decisions/I-74-L07.md) §8.

**ADR-0060 nació `propuesto` el 2026-12-14** con el Lote 08 de I-74 **y quedó `aceptado` ese mismo día** por el Owner («Acepto el ADR-0060»): un tipo de variable nuevo, Número (sin unidad, con fórmula), y
la escala de texto, las tarimas por nivel, la cantidad de parrillas y los conteos del Selectivo (fondos, frentes, niveles) se vinculan a
una variable de número; un conteo vinculado cambia la forma del rack como si se escribiera el número, y lo que se quita se lleva sus
vínculos. Una versión anterior no lee el registro de un dibujo que tenga una. Extiende ADR-0055, ADR-0056, ADR-0058 y ADR-0059; no
reemplaza a ningún ADR. Registro en [`docs/automation/decisions/I-74-L08.md`](../automation/decisions/I-74-L08.md) §9.

**ADR-0061 nació `propuesto` el 2026-12-14** y quedó `aceptado` el 2026-12-15 por el Owner («Acepto todo», [decisiones](../automation/decisions/I-74-L15.md) §5). Nació al integrar I-75 e I-76, ramas rápidas sin contrato ni Architect. Por eso se
redactó después de implementar. Registra cómo quedan guardadas en el DWG las plantillas de dibujo de I-76, que sustituyen la
«cabecera tipo» de I-75. Los números 0055 a 0060 ya los usan los ADR de las ramas de I-74 (Lotes 02 a 08), todavía sin integrar.

**ADR-0062 nació `propuesto` el 2026-12-14** con el Lote 09 de I-74 y quedó `aceptado` el 2026-12-15 por el Owner («Acepto todo», [decisiones](../automation/decisions/I-74-L15.md) §5): el tope y la parrilla de cada celda se vinculan a una variable Sí/No en
la casilla de la rejilla de seguridad (un frente y un larguero, iguales en todos los fondos), con un destino nuevo, el campo de un elemento
de una familia; y cada vista de «Mostrar cotas en» es un sí/no del rack. Extiende ADR-0055, ADR-0056 y ADR-0058; no reemplaza a ningún
ADR. Registro en [`docs/automation/decisions/I-74-L09.md`](../automation/decisions/I-74-L09.md).

**ADR-0063 nació `propuesto` el 2026-12-15** con la propuesta de I-77 (ID23, BOM calculado), antes de cualquier código, y quedó `aceptado` ese mismo
día por el Owner («Acepto todo»), con sus preguntas P-1 a P-6 contestadas. Extiende ADR-0038 y ADR-0049; no reemplaza a ninguno. Registro en
[`docs/automation/decisions/I-77.md`](../automation/decisions/I-77.md) §4.

**ADR-0064 nació `propuesto` el 2026-12-15** con el Lote 14 de I-74, antes de cualquier código, **y quedó `aceptado` ese mismo día** por el
Owner («Sí, la acepto»), con sus cinco respuestas: da variables a Dinámico y Push Back con un catálogo de campos por sistema. No reemplaza a
ningún ADR. El número 0063 lo usa la propuesta del BOM calculado (I-77), todavía sin integrar. Registro en
[`docs/automation/decisions/I-74-L14.md`](../automation/decisions/I-74-L14.md) §5.

**ADR-0065 nació `aceptado` el 2026-12-16** con el Lote 19 de I-74, por delegación del Owner (decisión 14 de «Acepto todo»,
[decisiones](../automation/decisions/I-74-L15.md) §5): una variable de texto y las propiedades que la siguen. Complementa ADR-0039; no
reemplaza a ninguno. Registro en [`docs/automation/decisions/I-74-L19.md`](../automation/decisions/I-74-L19.md).

**ADR-0066 nació `aceptado` el 2026-12-17** con el Lote 21 de I-74, por la misma delegación: las variables de las plantillas de dibujo.
Complementa ADR-0061 y ADR-0064; no reemplaza a ninguno. Registro en [`docs/automation/decisions/I-74-L21.md`](../automation/decisions/I-74-L21.md).

**ADR-0067 nació `aceptado` el 2026-12-17** con el Lote 22 de I-74, por delegación del Owner (decisión 14 de «Acepto todo»,
[decisiones](../automation/decisions/I-74-L15.md) §5): condiciones en las fórmulas. Extiende ADR-0040, ADR-0043, ADR-0058 y ADR-0060; no
reemplaza a ninguno. Registro en
[`docs/automation/decisions/I-74-L22.md`](../automation/decisions/I-74-L22.md).

**ADR-0068 nació `aceptado` el 2026-12-17** con el Lote 23 de I-74, por la misma delegación, a propuesta del Owner («Listas y Sí/No»): la
variable de una lista se pide con su opción «Variable…» y la de un sí/no con un botón junto a su casilla. Modifica ADR-0059 §6 (una lista
vinculada ya se cambia a mano, y eso quita su variable); no reemplaza a ninguno. Registro en
[`docs/automation/decisions/I-74-L23.md`](../automation/decisions/I-74-L23.md).

**ADR-0069 nació `aceptado` el 2026-12-17** con el Lote 3 de I-77, por la misma delegación, a pedido del Owner («debería dejarme ingresar
elementos que no existen»): una partida del BOM puede ser una descripción libre, de categoría «Personalizada». Modifica ADR-0063 §2 y su
respuesta P-2; no reemplaza a ninguno. Registro en [`docs/automation/decisions/I-77-L03.md`](../automation/decisions/I-77-L03.md).

**ADR-0070 nació `aceptado` el 2026-12-18** con el Lote 24 de I-74, por la misma delegación, a pedido del Owner («no encuentro sentido a que
haya básicamente dos formularios de la misma plantilla»): las variables de una plantilla de frente o de nivel se escriben en su tabla, y se quita la
sección «Variables y fórmulas». Modifica la pantalla de ADR-0066; lo guardado no cambia. No reemplaza a ninguno. Registro en
[`docs/automation/decisions/I-74-L24.md`](../automation/decisions/I-74-L24.md).

**ADR-0071 nació `aceptado` el 2026-12-17** con I-78, por la misma delegación, a pedido del Owner («largueros en un solo lado», «por celda»), y se
amplió el 2026-12-18 con sus dos órdenes: «Ninguno» en las listas que ya existían, y una frontal por cada lado del fondo. No reemplaza a ninguno. Registro
en [`docs/automation/decisions/I-78.md`](../automation/decisions/I-78.md).

**ADR-0073 nació `aceptado` el 2026-12-18** con el Lote 4 de I-79, por la misma delegación y por la orden nocturna del Owner del 2026-12-17
(avanzar hacia el módulo de picking completo sin esperar su aprobación): la torre de picking es un tipo de rack guardado, como Cantiléver
(ADR-0028). No reemplaza a ninguno. Registro en [`docs/automation/decisions/I-79.md`](../automation/decisions/I-79.md) §8.

**ADR-0076 nació `aceptado` el 2026-12-18** con el Lote 7 de I-79, por la misma delegación y por el rumbo que dio el Owner ese día («la idea es usar
los bloques que ya se tienen», «debe de ser por frente»): la torre de picking se describe frente por frente. Modifica ADR-0073 (el documento pasa
al esquema 2.0 y la sección de `corte` es el número del frente); no reemplaza a ninguno. Registro en
[`docs/automation/decisions/I-79.md`](../automation/decisions/I-79.md) §11. Los números 0072, 0074 y 0075 los usan ramas que todavía no están
en main.

**ADR-0077 nació `aceptado` el 2026-12-18** con el Lote 5 de I-78, por la misma delegación, sobre el boceto que el Owner aprobó («Está excelente ahora,
solo la zona de HSS/IPR no la desarrolles»): un mezzanine modulado es un solo rack guardado, y cada una de sus líneas se arma como un Selectivo. No
reemplaza a ninguno. Los números 0072 a 0076 son de ramas sin integrar de I-78 (rechazadas) y de I-79. Registro en
[`docs/automation/decisions/I-78.md`](../automation/decisions/I-78.md) §8.

**ADR-0078 nació `aceptado` el 2026-12-18** con el Lote 25 de I-74, por la misma delegación, a pedido del Owner («que en la plantilla de el peralte
según el rack o según la plantilla, como en el alto, y si está según el rack, que el rack pueda usar variables»): la plantilla de cabecera elige el
peralte de sus postes, y toda plantilla guardada queda en «El de cada rack». Modifica ADR-0061 (el peralte ya no es siempre de cada lugar) y la lista
`OfThePlace` de ADR-0066; no reemplaza a ninguno. Los números 0072 a 0077 están tomados en las ramas de I-78 e I-79. Registro en
[`docs/automation/decisions/I-74-L25.md`](../automation/decisions/I-74-L25.md).

**ADR-0079 nació `aceptado` el 2026-12-18** con el Lote 8 de I-79, por la misma delegación y a pedido del Owner, que usó la torre del Lote 7 y
encontró cinco diferencias con los demás editores («no se están aceptando variables ni plantillas de ningún tipo»). Modifica el punto 4 de ADR-0076
(una viga por tipo de túnel); no reemplaza a ninguno. Registro en [`docs/automation/decisions/I-79.md`](../automation/decisions/I-79.md) §12. El
número 0077 lo usa una rama que todavía no está en main.

**ADR-0080 nació `aceptado` el 2026-12-18** con el Lote 26 de I-74, por la misma delegación, a pedido del Owner («Hay que unificar, tomar
predeterminadamente in para campos que requieran unidades y nada para los que sean adimensionales, con la opción de colocar, por ejemplo [m]»): las
variables de longitud y de número son una sola clase, una medida la toma en pulgadas y una cantidad sin unidad, y se suman `[cm]` y `[m]`. Modifica
ADR-0060 §1 y §2 y la lista de unidades de ADR-0040 D3; no reemplaza a ninguno. Los números 0072 a 0077 están
tomados en ramas de I-78 e I-79, y el 0079 quedó libre. I-79 usa además el 0078 y el 0080 para otras decisiones: al integrarse, cambia los suyos. Registro en
[`docs/automation/decisions/I-74-L26.md`](../automation/decisions/I-74-L26.md).

**ADR-0081 nació `aceptado` el 2026-12-18** con el Lote 9 de I-79, por la misma delegación y a pedido del Owner («está separado por pestañas», «hacen falta
los elementos de seguridad»). No reemplaza a ninguno. Registro en [`docs/automation/decisions/I-79.md`](../automation/decisions/I-79.md) §13. Las dos
decisiones de la torre se escribieron como ADR-0078 y ADR-0080; esos números entraron a main con los Lotes 25 y 26 de I-74, y las de la torre pasaron a
ser la 0079 y la 0081 en el Lote 10 (2026-12-19), sin cambiar lo que deciden.

**ADR-0082 nació `aceptado` el 2026-12-19** con el Lote 11 de I-79, por la misma delegación y a pedido del Owner («en los frentes de pasillo deben de ir largueros
para piso», «existe poste omega troquel redondo igual que los canales»). No reemplaza a ninguno. Registro en
[`docs/automation/decisions/I-79.md`](../automation/decisions/I-79.md) §15. **Se enmendó el 2026-12-20** con el Lote 12: el piso de un pasillo se apoya en los
entrepaños del mezzanine (ADR-0077) en lugar de cargadores dibujados con líneas. Registro en el mismo archivo, §16.

**ADR-0083 fue `aceptado` por el Owner el 2026-12-20**, a su pedido («me agradaría reducir tiempos de prueba de suite o cuando se corre la suite de
forma innecesaria»), al ordenar su integración. Precisa AGENTS.md y WORKFLOW §§4.5 y 5; no reemplaza a ninguno. Los números 0072 a 0082 están tomados en `main` o en ramas de I-78 e I-79.

**ADR-0084 nació `aceptado` el 2026-12-20**, por decisión directa del Owner en el chat («Sí, quitalas, si se rompe el editor clásico se usa el nuevo»): las
pruebas Legacy salen de la CI y de «Full». Modifica el punto 3 de ADR-0052; no reemplaza a ninguno.
