# Project Handoff

> Estado vivo de RackCad para continuidad entre sesiones. Actualizado: **2026-12-30**.
> La arquitectura se consulta en [ARCHITECTURE.md](ARCHITECTURE.md), el proceso en
> [WORKFLOW.md](WORKFLOW.md), el plan en [ROADMAP.md](ROADMAP.md), los procedimientos en
> [guias/](guias/) y la historia anterior en
> [archivo/transicion-2026-07/handoff-historial-2026-07.md](archivo/transicion-2026-07/handoff-historial-2026-07.md).

## 1. Resumen y estado actual

**2026-12-30 · Las pruebas ya no tocan el perfil del usuario.** Las dos suites usan una carpeta temporal propia para ajustes, plantillas, registro y la disposición de la cabecera. En producción las rutas son las mismas. [Evidencia](automation/evidence/fix-pruebas-perfil-aislado.md).

**2026-12-30 · Arreglo H05: `TROQUEL_TOPE` se define una sola vez.** `connection-points.csv` lo traía dos veces y la segunda fila nunca se leía. Se quita esa fila, por excepción del Owner limitada a ella; la regla de solo añadir filas a los catálogos sigue vigente. El catálogo distribuido ya no tiene errores, y las posiciones y lo que se dibuja no cambian. [Decisión](automation/decisions/fix-troquel-tope-duplicado.md) y [evidencia](automation/evidence/fix-troquel-tope-duplicado.md).

**2026-12-29 · I-62, unidad E1 integrada: reanudar una iniciativa desde su estado versionado.** En el worktree de una iniciativa, `pwsh eng/automation/initiative-state.ps1 resume` comprueba su archivo de estado contra Git y muestra en qué va y qué sigue; `check` solo valida y `update` lo pone al día. El resultado es informativo: no autoriza nada y no sustituye a [WORKFLOW](WORKFLOW.md). El producto no cambia. **I-62 no está integrada:** el resto sigue en su rama. [Diseño](initiatives/I-62-A-8.md) y [evidencia](automation/evidence/I-62-E1-evidence.md).

**2026-12-26 · I-94 integrada: los paquetes de AutoCAD, solo en el CI.** Usar `UseAutoCADNuGetReferences=true` fuera del trabajo «Build Plugin without AutoCAD» falla con `RACKCAD0301` antes de que NuGet pida nada. Si quedan restos de una restauración anterior, falla con `RACKCAD0302`. Compilar el Plugin en Windows con AutoCAD 2025 instalado sigue igual, y el producto no cambia. [Guía de despliegue](guias/despliegue.md), [ADR-0003](adr/0003-referencias-autocad-para-ci.md) y [evidencia](automation/evidence/I-94-evidence.md).

**2026-12-23 · I-88 integrada: «Viga», «Columna» y «Marco rígido».** Tres páginas nuevas en «Nuevo», por orden del Owner («Integra las tres»). Son piezas sueltas con perfiles del catálogo AISC, con sus vistas, su BOM sin peso y sus plantillas:
- **«Viga»:** placas o ángulos en los extremos, despatinado, atiesadores, cartabones y troqueles ([ADR-0085](adr/0085-la-viga-suelta-es-un-rack-del-dibujo.md));
- **«Columna»:** placa base con anclas, tapa, cartabones, y lo que recibe a cada viga ([ADR-0086](adr/0086-la-columna-suelta-es-un-rack-del-dibujo.md));
- **«Marco rígido»:** dos columnas y una viga que entran enteras de sus páginas o de sus plantillas; revisa sus uniones y propone el arreglo ([ADR-0087](adr/0087-un-marco-rigido-es-un-rack-del-dibujo.md)).

La torre (I-79) y el mezzanine (I-78) todavía no las usan. [Evidencia](automation/evidence/I-88-L03-evidence.md).

**2026-12-23 · I-92 integrada en el conjunto OV23.** El panel de vistas agrupa los cortes que se dibujan iguales y ofrece «Solo los distintos» en Selectivo, Dinámico, Push Back y Cantilever (V06). Entran con ella H213 (nombre repetido al recuperar una variable), H200 (buscar, filtrar y localizar en RACKRENOMBRAR), H179/H182 y H181 (Push Back genera una vez y compara más rápido), la prueba H119 y el verificador de paridad H226. [Evidencia y riesgos](automation/evidence/I-92-evidence.md).

**2026-12-22 · I-91 integrada.** El mezzanine elige sus cotas en su pestaña: Ninguna, Mínimo, Estándar o Detallado, y en qué vistas (frontales, cortes y laterales, plantas). Estándar dibuja las de antes y es el valor de los dibujos anteriores. [Evidencia](automation/evidence/I-91-evidence.md).

**2026-12-22 · I-90 integrada.** El panel ofrece selección por grupo, solo faltantes y colocación manual o en fila. Al cancelar, conserva lo ya colocado. Mezzanine filtra las vistas por clave al escribir. [Validación y pendientes de Picking y Viga](automation/evidence/I-90-evidence.md).

**2026-12-22 · I-89 integrada.** La [matriz](FEATURE-PARITY.md) y el [checklist](NEW-SYSTEM-CHECKLIST.md) cubren 68 criterios funcionales en 11 sistemas. Para un sistema nuevo o una función transversal, aplicar [WORKFLOW §4](WORKFLOW.md) y ejecutar el verificador de paridad. [Evidencia](automation/evidence/I-89-evidence.md).

**2026-12-21 · I-82 a I-87.** [Entrega conjunta validada](automation/evidence/I-82-I-87-conjunta.md) de Rendimiento, BOM, biblioteca de variables y ajustes de interfaz. Queda pendiente la rueda sobre la vista previa de Perfil estructural en AutoCAD.

RackCad es un plugin de AutoCAD 2025 (.NET 8, C#/WPF) para diseñar y dibujar racks industriales
con BOM. El trunk único es `main`; Domain y Application son puros, UI usa WPF sin AutoCAD y Plugin
es el único adaptador de la API de AutoCAD.

**I-78, Lote 5 — mezzanine modulado — INTEGRADO** el **2026-12-20**, por orden del Owner («Listo, funciona bien la versión preliminar, aún le falta mucho pero está usable, integra en main»).
Un mezzanine se arma con racks ([ADR-0077](adr/0077-el-mezzanine-es-racks.md)): cada línea es un Selectivo, con sus cabeceras y sus largueros.
- página «Nuevo › Mezzanine» de la ventana RackCad: celdas, líneas de racks y de puros postes, tipos de frente con sus niveles, pisos, pasillos con piso y racks
  de 1 a 10 fondos;
- barandal por nivel con celosía, postes solos reforzados, y qué hay al final de cada pasillo y en cada frente (barandal, entrada, puerta, elevador, pared…);
- el piso se apoya en los entrepaños del bloque del Owner, colgados de los apoyos de los largueros, y lleva su cubierta (MDF, Resindek, losacero…); los metros
  cuadrados por piso;
- vistas (plantas, cortes, laterales y frontales por cara), guardado en el dibujo, «Actualizar» y BOM.

Sin las zonas HSS/IPR, que el Owner dejó fuera. Lo pendiente está en [ideas-futuras](ideas-futuras.md), en las secciones del Lote 5.
[Contrato](initiatives/I-78-L05-mezzanine-modulado.md), [decisiones](automation/decisions/I-78.md) y [evidencia](automation/evidence/I-78-L05-evidence.md).

**I-81 — `RACKRENOMBRAR`, renombrado secuencial de racks — INTEGRADA** el **2026-12-20**, por orden del Owner («Funciona bien […] intenta integrar en main»).
Es el ID80 del Excel:
- se eligen decenas o cientos de racks de los seis sistemas, por cualquiera de sus vistas, y una tabla enseña el nombre de hoy y el nuevo antes de escribir;
- números o letras, con prefijo, sufijo, inicio, incremento y relleno; en el Selectivo, si se pide, un identificador por cada fondo;
- el orden sale de la posición en el plano, en el SCP vigente, o del orden de los clics;
- todo se escribe junto: una transacción, un solo `U`, todos o ninguno. El nombre cambia en todas las vistas, en la etiqueta, en las copias del diseño y en
  los nombres de bloque;
- se quedan bloqueados, con su motivo en la fila, un rack con vistas que no coinciden, con trabajo sin escribir en la ventana o de un tipo desconocido.

Fuera siguen ID81, los nombres por fondo, las plantillas de nombres, `RACKDUPLICAR` y `RACKLAYOUT`. [Contrato](initiatives/I-81-rackrenombrar.md),
[decisiones](automation/decisions/I-81.md) y [evidencia](automation/evidence/I-81-evidence.md).

**I-80 — posición, tamaño y monitores de la ventana RackCad — INTEGRADA** el **2026-12-20**, por orden del Owner («Sí, intégralo»). Es el ID78 del Excel y
corrige el hallazgo H175:
- un botón en la cabecera de la ventana abre el menú «Posición y tamaño»: otro monitor, maximizar, media pantalla, centrar, restaurar, acoplar a AutoCAD,
  desacoplar y restablecer;
- funciona aunque los monitores tengan escalas distintas, como una laptop al 125 % junto a un monitor al 100 %;
- `RACKCAD` ya no mueve una ventana repartida entre dos monitores, y trae de vuelta la que casi no se ve;
- no cierra editores ni pierde borradores, y conserva la paleta de AutoCAD y lo que AutoCAD recuerda de ella.

**Sin probar en AutoCAD, solo en simulación:** tres monitores, uno vertical, desconectar uno con AutoCAD abierto y pantallas al 150 o al 200 %. La ventana
independiente (ID79) sigue diferida. [Contrato](initiatives/I-80-gestion-multimonitor-rackcad.md), [decisiones](automation/decisions/I-80.md) y
[evidencia](automation/evidence/I-80-evidence.md).

**Las pruebas del editor clásico ya no son obligatorias — INTEGRADO** el **2026-12-20**, por orden del Owner («Sí, quitalas, si se rompe el editor clásico
se usa el nuevo»; «Integra en main»). Rama `fix/pruebas-del-clasico-no-obligatorias`, [ADR-0084](adr/0084-las-pruebas-del-editor-clasico-no-son-obligatorias.md);
no cambia RackCad ni las pruebas:
- las Legacy, 451 de la suite de ventanas y 35 de Core, salen de la CI y de lo que «Full» exige. Siguen en el código y se corren a mano;
- un fallo suyo no detiene nada: si algo del clásico se rompe, se usa la ventana RackCad;
- las pruebas que abren el clásico para comprobar cálculo, BOM, guardado o código compartido siguen siendo obligatorias.

El ahorro es pequeño: de 3 a 5 minutos por corrida local de ventanas y menos de medio minuto en la CI.

**Arreglo — pruebas más cortas y sin repeticiones — INTEGRADO** el **2026-12-20**, por orden del Owner («Sí, hay que integrar las 3, luego revisamos la
suite de ventanas»). Son tres ramas en un solo merge, el de `fix/calculo-push-back`:
- **`fix/calculo-push-back`:** recalcular un Push Back repetía trabajo. Buscaba en el catálogo la misma arista por cada altura posible del larguero
  posterior; al abrir un rack generaba dos veces el BOM y los dibujos para tirarlos; y para leer sus variables lo dibujaba entero. El rack y sus dibujos
  son los mismos. `PushBackRecomposeCostTests` lo cuida contando lecturas del catálogo y comparando los dos caminos;
- **`fix/regla-cierre-documental`:** el commit de cierre que solo toca documentos se acredita con la CI de su SHA, sin repetir las suites en local
  ([ADR-0083](adr/0083-el-cierre-documental-se-acredita-con-su-ci.md), aceptado). El Candidato no cambia;
- **`docs/agents-suite-de-ventanas-en-dos-partes`:** `AGENTS.md` dice que la CI corre las dos suites enteras, con la de ventanas repartida en dos máquinas.

El trabajo Core con cobertura pasa de entre 6.5 y 12.5 minutos a entre 5 y 8, según la máquina que toque.

**Arreglo — la suite de ventanas de la CI tardaba demasiado — INTEGRADO** el **2026-12-19**, por orden del Owner («Integra las dos ramas
de CI en main»). Rama `fix/ci-pruebas-de-ventanas`; no cambia RackCad ni las pruebas, solo la CI:
- **causa:** casi todas esas pruebas pasan por un solo hilo, que está ocupado el 99 % de la corrida. No hay una prueba lenta que arreglar;
- la suite corre repartida en dos máquinas a la vez. En una sola, las pruebas que usan el foco real se lo quitarían entre ellas;
- el trabajo obligatorio conserva su nombre, y queda en verde solo si las dos partes pasan y entre las dos hicieron la suite entera.

Esas pruebas pasan de una mediana de 7.3 minutos a unos 5.5, con más tiempo de máquina. [Evidencia](automation/evidence/fix-ci-pruebas-de-ventanas.md).

**Arreglo — la CI con cobertura se cortaba por tiempo — INTEGRADO** el **2026-12-19**, por orden del Owner («Sí, integra en main»). Rama
`fix/ci-tiempo-de-cobertura`; no cambia RackCad, solo la CI y el orden en que corren las pruebas:
- **causa:** `PushBackLinkedPropertyTests` reunía tres recorridos del catálogo entero. xUnit corre en fila los casos de una clase, y esa sola clase marcaba
  la duración del trabajo Core. Tres corridas se cortaron a los 20 minutos y pasaron al repetirlas;
- cada recorrido va en su clase anidada, para que corran a la vez: los mismos casos y las mismas comprobaciones;
- el trabajo Core tiene 40 minutos de límite, y su comentario dice de dónde sale;
- el Plugin se compila sin esperar a las pruebas; los cuatro trabajos siguen siendo obligatorios;
- la cobertura usa `SingleHit`: las líneas y ramas cubiertas son las mismas, y `hits` dice si una línea se ejecutó, no cuántas veces.

Una corrida con cobertura pasó de unos 17 minutos a entre 8 y 12.

**I-74, Lote 26 — un solo tipo de variable de número, con unidades — INTEGRADO** el **2026-12-19**, por orden del Owner («Sí, intégralos»). Lo pidió él: «Hay
que unificar…» ([ADR-0080](adr/0080-un-solo-tipo-de-numero-y-unidades-entre-corchetes.md)):
- las variables de longitud y de número son una sola clase, «Número», con un solo botón;
- una medida toma el número en pulgadas, y una cantidad o una escala, sin unidad;
- otra unidad va entre corchetes, `[mm]`, `[cm]`, `[m]`, `[in]` o `[ft]`, también sin «=».

Nada guardado se reescribe. Un RackCad anterior no abre un rack cuya cantidad sigue a una variable nueva, ni las variables de un dibujo si una usa `[cm]` o
`[m]`: los bloquea, sin dañarlos. [Contrato](initiatives/I-74-L26-un-solo-tipo-de-numero-con-unidades.md), [decisiones](automation/decisions/I-74-L26.md) y
[evidencia](automation/evidence/I-74-L26-evidence.md).

**I-74, Lote 25 — el peralte de los postes en la plantilla de cabecera — INTEGRADO** el **2026-12-19**, por orden del Owner («Sí, intégralos»). Salió de un
reporte suyo: «nos quedamos sin variable para el peralte» ([ADR-0078](adr/0078-peralte-de-los-postes-en-la-plantilla-de-cabecera.md)):
- **arreglo:** un Selectivo abierto ofrece las variables creadas después de abrirlo; era la causa del reporte, confirmada en el AutoCAD del Owner;
- **opción nueva** «Peralte de los postes» en la plantilla de cabecera: «El de cada rack» (lo de siempre, y el rack lo puede dar con una variable) o
  «El de la plantilla» (un número o una variable en la plantilla);
- toda plantilla guardada queda en «El de cada rack»: los dibujos de antes no cambian.

[Contrato](initiatives/I-74-L25-peralte-en-plantilla-de-cabecera.md), [decisiones](automation/decisions/I-74-L25.md) y
[evidencia](automation/evidence/I-74-L25-evidence.md).

**I-78 — larguero de un solo lado en el Selectivo — INTEGRADA** el **2026-12-18**, por orden del Owner («quisiera que eso se integrara a main y apartir
de ahí ya trabajamos con el mezzanine»). En la matriz del Selectivo ([ADR-0071](adr/0071-larguero-de-un-solo-lado-por-celda.md)):
- las listas «Larguero» y «Larguero trasero» tienen «Ninguno»: ese lado de la celda va sin larguero. La matriz dice «solo izq.» o «solo der.»;
- un nivel con un solo lado no lleva tarima, parrilla ni tope, y el BOM y las posiciones de tarima no lo cuentan como si los llevara;
- «Insertar vista…» ofrece dos frontales por fondo: «izquierdo» (adelante, la de siempre) y «derecho» (atrás, vista guardada `frontal-derecha`).

Un RackCad anterior pierde el lado al guardar y dibuja la frontal derecha como la izquierda. [Contrato](initiatives/I-78-mezzanines-larguero-de-un-lado.md),
[decisiones](automation/decisions/I-78.md) y [evidencia](automation/evidence/I-78-evidence.md).

**I-74, Lote 24 — las variables de una plantilla, dentro de su tabla — INTEGRADO** el **2026-12-18**, por orden del Owner («Sí, intégralo»). En la
página «Plantillas de dibujo», una plantilla de frente o de nivel tiene un solo formulario ([ADR-0070](adr/0070-variables-en-la-tabla-de-las-plantillas.md)):
- los números de la tabla aceptan «=» y las listas traen «Variable…»; lo que da cada variable se lee debajo de su renglón;
- el primer renglón, «Todos», escribe en todos los niveles, y dice «varía» cuando difieren;
- arriba, «Niveles» y la elevación aceptan «=», y «Larguero a piso» tiene su botón «Variable…»;
- ya no existe la sección «Variables y fórmulas».

Solo cambia la ventana: el registro de plantillas, los vínculos y los racks se guardan igual, byte por byte, y una prueba lo compara con `bc4b0e80`.
[Contrato](initiatives/I-74-L24-variables-en-la-tabla-de-plantillas.md), [decisiones](automation/decisions/I-74-L24.md) y
[evidencia](automation/evidence/I-74-L24-evidence.md). La ronda correctiva 1, del mismo día y solo de documentos, corrigió los registros del lote y el
aviso, en nueve documentos de reglas, de que Workflow V2 todavía no regía (evidencia §7 y §8).

**I-74, Lotes 02 a 23, e I-77, Lotes 1 a 3 — variables en todo RackCad y BOM calculado — INTEGRADOS** el **2026-12-17**, en un solo merge
`--no-ff` de `feature/i77-l03-partida-personalizada`, que contiene entera la pila de lotes y dos arreglos: `fix/push-back-dos-de-fondo` y
`fix/plantilla-cabecera-claro-corto`. Por orden del Owner («integras en main»). En la ventana RackCad:
- **I-74, variables (ID22).** Los campos de Selectivo, Dinámico, Push Back y Cantiléver, de la cama suelta y de la cabecera suelta siguen a una
  variable del dibujo o a una fórmula:
  - un número se escribe con «=»;
  - una lista tiene «Variable…» como última opción ([ADR-0068](adr/0068-variable-dentro-de-la-lista.md));
  - un sí/no tiene su botón «Variable…».

  Hay variables de número, Sí/No, de lista y de texto ([ADR-0065](adr/0065-variables-de-texto-y-propiedades-que-las-siguen.md)), y fórmulas con condiciones
  ([ADR-0067](adr/0067-condiciones-en-las-formulas.md)). Las plantillas de dibujo también siguen a variables
  ([ADR-0066](adr/0066-variables-en-las-plantillas-de-dibujo.md)).
- **I-77, BOM calculado (ID23).** Cada rack lleva partidas del BOM con cantidad por fórmula, en los cuatro sistemas
  ([ADR-0063](adr/0063-partidas-calculadas-del-bom.md)). Una partida puede ser una pieza personalizada, solo con su
  descripción ([ADR-0069](adr/0069-partida-personalizada-del-bom.md)).
- **Arreglos.** Push Back y Dinámico de 2 de fondo llevan cabecera, separador y poste de cierre, y no dos cabeceras. Las plantillas de cabecera de
  claro corto ya no crecen sin celosía.
- **Pendiente que pidió el Owner.** En las plantillas de frente y de nivel, las variables deben ir en la tabla y no en la sección aparte «Variables y
  fórmulas». Hecho en el Lote 24, arriba.

Los contratos, las decisiones y las guías de validación de cada lote están en `docs/initiatives/`, `docs/automation/decisions/` y
`docs/automation/evidence/`. La integración, en la [evidencia](automation/evidence/I-74-I-77-integracion-evidence.md).

**I-75 e I-76 — Selectivo de entrepiso y Plantillas de dibujo — INTEGRADAS** el **2026-12-14**, juntas, en un solo merge de
`feature/plantillas-cabecera`, que contiene entera a `feature/selectivo-mezzanine`. Son ramas rápidas por decisión del Owner, sin
contrato ni Architect, e integradas por su orden («Integra I-75 e I-76 a main»). En la ventana RackCad:
- **I-75, Selectivo de entrepiso:**
  - el larguero trasero de cada celda puede ser distinto del delantero, con el mismo peralte y la misma ménsula (`SelectiveBackBeam`);
  - cada poste puede subir sobre su cabecera como poste de barandal, adelante, atrás o los dos (`PostFrontExtensions` /
    `PostBackExtensions`), solo con cabecera formada.
- **I-76, sección «Plantillas de dibujo»:**
  - plantillas de cabecera: en Selectivo, por poste; en Dinámico y Push Back, una por rack;
  - plantillas de frente y de nivel en Selectivo, con parrilla y tope por nivel («Con», «Sin» o «Cada rack»);
  - «Actualizar» redibuja todos los racks que usan la plantilla, todos o ninguno, con un solo Deshacer: unos 30 s en un plano real de
    46 racks.
- **La «cabecera tipo» de I-75 y `RACKCABECERATIPO` ya no existen.** Un dibujo que las usa se abre con una plantilla del mismo nombre.
  Cómo quedan guardadas en el DWG: [ADR-0061](adr/0061-plantillas-de-dibujo-copia-por-rack-y-enlace-por-id.md), propuesto.
- **Otros cambios de I-76:**
  - la celosía en K se dibuja y se cuenta igual en la lateral, el BOM y las previews (`BracingDiagonalGeometry.KBracing`);
  - se corrigió el cierre de AutoCAD al cerrar un segundo dibujo con la ventana abierta.
- **Descartadas por el Owner:** la plantilla de sistema completo y las plantillas de largueros. Las dos van a la biblioteca.
- **Seguimientos** en [ideas-futuras](ideas-futuras.md), «I-75 e I-76 — después del cierre», junto con los choques que los lotes de
  I-74 deben resolver al integrar después.

La [evidencia](automation/evidence/I-76-evidence.md), la guía [entrepiso-selectivo.md](guias/entrepiso-selectivo.md) y los tags
`integration/I-75` e `integration/I-76`.

**I-74 — Ampliación del sistema paramétrico (ID22), Lote 01: peralte del poste vinculable — INTEGRADA** el **2026-12-09**
(`architecture/ampliacion-sistema-parametrico`, Workflow V2, FOUNDATION EVOLUTION, por orden del Owner). En la ventana RackCad, el peralte
general del poste de un Selectivo formado (`selective.postPeralte`, longitud en pulgadas, para todo el rack) se escribe como literal, vínculo a una
variable de proyecto o fórmula. Bajo la caja se ven la fuente y el valor en vigor:
- Propaga por `RACKVARIABLES` y «Actualizar todo»; los peraltes propios de cada poste se conservan.
- Un cambio que dejaría sin caber un medio frente se rechaza entero. Un rack estructural no admite el vínculo: hay que desvincular antes de cambiar
  el tipo de cabecera.
- La escritura se rechaza si el dibujo cambió lo que gobierna el peralte desde que se abrió el rack. El editor clásico conserva el vínculo y
  rechaza cambiar el peralte vinculado (ADR-0052).
- I-74 sigue abierta como iniciativa conceptual de ID22 (CD-I74-09); el Lote 02 se abre desde `main`. Seguimientos del lote en
  [ideas-futuras](ideas-futuras.md), «I-74 — seguimientos que la Proposal V5 deja fuera».

[Contrato](initiatives/I-74-ampliacion-sistema-parametrico.md), [Proposal V5](initiatives/I-74-proposal-v5.md), [decisiones](automation/decisions/I-74.md),
[evidencia](automation/evidence/I-74-evidence.md), [guía](guias/variables-y-formulas.md) y tag `integration/I-74`.

**I-72 — Cabecera estructural atornillada — INTEGRADA** el **2026-12-08** (`feature/cabecera-estructural-atornillada`, Workflow V2,
FOUNDATION EVOLUTION, por orden del Coordinador transmitida por el Owner). Una cabecera nueva, de poste de canal CPS con placas M soldadas y celosía
de ángulo atornillada, que convive con la formada de poste omega. Se edita solo en la ventana RackCad; el editor clásico no la abre (ADR-0052):
- **Cabecera suelta** («Cabecera N»): canal de 3 o 4 in, plantillas propias, alto escrito, claro general, poste reforzado con altura parcial, BOM
  con largos de corte ([ADR-0053](adr/0053-cabecera-estructural-construccion-catalogo-y-frontera-de-persistencia.md), A-1…A-5).
- **En Selectivo, Dinámico y Push Back** ([ADR-0054](adr/0054-rack-con-cabeceras-estructurales-linea-de-esquema-y-entradas.md), A-6…A-17): «Tipo
  de cabecera» junto a «Poste» en «Rack → Lo esencial», un solo tipo por rack, línea de esquema `3.0`. Larguero de troquel redondo, separador
  estructural, poste reforzado y derivado, medio frente, travesaños en el troquel de arriba, poste tope, guía y desviador en el troquel del larguero, y
  placa base soldada con su origen en el suelo.
- Lo que el Owner dejó para después (la X de la bota en un CPS, las alturas del desviador en un canal, P-2…P-8 de la revisión independiente y
  observaciones de los smokes) está en [ideas-futuras](ideas-futuras.md), sección de I-72. A-18 registra tres ediciones de A-6 hechas después de
  versionarla.

[Contrato](initiatives/I-72-cabecera-estructural-atornillada.md), [Proposal V6](initiatives/I-72-proposal-v6.md), [decisiones](automation/decisions/I-72.md),
[evidencia](automation/evidence/I-72-evidence.md), [guía](guias/cabecera-estructural-atornillada.md) y tag `integration/I-72`.

**I-73 — Tope en la cara exterior del Selectivo de doble profundidad — INTEGRADA** el **2026-12-08** (`feature/tope-doble-profundidad`,
Workflow V2, por orden directa del Owner). En la ventana RackCad, el tope del Selectivo con cualquier número de fondos se elige con un solo modelo:
- **«Dónde va el tope»:** «Cara izquierda», «Entre fondo k y fondo k+1» o «Cara derecha», leídos como RackCad dibuja la lateral y la planta; con 1
  fondo, también «Las dos caras». Por omisión, el hueco del centro, como antes. Origen: un rack de 2 fondos pegado a una pared lleva el tope en la cara
  de la pared.
- **«Contra qué fondo»**, solo entre dos fondos: «Fondo k (el de la izquierda)», «Fondo k+1 (el de la derecha)» o «Los dos». La enmienda
  [A-2](initiatives/I-73-A-2.md) quitó «Uno compartido»: un tope guardado compartido se muestra como el de la izquierda y dibuja lo mismo.
- La lateral, la planta, el BOM, la frontal y las celdas apagadas siguen la elección, sin espejar el dibujo; los racks ya dibujados no cambian;
  «Número de fondos» conserva una cara elegida y deja lo demás como estaba. El editor clásico no cambia (ADR-0052).
- La enmienda [A-1](initiatives/I-73-A-1.md) corrigió el aborto de AutoCAD al elegir una cara con el ratón: el inspector de los topes del Selectivo
  funde sus campos por partes en vez de reemplazar la lista que se está eligiendo.

[Contrato](initiatives/I-73-tope-doble-profundidad.md), [Proposal V4](initiatives/I-73-proposal-v4.md), [decisiones](automation/decisions/I-73.md),
[evidencia](automation/evidence/I-73-evidence.md) y tag `integration/I-73`.

**I-71 — Cotas por vista de Dinámico en la ventana RackCad — INTEGRADA** el **2026-11-28** (`fix/dinamico-cotas-por-vista-ventana`, Workflow V2,
EXTENSION, por orden del Coordinador transmitida por el Owner). El editor Dinámico de la ventana ofrece lo que ya tenían Selectivo y Push Back:
- **Dónde:** pestaña Rack › «Poste y anotaciones» (sigue plegado al abrir): la lista «Cotas» (Ninguna, Mínimo, Estándar, Detallado) y «Mostrar cotas en:»
  con Frontal (salida y entrada), Lateral (el lateral y sus cortes) y Planta.
- **La política** es la de I-50 ([ADR-0035](adr/0035-visibilidad-de-cotas-por-tipo-de-vista.md)), sin cambios: un Dinámico nuevo abre con «Ninguna» y
  las tres casillas marcadas; un rack sin política conserva el `null` legacy mientras nadie cambie las casillas, y volver a la selección leída devuelve
  exactamente el valor leído (la semántica por cambio neto de Selectivo).
- **El viaje:** la selección llega al dibujo por el camino de siempre (borrador → diseño → Actualizar, Insertar vista o la inserción nueva) y se conserva al
  guardar y reabrir. Sin DTO, emisores, comandos ni puertas nuevos; el editor clásico no cambia.

[Contrato](initiatives/I-71-dinamico-cotas-por-vista-ventana.md), [Freeze delta](initiatives/I-71-freeze-delta.md),
[decisiones](automation/decisions/I-71.md), [evidencia](automation/evidence/I-71-evidence.md) y tag `integration/I-71`.

**I-70 — Separar las pruebas del editor clásico como Legacy (H83) — INTEGRADA** el **2026-11-28** (`claude/editor-clasico-legacy-tests-g9u4wj`,
Workflow V2, EXTENSION, por mandato directo del Owner). Cumple el punto 3 de
[ADR-0052](adr/0052-editor-clasico-legacy-ventana-rackcad-soportada.md):
- **Las pruebas:** las que solo verifican la pantalla del editor clásico llevan `[Trait("Category", "Legacy")]` y salen de la suite habitual. Ninguna se
  borra ni se omite.
- **Tres comandos:** Habitual, Legacy y Full, definidos una sola vez en `AGENTS.md` («Comandos canonicos»). Desde el 2026-12-20
  (ADR-0084) Full y la CI tampoco corren las Legacy, y Habitual y Full son el mismo comando.
- **El aviso:** las órdenes que abren una superficie clásica (RACKMENU, RACKNUEVO, RACKBIBLIOTECA, RACKBIBLIOTECAABRIR, RACKSELECTIVO, RACKPUSHBACK,
  RACKCANTILEVER y RACKEDITAR) escriben una línea en la línea de comandos: el editor es Legacy y la edición soportada está en la ventana RACKCAD. El aviso no es
  modal y no redirige.
- **Sin cambios:** RACKEDITAR sigue abriendo el clásico (eso es H89).

[Contrato](initiatives/I-70-editor-clasico-legacy-pruebas.md), [evidencia](automation/evidence/I-70-evidence.md) (inventario por clase, corridas y
medición) y tag `integration/I-70`.

**I-64 — Persistent RackCad Workspace (ID30; absorbe ID3) — INTEGRADA** el **2026-11-27** (`architecture/workspace-persistente-rackcad`,
desde la rama lateral `architecture/workspace-persistente-rackcad-selectivo`; Workflow V2, NEW ARCHITECTURE). RACKCAD, RK y RACKPANEL abren
la **ventana RackCad**, una paleta que no bloquea AutoCAD: a la izquierda, las secciones y la lista de los racks del dibujo, con buscador y
filtros; en el centro, el rack abierto. Selectivo, Dinámico, Push Back, Cantilever, las camas y las cabeceras se editan ahí sobre un
borrador, con «Actualizar», «Insertar vista…» y los borradores de «Nuevo»; «Actualizar todo» escribe los borradores con cambios, todo o nada,
con un solo «U». Variables, BOM y lista de racks, Almacén, Biblioteca de diseños, Configuración y Perfil estructural son páginas de la
ventana. El editor clásico se queda como **legacy** ([ADR-0052](adr/0052-editor-clasico-legacy-ventana-rackcad-soportada.md)): sin
funciones nuevas ni arreglos; RACKEDITAR y RACKMENU lo siguen abriendo. Largueros queda WIP para otra iniciativa, y F4B se cierra como
reemplazada por Push Back en la ventana. Se construyó ventana por ventana, por orden del Owner, sobre la [A-14](initiatives/I-64-A-14.md)
(§14: lo construido y sus diferencias con lo planeado). [Lo construido](automation/evidence/I-64-pilot/VENTANA-RACKCAD/construido.md),
[evidencia](automation/evidence/I-64-evidence.md), [seguimientos](ideas-futuras.md) y tag `integration/I-64` (SHAs de cierre y merge, CI
posterior, cobertura y limpieza).

**I-69 — Selectivo Component Catalog Expansion — INTEGRACIÓN PARCIAL** el **2026-11-24** (`feature/selectivo-catalogo-componentes`, Workflow V2), por orden del
Owner y sin cerrar la iniciativa. Entran a `main` cuatro largueros del catálogo Selectivo: escalón invertido calibre 14, escalón con ángulo, escalón invertido con
ángulo y tubo 1.9" (peralte único 1.9), todos con ménsula 3 remaches calibre 10 colocada igual que en el escalón calibre 14. Solo datos de catálogo y su golden, sin
código de producto. El Owner omitió Freeze, READY y conformidad ([D-10](automation/decisions/I-69.md)); la rama sigue viva para Guarda trasera, Entrepaño caída de
agua y renombres. [Evidencia](automation/evidence/I-69-evidence.md) §18.

**I-68 — BOM Excel Native Analysis (ID72) — INTEGRADA** el **2026-11-09** (`feature/bom-excel-analisis-nativo`, Workflow V2, FOUNDATION
EVOLUTION por M-04 y M-06). La exportación Excel de `RACKBOMTOTAL` se analiza sin trabajo manual: `Por rack` es la tabla nativa `RackCadBOM` con `Cantidad total`
(Cantidad × Copias, una sola vez, como valor numérico) y la hoja nueva `Resumen` es una tabla dinámica nativa enlazada a ella: filtros Rack y Nivel, filas Descripcion →
Longitud, suma de Cantidad total. Sin dependencias en el producto: `XlsxWriter` escribe la definición mínima y Excel la reconstruye al abrir ([ADR-0051](adr/0051-exportacion-excel-nativa-sobre-la-plataforma.md)).
Decisiones del Owner: `Nivel` es `Componente`/`Pieza`, no el nivel físico; solo RACKBOMTOTAL, la exportación individual queda fuera; el filtro abre en (Todas) con
advertencia visible de que esa suma no es necesariamente un total físico. No cambian los constructores BOM, `Total del dibujo` ni el CSV. [Evidencia](automation/evidence/I-68-evidence.md),
[decisiones](automation/decisions/I-68.md), [Freeze](initiatives/I-68-proposal-v6.md) y tag `integration/I-68` (SHAs de cierre y merge, CI posterior, cobertura y limpieza).

**I-67 — Elevaciones de niveles en Dinámico y Push Back (H58) — INTEGRADA** el **2026-11-09** (`fix/elevaciones-niveles`, Workflow V2, FOUNDATION
EVOLUTION por M-03 y M-05). Cada intervalo entre niveles sube al primer troquel real que cumple su separación requerida, medido desde la salida real del nivel
anterior: con requisito 45" y retícula de 2" resulta 46/46/46 en lugar de 44/46/44. La regla sigue en una sola autoridad, `DynamicLoadBeamGeometry.ResolveLevels`, y
Push Back la hereda; su larguero posterior se sigue derivando del bajo. Decisiones del Owner: los racks existentes adoptan la regla al re-resolverse, sin marcador
ni migración, y todos los niveles conservan la subida del nivel 1. Abrir y guardar no cambian el dibujo; `RACKEDITAR` + Actualizar lo corrige. Sin cambios de
esquema. [Evidencia](automation/evidence/I-67-evidence.md), [decisiones](automation/decisions/I-67.md), [Freeze](initiatives/I-67-proposal-v3.md) y tag
`integration/I-67` (SHAs de cierre y merge, CI posterior, cobertura y limpieza).

**I-65 — Structural Analysis Interop Foundation + RAM Elements Adapter — INTEGRADA** el **2026-11-03**
(`architecture/interop-analisis-estructural`, Workflow V2). Fundación **neutral de análisis estructural** en Application pura: el
`StructuralModel` derivado de un rack (nodos, miembros, secciones, materiales, apoyos, liberaciones y supuestos explícitos), con cargas
solo por el canal explícito `rackcad-structural-loads/v1` y huellas de fuente y de entrada; frontera de unidades de análisis (`ForceUnits`,
`MassUnits`) y frontera de proveedores. Primer proveedor: **RAM Elements**. `RACKRAMPAQUETE` publica un paquete de construcción
(manifiesto, script de plantilla fija y cargas) que el ingeniero ejecuta en la consola de Python de RAM: construye sobre un modelo vacío,
lee de vuelta y nunca analiza ni guarda. La tabla de secciones y materiales viaja junto al DLL y en el bundle del Autoloader. V1 cubre
una estación Cantilever de una cara y es **equivalencia de transferencia**, no validación estructural. Decisión en
[ADR-0050](adr/0050-interoperabilidad-analisis-estructural.md), **aceptado** por el Owner; entradas de [FOUNDATIONS](FOUNDATIONS.md)
«Structural Analysis Model», «Structural Analysis Units Boundary» y «Structural Analysis Provider Boundary». Guía:
[interoperabilidad con RAM Elements](guias/interoperabilidad-ram-elements.md). [Evidencia](automation/evidence/I-65-evidence.md),
[decisiones](automation/decisions/I-65.md), [ficha de Owner Validation](initiatives/I-65-owner-validation-sheet.md) y tag
`integration/I-65` (SHAs de cierre y merge, CI posterior y cobertura).

**I-63 — Computed Parameters & Project Summary Foundation (ID20) — INTEGRADA** el **2026-10-04**
(`architecture/parametros-calculados-resumen-proyecto`, Workflow V2). Fundación de **parámetros calculados de solo lectura** y
**resumen neutral de proyecto** en Application pura (`RackCad.Application.ComputedParameters`): métricas por rack `Rack.Frentes` y
`Rack.FrentesVacios` (fondo 0 del Selectivo resuelto) con una sola tabla de precedencia; población cotizable por RackId lógico, no por
vista, y agregados de proyecto que nunca son parciales; `ProjectSummary` en memoria con provenance; el namespace built-in `rack` del
motor de I-49 solo en `RackComputedExpressionContext`, sin segundo motor ni persistencia nueva; y la puerta de salida del Push Back
compuesta en un solo sitio (`RackOutputVerdict`). Sin UI, comandos ni cambios de dibujo: Owner Validation NOT APPLICABLE. Decisión en
[ADR-0049](adr/0049-parametros-calculados-namespace-rack-y-resumen-de-proyecto.md), **aceptado** por el Owner y sucesor parcial de
ADR-0043; entrada de [FOUNDATIONS](FOUNDATIONS.md) «Computed Parameters & Project Summary». Gates ejecutados con el protocolo de I-61.
[Evidencia](automation/evidence/I-63-evidence.md), [decisiones](automation/decisions/I-63.md) y tag `integration/I-63` (SHAs de cierre y
merge, CI posterior, cobertura y limpieza).

**I-61 — Agent Execution, Model Routing & Prompting Protocol — INTEGRADA** el **2026-10-01**
(`architecture/protocolo-ejecucion-agentes`, Workflow V2). Protocolo estable para que el Coordinator delegue gates en un Controller Codex de solo lectura y en Workers, con
paquetes, entregas y verificaciones estructuradas (`rackcad-*/v1`), relevo con cesión, exact-SHA, STOP y routing por perfil semántico con catálogo de modelos mutable: reglas en
[AUTOMATION_PLAN](AUTOMATION_PLAN.md) §16, procedimiento en `docs/automation/agent-execution/`, composición en PROMPT_TEMPLATES §G y decisión en
[ADR-0046](adr/0046-protocolo-de-ejecucion-delegada-de-agentes.md), **aceptado** por el Owner. Piloto real D-1a: `RACKEDITAR` de una cama con el nombre vaciado conserva el nombre
del sobre, como las otras cinco rutas de edición. Owner Validation **PASS** (OV-I61-01..05; OV-I61-05 aceptada). Integrada por orden del Owner. [Evidencia](automation/evidence/I-61-evidence.md),
[decisiones](automation/decisions/I-61.md) y tag `integration/I-61` (SHAs de cierre y merge, CI posterior, cobertura y limpieza).

**I-60 — Nombre logico automatico de los racks nuevos — INTEGRADA** el **2026-09-30** (`feature/nombre-automatico-racks`, Workflow V2).
Todo rack logico NUEVO recibe UN nombre automatico y editable en `RackEmbedDocument.Name`: «Selectivo N», «Dinámico N», «Push Back N», «Cantilever N»,
«Cabecera N» o «Cama N»; N = el mayor N de los nombres del dibujo que siguen exactamente el patron de su familia + 1 (sin rellenar huecos, sin distinguir
mayusculas; un nombre personalizado solo consume numero si sigue exactamente el patron). Un rack logico nuevo = UN RackId = UN nombre, compartido por todas sus
vistas iniciales (tambien en la cola de varias vistas del menu). Los racks heredados sin nombre siguen sin nombre («(sin nombre)» en RACKLISTA) y no se nombran al
abrir, guardar, RACKLISTA, RACKBOMTOTAL, RACKEDITAR, RACKPROYECTAR, insertar hermanas, layout ni duplicacion, salvo que el usuario edite el nombre.
Autoridad pura `RackLogicalNameAllocator` (Application) y escaneo de solo lectura `RackNewRackName` (Plugin); la asignacion ocurre solo en las rutas de creacion
de un rack nuevo (comandos directos y los casos de lote del menu RACKCAD, enmienda A-1 tras integrarse I-55). Owner Validation **APROBADA** sobre el Candidato
`ae628890` (N-01..N-23 PASS). Sin cambios de AUTH-15, Foundation ni esquema. [Evidencia](automation/evidence/I-60-evidence.md), [decisiones](automation/decisions/I-60.md)
y tag `integration/I-60` (SHAs de cierre y merge, CI posterior, cobertura y limpieza).

**I-55 — View Placement & Projection (ID17 + ID18 + ID19) — INTEGRADA** el **2026-09-30** (`feature/creacion-de-vistas`, Workflow V1). **ID17** primera vista
libre (un rack nuevo empieza por cualquier vista que su sistema soporte), **ID18** cola de vistas (varias vistas en una operacion, con redibujo atomico de
hermanas) e **ID19** `RACKPROYECTAR` / `RPY` (proyecta racks ya dibujados como vistas enlazadas del mismo rack: mismo `RackId`, sin cambio de BOM; plan puro con
todo bloqueo antes de los puntos, una transformacion comun y una transaccion del llamador sobre AUTH-15). Pares: misma clase, Planta ↔ Frontal, Planta ↔
Lateral y Frontal ↔ Lateral (sobre la altura, C16-07); orientacion **Proyectada** (por defecto; solo gira la referencia de bloque) o **Predeterminada** (C16-06);
los racks sin nombre se proyectan y siguen sin nombre. Owner Validation **APROBADA** sobre el Candidato `6dcd6595` (ronda 7, todos los grupos OV PASS) tras seis
rondas correctivas. Sin cambios de Foundation ni de esquema. [Evidencia](automation/evidence/I-55-evidence.md), [decisiones](automation/decisions/I-55.md) y tag
`integration/I-55` (SHAs de cierre y merge, CI posterior, cobertura y limpieza).

**I-52-AUTH15-C1 — AUTH-15 admite un `Name` logico en blanco — INTEGRADA** el **2026-09-29** (`feature/i52-auth15-c1-unnamed-envelope`, Workflow V2, T8-A).
Unidad correctiva de proposito unico de I-52, abierta por el Owner para que `RACKPROYECTAR` (I-55) pueda proyectar racks sin nombre conservandolos sin nombre. Cambio unico: `RackDefinitionCreator.Precheck` ya no rechaza un
`RackEmbedDocument` cuyo `Name` es nulo, vacio o solo espacios (antes `InvalidEnvelope`). Siguen siendo `InvalidEnvelope`: sobre nulo, `Id` en blanco, `Kind` en blanco y fallo de serializacion; `requestedBlockName` en blanco sigue
siendo `InvalidBlockName`. La propiedad no cambia: AUTH-15 sigue sin abrir transaccion, bloquear el documento, hacer Commit/Abort, colocar referencias ni elegir RackId, `Name` o BaseName. Sin cambios de Foundation ni de esquema.
Validacion en host (AutoCAD 2025, base de documento + `LockDocument` + `StartTransaction`): PASS (16/16 casos, 7/7 controles, 0 fugas); la primera corrida fue VALID/UNKNOWN por un defecto del arnes y se conserva como historica. Excepcion de identidad
host → Candidato ratificada. [Evidencia](automation/evidence/I-52-AUTH15-C1-evidence.md), [decisiones](automation/decisions/I-52-AUTH15-C1.md) y tag `integration/I-52-AUTH15-C1` (SHAs de cierre y merge). **I-55 G16 queda desbloqueada para reconciliar** sobre el nuevo `main`
(quitar `UnnamedRackNotProjectable` y el servicio `LogicalName`, conservar C16-04); esa reconciliacion es de I-55 y no forma parte de esta unidad.

**I-52-AUTH15 (integrada: merge `3375aadb`, tag `integration/I-52-AUTH15`)** — el parrafo siguiente se escribio antes del merge y se conserva como registro historico:

**I-52-AUTH15 — AUTH-15: creacion caller-owned de definicion y sobre — CANDIDATE CONFORMADO;
ADMISION EN HOST BAJO DOCUMENT-AUTHORITY; CIERRE DOCUMENTAL PRE-MERGE PREPARADO** el **2026-09-29**
(`feature/i52-auth15-definition-creator`, Workflow V2). Segunda unidad de integracion de I-52, de proposito
unico: `RackDefinitionCreator.CreateInTransaction` crea UNA definicion de bloque RackCad (familias HeaderRun y
Cantilever) y persiste el `RackEmbedDocument` ya compuesto **dentro de la transaccion del llamador**, sin
commit, abort, lock, colocacion de referencias ni politica de nombres propia; sin llamador de produccion todavia
y fuera de la Shared View Foundation. `FINAL_CANDIDATE_SHA` = `0b6abdd5d0e323944225b30832f77f68b7c3c497`
(solo retira el arnes temporal; `src/` y `tests/` byte-identicos a la implementacion validada `a80a3801`).
READY-06: Architect PASS + Coordinator PASS. CI exacta 4/4, Core Full 11342/11342 y UI Full 1581 (+17 omitidas
historicas) PASS sobre el Candidato.

Validacion en host (AutoCAD 2025): el resultado **crudo** de RUN-3 es **FAIL** y se conserva; lo causan solo los
controles de base lateral (SIDE-DB, caracterizacion). El resultado canonico de admision es **PASS UNDER
DOCUMENT-AUTHORITY, derivado por decision del Arquitecto y ratificado por el Owner** (HV-00..HV-14 15/15 PASS, controles de
documento PASS, cero fugas de documento). Option B afirmada; la garantia de rollback del llamador es autoritativa **solo**
para documento + `LockDocument` + `StartTransaction()` + Abort o Dispose sin Commit; en una base lateral no se debe confiar en
Abort (se descarta la base). **Excepcion de identidad ratificada por el Owner:** la validacion en host corrio binarios de los
arboles de producto validados con el SHA de arnes `fcca6e6c`, no un binario del Candidato; debe nombrarse en el tag.
[Evidencia canonica](automation/evidence/I-52-AUTH15-evidence.md) y [evidencia cruda de RUN-3](automation/evidence/I-52-AUTH15-run3/README.md).

**Esta unidad NO esta integrada.** Faltan la evidencia propia del cierre, el merge `--no-ff`, el CI post-merge con
cobertura, la comprobacion diferida de cobertura del Candidato, la limpieza y el tag anotado `integration/I-52-AUTH15`.
I-55 G15 sigue bloqueada hasta que ese tag valido apunte al merge verificado.

**I-59 — Shared View Foundation Placement & Block Requirement Facts — CANDIDATE VALIDADO;
OWNER APPROVED; CIERRE DOCUMENTAL PREPARADO PARA INTEGRACION** el **2026-09-24**. AUTH-08 publica
hechos neutrales de placement/source-transform capturados en Plugin y clasificados en Application;
AUTH-12 conserva requisitos por pieza y `RackViewAddress` tipada y separa presencia del dibujo activo de
disponibilidad/presencia en la biblioteca externa. V1 coexiste, persistence/schema son NONE, AUTH-15 y
policy de consumidor permanecen fuera. F1..F4, READY-01..09 y conformidad Coordinator + Architect estan
completos; la evidencia automatizada, cobertura exacta y OV-I59-01..04 quedaron PASS sobre el mismo
Candidate. La [evidencia canonica](automation/evidence/I-59-evidence.md) conserva identidades y resultados.

Este cierre publica la entrada conformada en FOUNDATIONS. Todavia faltan su evidencia propia, merge
serializado, CI post-merge con cobertura, verificacion diferida de cobertura del Candidate, cleanup y el
receipt anotado `integration/I-59`. I-55 G14 permanece bloqueado hasta que ese tag valido apunte al merge
verificado y alcanzable desde `origin/main`.

**I-56 — Initiative Workflow V2 — EFFECTIVE; INTEGRADA Y CERRADA** el **2026-09-17**
(`docs/initiative-workflow-v2`, gobernada por **Workflow V1**). Workflow V2 está efectivo desde el merge
normativo `8a021fb67c16dfccd6afc18448ea7e6a71a32364`. Una ronda correctiva añadió
`docs/automation/evidence/I-56-evidence.md`, que el cierre original había omitido: Candidato
`06aa6f4d4f6928a606d28b416b1645580733d3bd` **PASS**, merge `ac64b0f5b9b71fca1aae1c075c2caf63b2993097`. El
registro final es el tag `integration/I-56`.

**Entregado.** Evidence Audit; Proposal V4 exacta con consenso Coordinator + Architect; aprobación del
Owner y sus 17 selecciones; ADR-0045 aceptado; dry-run histórico PASS; `INITIATIVE_LIFECYCLE.md`,
`PROMPT_TEMPLATES.md` y `FOUNDATIONS.md`; materialización de normas compartidas y `AGENTS.md`;
correcciones G12.1 y conformidad global G12R PASS; ruleset de protección de tags de integración;
marcador normativo único; y registro durable del START de la pausa de activación.

| Evidencia de I-56 | Resultado |
|---|---|
| Candidato original | `039f0446b4546f489a1b6f7206a06d1af4389fea` |
| Core Full local | **7240 PASS / 0 FAIL / 0 SKIP** |
| UI Full local | **1568 PASS / 0 FAIL / 17 SKIP / 1585 total** |
| Builds Debug | UI **PASS**, 0 errores y 0 advertencias; Plugin **PASS**, 0 errores y solo los dos `MSB3277` documentados |
| CI de `push` del Candidato | corrida **35254836487**, SHA exacto, **4/4 `success`** |
| Owner Validation | **NOT APPLICABLE**: solo documentación y proceso; ningún cambio de producto, dibujo o DLL de AutoCAD |
| Cobertura del Candidato | diferida obligatoriamente a [WORKFLOW.md](WORKFLOW.md) §4.5 paso 7; no se inventa una compuerta pre-merge |
| Marcador normativo | commit `afd1077cba90ace890ac253bbe34a234b6691540`; trailer exacto `Workflow-V2-Normative: I-56`; una ocurrencia en I-56 y cero en `main` |
| Pausa de activación | **TERMINADA**: de `2026-09-17T17:47:01Z` a `2026-09-17T22:30:00Z` |
| Protección de tags | ruleset **23505961**, `refs/tags/integration/*`, `update + deletion`, **active** |
| Merge normativo / `WORKFLOW_V2_EFFECTIVE_SHA` | `8a021fb67c16dfccd6afc18448ea7e6a71a32364`, **UNCHANGED** |
| Verificación original post-merge | V1 §4.5.6 corrida **35270828410 PASS**; V1 §4.5.7 despacho **35271447976 PASS** |
| Candidato correctivo | `06aa6f4d4f6928a606d28b416b1645580733d3bd`; evidencia local completa, CI **35276150157** 4/4 y conformidad Architect + Coordinator **PASS** |
| Evidencia canónica | materializada en `docs/automation/evidence/I-56-evidence.md` |

**Sin pendientes.** El merge correctivo, su CI, la limpieza, el tag `integration/I-56` y el fin de la pausa
quedaron registrados en ese tag. El merge correctivo no redefine el `WORKFLOW_V2_EFFECTIVE_SHA`.

**I-57 — Shared View Foundation — F7 COMPLETE; F8 OPEN; CIERRE DOCUMENTAL PREPARADO PARA
INTEGRACION** el **2026-09-21**. Candidate final
`419bf7d82569bc0740db3db39bf6b3ee8fd788d5`, con AUTH-01..13 `CONFORMING`, AUTH-15 fuera, evidencia
automatizada completa y Owner Validation real PASS en AutoCAD 2025. Proposal V5, R3 `EFFECTIVE`, ADR-0034 y
ADR-0044 `ACCEPTED` permanecen intactos. La Foundation entrega autoridades neutrales unicas para address/codec,
availability, frame/span, clasificacion y seleccion fisica, transform facts, Resolve, preparation tipada,
BaseName, block requirements/query y comparator authored; builders, handlers, geometria y policy de producto
permanecen en sus consumidores.

Este cierre todavia no afirma merge, T3, coverage, tag ni cleanup. I-52 e I-55 solo pueden consumir despues de
que exista el tag anotado `integration/I-57`, apuntando al `MERGE_SHA` verificado y alcanzable desde
`origin/main`. R3 conserva byte-for-byte su campo `Integration SHA = —` y su blob
`cd42db03becff42f98b047e61c46689c17a69670`.

**I-58 — Shared View Foundation Authored Comparators — CANDIDATE VALIDADO; CIERRE DOCUMENTAL
PREPARADO PARA INTEGRACION** el **2026-09-23**. AUTH-13 acredita hermanas authored para Dynamic,
PushBack, Cantilever y Cabecera, conserva Selective y mantiene Cama/factories genericas fail-closed.
F1/F2/F3, READY-01..09 y la conformidad Coordinator + Architect estan completos; Owner Validation no
aplica al diff Application puro sin consumidor visible. El cierre publica la entrada factual de Foundation
y registra la [evidencia durable](automation/evidence/I-58-evidence.md).

Todavia faltan revision del Coordinator sobre el SHA de cierre, integracion serializada, CI post-merge,
limpieza y tag `integration/I-58`. I-55 G12 permanece bloqueado hasta que ese tag valido apunte al merge
verificado y alcanzable desde `origin/main`.

**I-49 — Motor de expresiones paramétricas (ID22B) — CANDIDATO FINAL APROBADO; CIERRE DOCUMENTAL
PREPARADO PARA INTEGRACIÓN** el **2026-09-19**. I-49 conserva **Workflow V1** y Claim-Id
`06aec3d0-0d07-48d4-8b78-d56daeebe903`; Workflow V2 ya está efectivo, pero no reclasifica este reclamo
formal preactivación. Este cierre todavía no afirma el merge ni su evidencia posterior: G12-B2 debe publicar
este SHA documental, obtener su CI propio, volver a comprobar que `origin/main` sigue en
`ac64b0f5b9b71fca1aae1c075c2caf63b2993097`, integrar manualmente con `--no-ff` y completar CI y cobertura
post-merge antes de limpiar la rama.

**Alcance entregado.** Las variables del dibujo admiten definiciones literales o expresiones tipadas sobre
otras variables, con identidad estable por `VariableId`, enlace por nombre y cualificador exacto cuando hay
homónimos, grafo determinista, ciclos y causas raíz estructuradas. El registro se evalúa como una unidad;
persistencia, mutaciones, propagación, concurrencia y reparación fallan cerradas y conservan la última
autoridad confirmada. `RACKVARIABLES` permite crear, renombrar, cambiar la definición y reparar vínculos;
`RACKEDITAR` admite tanto la referencia directa `=Variable` como fórmulas, muestra el valor efectivo y
conserva el literal congelado. Geometría, BOM, duplicación y guardar/reabrir consumen la misma autoridad.
La guía de uso está en [variables-y-formulas.md](guias/variables-y-formulas.md).

| Evidencia final de I-49 | Resultado |
|---|---|
| `FINAL_CANDIDATE_SHA` | `589e3db5536ae9cc9af9c051e694b4c1803f0196` |
| Core Full local | **8137/8137 PASS** |
| UI Full local | **1581 PASS / 17 SKIP históricos / 0 FAIL / 1598 total** |
| Builds Debug | UI **PASS**, 0 errores y 0 advertencias; Plugin **PASS**, 0 errores y solo los dos `MSB3277` conocidos |
| Integración y focales | Plugin **140/140**; G12-A1 **8/8**; G11 **2/2**; G10 **39/39**; G9 **83/83**; G8 **62/62**; G7 **20/20**; G6 **649/649** |
| CI de `push` del Candidato | corrida **35382477978**, `head_sha` exacto, **4/4 `success`** |
| Cobertura del Candidato | corrida **35383529269**; solicitado, checkout, `SourceRevisionId` y `measured_sha` = Candidato; artefacto `rackcad-coverage-cobertura` **10562158544** |
| Owner Validation | AutoCAD **2025**, **OV-01..OV-18 = 18/18 PASS**, `OWNER_OVERALL = APPROVED` |
| DLL validado | SHA-256 `CBD3C6230F4B246E278B41F88EFA4D7169A07AD9A6DCF0CACD2C5A2B4C9D43F6`; `SourceRevisionId` = Candidato |
| Autoridad técnica | Corrective Freeze blob `440ae61abe93458261944d9d3df3dfa5fe04d94a`; Proposal V6 `ef4db3aa400483ff25a8f39b2beb93708fa43d1a`; A1 `d62019088b9e7a140d5066799afe6ace6db303ba`; A2 `49a925336dd3775929a35b0f40b73cb7f8c487f7`; A3-R2 `4da6ef3caa21dcf31140983c6db7e23f02aa3e18`; ADR-0043 corregido `dd88bf06fe5b59a5b7683cb513a4a42460d71438` |

**Historia del correctivo G12-A1.** `10b2fa704ce9190972cc1dba315f0efe1cc829c7` fue rechazado porque OV-01
no evaluaba una variable nueva contra las variables ya existentes; `de314315bdaac8c1ea1c95ef64e625b77b5bd1f5`
fue el candidato corregido y aprobado antes del rebase. El rebase final creó otra identidad de ensamblado, por
lo que aquella validación quedó histórica y el Owner repitió los 18 escenarios sobre `589e3db...`. No queda
ningún blocker funcional ni documental conocido de I-49; solo restan las compuertas de integración de este G12-B2.

El producto mantiene cuatro familias operativas en `main`: cabecera, selectivo, dinámico modular y cama
de rodamiento. Comparten identidad por GUID embebida en DWG, edición round-trip y vistas ligadas. El
dinámico modular de I-02 y la instalación segura de I-04 están integrados.

**I-53D — ID6 REUSE + ID7 BATCH DISTRIBUTION — Entrega 3 (Dinámico UI) — INTEGRADA** el **2026-09-13**
(`feature/cabeceras-multidestino-dinamico`, candidato funcional `a57bd506172bc70e6f415146dae245662baabd28`). Es la
**tercera y última** de las tres integraciones de I-53 (OD-6 B′): **ID6/ID7 ya son visibles para el usuario en el
Dinámico** y, con esta integración, **la línea conceptual I-53 queda completa** —E1 (fundación), E2 = I-53S (Selectivo
UI) y E3 = I-53D (Dinámico UI)—; Push Back ya lo entregaba con I-40. Queda **cerrada** cuando pasen las compuertas
posteriores al merge ([WORKFLOW.md](WORKFLOW.md) §4.5 pasos 6 y 7) y se retiren rama y worktree. Los bloques de I-53S E2 y
de I-53 E1 de abajo describen el estado **al integrar cada entrega**.

**El resultado verificable.**

| | |
|---|---|
| Origen | «Tomar como origen» recuerda **solo la dirección** `ModuleId` de la cabecera seleccionada. PREPARE captura el valor **actual** al aplicar; un origen que ya no es cabecera, o de una generación anterior, se rechaza. No se persiste: abrir otro diseño olvida origen, destinos e informe |
| Destinos | «Cabeceras destino» sobre `ModuleTargets`: **Actual** (la cabecera seleccionada), **varias** elegidas por casilla o **Todas**. Lo no aplicable —el propio origen, una cabecera que no se dibuja en un frente en blanco— se **omite y se informa** |
| Aplicación por lotes | un único gesto para «Aplicar origen a destinos» y «Editar cabecera»: PREPARE → aplicación todo o nada de Application, con **un** recompute por operación y **cero** en rechazos. Cada destino recibe una **copia independiente**; la distribución no toca la longitud, la marca de longitud manual ni el tipo del módulo. Sin confirmación: el plan del Dinámico no produce avisos |
| Informe | el Outcome —aplicados, omitidos con su motivo, rechazo por código en palabras— y el informe de la última reconstrucción van a la banda de estado; sin diálogos nuevos |
| Presets | retirados los «Personalizada N» (**OD-8**): el único mecanismo de reutilización es ID6 + ID7. «Configuración de cabecera» muestra la **procedencia** (Calculada / Personalizada, esta no seleccionable) y «Calculada» sigue restableciendo el módulo |
| L-1 | «Editar cabecera» abre el configurador sobre una **copia** (`RackFrameProjectStore.DeepCopy`), en **editor avanzado** si la cabecera ya es personalizada, y la ventana lee `window.Configuration` al cerrar (costura `HeaderConfiguratorPresenter`); `RackFrameConfiguratorWindow` intacta |
| Reconstrucción | toda reconstrucción pasa por `DynamicRackRebuild`: reconcilia por `ModuleId + Kind`, adapta las cabeceras personalizadas, conserva las longitudes manuales, **informa** lo conservado, adaptado, eliminado o incompatible (OD-2.b) y avanza la generación, que invalida el origen y los destinos explícitos. «Restaurar layout» reconstruye sin intenciones. El par ordinal `SnapshotHeaderFondos` / `RestoreHeaderFondos` ya no existe |
| Dibujo, persistencia y BOM | lo aplicado sobrevive a Actualizar, `RACKEDITAR` y guardar y reabrir; el dibujo y el BOM del editor y de `RACKBOMTOTAL` leen la misma autoridad |
| Alcance del cambio | solo `RackDynamicSystemWindow.xaml(.cs)`, `DynamicEditorDesignAssembler.cs` (retirada del par) y pruebas; sin cambios en el núcleo compartido, `RackModuleReconciliation`, Domain, Plugin, DTO, persistencia, Selectivo ni Push Back |

**Lo que NO está entregado, y no debe leerse como hecho.** Biblioteca de configuraciones, plantillas, portapapeles y origen
durable siguen sin existir; los overrides por línea y **L-2** siguen fuera de toda la línea. **N-02** («Calculada» también
borra la longitud manual) sigue abierto, y **N-05** y **N-06** quedan registrados sin corregir en
[ideas-futuras.md](ideas-futuras.md).

**Evidencia del candidato funcional `a57bd50`:**

| | |
|---|---|
| Core Full | **7240 / 7240** (0 omitidas; E3 no añade pruebas netas de núcleo) |
| UI Full | **1568 PASS / 17 omitidas / 1585** (las mismas 17; incluye las **44** pruebas nuevas de I-53D) |
| Focales | D-26 **5/5**; D-27 **9/9**; D-28 **1/1**; D-29 **1/1**; D-30 **1/1**; D-31 **2/2**; D-32 **7/7**; D-33 **6/6**; D-34 **4/4**; D-35 **1/1**; D-36 **1/1**; D-37 **2/2**; D-38 **4/4**; D-39 **11/11**; Fact1 **1/1**, Fact3 **2/2**, Fact5 **3/3** y Fact7 **1/1**; G6 **61/61**; G3 **50/50** |
| Impacto | Dinámico Core **295/295** y UI **82/82**; `DynamicRackRebuild` Core **43/43** y UI **10/10**; `DynamicHeaderBatch` Core **61/61** y UI **19/19**; ensamblador **8/8**; persistencia **22/22**; BOM **26/26**; I-24 Dinámico **9/9**; Push Back Core **1967/1967** y UI **456/456**; I-35 **15/15**; Selectivo UI **272/272** |
| Builds | UI Debug **0 errores y 0 advertencias**; Plugin Debug **0 errores** (solo los dos `MSB3277` conocidos) |
| Invariantes | E3-INV-1..10 **PASS**: productivo solo en la ventana y el ensamblador; cero cambios en Shared, Domain, Plugin, persistencia, Selectivo, Push Back, `assets`, `.github` y docs; toda reconstrucción por `DynamicRackRebuild`; sin presets; L-1; sin escrituras directas de la ventana al distribuir; un recompute por aplicación confirmada; un `MessageBox.Show` y cinco `ShowDialog`, igual que antes |
| CI de `push` | corrida **34800174492**, `head_sha` = `a57bd50...`, **4/4 `success`** |
| Owner Validation | **E3-V PASS** sobre el DLL Debug construido desde ese candidato |

**I-54 — ID24 Custom Properties Foundation — INTEGRADA** el **2026-09-13** (`architecture/propiedades-personalizadas`,
Candidato `02987bd18ef0904a0332556928503a9afaeddcd1`). Funda las **propiedades personalizadas**: metadatos de nombre y
valor que define el usuario, persistidos en el DWG con identidad estable. Queda **cerrada** cuando pasen las compuertas
posteriores al merge ([WORKFLOW.md](WORKFLOW.md) §4.5 pasos 6 y 7) y se retiren rama y worktree.

**El resultado verificable.**

| | |
|---|---|
| Comando | `RACKPROPIEDADES`, alias `RPR`: «Selecciona un rack o [Proyecto]». Un solo comando para los dos alcances; el botón de menú queda fuera de V1 |
| Alcances y persistencia | **Proyecto**: entrada `RACKCAD_CUSTOM_PROPERTIES` del NOD, un Xrecord directo e independiente de `RACKCAD_PROJECT`. **Rack**: miembro `CustomProperties` del sobre (`RackEmbedDocument`) de cada vista, la misma colección en todas las vistas del `RackId`. Documento `{SchemaVersion, Entries[{Id, Name, Value}]}` en `1.0`, solo texto, con identidad `CustomPropertyId` (GUID) que sobrevive al renombrado, miembros desconocidos preservados y profundidad acotada a 16 |
| Autoridad | Application decide sobre una proyección plana del dibujo: pertenencia por `RackId`, kind conocido por un predicado inyectado y el orden único `XrefRejected` → `NoIdentity` → `IndeterminateMembership` → `MixedKind` → `UnknownKind` → `CustomPropertiesReadOnly` → `Divergent` → `Single`. Solo son editables un rack `Single` y un Proyecto `Absent` o `Readable`; lo ilegible, ambiguo, de major futuro o demasiado profundo **nunca** se trata como vacío ni se sobrescribe |
| Unificación segura | solo desde `Divergent`, con origen elegido explícitamente —un origen `Absent` es el vacío— y confirmación; se bloquea ante miembros desconocidos o un minor mayor en un destino, revalida lo mostrado sobre la lectura fresca y solo escribe los miembros distintos del origen |
| Ejecutores físicos | `CustomPropertiesData` (NOD, trozos de 255) y `CustomPropertiesExecutor` (Proyecto y Rack): relectura fresca, decisión de Application, **una** transacción y **un** `Commit`, y el plan entero serializado antes de la primera escritura; sin regenerar, redefinir, importar ni purgar |
| UI | `RackCustomPropertiesWindow`, arquetipo C: CRUD por id, solo lectura con su motivo desde la apertura, resúmenes por vista en `Divergent`, panel de unificar solo con las opciones de Application y aviso de nombres repetidos; sin descarte ni `MessageBox`, y sin controles en los editores de sistema |
| Copias y dibujos | `RACKDUPLICAR` y `RACKLAYOUT` llevan las propiedades del rack a copias independientes; `COPY` comparte la definición; copiar un rack a otro DWG lleva las del rack y no las del Proyecto |
| Fronteras | **no** viajan a la biblioteca (guardar no las lleva; abrir o insertar crea el rack sin ellas); **no** son variables de proyecto ni tienen semántica de fórmula o expresión; `RACKLISTA`, el BOM y las exportaciones no cambian |

**Lo que NO está entregado, y no debe leerse como hecho.** Dibujar propiedades en el DWG, expresiones o fórmulas,
plantillas, tipos distintos del texto, reordenar, importar o exportar, columnas en `RACKLISTA`, el botón de menú y
controles en los editores de sistema: de todo eso solo quedan declarados los puntos de extensión. La guía de uso y la
tabla de comandos de [despliegue](guias/despliegue.md) no se actualizaron (F-15 en
[ideas-futuras.md](ideas-futuras.md)).

**Evidencia del Candidato `02987bd`:**

| | |
|---|---|
| Core Full | **7240 / 7240** (0 omitidas) |
| UI Full | **1524 PASS / 17 omitidas / 1541** (las mismas 17 de la base) |
| Builds | UI Debug **0 errores y 0 advertencias**; Plugin Debug **0 errores** (solo los dos `MSB3277` conocidos) |
| CI de `push` | corrida **34794374450**, `head_sha` = `02987bd...`, **4/4 `success`** |
| Owner Validation | **PASS**: OV-01..OV-14, con «Apruebo validación» |

**I-53S — ID6 REUSE + ID7 BATCH DISTRIBUTION — Entrega 2 (Selectivo UI) — INTEGRADA** el **2026-09-13**
(`feature/cabeceras-multidestino-selectivo`, candidato funcional `e528ef20007256f903dc87604209e8ae891698d0`). Es la
**segunda** de las tres integraciones de I-53 (OD-6 B′): **ID6/ID7 ya son visibles para el usuario en el Selectivo**. El
Dinámico sigue sin esa capacidad —es **I-53D**, **no reclamada**— y la iniciativa conceptual **no** termina aquí. Queda
**cerrada** cuando pasen las compuertas posteriores al merge ([WORKFLOW.md](WORKFLOW.md) §4.5 pasos 6 y 7) y se retiren
rama y worktree. El bloque de I-53 E1 de abajo describe el estado **al integrar E1**.

**El resultado verificable.**

| | |
|---|---|
| Origen | «Tomar como origen» recuerda **solo la dirección** `(FondoIndex, PostIndex)` del fondo visible y el poste seleccionado. PREPARE captura el valor **actual** al aplicar: editar el origen después de tomarlo aplica el valor nuevo, y un origen que ya no existe se rechaza. No se persiste ni se recuerda entre aperturas |
| Destinos | «Postes destino» (Actual / Explícito / Todos, `SelectivePostTargets`) × «Fondos destino» (`TargetFondos` de I-43, tal cual). Lo que el rack no tiene se **omite y se informa**: nunca se crea ni se recorta sobre el vecino |
| Aplicación por lotes | un único gesto para «Aplicar origen a destinos» y «Personalizar»: frontera C4 → `SaveWorkingToSelected` → resolución vigente con generación propia (RR-01) → PREPARE → confirmación solo ante un aviso **severo** de altura → resolución para MUTATE leída **antes** del ámbito diferido → `DeferRecompute { MUTATE; Recompute }`. **Un** recompute por operación confirmada y **cero** en rechazos y cancelaciones, incluido el lote obsoleto en MUTATE |
| Outcome | lo produce Application (constructores internos) y la ventana lo informa en la barra de estado: destinos aplicados, omitidos con su motivo, rechazo por código en palabras o cancelación. Sin diálogos nuevos fuera de la costura de altura |
| N-01 | «Personalizar» abre una cabecera ya personalizada en **editor avanzado** y una estándar en **modo rápido** (`ViewModel.IsAdvancedEditor`, costura `HeaderConfiguratorPresenter`); `RackFrameConfiguratorWindow` intacta |
| L-7 | la ventana ya no escribe el peralte del poste antes de saber si algo se aplicó ni guarda su copia de la regla: lo escribe Application en MUTATE, y solo si hubo destino aplicado |
| Alcance del cambio | solo `RackSelectiveWindow.xaml(.cs)` y pruebas de UI; sin cambios en Application, núcleo compartido, Domain, Plugin, DTO, persistencia, Dinámico ni Push Back. `ApplyCabeceraToTargets` queda solo para «Restablecer poste» |

**Lo que NO está entregado, y no debe leerse como hecho.** La UI del **Dinámico** —G7, L-1, retirada de los presets
«Personalizada N» e informe de reconciliación en pantalla— es de **I-53D**. No existen biblioteca de configuraciones,
plantillas, portapapeles ni origen durable: origen y destinos viven solo mientras el editor está abierto.

**Evidencia del candidato funcional `e528ef2`:**

| | |
|---|---|
| Core Full | **6451 / 6451** (0 omitidas) |
| UI Full | **1394 PASS / 17 omitidas / 1411** (las mismas 17; incluye las **33** pruebas nuevas de I-53S) |
| Focales | S-27 **2/2**; S-28 **5/5**; S-29 **1/1**; S-30 **5/5**; S-31 **3/3**; S-32 **5/5**; S-23 WPF **1/1**; L-7 **2/2**; I-53S **33/33**; G3 **50/50**; G4 **52/52**; I-43 Core **242/242** y ventana **132/132**; I-50 Selectivo Core **641/641** y UI **11/11**; I-24 Selectivo **9/9**; I-52 C2-4 **1/1** |
| Builds | UI Debug **0 errores y 0 advertencias**; Plugin Debug **0 errores** (solo los dos `MSB3277` conocidos) |
| Invariantes | E2-INV-1..7 **PASS**: productivo solo en la ventana; cero cambios en Application, Shared, Domain, Plugin, persistencia, Dinámico, Push Back, `assets` y `.github`; pruebas solo en `RackCad.UI.Tests`; configurador intacto; `ApplyCabeceraToTargets` fuera del lote; sin escritura anticipada de `PostPeraltes`; sin `MessageBox` ni `ShowDialog` directos nuevos |
| CI de `push` | corrida **34779766360**, `head_sha` = `e528ef2...`, **4/4 `success`** |
| Owner Validation | **E2-V PASS** en AutoCAD 2025, en todos los escenarios, sobre el DLL Debug construido desde ese candidato |

**I-53 — ID6 REUSE + ID7 BATCH DISTRIBUTION — Entrega 1 (fundación) — INTEGRADA y CERRADA** el **2026-09-13**
(`feature/cabeceras-configurables-multidestino`, candidato funcional `f271fd578b3e583f1261d9f30e97d90a838bb7fe`). I-53
es **una** iniciativa conceptual entregada en **tres integraciones** (OD-6 B′): esta es la **fundación sin cambio
visible**; la capacidad de usuario llega con **I-53S** (Selectivo) y después con **I-53D** (Dinámico), ninguna reclamada
todavía. **ID6/ID7 aún NO son visibles para el usuario**, y la iniciativa conceptual **no** termina aquí.

**El resultado verificable.**

| | |
|---|---|
| Contrato | ID6 + ID7 congelado en la [Proposal V2](initiatives/I-53-proposal-v2.md): la configuración de una cabecera **existente** se copia a un **conjunto de destinos**, cada uno con **copia independiente** y aplicación **todo o nada**, con destinos propios de cada sistema y sin dirección universal. [ADR-0037](adr/0037-reutilizacion-de-cabecera-por-copia-y-distribucion-por-lotes.md) **aceptado** |
| Núcleo compartido (G3) | `Application/Systems/Shared`: `HeaderConfigurationSnapshot` (captura del valor ACTUAL; copias por el clon canónico de I-17), `HeaderBatchPlan<T>` (`Rejected` / `Prepared`), `HeaderBatchOutcome<T>` (`Rejected` / `Cancelled` / `Committed`), firma opaca, tres motivos Omitted y siete códigos Rejected cerrados; sin ejecutor genérico ni política de cobertura. **Demostrado** por dos consumidores sin cambiar desde G3 |
| Selectivo (G4) | destinos `TargetFondos` (I-43, tal cual) × `PostTargets`; PREPARE **puro** que normaliza solo la copia (fondo por `ImposeFondoDepth`, peralte por `PostPeralteAt`, altura revisada por destino); MUTATE **aditivo** en `SelectiveEditorState`, con la firma verificada antes de escribir, incluida la generación del sistema resuelto (RR-01) |
| Dinámico (G6) | destino = `ModuleId`; `ModuleTargets` Actual / Explícito / Todas; firma `ModuleId:Kind` + **generación de reconstrucción**; PREPARE puro, MUTATE atómico y **un** recompute (`ApplyPostPeralte` + `Refresh`); `IsManualOverride` = solo longitud manual (ADR-0037); reconstrucción con `RackModuleReconciliation` que informa Preserved / Adapted / Removed / Incompatible / Restored |
| Sin cambio visible | cero UI, XAML, Plugin, DTO, persistencia y Push Back, y **ningún llamador de producción** de los tipos nuevos: las ventanas siguen con `ApplyCabeceraToTargets`, `SelectiveCabeceraHeightReview.Of`, el par `SnapshotHeaderFondos` / `RestoreHeaderFondos`, los presets «Personalizada N» y L-1 |

**Lo que NO está entregado todavía, y no debe leerse como hecho.** Ninguna ventana tiene «Tomar como origen», destinos ni
aplicación por lotes. N-01 y el cableado de RR-01 son de **I-53S**; L-1, la retirada de presets y el informe de
reconciliación en pantalla, de **I-53D**.

**Evidencia del candidato funcional `f271fd5`:**

| | |
|---|---|
| Core Full | **6451 / 6451** (0 omitidas) |
| UI Full | **1361 PASS / 17 omitidas / 1378** (las mismas 17 que `main`) |
| Focales | G3 **50/50**; G4 **52/52**; G6 **61/61**; I-43 **242/242**; I-35 Fact1..Fact7 **15/15**; I-35/I-40 compartido **160/160**; Push Back **1967/1967**; firmas de dibujo I-24 **18/18** |
| Builds | UI Debug **0 errores y 0 advertencias**; Plugin Debug **0 errores** (solo los dos `MSB3277` conocidos) |
| Invariantes | E1-INV-1..5 **PASS**: sin UI ni Plugin, sin llamadores de producción, pruebas existentes intactas, cambios solo aditivos y Push Back sin diff |
| CI de `push` | corrida **34750678118**, `head_sha` = `f271fd5...`, **4/4 `success`** |
| Owner Validation | **E1-V PASS** en AutoCAD 2025 —smoke de Selectivo y Dinámico, Actualizar/Insertar vista y `RACKBOMTOTAL`— sobre el DLL Debug construido desde ese candidato |

**I-50 — Cotas independientes por vista (ID1) — INTEGRADA** el **2026-09-12** con merge `--no-ff`
(`feature/cotas-independientes-por-vista`, Candidate `6cd2970c36a906cb9e784797008bed5e8111e433`). Queda
**CLOSED** solo cuando pasen las compuertas posteriores al merge y se retiren rama y worktree
([WORKFLOW](WORKFLOW.md) §4.5 pasos 6 y 7, y §3); este cierre documental no lo anticipa. Selectivo, Dinámico y
Push Back deciden **por separado** si dibujan cotas en cada tipo de vista, con el motor de cotas de siempre.

**El resultado verificable.**

| | |
|---|---|
| Producto | cotas automáticas seleccionables en **Frontal**, **Lateral** y **Planta** para **Selectivo, Dinámico y Push Back**. Cantilever, Cama, Larguero y Cabecera no dibujan cotas y no reciben controles |
| Autoridad | **rack × tipo de vista**, guardada en el **diseño**: **no** por instancia dibujada ni por `Section`. La salida y la entrada del Dinámico comparten Frontal; los cortes frontales de Push Back —los **cuatro** de un compuesto— comparten Frontal, y el compuesto A/B comparte **una** política |
| Dato | `[Flags] DimensionViewVisibility` (`None = 0`, `Frontal = 1`, `Lateral = 2`, `Planta = 4`, sin `All`), persistido como `int? DimensionViews` y omitido cuando es nulo |
| Legacy | `DimensionViews = null` = comportamiento histórico **exacto**; un rack legacy guardado sin tocar las casillas no se reescribe |
| Persistencia | todo `Int32` presente se conserva **exacto** —`0`, `13`, `-1`, `-8`, bits desconocidos o de signo—, sin máscara ni normalización; la regla solo observa los bits `1`, `2` y `4` |
| Regla | **una**, `DimensionViewPolicy.EffectiveDetail`: `Dimensions = None` **siempre gana**; política nula o bit encendido → el nivel global; bit apagado → `None`. Gobierna las cotas **y** el alcance de las etiquetas de cada vista |
| Nivel y estilo | `DimensionDetail` y `DimensionStyle` siguen **globales** del rack |
| UI | «Mostrar cotas en» —Frontal, Lateral, Planta— en la sección de cotas de las **tres** ventanas; un rack legacy las muestra marcadas **sin materializar `7`** mientras el usuario no las toque |
| Propagación | los 15 sitios de copia `C-01`..`C-15` llevan el mismo entero, cada uno con su prueba |

**Lo que cambió de comportamiento a propósito, y hay que conocer.** Con las cotas de **Planta** ocultas, los
*extents* del bloque de planta pueden encogerse, y con ellos la huella que calcula `RACKLAYOUT`. Es
**consecuencia aceptada** de ADR-0035 —verificada en OV-9—, no un defecto por corregir.

**Lo que NO cambió.** Geometría, BOM, GUID, `View`/`Section`, sobre, capa y materializador; ningún archivo de
`src/RackCad.Plugin` (CE-01 vacío), ni `RACKLAYOUT`, `LinkedPropertyEditor`, Project Variables o Expression
Engine. La decisión es [ADR-0035](adr/0035-visibilidad-de-cotas-por-tipo-de-vista.md), **aceptada** por el Owner
antes de cualquier código productivo, e intacta.

**Evidencia del Candidate `6cd2970`:**

| | |
|---|---|
| Core Full | **6249 / 6249** (0 omitidas) |
| UI Full | **1361 PASS / 17 omitidas / 1378** (17 omitidas, el mismo número que `main`) |
| Focal I-50 | Core **773 / 773**; UI **72 / 72** |
| Legacy | T-03, T-04 y T-05 **19 / 19**, con sus **148** pines intactos desde `974c709` |
| Builds | UI Debug **0 errores y 0 advertencias**; Plugin Debug **0 errores** (solo los dos `MSB3277` conocidos) |
| CE-01 | vacío: I-50 no toca `src/RackCad.Plugin` |
| CI de `push` | corrida **34732123814**, `head_sha` = `6cd2970...`, **4/4 `success`** |
| Cobertura del Candidate | dispatch **34733326111**, **4/4 `success`**: objetivo y checkout verificado = `6cd2970...`; artifact `rackcad-coverage-cobertura` presente |
| Owner Validation | **PASS** en AutoCAD 2025 —OV-1..OV-10— sobre el DLL Debug construido desde ese Candidate |

**Desviación de proceso G5-01, registrada.** Un SHA de G5 (`94220fb`) se publicó antes de conocer que su CI
fallaba: dos pruebas de pines JSON dependían del salto de línea de Windows. Impacto solo de portabilidad de
pruebas; la corrigió `695d34b`, test-only, sin reescribir historia, y el Candidate no quedó afectado. Bloque
completo en §4.

**I-51 — ID15 — RACKDUPLICAR: múltiples racks origen — INTEGRADA y CERRADA** el **2026-09-12**
(`feature/rackduplicar-multiples-origenes`, candidato funcional `cd96c1b86cdcb3ed02fc1fa4ecd73c3b00d4a29e`).
`RACKDUPLICAR` deja de copiar **la vista clicada** y copia, en un solo gesto, **todo lo seleccionado** —varios
racks, varias vistas de un mismo rack y referencias enlazadas— hacia cada punto de destino, sin dejar de ser
COPY para racks: cada rack copiado es **independiente** de su origen.

**El resultado verificable.**

| | |
|---|---|
| Selección | selección **física múltiple** de AutoCAD (`GetSelection`) **sin filtro de tipo**: lo que no es un rack se ignora **con aviso**, y lo que está fuera del espacio modelo se filtra con aviso (**solo Model Space**) |
| Vistas | se copian **solo las vistas físicamente seleccionadas**: una vista no arrastra a sus hermanas, y el dibujo nunca se barre buscándolas |
| Agrupación | por **RackId**, sin distinguir mayúsculas; una definición legacy **sin RackId** es su propio grupo y nunca se funde con otra por nombre ni contenido |
| Enlaces | las referencias seleccionadas de **una misma definición** siguen **enlazadas** en la copia —una definición clonada y N referencias—, así que `RACKLISTA` y `RACKBOMTOTAL` cuentan igual que en el origen |
| Identidad | **un** `NewRackId` y **un** nombre («… - copia», «… - copia 2») por rack lógico y destino, compartidos por todas sus vistas; cada vista se re-estampa desde **su propio** payload |
| Autoridad | `RackDuplicationPlan` (Application, puro) decide grupos, definiciones, referencias, identidades y nombres; el comando del Plugin solo lee, prepara y escribe |
| Atomicidad | **PREPARE → MUTATE**: todas las definiciones del destino se re-estampan y comprueban **antes** de abrir la escritura, y **una sola transacción por destino** contiene todos los clones y referencias; un fallo deja ese destino **intacto** y los anteriores permanecen |
| Transformación | un único desplazamiento UCS→WCS por destino; cada referencia conserva su posición relativa, rotación, escala y capa |
| Variables de proyecto | los vínculos viajan intactos: la copia conserva el **mismo `VariableId`** y el literal congelado; no se crean, leen ni resuelven variables |
| Fallos | un payload RackCad inutilizable, un grupo inconsistente o un re-estampado imposible **fallan cerrados antes de pedir el punto base**, con mensaje atribuible y cero mutación |

**Lo que cambió de comportamiento a propósito, y hay que conocer.** El comando pide una selección múltiple
(«Selecciona racks para duplicar») en vez de un solo objeto; lo que no es un rack ya no se rechaza al elegirlo,
se ignora con aviso; un kind desconocido o un sobre inutilizable se informan **por definición**, desde el plan;
y un rack que no se puede copiar falla **antes** del punto base. Al copiar varias vistas de un rack, los nombres
de bloque de los clones quedan uniquificados por `RackCloner` («… - copia», «… - copia (1)»…), su política de
siempre. **Una sola referencia reproduce el resultado histórico.**

**Lo que NO cambió.** `RACKLAYOUT` y `RACKRELLENAR`, la BOM y la lista, la semántica de las variables de
proyecto, `RackCloner`, el formato del sobre y la firma histórica de `RackEnvelopeRestamp`, que ahora delega en
la entrada con `Guid`. **No hay ADR nuevo**: I-51 aplica ADR-0009 y ADR-0034 §9 y §12 sin cambiarlos.

**Evidencia del candidato funcional `cd96c1b`:**

| | |
|---|---|
| Core Full | **5515 / 5515** (0 omitidas) |
| UI Full | **1324 / 1341** (17 omitidas históricas, declaradas en fuente; las mismas que `main`) |
| Builds | UI Debug **0 errores y 0 advertencias**; Plugin Debug **0 errores** (solo los dos `MSB3277` conocidos) |
| CI de `push` | corrida **34721967891**, `head_sha` = `cd96c1b...`, **4/4 `success`** |
| Cobertura del Candidato | dispatch **34723143392**, `measured_sha` = `cd96c1b...`, artifact `rackcad-coverage-cobertura` presente (líneas **89.49 %**, ramas **75.56 %**) |
| Owner Validation | **PASS TOTAL** en AutoCAD 2025 —M1..M9 y guardar/reabrir— sobre el DLL Debug construido desde ese candidato |

**I-48 — Generic Linked Property Editing: edicion vinculable reusable — INTEGRADA y CERRADA** el
**2026-09-12** (`architecture/generic-linked-property-editing`, candidato funcional
`b0547990f9ffcbd015feed9a9efa95c9ff3b24b5`). Cierra la pregunta que I-47 dejo abierta: **que parte del
camino de una propiedad vinculable era generica y que parte estaba atada a `VerticalClearance`**.

**El resultado verificable.** Vincular una propiedad **dejo de ser un caso especial**:

| | |
|---|---|
| Mecanismo | un control reutilizable, `LinkedPropertyEditor`: el MISMO campo acepta un literal o `=Nombre`, con autocompletado de las variables compatibles **sin auto-seleccion** |
| Identidad | presentacion por **nombre**, autoridad por **`VariableId`**; con nombres duplicados el desambiguador (sufijo corto del id) es **obligatorio**, no decorativo |
| Consumidores | **dos** propiedades REALES: `selective.verticalClearance`, que paso a ser **un consumidor mas**, y `selective.palletTolerance`, activada como **segunda propiedad de producto** —no un doble de prueba— |
| Pendiente/comprometido | los campos vinculables entraron en el protocolo C4 de I-43: `TryStage` valida sin mutar y `ApplyStaged` aplica **solo si TODO lo staged esta bien** |
| Tipo persistido | `ToProjectVariables()` lee el `Type` guardado por **la misma** primitiva `token -> VariableType` que el store, y **falla cerrado** ante un token no soportado |

**Lo que cambio de comportamiento a proposito, y hay que conocer.** El campo de una propiedad
**gobernada** por una variable **deja de ser de solo lectura**: se puede teclear en el. Escribir no
rompe el vinculo —`LostFocus` **nunca** cambia la fuente, y cambiar de fuente exige Enter explicito o
Escape para cancelar—, pero es un cambio deliberado frente a I-47 y quedo registrado para la validacion
del Owner, que lo aprobo.

**Lo que NO cambio.** La semantica de I-47 y [ADR-0034](adr/0034-project-variables-autoridad-drawing-level.md)
siguen intactas, las tres asimetrias incluidas; I-48 movio **por donde** se ejerce, no **que** se ejerce.
**No hay ADR nuevo**: ADR-0034 fue **entrada** de esta iniciativa, no objeto de ella.

**Evidencia del candidato funcional `b054799`:**

| | |
|---|---|
| Core Full | **5476 / 5476** (0 omitidas) |
| UI Full | **1324 / 1341** (17 omitidas historicas, declaradas en fuente) |
| Builds | UI Debug **0 errores y 0 advertencias**; Plugin Debug **0 errores** (solo los dos `MSB3277` conocidos) |
| CI de `push` | corrida **34657252232**, `head_sha` = `b054799...`, **4/4 `success`** |
| Owner Validation | **PASS** en AutoCAD 2025, sobre el DLL Debug construido desde ese candidato |

**Por que hubo tres candidatos antes de este.** Los candidatos de G4E y G4F fueron rechazados por un
**cuelgue del job `UI Tests`** que `--blame-hang` abortaba a los 5 minutos. Se diagnostico con los
**minidumps** del testhost, que fue lo unico concluyente: dos hipotesis previas basadas en inferencia
resultaron **falsas** y sus correctivos no llegaron a integrarse. La causa real: **dos fixtures nuevas de
I-48 usaban ids de catalogo inexistentes**, de modo que el editor de celda quedaba sin larguero
seleccionado y «Actualizar» acababa en un `MessageBox` de produccion que en headless no se puede
descartar. El correctivo **G4G.3 es solo de pruebas** —ids reales del catalogo, mas una comprobacion en
el helper que abre la ventana para que una fixture invalida falle **antes** del gesto en vez de colgar—.
La asimetria de produccion que lo hizo posible quedo registrada en
[ideas-futuras.md](ideas-futuras.md) **sin implementar**.

**I-47 — Variables de proyecto: fundación de autoridad drawing-level (ID22A) — INTEGRADA y CERRADA** el
**2026-09-09** (`architecture/project-variables-foundation`, candidato funcional
`af572393dab5c755a8f272c746bdce20848b7dd0`, merge `--no-ff`
**`507921f4839f59219928a42beb146d285225579c`**). Es la primera autoridad de nivel **DIBUJO** de RackCad:
un único registro `ProjectVariables` por DWG, en el `NamedObjectsDictionary` bajo `RACKCAD_PROJECT`,
del que un rack puede tomar el valor de una propiedad en vez de guardarlo por su cuenta.

**Lo que I-47 implementa** —y esto es el contrato, no una dirección—:

| | |
|---|---|
| Modelo | `VariableId` **estable** (GUID); el **nombre NO es identidad** y puede repetirse; tipo `Length` declarado desde el día 1; definición **literal**; una propiedad vale `Literal` **o** `ProjectVariableReference` |
| Persistencia | registro en el DWG (G7); **esquema pegajoso** del Selectivo: vincular promueve a `2.x` y **nunca** vuelve a `1.x` |
| Operaciones | `create` · `rename` · `changeValue` · `delete` **bloqueado con consumidores** · `Link` · `Unlink` · `RepairBroken` · `UnlinkAllAndDelete` |
| Semántica | separación **authored / effective**; **autoridad multi-vista** (todas las hermanas de un rack tienen que decir lo mismo); plan de mutación **atómico**; **transacción del llamador** con un solo `Commit` y un solo `Regen` |
| Consumidores | `RACKEDITAR` (muestra el efectivo, guarda el authored) · `RACKBOMTOTAL` (cotiza el efectivo) · duplicación **fail-closed** · exportación a biblioteca **materializada** |
| Superficies | `RACKVARIABLES` (ventana central) y el **primer vertical slice**: `selective.verticalClearance` |

**Las tres asimetrías que hay que conocer antes de tocar nada.** (1) **Vincular CONGELA** el literal —no
lo sustituye—, y **desvincular MATERIALIZA** el efectivo actual: devolver el literal viejo haría *saltar*
la geometría. (2) Un **vínculo roto** no se desvincula —no hay efectivo que materializar— y sólo se
repara desde la ventana central, con aviso explícito de que se usará el literal almacenado y de que la
geometría puede cambiar. (3) Un registro **presente e ilegible NUNCA se lee como vacío**: bloquea el
editor, la ventana central y el BOM, porque escribir encima destruiría en silencio todo lo que tuviera.

**Evidencia del candidato funcional `af57239`:**

| | |
|---|---|
| Core Full | **5253 / 5253** |
| UI Full | **1284 / 1301** (17 omitidas históricas, declaradas en fuente) |
| Builds | UI Debug y Plugin Debug sin errores (sólo los dos `MSB3277` conocidos) |
| CI de `push` | corrida **34427341491**, `head_sha` = `af57239…`, **4/4 `success`** |
| Cobertura del Candidato | dispatch **34427649290** con `candidate_sha=af57239…`, **4/4 `success`**, artifact `rackcad-coverage-cobertura` |

**Integración.** `origin/main` **no avanzó** desde la base `306e18ed4676e5e96b54d59402c9a230efb137d3`,
así que **no hubo rebase final** y lo validado es exactamente lo integrado. El merge es `--no-ff` con dos
padres (`306e18e` + `31d7f3b`); el **CI posterior al merge sobre el `MERGE_SHA`** —corrida
**34430762596**— quedó **4/4 `success`** y, por ser trunk, produjo también el artifact
`rackcad-coverage-cobertura`, que cierra de paso la comprobación diferida de cobertura. Suites locales
sobre el merge: **Core 5253/5253** y **UI 1284 correctas / 17 omitidas / 1301**, idénticas al candidato.

**Validación del Owner en AutoCAD 2025: PASS.** `PV-1..PV-5` (registro: crear, renombrar, cambiar valor,
borrar sin consumidores, save/reopen) · `PV-17.1..PV-17.8` (vincular, save/reopen, propagación
multi-consumidor, renombrado, desvincular, multi-rack, delete bloqueado, desvincular-todos-y-eliminar) ·
`OV-1..OV-9`.

**OV-9 cerró la única operación que quedaba sin ejercicio físico.** Copiar un rack **vinculado** a un DWG
**sin registro** produjo un vínculo roto **legítimo**, sin editar ningún Xrecord a mano. Comportamiento
observado, y es el correcto: `RACKEDITAR` **falla cerrado** —no abre con el literal congelado— y
`RACKVARIABLES → RepairBroken` **quita el vínculo** y deja gobernando el **literal authored almacenado**.

**Deuda técnica de I-47 — RESUELTA por I-48 G4D.** `ProjectVariablesDocument.ToProjectVariables()`
hardcodeaba `VariableType.Length` e ignoraba el `Type` persistido. Ahora lo lee, por **la misma**
primitiva `token → VariableType` que usan el store y la factoría del registro, y **falla cerrado** ante
un token que esta versión no soporta. Dicho sin inflarlo: esa proyección **no tiene hoy consumidores en
`src/`** —sólo pruebas—, así que el arreglo no cambió comportamiento observable; cierra la trampa
**antes** de que exista un segundo `VariableType` que la active.

**I-46 — Selectivo: BUG topes de tarima Izquierda/Derecha — queda INTEGRADA y CERRADA** el
**2026-09-08** (`fix/selectivo-topes-izquierda-derecha`, candidato
`259aa2e08a1a08c2451cb873c3f634d0fde9b2e6`). Implementa **ID12**, que
[ideas-futuras.md](ideas-futuras.md) registraba como pendiente conocido del Selectivo y que I-43 dejó
expresamente fuera. La causa raíz es de **resolver / materialización geométrica**, con la UI como causa
**secundaria**: `SelectiveSafetyPlacement.TopeSpots` no leía `Side` como un lado sino como **qué fondo
del par central** lleva la pieza —`Izquierda` = poste trasero del fondo `c`, `Derecha` = poste delantero
de `c + 1` **sólo si `c + 1 < fondoCount`**—, que es un eje de **profundidad**; y el diálogo ofrecía
**tres** opciones mientras `SelectiveSafetyWindow` reescribía un `Ninguno` guardado a `Ambas` al
reabrir. En un rack de **un fondo** la condición era falsa, así que `Derecha` no colocaba nada y `Ambas`
colocaba la mitad. **Contrato final**: `Izquierda` = extremo **BAJO** y `Derecha` = extremo **ALTO**,
leídos siempre sobre el eje de profundidad **LOCAL** (`Offsets`, poste frontal en 0) y **nunca sobre
World X**; el **compartido histórico se PRESERVA** cuando existe `c + 1` —una pieza en LOW, lado
dormante, verificado byte a byte— y es **inerte** cuando no hay fondo siguiente; `Ninguno` resuelve a
**cero spots desde `SelectiveTopePlan`**, no tapado aguas abajo; y el **frontal dibuja UNA proyección
por celda, nunca por spot**, porque es un alzado y multiplicar por spots duplicaría el par por fondo.
**Sin migración de datos**: `SafetySide` conserva `0/1/2/3`, `SchemaVersion` sigue `1.0`, **no nace
ningún campo ni DTO** —`Side` ya viajaba como `int?` y `ToSafetySide` ya aceptaba `0 = None`, así que
quien destruía el valor era el editor— y el legado `Side` nulo sigue significando `Ambas`. Producción
tocada: **cuatro archivos** —`SelectiveSafetyPlacement.cs`, `SelectiveTopePlan.cs`,
`SafetyTopeGridWindow.cs` y `SelectiveSafetyWindow.cs`—, con **cero impacto en Push Back y en el
Dinámico**. **Validación manual del Owner en AutoCAD 2025: PASS TOTAL 7/7** sobre ese candidato exacto.
Detalle en §2, §4 y §5, y la evidencia decisión por decisión en
[initiatives/I-46-selectivo-topes-izquierda-derecha.md](initiatives/I-46-selectivo-topes-izquierda-derecha.md) §14.

**I-45 — Engineering Productivity: arquitectura de pruebas y workflow de validación — queda INTEGRADA
y CERRADA** el **2026-09-08** (`architecture/test-validation-workflow`). Es la primera iniciativa del
repositorio cuyo objeto no fue el producto sino **el coste de validarlo**, y no cambia dibujo, BOM, GUID,
persistencia ni catálogos: el único cambio en `src/**` de toda la rama son **dos `using` duplicados
retirados** de `PushBackPlanComposer.cs`. Lo que deja operativo, y su sede es `AGENTS.md` y
[WORKFLOW.md](WORKFLOW.md), no este documento: la evidencia vale **por clase y por SHA exacto** —Core
local, UI local, CI Core, CI UI, build y validación del dueño **no se sustituyen entre sí**, y el único
criterio para reutilizar una evidencia es que sea **el mismo commit**, nunca «mismo árbol», «mismo diff»
ni «`main` no avanzó»—; **LC-UI**, que retira la corrida local de UI de la **iteración ordinaria** y no
la toca ni en el cierre ni en el Candidato; la **cadencia de cobertura** —fuera del push ordinario,
dentro en Candidato explícito y en el trunk—; las **dos compuertas** de integración —CI de la rama sobre
el SHA rebasado **y** CI de `main` sobre el `MERGE_SHA` con su cobertura—, con la limpieza bloqueada
hasta que ambas pasen; y la **monotonía** de `requires_owner_validation`/`requires_autocad`, donde un
`false` no exime de nada. La implementación quedó autorizada por **consenso Coordinador ↔ Arquitecto
sobre `PLAN VERSION V4`**, alcanzado tras **dos rondas en `NOT AGREED`** —cinco hallazgos, `ARCH-01`..
`ARCH-05`, de los que **tres los creó la propia I-45** al cambiar algo de lo que dependía otra regla sin
volver a mirarla—. **`ADR-0033` sigue en estado `propuesto`**: el consenso técnico **no** es aceptación
de un ADR, y aceptarlo corresponde solo al dueño. La conformidad decisión por decisión vive en
[initiatives/I-45-conformance.md](initiatives/I-45-conformance.md).

**I-43 — Selectivo: edición por alcance y fondos — queda INTEGRADA y CERRADA** el **2026-09-04**
(`feature/selectivo-scopes-fondos`). El editor Selectivo gana **dos ejes independientes**: *dónde* se escribe
—`TargetFondos`: el fondo actual, uno, varios o todos— y *qué alcance* tiene dentro de un fondo —`Scope`: celda,
seleccionadas, nivel, frente, todas—. Toda escritura explícita es el producto **`Scope` × `TargetFondos`**, y una
celda que un fondo destino no tiene se **omite**, nunca se recorta ni se crea. La selección son **posiciones 2D**
`(frente, nivel)` que se proyectan sobre cada destino. Cada propiedad recibió una autoridad **por fondo**: la
profundidad de tarima y la de cabecera viven en el slot de su fondo, la elevación del larguero a piso es directa por
`(FondoIndex, FrontIndex)` —el valor global histórico queda solo como compatibilidad de lectura— y la cabecera
personalizada es autoridad de `(FondoIndex, PostIndex)`, de modo que **el frontal y la preview de cada fondo dibujan
la suya** (se retira la asimetría «custom solo en el fondo 0»). Las cuatro cajas de texto pasan a ser **editores de un
valor pendiente**: los slots y las matrices son la única autoridad comprometida, `BuildDesign` no lee texto, y el
commit es **atómico, en dos fases y ordenado** (`FondosBox` → `BayCountBox` → `FondoBox` → `CabeceraFondoBox`), con
`TargetFondos` re-resuelto tras cada cambio estructural y **un solo recompute por operación**. El contrato quedó
escrito ANTES de tocar código en
[ADR-0032](adr/0032-selectivo-pendiente-comprometido-y-autoridades-por-fondo.md), **aceptado por el dueño**.
**Compatibilidad legacy intacta**: sin cambio de DTO, de `SchemaVersion` (sigue `1.0`) ni de stores, y los documentos
anteriores dibujan igual. **Validación manual del Owner: PASS TOTAL** en AutoCAD 2025 sobre el DLL construido desde
`d582deed5bbd93083261399e45b2ecc3e16088d7`.

**I-44 — Hotfix Push Back: peraltes incorrectos de largueros intermedios en BOM — queda INTEGRADA y
CERRADA** el **2026-09-03** (`fix/push-back-peraltes-intermedios-bom`). Un larguero intermedio pertenece a
una **cama**, no a la estructura (ADR-0031 §8-bis), pero `PushBackIntermediateBeamLateralBuilder.BuildFor(…)`
—que es quien materializa esa cama, y a quien el BOM le pregunta— resolvía `ProfileId` y `Peralte` con la
**envolvente de proyección** del rack o del poste. Resultado: con varios frentes en un mismo nivel, el BOM
cobraba a **todas** las camas el mayor peralte del rack (F1 = 3.5", F2 = 4.5", F3 = 6" → las tres a 6").
Ahora la autoridad la fija el **llamador**: `Build(…)` es **proyección** —un corte lateral muestra el
larguero que se ve, el que tapa a los de detrás— y `BuildFor(…)` es **cama física**, donde el par
`ProfileId + Peralte` sale **junto** de `DynamicRackLevelGeometry.At(structure, front, level)`. `postIndex`
sigue colocando pero ya **no decide** propiedades físicas. **No hubo bug legacy** y **no se creó ADR**: el
contrato ya estaba enunciado en ADR-0031 §8-bis y sólo faltaba aplicarlo. **Validación manual del Owner
APROBADA** en AutoCAD 2025 sobre el DLL construido desde `4947a1b`, en el DWG real que presentaba el
defecto. Queda **abierta y separada** una ambigüedad de producto sobre la cama **CORRIDA** (§3 y
[ideas-futuras.md](ideas-futuras.md)). Detalle en §4.

**I-42 — Push Back compuesto, bidireccional y camas compartidas — queda INTEGRADA y CERRADA** el
**2026-09-02** (`feature/push-back-compuesto`). Push Back deja de estar limitado a un solo sentido: dentro
de **un mismo sistema físico** conviven **lado A y lado B enfrentados**, con **UNA estructura física** y
**DOS configuraciones funcionales de almacenamiento**. La topología es **por celda** —`Solo A`, `Solo B`,
`Encontradas` (dos camas) y `Corrida` (una cama que atraviesa el rack, en sus dos sentidos)—, el **hueco**
central es longitud física real con separador opcional, y los **dos pasillos** de carga reciben su
seguridad. Un rack de un solo sentido **no cambia**: se persiste y se resuelve exactamente como antes de
I-42. **Validación manual del Owner APROBADA** en AutoCAD 2025 sobre el DLL construido desde `077d35a`:
**8/8 escenarios**, con el 2 (corrida sobre el hueco) **aprobado con observación** no bloqueante.
**ADR-0031 queda `aceptado`** con el modelo implementado y sus **seis limitaciones declaradas**. Detalle
en §4.

**I-41 — Configuración por celda de Push Back — queda INTEGRADA y CERRADA** el **2026-08-23**
(`feature/push-back-cell-configuration`). El **fondo** deja de ser una propiedad del FRENTE y se resuelve
por **celda** (`FrontIndex + LevelIndex`) con una regla de precedencia única, de modo que el
`PalletsDeep` del frente pasa a ser la **envolvente estructural derivada** (**PB-015**); y cada celda
decide si dibuja su **tarima** (**PB-016**), que es referencia visual y **nunca entra al BOM**.
**Validación manual del Owner APROBADA** en AutoCAD 2025 sobre el DLL construido desde `c41aee1`.
**ADR-0030 queda `aceptado`** con el modelo implementado, incluida su limitación declarada. Detalle en §4.

**I-40 — Edición de cabeceras de Push Back — queda INTEGRADA y CERRADA** el **2026-08-23**
(`feature/cabeceras-push-back`). Push Back gana la cabecera personalizada como **autoridad efectiva**, su
**reutilización** como copia independiente y la **selección masiva** por producto cartesiano
`Cabeceras destino × Líneas destino`. Funda la **línea física** como segunda dimensión del modelo y
unifica las vistas sobre `HeaderConfigurationAtPost`. Detalle en §4.

**I-39 — Contrato funcional común de ventanas WPF — queda CERRADA** el **2026-08-07** con la
integración de **I-39D** (`architecture/dialogos-y-utilitarias`), cuarta y última subiniciativa, con la
validación manual del Owner **APROBADA** en sus **24 puntos** (`OWNER_APPROVED_I39D_MANUAL_VALIDATION`).
**ADR-0029 permanece `aceptado` e inmutable.**

I-39D cierra los arquetipos **C** y **D**. Empieza donde tenía que empezar: **nueve de sus dieciséis
ventanas no se habían construido jamás en una prueba**, y toda la cobertura que existía era funcional.
Construirlas corrigió además **cinco afirmaciones** de su propia auditoría de apertura, que se había
hecho leyendo —son dos y no tres las que comparten tamaño, dos y no tres las de `SizeToContent`, seis y
no siete las que pintan con `Firebrick`, completar el chrome de Defensa cambia solo el fondo, y
`Colocar` **sí** produce resultado con los valores iniciales—.

**`RackDialogWindow` tiene por fin papel final, y es retirarse.** Nació en I-14 con patrón strangler y
cinco iniciativas después seguía con **cero subclases productivas**. El motivo está medido: encaja en
cuatro de los diez diálogos y no en seis —su `CreateActionBar` ni siquiera admite la invocación natural
de las cuatro rejillas—, no entrega tamaño, no coloca la barra que fabrica y no tiene `OnClosing`. Y
peor: asignaba fondo y tipografía como **valor local**, que en precedencia WPF gana al setter de un
`Style`, de modo que **la base bloqueaba el contrato que venía a habilitar**. Sus dos mitades se separan:
el chrome se generaliza a `DialogWindowChrome` + `DialogWindowStyle`, tercer estilo hermano de los de A y
B, adoptado **por composición** por los diez diálogos en una línea; y la barra de acciones se retira por
ser un **modelo paralelo** de `EditorActions.Button`, que la decisión 28 del Owner prohíbe. El censo baja
de **29 a 28** clases y su guarda se **reapunta, no se debilita**.

El **contrato de tamaño** se declara solo donde la evidencia ya converge —dos ventanas completas y tres
mínimos— y el arquetipo C se queda deliberadamente **sin** él: dos de sus diez se dimensionan por su
contenido y cuatro calculan el suyo de la matriz, así que unos mínimos comunes reproducirían la anomalía
de letra muerta que I-39C acababa de cerrar en B. `EditorActions.Button` gana sus **primeros consumidores
fuera del piloto** en las dos ventanas de almacén, conservando etiqueta —siguen diciendo «Colocar» y
«Calcular»—, métrica, teclado y resultado. Y quedan corregidos **tres defectos observables**: el fondo de
`SafetyDefensaGridWindow`, el motivo de bloqueo de la barra de selección masiva —que se calculaba y era
ilegible justo cuando importaba— y el diagnóstico que no se borraba nunca.

**Lo que NO se unifica, con su razón medida**: los mapeos `SafetySide`, porque dos no ofrecen «Ninguno» a
propósito; las etiquetas Todos/Ninguno frente a Todas/Ninguna, que difieren por concordancia de género; y
`EditorActionBar`, cuyo orden fijo invertiría primaria y secundaria en tres utilitarias.

**Cuatro** caracterizaciones cambian a propósito y se conservan con `Skip`. Otras **dos** no pueden
conservarse así, y se dice por qué: una prueba omitida sigue teniendo que **compilar**, y el tipo que
caracterizaban ya no existe, así que su cuerpo se transcribe palabra por palabra en la evidencia.

**La línea completa no tocó un solo archivo de producto.** El diff de I-39 entera contra su base
(`fdde6a7`) tiene **cero** archivos en `RackCad.Plugin`, `RackCad.Application`, `RackCad.Domain`,
`RackCad.Catalogs`, `assets/`, `deploy/` y `.github/`: geometría, BOM, persistencia, wire format, GUID,
catálogos, materialización en AutoCAD y comandos quedan intactos por construcción, no por comprobación.

**I-39C** (`architecture/adopcion-editores-acotados`) queda **integrada** el **2026-08-07** y es la
tercera subiniciativa de **I-39**, que **sigue abierta**: falta **I-39D**. Cierra el **arquetipo B**
completo, con la validación manual del Owner **APROBADA** en sus **37 puntos**
(`OWNER_APPROVED_I39C_MANUAL_VALIDATION`).

**Retira la fachada** `CantileverComponentEditorShell`. I-39A la había dejado en la ruta vieja para que
cuatro XAML ya validados quedaran con **diff vacío**: un andamio con su fecha de retiro escrita en su
propio comentario. Los cuatro nombran ya el tipo neutral y sus dos guardas se **reapuntan, no se
debilitan** —verificadas en rojo por partida doble: con la fachada restaurada fallan, y con un XAML
volviendo a nombrarla **no compila siquiera**, porque el tipo ya no existe—.

El **shell acotado** respalda sus tokens en `OnApplyTemplate` y **solo cuando no resuelven**, con la
simetría exacta que I-39B pagó en el rico: mergear siempre no es respaldo sino **sombreado**, y el
contenido de las ranuras acabaría resolviendo otra instancia del mismo estilo.

El **contrato de tamaño del arquetipo B** deja de ser letra muerta. `BoundedEditorWindowStyle` es
**hermano** de `EditorShellWindowStyle` y no una variante suya, porque D9 dice que un arquetipo **no**
hereda implícitamente restricciones de tamaño de otro. Las cuatro Cantilever abrían en `1120×700` y
`1120×672` sin declararlo; ahora abren en `1040×680` con mínimo `820×520`, y que ahí no se pierda nada
**no se afirma: se mide**, llevándolas al cliente más apretado.

**`EditorAction` aprende `IsDefault` e `IsCancel`** y gana su **primer consumidor productivo**. La prueba
de que la evolución es correcta es que las **treinta** caracterizaciones de I-39A siguen verdes **sin
tocarse**, incluida la que fijaba esta deuda como de I-39C.

El **Larguero** adopta el shell conservando instancias, manejadores y orden: su code-behind **no aparece
en el diff**. Su preview se queda con superficie **clara a propósito**, porque sus rótulos son grises y el
fondo oscuro del editor rico los volvería ilegibles.

**`Insertar` se apaga con motivo visible** en cinco ventanas y **`Aceptar` no**: una pieza bloqueada sigue
siendo una intención que el usuario puede conservar. La otra mitad de la medición de I-39A —que una
entrada inválida **no** bloquee— se revisó y **no** se cambia, porque D5 la hace correcta. **Foco inicial**
declarado en las seis; **preview y dirty medidos**: ninguna declara ámbito transaccional y por eso ninguna
intercepta el cierre, que es «no aplicable» con razón de **producto**, no por omisión.

**Diez** caracterizaciones cambiaron **a propósito** y **ninguna se reescribió**: se conservan con `Skip`
como evidencia versionada, y **dos de ellas son de I-39A**, cuyo propio texto anticipaba este cambio.

**Desviación explícita y medida**: `EditorActionBar` **no** se adopta en el arquetipo B —sus dos
aportaciones ya las resuelve el `DockPanel` que las cuatro Cantilever tienen, y la prueba de mínimo
demuestra que no recorta—; su papel en **C** y **D** lo decide I-39D. **No** cambia geometría, BOM,
persistencia, wire format, GUID, catálogos ni reglas de producto, y el diff **no toca** Plugin,
Application ni Domain.

**I-39B** (`architecture/interaccion-editores-ricos`) queda **integrada** el **2026-08-07** y es la
segunda subiniciativa de **I-39**, que **sigue abierta**. Lleva el contrato funcional a los **seis
editores ricos**, con la validación manual del Owner **APROBADA** en sus **31 puntos**
(`OWNER_APPROVED_I39B_MANUAL_VALIDATION`).

Lo central es la **política común de cierre** de ADR-0029 D7: las cuatro rutas —botón, Escape, la X y
`Alt+F4`— convergen en `OnClosing`, así que la política vive ahí y no en el handler del botón. La
consultan **exactamente las dos** ventanas que **declaran** un ámbito transaccional: la **Cabecera**,
que reutiliza `HasUnsavedManualEdits` y `ConfirmDiscard` —la protección ya existía y el cierre la
evitaba, de modo que Escape descartaba en silencio lo que la misma ventana protegía al restaurar— y
**Push Back**, sobre `ModuleSession`. Las otras cuatro no declaran ámbito y cierran directo: D8 admite
«no aplicable» como valor legítimo, y **no** se inventa un dirty global que el producto no tiene.
Push Back gana `IsCancel` **después** de la política, nunca antes: al revés habría convertido Escape en
un descarte instantáneo justo en la única ventana con ámbito declarado.

La hace verificable una **costura de confirmación** mínima (`EditorDiscardPrompt`), que en producción
muestra el **mismo** `MessageBox` de siempre y en pruebas se sustituye: `MessageBox.Show` no tenía
ninguna, y una política de cierre inverificable es exactamente la que pierde trabajo en silencio.

Entrega también la **caracterización de las seis** —Enter, Escape, cierre, dirty, acciones, preview,
tamaño, ownership y foco—, donde no existía ninguna cobertura; el **respaldo de tokens** de
`RackEditorVisualShell`, resuelto en `OnApplyTemplate` y **solo cuando el token no resuelve**, porque
mergear siempre sombreaba el diccionario del consumidor y rompía una prueba de identidad de I-37D;
`Editor/` **sin nombres de sistema**, con `EditorModules.cs` como excepción declarada; el **preview
obsoleto declarado** del Dinámico, que **conserva** la imagen anterior pero deja de ser mudo y apaga sus
cinco acciones de dibujo con motivo; **Insertar bloqueado con motivo** en la Cama; las **severidades**
de Cantilever, cuyos avisos no bloqueantes se pintaban con el rojo de error; y el **foco inicial** de la
Cabecera.

**Cuatro** de las doce caracterizaciones cambiaron **a propósito** y **ninguna se reescribió**: se
conservan intactas con `Skip` como evidencia versionada, y el contrato nuevo vive en clases separadas,
de modo que la transición base → ADR → contrato se lee entera.

**Desviaciones explícitas y medidas**: la **Cama** y la **Cabecera** **no** adoptan el shell —el mínimo
del arquetipo A es **mayor** que el tamaño inicial completo de la Cama, y la Cabecera perdería su layout
de paneles persistido, que es una capacidad de producto—; y **`EditorAction` con `EditorActionBar` no se
adoptan**, porque no saben declarar acción por defecto ni cancelación y sustituir los botones rompería
el contrato de teclado que I-39B fija. `EditorStatusPalette` **sí** queda adoptada y ya tiene consumidor
productivo. **No** cambia geometría, BOM, persistencia, wire format, GUID, catálogos ni reglas de
producto. Quedan **I-39C** e **I-39D**.

**I-39A** (`architecture/contrato-funcional-ventanas-wpf`) queda **integrada** el **2026-08-07** y abre la
línea **I-39**, el **contrato funcional común de ventanas WPF**. ADR-0019 había unificado la **composición
visual** de los editores ricos; lo **funcional** seguía sin contrato. **ADR-0029**, que **complementa** a
ADR-0019 sin reabrir ninguna de sus seis reglas, queda **aceptado**: fija el inventario **por tipo** y nunca
por `x:Name`, los cuatro arquetipos **A/B/C/D** con asignación obligatoria, estados **ortogonales** en vez de
un enum lineal, el preview con **dos ejes** —autoridad y frescura—, cinco grados en un valor capturado donde
una entrada inválida **no** sobrescribe en silencio un valor aplicado válido, acciones que declaran semántica
y **motivo visible al bloquearse**, un **único camino de cierre** para botón, Escape, `Alt+F4` y botón de
sistema, dirty como propiedad de un **ámbito** y no de la ventana, y el contrato de tamaño **por arquetipo**,
de modo que el **B no hereda los mínimos del editor rico A**.

El censo, obtenido por reflexión, encuentra **29 clases `Window` concretas**: 28 productivas y
`RackDialogWindow` como infraestructura. Los dos métodos alternativos se midieron y mienten: por nombre de
archivo se pierde `SafetyPerPostWindow`, declarada **dentro** de `SelectiveSafetyWindow.cs`; por `x:Name` se
contarían once consumidores del **tipo** `PreviewCanvas` donde hay **uno**. Una guarda mantiene vivo el censo
aseverando contención en los dos sentidos.

El shell del arquetipo B nace como **`RackBoundedEditorShell`** en `RackCad.UI/Shell`. Ya era neutral **como
tipo** —siete ranuras `object`, cero ramas—: lo que lo ataba a un sistema era su **ubicación**, bajo
`Systems/Cantilever/Components`, con `Generic.xaml` declarando un `xmlns` hacia ese namespace.
`CantileverComponentEditorShell` queda como **fachada que no declara nada**: al no sobrescribir
`DefaultStyleKeyProperty` hereda la clave de estilo del tipo base y con ella la misma plantilla, así que los
**cuatro XAML de componente Cantilever quedan con diff vacío** y `Generic.xaml` deja de nombrar ningún
sistema. La guarda de I-37D de las siete ranuras se **reapunta, no se debilita**, y gana una hermana que
vigila que la fachada no re-declare ninguna ranura.

El **piloto** es `StructuralSectionInspectorWindow` —code-only, y el **único consumidor del tipo**
`PreviewCanvas`—, **caracterizada antes de migrar** con 30 pruebas que cubren por primera vez en el
repositorio Enter, Escape, foco inicial, tabulación y caminos de cierre, y que pasaron **sin editarse** tras
la migración. Se caracterizó el comportamiento **actual**, no el deseable: `Insertar` nunca se deshabilita y
sin selección es un no-op silencioso, y una longitud o rotación inválidas **no** bloquean la inserción.
Convertir eso en el contrato de ADR-0029 habría sido un cambio funcional disfrazado de caracterización, así
que queda como deuda de la subiniciativa del arquetipo.

La **ronda 1** de validación manual encontró **un solo defecto**: los botones de acción quedaban pegados a
los bordes derecho e inferior. La causa no era del piloto sino del contrato visual común: un
`DynamicResource` con clave de cadena **no cae al diccionario de tema del ensamblado**, así que un consumidor
construido en código —que no mergea `AppStyles`— dejaba `ShellZoneSpacing` sin resolver y el margen caía a
**cero**. La corrección vive en el shell, que ahora mergea el diccionario compartido en sus **propios**
recursos. **No** cambia geometría, BOM, persistencia, identidad, wire format, catálogos ni Plugin.

**I-39 NO queda cerrada.** Los dos hallazgos que I-39A midió y dejó deliberadamente sin corregir —la misma
dependencia latente de recursos en `RackEditorVisualShell` y el defecto de Escape/`IsCancel` de Push Back—
los resolvió **I-39B**, ya integrada. Siguen pendientes **I-39C** (editores acotados restantes, retirada de
la fachada Cantilever y Larguero) e **I-39D** (diálogos y ventanas utilitarias).

**Push Back** es la quinta familia operativa y está **integrada en `main`** desde el **2026-07-25**
(merge `--no-ff` `77031be`, CI verde en los cuatro jobs, run 30139506411). I-18 entregó el primer sistema
construido sobre el patrón de módulos, con el gate manual del Owner **aprobado** en AutoCAD 2025
(PB-VAL-01…06). El **preview visual** se **difiere** a una iniciativa transversal futura y **no** fue
aprobado visualmente.

**I-32 corrige ese Push Back a partir del reporte del Owner y está INTEGRADA en `main` desde el
2026-07-27** (merge `--no-ff` `236619d`, CI verde en los cuatro jobs, run 30228331452).

**I-33** (`feature/frente-en-blanco`) queda **integrada** el **2026-07-27**. Implementa **PB-014**, el
**frente en blanco** para el **Dinámico** y **Push Back**; la decisión de alcance que `ideas-futuras.md`
exigía la dio el Owner al abrir la iniciativa (aplica a esos dos sistemas, **no** al Selectivo). Un frente
pasa a tener estado **Activo / En blanco**: en blanco **conserva su claro y su estructura**, **sigue
desplazando** a los frentes posteriores y **no lleva ningún nivel ni componente de carga** —ni larguero
IN/OUT, ni intermedio, ni cama, ni larguero posterior o tope de Push Back, ni seguridad indexada por
nivel— en ninguna de las cuatro vistas ni en los dos BOM, mientras su configuración queda **dormida** para
reactivarlo intacto, **sin celda falsa**. La regla vive en **una** autoridad pura de Application,
`DynamicFrontActivation`, sobre la **estructura dinámica que Push Back compone**, así que los dos sistemas
no pueden divergir; para un frente activo devuelve el histórico `Math.Max(1, LoadLevels)`, de modo que un
rack sin frentes en blanco **no cambia en nada** y **serializa igual que antes** (la bandera se omite del
wire, no se escribe `null`). Los documentos legacy cargan **todos los frentes activos**; un payload
explícitamente todo-en-blanco se **rechaza con error visible** (resolver y `RackDesignValidation`, mensaje
único) y **nada se normaliza en silencio** —el editor lo previene de forma **no destructiva**, negándose a
blanquear el último frente activo—. Al **seleccionar** un frente en blanco la selección sigue siendo válida
pero se **deshabilitan** los controles de nivel/celda y los alcances ligados a celda, con el motivo
visible; en los **diálogos de seguridad** sus celdas de nivel son **inexistentes** (no seleccionables ni
aplicables) y su configuración guardada se preserva **dormida** (`SafetyDormantCells`), volviendo intacta
al reactivar. La forma de la rejilla del desviador y la visibilidad del **selector de lado** quedan
**desacopladas** (el Dinámico conserva el selector y recibe además su lista por poste; Push Back lo apaga
explícitamente). Por **decisión del Owner**, la **frontera compartida por dos frentes en blanco NO
existe**: los dos bordes exteriores existen siempre y una interior existe salvo que sus **dos** frentes
adyacentes estén en blanco, así que una corrida de N blancos conserva solo sus dos fronteras exteriores y
pierde sus **N−1** interiores; desaparece el **ensamble físico** (poste, placa, cabecera/separador, postes
derivados y refuerzos, el corte lateral entero, su parte del BOM y su seguridad por poste) y **nunca el
frente lógico** —índices, claros, ancho, **largo total y todas las coordenadas X** se conservan—. **No**
toca Selectivo, catálogos, bloques DWG, el shell visual, I-23, I-25 ni la decisión pendiente sobre
`DesviadorCellsAreByPost`. El Owner **aprobó la validación manual en AutoCAD 2025**, incluida la **ronda
focalizada de fronteras físicas**, sobre el candidato `b840cfe`. `origin/main` **no avanzó** desde la base
`0e505d8`: **sin rebase**. La rama se integra por `git merge --no-ff` en esta sesión.

**I-35** (`feature/editor-avanzado-push-back`) queda **integrada** el **2026-07-27**. Implementa
**PB-011**, la prioridad alta del Owner que I-32 dejó diferida: el Dinámico permitía seleccionar un módulo
—cabecera o separador— y personalizarlo; **Push Back no**. Entrega la **edición longitudinal de Cabeceras y
Separadores** por módulo de **RACK** con **selección única** —`DynamicRackSystem.Modules` es **una sola
secuencia longitudinal** compartida por todos los frentes y todos los postes, así que personalizar un módulo
personaliza el rack entero y **no existe** módulo por frente ni por poste—; la **configuración transaccional**
de cabecera (escenificar, **confirmar** o **cancelar** sobre una **copia** canónica, sin modificar
`RackFrameConfiguratorWindow`, que es compartida); la **altura manual de cabecera**; el **refuerzo total o
parcial del poste derivado**; la **cantidad y separación globales de separadores**; y la **restauración
individual** por módulo y **global** del rack. Los cuatro parámetros avanzados son **globales del rack**,
viven en su **propia sección** —separada de «Módulo seleccionado»— y reutilizan **exclusivamente** las
autoridades que la estructura dinámica compuesta ya poseía (`ManualHeaderHeightOverride`,
`DerivedPostReinforced`, `DerivedPostReinforcementHeight`, `SeparatorCountOverride`,
`SeparatorSpacingOverride`): **no se creó ninguna autoridad nueva ni campo equivalente**, solo el transporte
`PushBackAdvancedRackParameters`, que **valida y asigna**. La reconciliación empareja por **`ModuleId + Kind`
exacto** —retirando el emparejamiento por ordinal, que además aterrizaba la edición de un módulo en **otro**
al desplazarse la secuencia—, **adapta** `Depth` y el peralte de rack de una cabecera conservada, y **reporta
por nombre** preservados, adaptados, eliminados, incompatibles y restaurados: **no existe descarte ordinario**
y **nada se pierde en silencio**. El refuerzo del poste derivado no es un booleano: desactivado deja el poste
sin su refuerzo, vacío refuerza toda la altura, un valor refuerza parcialmente desde la base, y una
recomputación que vuelve inválida una altura antes válida **bloquea con error visible** en vez de recortar.
**Preserva I-33** (frentes en blanco y fronteras suprimidas: un módulo que solo aparecía en postes suprimidos
se deshabilita **con su motivo**, y ninguna edición reactiva un frente ni recrea una frontera) y **PB-013**.
**No** toca el Selectivo, los catálogos, los bloques DWG, `SelectionMatrix*`, los `Safety*GridWindow`, topes,
desviadores, guías, defensas ni el comportamiento del Dinámico. La **primera ronda** del Owner quedó
**parcialmente rechazada** por cuatro residuos —altura manual, refuerzo del poste derivado, cantidad y
separación de separadores—, corregidos en la segunda **sin rediseñar** lo ya aprobado. El Owner **aprobó la
validación manual en AutoCAD 2025** sobre el candidato `f2be30c`. `origin/main` **no avanzó** desde la base
`52ce27f`: **sin rebase**. La rama se integra por `git merge --no-ff` en esta sesión.

**I-34** (`feature/edicion-masiva-seguridad`) queda **integrada** el **2026-07-27**. Implementa
**PB-007**, la **edición masiva de matrices de seguridad**: hasta ahora las rejillas eran celda a celda y
solo ofrecían «Todos»/«Ninguno», así que quitar el desviador del segundo nivel en 100 frentes costaba 100
clics. Las **cuatro** matrices booleanas —**desviador** (eje **poste**, el único del producto), **tope**
(eje **frente**, y un solo diálogo cubre a la vez el tope del Selectivo y el **tope posterior de Push
Back**), **guía** y **parrilla**— ganan el estado **Activar/Desactivar** y los alcances **Celda / Nivel /
Frente-o-Poste / Todo**, la misma gramática de «Aplicar a:» que ya usaban los editores de diseño. La
fundación es **pura** (`SelectionMatrixBulkEditor` sobre `SelectionMatrixModel`) y **agnóstica a
`RackSystemKind`**: ningún diálogo ramifica por sistema, porque cada uno **declara** sus etiquetas y sus
capacidades en vez de derivarlas. La **celda primaria** es transitoria —la última celda válida que el
usuario pulsó— y **no se persiste**: lo que se guarda sigue siendo el mismo conjunto de `OffCells`, aguas
arriba de `SafetyDormantCells`, así que las **celdas ausentes** y la configuración **dormida** de los
frentes en blanco de I-33 no se alteran ni con el alcance «Todo». Cada operación masiva emite **una**
notificación agregada con exactamente las celdas cambiadas, y el control repinta esas casillas **sin
reconstruir** la rejilla: la nota viva del desviador y el total de la parrilla se recalculan **una** vez,
no N. La **parrilla** entró por **addendum normativo del Owner** durante la validación, con la condición
de **conservar su contador vivo por celda**; se resolvió con un **adorno opt-in y neutral** del control
compartido (`CellAdornment` + `RefreshAdornments`), de modo que los otros tres diálogos no cambian ni una
línea. Corrige además un defecto propio detectado en revisión: un valor **no definido** de
`SelectionMatrixScope` caía en el `default:` y se interpretaba como «Todo», reescribiendo la rejilla
entera —la peor falla posible en una matriz de seguridad—; ahora los dos sitios **fallan cerrado**. **No**
toca Domain, Application ni Plugin (vive entera en `RackCad.UI`), ni DTO, wire format, geometría, dibujo,
BOM, GUID, catálogos, bloques DWG, el shell visual, `DesviadorCellsAreByPost`, I-23 ni I-25. La
**defensa** —el único elemento que no es una matriz booleana— **no entró y no bloqueó**: queda como
candidato futuro **independiente** en `ideas-futuras.md`. El Owner **aprobó la validación manual en
AutoCAD 2025** sobre el candidato `dbdda74`. `origin/main` **no avanzó** desde la base `7e48b5c`: **sin
rebase**, así que el árbol validado es el integrado. La rama se integra por `git merge --no-ff` en esta
sesión.

**I-23** (`refactor/namespaces-sistemas`, Fase 5) queda **integrada** el **2026-07-27** y **cierra la
Fase 5**. Salda el hallazgo **E8** de la auditoría 2026-07 —el namespace `Systems` plano y multi-sistema,
con nombres fósiles— con un refactor **mecánico** bajo congelación funcional total: **176 archivos movidos
con `git mv`**, todos registrados como renombre, más la reescritura de `namespace`/`using` en sus
consumidores. **Ninguna línea de lógica cambia.**

Los **cuatro** proyectos de producto quedan repartidos por sistema en `Systems.{Selective, Dynamic,
PushBack, FlowBed, Larguero, Shared}`: las tres raíces planas de `Systems` quedan **vacías**. Se disuelven
**cinco** namespaces: `Domain.Systems`, `Application.Systems` y `Plugin.Systems` (los planos),
`Application.Headers` y `Plugin.Headers`. La cabecera **física** conserva `RackFrames` en Domain,
Application y UI; lo que **materializa** pasa a `Drawing` en Application y Plugin, que quedan simétricos.
El único renombre autorizado es **`DynamicSystemPlan` a `Application.Drawing.HeaderRunPlan`**: no era el
plan del sistema dinámico sino el **plan de corridas de cabecera**, y lo consumen los cuatro sistemas —
exactamente lo que E8 denunciaba. **No** se aplicó el `SystemPlan` que anotaba el ROADMAP, por ambiguo en
este árbol (colisiona con `SystemBomBuilder`, `SystemDescriptor`, `SystemRegistry` y `SystemBlockWriter`,
que sí son por sistema). `HeaderGroup` y `HeaderPlacement` viajan con él y **conservan** su nombre.

La regla aplicada es objetiva: un archivo pertenece al sistema que su tipo de primer nivel **nombra y
modela**; **consumir** un contrato ajeno no lo mueve, porque componer entre sistemas es legal. Por eso
`SelectiveDesviadorPlan` sigue en `Selective` aunque lo consuman el Dinámico y Push Back, y los **diálogos
compartidos de seguridad** (`SelectiveSafetyWindow` y los cinco `Safety*GridWindow`) se quedan en la raíz
de `RackCad.UI`: **un diálogo compartido no se asigna a un sistema por número de consumidores**. La
infraestructura transversal de UI (`Controls`, `Editor`, `Preview`, `Shell`, `Themes`) tampoco se reparte.

Los **dos proyectos de prueba conservan un único namespace de ensamblado** como **excepción explícita y
comprobable**, no como exención: **92 de 220 archivos de prueba (42 %) ejercitan más de un sistema** y 48
tocan tres o más, así que asignarles propietario sería arbitrario justo donde la regla exige que sea
inequívoco; además `FullyQualifiedName~` es la interfaz operativa de verificación del repo. La vigila
`NamespaceFolderGuardTests.TestProjects_KeepExactlyOneAssemblyRootNamespace`.

La regla nace con quien la comprueba: `NamespaceFolderGuardTests` (7 aserciones) y
`UiSystemBoundaryGuardTests` (3, que **construyen de verdad** las seis ventanas WPF migradas y validan
`x:Class` y pack URIs), más `.editorconfig`. **`EnforceCodeStyleInBuild` NO se activa**: el proyecto WPF
compila vía un proyecto temporal (`RackCad.UI_<hash>_wpftmp`) e `IDE0130` deriva de ese nombre el namespace
esperado, produciendo 68 advertencias falsas. Las guardas se verificaron **en rojo** bajo cinco
infracciones inyectadas.

Equivalencia **demostrada, no afirmada**: los **7 goldens byte-idénticos**, la **superficie de API
idéntica** a la base tras normalizar namespace y el renombre (ninguna firma, accesibilidad ni miembro
cambió), el inventario de los **28 comandos y alias byte-idéntico**, bundle 105 comprobaciones y harness
10/10. **No** cambia dibujo, BOM, GUID, persistencia, wire format, catálogos, DWG, comandos, alias ni
textos. `assets/`, `deploy/`, `.github/`, `RackCad.sln` y `Directory.Build.*` quedan con **cero** archivos
cambiados. El Owner **aprobó el smoke mínimo en AutoCAD 2025** sobre el DLL Debug del SHA exacto. La
**congelación funcional termina al integrar**; lo que queda vigente es la regla. **Push Back v1 sigue
estable** e **I-25 continúa en backlog diferido**, ni completada ni descartada.

I-06 (`docs/reestructura`) está cerrada e integrada desde el **2026-07-17**. Entregó
`ARCHITECTURE.md`, nueve Context Packs, guías vigentes, archivo histórico y este HANDOFF reducido.
La iniciativa reorganizó documentación y no cambió comportamiento de producto.

I-26 (`refactor/test-catalog-ids`) está integrada desde el **2026-07-19**. Centraliza las
expectativas canónicas de tests, añade un guardián de IDs y relaciones esenciales y publica
cobertura Cobertura como artifact; no cambia producto ni catálogos distribuidos.

I-13 quedó integrada el **2026-07-20** mediante `architecture/referencias-autocad-ci`. CI compila
ahora `RackCad.Plugin` sin AutoCAD instalado con
referencias condicionales compile-only, versiones y origen fijados y guardas que impiden copiar o
publicar material Autodesk. ADR-0003 registra la única excepción autorizada a la política cero
NuGet. I-29 concluyó con decisión B, aprobada con catorce restricciones para uso interno como
aceptación interna de riesgo; no constituye conclusión jurídica ni autorización expresa de Autodesk.

I-09 (`refactor/plugin-commands`) quedó integrada el **2026-07-20**. Partió la clase única
`RackFrameCommands` (12 archivos parciales) en clases de comando públicas por área (`RackMenuCommands`,
`RackCabeceraCommands`, `RackSelectivoCommands`, `RackDinamicoCommands`, `RackCamaCommands`,
`RackDuplicarCommands`, `RackInventarioCommands`, `RackLayoutCommands`, `RackAyudaCommands`) y promovió
los helpers cruzados a tipos `internal static` (`RackBlockFinder` con el escaneo de envelopes
unificado, `RackCloner`, `LayerHelper`, `InDocumentTransaction`, `RackCommandSupport`,
`RackEnvelopeRestamp`). Es un refactor mecánico **sin cambio de comportamiento**: los 26 comandos y
alias, prompts, mensajes, switches por `Kind`, DrawServices, GUID/restamp, layers y flujos se
conservan; solo cambia la clase contenedora. AutoCAD descubre las clases públicas sin
`[assembly: CommandClass]`.

I-08 (`architecture/system-registry`) quedó integrada el **2026-07-21**. Introdujo un `SystemDescriptor`
y un `SystemRegistry` puro en `RackCad.Application` (fuente única de los cinco `RackSystemKind`, sin
reflexión ni escaneo) y migró `RackProjectStore`, la validación genérica y `RackDesignLibrary` para
despachar por el registro: mueren el `if/else` de `Serialize` y los `switch` de
`BuildProject`/`ValidateProject`, y **el enum paralelo `RackDesignKind` y su `MapKind` quedaron
eliminados por completo** (`RackDesignLibraryEntry.Kind` pasa a `RackSystemKind`; la etiqueta visible
proviene del descriptor). Es un cambio **sin comportamiento observable nuevo**: formato JSON PascalCase,
schema `2.0`, nombres de enum, fallback legacy sin `kind`, `Kind: 999` a cabecera, reconstrucción física,
reglas laxas de cama/larguero y etiquetas de biblioteca se conservan idénticos. La adaptación de UI se
limitó a las comparaciones de `RackMainMenuWindow`. I-10 e I-16 quedaron fuera de alcance.

I-16 (`refactor/draw-services`) quedó integrada el **2026-07-21** (merge `--no-ff`; rebaseada sobre el `main`
con I-08 antes de integrar; validada en AutoCAD, ver §2 y §5). Colapsa la duplicación de los `*DrawService`
del Plugin **sin cambio de comportamiento**: extrae la infraestructura compartida (`RackCatalogLoader`,
`BlockPlacement`), uniforma la regeneración condicional (`SystemBlockWriter.ApplyRegen`) y colapsa la
orquestación de los siete servicios de vista en `ViewBlockDraw`, conservando las siete fachadas públicas,
`LateralHeaderDrawService` como servicio especializado, y los invariantes observables (nombres de bloque y
sufijos, mensajes, `postIndex`, `DynamicRackEnd`, caso all-loose, payload/GUID, BOM, geometría, persistencia
y el único `Regen` final multivista).

I-10 (`architecture/kind-handlers`) quedó integrada el **2026-07-21** (merge `--no-ff`; `origin/main` no
avanzó desde la base `c5a4082`, sin rebase final). Introduce `IRackKindHandler` y un registro explícito
`KindHandlerRegistry` en `RackCad.Plugin` (los cuatro Kinds embebidos —`selective`, `dynamic`, `cabecera`,
`cama`— en orden canónico, sin reflexión; `Larguero` no tiene sobre ni handler) y migra a él los tres
despachos por el string del sobre: RACKEDITAR, RACKBOMTOTAL (`BuildRackBom` + `KindLabel`) y el restamp de
copias independientes (consumido por RACKDUPLICAR y RACKLAYOUT). Es un refactor **sin cambio de
comportamiento observable** salvo una excepción autorizada: un `Kind` sin handler produce un error visible
(el mismo mensaje de "tipo de rack no reconocido", inalcanzable con los cuatro Kinds reales). El
`SystemRegistry` de I-08 permanece en Application (persistencia/validación/biblioteca, por `RackSystemKind`);
`KindHandlerRegistry` es el registro del Plugin para las operaciones AutoCAD y **no** se unifica con él ni
con `RackListBuilder` (Application, RACKLISTA), que queda intacto por la dirección de dependencias. Cierra la
pista B del Plugin (I-09→I-16→I-10).

Una **corrección posterior a I-10** (`fix/kind-handler-missing-errors`) quedó integrada el **2026-07-21**
(merge `--no-ff`; base `c9f2d61`, sin rebase). **No reimplementa I-10** —que permanece históricamente
integrada en `c9f2d61`— sino que completa el tratamiento de handlers ausentes: un `RackEmbedDocument.Kind`
sin handler registrado ahora produce **siempre** el error visible histórico y ninguna operación continúa en
silencio. Hallazgos corregidos: (1) **RACKBOMTOTAL** ya no muestra un BOM parcial — un preflight de todos los
racks colocados **aborta** el comando ante cualquier Kind sin handler (el skip best-effort queda solo para el
payload ilegible de un handler conocido); (2) **RACKLAYOUT** valida el handler **antes** de abrir la ventana,
para copias **enlazadas e independientes** (antes solo independientes); (3) el **restamp** lanza ante handler
ausente en vez de devolver el diseño intacto (evita identidades inconsistentes); (4) **inmutabilidad**
completa de `KindHandlerRegistry.Handlers` (extraída a la `KindDispatch<T>` pura de Application, expuesta como
`ReadOnlyCollection`); (5) **cobertura de rutas negativas** verificable sin AutoCAD (`KindDispatch.TryResolveAll`
+ tests puros y source-guards, ADR-0003). El dueño **aprobó la validación manual en AutoCAD** sobre el DLL
Debug de la punta técnica. Sin cambios de geometría, BOM funcional, GUID, persistencia, comandos ni aliases.

**I-11** (`architecture/persistencia-uniforme`) uniforma la **persistencia** de Application: versiona
`FlowBedDocument` y `LargueroDocument` (planos, `SchemaVersion`, `FromDomain`/`ToDomain`, fallback legacy) y
**preserva los campos JSON desconocidos y una versión de esquema no degradada** al cargar, editar, duplicar,
guardar y re-serializar, en los **cuatro límites**: `RackEmbedDocument` (el sobre), `RackProjectDocument` (el
wrapper —incluido el diseño **interior** de los embeds dinámico y de cabecera, y los wrappers de biblioteca—),
`FlowBedDocument` y `LargueroDocument`. Una `SchemaVersionPolicy` central decide legibilidad por MAJOR y una
versión de escritura que **nunca degrada** un minor superior del mismo major; `RackEmbedComposer` (fábrica pura)
hereda `ExtensionData` y versión del `source`; un preflight discriminado
(`ResolveInnerSource`/`PreflightInnerSources`) hace que un MAJOR interior incompatible o un `Kind` incorrecto
**aborten la edición completa** sin actualización parcial. La preservación cruza biblioteca↔DWG por sidecars de
salida que `RackMenuCommands` transporta (transporte mínimo, **sin** cambiar los handlers de I-10). **No** cambia
geometría, BOM, GUID ni el **formato físico del Xrecord** (clave/chunk/`DxfCode` intactos): el sobre se preserva
desde el tipo `RackEmbedDocument`, así I-11 **no** toca `RackEnvelopeRestamp` ni el despacho por `Kind` de I-10.
El **quinto** DTO potencial —`RackFrameProjectDocument` (biblioteca de cabecera desnuda por
`RackFrameProjectStore`)— queda **excluido por decisión aprobada del dueño** (deuda registrada, no cancelada). El
dueño **aprobó la matriz manual en AutoCAD 2025** (incluidos los escenarios B5/B6/S7) y la **owner-validation**;
la rama se integra por `git merge --no-ff` en esta sesión.

**I-14** (`architecture/ui-controls`) abre la **pista C de UI** con cinco controles WPF reutilizables en
`src/RackCad.UI/Controls/`, cada uno con su lógica pura separada de la vista: `SelectionMatrix`
(+`SelectionMatrixModel`, rejilla de casillas con celdas apagadas y actualización por celda **sin rebuild** por
clic), `NumericField` (+`NumericFieldValidation`, entrada localizada sobre `LocalizedNumberParser` con rango y
opcional→auto, que **preserva la procedencia del `BorderBrush` del consumidor** —valor local o binding— en la
transición válido→error→válido), `CatalogCombo` (+`CatalogComboSelection`, sobre `CatalogOption`/
`UiSupport.ToOptions`, con sentinela "(auto)"), `PreviewCanvas` (+`PreviewProjection` + `PreviewPalette`:
proyección mundo→lienzo y paleta congelada **compartidas**, cerrando el hueco que dejaba `PreviewCanvasPainter`) y
la base `RackDialogWindow` (chrome compartido, barra Aceptar/Cancelar, estado). Crea además `tests/RackCad.UI.Tests`
(`net8.0-windows`, runner STA propio **sin dependencias nuevas**) con **85 pruebas** y un **job de CI dedicado**
(`ui-tests`). Es un cambio **confinado a la capa UI**: **no** migra ninguna ventana existente (patrón strangler),
**no** referencia AutoCAD ni el Plugin, y **no** cambia geometría, BOM, persistencia ni el dibujo. Por eso **no**
requiere validación en AutoCAD (`requires_autocad: false`) ni owner-validation; la adopción de los controles la
harán I-15/I-20/I-21/I-22. La rama se integra por `git merge --no-ff` en esta sesión.

**I-12** (`refactor/versionado`) entrega **versionado real** y empaquetado reproducible, **sin cambio de
comportamiento de producto**. Centraliza en `Directory.Build.props` una **versión única** (`RackCadVersion`),
`LangVersion`, `Nullable` y determinismo, más las series de AutoCAD (`RackCadAutoCADSeriesMin`/`Max`); estampa el
**SHA de git** reproducible en `InformationalVersion` (con fallback definido cuando no hay git). El manifiesto del
Autoloader `PackageContents.xml` se **genera** desde una plantilla con la versión y las series (nada duplicado a
mano) y el bundle se arma por **`dotnet publish`** (target `AfterTargets="Publish"`), con `deploy/build-bundle.ps1`
(publish + verificación) y `deploy/verify-bundle.ps1` **fail-closed**: allowlist recursiva, comparación por SHA-256
de los cuatro DLL contra el publish y de los catálogos contra `assets/catalogs`, versión/series del manifiesto y
**cero DLL Autodesk** (ADR-0003 intacto), con su harness `deploy/test-verify-bundle.ps1`. `install-bundle.ps1 -Build`
usa el flujo canónico verificado y **rechaza** `-Build`+`-SourceBundlePath`; la guarda de CI publica y ejecuta
`verify-bundle.ps1` + el harness (**sin tocar** `ci.yml` ni `RackCad.sln`). Documenta **ADR-0004** (una sola serie de
AutoCAD a la vez, hoy `SeriesMin = SeriesMax = R25.0` —solo AutoCAD 2025—, recompilación anual), **aceptado por el
dueño**. Como I-14 ya estaba integrada, el rebase eliminó de `tests/RackCad.UI.Tests/RackCad.UI.Tests.csproj` el
`LangVersion`/`Nullable` duplicados (ahora heredados). El dueño **aprobó la validación manual de autocarga en
AutoCAD 2025** (bundle autoloaded sin `NETLOAD`, `RACKCAD` PASS; ver §5 y `docs/initiatives/I-12-autocad-validation.md`).
La rama se integra por `git merge --no-ff` en esta sesión.

**I-19** (`feature/validador-catalogos`) entrega un **validador de catálogos puro** en
`RackCad.Application.Catalogs.Validation`, **sin cambio de comportamiento de producto**. Reúne en **un
diagnóstico único** con severidades cinco categorías —ids duplicados, referencias/relaciones inválidas,
bloques/vistas faltantes, filas descartadas por rol (antes silenciosas) y el **manifiesto esperado** de
`blocks-library.dwg` (lista de bloques + parámetros dinámicos reales + huella SHA-256, con comparación de
versión/huella)— más un **modo estricto** para despliegues. Los nombres de parámetro viven en una **fuente única
de dominio** (`SeccionRoles`, `CatalogBlockParameters` sobre `SelectiveRackDefaults`/`SelectiveSafetyDefaults`) que
consumen el proveedor, los productores y el validador; una **guardia por igualdad exacta** cruza, por
`PieceId+View+BlockName`, lo que escriben los builders reales de las **13 familias** contra `ExpectedParameters` y
el manifiesto (ni de menos ni de más), con matriz de cobertura bidireccional. Sobre el catálogo distribuido
reporta el **baseline aprobado por el dueño**: 1 error `DUPLICATE_ID` (`TROQUEL_TOPE`, hallazgo pre-existente que
**no** corrige) y 2 advertencias `UNRESOLVED_BLOCK_PIECE` (`TARIMA_GENERICA`); huella esperada `1a31c1a9…`.
(El error se corrigió el 2026-12-30, H05: hoy el estado conocido es de 0 errores y las mismas 2 advertencias.)
**No** toca catálogos, DWG, geometría, BOM, persistencia ni reglas de producto (el código nunca abre el DWG).
AutoCAD **no requerido** (`requires_autocad: false`); **owner-validation aprobada**. Rebasada sobre `main` vigente
(`e2057d7`, tras I-14 e I-12), reconciliando sólo la entrada de `docs/initiatives/README.md`. La rama se integra
por `git merge --no-ff` en esta sesión.

**I-15** (`architecture/editor-shell`) cierra el **Editor Shell** de la pista C de UI y **adopta** su
infraestructura en las ventanas reales, **sin cambio de comportamiento observable**. Crea en
`src/RackCad.UI/Editor/` una `RackEditorSession<TDesign,TSystem>` (catálogo, identidad GUID+nombre
`RackEditorIdentity`, recomputación coalescida `RecomputeGate`/`RecomputeDebouncer` y el contrato de
inserción/actualización), la jerarquía `RackInsertionRequest` por `Kind`, y un registro **explícito sin
reflexión** `IRackEditorModule`+`EditorModuleRegistry` (mismo patrón que el `SystemRegistry` de I-08). El
**menú principal** y la **biblioteca** consumen ese registro en lugar de las ~19 propiedades de payload y
los cinco handlers por sistema (mata el crecimiento O(N) de `RackMainMenuWindow`, hallazgos E3/E5/U1); el
único consumidor del payload en el Plugin (`RackMenuCommands.RackCad`) lee un `RackInsertionRequest` y
despacha por `Kind` a los **mismos** `Draw*`. Las **cuatro ventanas ricas** (selectivo, dinámico, cama,
cabecera) **adoptan** el shell para esas cuatro capacidades —sus props públicas pasan a getters sobre la
sesión— eliminando la duplicación real vigente (idiom de GUID ×3, la clase `RecomputeDeferral`, el
debounce de la cabecera y el bloque de flags de `RequestDraw` ×3); el larguero, sin identidad ni
inserción, no adopta. El **estado propio** de cada editor (matriz por fondo y `BuildSystem` del selectivo,
`Recompose`/módulos del dinámico) **queda reservado para I-20/I-21**. **No** cambia geometría, BOM, GUID,
edición multivista, persistencia (I-11 intacto: los `*SourceProjectToInsert`/`*SourceDocumentToInsert` se
transportan tal cual), formatos ni la UI/etiquetas/orden del menú (`RackMainMenuWindow.xaml`
byte-idéntico a `main`). El dueño **aprobó la validación manual en AutoCAD** (menú, biblioteca, comandos
directos `RACKSELECTIVO`/`RACKDINAMICO`/`RACKCAMA` y `RACKEDITAR` round-trip con el mismo GUID) y la
**owner-validation** de comportamiento y apariencia. Rebasada sobre `main` vigente (`646614d`, Merge I-19
sobre I-12), reconciliando `docs/initiatives/README.md` (conflicto manual único, preservando I-14/I-19),
los dos `.csproj` (el `LangVersion`/`Nullable` centralizados por I-12 heredados **+** `InternalsVisibleTo`
y la copia de catálogos de I-15) y `docs/ideas-futuras.md`, **sin** incorporar código funcional de I-19.
La rama se integra por `git merge --no-ff` en esta sesión.

**I-21** (`refactor/dynamic-editor-state`) cierra la **extracción del estado del editor dinámico** a
`RackCad.Application`, **sin cambio de comportamiento observable**. Mueve a
`src/RackCad.Application/Systems/` lo que era code-behind privado de `RackDynamicSystemWindow`:
`DynamicEditorCell`/`DynamicEditorFront`/`DynamicEditorValues` (filas/celdas y buffer de edición),
`DynamicFrontMatrix` (la matriz frente×nivel **y la selección** con todas sus mutaciones —alta/baja de
frentes, ajuste, toggle, commit, aplicar por alcance vía `DynamicRackCellScopeResolver`, snapshot/rollback,
refresco/restauración desde el sistema resuelto y la proyección a `DynamicRackFrontDesign`—),
`DynamicEditorSafety` (la regla «dibuja» y la copia de selecciones) y
`DynamicAnnotationOptions`+`DynamicEditorDesignAssembler` (la **recomputación y construcción del diseño**:
`MustRebuild`, `Snapshot`/`RestoreHeaderFondos`, `UpdateHeaderHeightInPlace`, `BuildDesign`, componiendo el
builder y el resolver existentes sin duplicar geometría). La ventana queda **coordinando controles, eventos,
render y diálogo** sobre el Editor Shell (I-15); `Recompose` conserva su orquestación y el code-behind baja
de ~3,339 a ~2,838 líneas. **No** cambia geometría, planes, BOM, GUID, nombre, `Section`, edición
multivista, persistencia I-11, metadatos desconocidos, fallbacks legacy, cabeceras legacy ni la cama
integrada; el XAML es idéntico. El dueño **aprobó la validación manual en AutoCAD** (matriz, selecciones y
aplicación por alcance; cabeceras calculadas y personalizadas; seguridad/IN-OUT/intermedios; previews y
vistas vinculadas; geometría/BOM; biblioteca/legacy/round-trip; actualización en sitio con el mismo GUID) y
la **owner-validation**. `origin/main` **no avanzó** desde `bfda406` (Merge I-15): **sin rebase**; la rama se
integra por `git merge --no-ff` en esta sesión.

**I-20** (`refactor/selective-editor-state`) entrega el **primer eslabón de la extracción de estado por
editor** de la pista C de UI (hallazgos U1/U3), **sin cambio de comportamiento observable**. Extrae el
**estado propio** del editor selectivo —hoy en campos privados de `RackSelectiveWindow` (~2,452 líneas,
archivo caliente)— a clases **puras y testeables** de `RackCad.Application.Systems`: `SelectiveEditorState`
(dueño de la matriz de trabajo, las matrices por fondo, la selección y las cabeceras/peraltes por poste, con
las operaciones `InitMatrix`, snapshot/restore, save/load fondo, `CloneAligned`, `ResizeBays`, add/remove
nivel, `ClampSelection`, `ApplyScope`, `MaxFrenteCount`, `SyncPostCabeceras`, `BuildBayDesigns`,
`FondoMatrixFromDesignBays` y `BuildDesign`), más `SelectiveEditorCell`/`SelectiveEditorFondoMatrix`
(equivalentes verbatim de los anidados `Cell`/`FondoMatrix`), `SelectiveApplyScope` y `SelectiveDesignInputs`
(el contrato de entradas escalares que la ventana lee de sus controles). La ventana **observa** ese estado
(propiedades de acceso) y **delega** las operaciones; conserva el pintado (matriz + previews), el editor de
celda, los eventos, la recomputación coalescida (shell I-15), la orquestación de carga y el resolve/preview
ligado al catálogo (`BuildSystem`). La **superficie pública que consume el Plugin** (`InsertRequested`,
`SystemToInsert`, `DesignToInsert`, `RackId`, `RackName`, `InsertView`, `UpdateOnly`, `SetDimensionStyles`,
`LoadExisting`, `LoadForNew`, `Session`) **no cambia**. **No** cambia geometría, BOM, GUID, inserción/
actualización, persistencia ni metadatos **I-11**, catálogos, compatibilidad legacy ni round-trip; la
equivalencia queda fijada por una **caracterización STA** que verifica que `load→build` produce el **mismo
dibujo resuelto** (frontal por fondo + planta + cortes laterales + altura) antes y después del refactor.
**No** implementa I-22 (colocación de seguridad; orden fijo, I-20 primero), **no** toca el editor **dinámico**
(I-21) ni la asimetría vigente de estilos de cota. Alineado con `ARCHITECTURE.md` §7.1/§7.3 ("estado de editor
puro + vista WPF"; "el estado del editor se extrae a Application"). El dueño **aprobó la validación manual en
AutoCAD** y la **owner-validation** sin observaciones sobre la punta de implementación `0f43087`. **Rebasada
sobre `main` vigente (`2a30fef`, Merge I-21)** reconciliando sólo la documentación compartida (HANDOFF,
ROADMAP e índice de iniciativas); I-21 sólo toca el editor **dinámico**, no el selectivo, por lo que la
validación se conserva. La rama se integra por `git merge --no-ff` en esta sesión.

**I-05** (`feature/guardrail-unidades`) añade una **guardia de unidades** visible y **NO bloqueante** en el
límite de AutoCAD (hallazgo D4 de la auditoría; **ADR-0005 aceptado**), **sin cambio de comportamiento de
producto** salvo el aviso nuevo. `RackUnitsGuard` (en `RackCad.Plugin`, **único que lee `INSUNITS`**) mapea el
`UnitsValue` del `Database` activo a la categoría neutral `DrawingUnits` y delega la decisión en la política
**pura** `DrawingUnitsAdvisory` de `RackCad.Application` (sin dependencia de AutoCAD): si el dibujo **no** está
en pulgadas —incluido `unitless`— escribe **una** advertencia en la línea de comandos **antes de la primera
modificación del DWG**. **No** convierte, reescala ni reinterpreta geometría: RackCad sigue dibujando en
pulgadas (la conversión real queda **diferida** a una iniciativa futura, ADR-0005). Cableada **una vez por
operación** (sin repetir por alias ni por vista/bloque) en las rutas de inserción: menú `RACKCAD`,
`RACKSELECTIVO`, `RACKSISTEMADINAMICO`, `QUICKCAMA`, `RACKCABECERA`, `QUICKCABECERA`; en `RACKEDITAR` avisa
**solo al insertar una vista nueva** (`!UpdateOnly`, antes del primer `RedrawInPlace`), **no** en una
actualización pura; y `RACKLAYOUT`/`RACKRELLENAR` (con sus alias) avisan antes de sus prompts. `RACKDUPLICAR`
queda fuera (clona geometría ya dibujada a la misma escala). El cableado se fija con **source-guards** (leen el
`.cs` del Plugin como texto, sin cargar AutoCAD) y la decisión pura con pruebas. El dueño **aceptó ADR-0005** y
**aprobó la validación en AutoCAD 2025** y la owner-validation. La rama se integra por `git merge --no-ff` en
esta sesión.

**I-24** (`refactor/ui-tests-editores`) cierra la **pista de UI** con **pruebas de editores** en
`tests/RackCad.UI.Tests` (hallazgo U3), **sin cambio de comportamiento**: es una iniciativa de pruebas más un
**único seam interno** de prueba. Añade **29 pruebas** (139→168 UI): el `RackFrameConfiguratorViewModel` —antes
**sin ninguna prueba**— (mutaciones estructurales altas/bajas/división/combinación de horizontales, recomputación
síncrona del modelo físico, arreglos de bracing, selección múltiple, BOM, persistencia round-trip, rutas negativas
deterministas); la **adopción del estado dinámico** (I-21) por `RackDynamicSystemWindow`, caracterizada por
**punto fijo del doble build** con una **firma COMPLETA del dibujo** —todos los cortes laterales (con su índice) +
frontal de salida + frontal de entrada + planta, por instancia, **incluidas anotaciones y cotas** (`Text`/
`DimensionOffset`/`DimensionStyleName`), normalizando el `Name` del sistema resuelto antes de comparar— sobre un
diseño **no default** con valores por celda/larguero y opciones de anotación verificados en round-trip; y la
**identidad/inserción/actualización round-trip** de las ventanas **selectiva** y de **cama**. Las pruebas de
inserción/actualización recorren los **handlers WPF reales** (Click real vía `RaiseEvent(ButtonBase.ClickEvent)`
sobre los botones de la ventana, **no** `session.RequestInsert/RequestUpdate` directo), verificando
identidad/nombre/vista/sección/`UpdateOnly`, el **tipo concreto** de `InsertionRequest`, la **correspondencia
estricta** del payload (la firma del dibujo construida desde `request.Design` —resolviéndolo y normalizando el
nombre— iguala la construida desde `request.System`) y la metadata de origen **I-11**. El **único cambio de
producción** es el seam interno `RackDynamicSystemWindow.BuildDesignForTest` (reenvía al `Recompose` privado
existente, **sin reglas nuevas**, no usado en producción; +10 líneas). **No** cambia XAML, geometría, BOM,
persistencia, handlers, Draw Services, catálogos, bloques ni reglas de producto; por eso **no** requiere
validación en AutoCAD (`requires_autocad: false`) ni owner-validation (`requires_owner_validation: false`).
**Rebasada sobre `main` vigente (`a50c4ec`, Merge I-05)** reconciliando **sólo** el índice de iniciativas
(`docs/initiatives/README.md`: se conservan íntegras las entradas de I-05 e I-24). La rama se integra por
`git merge --no-ff` en esta sesión.

**I-22** (`refactor/safety-placement`) salda los hallazgos **E6** y **E7** de la auditoría 2026-07 sobre la
**seguridad del selectivo**, **sin cambio de comportamiento observable** (fijado por caracterización **golden**:
multiset de instancias Safety/Tope/Separator/Pallet en frontal/lateral/planta + el BOM de seguridad, en 7
escenarios que incluyen medio frente y cuádruple profundidad). Cuatro entregas: (1) **servicios/planes puros de
colocación por familia parametrizados por vista** —`SelectiveTopePlan` (topes físicos por spot + su resultado
**frontal** propio `BuildFrontal`), `SelectiveTarimaPlacement`, `SelectiveSeparadorPlan`, y la unificación del
consumo de `SelectiveParrillaPlan` (`Cells`/`DeckCells`)— con los builders frontal/lateral/planta y el BOM como
**orquestadores** (mueren las travesías duplicadas por vista `TallyByTramo`/`ParrillaExistsAt` y las fórmulas
copiadas de subida-y-snap); la regla de cada familia vive en **un solo sitio**. (2) **Descomposición por subtipo**:
`SelectiveSafetySelection` compone `SelectiveTopeConfig`/`SelectiveDesviadorConfig`/`SelectiveParrillaConfig`/
`SelectiveDefensaConfig`/`SelectiveGuiaConfig` (cada una con `DeepCopy` propio; las propiedades planas se conservan
como accesos delegados), y la persistencia mapea con **DTO reales por familia** (`SafetySelectionDocuments.cs`,
`From`/`ToDomain`/`WriteInto`/`ReadFrom`) que **aplanan/desaplanan** contra el `SafetySelectionDocument` **plano**
—el formato de alambre queda **byte-idéntico** (compartido con la ruta dinámica), sin JSON anidado ni convertidores,
con fallback legacy y round-trip por subtipo. (3) **Paso de troquel único**: los 5 sitios que hardcodeaban `2.0`
como snap referencian `SelectiveRackDefaults.TroquelPaso` (mismo valor, mismo resultado). (4) **Adopción de
`SelectionMatrix`** (I-14) con soporte de **celda ausente** (rejillas dentadas; `CellCount` cuenta solo presentes,
`Toggle` sobre ausente no reporta cambio) por las rejillas **tope/desviador/guía-entrada**, conservando idénticos
contenido, cabeceras, orden, off-cells y controles auxiliares. El **frontal de tope** conserva su naturaleza
esquemática por frente: `BuildFrontal` resuelve su intención pura (celdas activas, niveles, tramos cargados,
offsets, longitud+allowance, Y fuente del snap) como un resultado **distinto** de los spots físicos —no los
proyecta, para no duplicar en pares por fondo—, y `AddTopes` solo proyecta la vista. **No** cambia geometría,
planes, BOM, GUID, identidad, inserción/actualización, persistencia ni metadatos **I-11**, catálogos, nombres de
bloque, mensajes, selección, defaults, interacción visible ni comportamiento multivista; **fuera de alcance** I-25
(guardas traseras), Push Back/I-18, el editor **dinámico**, el rediseño visual y las reglas de producto (parrilla
con contador por celda y defensa por poste **no** se fuerzan a matriz plana). Alineada con `ARCHITECTURE.md`
§7.3-7.4 (servicios de colocación por familia/vista; configuraciones de seguridad por subtipo con DTO propio).
**Rebasada dos veces sobre el trunk vigente** (`9a895e4`→`a50c4ec` Merge I-05→`27ffdf3` Merge I-24) reconciliando
**sólo** documentación compartida (índice de iniciativas; `ideas-futuras` auto-fusionado); I-05 e I-24 tocan código
**disjunto** de I-22. El dueño **aprobó la validación en AutoCAD 2025 y la owner-validation sin observaciones**
(§2 y §5). La rama se integra por `git merge --no-ff` en esta sesión.

**I-17** (`refactor/clon-unico-cabecera`) unifica las **tres** implementaciones de deep-clone de
`RackFrameConfiguration` (hallazgo **U4** de la auditoría: una manual + dos por serialización, la manual
desincronizada con cada campo nuevo) en **un solo** `RackFrameProjectStore.DeepCopy` —el round-trip del store de
serialización— que el **dinámico** (`RackDynamicSystemWindow.Clone`), el **selectivo**
(`RackSelectiveWindow.CloneCabecera`) y el **configurador** (`RackFrameConfiguratorViewModel`) consumen; se
elimina el clon manual campo-por-campo del configurador (`CopyConfiguration` + 7 ayudantes) y sus dos rutas
reasignan `Configuration`. El clon es **completo**: el modelo **persistido** por el documento, el **derivado**
(`Members`, elevaciones, miembros por panel) reconstruido en la carga por `RefreshPhysicalModel`, y las
**excepciones runtime** (`FrameExceptionOverride`) —que el documento **no** persiste ni `RefreshPhysicalModel`
reconstruye— **reanexadas dentro del propio `DeepCopy`** (con `CloneException`), **sin** tocar el DTO, el formato
de alambre ni `Save`/`Load`. **No** cambia dibujo, geometría, BOM, GUID, persistencia física, DTO, catálogos, los
stores de **I-03** ni la UI: el diseño clonado es **idéntico**, fijado por comparación **profunda** del grafo
(modelo persistido, derivado **miembro-a-miembro** y excepciones), una **guarda por reflexión** que obliga a
clasificar toda propiedad futura de `RackFrameConfiguration` como persistida/derivada/runtime-preservada, y una
**regresión de I-11** que prueba la preservación de `ExtensionData` al clonar la cabecera vía
`WithSourceMetadataFrom`. Por eso **no** requiere validación en AutoCAD (`requires_autocad: false`) ni
owner-validation (`requires_owner_validation: false`; AUTOMATION_PLAN I-17 = no|no|no). `origin/main` **no
avanzó** desde la base `f674bd4`: **sin rebase**; I-03 (`refactor/fallos-silenciosos`) sigue activa en su worktree
pero **no** integrada (sin conflicto en `RackFrameProjectStore.cs`, cuyo cambio de I-17 es aditivo). La rama se
integra por `git merge --no-ff` en esta sesión.

**I-03** (`refactor/fallos-silenciosos`) salda los hallazgos **P1** y **D2** de la auditoría 2026-07 (fallos
silenciosos), **sin cambio de comportamiento funcional** (cambio **aditivo**: añade un rastro, no altera el
flujo). Un **logger mínimo** best-effort en `RackCad.Application.Diagnostics` (`RackLog` fachada +
`RackDiagnosticsLog` escritor + `RackLogFormatter` puro) escribe a `%AppData%\RackCad\logs` (nunca lanza,
thread-safe); `Report()` del Plugin registra la excepción completa **con stack** conservando idéntico su mensaje
de línea de comandos (cubriendo de paso todos los `catch (ex) => Report(ex)`); los **14 `catch`** antes
silenciosos del Plugin y `RackCatalogLoader` (fallo de carga + aviso de catálogo vacío) registran y siguen
tragando igual. Las escrituras de los **4 stores** (`RackProjectStore`, `RackFrameProjectStore`,
`UserTemplateStore`, `UserSettingsStore`) pasan por un helper de **escritura atómica** (`AtomicFile`: temp +
`File.Replace`/`Move`, sin crear el directorio destino, conservando la precondición de cada store). La carga de
los stores best-effort (`UserSettingsStore`/`UserTemplateStore`) **distingue por la excepción** un archivo
ausente (`FileNotFoundException`/`DirectoryNotFoundException` → default silencioso) de uno ilegible
(`JsonException` → cuarentena `.bad` + log; cualquier otro fallo de lectura → log sin cuarentena), y `CorruptFile`
registra también el **fallo secundario** al mover el `.bad`. **Preserva I-11** (versiones, metadata, geometría,
BOM, GUID, formatos, fallback legacy y la clave del Xrecord) y deja idénticos comandos, alias y mensajes visibles;
**no** toca catálogos, `deploy/`, `.sln` ni el `.csproj` del Plugin (solo añade `InternalsVisibleTo(RackCad.Tests)`
en el de Application). **No requiere validación en AutoCAD** (`requires_autocad: false`; ROADMAP no la marca con
✋) ni owner-validation. La rama se integra por `git merge --no-ff` en esta sesión.

I-07 (`docs/adr-retroactivos`) queda **integrada** el **2026-07-22**. Retro-documenta las trece
decisiones que la antigua §7 conservaba temporalmente como **ADR-0006 a ADR-0018** (una por decisión):
renumeró a 0006-0012 los siete ADRs ya redactados —tras el rebase, porque `main` ocupó 0003-0005— y
añadió 0013-0018. El dueño los **aceptó** el 2026-07-22 («Sí, apruebo»; registro en
`docs/automation/decisions/I-07.md`), sin modificarlos y conservando las limitaciones sobre fecha,
decisores y evidencia originales. Es **solo documentación**: no cambia producto, catálogos, pruebas ni
build; su cierre retira esas decisiones de HANDOFF §7 (ahora viven en `docs/adr/`).

**I-30** (`architecture/editor-visual-shell`, Fase 5) queda **integrada** el **2026-07-24**. Funda el
**shell visual común de editores** en `src/RackCad.UI/Shell/` y **migra realmente `RackDynamicSystemWindow`**
al shell, **sin cambio de dibujo, BOM, GUID ni persistencia**. El shell `RackEditorVisualShell` es un
**control lookless con plantilla** (`Themes/Generic.xaml` + `[ThemeInfo]`), **no** un `UserControl` ni una
clase base de `Window`: esto permite que un editor inyecte contenido con `x:Name` en los slots sin el error
`MC3093` de ámbito de nombres (un `UserControl` lo prohíbe). Expone nueve slots de contenido como
Dependency Properties (`SidebarHeader` neutral/opcional, `SidePanelContent` con scroll, `MatrixContent`
opcional que colapsa dejando al preview llenar, `PreviewContent`, `StatusContent` fuera del scroll, y las
cuatro categorías neutrales de acción `Leading/Secondary/Primary/Trailing`), con `EditorStatusPresenter`
(severidades info/success/warning/error, **coloreadas por los tokens `ShellStatus*Brush`** vía
`ShellResources.Require` que **falla ruidosamente** ante un token ausente/mal tipado), `EditorActionBar`
(WrapPanel que nunca recorta) y `EditorActions.Button` (estilos habilitado/deshabilitado + motivo por
tooltip). Los **tokens con nombre** de `Themes/AppStyles.xaml` (tamaño/color/tipografía/espaciado) son la
**única fuente** del contrato visual; la ventana consume el tamaño común vía el **estilo compartido
`EditorShellWindowStyle`** (`Width/Height/MinWidth/MinHeight/Background/FontFamily/FontSize` por
`DynamicResource`), eliminando los tamaños hardcoded y el bypass `MinWidth/MinHeight=0`. `ShellMinHeight`
es **672** (no 640): la ventana MOSTRADA al mínimo pierde el marco no-cliente (~39 DIP) y a 640 el cliente
(~601) dejaba solo ~4 px sobre el status; 672 da ~633 de cliente y ~36 px de margen, así el mínimo acomoda
sidebar/matriz/preview/status/action bar **sin solape ni recorte** y el `ClipToBounds` del work-area queda
como pura defensa. La ventana **conserva exactamente** sus 63 `x:Name`, handlers, parsing, `LostFocus`,
selección/multiselección, recomputación, preview (el `Canvas` se aloja tal cual; **no** se adopta el control
`PreviewCanvas`, sin prueba de equivalencia), vistas, inserción, actualización, BOM, GUID y persistencia; el
`.cs` de la ventana **no cambia** en la migración de tamaño. El shell es **agnóstico a `RackSystemKind`** y
no admite ramas por sistema. **Fuera de alcance y sin tocar**: `RackSelectiveWindow` (**es I-31**),
`feature/push-back` (**solo lectura**, intacta `b2d9e9d`), cama/configurador/larguero, geometría, resolvers,
BOM, persistencia, catálogos, handlers y Plugin. **ADR-0019** (shell por composición y slots) **aceptado por
el Owner**. Rebase final **no** necesario (`origin/main` no avanzó desde `8a1bce5`). El Owner **validó en
AutoCAD 2025 los 12 puntos** (§2). La rama se integra por `git merge --no-ff` en esta sesión. **Handoff
obligatorio: I-31 (Selectivo al shell) → reanudación de I-18 (Push Back).**

**I-31** (`refactor/selective-visual-shell`, Fase 5) queda **integrada** el **2026-07-24** (merge
`--no-ff` `ad0ea1f`; base `origin/main` = `40a2c8e`, **sin rebase**). Migra **`RackSelectiveWindow`** al
**shell visual común** (`RackEditorVisualShell`, I-30) por composición y slots —`SidePanelContent`/
`MatrixContent` (con el selector de fondo)/`PreviewContent`/`StatusContent` + categorías neutrales
`Leading` (Actualizar) / `Secondary` (Lista de materiales + Guardar en biblioteca) / `Primary`
(Insertar frontal/lateral/planta) / `Trailing` (Cerrar)— y consume el contrato de tamaño común
`EditorShellWindowStyle`, **sin cambio de dibujo, BOM, GUID, persistencia, handlers ni comportamiento**.
Es una **adaptación exclusivamente XAML**: `RackSelectiveWindow.xaml.cs` es **byte-idéntico a
`origin/main`**; se conservan los **45 `x:Name`**, los 31 handlers, todos los Content/ToolTip/Text (diff
vacío), la **selección de una sola celda + alcance** Celda/Nivel/Frente/Todas (`main` **no** implementa
multiselección en la matriz principal del selectivo y I-31 **no** la agrega —discrepancia con el
Dinámico registrada como decisión consciente—), el selector y matrices por fondo, el editor de celda,
cabeceras/peraltes por poste, seguridad, previews frontal/lateral, inserción frontal/lateral/planta,
actualización en sitio, BOM, biblioteca, metadata I-11, round-trip y los estados habilitado/
deshabilitado con motivo + `ToolTipService.ShowOnDisabled`. Elimina la segunda composición exterior
propia (grid 2×3, panel de 342 px con scroll propio, disposición independiente de matriz/preview/status,
barra inferior). Añade `SelectiveShellMigrationTests` (19 pruebas) y amplía `EditorWindowTestSupport`
para localizar por contenido los botones **sin `x:Name`** en los slots del shell (aditivo). Cubierta por
**ADR-0019** (ya aceptado); no requirió decisión nueva. El Owner **validó en AutoCAD 2025 los 12
puntos** sobre el DLL Debug del SHA `b638653` (`1.0.0+b638653…`) **sin observaciones** (§2). Segundo
eslabón de la secuencia **I-30 → I-31 → reanudación de I-18**; `feature/push-back` (`b2d9e9d`) permanece
**intacta**. **Handoff obligatorio: reanudación de I-18** (rebasar `feature/push-back` sobre el nuevo
`origin/main` y migrar `RackPushBackSystemWindow` al shell, en su propio chat/worktree).

**I-36D** (`feature/perfiles-aisc-s`, Fase 6) queda **integrada** el **2026-07-28** y es la iniciativa
separada que I-36B dejó escrita como **requisito futuro obligatorio**. Incorpora las **28 filas**
`Type = S` de la AISC Shapes Database v16.0 —las que I-36A dejó fuera, **contadas y declaradas**, nunca
perdidas— como **familia propia**: token estable `S`, id `AISC-S-S10X25_4` (el punto de la designación
normaliza a `_` por ADR-0021, ya aceptado; el EDI conserva su punto en su propio campo),
`SSectionDimensions` como **tipo propio y no alias de `WSectionDimensions`**, `structural-sections-s.csv`
generado y catálogo total **1 011**. Los **cuatro CSV anteriores quedan byte-idénticos**, `secciones.csv`
intacto y `mapperVersion` sube a `I-36D.1` para que un catálogo del mapper anterior **falle ruidosamente**
en vez de cargar con una familia ausente.

Lo que la obliga está **medido contra el libro, no citado**: la fuente **no publica la pendiente del
patín ni ningún radio explícito**, ni para S ni para ninguna familia —el único encabezado con `tan` es
`tan(α)`, que es de ángulos simples y está vacío en S; `kdes`, `kdet`, `k1` y `T` son **distancias al pie
del filete** y el Readme nunca las llama radios—. Y una S sin pendiente **se lee como una W**: a
diferencia de los canales C, donde la aproximación pierde detalle, aquí perdería la **familia**. Por eso
**ADR-0023** separa dos autoridades: la **tabulada** es AISC y conserva identidad, dimensiones, `A`, peso,
propiedades y centroide —copiados, **jamás recalculados desde el contorno**—; la **visual derivada** es
RackCad y cubre sólo la pendiente `1:6`, la lectura de `tf` como espesor medio del vuelo libre *dentro de
la representación*, el radio visual del filete y la punta aguda. La autoridad viaja en un eje
**ortogonal** a `SectionFidelity`, que **no cambia**: `TabulatedConstrained` para W, HSS, C y L;
`VisualDerived` para S en los dos niveles de detalle.

La regla es **constante para las 28** —sin ajuste por designación y sin ajuste para igualar `A`— y
**degenera exactamente** en la de ADR-0022 cuando la pendiente es cero (`r = kdes − tf`), así que S **no
bifurca** el modelo geométrico. El residuo de área (**+0,25 % a +2,59 %**, media +1,12 %, siempre
positivo) queda **diagnóstico**, con una prueba de banda que falla si alguien lo cierra ajustando la
regla. La **advertencia** —geometría visual derivada, aproximada, no garantizada por fabricante y **no
apta para CNC ni fabricación**— vive en el **tipo**: `StructuralSectionGeometry.Create` se niega a
construir una geometría `VisualDerived` sin su diagnóstico, el inspector la destaca y `RACKSECCION` la
imprime **sin condición**. **No nace ninguna segunda tubería**:
`StructuralSectionRepresentationPlan` sigue siendo la autoridad única que consumen igual el preview y
AutoCAD, y dos guardas de fuente prohíben que el adaptador reimplemente la pendiente o el filete.

**No toca** W, HSS, C ni L, `secciones.csv`, catálogos de sistemas, `blocks.csv`, `blocks-library.dwg`,
`deploy/`, `.github/`, `RackCad.sln` ni `RackCad.Domain`. `origin/main` **no avanzó** desde la base
`202e456`: **sin rebase**. El Owner **aprobó la validación manual en AutoCAD 2025 sin observaciones**
(veredicto `OWNER_APPROVED_ADR_0023`) sobre el SHA técnico `3ffe4df`, y **ADR-0023 pasó de `propuesto` a
`aceptado`**. La rama se integra por `git merge --no-ff` en esta sesión. **Siguiente iniciativa
habilitada: I-37 — Cantilever MVP**, que **no** se abrió aquí.

**I-37A es la primera subiniciativa de I-37 y está INTEGRADA en `main` desde el 2026-07-29.** Funda el
primer **miembro** de RackCad sobre el catálogo neutral de secciones: el subensamble **base–columna**,
puro en Domain y Application. **No dibuja nada** —sin vistas, preview, editor, persistencia de proyecto,
`RackSystemKind`, registros ni AutoCAD—, así que **no requirió NETLOAD ni validación manual**: lo que
entrega son contratos, y lo verificable de un contrato son sus invariantes y sus guardas.

Lo que decide, y que condiciona todo lo que Cantilever construya encima
([ADR-0024](adr/0024-fundacion-cantilever-base-columna.md), **aceptado**): el **diseño vive en Domain con
los ids de sección como texto** —`RackCad.Domain.csproj` no declara ninguna `ProjectReference`, así que no
puede ver `StructuralSectionId`, y el DTO guardaría texto igualmente porque el id tiene constructor privado
y ningún `JsonConverter`—; una **frontera única** de Application parsea, busca en el catálogo y aplica una
política de elegibilidad **inyectable por ids exactos**, sin lista blanca familia→rol (eso lo prohíbe
ADR-0020, y el catálogo sigue sin saber que Cantilever existe); el resultado se tipa por **naturaleza
física** —perfil del catálogo, placa, cartabón, troquel— con el rol como enum, de modo que añadir el brazo
sea un valor y no un `switch` por consumidor; **`PrismaticSectionInstance` es la única autoridad de
colocación** y sección, longitud, extremos y dirección son derivados sin campo de respaldo; y el patrón de
agujeros de la conexión tiene **una sola autoridad**, que consumen igual la placa posterior de la base y la
cara de la columna.

Dos detalles que cuesta caro equivocar. La **coincidencia de troqueles se prueba sobre un datum lógico**
—eje, las dos coordenadas que el eje no consume, y el diámetro— y **nunca** sobre centros 3D: los dos
agujeros de un tornillo están en superficies separadas por el espesor de una placa, así que sus centros
*deben* diferir, y compararlos solo funcionaría mientras alguien siguiera restando espesores en la prueba
(el precedente es PB-004). Y **toda cota exterior sale de `StructuralSectionGeometry.Bounds`**, nunca de
`d`, `bf`, `tw` ni `tf`: `Bounds` es la envolvente del contorno que se va a dibujar, mientras una dimensión
tabulada es un número nominal, y componer contra uno y dibujar el otro es cómo se producen placas que no
casan con su perfil. **49 guardas de fuente** lo comprueban, leyendo el fuente sin comentarios para que los
XML-doc puedan explicar *por qué* no se toca `bf`.

`NominalCutLength == Length` por definición y con prueba, y **no** está liberada para fabricación; el
**peso queda diferido** para toda la línea I-37. **No toca** I-36, los cinco sistemas vigentes, UI, Plugin,
`assets/`, `deploy/`, `.github/` ni `RackCad.sln`. **Siguen sin default aprobado** los dos offsets
obligatorios de troquel, que el resolver rechaza con `CANT_REQUIRED_PARAMETER_MISSING` si faltan.

**I-37B es la segunda subiniciativa de I-37 y está INTEGRADA en `main` desde el 2026-07-29.** Es la primera
que **consume** lo que I-37A dejó resuelto: funda el **brazo** como subensamble puro en Domain y
Application, y tampoco dibuja nada, así que **no requirió AutoCAD ni validación visual**.

Entrega el cuerpo del brazo como una **colección** de miembros con el arreglo como enum —no una subclase por
arreglo—, con los **tres arreglos desde el principio**: **perfil sencillo**, **canal doble encontrado** y
**canal doble espalda con espalda**. Los dos dobles son de la misma sección y quedan **en contacto**, con
separación cero que **no es un campo**: la posición sale de la orientación canónica que I-36 **documenta**
—dorso del alma a −X, patines abriendo a +X— leída de `ChannelSectionGeometryBuilder` y aplicada vía
`Bounds`, sin tocar una sola dimensión tabulada. La **pendiente** es `SlopeRisePer12`, única autoridad con
los grados derivados, y el **extremo libre sube en ambos lados** —simetría especular, no rotación de 180°—,
en `+Y` o en `−Y`.

La **conexión no crea retícula**: el brazo **selecciona** un conjunto contiguo de los troqueles regulares
que la columna ya resolvió, conserva sus **datums exactos** y **observa** su pitch, así que ninguna
constante de espaciado vive en su resolver. La **placa de conexión** abarca el ancho de la columna y crece
**hacia arriba** al pedir más filas; un perfil demasiado aperaltado para las suyas **se rechaza** en vez de
estirarla en silencio. La **placa final** es un solo tipo con dos modos —**tapa** y **tope**—, perpendicular
al eje inclinado, y el tope crece hacia arriba sin tocar el corte del perfil.

**El datum aprobado, y su aproximación.** La cara exterior de la placa de conexión es el **origen del plano
de corte** del cuerpo, y el eje centroidal arranca ahí. Con pendiente y corte a escuadra eso **no** es
quedar a ras: una zona del perfil **penetra visualmente** la placa y la opuesta deja **holgura**, y las dos
magnitudes **difieren** cuando la sección no es simétrica respecto a su origen. El resolver **reporta las
dos por separado** en un diagnóstico informativo; el modelo **declara** la imprecisión en vez de resolverla,
porque el **corte inclinado** y la **preparación de extremo** siguen fuera de alcance.
[ADR-0025](adr/0025-brazo-cantilever-cuerpo-compuesto-y-conexion.md) quedó **aceptado** con el veredicto
`OWNER_APPROVED_ADR_0025_WITH_CURRENT_DATUM`, que conserva ese datum **expresamente**.

Extiende los contratos de I-37A de forma **estrictamente aditiva** —tres valores de enum al final y unos
tokens— y su lógica queda **intacta**. **No toca** I-36, los cinco sistemas vigentes, UI, Plugin, `assets/`,
`deploy/`, `.github/` ni `RackCad.sln`, y **no registra ningún id de producción** ni familia nueva de
catálogo. **Sigue sin default aprobado** `MountingPlateVerticalEndOffset`, además de los dos offsets
heredados de I-37A. Siguen **diferidos** el perfil de brazo visible por omisión —será HSS, pero se fija
cuando exista editor— y el **PTR**, que **no** se equipara a HSS.

**I-37C es la tercera subiniciativa de I-37 y está INTEGRADA en `main` desde el 2026-07-29.** Es la primera
que **compone** en vez de fundar: toma la columna con su base (I-37A) y el brazo con su conexión (I-37B) y
produce una **estación** completa, pura en Domain y Application. Tampoco dibuja, así que **no requirió
AutoCAD ni validación visual**.

Una **góndola sencilla** tiene una columna, una base, una lista de niveles y un brazo por nivel, todos en el
mismo lado activo. Una **góndola doble** tiene **una sola columna física** y **una sola placa inferior**, con
**dos bases espejadas** y **dos brazos por nivel**; la base negativa se **deriva** reflejando la positiva
respecto al plano central, y resolver un segundo subensamble completo está prohibido porque produciría dos
columnas que luego habría que descartar a mano. Los **niveles se comparten** entre lados: un índice y una
elevación por nivel, y en doble **gobierna el lado más restrictivo**.

El **claro libre** se mide **cuerpo a cuerpo en el plano de conexión** —ni ejes, ni centros de troquel, ni
bordes de placa— y el ajuste es **obligatorio hacia arriba** a un **índice** de la retícula, nunca a una
elevación redondeada. Además, las placas de dos niveles no se traslapan y dos niveles no comparten agujero.
La **altura** es automática o manual, con `TopClearFactor` de default `1/3` y nunca menor; una manual
insuficiente **bloquea** con el faltante medido, sin recortar niveles, mover brazos ni reducir el claro.

**Y resolvió una circularidad real**: la altura decide cuántos troqueles existen, los troqueles deciden dónde
caen los niveles, y los niveles deciden la altura mínima. La rompió extrayendo
`CantileverColumnRegularPunchGrid` —que sólo necesita el patrón de conexión y **no** la altura— más una
costura sin altura en `CantileverColumnBaseResolver`. Sin altura provisional, sin columna enorme, sin bucle de
convergencia; y el **pase final se verifica** contra el layout previo y **falla cerrado** si difiere. La
retícula **acumula** en vez de multiplicar, por compatibilidad exacta con lo que I-37A enviaba —con un pitch
no diádico las dos formas difieren—, y su **dominio** es numérico y derivado de la precisión del `double`, no
un límite comercial.

Entrega también la **matriz pura** de brazos —un default más overrides de celda, con alcances celda/nivel/
estación y sus restauraciones, sin celda falsa en el lado inactivo, y persistiendo **sólo** lo que difiere por
comparación **estructural**— y el primer **BOM por componentes** de Cantilever: **un** componente
columna–base por estación (con una o dos bases) y cada **brazo** como componente atornillable agrupado por
**receta física**, con el lado fuera de su identidad. Los **troqueles no son piezas**: son parte de la
identidad de la placa que los lleva.

[ADR-0026](adr/0026-estacion-cantilever-niveles-altura-y-bom.md) quedó **aceptado**. **No toca** I-36, el
contrato compartido de BOM, UI, Plugin, `assets/`, `deploy/`, `.github/` ni `RackCad.sln`. **No añadió ningún
parámetro sin default**: los tres heredados siguen siendo entradas obligatorias. La continuación es
**I-37D**, la última subiniciativa del MVP.

## 2. Última validación real

**I-88 (2026-12-23) — OWNER VALIDATION APROBADA.** El Owner, en el chat: «Listo, funciona bien al parecer» y, a la pregunta de si se integraban las tres páginas, que las daba por validadas, «Integra las tres». La hizo con el DLL de
`87839f0a5`, sin detalle de los casos de las guías. El Candidato integrado es ese código con el `main` del día y dos pruebas de tiempo con más margen ([evidencia](automation/evidence/I-88-L03-evidence.md) §7).

**I-78, Lote 5 (2026-12-20) — OWNER VALIDATION APROBADA.** El Owner, en el chat: «Listo, funciona bien la versión preliminar, aún le falta mucho pero está usable, integra en main». La hizo con el DLL que se le
entregó, el del Candidato `c02652bc3` (SHA-256 `C5CCFEFE…80CAEFA7`), sin detalle de los 19 casos de la [guía](automation/decisions/I-78.md) §8.1. Lo aprobó
como versión preliminar: lo que pida después va en otro lote ([decisiones](automation/decisions/I-78.md) §8.3).

**I-81 (2026-12-20) — OWNER VALIDATION APROBADA.** El Owner, en el chat: «Funciona bien», sobre la [guía](automation/evidence/I-81-ov-guide.md) de diez casos y
sin detalle caso por caso. La hizo con el DLL de `68c665dd3`. El Candidato integrado une ese código con el `main` del día, que trae I-80 y el cálculo de Push
Back; el Owner dejó al autor decidir qué repetir, y la validación no se repitió ([decisiones](automation/decisions/I-81.md) §24).

**I-80 (2026-12-20) — OWNER VALIDATION APROBADA.** El Owner, en el chat: «Todo bien», sobre los ocho casos de la
[guía](automation/evidence/I-80-ov-guide.md) y sin detalle caso por caso. La hizo con el DLL de `07bbbbfe8`. El Candidato integrado une ese código con el `main`
del día, y el Owner aceptó esa validación sin repetirla ([decisiones](automation/decisions/I-80.md) §12). Un Candidato anterior no pasó: en su laptop,
«Maximizar» no llenaba la pantalla.

**I-74, Lotes 25 y 26 (2026-12-19) — OWNER VALIDATION APROBADA.** El Owner, en el chat: «Listo, funciona todo bien». La hizo con un solo DLL que une los dos
lotes, y no detalló los trece casos de la guía ni señaló ningún fallo ([evidencia del Lote 25](automation/evidence/I-74-L25-evidence.md) §4).

**I-78 (2026-12-18) — OWNER VALIDATION APROBADA.** El Owner, en el chat: «Quedó bien lo de los largueros». Vale para el DLL `699fa4b7d` (SHA-256
`354CDC9E…40B6DB`). No detalló los diez casos de la [guía](automation/decisions/I-78.md) §6. El Candidato integrado, `207ec33cf`, es ese código más el
`main` con el Lote 24 de I-74, que el Owner validó aparte, y un arreglo del nombre en las copias; no tuvo otra validación suya
([evidencia](automation/evidence/I-78-evidence.md) §4).

**I-74, Lote 24 (2026-12-18) — OWNER VALIDATION APROBADA.** El Owner, en el chat: «Listo, funciona bien». Vale para el Candidato `b0ac955da` y su DLL
(SHA-256 `956B9815…ABC3D`). No detalló los seis casos de la [guía](automation/evidence/I-74-L24-ov-guide.md) ni señaló ningún fallo. La sesión los hizo
antes en su AutoCAD, 6 de 6 ([decisiones](automation/decisions/I-74-L24.md) §7).

**I-74, Lotes 02 a 23, I-77, Lotes 1 a 3, y los dos arreglos (2026-12-17) — sin Owner Validation caso por caso; integrados por orden del
Owner.** El Owner probó el DLL combinado `acdd4225`, solo local, cuyo producto es idéntico al del Candidato `76312967`. Solo difieren los
documentos de I-77-L03.
- Aprobó la partida personalizada, el caso 35 de la guía única (I-77-L03): «Ya lo probé, funciona bien».
- Del resto dijo: «Probé algunos casos, pero como comentábamos, UI/UX la validé». Las variables en las plantillas no le satisfacen.
- Ordenó: «Es demasiado tiempo, mejor lo dejamos pendiente, integras en main y después abro otra iniciativa con ese arreglo».

Lo que la sesión probó en su AutoCAD está en el §8 de cada contrato. Detalle en la [evidencia](automation/evidence/I-74-I-77-integracion-evidence.md).

**I-75 e I-76 (2026-12-14) — OWNER VALIDATION «Todo pass», hecha con un DLL combinado.** El Owner pidió un solo DLL con todo lo
pendiente. La sesión de I-74 armó una copia combinada, solo local (`50e9b753`), con:
- I-74, Lotes 02 a 07;
- I-75 e I-76 hasta el Candidato `a0c0cae0`;
- el arreglo del Push Back.

El Owner recorrió los casos M-01 a M-10 y dijo «Todo pass». No hay dato de M-11, y aclaró que no revisó las variables. El DLL no es el
del SHA exacto: el Owner ordenó registrar ese resultado y después integrar. La sesión hizo además smoke propio de cada parte en su
AutoCAD, y aplicó las plantillas a una copia de un plano real de entrepiso (46 racks, 184 vistas). Detalle en la [evidencia](automation/evidence/I-76-evidence.md) §§1–5.

**I-74 (2026-12-09) — OWNER VALIDATION APROBADA para el Candidato final `f8ef8d45`, hecha con un DLL combinado.** A pedido del Owner, para validar
I-74 y el arreglo de Push Back en una sola sesión, la sesión fusionó en local `f8ef8d45` con `a3fd6fe1` (`a44b2557`, sin publicar; solo cambian los
17 archivos del arreglo, ninguno de I-74). El Owner validó OV-01..OV-07 con ese DLL y declaró «Todo se ve bien». Antes de validar supo que el DLL
no era el del SHA exacto, y ordenó integrar solo I-74 con esa validación. La sesión no hizo smoke. DLL, biblioteca y mediciones, en las
[decisiones](automation/decisions/I-74.md) §21 y la [evidencia](automation/evidence/I-74-evidence.md) §12.

**I-72 (2026-12-08) — OWNER VALIDATION APROBADA sobre el Candidato final `8be9134d`.** El Owner declaró en el chat que ya había hecho la validación
y que está bien, y ordenó integrar. La sesión no hizo smoke sobre ese SHA y no vio qué DLL cargó el Owner; su última prueba documentada fue con el
DLL de `d30623cb`, cuyo `src` y `assets` son iguales a los del Candidato. Los smokes técnicos de la sesión de las rondas anteriores, en la evidencia
§§44–65. Identidad del DLL, biblioteca y mediciones, en las [decisiones](automation/decisions/I-72.md) §50 y la
[evidencia](automation/evidence/I-72-evidence.md) §§69–70.

**I-73 (2026-12-08) — OWNER VALIDATION APROBADA sobre el Candidato final `48ed5f01`.** Por orden del Owner («Directo a owner validation») no hubo
smoke de la sesión en la última ronda: el Owner validó en AutoCAD el DLL Debug de `48ed5f01` (OV-1..OV-10 de la V4 §9, OV-3 según A-2) y declaró
«OV aprobada». En la ronda anterior, el smoke técnico de la sesión pasó OV-1..OV-10 sobre `c30c503d`, con el ratón y con el teclado (evidencia §10).
Identidad del DLL, biblioteca y mediciones, en las [decisiones](automation/decisions/I-73.md) §16-§17 y la [evidencia](automation/evidence/I-73-evidence.md)
§11.

**I-71 (2026-11-28) — OWNER VALIDATION APROBADA sobre el Candidato final.** El Ejecutor ejecutó en AutoCAD la ronda única OV-1..OV-4 con el DLL exacto
del Candidato y el acceso que le concedió el Owner, y el Owner la aceptó en el chat («Sí, la acepto»):
- **OV-1:** un Dinámico nuevo abre con «Ninguna» y las tres casillas; con Estándar y solo Frontal, solo la salida y la entrada tienen cotas.
- **OV-2:** solo Lateral y Actualizar; el corte y la frontal que se insertan después siguen su tipo, y otra actualización no pierde la selección.
- **OV-3:** guardar, cerrar y reabrir conserva selección, nivel y estilo; con «Ninguna», cero cotas y las casillas como estaban.
- **OV-4:** un Dinámico sin política abre con las tres casillas y lo conserva al cambiar solo «Cotas»; al apagar Planta solo la planta pierde sus cotas y la
  geometría y el BOM no cambian.

Identidad del DLL, AutoCAD, biblioteca, mediciones y lo observado, en la [evidencia](automation/evidence/I-71-evidence.md) §9 y §10.

**I-70 (2026-11-28) — smoke de 4 pasos sobre el DLL exacto del Candidato, ejecutado por la sesión por orden del Owner («Realiza tú el smoke»): PASS.**
- RACKCAD abre la ventana sin aviso.
- RACKMENU y RACKEDITAR escriben el aviso Legacy una sola vez, sin modal, y abren sus superficies clásicas, sin redirección.

El PASS que el Owner declaró antes en el chat no tenía identidad de DLL. DLL, AutoCAD, biblioteca y lo no cubierto, en la
[evidencia](automation/evidence/I-70-evidence.md) §9.7.

**I-64 (2026-11-27) — OWNER VALIDATION APROBADA por prueba guiada, con excepción del Owner a la regla del SHA exacto.** Prueba general
sobre `0a34fe71` («Ya terminé la prueba, todo está muy bien»; el G-1 que encontró se arregló en `8362d3de`, que esa prueba cubre por
excepción) y prueba de Cabecera y Perfil estructural sobre `d1e11518` con el DLL de `c0dd7a6b` («Todo ok»). Por excepción del Owner, las
dos, con el smoke de la sesión, valen para el Candidato `c0dd7a6b`. Suites locales, CI exacta, DLL y smokes en
[lo construido](automation/evidence/I-64-pilot/VENTANA-RACKCAD/construido.md) («Cierre de I-64 (2026-11-27)» y las secciones de cada tanda).

**I-69 (2026-11-24) — prueba del Owner, no Owner Validation sobre SHA exacto.** El Owner probó los cuatro largueros en AutoCAD 2025 con el DLL Debug del worktree
(`4a128a7c` más los datos sin commit, mismos blobs que `ffe0b74e`) y dictó «funciona bien». Core Full, UI Full y builds en la [evidencia](automation/evidence/I-69-evidence.md) §18.

**I-68 (2026-11-09) — OWNER VALIDATION PASS.** Candidato `68d9fb9a`: el Owner declaró el resultado global PASS en Excel real, sin resultados por escenario
dictados. Core Full, UI Full, builds Debug, CI exacta y humo en Excel real en la [evidencia](automation/evidence/I-68-evidence.md) §9.

**I-67 (2026-11-09) — OWNER VALIDATION APROBADA.** Candidato `b6b988fb`: el Owner declaró el resultado global «Aprobada» en AutoCAD 2025, sin resultados por
escenario dictados. Core Full, UI Full, builds Debug y CI exacta en la [evidencia](automation/evidence/I-67-evidence.md) §12 y §14.

**I-65 (2026-11-03) — OWNER VALIDATION APROBADA.** Candidato final validado por el Owner en AutoCAD 2025 y RAM Elements 2026:
OV-I65-01..08 y HB-01..05 PASS en W-R1a, W-R1b y W-R2, con evidencia local Full, builds y CI exacta. Siguen NOT_EVALUATED el legado de
OV-08 y las propiedades de sección y material (respaldo D-09); INFORMATIVE DIF-01 y la categoría del caso manual; peso propio excluido.
Identidades del Candidato, del DLL y de las aplicaciones en la [ficha](initiatives/I-65-owner-validation-sheet.md) y en la
[evidencia](automation/evidence/I-65-evidence.md) §119-§127.

**I-63 (2026-10-04) — SIN OWNER VALIDATION (NOT APPLICABLE, Freeze §22).** Candidato final con READY-01..09 PASS, conformidad
READY-06 CONFORMING del Architect y del Coordinator, evidencia local Full, builds y CI exacta; identidades en la
[evidencia](automation/evidence/I-63-evidence.md) §61.

**I-61 (2026-10-01) — OWNER VALIDATION PASS.** Candidato final validado por el Owner en AutoCAD (OV-I61-01..05 PASS; OV-I61-05, revisión del protocolo, aceptada), con
evidencia local Full, builds, CI exacta y cobertura; identidades del Candidato y del DLL en la [evidencia](automation/evidence/I-61-evidence.md) §16.

**I-60 (2026-09-30) — OWNER VALIDATION APPROVED.** Candidato `ae628890`: Core Full 12363/12363, UI Full 1636 (+17 omitidas historicas, 0 fallos), builds Debug de
UI y Plugin y Release del Plugin con 0 errores, CI de push 4/4 (run 36736070843) y cobertura exacta (run 36736637016). AutoCAD 2025: N-01..N-23 PASS con el DLL
`1.0.0+ae628890…` (SHA-256 `B91A33A9…7A72`). Ver la [evidencia](automation/evidence/I-60-evidence.md).

**I-55 (2026-09-30) — OWNER VALIDATION APPROVED.** Candidato `6dcd6595`: Core Full 12281/12281, UI Full 1636 (+17 omitidas historicas, 0 fallos), builds Debug de
UI y Plugin y Release del Plugin con 0 errores, CI de push 4/4 (run 36727291676) y cobertura exacta (run 36727916198). AutoCAD 2025: todos los grupos canonicos
OV PASS con el DLL `1.0.0+6dcd6595…` (SHA-256 `8994E500…5FF7`). Ver la [evidencia](automation/evidence/I-55-evidence.md).

**I-52-AUTH15 (2026-09-29) — CANDIDATE PASS / ADMISION EN HOST PASS UNDER DOCUMENT-AUTHORITY.** Core Full
11342/11342, UI Full 1581 (+17 omitidas historicas, 0 fallos), builds Debug de UI y Plugin con 0 errores (2 advertencias
`MSB3277` preexistentes en la base) y CI de push 4/4 sobre el Candidato `0b6abdd5`. Host: RUN-3 (paquete `fcca6e6c`,
AutoCAD 2025 R25.0.171) fue una ejecucion valida con resultado crudo **FAIL** (solo SIDE-DB) y resultado canonico derivado
PASS UNDER DOCUMENT-AUTHORITY, ratificado por el Owner; ver la [evidencia](automation/evidence/I-52-AUTH15-evidence.md). El
binario validado no es el del Candidato (excepcion de identidad ratificada). Esta evidencia no acredita el SHA documental de
cierre, que requiere sus propias suites, builds y CI antes del merge.

**I-52-AUTH15-C1 (2026-09-29) — CANDIDATE PASS / HOST PASS UNDER DOCUMENT-AUTHORITY.** Core Full 11347/11347, UI Full 1581 (+17 omitidas historicas, 0 fallos), builds Debug de UI y Plugin y Release del Plugin con 0 errores, CI de push 4/4 y cobertura exacta
sobre el Candidato `8f7847ad`; host: corrida 2 (arnes `b7ee683e`) VALID/PASS, 16/16 casos, 7/7 controles de documento, 0 fugas; la corrida 1 (`579de1af`) fue VALID/UNKNOWN y se conserva. Ver la [evidencia](automation/evidence/I-52-AUTH15-C1-evidence.md).

**I-59 (2026-09-24) — CANDIDATE PASS / OWNER APPROVED.** Core Full y UI Full locales, builds Debug
de UI y Plugin, CI exacta de push y cobertura exacta del Candidate quedaron PASS. El Owner aprobo en
AutoCAD 2025 OV-I59-01..04 sobre el DLL y la biblioteca externa identificados en la
[evidencia canonica](automation/evidence/I-59-evidence.md), sin fallos observados. La duracion activa del
Owner no fue suministrada y permanece UNKNOWN; no se infiere. Esta evidencia no acredita el futuro SHA
documental de cierre, que requiere sus propias suites, builds y CI antes del merge.

**I-57 (2026-09-21) — CANDIDATE PASS.** El Owner valido en AutoCAD 2025 el Candidate exacto
`419bf7d82569bc0740db3db39bf6b3ee8fd788d5`; no suministro el build exacto. Selectivo, Dinamico, Push Back,
Cantilever, Cabecera, Cama, BOM / `RACKLISTA`, importacion, `RACKDUPLICAR`, save/reopen, commands/messages y
RackId/identity quedaron PASS, sin regresion visible inesperada. OV-FND-01..04 y el resultado global quedaron PASS.
Sobre ese SHA: T0 **71/71**, T1 **571/571**, Core Full **8236/8236**, UI Full **1581 PASS / 17 skip historicos**,
Debug UI y Plugin PASS, y CI de `push` **35528278845**, exacta, **4/4 success**. Evidencia en
[I-57-f7-candidate-evidence.md](initiatives/I-57-f7-candidate-evidence.md).

**I-56 (2026-09-17) — CANDIDATO CORRECTIVO PASS; Owner Validation NOT APPLICABLE.** El Candidato
correctivo `06aa6f4d4f6928a606d28b416b1645580733d3bd` materializa únicamente el archivo canónico omitido.
En árbol limpio y SDK **8.0.423**: Core Full **7240 PASS / 0 FAIL / 0 SKIP**; UI Full **1568 PASS / 0
FAIL / 17 SKIP**; UI Debug **PASS**, 0 errores y 0 advertencias; Plugin Debug **PASS**, 0 errores y solo
los dos `MSB3277` conocidos; CI de `push` **35276150157**, exacto al Candidato, **4/4 `success`**;
Architect y Coordinator **CONFORMING**. No aplica validación en AutoCAD porque el diff es exclusivamente
documental. Este cierre correctivo es otro SHA y exige evidencia propia; no hereda la del Candidato.

**I-53D E3 (2026-09-13) — PASS.** El Owner validó el candidato funcional `a57bd506172bc70e6f415146dae245662baabd28` —el
G7 ya rebasado sobre la integración de I-54— sobre el DLL Debug construido exactamente desde ese SHA
—`RackCad.Plugin.dll`, versión `1.0.0+a57bd506172bc70e6f415146dae245662baabd28`, SHA-256
`703B86BE0C0459F4FFA8131297151F19A4592375676B2265274EB8F0BA5A1DA3`, sin cambios al recibir el veredicto—. Es la
**validación funcional de ID6/ID7 en el Dinámico**, con el checklist del
[contrato de I-53D](initiatives/I-53D-cabeceras-multidestino-dinamico.md) §10, y el resultado recibido es **PASS**. **No
constan registrados** en la transmisión del Coordinador el detalle por escenario, la biblioteca de bloques ni la build
exacta de AutoCAD. Para E3 no existía validación anterior: la del Owner recae sobre el SHA rebasado.

`origin/main` avanzó durante la primera validación del candidato —la integración de I-54,
`ba497f14581d81e83a27514852d6ec082ff57635`—, así que el Coordinador ordenó rebasar antes de declararlo (E3-C.1); desde
entonces **no avanzó**, de modo que **no hubo rebase final** y la validación corresponde exactamente al contenido
integrado. Evidencia automatizada del mismo SHA, árbol limpio y SDK **8.0.423**: `RackCad.Tests` **7240 PASS / 0 fail / 0
skip**, `RackCad.UI.Tests` **1568 PASS / 17 skip / 1585 total**, build Debug de UI **0 errores y 0 advertencias**, build
Debug del Plugin **0 errores** más los **dos `MSB3277`** conocidos, y **CI de `push` sobre ese SHA exacto** —corrida
**34800174492**, 4/4 `success`—.

**I-54 (2026-09-13) — PASS.** El Owner validó en AutoCAD el Candidato `02987bd18ef0904a0332556928503a9afaeddcd1`,
sobre el DLL Debug de G8 —`RackCad.Plugin.dll`, versión `1.0.0+02987bd18ef0904a0332556928503a9afaeddcd1`, SHA-256
`5D289A811F4FDF699E7AF5F4931B6CF540671CFDB1684290957264FE85AA6441`—: **OV-01..OV-14 PASS** (Proposal V5 §12.8) y
resultado global PASS, con la aprobación «Apruebo validación». El checklist cubre Proyecto y Rack con guardar y
reabrir, `RACKEDITAR` en los seis sistemas, vista nueva, `RACKDUPLICAR`, `RACKLAYOUT`, `COPY`, `RACKVARIABLES`, `UNDO`,
copia a otro DWG, `PURGE` y `AUDIT`, biblioteca, `RACKLISTA` y `RACKBOMTOTAL`, rack nuevo y xref. **No constan
registrados** en la transcripción del Coordinador la ruta ni el SHA-256 de la biblioteca de bloques, la versión o build
exacta de AutoCAD ni la granularidad observada de `UNDO` (OV-08).

`origin/main` **no avanzó** desde `104ef3a1b1df249d6e0a56dc4ad3846912b24f12`, así que **no hubo rebase final** y la
validación corresponde exactamente al contenido integrado. Evidencia automatizada del mismo SHA, árbol limpio y SDK
**8.0.423**: `RackCad.Tests` **7240 PASS / 0 fail / 0 skip**, `RackCad.UI.Tests` **1524 PASS / 17 skip / 1541 total**,
build Debug de UI **0 errores y 0 advertencias**, build Debug del Plugin **0 errores** más los **dos `MSB3277`**
conocidos, y **CI de `push` sobre ese SHA exacto** —corrida **34794374450**, 4/4 `success`—.

**I-53S E2 (2026-09-13) — PASS.** El dueño validó en AutoCAD 2025 el candidato funcional
`e528ef20007256f903dc87604209e8ae891698d0`, sobre el DLL Debug identificado para la ronda —`RackCad.Plugin.dll`, versión
`1.0.0+e528ef20007256f903dc87604209e8ae891698d0`, SHA-256
`61A48111AE1DBB373577189EAE388219F8D86A84BD08ADD3770C8288F37CE31F`—, con la biblioteca de bloques
`D:\Base_de_datos_AutoCAD_V.0.dwg` (SHA-256 `B4CA2248DB9C3D72487AC8B5B1E5510CDD8ABA231AB340541D91BEBCA2D560E8`, resuelta
por el override de `%APPDATA%\RackCad\settings.json`); los dos hashes se volvieron a comprobar, sin cambios, al recibir el
veredicto. Es la **validación funcional de ID6/ID7 en el Selectivo** y el resultado recibido es **PASS en todos los
escenarios**: N-01 (estándar en modo rápido, personalizada en editor avanzado); origen vivo; aplicar a uno, a varios y a
todos, con omisiones; origen estándar rechazado que funciona tras personalizarlo; origen desaparecido; confirmar y cancelar
un aviso severo de altura; peralte del poste destino y EDIT sin destino aplicable; independencia de las copias; Actualizar
con frontal, lateral y planta por fondo; `RACKEDITAR`; guardar y reabrir; y `RACKBOMTOTAL`.

`origin/main` **no avanzó** desde la base `1b091bedafceb67ca57054a9eb3bf5259efff774`, así que **no hubo rebase final** y
la validación corresponde exactamente al contenido integrado. Evidencia automatizada del mismo SHA, árbol limpio y SDK
**8.0.423**: `RackCad.Tests` **6451 PASS / 0 fail / 0 skip**, `RackCad.UI.Tests` **1394 PASS / 17 skip / 1411 total**,
build Debug de UI **0 errores y 0 advertencias**, build Debug del Plugin **0 errores** más los **dos `MSB3277`**
conocidos, y **CI de `push` sobre ese SHA exacto** —corrida **34779766360**, 4/4 `success`—.

**I-53 E1 (2026-09-13) — PASS.** El dueño validó en AutoCAD 2025 el candidato funcional
`f271fd578b3e583f1261d9f30e97d90a838bb7fe`, sobre el DLL Debug identificado para la ronda —`RackCad.Plugin.dll`, versión
`1.0.0+f271fd578b3e583f1261d9f30e97d90a838bb7fe`, SHA-256
`68F79064076B013C8241B643D54083668C0F3B82BC5C5A77CC03961DC7E8D176`—, con la biblioteca de bloques
`D:\Base_de_datos_AutoCAD_V.0.dwg` (SHA-256 `B4CA2248DB9C3D72487AC8B5B1E5510CDD8ABA231AB340541D91BEBCA2D560E8`). Es el
**smoke corto** que el contrato fija para una fundación sin UI nueva —Selectivo, Dinámico, Actualizar/Insertar vista y
`RACKBOMTOTAL`— y el resultado recibido es **PASS, sin regresión visible**. No es validación funcional de ID6/ID7, que E1
no expone.

`origin/main` **no avanzó** desde la base `f8deb675c6d1ef0e64693b157d69c4cc170d7b24`, así que **no hubo rebase final** y
la validación corresponde exactamente al contenido integrado. Evidencia automatizada del mismo SHA, árbol limpio y SDK
**8.0.423**: `RackCad.Tests` **6451 PASS / 0 fail / 0 skip**, `RackCad.UI.Tests` **1361 PASS / 17 skip / 1378 total**,
build Debug de UI **0 errores y 0 advertencias**, build Debug del Plugin **0 errores** más los **dos `MSB3277`**
conocidos, y **CI de `push` sobre ese SHA exacto** —corrida **34750678118**, 4/4 `success`—.

**I-50 (2026-09-12) — PASS.** El dueño validó en AutoCAD 2025 el Candidate
`6cd2970c36a906cb9e784797008bed5e8111e433`, sobre el DLL Debug identificado para la ronda en G7
—`RackCad.Plugin.dll`, versión `1.0.0+6cd2970c36a906cb9e784797008bed5e8111e433`, SHA-256
`EB9A476BE446C9E2083758946ACF56CECC9B35D7F8486DA2CE3DFC9F443B16CB`—, y el resultado recibido es **PASS
COMPLETO** sobre **OV-1..OV-10**: crear e insertar; selección Frontal / Lateral / Planta; `RACKEDITAR` y
Actualizar; guardar y reabrir; vistas hermanas; nueva vista enlazada; etiquetas y alcance; Push Back compuesto
A/B; `RACKLAYOUT`, con la variación de huella al ocultar Planta como consecuencia aceptada; y smoke legacy. El
resultado no trae observaciones adicionales.

`origin/main` **avanzó** desde la base `a4d88f18a1f42263d366c44dc05dd18a6786f152` con la integración de I-51, sin
archivos productivos comunes, y el Coordinador ordenó integrar **sin rebase final**: la validación del dueño recae
sobre el Candidate, y el árbol combinado se valida con el guard de producto, las suites y builds locales y el CI
del `MERGE_SHA`, sin nueva ronda en AutoCAD mientras no haga falta una resolución productiva. Evidencia
automatizada del Candidate, árbol limpio y SDK **8.0.423**: `RackCad.Tests` **6249 PASS / 0 fail / 0 skip**,
`RackCad.UI.Tests` **1361 PASS / 17 skip / 1378 total**, build Debug de UI **0 errores y 0 advertencias**, build
Debug del Plugin **0 errores** más los **dos `MSB3277`** conocidos, y **CI de `push` sobre ese SHA exacto**
—corrida **34732123814**, 4/4 `success`—.

**I-51 (2026-09-12) — PASS TOTAL.** El dueño validó por NETLOAD el DLL Debug construido **exactamente** desde
el candidato funcional `cd96c1b86cdcb3ed02fc1fa4ecd73c3b00d4a29e` —el identificado para la ronda:
`RackCad.Plugin.dll`, versión `1.0.0+cd96c1b86cdcb3ed02fc1fa4ecd73c3b00d4a29e`, SHA-256
`52E252D38F9C55158E42D28EC3E61A27B14596641C8061747E3C9A994BC9F012`— y aprobó **M1..M9** del contrato: regresión
de una vista en `Multiple` y `Unica`; frontal, lateral y planta de un rack con `RACKEDITAR` sobre cada copia;
dos racks con UCS girado; referencias enlazadas con `RACKLISTA` y `RACKBOMTOTAL`; selección mixta; Paper Space;
Selectivo con dos vínculos; payload de MAJOR futuro; y `UNDO` tras varios destinos. Más un smoke de guardar y
reabrir, también **PASS**.

`origin/main` **no avanzó** desde la base `a4d88f18a1f42263d366c44dc05dd18a6786f152`, así que **no hubo rebase
final** y la validación corresponde exactamente al contenido integrado. Evidencia automatizada del mismo SHA,
árbol limpio y SDK **8.0.423**: `RackCad.Tests` **5515 PASS / 0 fail / 0 skip**, `RackCad.UI.Tests` **1324 PASS /
17 skip / 1341 total** —las mismas 17 omitidas que `main`—, build Debug de UI **0 errores y 0 advertencias**,
build Debug del Plugin **0 errores** más los **dos `MSB3277`** conocidos, y **CI de `push` sobre ese SHA
exacto** —corrida **34721967891**, 4/4 `success`—.

**I-48 (2026-09-12) — PASS.** El dueño cargó por NETLOAD el DLL Debug construido **exactamente** desde el
candidato funcional `b0547990f9ffcbd015feed9a9efa95c9ff3b24b5` y validó la edición vinculable sobre las
**dos** propiedades reales, incluido el cambio de comportamiento deliberado: el campo de una propiedad
gobernada **ya no es de sólo lectura**, y aun así escribir en él no rompe el vínculo —cambiar de fuente
exige Enter explícito, o Escape para cancelar—.

`origin/main` **no avanzó** desde la base `e8ed2bcc3ad32b9418be3e98d26f3fcbfeee5918`, así que **no hubo
rebase final** y la validación corresponde exactamente al contenido integrado. Evidencia automatizada del
mismo SHA, árbol limpio y SDK **8.0.423**: `RackCad.Tests` **5476 PASS / 0 fail / 0 skip**,
`RackCad.UI.Tests` **1324 PASS / 17 skip / 1341 total**, build Debug de UI **0 errores y 0 advertencias**,
build Debug del Plugin **0 errores** más los **dos `MSB3277`** conocidos, y **CI de `push` sobre ese SHA
exacto** —corrida **34657252232**, 4/4 `success`, con su job `Build Plugin without AutoCAD` verde en
runner limpio—.

**I-47 (2026-09-09) — PASS.** El dueño cargó por NETLOAD el DLL Debug construido **exactamente** desde el
candidato funcional `af572393dab5c755a8f272c746bdce20848b7dd0` y recorrió las tres tandas: `PV-1..PV-5`
—el registro por sí solo: crear, renombrar, cambiar valor, borrar sin consumidores y save/reopen, más que
una operación de **solo registro no redibuja** ningún rack—, `PV-17.1..PV-17.8` —vincular, save/reopen,
propagación con varios consumidores, renombrado, desvincular, multi-rack, delete **bloqueado** y
desvincular-todos-y-eliminar— y `OV-1..OV-9`.

**`OV-9` cerró la única operación que quedaba sin ejercicio físico, y por una vía legítima.** Producto
**no puede** fabricar un vínculo roto —`delete` se bloquea con consumidores, `UnlinkAllAndDelete` quita
los vínculos antes de borrar y `Link` exige que la variable exista—, así que el fixture salió de copiar un
rack **vinculado** a un DWG **sin registro**, sin editar ningún Xrecord a mano. Comportamiento observado,
y es el correcto: `RACKEDITAR` **falla cerrado** —no abre con el literal congelado— y
`RACKVARIABLES → RepairBroken` **quita el vínculo** dejando gobernando el **literal authored almacenado**.

`origin/main` **no avanzó** desde la base `306e18ed4676e5e96b54d59402c9a230efb137d3`, así que **no hubo
rebase final** y la validación corresponde exactamente al contenido integrado. Evidencia automatizada del
mismo SHA, árbol limpio y SDK **8.0.423**: `RackCad.Tests` **5253 PASS / 0 fail / 0 skip**,
`RackCad.UI.Tests` **1284 PASS / 17 skip / 1301 total**, build Debug de UI **0 errores y 0 advertencias**,
build Debug del Plugin **0 errores** más los **dos `MSB3277`** conocidos, **CI de `push` sobre ese SHA
exacto** —corrida **34427341491**, 4/4 `success`— y **cobertura del Candidato** por `workflow_dispatch`
—corrida **34427649290**, 4/4 `success`, con su artifact `rackcad-coverage-cobertura`—, que es el único
camino que la cadencia admite para pedirla.

**I-46 (2026-09-08) — PASS TOTAL, 7/7.** El dueño cargó por NETLOAD el DLL Debug del worktree de
`fix/selectivo-topes-izquierda-derecha`, construido **exactamente** desde
`259aa2e08a1a08c2451cb873c3f634d0fde9b2e6`, y recorrió los siete puntos del tope de tarima por lado con
veredicto **PASS TOTAL — 7/7**, **sin rondas rechazadas**. `origin/main` **no avanzó** desde la base
`e85c588757433592ba05d1533049fe0431dcb808`, así que **no hubo rebase final** y la validación corresponde
exactamente al contenido que se integrará. La evidencia automatizada del mismo SHA, con el árbol limpio
y el SDK resuelto **8.0.423**: `RackCad.Tests` **4763 PASS / 0 fail / 0 skip**, `RackCad.UI.Tests`
**1256 PASS / 17 skip / 1273 total**, build Debug de UI **0 errores y 0 advertencias**, build Debug del
Plugin **0 errores** más los **dos `MSB3277`** conocidos de AutoCAD, y **CI de `push` sobre ese mismo
SHA** —corrida **34274626718**— con los **cuatro jobs en `success`**. Esa corrida no lleva cobertura, y
es lo correcto: la cadencia la reserva para el Candidato explícito y para el trunk, de modo que las dos
comprobaciones de cobertura se verifican **después** del merge.

**I-45 (2026-09-08) — NO requirió validación en AutoCAD, y eso es una decisión registrada, no una
omisión.** El disparador vigente es objetivo —«cambió el comportamiento de dibujo», `AGENTS.md` punto 5
y [WORKFLOW.md](WORKFLOW.md) §4.5.3— y el único cambio de producto de toda la rama son dos `using`
duplicados retirados en `PushBackPlanComposer.cs`, sin cambio de comportamiento. La evidencia del
Candidato **`6d3f9db39316c2f7a1bcbf6b10715597f271fba3`** se produjo sobre **ese** SHA exacto, con el
árbol limpio y el SDK resuelto **8.0.423**: `RackCad.Tests` **4643 PASS / 0 fail**, `RackCad.UI.Tests`
**1216 PASS / 17 skip / 1233 total**, build Debug de UI **0 errores y 0 advertencias**, build Debug del
Plugin **0 errores** más los dos `MSB3277` conocidos de AutoCAD, y **CI de `push` sobre el mismo SHA**
—corrida **34258522145**— con los cuatro jobs en `success`. Esa corrida **no** llevó cobertura, y es lo
correcto: la cadencia la reserva para el Candidato explícito y para el trunk (ADR-0033 §9), de modo que
las dos comprobaciones de cobertura se verifican **después** del merge, ya en `main`.

**I-44 (2026-09-03) — APROBADA.** El dueño cargó por NETLOAD el DLL Debug del worktree de
`fix/push-back-peraltes-intermedios-bom`, construido **exactamente** desde
`4947a1b5e43a291b01e8e43b5a8ff36d74c99186`, **abrió el DWG real que presentaba el defecto** y confirmó que
el **BOM volvió a coincidir**: los largueros intermedios recuperan su `ProfileId`, `Length`, `Peralte` y
`Quantity` por cama, y desaparece la inflación al mayor peralte del rack. Veredicto: **APROBADA**, **sin
rondas rechazadas**. `origin/main` **no avanzó** desde la base
`085ca2f5b33541cfb93c8cdec8cbc8f0368c899f`, así que **no hubo rebase final** y la validación corresponde
exactamente al contenido integrado. El SHA final de rama difiere del validado **sólo en documentación de
cierre**; el binario funcional es idéntico.

**I-42 (2026-09-02) — APROBADA.** El dueño cargó por NETLOAD el DLL Debug del worktree de
`feature/push-back-compuesto`, construido **exactamente** desde
`077d35ad418615bed4c1d8375ea9cfc0de9fca24`, y recorrió la matriz manual de ocho escenarios con veredicto
**APROBADA — 8/8**: (1) retícula transversal compartida; (2) cama **corrida** y hueco; (3) restauración
con el lado B dormido; (4) ciclo completo de un despertar fallido; (5) edición confirmada y todavía no
recalculada; (6) `RACKEDITAR` sobre un rack compuesto; (7) restauración, rangos no anidados y seguridad
de los dos pasillos; (8) bloqueo de salidas —Insertar, Actualizar, BOM y biblioteca— cuando el recálculo
no es válido. El escenario 2 quedó **APROBADO CON OBSERVACIÓN** no bloqueante —**CORRIDA GAP STORAGE**—,
que el dueño decidió **no implementar ahora**: es la limitación 6 de la iniciativa y ya vive en
[`docs/ideas-futuras.md`](ideas-futuras.md) con su coste real. `origin/main` **no avanzó** desde la base
`088c7b9`, así que **no hubo rebase final** y la validación corresponde exactamente al contenido
integrado. La aprobación llegó tras **varias rondas rechazadas** —candidatos `6c9f778`, `e90442a`,
`3b55ca7`, `36fe5d3`, `67a24d0`, `d6e6372`, `5a73b92` y `82e918b`—, todas corregidas en la misma rama.

**I-41 (2026-08-23) — APROBADA.** El dueño cargó por NETLOAD el DLL Debug del worktree de
`feature/push-back-cell-configuration`, construido **exactamente** desde
`c41aee1b8bcbfc0d6fed7a38b8c4767538648cd2`, y aprobó la configuración por celda de Push Back en AutoCAD
2025: fondos distintos por celda dentro de un mismo frente, restauración al fondo del frente, los cinco
alcances de «Aplicar fondo» y «Aplicar tarima», tarimas por celda en el lateral seccionado y en los dos
cortes frontales, su **ausencia del BOM**, la regresión de I-40 con cabeceras personalizadas por línea y
el caso legacy. La aprobación llegó tras **dos correcciones de representación** de la tarima —tangencia
al rodillo e inclinación en el lateral, alineación por calle en frontal y posterior— que no tocaron
persistencia, BOM ni el contrato de I-41. `origin/main` **no avanzó** desde la base `43181a3`, así que
**no hubo rebase final** y la validación corresponde exactamente al contenido integrado.

La última validación manual de comportamiento sigue siendo I-02 sobre `b0de31d`, después del rebase
sobre `main`: el dueño cargó el DLL Debug del worktree en AutoCAD 2025 y confirmó el checklist
completo del dinámico modular, incluidos vistas, seguridad, BOM, persistencia, round-trip, escenario
legacy y rendimiento. No se realizó ni se requiere una validación nueva en AutoCAD para I-06 porque
su alcance es documental.

La guía vigente para futuras validaciones está en
[guias/validacion-manual-autocad.md](guias/validacion-manual-autocad.md).

I-26 no requirió validación en AutoCAD. El dueño confirmó el CI de rama, incluidos tests y build UI,
y descargó el artifact de cobertura con el XML esperado antes de autorizar su integración.

I-13 tampoco cambia dibujo ni comportamiento de runtime. El dueño autorizó la integración después
de verificar el build limpio del Plugin y la aplicación documental de I-29; no se requiere una
validación adicional mediante NETLOAD.

I-09 no cambia dibujo ni comportamiento de runtime (refactor de la superficie de comandos del
Plugin). No requirió validación en AutoCAD: la equivalencia se sostiene con el inventario de los 26
`[CommandMethod]`, la revisión mecánica del refactor y el CI verde de la rama. AutoCAD: no ejecutado;
no requerido por contrato al conservar comportamiento mediante equivalencia mecánica, builds y CI.

I-08 no cambia dibujo ni BOM (refactor de persistencia/biblioteca de Application con adaptación mínima
de UI). No requiere validación en AutoCAD (`requires_autocad: false`; ROADMAP no la marca con ✋). La
**owner-validation quedó aprobada** por el dueño: recorrió el checklist de la biblioteca de diseños —las
cinco etiquetas, abrir un diseño de cada tipo con su editor correcto, una cabecera legacy sin `Kind`— y
confirmó que no cambió dibujo, BOM ni edición posterior. AutoCAD: no ejecutado como validación formal de
geometría; no requerido por contrato. La equivalencia se sostiene con la caracterización golden/round-trip
y el CI verde de la rama.

I-16 (`refactor/draw-services`) SÍ cambia la superficie de dibujo del Plugin y por eso se validó en AutoCAD:
el dueño cargó por `NETLOAD` el DLL Debug del worktree I-16 (build sobre `2d276a6`, SHA-256 `6AEF0F4D…906B`)
en AutoCAD 2025 y **aprobó** la matriz por familia (selectivo, dinámico con `postIndex` y entrada/salida,
cama, cabecera, cancelación del jig, persistencia y edición posterior) **sin observaciones**; registro en
[initiatives/I-16-autocad-validation.md](initiatives/I-16-autocad-validation.md). El avance del trunk por
I-08 cambia solo Application/UI y **no toca la superficie de dibujo del Plugin**, por lo que esa validación
se conserva tras el rebase (WORKFLOW §6).

I-10 (`architecture/kind-handlers`) **no** cambia dibujo, geometría, BOM funcional, GUID ni persistencia: es
un refactor del despacho por el `Kind` del sobre en el Plugin cuyos handlers son fachadas delgadas hacia el
código de edición/BOM/restamp **sin cambiar** (no toca la superficie de dibujo, a diferencia de I-16). No
requiere validación en AutoCAD (`requires_autocad: false`; ROADMAP no la marca con ✋) ni owner-validation
(`requires_owner_validation: false`), por analogía directa con I-09: la equivalencia se sostiene con el
inventario mecánico (26 `[CommandMethod]` idénticos a `origin/main`, 0 `switch`/cadena por el `Kind` del
sobre restante, 5 `Guid.NewGuid`, 7 `Regen`, mensajes y etiquetas verbatim), la suite completa y el CI verde
de la rama. AutoCAD: no ejecutado; no requerido por contrato.

I-11 (`architecture/persistencia-uniforme`) **sí** requiere validación en AutoCAD (`requires_autocad: true`)
porque toca el round-trip de persistencia. El dueño ejecutó la matriz manual (§10 del contrato) por `NETLOAD`
del DLL Debug (código `eea1c11`) en AutoCAD 2025 y **aprobó todos los escenarios sin observaciones**, incluidos
**B5**, **B6** y **S7**; registro en
[automation/evidence/I-11-autocad-validation.md](automation/evidence/I-11-autocad-validation.md). La
**owner-validation** (biblioteca legacy más preservación de un campo desconocido, con DWG/envelope opcional)
quedó **aprobada** por el dueño (`requires_owner_validation: true`).

I-14 (`architecture/ui-controls`) **no** cambia dibujo, geometría, BOM ni persistencia: crea controles WPF
reutilizables **sin wirearlos** a ninguna ventana existente (patrón strangler), así que no hay comportamiento ni
apariencia nuevos que validar. No requiere validación en AutoCAD (`requires_autocad: false`; ROADMAP no la marca
con ✋) ni owner-validation (`requires_owner_validation: false`). La cobertura se sostiene con las **85 pruebas**
de `tests/RackCad.UI.Tests` (lógica pura + instanciación STA de los controles) y el CI verde de la rama, incluido
el nuevo job `ui-tests`. AutoCAD: no ejecutado; no requerido por contrato.

I-15 (`architecture/editor-shell`) **sí** requiere validación en AutoCAD (`requires_autocad: true`) porque el
menú, la biblioteca, los comandos directos y `RACKEDITAR` toman ahora la identidad y la inserción de la sesión
compartida. El dueño ejecutó el checklist completo por `NETLOAD` del DLL Debug del worktree I-15 (código
`2bd5703`;
`…-I-15-editor-shell\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`) en AutoCAD 2025 y
**aprobó todos los escenarios sin observaciones**: menú `RACKCAD` (etiquetas, orden y flujos), apertura e
inserción desde biblioteca para todos los tipos, comandos directos `RACKSELECTIVO`/`RACKDINAMICO`/`RACKCAMA`,
`RACKEDITAR` (actualización en sitio y vistas enlazadas con el **mismo GUID**), geometría y BOM **sin
diferencias**, metadatos y persistencia **I-11 preservados**, recomputación/previews de selectivo y cabecera
**fluidos**, y larguero que **abre y guarda pero no inserta**. La **owner-validation** de comportamiento y
apariencia quedó **aprobada** (`requires_owner_validation: true`). La confirmación normativa del dueño consta en
esta sesión; el gate manual queda cerrado.

I-21 (`refactor/dynamic-editor-state`) **sí** requiere validación en AutoCAD (`requires_autocad: true`) porque
el editor dinámico produce el diseño que se dibuja. El dueño probó a profundidad el módulo dinámico por
`NETLOAD` del DLL Debug del worktree I-21 (código `779ee0c`;
`…-I-21-dynamic-editor-state\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`) en AutoCAD 2025
y **aprobó sin observaciones**: comportamiento y apariencia de la ventana; matriz, selecciones y aplicación
por alcance; cabeceras calculadas y personalizadas; seguridad, IN/OUT e intermedios; previews y vistas
vinculadas; geometría y BOM; biblioteca, persistencia legacy y round-trip; actualización en sitio y
conservación del GUID; registro en
[automation/evidence/I-21-autocad-validation.md](automation/evidence/I-21-autocad-validation.md). La
**owner-validation** de comportamiento y apariencia quedó **aprobada** (`requires_owner_validation: true`).

I-20 (`refactor/selective-editor-state`) **sí** requiere validación en AutoCAD (`requires_autocad: true`)
porque la ventana selectiva —cuyo estado se reescribió para observar `SelectiveEditorState` y construir el
diseño vía él— dibuja el rack real. El dueño ejecutó el checklist completo por `NETLOAD` del DLL Debug del
worktree I-20 (punta aprobada de implementación `0f43087`;
`…-I-20-selective-editor-state\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`) en AutoCAD 2025
y **aprobó todos los escenarios sin observaciones**: la matriz (clic en celda, ±niveles, altura por frente,
`Piso`, medio frente), «Aplicar a:» celda/nivel/frente/todas, «Editando fondo» (doble/triple profundidad con
separadores), previews frontal y lateral, «Insertar frontal», y con `RACKEDITAR` «Actualizar» en sitio e
«Insertar lateral/planta» ligadas con el **mismo GUID**; geometría y BOM **sin diferencias**, metadatos y
persistencia **I-11 preservados** (incluida la reapertura desde biblioteca, `LoadForNew`), round-trip íntegro.
La **owner-validation** de comportamiento y apariencia (idénticos a lo vigente) quedó **aprobada**
(`requires_owner_validation: true`). Los únicos cambios posteriores a esa aprobación son la **corrección de un
comentario obsoleto** (doc-comment, sin efecto en el comportamiento), el **rebase sobre `main` con I-21** (sólo
documentación compartida; I-21 no toca el selectivo) y este cierre documental; por eso la validación **se
conserva** (WORKFLOW §6). El gate manual queda cerrado.

I-05 (`feature/guardrail-unidades`) **sí** requiere validación en AutoCAD (`requires_autocad: true`) porque el
aviso aparece en la línea de comandos al insertar. El dueño cargó por `NETLOAD` el DLL Debug del worktree I-05
(implementación validada `f78baaf`;
`…-I-05-guardrail-unidades\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`) en AutoCAD 2025 y
**aprobó sin observaciones** («Ok, todo funciona»): dibujo en **pulgadas** ⇒ **sin** aviso; **no-pulgadas** y
**unitless** ⇒ **una** advertencia por operación (confirmó que apareció la advertencia completa de RackCad); el
aviso **no bloquea** ni convierte/reescala; `RACKEDITAR` diferencia **actualización** (sin aviso) e **inserción
de vista nueva** (con aviso); `RACKLAYOUT`, `RACKRELLENAR` y los alias se comportan correctamente sin doble
aviso; geometría, BOM, GUID, capas, persistencia y round-trip **idénticos**. La **owner-validation** quedó
**aprobada** (`requires_owner_validation: true`) y **ADR-0005** fue **aceptado** por el dueño; evidencia en
[`automation/evidence/I-05-autocad-validation.md`](automation/evidence/I-05-autocad-validation.md) y decisión en
[`automation/decisions/I-05.md`](automation/decisions/I-05.md). `origin/main` no avanzó desde `9a895e4`, así que
la validación se conserva (WORKFLOW §6): sin rebase.

I-22 (`refactor/safety-placement`) **sí** requiere validación en AutoCAD (`requires_autocad: true`) porque el
refactor toca el código que produce las piezas de seguridad dibujadas (aunque el diseño resuelto es idéntico por
construcción y queda fijado por la equivalencia golden). El dueño cargó por `NETLOAD` el DLL Debug del worktree
I-22 (código validado `3ce7139`, SHA-256 `969580AE…038C`;
`…-I-22-safety-placement\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`) en AutoCAD 2025 y
**aprobó sin observaciones** («Listo, probé todo, parece estar correcto»): geometría y colocación de topes,
parrillas, tarimas, separadores y elementos relacionados; BOM; vistas frontal/lateral/planta; medio frente y
múltiples fondos; actualización y vistas ligadas con conservación del **mismo GUID**; persistencia, biblioteca y
round-trip; y la **apariencia e interacción** de las rejillas `SelectionMatrix` (tope/desviador/guía). La
**owner-validation** quedó **aprobada** (`requires_owner_validation: true`); registro en
[`automation/evidence/I-22-autocad-validation.md`](automation/evidence/I-22-autocad-validation.md). `origin/main`
está en `27ffdf3` (Merge I-24) y no avanzó desde que la rama quedó rebasada sobre esa punta, así que la validación
se conserva (WORKFLOW §6): sin rebase adicional.

I-17 (`refactor/clon-unico-cabecera`) **no** cambia dibujo, geometría, BOM, GUID ni la persistencia física: es un
refactor que unifica el mecanismo de clonado de `RackFrameConfiguration`, cuyo resultado es **idéntico** por
construcción (fijado por la comparación **profunda** del grafo —persistido + derivado miembro-a-miembro +
excepciones—, la guarda de clasificación por reflexión y la regresión de I-11). No requiere validación en AutoCAD
(`requires_autocad: false`; ROADMAP no la marca con ✋) ni owner-validation (`requires_owner_validation: false`),
por analogía directa con I-09/I-10/I-24: la equivalencia se sostiene con la suite completa (**993** `RackCad.Tests`
+ **184** `RackCad.UI.Tests`) y el CI verde de la rama (run `29952433309` sobre `28e5cfe`, cuatro jobs). AutoCAD:
no ejecutado; no requerido por contrato.

I-03 (`refactor/fallos-silenciosos`) **no** requiere validación en AutoCAD (`requires_autocad: false`; el ROADMAP
no la marca con ✋) ni owner-validation: es un cambio **aditivo** de diagnóstico (logging + escritura atómica) que
**no** altera geometría, BOM, GUID, comandos ni mensajes visibles. La cobertura se sostiene con las pruebas puras
(formatter, escritor real a directorio temporal, `AtomicFile`, distinción de carga por excepción y **negativos
deterministas rojo→verde**) y los builds; el logger se prueba a través de un seam mínimo (`RackLog.RedirectForTests`)
que evita escribir en el `%AppData%` real. `origin/main` **avanzó** de `f674bd4` a `b60f142` (Merge I-17) durante
la integración, así que la rama se **rebasó** sobre `b60f142` (reconciliación **exclusivamente documental**;
el código de I-03 e I-17 es disjunto salvo `RackFrameProjectStore.cs`, aditivo por ambos lados y auto-fusionado).
AutoCAD: no ejecutado; no requerido por contrato.

I-30 (`architecture/editor-visual-shell`) **sí** requiere validación en AutoCAD (`requires_autocad: true`)
porque migra el editor **dinámico** —que produce el diseño dibujado— al shell y cambia el contrato visual de
la ventana. El Owner **validó satisfactoriamente en AutoCAD 2025 los 12 puntos** funcionales y visuales
sobre el DLL Debug del worktree I-30
(`…-architecture-editor-visual-shell\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`),
construido con `--no-incremental` desde el SHA **`d443ee226651c7a80840c8a97e0383163c48d60c`**
(`AssemblyInformationalVersion = 1.0.0+d443ee226651c7a80840c8a97e0383163c48d60c`, verificada). Aprobó los
**12 puntos** sin observaciones: dibujo, BOM, identidad/GUID y round-trip del dinámico migrado idénticos, y
la interfaz del shell (sidebar con scroll, matriz, preview, status y barra de acciones en sus zonas, sin
solape ni recorte al tamaño mínimo). La **owner-validation** de comportamiento y apariencia quedó
**aprobada**. `origin/main` **no avanzó** desde `8a1bce5`, así que **no hubo rebase final** y la validación
vale sobre el árbol integrado (WORKFLOW §6); el commit documental de cierre es solo documentación y no
cambia el binario. Los gates `autocad` y `owner_validation` quedan **resueltos**; registro del SHA validado
y de la versión informativa en §5. La rama se integra por `git merge --no-ff` en esta sesión.

I-31 (`refactor/selective-visual-shell`) **sí** requiere validación en AutoCAD (`requires_autocad: true`)
porque la ventana selectiva migrada dibuja el rack real. El Owner cargó por `NETLOAD` el DLL Debug del
worktree I-31 (SHA validado **`b638653b10bdba5cd5c1d9f814f196c177f18c3e`**,
`AssemblyInformationalVersion = 1.0.0+b638653b10bdba5cd5c1d9f814f196c177f18c3e`;
`…-refactor-selective-visual-shell\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`) en
AutoCAD 2025 y **aprobó los 12 puntos sin observaciones**: apariencia alineada con el Dinámico; matriz
(celda, ±niveles, altura por frente, `Piso`, medio frente); selección de una sola celda + «Aplicar a:»
Celda/Nivel/Frente/Todas; «Editando fondo» (doble/triple/cuádruple profundidad con separadores);
cabecera y peralte por poste; seguridad/BOM; previews frontal y lateral; «Insertar frontal» (GUID
nuevo); `RACKEDITAR` «Actualizar» en sitio, «Insertar lateral» e «Insertar planta» ligadas con el mismo
GUID; geometría y BOM sin diferencias, metadatos y persistencia **I-11** preservados, biblioteca/legacy/
round-trip; y los estados habilitado/deshabilitado con motivo por tooltip. La **owner-validation** quedó
**aprobada** (`requires_owner_validation: true`); registro en
[`automation/evidence/I-31-autocad-validation.md`](automation/evidence/I-31-autocad-validation.md). CI
del candidato: run `30108459424` **success** sobre `b638653`. `origin/main` **no avanzó** desde
`40a2c8e`, así que la validación vale sobre el árbol integrado (WORKFLOW §6): sin rebase final. La rama
se integra por `git merge --no-ff` en esta sesión.

I-33 (`feature/frente-en-blanco`) **sí** requiere validación en AutoCAD (`requires_autocad: true`): cambia
lo que se dibuja y lo que se cotiza en los dos sistemas. El Owner **aprobó la validación manual en AutoCAD
2025** sobre el candidato **`b840cfe24578bc9faa3b13dad8b11d90d47aad84`** (DLL Debug del worktree, CI del
candidato run `30240730244` **success** 4/4), **incluida la ronda focalizada de fronteras físicas** que él
mismo dirigió tras revisar el primer resultado: un frente en blanco aislado conserva sus dos postes; dos
frentes en blanco contiguos pierden **el poste que comparten** —con su placa, cabecera, separador, postes
derivados y refuerzos— en frontal, planta y lateral (ese corte deja de dibujarse) y el BOM baja exactamente
esas piezas; tres seguidos pierden dos postes; los blancos **alternados** no pierden ninguno; el rack **no
se encoge** (ancho, largo total y posiciones idénticos); reactivar cualquiera de los dos frentes devuelve el
poste, sus piezas y sus celdas de seguridad. La **owner-validation** quedó **aprobada**
(`requires_owner_validation: true`). `origin/main` **no avanzó** desde la base `0e505d8`, así que la
validación vale sobre el árbol integrado (WORKFLOW §6): **sin rebase final**. La rama se integra por
`git merge --no-ff` en esta sesión.

I-37A, I-37B e I-37C (`architecture/cantilever-base-columna`, `architecture/cantilever-brazo`,
`architecture/cantilever-estacion-bom`) **no requirieron
validación en AutoCAD ni validación visual del Owner** (`requires_autocad: false`,
`requires_owner_validation: false`): ninguna de las dos cambia dibujo, interfaz ni BOM —no hay vistas,
preview, editor, persistencia de proyecto, registros ni una línea de Plugin—, así que **no se ejecutó
NETLOAD** y no era exigible por contrato. Son las primeras iniciativas de la Fase 6 cuyo gate se resolvió
**sobre el código**: lo entregado son contratos, y lo verificable de un contrato son sus invariantes y sus
guardas, no una captura. `origin/main` **no avanzó** ni desde `e0f319f` mientras I-37B estuvo en revisión, ni
desde `0610adb` mientras lo estuvo I-37C, así que sus verificaciones valen sobre el árbol integrado
(WORKFLOW §6): **sin rebase final** en ninguna de las dos.

**I-37D será distinta.** Es la primera de la línea que cambia UI y AutoCAD, así que **sí** requiere DLL,
bundle, `NETLOAD` y la **validación manual del Owner en AutoCAD 2025**, y no puede integrarse sin ese
veredicto.

## 3. Problemas y riesgos activos

- **I-52-AUTH15 integrada** (merge `3375aadb`, tag `integration/I-52-AUTH15`); su correctivo `I-52-AUTH15-C1` deja el `Name` logico del sobre opcional. Texto original, escrito antes del merge:
  **I-52-AUTH15 aun NO integrada.** Su Candidate esta conformado y su admision en host ratificada, pero I-55 G15
  no puede consumirla hasta que pasen evidencia propia del cierre, merge, CI post-merge, cobertura, limpieza y un receipt
  anotado `integration/I-52-AUTH15` valido. **Limite vigente:** el rollback del llamador solo esta garantizado para una base de
  documento con `LockDocument` y `StartTransaction()`; una base lateral (`new Database(...)`) no revirtio lo escrito en RUN-3 (el
  mecanismo no se identifico) y AUTH-15 no la rechaza: quien la use debe descartar la base en vez de confiar en Abort.
  `OpenCloseTransaction` no esta soportada. La validacion en host no uso el binario del Candidato (excepcion ratificada).

- **I-59 aun NO integrada.** Su Candidate y Owner Validation estan completos, pero I-55 G14 no puede
  consumir la Foundation hasta que pasen evidencia propia del cierre, merge, CI post-merge, cobertura,
  cleanup y un receipt anotado `integration/I-59` valido. AUTH-15 y la policy I-55 permanecen fuera.

- **I-57 integrada aun NO.** AUTH-15 permanece fuera. I-52 conserva reflection, mirror read-set y policy de
  RACKMIRROR; I-55 conserva ID17/18/19, Relative Frame Window, Rigid/Orthographic, CQ-01, placement policy, UX y
  materializacion. Ningun consumidor se desbloquea antes del tag `integration/I-57` valido.

- **Reconstrucción del Dinámico tras un fallo de recomposición (N-06; preexistente, NO corregido; registrado por I-53D).**
  Si `RecomposeCore` lanza, su `catch` descarta el sistema (`system = null`). La recomposición siguiente reconstruye desde
  cero —`MustRebuild` es verdadero sin sistema— y `DynamicRackRebuild` no tiene intenciones previas que conservar, así que
  las personalizaciones de módulos se pierden sin que el informe pueda nombrarlas. Ya era así antes de I-53D, que no lo
  cambió. Detalle en [ideas-futuras.md](ideas-futuras.md), N-06.
- **Residuales del sobre exterior F-14a y F-14b (preexistentes, NO corregidos; registrados por I-54).** Un surrogate
  UTF-16 suelto **sin escapar** en el texto de un sobre hace que `RackEmbedStore` lance al leerlo (F-14a): cualquier
  barrido que lo lea, también el de `RACKPROPIEDADES`, falla antes de mutar nada. **Escapado**, el sobre se lee pero
  reserializarlo lanza (F-14b): un flujo que escribe por vista, como `RACKEDITAR`, puede quedar actualizado a medias
  entre vistas. El ejecutor de Rack de I-54 lo evita solo para sí mismo —serializa el plan entero antes de escribir y,
  si algo lanza, no escribe nada—; la garantía no se extiende a los demás consumidores del sobre. Detalle en
  [ideas-futuras.md](ideas-futuras.md), F-14a y F-14b.
- **Censos que I-54 deja fijados por nombre (T-GRD-08).** Comandos (35), ventanas (30; arquetipo C, 12) y pares de la
  ayuda (15) se clasifican por nombre: la próxima iniciativa que añada un comando, una ventana o una entrada de ayuda
  —`RACKMIRROR` de I-52, por ejemplo— tiene que clasificarla en esas guardas en su propia rama, sin relajarlas.
- **I-49 G10 frente a la ventana del Selectivo que integró I-53S (archivo caliente).** I-53S cambió
  `RackSelectiveWindow.xaml.cs` —panel «Reutilizar cabecera», gesto `RunHeaderBatch`, `ShowHeaderConfigurator` y seis
  ayudas `Describe*` nuevas—, y el G10 de I-49 prevé cambiar en esa misma ventana el miembro `Describe(PropertyId, string)`
  (ADR-0038 de su rama, D21 / P23.13). El Coordinador serializó **I-53S primero**: el G10 de I-49 **solo se reanuda tras
  la limpieza de I-53S**. Antes de editar, I-49 debe hacer `fetch --prune`, reconciliar o rebasar sobre el nuevo `main`
  según [WORKFLOW.md](WORKFLOW.md), volver a localizar `Describe` —por firma y semántica, no por nombre, porque ahora
  conviven con él las ayudas de I-53S—, verificar P23.13 y D21 contra la ventana resultante y correr sus RED y guardas.
- **COMPATIBILIDAD DE CATÁLOGO del Selectivo (hallazgo de I-48, NO arreglado).** `LoadCellEditor` asigna
  el `BeamId` guardado del diseño al combo **sin red de seguridad**, mientras el **poste** sí la tiene en
  dos sitios. Si ese larguero se renombró o se retiró del catálogo —que es de sólo lectura y puede
  cambiar **bajo** diseños ya guardados— el combo queda sin selección, los peraltes se vacían, y
  «Actualizar» e «Insertar» no pueden completarse: el editor pide *«Selecciona un larguero.»* sin decir
  que el problema es que el larguero del rack ya no existe. Requiere **decisión de producto** (caer al
  primero del catálogo, como el poste, o reportar el diseño desalineado). Detalle y el hallazgo asociado
  —los `MessageBox` del Selectivo sin costura de prueba, que convierten cualquier aviso en un cuelgue de
  agente headless— en [ideas-futuras.md](ideas-futuras.md).
- **AMBIGÜEDAD DE PRODUCTO abierta (I-44, no decidida): quién gobierna el larguero intermedio de una cama
  CORRIDA cuando A y B discrepan.** Una corrida es **una sola cama** que cruza la interfaz, así que su
  `IntermediateBeamCatalogId`/`IntermediateBeamDepth` sólo pueden salir de un lado. Hoy salen del **lado
  BAJO**, y de forma **no decidida**: `PushBackRuns.BuildCorrida` copia al frente sintético los
  `DynamicRackLevel` del lado bajo porque las **elevaciones** son de ese lado (decisión del dueño en I-42,
  commit `82e918b`), y ese objeto transporta además el par del intermedio. Antes de `82e918b` mandaba el
  lado ALTO: la autoridad **ya cambió de lado como efecto colateral**, sin que nadie lo decidiera.
  Consecuencia observable: con A (bajo) = 3.5" y B (alto) = 4.5", el BOM publica 3.5" y el 4.5" authored
  desaparece. **I-44 NO cambió esta semántica** y la congeló con una prueba de caracterización
  (`Characterization_ACorridaTakesTheLowSideCellValues_ContractPending`). Requiere decisión del dueño antes
  de tocarla; registrada también en [ideas-futuras.md](ideas-futuras.md).
- **I-44 cambia el corte lateral de un rack COMPUESTO.** `PushBackCompositeContent.Lateral` dibuja con
  `BuildFor`, así que ahora cada cama muestra su peralte propio: dos frentes contiguos con peraltes
  distintos **dejan de fundirse** en una sola pieza dibujada. Es el efecto buscado —plano y BOM ya no
  pueden divergir— y el Owner validó el candidato, pero conviene tenerlo presente al revisar cortes
  compuestos antiguos.
- `ParrillaFrente` y `ParrillaCantidad` siguen siendo globales al rack; una configuración
  heterogénea puede requerir overrides por frente o nivel en una iniciativa futura.
- En medio frente, la cantidad de parrilla es por tramo; el comportamiento es intencional, pero
  debe comprobarse contra el uso real.
- El build del Plugin puede emitir los `MSB3277` conocidos de las referencias de AutoCAD y falla al
  copiar DLL si AutoCAD los mantiene cargados.
- Tras **I-20 e I-21**, el **estado interno propio** de los editores **selectivo** (matriz por fondo, celdas,
  `ApplyScope`, `BuildDesign` → `SelectiveEditorState`) y **dinámico** (matriz frente×nivel, selección,
  recomputación/construcción → `DynamicFrontMatrix`/`DynamicEditorDesignAssembler`) ya vive en
  `RackCad.Application`; la ventana observa el estado y pinta. El resolve/preview ligado al catálogo
  (`BuildSystem` del selectivo, la orquestación `Recompose` del dinámico) permanece en cada ventana por
  diseño, consumiendo el diseño puro que producen esos estados — ya no es deuda pendiente.
- El menú `RACKCAD` abre el selectivo **nuevo** sin `SetDimensionStyles` (asimetría vigente que I-15 preservó
  verbatim; `RACKSELECTIVO` y el abrir-desde-biblioteca sí los fijan) — registrado en `docs/ideas-futuras.md`
  como hallazgo diferido, no corregido en I-15.
- El fallback legacy del dinámico conserva cabeceras sin procedencia como personalizadas para evitar
  pérdida de datos.
- Los catálogos de producto y los overrides del usuario aún comparten ubicación; I-04 preserva el
  DWG de bloques, pero la separación de capas de datos sigue diferida.
- La compilación del Plugin en GitHub-hosted runners depende de la excepción limitada de ADR-0003.
  Debe revisarse a más tardar el 2027-07-20 o antes ante cambios de proyecto, versiones, source,
  runner, caching, artifacts, audiencia, finalidad o documentación incompatible de Autodesk.
- GitHub Actions advierte que las acciones actuales basadas en Node.js 20 se ejecutan forzadamente
  sobre Node.js 24; es una deuda de infraestructura separada de I-13.
- `RackFrameProjectDocument` (biblioteca de cabecera desnuda por `RackFrameProjectStore`, un quinto DTO de
  persistencia) quedó **fuera del alcance de I-11 por decisión aprobada del dueño**; no preserva campos JSON
  desconocidos ni versión no degradada. Es deuda para una iniciativa posterior, no cancelación
  (`automation/decisions/I-11.md`).
- RackCad sigue siendo **mono-unidad en pulgadas**: I-05 añadió la guardia que **avisa** cuando `INSUNITS` no
  es pulgadas, pero **no** convierte ni reescala. La conversión real (frontera explícita DWG↔interno) queda
  **diferida** a una iniciativa futura gobernada por **ADR-0005** (aceptado); la columna `units` de los
  catálogos sigue decorativa. `RACKDUPLICAR` no avisa por diseño (clona geometría ya dibujada a la misma escala).

## 4. Siguiente acción

### Sin trabajo activo de la unidad E1 de I-62 (integrada el 2026-12-29)

**Para I-62, en su rama:** antes de reanudar F6 hay que incorporar `main`, regenerar el mapa de cláusulas, cerrar de nuevo MC_I62, resembrar el fixture y repetir los pilotos afectados ([A-8](initiatives/I-62-A-8.md) §3, punto 6). Su archivo de estado sigue pidiendo OV-I62-E1, que ya está aprobada: se actualiza en esa rama. Nada de esto está ordenado.
Lo que quedó fuera está en [ideas-futuras](ideas-futuras.md), «I-62, unidad E1 — después del cierre».

### Sin trabajo activo de I-94 (integrada el 2026-12-26)

**Para las demás ramas:** la guarda llega al incorporar `main`; hasta entonces solo rige la prohibición de `AGENTS.md`. Los contratos y encargos nuevos tienen que incluirla. Sin AutoCAD, se publica la rama y el Plugin lo compila el CI.
Sigue abierto, y esta integración no lo cierra, el inventario de esos paquetes en la PC de trabajo: tiene que resolverse antes del cierre del lote 1 ([decisión](automation/decisions/I-94.md) §1 y §11). Lo que quedó fuera está en
[ideas-futuras](ideas-futuras.md), «I-94 — después del cierre».

### Sin trabajo activo de I-88 (integrada el 2026-12-23)

Lo que dejó fuera está en [ideas-futuras](ideas-futuras.md), «I-88 — después del cierre». Que la torre y el mezzanine tomen vigas y columnas de aquí espera la orden del Owner. **Para I-79 y las ramas que agreguen un sistema:** las clases 9, 10 y
11 (`viga`, `columna`, `marco`) y los ADR-0085 a 0087 ya están en `main`; el siguiente ADR libre es el 0088. Las listas de órdenes, sobres, ayuda y tarjetas de «Nuevo» chocan en líneas añadidas: se juntan. La matriz de
paridad tiene ahora doce columnas; si choca, se unen los `.psv` y se regenera.

### Sin trabajo activo de I-92 ni del conjunto OV23 (integrados el 2026-12-23)

Los riesgos de H200 («Localizar» sin prueba en AutoCAD real), H179/H182, H181 y H119 están en la [evidencia](automation/evidence/I-92-evidence.md), «Riesgos residuales».
Una rama que toque `docs/paridad/` debe pasar el verificador de H226, más estricto con la forma de los criterios.

### Sin trabajo activo de I-91 (integrada el 2026-12-22)

Las dudas de diseño de las cotas del mezzanine están en [ideas-futuras](ideas-futuras.md), «I-91 — después del cierre». **Para I-92:** comparte con I-91 la
matriz de paridad; si choca en `docs/FEATURE-PARITY.md`, se regenera desde los `.psv` con `verificar-paridad.ps1 -Escribir`.

### Sin trabajo activo de I-81 (integrada el 2026-12-20)

Lo que dejó fuera está en [ideas-futuras](ideas-futuras.md), en su sección. **Para I-78 e I-79:** sus ramas chocan con `main` en las listas de órdenes, sobres y
ayuda, y en una línea de `RackCadUtilities`; se juntan las dos listas. Cada una decide además dónde guarda su nombre el tipo nuevo (mezzanine, torre de
picking): hasta entonces `RACKRENOMBRAR` lo enseña bloqueado.

### Sin trabajo activo de I-80 (integrada el 2026-12-20)

Lo que dejó fuera está en [ideas-futuras](ideas-futuras.md), «I-80 — después del cierre». La ventana independiente y los perfiles por monitor (ID79) siguen
diferidos por el Owner.

### I-78: el mezzanine modulado está en `main` (2026-12-20); la iniciativa sigue abierta

El larguero de un solo lado (Lote 1) y el mezzanine modulado (Lote 5) están en `main`. El Owner aprobó el mezzanine como versión preliminar («aún le falta
mucho»): lo que pida después va en un lote nuevo desde `main`. Lo que ya se sabe que falta está en [ideas-futuras](ideas-futuras.md), en las secciones del Lote 5;
el lote previsto es el de variables de sus campos (ADR-0068). **Para I-79:** su rama agrega otro sistema en las mismas listas de órdenes, sobres y ayuda (la torre
es la clase 7 y el mezzanine la 8): al traer `main` se juntan las dos listas, y `RACKRENOMBRAR` pide que la torre diga dónde guarda su nombre. Puede usar los mismos
largueros de piso y entrepaños (rol `ENTREPANO`, `MezzaninePanels`). Los Lotes 2, 3 y 4 de I-78 (ramas `feature/i78-l02-mezzanine`,
`feature/i78-l03-mezzanine-guardado` y `feature/i78-l04-mezzanine-sistema`) **no se integran**: el Owner los rechazó el 2026-12-18, porque no eran eso.

### Sin trabajo activo de I-74 (Lotes 02 a 26) ni de I-77

Todo está en `main`. Lo que dejaron fuera los Lotes 24, 25 y 26 está en [ideas-futuras](ideas-futuras.md), en sus secciones «después del cierre». Las ramas de
I-78 (mezzanine modulado) e I-79 (torres de picking) salieron de un `main` anterior: antes de integrarse toman el `main` de ese momento. I-79
usa los números ADR-0078 y ADR-0080 para otras decisiones: cambia los suyos, y sigue con sus variables sobre el tipo único.

### Sin trabajo activo de I-75 ni de I-76 (integradas el 2026-12-14)

Las dos ramas quedan en `main`. Lo que dejaron fuera está en [ideas-futuras](ideas-futuras.md), «I-75 e I-76 — después del cierre».
Los Lotes 02 a 08 de I-74 siguen en sus ramas y chocan con I-76 en el editor Selectivo. La lista de lo que hay que repetir al
integrarlos está en esa misma sección. El arreglo del Push Back de dos de fondo sigue en su rama, sin integrar.

### I-74: Lote 01 integrado el 2026-12-09; se abre el Lote 02

I-74 sigue abierta como iniciativa conceptual de ID22 (CD-I74-09). Por orden del Owner («Sí, y abre el 02»), el Lote 02 se reclama desde `main`
como nueva unidad de entrega, con su propio arranque, Discovery delta, gates, Owner Validation e integración (INITIATIVE_LIFECYCLE §2).
- Alcance propuesto, por confirmar en su Discovery delta y su diseño:
  - las dos holguras, vinculables en la ventana, con la guarda de medios frentes extendida a la holgura horizontal (EXP-08);
  - fondo de tarima;
  - altura del larguero de piso.
- El Owner dejó I-69 fuera de la cuenta. El peralte del larguero queda para un lote posterior, porque necesita vínculos por celda.
- Largueros (T6-LG) integra después de I-74: actualiza su base y valida con evidencia de SHA exacto (CD-I74-10).
- El arreglo de Push Back de dos de fondo (`fix/push-back-dos-de-fondo`) sigue en su rama, sin integrar.

### Sin trabajo activo de I-72 (integrada el 2026-12-08)

Las cabeceras estructurales atornilladas ya se dibujan sueltas y en Selectivo, Dinámico y Push Back. El poste tope del Selectivo estructural que
dejó pendiente I-73 entró con A-15, y el del Push Back con A-16. Seguimientos en [ideas-futuras](ideas-futuras.md), en la sección «I-72 — pendientes
que el Owner pasó a ideas futuras (2026-12-08)»:
- R-4 sin terminar: la posición de la bota a lo largo de un poste CPS, las alturas del desviador en un canal y si esas piezas sirven en un canal.
- m3, y las propuestas P-2…P-5, P-7 y P-8 de la revisión independiente.
- Las observaciones de los smokes que quedaron sin corregir: cama corta del Push Back, desviador con niveles por fondo, planta del Selectivo
  estructural y otras.
- Los worktrees `D:\i72-*` con los DLL de cada ronda y `D:\i72-respaldo` se quedan hasta que el Owner diga.

### Sin trabajo activo de I-73 (integrada el 2026-12-08)

El tope del Selectivo ya se elige por cara o por hueco con cualquier número de fondos. Seguimientos, en [ideas-futuras](ideas-futuras.md) («I-73 —
después del cierre (2026-12-08)»):
- **Poste tope del Selectivo estructural:** es alcance de I-72. El Owner dijo que el poste tope del formado sirve también para estructural (el larguero
  tope no); hace falta una enmienda de I-72 y la regla de anclaje en el poste que dé el Owner.
- **Una excepción no manejada en la ventana tumba AutoCAD:** A-1 quitó la causa del aborto de I-73, no el efecto general.
- La fusión por partes del inspector solo cubre los topes del Selectivo; AR-49 y AR-27, menores.

### Sin trabajo activo de I-71 (integrada el 2026-11-28)

Los tres editores con cotas (Selectivo, Dinámico y Push Back) ofrecen ya «Mostrar cotas en» en la ventana RackCad. Seguimientos, en
[ideas-futuras](ideas-futuras.md) («I-71 — después del cierre (2026-11-28)»):
- **Las seis pruebas de binding de I-70 fallaron otra vez**, ahora en el CI y sin control de pantalla; el Coordinador aceptó el reintento para esta
  entrega. La causa sigue sin demostrar; hay una sospecha concreta en la tabla de seguridad.
- **«Tocado» no es igual en todos los editores:** Selectivo y Dinámico de la ventana comparan con lo leído; Push Back de la ventana y el clásico marcan
  «tocado» hasta la siguiente carga. Solo cambia el dato guardado (`null` frente a 7), no el dibujo.

### Sin trabajo activo de I-70 (integrada el 2026-11-28)

El seguimiento «Separar las pruebas del clásico legacy» de I-64 queda hecho. Para el día a día, el Candidato y la CI,
`--filter "Category!=Legacy"` (ADR-0084). Una prueba nueva solo es Legacy si su único valor es la pantalla del
clásico (AGENTS.md, «Habitual, Legacy y Full»). Seguimientos, en [ideas-futuras](ideas-futuras.md) («I-70 — después del cierre (2026-11-28)»):
- **Seis pruebas de la ventana RackCad fallaron una vez** por errores de binding ajenos en una UI Full local, y no se reprodujeron: hay que hacer robusta su
  captura.
- **RACKEDITAR hacia la ventana RackCad** sigue siendo H89.

### Sin trabajo activo de I-64 (integrada el 2026-11-27)

La ventana RackCad es el único editor soportado, y el clásico queda legacy
([ADR-0052](adr/0052-editor-clasico-legacy-ventana-rackcad-soportada.md)). Las ramas activas se rebasan sobre el nuevo `main` antes de su
propia integración. Seguimientos, en [ideas-futuras](ideas-futuras.md) («I-64 — después del cierre (2026-11-27)»):

- **Separar las pruebas del clásico legacy:** una iniciativa corta, por decisión del Owner: la categoría «Legacy» (solo en el CI), las
  pruebas del código compartido en su sitio y el aviso legacy en las órdenes clásicas.
- **Largueros:** WIP para otra iniciativa. Su trabajo de la sexta tanda solo está en la rama local
  `architecture/workspace-persistente-rackcad-t6-lg`, que la limpieza de I-64 no borra.
- **F4B,** cerrada como reemplazada: sus carpetas locales (unos 45 GB) se liberan aparte, con el Owner.
- **Retirar el clásico** exige antes que la ventana cubra todo lo que hoy solo hace él (las condiciones, en ADR-0052).
- **Sin decidir en este cierre:** la clasificación de ID3 y la aceptación de [ADR-0047](adr/0047-workspace-persistente-modeless-rackcad.md),
  que sigue `propuesto`.

### I-69 sigue abierta tras su integración parcial (2026-11-24)

Los cuatro largueros ya están en `main`. Pendiente en `feature/selectivo-catalogo-componentes`: Guarda trasera y Entrepaño caída de agua (Q-01..Q-03 del Owner),
renombres, decisiones C-01..C-03 del Coordinator y el registro durable de esta ronda parcial. En la biblioteca DWG del Owner, la vista lateral del tubo 1.9 queda
0.24" más baja que la frontal; no afecta la ménsula.

### Sin trabajo activo de I-68 (integrada el 2026-11-09)

ID72 queda resuelto. Las ramas activas se rebasan sobre el nuevo `main` antes de su propia integración; I-68 no toca archivos que ellas cambien en `src/`. Sigue abierto,
fuera de I-68 y registrado en [ideas-futuras](ideas-futuras.md): `Total del dibujo` une por categoría, longitud y receta, y la exportación de un solo rack no tiene Table ni tabla dinámica.

### Sin trabajo activo de I-67 (integrada el 2026-11-09)

H58 queda resuelto. Las ramas activas se rebasan sobre el nuevo `main` antes de su propia integración; I-67 no toca archivos que ellas cambien en `src/`. Sigue abierto,
fuera de I-67 y registrado en [ideas-futuras](ideas-futuras.md): las alturas fijadas a mano no se validan contra el último larguero, y un rack sin actualizar puede
mezclar vistas tras `RACKPROYECTAR`, sin aviso. Un rack Push Back legado puede cambiar de cabecera en su primera edición por la migración de datum de I-42.

### Sin trabajo activo de I-65 (integrada el 2026-11-03)

La fundación de análisis estructural de I-65 ([ADR-0050](adr/0050-interoperabilidad-analisis-estructural.md); FOUNDATIONS «Structural
Analysis Model», «Structural Analysis Units Boundary» y «Structural Analysis Provider Boundary») queda disponible. Un sistema nuevo
implementa `IStructuralModelSource`, y un proveedor nuevo agrega su carpeta bajo `StructuralAnalysis/Providers/`. Al integrarse I-65, las
ramas activas se rebasan sobre el nuevo `main` antes de su propia integración. **I-64** tiene un conflicto conocido en los dos censos de
comandos (`CustomPropertiesCommandGuardTests` y `SelectiveEditorOpenTests`): ambas ramas suben el censo de 37 a 38 (`RACKRAMPAQUETE` y
`RACKPANEL`) e **I-64 lo reconcilia a 39** (R-D1). I-62 e I-66 se fusionan sin conflicto (`git merge-tree`). Todas comparten
`docs/ROADMAP.md`.

Seguimientos fuera del Freeze, registrados en [ideas-futuras](ideas-futuras.md) (sección de I-65):

- **FOLLOWUP-I65-01:** desinstalar el bundle del Autoloader borrando la carpeta no limpia las entradas que AutoCAD escribe en el registro
  de usuario. En el equipo de validación quedan, por decisión del Owner, `AssemblyMap\RackCad.Plugin` y copias históricas en
  `appdatalow`.
- **FOLLOWUP-I65-02:** guarda de productor único del `StructuralModel`.
- **FOLLOWUP-I65-03:** `RACKRAMPAQUETE` imprimiría `Valid` sin tabla (A65-F4R-07, limitación documentada).
- Ampliaciones de alcance diferidas y limitaciones de ingeniería abiertas (catálogo de RAM UNKNOWN, DIF-01, trazabilidad operativa).

### Sin trabajo activo de I-63 (integrada el 2026-10-04)

La fundación de I-63 ([ADR-0049](adr/0049-parametros-calculados-namespace-rack-y-resumen-de-proyecto.md); FOUNDATIONS «Computed Parameters &
Project Summary») queda disponible. ID23 es la vía por rack (`RackMetricRequest` y `RackComputedExpressionContext`), y los consumidores
presentan `ProjectSummary` sin recalcular. Al integrarse I-63, las ramas activas se rebasan sobre el nuevo `main` antes de su propia
integración: **I-64** tiene un conflicto textual conocido en `docs/ROADMAP.md` (su fila y la de I-63 son adyacentes tras I-60); I-52 e
I-62 se fusionan sin conflicto (`git merge-tree`).

Seguimientos fuera del Freeze, registrados en [ideas-futuras](ideas-futuras.md) (sección de I-63):

- **FOLLOWUP-I63-01** (DEV-1 de READY-06, con O-R6-1): que `ProjectPopulationAggregator` tome el soporte por sistema de las
  declaraciones de los providers, con una sola representación de la matriz D-06 y sin cambio observable.
- **O-G3-4**, obligación del primer consumidor de `RackComputedExpressionContext`: procedencia del registro, variable de proyecto fallida
  y apertura de `Create`. **R-14**: en `Full`, los Selectivos excluidos o no colocados también reciben sus métricas.
- **DEBT-I63-PROTOCOL-01**: los controles nc1 y nc2 de la verificación del Controller no discriminaron en G2 y G4. Recomendaciones para la
  iniciativa propietaria del protocolo: `Identity` y `Scope` desde campos parseados de la entrega y de la delegación, nunca desde la prosa
  del prompt.
- Opcionales diferidos: O-G3-1..5, O-R6-3 y O-R6-4.

### Sin trabajo activo de I-61 (integrada el 2026-10-01)

El protocolo de ejecución delegada de I-61 ([AUTOMATION_PLAN](AUTOMATION_PLAN.md) §16, ADR-0046) queda disponible para las iniciativas siguientes. Al integrarse I-61, la rama
activa de I-52 (que comparte `docs/ROADMAP.md`, `docs/HANDOFF.md` y `docs/adr/README.md`) se rebasa sobre el nuevo `main` antes de su propia integración.

Seguimiento formal registrado en [ideas-futuras](ideas-futuras.md) (sección de I-61): **autoverificación de la sesión principal**. `routing.md` no tiene perfil para la
sesión principal (Coordinator/Principal); una unidad futura debe fijar cómo resuelve al empezar perfil, nivel y effort requeridos, los compara con lo observable del runtime y se
detiene si está por debajo, con los modelos concretos en el catálogo mutable.

### Sin trabajo activo de I-55 ni de I-60 (ambas integradas el 2026-09-30)

Pendiente fuera de estas lineas: revisar el hallazgo de I-55 sobre los comandos directos (RACKSELECTIVO, RPB, RCT, RACKCABECERA) que ignoran la cola
«Insertar varias» y colocan una sola vista; se reporto como tarea aparte y requiere su propia iniciativa.

### (historico) I-60 se reconciliaba sobre el main con I-55 — hecho (enmienda A-1, Candidato `ae628890`, integrada)

### (historico) I-55 G16 se reconcilia sobre el nuevo main (I-52-AUTH15-C1 integrada)

Reconciliar `feature/creacion-de-vistas` (Candidato rechazado `3f06994a`) sobre el nuevo `main`: quitar `UnnamedRackNotProjectable` y el servicio `LogicalName`, conservar C16-04, actualizar las pruebas de I-55 que fijaban `Name` en la precondicion de AUTH-15,
crear un Candidato nuevo y repetir SMOKE A (rack con nombre) y SMOKE B (rack sin nombre) antes de la matriz OV-ID19.

### (historico, escrito antes del merge) I-52-AUTH15 debia acreditar este cierre e integrar con Workflow V2

Ejecutar Core Full, UI Full y builds Debug sobre el SHA limpio de cierre, publicar la rama y exigir su CI exacta 4/4
(el cierre no hereda la evidencia del Candidato `0b6abdd5`). Despues: `fetch` final conservando `origin/main` en la base
`016bf467` (si avanzo, ruta R), merge manual `--no-ff`, CI de push de `main` con cobertura, comprobacion diferida de cobertura
del Candidato, limpieza segura y tag anotado `integration/I-52-AUTH15` con `Workflow: V2` que **nombre la excepcion de identidad**
de la validacion en host. Solo entonces se marca `integrada` en ROADMAP y se reconcilia I-55 G15 (sin cherry-pick).

### I-59 debe acreditar este cierre e integrar con Workflow V2

Ejecutar Core Full, UI Full y builds Debug sobre el SHA limpio de cierre, publicar la rama y exigir su CI
exacta 4/4. Despues: fetch final conservando `origin/main` en la base verificada, merge manual `--no-ff`,
CI de push de `main` con cobertura, revalidacion de cobertura del Candidate, cleanup seguro y tag anotado
`integration/I-59`. Si `main` avanza antes del merge, aplicar ruta R; si falla CI post-merge, conservar rama
y worktrees y corregir desde I-59. I-55 G14 no consume por cherry-pick y sigue bloqueado hasta el receipt.

### I-57 debe publicar este cierre, integrar y verificar su recibo V1 excepcional

Publicar el Closure SHA documental y exigir su CI exacta 4/4. Despues: fetch final con `origin/main` aun en
`a61850a6095cf8ebc7d9d92eab6dbbcc2343a6d1`, merge manual `--no-ff`, push de `main`, T3 sobre el `MERGE_SHA`,
coverage del merge, cobertura diferida del Candidate, tag anotado e inmutable `integration/I-57`, desbloqueo de
I-52/I-55 y cleanup seguro. Si cualquier compuerta falla, conservar rama/worktree y reparar desde I-57; nunca
force-push ni commit directo en `main`.

Compatibilidad documental: I-57 es grandfathered V1, pero las secciones HANDOFF 8–12 citadas por ese workflow ya
no existen. Este cierre usa las secciones vivas 1 resultado/estado, 2 evidencia/Owner, 3 limites/riesgos,
4 integracion/consumers/cleanup y 5 verificacion/recuperacion, sin recrear numeracion historica artificial.

### I-56 está cerrada; Workflow V2 está efectivo

La ronda correctiva se integró el 2026-09-17 y la pausa de reclamos terminó ese día. No queda ningún
paso; el registro es el tag `integration/I-56`.

```text
CORR_CANDIDATE_SHA           = 06aa6f4d4f6928a606d28b416b1645580733d3bd
CORR_CLOSURE_SHA             = ab3c48d45ae2f097f953674c70e14ed158699bf7
CORRECTIVE MERGE             = ac64b0f5b9b71fca1aae1c075c2caf63b2993097
WORKFLOW_V2_EFFECTIVE_SHA    = 8a021fb67c16dfccd6afc18448ea7e6a71a32364
ACTIVATION PAUSE             = ENDED 2026-09-17T22:30:00Z
WORKFLOW V2                  = EFFECTIVE
```

### I-53D E3 quedó INTEGRADA y, con ella, la línea I-53 queda COMPLETA. Las demás iniciativas abiertas siguen en sus ramas.

**I-53D — ID6 REUSE + ID7 BATCH DISTRIBUTION — Entrega 3 (Dinámico UI) — INTEGRADA el 2026-09-13.** `G0` (reclamo y
bootstrap) y `G7` cerrados, Candidato `E3-C` **PASS** —tras un primer intento **BLOCKED** porque `main` avanzó durante la
validación, y la orden `E3-C.1`, que rebasó la rama sobre la integración de I-54—, validación del Owner `E3-V` **PASS** y
cierre documental `E3-I`; integración con merge `--no-ff`. No queda ningún pendiente **de alcance de E3** ni ninguna unidad
de la línea por reclamar.

```text
I-53D / E3:
  Dinámico UI = DELIVERED

Source (ModuleId)                              = DELIVERED
ModuleTargets (una / varias / todas)           = DELIVERED
Copias independientes + todo o nada            = DELIVERED
Un recompute por operación                     = DELIVERED
Presets «Personalizada N»                      = RETIRED (OD-8)
L-1                                            = CLOSED
DynamicRackRebuild + informe visible (OD-2.b)  = DELIVERED
Invalidación por generación                    = DELIVERED
Dibujo / RACKEDITAR / save-reopen / BOM        = VALIDATED (E3-V)

Línea conceptual I-53:
  E1 = INTEGRATED + CLOSED
  E2 = INTEGRATED + CLOSED
  E3 = INTEGRATED (CLOSED tras las compuertas posteriores al merge y la limpieza)
  I-53 conceptual line = COMPLETE
```

```text
BASE_MAIN_SHA       = ba497f14581d81e83a27514852d6ec082ff57635   (merge de I-54; base del rebase de E3-C.1, sin avance al integrar)
CLAIM_SHA           = 0b091d64252aef611b4a7708aa8702bf556ed904   (Claim-Id 352cdd81-8efa-4d72-9423-44bed452ae39; historia rebasada, original c5a1404)
BOOTSTRAP_SHA       = c5606787272630460965c500e14bc9dc5370bc87   (historia rebasada; original aa0f817)
G7_DYNAMIC_UI_SHA   = a57bd506172bc70e6f415146dae245662baabd28   (historia rebasada; original d280197)
E3_CANDIDATE_SHA    = a57bd506172bc70e6f415146dae245662baabd28   (= G7 rebasado; CI de push 34800174492)
CLOSURE_DOCS_SHA    = este mismo commit (docs-only; NO reemplaza al candidato)
MERGE_SHA           = PENDING hasta el merge
```

Los SHAs originales de cada gate siguen siendo la autoridad de su evidencia de gate; el mapa del rebase y el `range-diff`
están en el [contrato de I-53D](initiatives/I-53D-cabeceras-multidestino-dinamico.md) §14 y en el
[registro de I-53](automation/decisions/I-53.md) §13.

**Qué quedó en `main`.**

- **Ventana del Dinámico** (`RackDynamicSystemWindow.xaml(.cs)`): el panel «Reutilizar cabecera» dentro de «Módulo
  seleccionado», bajo «Editar cabecera», con el texto del origen, «Tomar como origen», «Cabeceras destino» y «Aplicar
  origen a destinos», y el informe de la última reconstrucción en la banda de estado.
- **Un solo gesto para EDIT y DISTRIBUTE** (`RunHeaderBatch`): la ventana recoge la intención y Application prepara, aplica,
  recomputa una vez y produce el Outcome; sin confirmación, porque el plan del Dinámico no produce avisos.
- **L-1** por `ShowHeaderConfigurator`: sobre una copia, en editor avanzado para una cabecera ya personalizada y leyendo el
  resultado real.
- **Presets retirados** y «Configuración de cabecera» como procedencia (resuelve **N-03**); «Calculada» sin cambios
  (**N-02**).
- **Reconstrucción** solo por `DynamicRackRebuild` (`RestoreStandard` para «Restaurar layout») y retirada del par ordinal de
  `DynamicEditorDesignAssembler`.
- **Pruebas**: D-26..D-39 —44 de UI nuevas—, `Fact5` (x2) y `DynamicEditorDesignAssemblerTests` reapuntados sin relajar,
  `Fact3` con una aserción aditiva y el censo de la ventana con ocho `x:Name` nuevos.

**Coordinación con las demás iniciativas.** En los preflights de G7, E3-C, E3-C.1 y E3-I ninguna rama activa tocó
`RackDynamicSystemWindow.xaml(.cs)` ni `DynamicEditorDesignAssembler.cs`. I-54 se integró durante E3-C sin archivos
productivos comunes; su único cruce —las filas de ROADMAP— se resolvió en el rebase conservando ambas. **I-55**
(`feature/creacion-de-vistas`, reclamo y bootstrap) deja para su G1 medir el cruce con la ventana y el ensamblador del
Dinámico: al reanudar, lo mide contra este `main`.

**Lo que I-53D dejó expresamente fuera**: el Selectivo; Push Back; el núcleo compartido y `RackModuleReconciliation`;
persistencia, DTO y `SchemaVersion`; biblioteca, plantillas y portapapeles; los overrides por línea y **L-2**. Siguen sin
corregir en [ideas-futuras.md](ideas-futuras.md) **L-2..L-6**, **L-8..L-14**, **N-02** y **N-04**, y se añaden **N-05**
—comentarios y XML-doc de `src` y `tests` que aún citan el par ordinal retirado— y **N-06** —la reconstrucción tras un
fallo de recomposición (§3)—. Los dos tocarían `src` o `tests`, y el Candidato ya estaba fijado. Las menciones del par en
bloques anteriores de este documento (I-21, I-35, I-53 E1) describen el estado de su momento.

**I-54 queda como historia.** Sus compuertas posteriores al merge pasaron después de escribir lo de abajo: CI de `push`
del `MERGE_SHA` `ba497f14...` 4/4 con el artifact `rackcad-coverage-cobertura` (corrida **34798887440**), y cobertura del
Candidato `02987bd` por dispatch (**34798910629**, `success`, SHA verificado = el Candidato, con su artifact). Su rama y su
worktree ya se retiraron.

**I-54 — ID24 Custom Properties Foundation — INTEGRADA el 2026-09-13.** Consensus Freeze con ADR-0039 aceptado, G3..G7
completos y aceptados por el Coordinador, Candidato G8 `02987bd`, validación del Owner G9 **PASS** y cierre documental e
integración G10 con merge `--no-ff`. No queda ningún pendiente **de alcance de I-54**.

```text
I-54:
  Custom Properties Foundation = DELIVERED

Proyecto (NOD)                                  = DELIVERED
Rack (sobre por vista)                          = DELIVERED
Autoridad por RackId y solo lectura con motivo  = DELIVERED
Unificación segura                              = DELIVERED
Ejecutores físicos                              = DELIVERED
RACKPROPIEDADES / RPR y ventana                 = DELIVERED
Dibujo / RACKEDITAR / copias / guardar-reabrir  = VALIDATED (OV-01..OV-14)
```

```text
BASE_MAIN_SHA    = 104ef3a1b1df249d6e0a56dc4ad3846912b24f12   (merge de I-53S E2; sin avance al integrar)
CLAIM_SHA        = 40d09b2455b7a58cc06dd53b15227f7eb6015d48   (Claim-Id d4b871e9-8a5d-4e67-bc11-a8f3c023788e; historia rebasada)
BOOTSTRAP_SHA    = f2a48f8c7cc910536e90919995f103d5d44a9e38
FREEZE_SHA       = c5662e2e4bb83cf56d400231d7484721c6126708   (ADR-0039 aceptado; historia rebasada)
G3_SHA           = 8c19c5d7880f9d29a44f00a28e08c00911276cd0
G4_SHA           = 00101447ba7e7ee2266a418a67a2aafd5db6d411   (G4B; G4A = 3635c0f)
G5_SHA           = 0572be4059ed781a58aadb2bf687dabc26dbba4e
G6_SHA           = deca1e027c18e3d4b2210168ecb8193cfecaa9ea
G7A_SHA          = 5c16ae8a8134e3b956459bd91ba15d097a24fc34
G7_SHA           = 18cf2dcc55c1eb0f0c826e1716a43a2ae0a7cf71
CANDIDATE_SHA    = 02987bd18ef0904a0332556928503a9afaeddcd1   (= G7-CLOSE; CI de push 34794374450)
CLOSURE_DOCS_SHA = este mismo commit (docs-only; NO reemplaza al Candidato)
MERGE_SHA        = PENDING hasta el merge
```

Los SHAs de gate de arriba son los de la historia rebasada que entra en `main`. Los originales de cada gate, que siguen
siendo la autoridad de su evidencia, y los mapas de los rebases de G4 y G7 están en el
[contrato de I-54](initiatives/I-54-propiedades-personalizadas.md) y en el
[registro de I-54](automation/decisions/I-54.md) §14 y §18.

**Qué quedó en `main`.**

- **Application** (`CustomProperties/` y `Persistence/CustomProperties*`): documento, id, store tri-estado, resultados
  tipados, validación de nombres y valores, mutaciones por id, guarda de escritura, autoridad por `RackId`, forma
  canónica, estado mostrado e intent de unificación, workspace, preflight y commit con plan completo.
- **Sobre**: `RackEmbedDocument.CustomProperties` (`JsonElement?`), heredado por `Compose` y reescrito solo por
  `WithCustomProperties`, sin cambiar `CurrentSchemaVersion`.
- **Plugin**: `CustomPropertiesData`, `CustomPropertiesExecutor` y `RackPropiedadesCommands`.
- **UI**: `RackCustomPropertiesWindow` y la entrada `RACKPROPIEDADES`/`RPR` de `RackCommandReference`; `README.md` lista
  el comando.
- **Pruebas**: Core T-STO, T-CHR, T-ENV, T-CPY, T-MUT, T-AUT, T-PRJ y guardas T-GRD-01..08; UI U-01..U-10 y los censos
  de ventanas y de ayuda.

**Coordinación con las demás iniciativas.** I-49 (su G6 en la rama), I-52 (Proposal V9) e I-53D (su G7, la UI del
Dinámico) no comparten archivos con I-54. Quien integre después vuelve a medir los censos de T-GRD-08 (§3) y el de
llamadas a `Compose` de T-GRD-02, que I-52 prevé llevar de 7 a 8.

**Lo que I-54 dejó expresamente fuera**: lo enumerado en §1; los hallazgos **F-01..F-13** del Discovery, los
residuales **F-14a** y **F-14b** (§3) y la mejora de D-11.6 siguen en [ideas-futuras.md](ideas-futuras.md) sin
corregir, junto con **F-15** (tabla de comandos de `despliegue.md` y guía de uso). Ningún ajuste del Owner a los
números de los límites (OQ-02) consta registrado; el código aplica los valores de la Proposal V5 (D-05).

**I-53S E2 queda como historia.** Sus compuertas posteriores al merge pasaron después de escribir lo de abajo: CI de
`push` del `MERGE_SHA` `104ef3a...` 4/4 con el artifact `rackcad-coverage-cobertura` (corrida **34789059249**), y
cobertura del Candidato `e528ef2` por dispatch (**34789286954**, `success`, con su artifact). Su rama y su worktree ya
se retiraron.

**I-53S — ID6 REUSE + ID7 BATCH DISTRIBUTION — Entrega 2 (Selectivo UI) — INTEGRADA el 2026-09-13.** `G0` (reclamo y
bootstrap) y `G5` cerrados, Candidato `E2-C` **PASS**, validación del Owner `E2-V` **PASS** y cierre documental `E2-I`;
integración con merge `--no-ff`. No queda ningún pendiente **de alcance de E2**; la UI del Dinámico es alcance de I-53D, no
deuda de E2.

```text
I-53S / E2:
  Selectivo UI = DELIVERED

Source (dirección)                        = DELIVERED
PostTargets × TargetFondos                = DELIVERED
Batch apply + confirm/cancel              = DELIVERED
Outcome / informe                         = DELIVERED
N-01                                      = DELIVERED
RR-01 UI                                  = DELIVERED
L-7                                       = CLOSED
Dibujo / RACKEDITAR / save-reopen / BOM   = VALIDATED (E2-V)

I-49:
  G10 puede reanudarse SOLO después del cleanup de I-53S;
  debe rebasar/reconciliar con main y volver a localizar Describe.

I-53D:
  NOT CLAIMED
  siguiente unidad de la línea I-53

Línea conceptual I-53:
  E1 = CLOSED
  E2 = INTEGRATED (CLOSED tras las compuertas posteriores al merge y la limpieza)
  E3 = PENDING
```

```text
BASE_MAIN_SHA       = 1b091bedafceb67ca57054a9eb3bf5259efff774   (merge de I-53 E1; sin avance al integrar)
CLAIM_SHA           = fddbffecf67105eb7924f3fa4cc7fdf015def2fc   (Claim-Id 28b64301-c860-4fda-8ad8-4b3771995aae)
BOOTSTRAP_SHA       = 6ac42caf5cfa5c936d5bdc65bfd62cb8e04c2c4f
G5_SELECTIVE_UI_SHA = e528ef20007256f903dc87604209e8ae891698d0
E2_CANDIDATE_SHA    = e528ef20007256f903dc87604209e8ae891698d0   (= G5)
CLOSURE_DOCS_SHA    = este mismo commit (docs-only; NO reemplaza al candidato)
MERGE_SHA           = PENDING hasta el merge
```

**Qué quedó en `main`.**

- **Ventana del Selectivo** (`RackSelectiveWindow.xaml(.cs)`): el panel «Reutilizar cabecera» entre «Restablecer poste»
  y «Fondos destino» —ahí y no después, porque el pin de I-43 exige «Fondos destino» justo antes de «Tramo»—, con el
  texto del origen, «Tomar como origen», «Postes destino» (mismo patrón de popup que «Fondos destino») y «Aplicar origen a
  destinos».
- **Un solo gesto para EDIT y DISTRIBUTE** (`RunHeaderBatch`): la ventana recoge la intención, cruza la frontera C4,
  declara la resolución vigente con una generación propia que avanza en cada recompute (RR-01) y pregunta por
  `SelectiveCabeceraHeightPrompt`; PREPARE, el plan, las copias, el Outcome y la escritura son de Application.
- **N-01** por `ShowHeaderConfigurator`, que fija el modo por la propiedad pública del ViewModel y lee la configuración
  realmente efectiva al cerrar el configurador.
- **L-7 y la regla del peralte**: la ventana ya no escribe `PostPeraltes` en «Personalizar»; `ApplyCabeceraToTargets`
  (opción A) queda solo para «Restablecer poste», su llamador productivo, y para las pruebas de I-43.
- **Pruebas de UI**: S-23 (mitad WPF), S-27..S-32, L-7, origen y destinos y la re-medición C2-4 de I-52 (editor igual al
  documento reabierto); censos ampliados sin relajar —siete `x:Name` nuevos, «Aplicar origen a destinos» como frontera C4 y
  «Tomar como origen» como no frontera—.

**Coordinación con I-49 (archivo caliente).** `HOTFILE_OWNER_NOW = I-53S` hasta completar la limpieza de esta rama;
`I-49 G10` sigue **bloqueado** hasta entonces. En los preflights de G5, E2-C, E2-V y E2-I la rama de I-49 **no** tocó
`RackSelectiveWindow.xaml(.cs)`. I-49 se libera solo después de: merge de I-53S, CI posterior al merge, cobertura del
`MERGE_SHA`, cobertura del Candidato y limpieza completa. Tras eso, I-49:

1. hace `fetch --prune`;
2. reconcilia o rebasa sobre el nuevo `main` conforme a [WORKFLOW.md](WORKFLOW.md);
3. vuelve a localizar `Describe(PropertyId, string)`;
4. verifica P23.13 y D21 contra la ventana resultante;
5. corre sus RED y guardas;
6. solo entonces edita.

Nada de esto se hace desde I-53S, que no toca la rama de I-49.

**Continuación de la línea (OD-6 B′).**

```text
I-53D:
  feature/cabeceras-multidestino-dinamico
  NOT CLAIMED — siguiente unidad de la línea I-53
  implementa G7 + L-1 + retirada de presets + informe de reconciliación
```

- **I-53D** queda habilitada conceptualmente, pero arranca en una **sesión separada**: G0, reclamo propio desde
  `origin/main` por el caso (d) con OD-6, worktree, fila de ROADMAP y bootstrap propios y preflight actualizado. Lo que su
  G7 cablea está descrito abajo, en el bloque de E1.

**Lo que I-53S dejó expresamente fuera**: el Dinámico; Push Back; Application y el núcleo compartido; persistencia, DTO y
`SchemaVersion`; biblioteca, plantillas y portapapeles de configuraciones; y **L-2**, que sigue fuera de toda la línea. Los
hallazgos **L-2..L-6**, **L-8..L-14**, **N-02** y **N-03** siguen **sin corregir** en
[ideas-futuras.md](ideas-futuras.md), y se añade **N-04**: el comentario XML de `ResolvedCabeceraFondo` todavía atribuye a
`ApplyCabeceraToTargets` la profundidad guardada, que desde G5 impone PREPARE. Es solo un comentario y el Candidato ya
estaba fijado, así que no se tocó `src`.

**I-53 E1 queda como historia.** Sus compuertas posteriores al merge pasaron después de escribir lo de abajo: CI de `push`
del `MERGE_SHA` `1b091bed...` 4/4 con su artifact de cobertura (corrida **34770347066**), cobertura por dispatch sobre ese
`MERGE_SHA` (**34770880954**) y cobertura del Candidato `f271fd5` por dispatch (**34772075585**; SHA pedido = checkout =
SHA medido). La rama y el worktree de E1 se retiraron **antes** de esa última comprobación: el Coordinador lo registró como
desviación de proceso y la completó con la orden E1-I.1, que pasó. Constancia en el
[registro de I-53](automation/decisions/I-53.md) §12.1.

**I-53 — ID6 REUSE + ID7 BATCH DISTRIBUTION — Entrega 1 (fundación) — INTEGRADA el 2026-09-13.** `G0`–`G2` (freeze),
`G3`, `G4` y `G6` cerrados, Candidato `E1-C` **PASS**, validación del Owner `E1-V` **PASS** y cierre documental `E1-I`;
integración con merge `--no-ff`. No queda ningún pendiente **de alcance de E1**; la capacidad de usuario es alcance de
I-53S e I-53D, no deuda de E1.

```text
I-53 / E1 = INTEGRATED + CLOSED

ID6/ID7 contract                              = FROZEN
ADR-0037                                      = ACCEPTED

Shared foundation                             = IN MAIN
Selective Application foundation              = IN MAIN
Dynamic Application/reconciliation foundation = IN MAIN

UI capability                                 = NOT YET DELIVERED

Next:
I-53S → Selectivo UI
then
I-53D → Dinámico UI
```

```text
BASE_MAIN_SHA    = f8deb675c6d1ef0e64693b157d69c4cc170d7b24   (base de G2-F; sin avance al integrar)
CLAIM_SHA        = f317ea947daa1c0fdff1cc8fcc13ef4b5ebc1258   (reclamo tras el rebase de G2-F; el original fue e1d5996)
G2_FREEZE_SHA    = 5efaf7e1ecf8b070e06e4bd6fe8aca179afda847
G3_SHARED_SHA    = 4e00a273e22634cb3abbc1b3fb3778edf49dbc7e
G4_SELECTIVE_SHA = 7de424e4f0f69f6e2fb18fd7c2e018479aab3fbe
G6_DYNAMIC_SHA   = f271fd578b3e583f1261d9f30e97d90a838bb7fe
E1_CANDIDATE_SHA = f271fd578b3e583f1261d9f30e97d90a838bb7fe   (= G6)
CLOSURE_DOCS_SHA = este mismo commit (docs-only; NO reemplaza al candidato)
MERGE_SHA        = PENDING hasta el merge
```

**Qué quedó en `main`, como fundación sin llamador.**

- **Núcleo compartido** (`Application/Systems/Shared`, G3): el Snapshot captura el valor actual de la cabecera origen y
  entrega una copia nueva por destino con el clon canónico; Plan y Outcome son formas cerradas con constructores
  internos, así que la UI no puede fabricar un resultado.
- **Selectivo** (`Application/Systems/Selective`, G4): `SelectiveHeaderBatchPlanner.Prepare` resuelve origen, destinos
  `TargetFondos` × `PostTargets`, omisiones y rechazos sin mutar nada, y `SelectiveEditorState.ApplyHeaderBatch` asigna
  las copias preparadas solo si la firma —generación del sistema resuelto incluida— sigue igual.
- **Dinámico** (`Application/Systems/Dynamic`, G6): `DynamicHeaderBatch.Prepare` / `Apply` por `ModuleId`, con la
  firma `ModuleId:Kind` + generación y un recompute; `DynamicRackRebuild` reconstruye, reconcilia por `ModuleId + Kind` e
  informa, y avanza la generación descartando el origen y los destinos explícitos recordados.

**Continuación de la línea (OD-6 B′).**

```text
I-53S:
  feature/cabeceras-multidestino-selectivo
  pendiente de claim/bootstrap tras E1-I
  implementa G5 + N-01

I-53D:
  feature/cabeceras-multidestino-dinamico
  pendiente después de integrar I-53S
  implementa G7 + L-1 + retirada de presets + reconciliation reporting
```

- **I-53S (G5)** cablea el planner y `ApplyHeaderBatch` en la ventana del Selectivo: frontera C4 fuera del
  `DeferRecompute` del lote, precondiciones RR-01 antes de PREPARE, la resolución para MUTATE leída **antes** de abrir el
  ámbito diferido, un recompute por operación confirmada, retirar de la ventana la copia de la regla del escalar de
  peralte y N-01 (S-31); pruebas S-27..S-32. **Preflight de archivos calientes obligatorio**: I-49 puede tocar
  `RackSelectiveWindow.xaml.cs`.
- **I-53D (G7)** cablea `DynamicHeaderBatch`, sustituye en la ventana el par ordinal `SnapshotHeaderFondos` /
  `RestoreHeaderFondos` por `DynamicRackRebuild` y muestra su `Describe()`, retira los presets «Personalizada N» (OD-8),
  resuelve L-1 y reapunta `Fact5` (x2) y `DynamicEditorDesignAssemblerTests` a la reconciliación **sin relajarlos**;
  pruebas D-26..D-39. D-23 dejó caracterizado que una reconstrucción del Dinámico **hoy** pierde los overrides por línea:
  comportamiento histórico, no una golden de L-2.
- Cada una se reclama desde `origin/main` por el caso (d) con OD-6 como autorización, con su propio bootstrap, fila de
  ROADMAP, Candidato, Owner Validation, integración y limpieza, bajo el contrato congelado de I-53 y el mismo
  [registro de decisiones](automation/decisions/I-53.md).

**Lo que I-53 E1 dejó expresamente fuera**: toda ventana, XAML y prueba de UI; el Plugin; G5 y G7; **L-2** de Push
Back, que sigue fuera de toda la línea; formato persistido, DTO y `SchemaVersion`. Los hallazgos laterales **L-2..L-6**,
**L-8..L-14**, **N-02** y **N-03** siguen registrados **sin corregir** en [ideas-futuras.md](ideas-futuras.md).

**I-50 queda como historia.** Sus compuertas posteriores al merge pasaron después de escribir lo de abajo —CI del
`MERGE_SHA` `f8deb675...` 4/4 con su artifact de cobertura y cobertura diferida por dispatch— y rama y worktree se
retiraron; constancia en el [registro de I-53](automation/decisions/I-53.md) §10.2.

**I-50 — Cotas independientes por vista (ID1) — INTEGRADA el 2026-09-12.** Gates cerrados en el orden aprobado
por el Coordinador —`G0`/`G1`, `G2`/`G2A`, `G4`, `G5`, `G6`, `G3` y `G7`— y `G8` en curso con este cierre
documental; integración con merge `--no-ff`. No queda ningún pendiente **de alcance**; lo que quedó fuera está
abajo y en [ideas-futuras.md](ideas-futuras.md), y no es deuda de I-50.

```text
I-50 = IMPLEMENTED / VALIDATED / READY FOR INTEGRATION

BASE_MAIN_SHA          = a4d88f18a1f42263d366c44dc05dd18a6786f152
PROPOSAL_V1.2_SHA      = 0e91c52f41f26b3302af8cabd9dd8b293f2d3cbd   (FROZEN, sin cambio)
CHARACTERIZATION_SHA   = 974c70916dd9db538b72b21439741e259a674e4e   (G4 Paso 1)
MODEL_POLICY_SHA       = fb039e1eed4f7caac7288901078cd3ff54fa0a59   (G4)
DRAW_SHA               = 11c04db1ba596ba974ca6dcbf096e9882a15d54c   (G4)
G5_FINAL_SHA           = a4806ff4ca0e563b0496908fedb8f21d569ec9c5   (G5)
PUSHBACK_COMPOSITE_SHA = 8ceb3a72c093b511d4f128510e2f4bfd07b78138   (G6)
FINAL_CANDIDATE_SHA    = 6cd2970c36a906cb9e784797008bed5e8111e433   (G3; Candidate de G7)
CLOSURE_DOCS_SHA       = este mismo commit (docs-only; NO reemplaza al Candidate)
MERGE_SHA              = PENDING hasta el merge

Coordinator = AGREED    Architect = AGREED    Owner ADR = ACCEPTED
Automated Candidate = PASS    Owner Validation = PASS
```

**Qué quedó operativo en `main`.**

- **Modelo y regla** (G4): `DimensionViewVisibility` en Domain y `DimensionViewPolicy` en Application
  (`EffectiveDetail` para dibujar, `FromEditor` para editar); los emisores dibujan cada vista con su detalle
  efectivo.
- **Persistencia** (G5): la política viaja por diseño, DTO, resolvers y sitios de copia de los tres sistemas;
  `RACKEDITAR`/Actualizar, guardar y reabrir, las vistas enlazadas y el re-estampado de la duplicación conservan
  el entero exacto.
- **Push Back compuesto** (G6): `C-15`, en `PushBackCompositeStructure.CopySharedStructuralIntent`, lleva la
  política a los lados A y B.
- **Editores** (G3): tres casillas por ventana. Solo un gesto del usuario las marca como tocadas —cargar,
  recargar, recalcular o cambiar nivel o estilo no—, y `FromEditor` conserva los bits desconocidos de la política
  cargada.

**Interacción con I-51**, integrada en `main` mientras I-50 seguía en su rama: sin archivos productivos comunes.
La nota de I-51 —quien integre I-50 debe conservar el campo en el round-trip de la duplicación— queda cubierta
por T-15: el re-estampado authored del Selectivo conserva el entero exacto y un legacy sigue legacy, y el sobre de
Dinámico y Push Back conserva el JSON del diseño byte a byte.

**Integración sin rebase final, por orden del Coordinador** ([decisión](automation/decisions/I-50.md) §9).
WORKFLOW §4.5 prescribe rebasar y validar el SHA rebasado; aquí `origin/main` avanzó con I-51 y la orden fue
`git merge --no-ff` sin rebase, con guard de producto —el contenido productivo propio de I-50 en el merge debe ser
idéntico al del Candidate— y validación local del árbol combinado antes del push de `main`, sin repetir la Owner
Validation mientras no haga falta una resolución productiva.

**Lo que I-50 dejó expresamente fuera** (`CD-09`; registrados **sin corregir** en
[ideas-futuras.md](ideas-futuras.md)): **H1** Push Back no tiene control de estilo de cota y cada recálculo
escribe `DimensionStyle = null`; **H2** el lateral de Push Back envía la posición en la lista de cortes y el Plugin
la lee como índice de poste; **H3** los bloques anónimos `*D` de las cotas no se encolan para purga al cancelar
una inserción ni en `EraseViewBlocks`; **H4** `HeaderRunPlan.PlacedClone` no copia los campos de texto ni de
cota; **H5** el Dinámico descarta un estilo de cota guardado que el DWG no tiene; **H6** el BOM del Selectivo
calcula las cotas laterales y las descarta; **H7** tres comentarios desfasados. Tampoco: nivel de detalle por
vista, cotas nuevas ni corregir la huella de `RACKLAYOUT`.

**Desviación de proceso, registrada sin minimizar:**

```text
PROCESS_DEVIATION I-50/G5-01

SHA:
94220fbb73c51f6b844713e1e89f5bea8a8d7fca

Hecho:
un SHA fue publicado antes de conocer que CI fallaba.

Fallo:
2 pruebas de pines JSON por CRLF Windows vs LF Linux.

Impacto:
test portability only; no defecto productivo demostrado.

Corrección:
695d34b, test-only, normalización CRLF→LF antes del hash.

Historia:
preservada; sin force-push.

Candidate final:
no afectado.
```

**I-51 queda como historia:**

**I-51 — ID15 — RACKDUPLICAR: múltiples racks origen — INTEGRADA y CERRADA el 2026-09-12.** `G0`–`G5`
cerrados, Candidato `G6` **PASS**, validación del Owner `G7` **PASS TOTAL** y cierre documental `G8`;
integración con merge `--no-ff`. No queda ningún pendiente **de alcance** de esta iniciativa; lo que quedó fuera
está abajo y en [ideas-futuras.md](ideas-futuras.md), y no es deuda de I-51.

```text
BASE_MAIN_SHA            = a4d88f18a1f42263d366c44dc05dd18a6786f152
CLAIM_SHA                = 3ffd2ca21778b29bd5ccac2e6d171971769ad8ca
BOOTSTRAP_SHA            = 5a5c12aaf04bb9f3edfd861aad9fc266dfb89cf2
G1_SHA                   = c6fbfbccfc898764ffa71793070237bd6f824b8d   (Discovery)
G2_SHA                   = c4cc2e49ce6de79b745ba5c2ced61c2c7572f307   (contrato y decisiones)
G3_SHA                   = 4c79e4a46b2adf45aee87ffb399c786f25d5d274   (RackDuplicationPlan + T1-T15)
G4_SHA                   = f8cf4c9f2024f3494d977f4bfbd2c2f9816b8c73   (restamp con Guid + G-R1..G-R6)
G5_SHA                   = cd96c1b86cdcb3ed02fc1fa4ecd73c3b00d4a29e   (cableado multiorigen)
FUNCTIONAL_CANDIDATE_SHA = cd96c1b86cdcb3ed02fc1fa4ecd73c3b00d4a29e
CLOSURE_DOCS_SHA         = este mismo commit (docs-only; NO reemplaza al candidato)
MERGE_SHA                = PENDING hasta el merge
```

**Qué quedó operativo en `main`.** `RACKDUPLICAR` sigue siendo COPY para racks —punto base, destinos,
`Multiple` por defecto, `Unica`, Enter/Esc— pero sobre una **selección múltiple**:

- **Fases**: ACQUIRE → SNAPSHOT → PREFLIGHT → punto base → por destino PREPARE → MUTATE. La selección se lee en
  **una** transacción de lectura; `RackDuplicationPlan.Build` clasifica, agrupa y deduplica; un **ensayo** de
  re-estampado por definición corre antes del punto base; y cada destino asigna identidades
  (`CreateDestinationAssigner` → `Next()`), re-estampa **todas** sus definiciones y escribe todo en **una**
  transacción. Después del commit solo hay mensajes.
- **Qué se copia**: solo las referencias seleccionadas en Model Space; lo demás se ignora con aviso.
- **Cómo se agrupa**: por RackId o, para un sobre legacy sin RackId, por definición; un grupo con kinds, nombres
  o —en el Selectivo— diseños authored divergentes **falla cerrado** y pide reconciliarlo con `RACKEDITAR`.
- **Qué recibe cada copia**: un `NewRackId` y un nombre comunes a todas sus vistas; cada definición se clona
  **una** vez y cada referencia seleccionada se recrea sobre el clon de **su** definición, en su posición más el
  desplazamiento del destino, con su rotación, escala y capa.
- **Qué no se toca**: los vínculos a variables de proyecto viajan con el mismo `VariableId`; ni el registro ni
  el origen se escriben.
- **Guardas del Plugin** (texto, ADR-0003): `G-R1`..`G-R6` y la guarda de cableado de G5, en
  `SelectiveDuplicationFailClosedTests` y `PushBackRoundTripSourceGuardTests`. Leen el **código** con
  comentarios y literales enmascarados (`PluginSourceCode`), no líneas: una refactorización honesta no las rompe
  y una deshonesta escrita de otra forma no las pasa.

**Lo que I-51 dejó expresamente fuera**: RACKMIRROR (**ID16**), **ID19**, **ID21**, **ID22B**, expandir a vistas
hermanas, Paper Space y cross-space, cross-DWG y WBLOCK, copiar propiedades de la referencia más allá del conjunto
histórico, `RACKLAYOUT`/`RACKRELLENAR` y un `UNDO` especial. **L-1..L-4** siguen registrados **sin corregir** en
[ideas-futuras.md](ideas-futuras.md). El texto de ayuda de `RACKAYUDA` (`RackCommandReference`, opcional en el
contrato) sigue describiendo la copia de **un** rack.

**Interacción conocida con I-49 e I-50**, ambas en sus ramas y sin integrar al cerrar I-51; ninguna toca archivos
productivos de I-51. **I-50** —cotas por vista— guarda su política en el **diseño** del rack (rack × tipo de vista,
nunca en la referencia), así que viaja con el re-estampado de la copia; si se persiste en el authored del
Selectivo, entra además en la comparación de autoridad entre vistas hermanas que usa el plan. Quien integre I-50
debe conservar ese campo en el round-trip de la duplicación. **I-49** —motor de expresiones— declara que
duplicar y re-estampar no cambian. Con ambas, los conflictos previstos son solo documentales: la fila de ROADMAP y
el final de `ideas-futuras.md`.

**I-48 queda como historia:**

**I-48 — Generic Linked Property Editing — INTEGRADA y CERRADA el 2026-09-12.** `G1`–`G4H` cerrados,
validación del Owner **PASS**, Candidato aprobado e integrado con merge `--no-ff`. No queda ningún
pendiente **de alcance** de esta iniciativa; lo que quedó fuera está en
[ideas-futuras.md](ideas-futuras.md) y no es deuda de I-48.

```text
BASE_MAIN_SHA            = e8ed2bcc3ad32b9418be3e98d26f3fcbfeee5918
FUNCTIONAL_CANDIDATE_SHA = b0547990f9ffcbd015feed9a9efa95c9ff3b24b5
CLOSURE_DOCS_SHA         = este mismo commit (docs-only; NO reemplaza al candidato)
MERGE_SHA                = PENDING hasta el merge
Proposal V8 SHA          = 32e37500766212e685d617c462f32e616c65f104   (FROZEN, sin cambio)
```

**Qué quedó operativo en `main`.** Un control de edición vinculable **reutilizable**: el mismo campo
acepta `6` o `=Holgura General`, con autocompletado de las variables compatibles, sin auto-selección, y
con desambiguador obligatorio cuando dos variables comparten nombre. Lo consumen **dos** propiedades
reales del Selectivo —`verticalClearance` y `palletTolerance`—, ambas dentro del protocolo pendiente /
comprometido de I-43, y ambas reconciliadas contra el documento `authored` por un solo reconciliador en
vez de por la ventana. La semántica de I-47 y ADR-0034 no cambió.

**Lo que I-48 dejó expresamente fuera**: fórmulas (**ID22B**), referencias rack a rack (**ID21**),
generalizar el mecanismo a los otros sistemas (Dinámico, Push Back, Cama de rodamiento, Cantilever),
reescribir editores completos, migración de dibujos y unificación de `ClearHeight`.

**I-47 sigue siendo su base, y queda como historia:**

**I-47 — Variables de proyecto (ID22A) — INTEGRADA y CERRADA el 2026-09-09.** `G1`–`G18` verdes,
validación del Owner **PASS**, Candidato aprobado e integrado con merge `--no-ff`. No queda ningún
pendiente de esta iniciativa: ni funcional, ni de proceso.

```text
PRE_MERGE_MAIN_SHA       = 306e18ed4676e5e96b54d59402c9a230efb137d3
FUNCTIONAL_CANDIDATE_SHA = af572393dab5c755a8f272c746bdce20848b7dd0
CLOSURE_DOCS_SHA         = 31d7f3b44d503f32c1b40c809532d5e7193e8a75   (docs-only; NO reemplaza al candidato)
MERGE_SHA                = 507921f4839f59219928a42beb146d285225579c   (dos padres: 306e18e + 31d7f3b)
```

**Qué quedó operativo en `main`.** Un único registro `ProjectVariables` por DWG (`NamedObjectsDictionary`
→ `RACKCAD_PROJECT`), con `VariableId` estable, tipo `Length` y definición literal; la ventana central
**`RACKVARIABLES`** con `create` / `rename` / `changeValue` / `delete` bloqueado con consumidores /
`RepairBroken` / `UnlinkAllAndDelete`; el vínculo explícito **`Link` / `Unlink`** en el editor Selectivo
para **`selective.verticalClearance`** —el primer y único vertical slice—; la separación
**authored / effective**; la propagación **multi-vista** bajo un plan de mutación **atómico** con una sola
transacción, un `Commit` y un `Regen`; y el comportamiento de `RACKEDITAR`, `RACKBOMTOTAL`, duplicación y
exportación a biblioteca ya alineado con todo lo anterior.

**Compuertas posteriores al merge: PASADAS.** `origin/main` no avanzó desde la base, así que no hubo
rebase final. El **CI sobre el `MERGE_SHA`** —corrida **34430762596**— quedó **4/4 `success`** y, por ser
trunk, produjo el artifact `rackcad-coverage-cobertura`, con lo que la **comprobación diferida de la
cobertura del Candidato** queda cubierta. Suites locales sobre el merge: **Core 5253/5253** y
**UI 1284 correctas / 17 omitidas / 1301**. Rama y worktree de la iniciativa: **retirados**.

**Deuda conocida que sobrevive a I-47, y no es suya de arreglar.**
`ProjectVariablesDocument.ToProjectVariables()` **hardcodea `VariableType.Length`** e ignora el `Type`
persistido. Inocuo mientras haya un solo tipo —y por eso `SelectiveBindingOptions.ForLength` filtra por el
tipo **persistido** y no por esa proyección—, pero **hay que corregirlo ANTES de apoyarse en ella como
autoridad del tipo** el día que exista un segundo. Registrado en [ideas-futuras.md](ideas-futuras.md).

**Backlog que I-47 deja abierto — es backlog, NO parte de I-47:**

1. **UX de entrada tipo Excel** para propiedades vinculables (`6` / `=Holgura General` en un único input).
   Decidida como dirección, **no implementada**; el detalle vive abajo y en
   [ideas-futuras.md](ideas-futuras.md), **sin número y sin reclamar**.
2. **ID22B — expresiones** (`=Holgura General + 2`): no implementado. Ni parser, ni AST, ni grafo de
   dependencias, ni ciclos, ni persistencia de expresiones.
3. **ID21 — referencias a propiedades de otros racks**: no implementado.
4. **Más propiedades y más sistemas vinculables**: hoy sólo `selective.verticalClearance`.
   `PalletTolerance`, `PalletDepth` y la unificación de `ClearHeight` en Dinámico/Push Back siguen fuera.
5. **WBLOCK / copia entre dibujos** como caso soportado: sigue diferido. Lo que sí quedó demostrado es que
   copiar un rack vinculado a un DWG sin registro produce un vínculo roto **que el producto detecta y
   repara** —es la vía por la que se validó `RepairBroken`—, no que la copia esté soportada.

**Trazabilidad de I-47.** `reclamo · bootstrap · Discovery · Proposal V1→V4.8 · ADR-0034 · Consensus
Freeze · plan V1→V1.1 · G0 · G1 · G2 · G3 · G3.1 · G4 · G5 · G6 · G7 · G8 · G9 · G9.1 · G10 · G11 · G12 ·
G13 · G14 · G15 · G16 · G17 · G18`. Dos correcciones de secuenciación las aprobó el Coordinator sobre la
marcha y constan: **G9.1** —el alcance de G9 era necesario pero no suficiente, porque frontal y planta
llegan al writer por `ViewBlockDraw` y todas las fachadas de arriba poseían su transacción— y **G11 como
servicio antes que su llamador**, porque cualquier comando para ejercitarlo habría sido producto (G16) o
descartable. La validación física quedó diferida hasta tener disparador legítimo, y se cobró entera en
G16/G17.

**Lo que I-47 NO hace, y consta.** Ni fórmulas, ni parser, ni AST, ni grafo de dependencias (**ID22B**);
ni referencias de una propiedad a la propiedad de otro rack (**ID21**); ni `PalletTolerance` ni
`PalletDepth` —el vertical slice es **`selective.verticalClearance` y sólo esa**—; ni unificación de
`ClearHeight` en Dinámico/Push Back; ni migración de dibujos existentes; ni WBLOCK/copia entre dibujos
como caso soportado. Una guarda de conformidad barre las tres assemblies y falla si algo de eso entra.

---

### FUTURE UX DIRECTION — **NO NORMATIVA PARA I-47**

> Lo de abajo es **dirección futura decidida por el dueño**. **No está implementado**, no forma parte del
> contrato de I-47 y no debe leerse como requisito retroactivo. Lo que hoy existe en producción es un
> `ComboBox` de variables compatibles más botones explícitos de **Vincular** y **Desvincular** para
> `selective.verticalClearance`, y esa superficie es el **primer slice de producto**, no una restricción
> permanente de UX.

**La dirección preferida es un único input estilo Excel**, sin controles adicionales permanentes:

```text
6                    → Literal(6)
=Holgura General     → ProjectVariableReference(VariableId)
```

Al escribir `=` en un campo compatible, el **mismo** control entra en modo referencia y ofrece
selector/autocompletado de las variables **compatibles**:

```text
Holgura
[ = ]

  Holgura General     10 in
  Holgura Cliente A    8 in
  Holgura Especial    12 in
```

y al elegir queda `[ =Holgura General ]`.

**Reglas que la UX futura NO puede saltarse** —son las de I-47 y siguen valiendo—:

- se **persiste** `ProjectVariableReference(VariableId)`, **nunca** el texto `"=Holgura General"`;
- el nombre es **sólo representación**; nombres duplicados siguen permitidos, así que la lista tiene que
  mostrar nombre **y** valor (u otro contexto suficiente) para poder distinguirlos;
- **renombrar** deja el `VariableId` y el vínculo intactos: la UI simplemente vuelve a dibujar
  `=NuevoNombre`;
- pasar de literal a variable es un **`Link`** —el literal queda congelado, el efectivo pasa a ser el de
  la variable—;
- pasar de variable a literal es una operación **semántica explícita**: `Unlink` —que materializa el
  efectivo actual— y, si el usuario escribió otro número, un `SetLiteral` **después**. Nunca editar
  `PropertyValues` directamente, y nunca un fallback silencioso;
- el input no puede puentear **G6** (qué puede hacer cada operación) ni **G11** (cómo se escribe).

**Compatibilidad con ID22B, como dirección y no como contrato.** El mismo campo admitiría más adelante
`=Holgura General + 2`. Eso **no autoriza** añadir ahora parser, AST, fórmulas, grafo de dependencias,
detección de ciclos, persistencia de expresiones ni referencias a propiedades de otros racks. La decisión
de UX se toma **para ser compatible** con ese futuro, no para adelantarlo.

Backlog de la iniciativa futura: [ideas-futuras.md](ideas-futuras.md) → *Project Variables — Excel-like
Property Input UX*. **Sin número de iniciativa y sin reclamar**: numerarla es acto de planificación
formal.

**Nota de UX sobre ADR-0034 — registrada AQUÍ y no en el ADR.** El contrato de vínculo es **independiente**
de la presentación: la superficie de G17 es el primer slice de producto, no una restricción permanente, y
un input único estilo Excel podría emitir **los mismos** intents `Link`/`Unlink` sin cambiar la
persistencia ni la autoridad del `VariableId`. No se toca
[ADR-0034](adr/0034-project-variables-autoridad-drawing-level.md) porque
[docs/adr/README.md](adr/README.md) declara que **un ADR `aceptado` es inmutable en su contenido**: sólo
cambian su estado y sus enlaces.

---

### La siguiente acción es cerrar las COMPUERTAS POSTERIORES de I-46, ya integrada.

> **Nota (2026-09-09):** el bloque que sigue se escribió **antes** del merge de I-46. Ese merge ya
> ocurrió y `origin/main` está en `306e18ed4676e5e96b54d59402c9a230efb137d3`, que lo contiene. Se
> conserva como trazabilidad de I-46; **la siguiente acción vigente es la de I-47, arriba**.

**I-46 — Selectivo: BUG topes de tarima Izquierda/Derecha — INTEGRADA y CERRADA el 2026-09-08** desde
`fix/selectivo-topes-izquierda-derecha` con merge `--no-ff`, sobre el candidato
**`259aa2e08a1a08c2451cb873c3f634d0fde9b2e6`**, con **CI de `push` verde sobre ese SHA exacto**
(corrida **34274626718**, 4/4 jobs) y **validación manual del Owner PASS TOTAL 7/7** sobre el mismo SHA.
`origin/main` **no avanzó** desde `e85c588757433592ba05d1533049fe0431dcb808`, así que **no hubo rebase
final** y la evidencia corresponde exactamente al contenido integrado.

**No queda ningún pendiente funcional de I-46**, y lo que sigue es proceso, en este orden
([WORKFLOW.md](WORKFLOW.md) §4.5 pasos 6 y 7): ejecutar el merge `--no-ff` → verificar el **CI posterior
al merge sobre el `MERGE_SHA`** con su artifact `rackcad-coverage-cobertura` → la **comprobación diferida
de la cobertura del Candidato** → y **sólo entonces** la limpieza de rama y worktree, que ambas compuertas
bloquean hasta pasar. El `MERGE_SHA` **todavía no existe**, así que no se registra aquí ningún valor: se
anota cuando el merge lo produzca. Mientras esa verificación no pase, la integración está hecha pero
**no verificada**, y la corrección se haría en la rama, que por eso sigue viva.

**Trazabilidad de I-46.** Gates ejecutados: `reclamo · bootstrap · reproducción · G3 · G3.1 · G4 · G5 ·
G5.1 · G6 · Owner · G8`. El Gate 3 fijó el contrato y **caracterizó el multi-fondo antes de tocarlo**;
el **G3.1 corrigió un error del ejecutor**: se había marcado el compartido con hueco real como celda a
arreglar, y es **comportamiento histórico que la regla preserva**, no ID12 —hay un centinela verde que
impide «arreglarlo»—. El G4 movió **una sola familia de celdas**: la del fondo elegido **sin fondo
siguiente**, que incluye todo rack de un fondo. El G5.1 autorizó **un** cambio de testabilidad —el seam
`TopeDialog`, con el patrón ya existente de `DefensaDialog`— para cubrir la cadena real de `EditTope`.

**Lo que I-46 NO hace, y consta.** No decide nada sobre **ID13** (frentes en blanco del Selectivo), ni
sobre el tope **REAR** de Push Back, ni sobre el vocabulario de la BOTA del **Dinámico**, que sigue
pendiente de decisión del dueño. Y no arregla el **marcador de conflicto huérfano** que sobrevive en
[ideas-futuras.md](ideas-futuras.md) desde el merge `d582dee` de I-43: es un hallazgo ajeno, se reporta
y no se corrige de paso.

**Un cambio de datos que el dueño debe conocer.** Un rack de **un solo fondo** guardado con el `Ambas`
por defecto pasa de **una** pieza de tope a **dos** al reabrirlo: es exactamente lo que el contrato pide
(«`Ambas` = unión exacta de los dos extremos»), pero es visible en dibujos existentes. El multi-fondo con
fondo automático y valores por defecto **no cambia**.

### I-45, I-43 e I-44 están INTEGRADAS y CERRADAS.

**Queda una decisión del dueño, y es la única:** aceptar o rechazar
[ADR-0033](adr/0033-validacion-por-clase-de-evidencia-y-sha-exacto.md), que sigue **`propuesto`**. Ningún
gate lo aceptó y ningún texto operativo depende de él como autoridad —las reglas que hoy rigen viven en
`AGENTS.md` y [WORKFLOW.md](WORKFLOW.md)—, así que el repositorio funciona igual con o sin esa
aceptación; lo que falta es el acto formal.

**I-45 — Engineering Productivity quedó integrada el 2026-09-08** desde
`architecture/test-validation-workflow` con merge `--no-ff`, sobre el candidato
**`6d3f9db39316c2f7a1bcbf6b10715597f271fba3`**, **sin validación en AutoCAD** (§2) y con CI de `push`
verde sobre ese mismo SHA. `origin/main` **no avanzó** desde
`bd40ef7888df5c4b65db64c2b2791a854a5c74df`, así que **no hubo rebase final** y la evidencia corresponde
exactamente al contenido integrado.

**Trazabilidad.** Gates ejecutados: `P0 · G0A · G2 · G0B · G1 · G3 · G4 · G5 · G6 · G6-C1 · G7 ·
G7-C1 · G7-C2`. Revisión independiente del Arquitecto: `4d33871` **NOT AGREED** (`ARCH-01`..`ARCH-04`)
→ correctivo `G7-C1`; `19a555f` **NOT AGREED** (`ARCH-05`) → correctivo `G7-C2`; `e932c0c` **AGREED WITH
NON-BLOCKING FINDINGS**, con **0 BLOCKER y 0 HIGH**. Candidato `6d3f9db` · CI **34258522145** `push`
success con los cuatro jobs, sin cobertura por cadencia.

**Lo que I-45 NO demuestra, y consta por escrito.** No reclama ninguna mejora del reloj de pared del CI:
el plan esperaba aproximadamente cero, y así salió. Las dos filas de tiempo local medidas **no se
restan** —la suite de UI sigue ejecutándose, en el CI—: lo que cambia es la semántica del flujo, no la
velocidad de la suite. La línea base de **duración activa del dueño** sigue `UNKNOWN`, sin ningún valor
todavía: es un experimento con criterio de muerte, y su ausencia **no** convierte un PASS funcional en
FAIL. De **160** afirmaciones de clase Full del corpus histórico **ninguna nombra un SHA**, así que
cuántas veces se repitió una Full sobre el mismo commit sigue siendo `UNKNOWN`; las **reconfirmaciones
por SHA exacto determinables fueron 0**. El **45 % de «reconfirmación»** que reportó el Discovery es,
bajo V4, **cruce de canal** —el instrumento reencuentra **64** ejecuciones frente a sus 66—, y el cruce
de canal **nunca cuenta como ahorro disponible**; el corpus completo de G3, sobre I-40/42/43/44, suma
**440** ejecuciones de evidencia.

**Lo que NO se hizo, a propósito.** La deuda diferida y los hallazgos fuera de alcance viven en
[ideas-futuras.md](ideas-futuras.md): «CI por capas» sigue **sin decidir** como solución, las **30**
advertencias propias de las suites quedan registradas con su comando reproducible, y la regla de «cero
pruebas seleccionadas» **no** tiene todavía enforcement automático. El detalle decisión por decisión,
con sus criterios de reapertura y sus incógnitas conocidas, está en
[initiatives/I-45-conformance.md](initiatives/I-45-conformance.md).

### I-43 e I-44 están INTEGRADAS y CERRADAS.

**I-43 — Selectivo: edición por alcance y fondos quedó integrada el 2026-09-04** desde
`feature/selectivo-scopes-fondos` con merge `--no-ff`, sobre el candidato
**`d582deed5bbd93083261399e45b2ecc3e16088d7`** —que ya incorporaba `main` (`aff66a8`, I-44) por merge, no por
rebase— y con **validación manual del Owner PASS TOTAL** en AutoCAD 2025 sobre el DLL
`f70d89bffad38cf77fd8b5b51e2951512e34f2af5b7050392c590d8ff4a06d87`.

**Trazabilidad.** BASE `085ca2f5b33541cfb93c8cdec8cbc8f0368c899f` · CLAIM
`788febe52fd7be1dc381e798d462efd2dcc84ba3` · Claim-Id `5ef90a1b-acf8-4f18-a3be-37b75614e1d9` · código final
pre-main `d7b5e5513e86e9e44ebed23f6128bb8c6b70c247` · candidato Owner `d582dee` · CI pre-Owner **33916118566**
success · `RackCad.Tests` **4643 PASS**, `RackCad.UI.Tests` **1216 PASS / 17 skip**, **P0 61/61**, focal I-44
**22/22**.

**Cómo se llegó aquí.** El Gate 8 tuvo un PASS funcional del Owner, pero una **primera revisión arquitectónica**
(8.5) encontró que el contrato no estaba escrito en ninguna parte y que las cajas de texto eran a la vez editor y
autoridad; de ahí salió el plan por gates 8.6A–8.6G, que fijó el contrato en ADR-0032 antes de tocar código. Una
**segunda revisión independiente** (8.9) dictaminó *C — CONDITIONAL* y destapó tres regresiones introducidas por
esos mismos arreglos: encoger el número de fondos desde uno que desaparecía **pisaba la matriz del superviviente**
(bloqueante), el índice destino del combo se validaba **antes** del commit y podía quedar fuera de rango, y un gesto
estructural podía comprometer una celda **sin recalcular**, dejando la preview describiendo un estado que ya no
existía. El Gate 8.6H las cerró, junto con la acumulación de avisos, la etiqueta del poste, los textos contradictorios
y un hallazgo del dueño: la nomenclatura de BOTA de Push Back se había filtrado al Selectivo. El Gate 8.10 incorporó
`main` por merge y produjo el candidato que el Owner validó.

**Lo que NO se hizo, a propósito.** Los follow-ups quedan registrados en
[ideas-futuras.md](ideas-futuras.md): R2-04, R2-09, ARQ-43-10 (purificar `EffectiveCustomAt`, que sigue imponiendo
el Depth in-place), ARQ-43-11, ARQ-43-12, ARQ-43-14, ARQ-43-15, ARQ-43-16, ARQ-43-08B, ID12 (tope de tarima por
lado, SPLIT) e ID13 (frentes en blanco). Dos piden **decisión del dueño**: el **vocabulario de la BOTA en el
DINÁMICO** —que se conservó exactamente como estaba, `Ninguno / Entrada-Salida / Posterior / Ambas`, porque no hay
ninguna decisión registrada para ese sistema— y una **confusión de display** de «Fondo de tarima»/«Fondo de cabecera»
que el dueño reportó una vez y **no se pudo reproducir** con ninguno de los gestos disponibles.

### I-44 está INTEGRADA y CERRADA.

**I-44 — Hotfix Push Back: peraltes incorrectos de largueros intermedios en BOM quedó integrada el
2026-09-03** desde `fix/push-back-peraltes-intermedios-bom`, sobre el candidato funcional
**`4947a1b5e43a291b01e8e43b5a8ff36d74c99186`**, con **validación manual del Owner APROBADA** en AutoCAD
2025 sobre el DWG real que presentaba el defecto y CI verde. `origin/main` **no avanzó** desde la base
`085ca2f`: **sin rebase final**, así que la validación corresponde exactamente al contenido integrado.

**Qué estaba mal.** `PushBackIntermediateBeamLateralBuilder` tenía **dos clientes con significados
distintos y una sola regla**:

- `Build(…)` **proyecta** un corte lateral. Varios frentes se superponen en la proyección y el que se ve
  es el de **mayor peralte**, que tapa a los de detrás. Su autoridad es la envolvente —`PeralteAtPost` con
  poste, `PeralteAt(system, …)` sin él—, y es correcta.
- `BuildFor(…)` **materializa la pieza física de una cama concreta** (I-42,
  [ADR-0031](adr/0031-push-back-compuesto-estructura-unica-y-configuracion-por-lado.md) §8-bis: «un
  larguero intermedio pertenece a una CAMA, no a la estructura», y el BOM lo cuenta con el mismo builder
  que lo dibuja).

`BuildFor` resolvía `ProfileId` y `Peralte` con la **envolvente**, así que el BOM materializaba camas y
cobraba la proyección. Con F1 = 3.5", F2 = 4.5" y F3 = 6" en el mismo nivel, el BOM publicaba
`L=50 P=6 x3 | L=94 P=6 x3 | L=138 P=6 x3`: la **longitud** sí era la del frente, el **peralte** no.

**El contrato, ahora explícito.** Lo fija el **llamador**, mediante un enum `BeamAuthority`
(`Projection` / `PhysicalBed`), **no la forma de los argumentos**. No podía deducirse de ellos: `Build`
pasa `front` y `postIndex` cuando proyecta por poste, y `BuildFor` recibe un `postIndex` **real** desde el
dibujo de un rack compuesto (`PushBackCompositeContent.Lateral`). Deducirlo de los argumentos era
justamente el defecto.

- En una **cama física** el par sale **junto** de `DynamicRackLevelGeometry.At(structure, front, level)`,
  el único accesor que devuelve perfil y peralte del **mismo** nivel resuelto. Antes venían de dos
  consultas independientes —el id del frente de mayor peralte, el peralte de la envolvente del rack— que
  coincidían **sólo** porque ambas usaban un máximo: con dos frentes empatados en peralte y perfiles
  distintos, el id lo decidía el orden del `OrderByDescending`.
- En una **proyección** el par sigue saliendo de la envolvente, **sin cambio**.
- `postIndex` en `BuildFor` sigue participando en colocación y filtro geométrico, pero **no decide**
  `ProfileId` ni `Peralte`.

**Qué NO se tocó.** `PushBackBomBuilder.EmitIntermediates`, el conteo de `Supports`, los filtros
`rearX`/`front.StartX`, la deduplicación, `SystemBomBuilder`, la semántica compartida de
`PeralteAt(system, …)` y `PeralteAtPost(…)`, la persistencia, el editor y el conteo por cama/apoyo de
I-42. **Un solo archivo de producción**:
`src/RackCad.Application/Systems/PushBack/PushBackIntermediateBeamLateralBuilder.cs`.

**Legacy: descartado con historial, no con hipótesis.** No existe ni existió un writer capaz de persistir
`front.Levels[n].IntermediateBeamDepth != front.IntermediateBeamDepths[n]`. Las dos listas se escriben
desde **la misma celda en un solo bucle** desde el commit que introdujo `Levels` (`c91874b`, tanto en el
writer de entonces —`RackDynamicSystemWindow.xaml.cs`— como después en
`DynamicFrontMatrix.BuildFrontDesigns`, verificado en las **seis** versiones del archivo), y el re-sync de
lectura existe desde ese mismo commit en los dos límites (`DynamicRackLevelGeometry.Resolve` y
`DynamicRackFrontDocument.ToDomain`). Por eso **no se construyó ningún documento híbrido**: no habría
writer que lo produjera. Además, en un rack de **un solo sentido** el defecto sólo podía **subir** el
peralte —un máximo no baja, y un frente que materializa intermedios en un nivel está siempre en el
conjunto del máximo—, comprobado con un barrido de **81 configuraciones**. Y **editar y restaurar no
normaliza nada**: dos ciclos completos (`load → RACKEDITAR sin cambios → rebuild → save → reload → BOM`, y
el mismo cambiando el valor y devolviéndolo) dejan el BOM idéntico.

**Clasificación final: A** — bug de autoridad `system`/`post` frente a `front + level`. No hay bug legacy
demostrado.

**Sin ADR nuevo.** No hubo decisión arquitectónica nueva: I-44 **aplica** el contrato que ADR-0031 §8-bis
ya enunciaba. La única decisión pendiente —la cama **CORRIDA**— **no** se tomó y queda registrada en §3 y
en [ideas-futuras.md](ideas-futuras.md).

### I-42 está INTEGRADA y CERRADA (histórico).

**I-42 — Push Back compuesto, bidireccional y camas compartidas quedó integrada el 2026-09-02** con merge
`--no-ff` **`e6bb6d7ce9790e1e9c495cb30e580a9304bccd44`** (padres `088c7b9` y `9ea11d6`), sobre el candidato
funcional
**`077d35ad418615bed4c1d8375ea9cfc0de9fca24`**, con **validación manual del Owner APROBADA** en AutoCAD
2025 —**8/8 escenarios**, el 2 con observación no bloqueante— y CI verde. `origin/main` **no avanzó**
desde la base `088c7b9`: **sin rebase final**, así que la validación corresponde exactamente al contenido
integrado.

**Lo que Push Back gana, en su comportamiento final:**

- **A. Una estructura física, dos configuraciones funcionales.** La *estructura* —postes, perfil y
  peralte, cabeceras, separadores, postes derivados, placas, alturas, seguridad, anotaciones y los
  overrides por línea de I-40— es propiedad **única del rack**. La *configuración funcional* —frentes,
  niveles, elevaciones, fondos, tarimas, celdas y topes— pertenece a **cada lado** y no puede describir
  estructura. No hay «rack A + rack B espejado» ni un BOM deduplicado a posteriori.
- **B. El lado A es el de referencia y es el legacy.** Un rack de un solo sentido no tiene lado B ni
  intención de interfaz: su JSON se re-escribe **byte-idéntico** y su camino de resolución es el anterior
  a I-42, sin pasar por la composición.
- **C. Una sola secuencia de profundidad.** `módulos de A → línea terminal de A → HUECO → línea inicial de
  B → módulos de B`, con los de B **invertidos** porque su pasillo es el otro extremo. El hueco es
  **longitud física real** —nunca un desplazamiento visual, un fondo ficticio ni una posición de tarima—
  y ocupa su propia posición; con separador central se materializa como el **mismo** separador del rack,
  contado una vez.
- **D. Una sola retícula transversal, y la asimetría se expresa con PRESENCIA.** Cada ranura toma la
  **mayor demanda aplicable** de los dos lados (calles, ancho de larguero y niveles) —incluidos los
  overrides de celda— de modo que líneas de postes y BFR son únicos. El número de frentes es **del rack**:
  que una ranura exista sólo en un lado es **presencia** por ranura y por lado, y la retícula se iguala
  siempre **creciendo**.
- **E. La estructura efectiva es editable por lado.** `demanda de celdas → envolvente por ranura →
  estructura PROPUESTA → override manual → estructura EFECTIVA`. La propuesta se deriva siempre; el
  override la **sustituye**, no la acota; restaurar es eliminar el override. Una estructura insuficiente
  **no se corrige en silencio**: las celdas que no caben se declaran imposibles **con su motivo**.
- **F. Tres magnitudes de cama, tres autoridades.** `RequiredBedLength` es lo que exige la **demanda**
  (sólo módulos que alojan tarima; no depende del hueco); `AvailableBedSpan` es lo que ofrece la
  **estructura** (el hueco **sí** suma); `ResolvedBedLength` es la longitud **física** del primer apoyo
  válido. Se cumple `Required <= Resolved <= Available`, y por eso **un hueco positivo puede volver válida
  una cama que sin él no cabe** sin inflar la demanda.
- **G. La topología es por CELDA (ranura × nivel).** Cuatro modos físicos: `Solo A` y `Solo B` (una cama),
  `Encontradas` (**dos** camas independientes con topes independientes) y `Corrida` (**una** cama con una
  longitud, una pendiente continua, un eje y como mucho **un** tope). Un nivel que sólo existe en un lado
  degrada de forma explícita **sin tocar la intención almacenada**, que queda **dormante** y vuelve
  intacta. La topología por defecto depende de cuántos sentidos tiene el rack.
- **H. El fondo de una cama CORRIDA es una autoridad PROPIA por celda**, nunca `fondo(A) + fondo(B)`. Sin
  valor propio hereda un default derivado —la capacidad en fondos de la estructura—; los fondos de A y de
  B **no se borran** al volver corrida una celda, así que cambiar de topología es **reversible**. Y
  `CorridaDepth` son **fondos**, no módulos: el módulo que la cama atraviesa sin almacenar no vuelve a la
  demanda.
- **I. El lado B es una imagen especular FÍSICA.** Cada cama se resuelve con el código ya validado de un
  Push Back de un sentido **en su propio marco** y se lleva al rack con **una sola reflexión rígida**, que
  no toca las elevaciones. Un larguero intermedio pertenece a una **cama**, no a la estructura, y el BOM
  lo cuenta con el **mismo** builder que lo dibuja. Anotaciones y cotas se trasladan, no se reflejan.
- **J. Se comparte la retícula TRANSVERSAL, no la ALTURA.** Las cabeceras son piezas **longitudinales** de
  un lado: su altura, su celosía y sus personalizaciones de I-40 salen de la sub-estructura de **ese**
  lado. Una autoridad global del tipo `max(alturaA, alturaB)` está **prohibida**; subir un nivel en A no
  mueve ni una pieza de B.
- **K. Dos pasillos de carga, y los dos llevan su seguridad.** La autoridad no cambia —sigue siendo la
  única `PushBackSafetyAuthority`—; lo que el rack declara es en **cuántos extremos** se materializa
  (`BothEndsAreLoadFaces`, derivado y no persistido). **Pertenencia, orientación y extremo son tres ejes
  distintos.** El tope posterior vive en el extremo ALTO y su autoridad es **por lado**.
- **L. El ancla de una cama es su extremo BAJO, en las dos direcciones** (decisión del dueño).
  Longitudinalmente, el extremo por el que se carga queda anclado al poste exterior de su lado.
  Verticalmente, «Alto 1er nivel» fija el larguero de entrada y el ALTO se **deriva** contra los
  troqueles: **supersede** la redacción de I-32/PB-004 sin cambiar el criterio de selección. La autoridad
  vertical es UNA, `PushBackElevations`, y la leen las cuatro vistas, la cama, los apoyos intermedios, el
  desviador y el tope.
- **M. El ciclo de vida de la intención dormida es transaccional.** Dormir el lado B **no** borra el lado
  B: su cola compuesta se aparca, se consume **por computación** y sólo se limpia cuando esa computación
  se **acepta**; un despertar fallido no degrada nada, y «Restaurar valores» actúa sobre el sistema
  **efectivo** sin llevarse por delante una intención que no forma parte de él. Cargar otro rack sí la
  borra, y es la única acción que lo hace.
- **N. Las salidas se bloquean después del recálculo.** Insertar, Actualizar, BOM y guardar en biblioteca
  revalidan el resultado **ya recalculado**, de modo que un sistema inválido no llega al dibujo, al BOM ni
  a la biblioteca.

**Dinámico, Selectivo y Cama no se tocan.** Las **seis limitaciones declaradas** viven en la iniciativa
([`docs/initiatives/I-42-push-back-compuesto.md`](initiatives/I-42-push-back-compuesto.md) §5) y las dos
que siguen siendo deuda futura, en [`docs/ideas-futuras.md`](ideas-futuras.md). Entre ellas la
**observación del Owner** del escenario 2 —**CORRIDA GAP STORAGE**: una entrada de topología creada sólo
para guardar el fondo de una corrida fija el default vigente al escribirla; hoy no es observable porque
ningún camino de producción cambia el default—, que queda **registrada y no implementada** por decisión
del dueño.

**[ADR-0031](adr/0031-push-back-compuesto-estructura-unica-y-configuracion-por-lado.md) queda
`aceptado`** por el dueño con el modelo implementado y sus seis limitaciones. A partir de aquí su
contenido es **inmutable**.

---

#### I-41 (integrada el 2026-08-23, previa a I-42)

**I-41 — Configuración por celda de Push Back quedó integrada el 2026-08-23** con merge `--no-ff`
**`a28c9b73965f528ffbf3c2cd893e52da36995063`** (padres `43181a3` y `638c009`), sobre el candidato
funcional **`c41aee1b8bcbfc0d6fed7a38b8c4767538648cd2`**, con **validación manual del Owner APROBADA**
en AutoCAD 2025 y CI verde. `origin/main` **no avanzó** desde la base `43181a3`: **sin rebase final**,
así que la validación corresponde exactamente al contenido integrado.

**Lo que Push Back gana, en su comportamiento final:**

- **A. PB-015 — fondo efectivo por celda.** La celda se identifica por `FrontIndex + LevelIndex`. Su
  fondo se resuelve con **una sola regla de precedencia**, que vive en una sola función
  (`PushBackCellDepth.Effective`): `override de la celda ?? fondo por defecto del frente`, acotado
  después a `[2, envolvente]`. No hay una tercera fuente.
- **B. Default por frente + override por celda.** El **fondo por defecto del frente** es lo que el
  usuario escribe en «Fondos frente» y lo que heredan las celdas sin fondo propio; se persiste **aparte**
  en `PushBackFrontConfig.DefaultPalletsDeep`. Sin ese campo el round trip no sería reversible: una
  envolvente no sabe qué heredaba cada nivel, así que cada guardar/abrir subiría el default hasta la
  envolvente y el override más profundo desaparecería al segundo ciclo.
- **C. Envolvente estructural derivada.** `DynamicRackFrontDesign.PalletsDeep` deja de ser la autoridad
  final de producto y pasa a ser el **mayor fondo efectivo de los niveles activos** del frente. Es lo que
  dimensiona la estructura compartida —módulos, cabeceras, separadores y postes derivados—, y es la razón
  por la que I-40 sobrevive sin ninguna medida especial.
- **D. Todo consume el fondo efectivo.** Cama y su longitud, pendiente, elevaciones, larguero posterior,
  tope posterior, intermedios, las cuatro vistas y el **BOM** preguntan por celda, nunca por frente. El
  BOM cotiza **una cama por celda**, no una por frente.
- **E. PB-016 — `DrawPallet` por celda.** Autoridad por celda, con **default legacy `false`**: Push Back
  no dibujaba ninguna tarima antes de I-41, así que un rack anterior queda **idéntico**. La tarima se
  apoya sobre los **RODILLOS** —`Y de apoyo = origen del rodillo + radio del rodillo`—, **sigue la
  pendiente** de su cama en el lateral y va **centrada en su calle BFR** en los dos cortes frontales.
- **F. `PalletHeight` por celda.** Sigue siendo la autoridad **que ya existía** (`DynamicRackLevelDesign`
  / `DynamicEditorCell`); I-41 **no crea una segunda**. Aplicar por «Nivel» es solo un **alcance** de
  edición masiva, no una propiedad del nivel.
- **G. Tarimas fuera del BOM.** Son `HeaderBlockRole.Pallet`, referencia **visual**. El BOM de Push Back
  se construye desde el **sistema resuelto**, no desde los planes, así que no existe vía por la que
  puedan llegar a él; está fijado por prueba que el BOM es idéntico con y sin tarimas.
- **H. Compatibilidad legacy.** Los tres campos de I-41 son nullable y **ausentes** en todo documento
  anterior. Su ausencia ES el fallback: fondo por defecto = el fondo estructural (que en un rack anterior
  coincide con el de todos sus niveles), sin overrides y sin ninguna tarima. Un documento sin overrides
  ni tarimas **no escribe ningún campo nuevo**.
- **I. Preservación de I-40.** Mientras la **envolvente** no se mueva, el layout de fondos es idéntico,
  `DynamicEditorDesignAssembler.MustRebuild` responde `false`, el recálculo copia el baseline y con él
  sobreviven intactos `ModuleId`, las **cabeceras por línea** y las **alturas de poste derivado por
  línea**. Si la envolvente cambia legítimamente, la reconciliación descarta lo que apunte a un módulo
  que ya no existe, sin dejar overrides huérfanos.
- **J. Corrección final de la tarima** (tras el rechazo de la primera validación manual): tangencia al
  rodillo e **inclinación** en el lateral —se construye en el sistema local de la cama y se lleva a mundo
  con la **misma transformación rígida** del montaje de riel y rodillos, llevando su rotación—, y
  **alineación por calle** en frontal y posterior, con la altura de apoyo evaluada en el extremo que cada
  corte muestra. Ninguna de las dos tocó persistencia, BOM ni contrato.
- **K. Sin modelos paralelos.** Reutiliza `DynamicFrontMatrix`, la multiselección y los cinco alcances
  `Cell/Selected/Level/Front/All`. Las operaciones masivas de I-41 escriben **una sola propiedad** —no
  viajan en `PushBackEditorValues`, porque `Apply` arrastraría el resto de la celda origen— y provocan
  **una sola recomputación**.
- **L. Limitación declarada y ACEPTADA.** El corte lateral **NO seccionado** no dibuja tarimas: ya era
  una envolvente antes de I-41 y no hay celda a la que preguntar. Las tarimas viven en los **cortes**
  laterales y en los dos cortes frontales.

**Dinámico, Selectivo y Cama no se tocan**, y está fijado por prueba que no mencionan nada de I-41.

**[ADR-0030](adr/0030-fondo-por-celda-push-back-y-envolvente-derivada.md) queda `aceptado`** por el
dueño con el modelo implementado, incluida la limitación del punto L. A partir de aquí su contenido es
**inmutable**.

---

#### I-40 (integrada el 2026-08-23, previa a I-41)

**I-40 — Edición de cabeceras de Push Back quedó integrada el 2026-08-23** con merge `--no-ff`
**`bf327b353fc181d3ca5192641c54b9abf96ea39d`** (padres `8a54a4d` y `2673aab`), sobre el candidato
funcional **`b43fcb433eb717ad5484b67f400fb5b77bc03826`**, con **validación manual del Owner APROBADA**
en AutoCAD 2025 y CI verde en los cuatro jobs. `origin/main`
**no avanzó** desde la base `8a54a4d`: **sin rebase final**, así que la validación corresponde
exactamente al contenido integrado.

**Lo que Push Back gana, en su comportamiento final** (no las hipótesis de las rondas rechazadas):

- **A. Cabecera personalizada autoritativa.** Sobrevive Actualizar, RACKEDITAR y save/load con su
  configuración **completa** —altura, PanelClear, horizontales, paneles, placas—, no solo su efecto
  geométrico. Ya no es representable el estado híbrido «Personalizada + configuración predeterminada»:
  se repara en los **tres** límites canónicos (resolver, persistencia y sesión).
- **B. Reutilización.** La configuración de otra cabecera se copia como instancia **independiente**;
  cada destino recibe su propio `RackFrameProjectStore.DeepCopy`. **Sin biblioteca persistente y sin
  referencias entre cabeceras.**
- **C. Selección masiva.** La configuración **origen** es independiente de los destinos: se obtiene una
  vez y se aplica cuantas veces haga falta, **sin reabrir el configurador**. Los destinos son el
  **producto cartesiano `Cabeceras destino × Líneas destino`**, ambos con multiselección y atajos
  «Esta»/«Todas»; la aplicación es **explícita**, **atómica** (valida los dos ejes y resuelve el
  producto entero antes de tocar nada) y **Cancelar** revierte todo lo escenificado.
- **D. Líneas físicas.** Segunda dimensión del modelo: `DynamicHeaderLineOverride` direccionado por
  **`(PostIndex, ModuleId)`**. Una cabecera longitudinal ya no es forzosamente igual en todos los cortes.
- **E. Poste derivado.** Altura global nullable como **fallback compatible** más
  `DynamicDerivedPostLineOverride` **por línea**; vacío = hereda la altura de la cabecera, que es el
  comportamiento histórico.
- **F. Vistas.** El lateral usa la configuración **física del corte**; la **frontal es el corte de la
  PRIMERA cabecera longitudinal** y la **posterior el de la ÚLTIMA** —nunca una envolvente ni un
  `Max()`—; y el **protector lateral del último corte** deja de dibujarse invertido. Las tres vistas y
  el BOM leen la **misma** autoridad, `DynamicFrontGeometry.HeaderConfigurationAtPost`.

**Compatibilidad.** El formato de alambre **solo crece** con dos arreglos **opcionales**
(`HeaderLineOverrides`, `DerivedPostLineOverrides`) y un `double?` (`DerivedPostHeight`): ausentes en
todo documento anterior, y ausente significa el comportamiento de siempre. **GUID intacto.** Sin
paquetes NuGet nuevos, sin shell nuevo y sin tocar `RackEditorVisualShell` ni `RackFrames`.

**Consecuencia declarada sobre infraestructura compartida.** El Dinámico comparte
`DynamicFrontGeometry`, `DynamicRackSystemResolver`, los builders frontal y lateral, `SystemBomBuilder`
y `RackModuleEditSession`. Nunca escribe overrides por línea, así que con ninguno presente su
comportamiento es idéntico; lo que sí cambia para él es que su **frontal** pasa a seguir la
configuración de la cabecera del corte en vez de una altura derivada — la misma corrección que I-40
necesitaba, cubierta por sus suites (Dynamic 205 + 41, Selective 324 + 33, Cantilever 869 + 75).

**No hay siguiente acción autorizada.** Ninguna iniciativa se abre sin instrucción del Owner. I-38
—cálculo resistente, cargas y capacidad— tampoco se abre, y no reabre
[ADR-0017](adr/0017-validacion-cargas-diferida-ram-elements.md).

**Deuda registrada por I-40, fuera de su alcance y sin bloquear el cierre:**

- `DynamicSystemFrontalBuilder.ResolvePlatePeralte` sigue leyendo el peralte de placa de la **primera**
  cabecera con configuración del rack, sin mirar línea ni corte. No es una altura y el Owner no lo
  reportó; queda anotado por simetría con la corrección de las vistas.
- La regla adaptativa del protector lateral vive en `DynamicLateralGuardPlan` y su copia espejada se
  reinterpreta en el lateral. Funciona y está cubierta, pero **el eje del espejo no está modelado**: se
  deduce en cada vista.

### I-39 está CERRADA.

**I-39 — Contrato funcional común de ventanas WPF quedó cerrada el 2026-08-07**, con sus cuatro
subiniciativas integradas en `main`: **I-39A** (`44f84bd`, ronda 2 aprobada, **ADR-0029 aceptado**),
**I-39B** (`2239eac`, 31/31), **I-39C** (`fc9a287`, 37/37) e **I-39D** (`fea745c`, 24/24). Las cuatro con
validación manual del Owner en AutoCAD 2025 y CI verde. **ADR-0029 permanece `aceptado` e inmutable.**

Las **28** ventanas concretas del producto tienen arquetipo declarado y contrato cumplido, o desviación
explícita documentada. La línea **no tocó un solo archivo** de Plugin, Application, Domain, Catalogs,
`assets/`, `deploy/` ni `.github/`.

**I-37 quedó cerrada el 2026-08-03** con la integración de I-37D (merge `fa7f8c5`). Sus cuatro
subiniciativas —I-37A fundación columna–base, I-37B brazo, I-37C estación y BOM, I-37D línea,
arriostramiento, vistas, editor y AutoCAD— están **integradas en `main`**, y ADR-0024 a ADR-0028 están
**aceptados**.

**No hay siguiente acción autorizada.** Ninguna iniciativa se abre sin instrucción del Owner.

**Deuda registrada por I-39, fuera de su alcance y sin bloquear el cierre.** Ninguna de las tres corrige
un defecto observado: mueven producto validado por preferencia, no por contrato. Lo único que el Owner ha
decidido sobre ellas es **no incorporarlas a este cierre**; su destino final sigue abierto.

- **Ubicación explícita** de las cinco ventanas que declaran `CenterOwner` sin que pueda existir `Owner`
  —`RackWarehouseLayoutWindow`, `RackWarehouseFillWindow`, `RackListWindow`, `RackConsolidatedBomWindow`
  y `RackCommandHelpWindow`—, porque las abre un comando de AutoCAD sin ventana padre WPF.
- **Paleta del diagnóstico**: siete archivos pintan su aviso con `Firebrick` en vez del `#B00020` de
  `EditorStatusPalette`.
- **Foco inicial de las cuatro rejillas**, hoy emergente; hacerlo determinista exige que
  `SelectionMatrix` acepte foco, que es un cambio de **control** y no de arquetipo.

**Desviación explícita vigente y medida**: `EditorActionBar` no se adopta en ningún arquetipo. En A y B
el `DockPanel` que las ventanas ya tienen resuelve lo mismo, y en C y D su orden fijo invertiría primaria
y secundaria en tres utilitarias.

I-38 —cálculo resistente, cargas y capacidad— **tampoco se abre** sin instrucción del Owner, y no reabre
[ADR-0017](adr/0017-validacion-cargas-diferida-ram-elements.md).

Lo que quedó **declarado y no resuelto**, para quien retome:

- La ambigüedad de `CantileverPlatePlan.NearOffset`, que se documenta como coordenada del mundo pero que las
  placas de brazo usan como distancia a lo largo del normal. Unificarla toca **cuatro familias de placa**: es
  un cambio de contrato propio, no una corrección suelta.
- La **interferencia física en el cruce de tensores**, que el MVP declara y no calcula.
- El **peso**, diferido desde I-37A.

### I-37D — la última subiniciativa del MVP (histórico del cierre)

I-37A, I-37B e I-37C están integradas: el producto sabe qué es una columna con su base, qué es un brazo y
cómo se compone una estación con su BOM. Lo que todavía **no** existe es lo único que lo haría visible al
usuario, y es exactamente el alcance de I-37D:

la **línea** de estaciones con sus intervalos longitudinales; las **placas de columna** para separadores; los
**separadores**; los **paneles arriostrados** con su distribución vertical; los **tensores** estructurales y
**cold rolled** con sus adaptadores y cartabones; el **BOM completo** por componentes; la **persistencia** y
los **registros del sistema**; las vistas **frontal, lateral y planta**; el **editor** sobre el shell visual
común con la matriz estación × nivel × lado; y la **materialización en AutoCAD** con su comando y su flujo.

**Es la primera de la línea que cambia UI y AutoCAD**, así que su gate NO se resuelve sobre el código: exige
DLL, bundle, `NETLOAD` y la **validación manual del Owner en AutoCAD 2025**. Sin ese veredicto no se integra
y I-37 no se cierra.

**Sigue fuera de alcance incluso al cerrar I-37**: cálculo resistente, cargas, capacidad (son I-38), peso,
costo, optimización, soldaduras, tornillería, anclas, roscas, tolerancias, preparación de extremos, CNC, shop
drawings, la interferencia física en el cruce de tensores, y cualquier catálogo nuevo sin procedencia.

#### I-39D — **INTEGRADA en `main`** (2026-08-07) · **y con ella se CIERRA I-39**

> **Validación manual APROBADA** (`OWNER_APPROVED_I39D_MANUAL_VALIDATION`): **24 de 24 puntos aprobados**,
> agrupados por familia, sin observaciones y sin rondas rechazadas. **ADR-0029 permanece `aceptado` e
> inmutable**: I-39D lo **aplica** a los arquetipos C y D.
> **I-39 queda CERRADA**: sus cuatro subiniciativas están integradas.

| Campo | Valor |
|---|---|
| Rama | `architecture/dialogos-y-utilitarias` — **integrada y eliminada** (local y remota) |
| Merge en `main` | **`fea745c`** · padres `7eb96cb` y `1f24766` · `--no-ff`, sin squash y sin force |
| `CODE_SHA` funcional | `f513e12751a1d5a03a32bd1d50ae345852ff2298` |
| `VALIDATED_BUILD_SHA` | `f513e12751a1d5a03a32bd1d50ae345852ff2298` · DLL Debug `E93653E1…F150D54ED8` |
| Suites | `RackCad.Tests` **2979** · `RackCad.UI.Tests` **765** + **17 omitidas** de evidencia |
| CI del candidato | [`32154543819`](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/32154543819) ✅ 4/4 sobre `f513e12` · candidato final [`32171970739`](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/32171970739) ✅ sobre `1f24766` |
| CI de `main` tras integrar | [`32172287044`](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/32172287044) ✅ 4/4 jobs |
| Base | `origin/main` `7eb96cb` — **no avanzó** desde el reclamo: **sin rebase** |
| Censo final | **28** clases `Window` concretas, **todas producto**: 6 A + 6 B + 10 C + 6 D, cero infraestructura |
| **Validación manual en AutoCAD** | ✅ **APROBADA 2026-08-07** — [checklist](automation/evidence/I-39D-checklist-validacion-manual.md) |
| Auditoría de apertura | [11 lecturas en paralelo](automation/evidence/I-39D-auditoria-dialogos-y-utilitarias.md) — 8 contradicciones resueltas contra el código, 5 afirmaciones corregidas por la caracterización |
| Caracterización | [base vs contrato](automation/evidence/I-39D-caracterizacion-base-vs-contrato.md) — **4** con `Skip` y **2** transcritas |

**Trazabilidad del binario.** El commit de cierre documental `1f24766`, posterior a `f513e12`, **no toca
`src/` ni `tests/`** —verificado con `git diff`—, así que no cambia el binario: la aprobación de
`f513e12` es vigente para el árbol integrado, con el mismo criterio que I-31, I-35 e I-39A/B/C.

#### I-39 — **CERRADA** (2026-08-07) · auditoría transversal sobre el `main` integrado

| Comprobación | Resultado |
|---|---|
| Censo por tipo | **28** clases concretas, cada una con **un solo** arquetipo; `RackDialogWindow` ya no existe ni se nombra |
| Infraestructura `Shell/`, `Controls/`, `Preview/`, `Themes/` | **cero** `using` hacia namespaces de sistema |
| `Editor/` | 7 `using` en `EditorModules.cs`, **excepción declarada** y cubierta por su guarda: es el registro de módulos de I-15 y su trabajo es conocerlos |
| Modelos paralelos | ninguno: una sola fábrica de acciones (`EditorActions`), una sola paleta de estado (`EditorStatusPalette`), un solo chrome por arquetipo |
| `PreviewCanvas` | identificado por **tipo**, con un consumidor productivo; nunca por `x:Name` |
| Cobertura del contrato | Enter, Escape, X, `Alt+F4`, dirty, confirmación de descarte, autoridad y frescura del preview, acción bloqueada con motivo, severidad, foco inicial, tabulación, ownership, tamaño y scroll: **todas** con suites que las cubren |
| Regresión de producto | el diff de I-39 entera contra `fdde6a7` toca **cero** archivos de Plugin, Application, Domain, Catalogs, `assets/`, `deploy/` y `.github/` |
| Incumplimiento residual corregido | el estado versionado de **I-39A** seguía en `integration-ready` pese a estar integrada desde el 7 de agosto; lo corrige esta auditoría |

#### I-39C — **INTEGRADA en `main`** (2026-08-07) · **I-39 sigue abierta**

> **Validación manual APROBADA** (`OWNER_APPROVED_I39C_MANUAL_VALIDATION`): **37 de 37 puntos aprobados**,
> sin observaciones y sin rondas rechazadas. **ADR-0029 ya estaba aceptado** desde I-39A y **no se reabre**:
> I-39C lo **aplica** al arquetipo B y lo cierra entero.
> **I-39 NO se cierra**: queda I-39D.

| Campo | Valor |
|---|---|
| Rama | `architecture/adopcion-editores-acotados` — **integrada y eliminada** (local y remota) |
| Merge en `main` | **`fc9a287`** · padres `da3cd4a` y `b38d653` · `--no-ff`, sin squash y sin force |
| `CODE_SHA` funcional | `2401698a5801a01f3497b3bb27027f801b91960e` |
| `VALIDATED_BUILD_SHA` | `2401698a5801a01f3497b3bb27027f801b91960e` · DLL Debug `29194997…C994749DB` |
| Suites | `RackCad.Tests` **2979** · `RackCad.UI.Tests` **738** + **14 omitidas** de evidencia |
| CI del candidato | [`31223039489`](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/31223039489) ✅ 4/4 jobs sobre `2401698` |
| CI de `main` tras integrar | [`32145288441`](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/32145288441) ✅ 4/4 jobs |
| Base | `origin/main` `da3cd4a` — **no avanzó** desde el reclamo: **sin rebase**, y el árbol validado es el integrado |
| Regresiones verificadas en rojo | fachada restaurada (3 guardas), un XAML volviendo a nombrarla (no compila), y el merge incondicional de recursos |
| **Validación manual en AutoCAD** | ✅ **APROBADA 2026-08-07** — [checklist](automation/evidence/I-39C-checklist-validacion-manual.md) |
| Caracterización | [base vs contrato](automation/evidence/I-39C-caracterizacion-base-vs-contrato.md) — **10** cambiaron a propósito y se conservan con `Skip`; **2** son de I-39A |
| Alcance interno resuelto | [decisiones técnicas](automation/evidence/I-39C-decisiones-tecnicas.md) — 4 deudas heredadas + 5 dimensiones del contrato |

**Trazabilidad del binario.** El commit de cierre documental `b38d653`, posterior a `2401698`, **no toca
`src/` ni `tests/`** —verificado con `git diff`—, así que no cambia el binario: la aprobación de `2401698`
es vigente para el árbol integrado, con el mismo criterio que I-31, I-35, I-39A e I-39B.

#### I-39B — **INTEGRADA en `main`** (2026-08-07) · **I-39 sigue abierta**

> **Validación manual APROBADA** (`OWNER_APPROVED_I39B_MANUAL_VALIDATION`): **31 de 31 puntos aprobados**,
> sin observaciones y sin rondas rechazadas. **ADR-0029 ya estaba aceptado** desde I-39A y **no se reabre**:
> I-39B lo **aplica** a los seis editores ricos.
> **I-39 NO se cierra**: quedan I-39C e I-39D.

| Campo | Valor |
|---|---|
| Rama | `architecture/interaccion-editores-ricos` — **integrada y eliminada** (local y remota) |
| Merge en `main` | **`2239eac`** · padres `3853cd4` y `2675e72` · `--no-ff`, sin squash y sin force |
| `CODE_SHA` funcional | `5755845051a5f10bd06367f1f97aed42e180dc9a` |
| `VALIDATED_BUILD_SHA` | `5755845051a5f10bd06367f1f97aed42e180dc9a` · DLL Debug `CF718FE6…27A4CECC` |
| Suites | `RackCad.Tests` **2979** · `RackCad.UI.Tests` **708** + **4 omitidas** de evidencia |
| CI del candidato | [`31214414417`](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/31214414417) ✅ 4/4 jobs sobre `5755845` |
| CI de `main` tras integrar | [`31218089176`](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/31218089176) ✅ 4/4 jobs |
| Base | `origin/main` `3853cd4` — la rama estaba **8 detrás y 0 adelante** con intersección vacía: **sin rebase** |
| Regresiones verificadas en rojo | política de cierre, `IsCancel` de Push Back, preview obsoleto del Dinámico, `Insertar` de la Cama, severidades de Cantilever y respaldo de tokens del shell rico |
| **Validación manual en AutoCAD** | ✅ **APROBADA 2026-08-07** — [checklist](automation/evidence/I-39B-checklist-validacion-manual.md) |
| Caracterización | [base vs contrato](automation/evidence/I-39B-caracterizacion-base-vs-contrato.md) — **4 de 12** cambiaron a propósito y se conservan con `Skip` como evidencia versionada |
| Alcance interno resuelto | [decisiones técnicas](automation/evidence/I-39B-decisiones-tecnicas.md) y [auditoría de editores ricos](automation/evidence/I-39B-auditoria-editores-ricos.md) |

**Trazabilidad del binario.** El commit de cierre documental `2675e72`, posterior a `5755845`, **no toca
`src/` ni `tests/`** —verificado con `git diff --stat`—, así que no cambia el binario: la aprobación de
`5755845` es vigente para el árbol integrado, con el mismo criterio que I-31, I-35 e I-39A.

#### I-39A — **INTEGRADA en `main`** (2026-08-07) · **I-39 sigue abierta**

> **Validación manual APROBADA** (`OWNER_APPROVED_I39A_MANUAL_VALIDATION`): ronda 1 parcialmente rechazada
> por **un único defecto** de espaciado, ronda 2 **aprobada** sobre el candidato corregido, sin
> observaciones. **ADR-0029 queda `aceptado`** y es inmutable desde ahora.
> **I-39 NO se cierra**: quedan I-39B, I-39C e I-39D, sin fila ni contrato todavía.

| Campo | Valor |
|---|---|
| Rama | `architecture/contrato-funcional-ventanas-wpf` — **integrada y eliminada** (local y remota) |
| Merge en `main` | **`44f84bd`** · padres `fdde6a7` y `e39ccfb` · `--no-ff`, sin squash y sin force |
| `CODE_SHA` funcional | `16178dfb9c5871a4321d69594a26f67200f28c2f` |
| `VALIDATED_BUILD_SHA` | `16178dfb9c5871a4321d69594a26f67200f28c2f` · DLL Debug `AB6CC4BE…5087CB93` |
| Suites | `RackCad.Tests` **2979** · `RackCad.UI.Tests` **669** |
| CI del candidato | [`31201790868`](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/31201790868) ✅ 4/4 jobs sobre `e39ccfb` (el candidato validado `16178df` corrió en [`31197679362`](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/31197679362), también 4/4) |
| Base | `origin/main` `fdde6a7` — **no avanzó** desde el reclamo: **sin rebase**, y el árbol validado es el integrado |
| Regresiones verificadas en rojo | 4 guardas + 2 pruebas del defecto de la ronda 1 |
| **Validación manual en AutoCAD** | ✅ **APROBADA 2026-08-07** — [checklist](automation/evidence/I-39A-checklist-validacion-manual.md) |
| Censo | [evidencia](automation/evidence/I-39A-censo-ventanas.md) — 29 clases `Window`, 28 productivas + 1 de infraestructura |

**Trazabilidad del binario.** El commit de cierre documental posterior a `16178df` **no toca `src/` ni
`tests/`**, así que no cambia el binario: la aprobación de `16178df` es vigente para el árbol integrado,
con el mismo criterio que I-31 e I-35.

#### I-37D — **INTEGRADA en `main`** (2026-08-03) · **y con ella se cierra I-37**

> **Validación manual APROBADA** (`OWNER_APPROVED_I37D_MANUAL_VALIDATION`): todo funciona correctamente,
> **sin defectos bloqueantes observados**. **ADR-0027 y ADR-0028 quedan `aceptados`.**
> Integrada con merge `--no-ff` **`fa7f8c5`**, CI **`30830468566`** verde en sus cuatro jobs.
> **I-37 queda CERRADA**: sus cuatro subiniciativas están integradas.

| Campo | Valor |
|---|---|
| Rama | `feature/cantilever-mvp-final` — **integrada y eliminada** (local y remota) |
| Merge en `main` | **`fa7f8c5`** · padres `250d469` y `a973c7b` · `--no-ff`, sin force |
| CI de `main` | [`30830468566`](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/30830468566) ✅ 4/4 jobs |
| `CODE_SHA` funcional | `dd9e4a5` |
| `VALIDATED_BUILD_SHA` | **ninguno para esta ronda** — ver la nota de trazabilidad abajo |
| Suites | `RackCad.Tests` **2978** · `RackCad.UI.Tests` **621** |
| Regresiones | **14/14 en rojo** ([evidencia](automation/evidence/I-37D-round-4-regressions.md)) |
| CI | [`30674507385`](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/30674507385) ✅ sobre `4e4e6d9` |
| Bundle | Release verificado, 153 comprobaciones, cero DLL de Autodesk |
| **Validación manual en AutoCAD** | ✅ **APROBADA 2026-08-03** — [paquete de la ronda 4](automation/evidence/I-37D-autocad-validation-advanced-panels-and-adapter.md) |
| `VALIDATED_BUILD_SHA` | `a594eb5` · DLL Debug `F237CC79…8985B6E1` |

**Qué cambió, en corto.** El **adaptador** de tensor cold rolled dejó de dibujarse como una L construida a
mano y es un **prisma estructural real** de `AISC-L-L2X2X3_16`, proyectado por la misma tubería que columnas
y separadores. Sus **dos agujeros** están centrados **cada uno en su propia ala**, en el plano medio real de
esa ala: la separación mide `(0.820358, −0.906250, 0.385099)`, módulo `1.281631 in`, y **ΔY ya no es cero**.
Queda revocada `RodHoleAxialOffset = CutLength / 2`.

Como el **centro del agujero de varilla es el datum físico** del extremo del tensor, la longitud nominal pasa
de `92.131526` a `92.319026 in` — **crece 0.1875 in, exactamente el espesor del ángulo**, porque la
aproximación medía hasta la cara del ala y la física mide hasta su plano medio. **El BOM cambia con ella**, y
es legítimo (decisión 14.5): las cantidades no se mueven, sólo la longitud que se ordena.

Y la **secuencia vertical de paneles** admite modo **avanzado**: `PanelLayoutMode`, segmentos declarados
tramo a tramo, y una **lista efectiva única** que es la sola entrada del resolver en los dos modos. De ella
salen los **separadores por fronteras únicas** y los **tensores por segmentos `CrossBraced`**. El modo
automático **no cambió el producto**: línea, BOM y las seis vistas siguen en su pin.

**La vista «Sección del adaptador»** (decisión 14.7) ya está implementada. El adaptador no se lee como una L
en ninguna de las tres vistas de la línea —su eje de corte corre dentro del plano del panel— y el dueño
decidió **no deformar ninguna vista** para disimularlo, sino darle al configurador de tensor una vista propia
que mire por ese eje. Su cámara sale del **marco de la pieza**, y consume la **misma**
`StructuralSectionGeometry` que el prisma: una prueba compara el **área** del contorno proyectado contra la
del catálogo, que es independiente de la cámara, así que una geometría paralela no pasaría desapercibida.
Las tres vistas de la línea **no se tocaron**, y hay prueba sobre sus cámaras.

**El trabajo se movió a `D:`.** `C:` llegó al 100 % dos veces en esta iniciativa y una de ellas truncó un
archivo fuente. El worktree vive ahora en `D:/Documentos/Codex/worktrees/feature-cantilever-mvp-final`, y
`TEMP`, `TMP`, `NUGET_PACKAGES` y `DOTNET_CLI_HOME` apuntan a `D:`. `global.json` **no se tocó**. La puerta de
espacio que se fijó en la ronda anterior queda **sin efecto**: era un parche a un problema que ya no existe.

### I-37C — INTEGRADA en `main` (2026-07-29) — **la estación, y el primer BOM de Cantilever**

I-37C tampoco dibuja: el usuario **no ve nada nuevo**. Lo que cambia es que el producto sabe componer una
estación completa y **cotizarla**.

| Campo | Valor |
|---|---|
| Rama (eliminada tras integrar) | `architecture/cantilever-estacion-bom` |
| `Claim-Id` | `ef8cf6ce-326d-4562-b277-ed7a3404e148` |
| **SHA técnico aprobado** por el Owner y por CI | `e1c3cab24d16ea0a6565fc43a81dcc0f2e31c694` (CI **30510202275**, success) |
| SHA final de rama | vive en `git log`; su delta contra el aprobado es **solo documentación de cierre** |
| **Validación en AutoCAD** | **NO APLICA** (`requires_autocad: false`, `requires_owner_validation: false`) |
| Veredictos normativos | `OWNER_APPROVED_ADR_0026` y `OWNER_AUTHORIZED_INTEGRATION_I_37C` |
| Bundle | **no ejecutado y no exigible**: el diff no toca `assets/`, catálogos, `deploy/` ni `.github/` |
| Diff contra la base `0610adb` | **31** archivos: docs 8, Domain 3, Application 13, tests 7 |

**Qué entregó.** El diseño editable en Domain —modo de cara, altura, nivel y los dos **templates** sin
autoridades duplicadas— y en Application: la **retícula regular** extraída como autoridad única,
las **métricas de conexión** compartidas con I-37B, la autoridad de **espejo** de base lateral, el
**layout de niveles** sin tope de candidatos, el **resolver de estación** con su secuencia explícita de once
pasos y su pase final verificado, la **matriz pura** de brazos y el **BOM por componentes**.

**Seis defectos propios, encontrados en revisión y corregidos en la misma rama** antes de integrar: un tope
funcional de 250 candidatos que bloqueaba una configuración válida; **dos** autoridades midiendo la conexión,
con `Math.Max(2, count)` y `offset ?? 0` que normalizaban entradas inválidas; un pase final que no comparaba
los bordes del **cuerpo**, que es lo que el claro mide; overrides iguales al default que se persistían y
hacían que la celda dejara de seguirlo; un `ProfileId` genérico que fusionaba placas físicamente distintas; y
placas medidas con una caja del mundo, que encogía una tapa inclinada. **Veintitrés** regresiones verificadas
en rojo entre las dos rondas, y **dos caracterizaciones previas** para las extracciones.

### I-37B — INTEGRADA en `main` (2026-07-29) — **el brazo, y el primer consumidor de I-37A**

### I-37B — INTEGRADA en `main` (2026-07-29) — **el brazo, y el primer consumidor de I-37A**

I-37B **no dibuja**, igual que I-37A: el usuario **no ve nada nuevo**. Lo que cambia es que el producto sabe
qué es un brazo de cantilever, cómo se compone con uno o dos perfiles y cómo se atornilla a la columna
usando los agujeros que la columna ya tenía.

| Campo | Valor |
|---|---|
| Rama (eliminada tras integrar) | `architecture/cantilever-brazo` |
| `Claim-Id` | `57727fe5-46b6-4b51-83a9-85afa0d4ebf9` |
| **SHA técnico aprobado** por el Owner y por CI | `00d8126eb687a46bafc156480ea6f080f295a771` (CI **30499888210**, success) |
| SHA final de rama | vive en `git log`; su delta contra el aprobado es **solo documentación de cierre** |
| **Validación en AutoCAD** | **NO APLICA** (`requires_autocad: false`, `requires_owner_validation: false`): no cambia dibujo ni interfaz |
| Veredictos normativos | `OWNER_APPROVED_ADR_0025_WITH_CURRENT_DATUM` y `OWNER_AUTHORIZED_INTEGRATION_I_37B` |
| Bundle | **no ejecutado y no exigible**: el diff no toca `assets/`, catálogos, `deploy/` ni `.github/` |
| Diff contra la base `e0f319f` | **23** archivos del candidato: docs 8, Domain 2, Application 11, tests 2 |

**Qué entregó.** El diseño editable en `RackCad.Domain.Systems.Cantilever` —cuerpo, placa de conexión y
placa final, con el id de sección como **texto**— y la resolución en
`RackCad.Application.Systems.Cantilever`: `CantileverArmSectionPolicy` (elegibilidad por
`StructuralSectionId` **+** `Arrangement`, inyectable y sin ids de producción),
`CantileverArmBodyArrangementResolver` como autoridad de arreglos, `CantileverArmFrameResolver` como
**única autoridad de marcos** del brazo, `CantileverArmColumnConnectionPattern` —que **selecciona** y
**observa**, nunca crea—, `CantileverArmBodyPlan` y `CantileverArmAssembly` con firma determinista. Los
**tres arreglos** entraron desde el principio; la **pendiente** vale en los dos lados con el extremo libre
subiendo en ambos; **tapa y tope** son modos de una misma placa; y el **datum aprobado** deja la
aproximación de **intrusión y holgura** declarada, medida y reportada por separado.

**Cuatro defectos propios, encontrados por el Owner y corregidos en la misma rama** antes de integrar: un
`switch` de modo de placa final **no exhaustivo** que materializaba como tapa un valor no declarado; un
**desborde de `int`** en el rango del índice de troquel, que envolvía a negativo y reventaba al leer el
pitch; una **pendiente que colapsa el marco** —`atan` converge en 90° — que salía como excepción en vez de
diagnóstico; y una afirmación **falsa** de que placa y cuerpo «no se traslapan». Las cuatro tienen
regresión verificada **en rojo** y revertida.

### I-37A — INTEGRADA en `main` (2026-07-29) — **el primer miembro sobre el catálogo neutral**

**Lo primero, porque delimita todo lo demás:** I-37A **no dibuja**. No hay vistas, preview, editor,
persistencia de proyecto, `RackSystemKind`, registros ni una línea de Plugin. El usuario **no ve nada
nuevo** al integrarla; lo que cambia es que el producto sabe qué es una columna, qué es una base y cómo se
conectan.

| Campo | Valor |
|---|---|
| Rama (eliminada tras integrar) | `architecture/cantilever-base-columna` |
| `Claim-Id` | `af0b650d-8a88-48c3-a328-b0b05c3bb61f` |
| **SHA técnico aprobado** por el Owner y por CI | `15523679e655364c146917ece338c7cecbe24023` (CI **30488839172**, success) |
| SHA final de rama | vive en `git log`; su delta contra el aprobado es **solo documentación de cierre** |
| **Validación en AutoCAD** | **NO APLICA** (`requires_autocad: false`, `requires_owner_validation: false`): no cambia dibujo ni interfaz |
| Veredictos normativos | `OWNER_APPROVED_ADR_0024` y `OWNER_AUTHORIZED_INTEGRATION_I_37A` |
| Bundle | **no ejecutado y no exigible**: el diff no toca `assets/`, catálogos, `deploy/` ni `.github/` |
| Diff contra la base `3c6ccf5` | **34** archivos: docs 10, Domain 7, Application 14, tests 3 |

**Qué entregó.** Contratos editables en `RackCad.Domain.Systems.Cantilever` (columna, base, conexión,
troqueles, tres placas independientes y el cartabón) y la resolución en
`RackCad.Application.Systems.Cantilever`: `CantileverSectionResolver` como **único** límite de parseo y
lookup, `CantileverColumnBaseSectionPolicy` inyectable por ids exactos,
`CantileverColumnBaseFrameResolver` como **única autoridad de marcos** —lee la orientación registrada en la
variante y falla cerrado ante un enum no declarado—, `CantileverColumnBaseConnectionPattern` como
**autoridad compartida** del patrón de agujeros, y `CantileverColumnBaseAssembly` como subensamble
inmutable con firma determinista.

**El datum, que el encargo no fijaba y hubo que declarar.** `y = 0` es el plano de contacto entre la cara
de conexión de la columna y la placa posterior; `z = 0` es el **fondo común** de la sección de la columna y
de la base; `x = 0` es el centro transversal de la columna. El de `z` es el consecuente: toda elevación de
conexión se mide desde el fondo de la base y la consume la columna, así que con dos orígenes verticales el
patrón compartido no querría decir nada. Queda escrito en
[`automation/state/I-37A.yml`](automation/state/I-37A.yml) para que se pueda corregir con una línea.

**Un hecho del preflight que conviene no perder:** en el repositorio **no hay imágenes de referencia**
—solo iconos de paquetes NuGet—. El patrón de pares simétricos de la placa inferior (`±p/2`, `±3p/2`, …,
sin troquel en el centro) está implementado tal como lo describe el encargo y cubierto por prueba, pero
**no se pudo contrastar contra una pieza real**. Si una lo contradice, el cambio es una función y su prueba.

**Ronda de correcciones del Owner sobre el primer candidato.** Cuatro defectos, corregidos en la misma
rama: la igualdad de `CantileverPunchDatum` no era válida para un value type (`Equals` delegaba en la
comparación tolerante mientras el hash redondeaba, y la tolerancia no es transitiva) ⇒ `Equals` exacto y
consistente con el hash, con `ApproxEquals` separado como el método geométrico; la orientación registrada
era dato que nadie leía ⇒ nace la autoridad de marcos, con la geometría vigente **numéricamente
idéntica**; faltaba validar que los troqueles **caben** ⇒ ocho validaciones bloqueantes con **tres códigos
nuevos** y uno retirado de un uso engañoso; y el conteo de archivos de la evidencia estaba mal medido ⇒
corregido con su causa escrita.

**Siguiente paso real.** La **definición física y el contrato de la siguiente subiniciativa de I-37**
—brazos y la estación completa—, que **no está reclamada** y que necesita del Owner la anatomía real de la
pieza antes de abrir rama. I-37 permanece como **iniciativa paraguas partida**; ninguna otra subiniciativa
está registrada ni reclamada.

### I-36D — INTEGRADA en `main` (2026-07-28) — **la primera geometría que RackCad firma**

**Lo primero, porque es lo que puede malinterpretarse:** las dimensiones, el área, el peso y las
propiedades de las 28 secciones S son **de AISC y se copian tal cual**. Lo que RackCad aporta —y
**declara**— es únicamente cómo se ven: la inclinación del patín, el filete y la punta. Es la primera
vez que una geometría del producto no es trazable punto por punto a un dato publicado, y por eso lleva
advertencia obligatoria.

| Campo | Valor |
|---|---|
| Rama (eliminada tras integrar) | `feature/perfiles-aisc-s` |
| `Claim-Id` | `964effe9-9e1a-4861-ac34-594b04da48c7` |
| **SHA técnico validado** por el Owner | `3ffe4dff3ac623dcb53fc715ebc5b81ed6bcde68` (CI **30410876362**, 4/4) |
| SHA final de rama | vive en `git log`; su delta contra el validado es **solo documentación** |
| **Validación en AutoCAD** | **APLICA y está APROBADA**, sin observaciones (`requires_autocad: satisfied`, `requires_owner_validation: satisfied`); veredicto `OWNER_APPROVED_ADR_0023` |
| DLL Debug validado | `6A88D9FEB097B5052429D2DF2660EC28992598F2616CCFD587840A44289DC3B7` (121 856 bytes) |
| Catálogo | **1 011** secciones; `S` = **28**, retirada de `excludedTypeCounts`; los cuatro CSV previos **byte-idénticos** |
| ADR | **ADR-0023 ACEPTADO** el 2026-07-28. No reemplaza a ADR-0020, 0021 ni 0022: los **extiende** |
| Suites al integrar | **2094** `RackCad.Tests` + **544** `RackCad.UI.Tests`, cero fallos, cero omitidas |
| Builds Debug | Application, UI y Plugin sin errores propios (2 `MSB3277` conocidas) |
| Bundle | **153 comprobaciones**; harness 10/10 |
| Rebase | **no-op**: `origin/main` no avanzó desde la base `202e456` |
| **MERGE_SHA** | vive en `git log --first-parent main`; este documento **no lo inventa** |
| Limpieza | rama local, rama remota y worktree **eliminados** tras confirmar el merge |

**Por qué S no se colapsó en W.** Los datos encajan —AISC tabula ambas con las mismas columnas— y
precisamente por eso era peligroso: el id se forma `namespace-token-designación`, así que `S24X121`
habría recibido **`AISC-W-S24X121`**, y el constructor de W la habría dibujado con patines paralelos
rotulada `TabulatedComplete`, la degradación silenciosa que ADR-0022 prohíbe.

**Dos gotchas que conviene no volver a descubrir.** El primero: el id real es `AISC-S-S10X25_4`, con
guion bajo — `StructuralSectionDesignationNormalizer` convierte el punto por ADR-0021 y cambiarlo habría
roto los 525 ids de HSS ya guardados. El segundo: **todo CSV generado necesita su línea `-text` en
`.gitattributes`**, o un clon con `core.autocrlf=true` le cambia los saltos de línea y su SHA-256 deja de
coincidir con el manifiesto; hay una guarda nueva que lo comprueba para todos los archivos generados.

**Pendientes preservados, sin implementar y sin rama abierta:** la mejora visual de **C y los demás
laminados** (I-36D cubrió sólo S), radios y chaflanes comerciales —que siguen **sin regla acreditada**,
porque la fuente no publica ninguno—, `bf/2tf` y `h/tw`, I-37 Cantilever, miembros estructurales,
materiales, conexiones y fabricación, cálculo estructural, sólidos 3D, round-trip de perfiles
independientes y familias adicionales. **Ninguno invalida lo implementado.**

**Siguiente iniciativa habilitada: I-37 — Cantilever MVP**, que **no** se implementó ni se abrió en esta
sesión.

### I-36C — INTEGRADA en `main` (2026-07-28) — **acceso, no funcionalidad nueva**

**Lo primero, porque es lo que se malinterpreta:** el catálogo y el generador paramétrico de perfiles
estructurales **ya estaban implementados** por I-36A e I-36B. I-36C **únicamente** añadió el acceso
visible **«Generar perfil estructural»** en el menú principal `RACKCAD`, reutilizando **exactamente el
mismo flujo** de `RACKSECCION`. **No hay un segundo generador.**

El defecto era de **descubribilidad**: la capacidad existía, estaba validada, y la única forma de
invocarla era escribir el comando.

| Campo | Valor |
|---|---|
| Rama (eliminada tras integrar) | `fix/acceso-menu-secciones-estructurales` |
| `Claim-Id` | `3afd368a-0eb4-44aa-8c8f-ebde72ed256f` |
| **SHA técnico validado** por el Owner | `86867e62bba9c52bd0855719b1f51ba99c3edcaa` (CI **30386035953**, 4/4) |
| SHA final de rama | vive en `git log`; su delta contra el validado es **solo documentación** |
| **Validación en AutoCAD** | **APLICA y está APROBADA**, sin observaciones (`requires_autocad: satisfied`, `requires_owner_validation: satisfied`) |
| Botón | «Generar perfil estructural», entre «Diseñar larguero» y «Abrir de la biblioteca de diseños», con el estilo `MenuButton` vigente |
| Acción | `MainMenuAction.GenerateStructuralSection` — **no** un `RackInsertionRequest` |
| Autoridad compartida | `StructuralSectionCommandFlow.Run(document)`, que consumen el botón y `RACKSECCION` |
| Suites al integrar | **2071** `RackCad.Tests` + **534** `RackCad.UI.Tests`, cero fallos, cero omitidas |
| Builds Debug | Application, UI y Plugin sin errores propios |
| Bundle | **147 comprobaciones** |
| Rebase | **no-op**: `origin/main` no avanzó desde la base `14317a5` |
| **MERGE_SHA** | vive en `git log --first-parent main`; este documento **no lo inventa** |
| Limpieza | rama local, rama remota y worktree **eliminados** tras confirmar el merge |

**Los siete puntos que el Owner aprobó:** botón visible; posición y estilo; cancelación del inspector;
cancelación del punto de inserción; inserción de `W12X26`; **equivalencia con `RACKSECCION`**; y
ausencia de regresiones en los sistemas existentes. Cero observaciones, cero bloqueos.

**Por qué la acción no es una inserción de rack.** El menú ya lleva un `RackInsertionRequest` tipado
para los seis sistemas que sabe diseñar (I-15). Una sección **no es un rack**: no tiene
`RackSystemKind` sobre el que despachar, no tiene payload de diseño que embeber y no tiene round-trip.
Un request con un `Kind` inventado empujaría esa mentira hasta el `switch` del host. El Plugin lee la
acción **después** de que la ventana modal se cierre, porque el flujo pide un punto y el editor de
AutoCAD tiene que estar libre.

**Cero duplicación, comprobada.** Cada pieza del caso de uso —carga fail-closed del catálogo, inspector,
inserción, aviso de unidades, peso, fidelidad— la menciona **exactamente un** archivo del Plugin, y 25
guardas de fuente lo fijan. Siete guardas de I-36B se reapuntaron al archivo del flujo: lo que fijan no
cambió, cambió dónde vive.

**Lo que NO cambió, verificado con `git diff`:** `assets/**` sin una línea —`secciones.csv`,
`blocks.csv` y el manifiesto de I-36A intactos—; `blocks-library.dwg` sin tocar; `src/RackCad.Domain`,
`deploy/` y `.github/` con **cero** archivos; y **cero archivos de geometría**. Los seis sistemas y la
biblioteca conservan título, orden y handler.

**Pendientes preservados, sin implementar y sin rama abierta:** perfiles IPS/S y su verificación frente a
la familia AISC `S` o al catálogo comercial; geometría visual mejorada de laminados; conicidad de
patines; radios y chaflanes acreditados; separación entre geometría tabulada y visual aproximada; I-37
Cantilever; miembros estructurales; materiales, conexiones y fabricación; cálculo estructural; sólidos
3D; round-trip de perfiles independientes; y familias adicionales. **Ninguno invalida lo implementado.**

**Siguiente iniciativa habilitada: I-37 — Cantilever MVP**, que **no** se implementó en esta sesión.

### I-36B — INTEGRADA en `main` (2026-07-28) — **segunda de la Fase 6**

El Owner **aprobó el gate `owner-validation`** tras ejecutar en AutoCAD el **smoke focalizado de cinco
puntos** y el **checklist completo de doce**, sin bloqueos. La iniciativa queda **integrada**; no queda
acción pendiente de I-36B.

Convierte las **983** secciones de I-36A en **geometría dibujable**, generada **en código** desde sus
dimensiones: nada de un bloque por designación. Aporta primitivas 2D/3D aditivas, constructores por
familia en dos niveles de detalle con **fidelidad declarada**, la **instancia prismática** donde vive la
longitud —la sección no la tiene—, cuatro vistas más una personalizada, **un único plan neutral** que
consumen igual el preview WPF y AutoCAD, un inspector mínimo y el comando **`RACKSECCION`**.

| Campo | Valor |
|---|---|
| Rama (eliminada tras integrar) | `architecture/geometria-secciones-estructurales` |
| **SHA técnico aprobado** por el Owner | `30ef95c56c9ce6d3120e13c29f971c40dd65fbec` (CI **30378134540**, 4/4) |
| SHA final de rama | vive en `git log`; su delta contra el aprobado es **solo documentación** |
| **Validación en AutoCAD** | **APLICA y está APROBADA** (`requires_autocad: satisfied`, `requires_owner_validation: satisfied`) |
| Geometría | **983 / 983** en los dos niveles de detalle, sin excepción; **289** `TabulatedComplete` (W), **694** `TabulatedDerived` (HSS, C, L), **cero** degradadas |
| Error de área medido | W 0.732 % máx · HSS 10.927 % · C 5.545 % · L 3.012 %. El del HSS es **diferencia de definición** (AISC usa `tdes`, la geometría dibuja `tnom`; con `tdes` cae a 4.581 % máx y cero filas sobre el 5 %) |
| Suites al integrar | **2043** `RackCad.Tests` + **523** `RackCad.UI.Tests`, cero fallos, cero omitidas |
| Builds Debug | Application, UI y Plugin sin errores propios (2 `MSB3277` conocidas en Plugin) |
| Bundle | **147 comprobaciones**, DLL y catálogos idénticos, cero DLL de Autodesk |
| ADR | **ADR-0022 ACEPTADO** el 2026-07-28 por Mario Pérez, Owner. No reabre ADR-0020 ni ADR-0021 |
| Rebase | **no necesario**: `origin/main` no avanzó desde la base `eafb785`. Rebase final **no-op** |
| **MERGE_SHA** | vive en `git log --first-parent main`; este documento **no lo inventa** |
| Limpieza | rama local, rama remota y worktree **eliminados** tras confirmar el merge |

**Dos rondas de corrección antes de aprobar.** La primera validación rechazó parcialmente el gate: las
generatrices salían solo del contorno exterior, así que un **HSS visto de lado se dibujaba macizo**; y un
perfil proyectado exactamente a lo largo de X o Y **colapsa a una recta** y se seguía emitiendo como
polilínea **cerrada** —en AutoCAD, área cero recorrida dos veces e imposible de seleccionar—. Ambos están
corregidos, con la invariante viviendo en el **tipo**: `SectionPlanCurve` rechaza una curva cerrada
unidimensional, y el adaptador copia `IsClosed` tal cual, así que no queda camino al dibujo.

**Los canales C no se ven como los de una librería CAD comercial, y está aceptado.** Al compararlos, el
Owner constató que falta la **conicidad de los patines**, los **redondeos de punta** y las **transiciones
del laminado**, y que esa diferencia es la que explica su error de área. Aceptó sin bloquear: los canales
son **`TabulatedDerived`**, la geometría es honesta sobre lo que puede afirmar y **no se inventan** esas
dimensiones aquí. **No son geométricamente idénticos a un perfil comercial**, y la documentación no lo
afirma en ningún punto.

**Requisito futuro OBLIGATORIO registrado: perfiles IPS/S y geometría visual mejorada de perfiles
laminados.** Una iniciativa futura y separada deberá incorporar IPS —verificando su correspondencia con
la familia AISC `S` o con el catálogo comercial de la empresa—, importar su fuente, modelar la
inclinación de los patines, representar radios y chaflanes **cuando exista una regla acreditada**, y
mejorar visualmente C y los demás laminados; manteniendo **separadas** la geometría tabulada y la visual,
**declarando** cuándo una representación visual es aproximada, y **sin sustituir ni alterar** la
geometría tabulada de I-36B. No se mezcla con Cantilever salvo que su contrato lo exija. **No se abrió**
rama, contrato ni worktree para ella. Registrado en `docs/ideas-futuras.md`, en la decisión versionada de
I-36B, en su evidencia, en su estado, en la guía y en ADR-0022.

**Lo que NO cambió, verificado con `git diff`:** `assets/catalogs/**` sin una línea —`secciones.csv`,
`blocks.csv` y el manifiesto de I-36A intactos—; `blocks-library.dwg` sin tocar; `src/RackCad.Domain`,
`deploy/` y `.github/` con **cero** archivos. En UI y Plugin **todo lo aportado son archivos nuevos**: no
se modificó ni un archivo de los sistemas vigentes. El único archivo preexistente tocado fuera de `docs/`
es `README.md`, porque WORKFLOW §8 obliga a registrar allí un comando de AutoCAD nuevo en la misma rama.

**Siguiente iniciativa habilitada: I-37 — Cantilever MVP**, que **no** se implementó ni se abrió en esta
sesión.

### I-36A — INTEGRADA en `main` (2026-07-28) — **abre la Fase 6**

El Owner **aprobó el gate `owner-validation` y sus siete puntos**. La iniciativa queda **integrada**; no
queda acción pendiente de I-36A.

Funda el **catálogo neutral de secciones estructurales**: la sección transversal deja de ser lo mismo
que el miembro y que la pieza comercial. Importa **983** secciones de la AISC Shapes Database v16.0 —W
289, HSS rectangular/cuadrado 525, C 32, L 137— con un importador reproducible fuera del producto y un
lector CSV **estricto** propio. **No dibuja, no migra y no toca ningún sistema vigente.**

| Campo | Valor |
|---|---|
| Rama (eliminada tras integrar) | `architecture/catalogo-secciones-estructurales` |
| **CODE_SHA aprobado** por el Owner | `5cd526cca252ffcd30dc0e598c8e3049632ea4ec` |
| CI del SHA aprobado | **30354958938**, 4/4 |
| SHA final de rama | `c899a367fa76cd16218f364d438bc3491908cd2e` (CI **30363426285**, 4/4) — su delta contra el aprobado es **solo documentación** |
| **Validación en AutoCAD** | **NO APLICA** por decisión expresa del Owner: no cambia dibujo, bloques, comandos ni comportamiento visible (`requires_autocad: false`) |
| Conteos | W **289**, HSS-RECT **525** (126 cuadrados), C **32**, L **137**, total **983**; excluidos 1 316; **filas seleccionadas rechazadas 0** |
| Fuente | AISC Shapes Database v16.0, SHA-256 `82D0CEB96A0D938AE1A6BD9637CB10A1E269225B5D668DCE5B0BDC8D86013496`; el libro **no se versiona** |
| Suites al integrar | **1851** `RackCad.Tests` + **494** `RackCad.UI.Tests`, cero fallos, cero omitidas |
| Builds Debug | UI 0 errores / 0 advertencias; Plugin 0 errores propios y 2 `MSB3277` conocidas |
| Bundle | 147 comprobaciones; los **siete** archivos nuevos dentro, con hashes idénticos a `assets/catalogs` |
| ADRs | **ADR-0020** aceptado (reemplaza a ADR-0008 **solo en autoridad conceptual**); **ADR-0021** aceptado el 2026-07-28 (**no** reemplaza ADR-0005) |
| Rebase | **no necesario**: `origin/main` no avanzó desde la base `a35374f`; verificado con `git rebase origin/main` → *up to date* |
| **MERGE_SHA** | vive en `git log --first-parent main`; este documento **no lo inventa** (se escribe antes del merge) |
| Limpieza | rama local, rama remota y worktree **eliminados** tras confirmar el merge |

**Lo que NO cambió, verificado con `git diff`:** `assets/catalogs/secciones.csv` byte-idéntico y los
diez catálogos vigentes sin una línea; `blocks.csv` y `blocks-library.dwg` intactos; `src/RackCad.Domain`,
`src/RackCad.UI`, `src/RackCad.Plugin`, `deploy/` y `.github/` con **cero archivos cambiados**. El único
cambio en Application fuera del namespace nuevo es que `CsvCatalogReader` **delega** su parser léxico en
`CsvLexer`, con el comportamiento tolerante histórico intacto y fijado por regresiones.

**Siguiente iniciativa habilitada: I-36B** — geometría y representación prismática, rama
`architecture/geometria-secciones-estructurales`, **reservada y todavía sin crear**. Se reclama en una
iniciativa separada; I-36A no la abrió.

### I-23 — INTEGRADA en `main` (2026-07-27) — **cierra la Fase 5**

El Owner **aprobó el smoke mínimo en AutoCAD 2025** sobre el DLL Debug del SHA exacto del candidato. La
iniciativa queda **integrada**; no queda acción pendiente de I-23.

| Campo | Valor |
|---|---|
| Rama (eliminada tras integrar) | `refactor/namespaces-sistemas` |
| **CODE_SHA / BUILD_SHA aprobado** por el Owner | `5d49a6cc990c5fc72e321aea37dd5bc2d3d4a128` (11 ahead / 0 behind) |
| CI del candidato | **30304742946**, 4/4 sobre `5d49a6c` |
| **DLL Debug** validado | `AssemblyInformationalVersion = 1.0.0+5d49a6cc990c5fc72e321aea37dd5bc2d3d4a128`, SHA-256 `D2944E25C20098CD57AA15DA143EB2C7412710ED61A78BE548B8CD87146D43EE` |
| Smoke aprobado | `NETLOAD`, `RACKCAD`, un editor de sistema y `RACKCABECERA`, sin errores de carga, comandos, XAML ni recursos ([registro](initiatives/I-23-autocad-smoke.md)) |
| Suites al integrar | **1619** `RackCad.Tests` + **494** `RackCad.UI.Tests`, cero fallos, cero omitidas |
| Builds Debug | UI 0 errores / 0 advertencias; Plugin 0 errores propios y 2 `MSB3277` conocidas, con AutoCAD cerrado |
| Rebase | **no necesario**: `origin/main` no avanzó desde la base `b43b5d1` |
| **MERGE_SHA** | vive en `git log --first-parent main`; este documento **no lo inventa** (se escribe antes del merge) |
| Limpieza | rama local, rama remota y worktree **eliminados** tras la CI post-merge verde |

Qué dejó integrado: los **namespaces finales por sistema** en los cuatro proyectos de producto, con
`Drawing` para la materialización, `RackFrames` para la cabecera física, el renombre fósil
`DynamicSystemPlan` a `HeaderRunPlan` y las guardas que impiden que la separación vuelva a aplanarse. El
detalle está en §1 y el contrato en
[`initiatives/I-23-namespaces-sistemas.md`](initiatives/I-23-namespaces-sistemas.md).

**Con I-23 se cierra la Fase 5.** Lo siguiente del plan es **I-25 — `feature/guardas-traseras`**, que
sigue en **backlog diferido** (ni completada ni descartada) y que ya no está bloqueada por el estorbo de
I-23. **Push Back v1 queda estable.** La **congelación funcional de I-23 termina al integrar**: lo que
queda vigente es la regla namespace-carpeta, que las guardas comprueban en cada CI.

### I-35 — INTEGRADA en `main` (2026-07-27)

El Owner **aprobó explícitamente** la validación manual en AutoCAD 2025 del candidato técnico. La
iniciativa queda **integrada**; no queda acción pendiente de I-35.

| Campo | Valor |
|---|---|
| Rama (eliminada tras integrar) | `feature/editor-avanzado-push-back` |
| **CODE_SHA / BUILD_SHA aprobado** por el Owner | `f2be30c20a7ff8958a24ddf078a5310dab5dbfe0` |
| CI del candidato | **30293536290**, 4/4 sobre `f2be30c` |
| **DLL Debug** validado | `AssemblyInformationalVersion = 1.0.0+f2be30c20a7ff8958a24ddf078a5310dab5dbfe0`, SHA-256 `4FE530EFA0FFAEF005B20253A1C0F68BF99D321A82766D4FF559A3367E99C101` |
| Punta de la rama antes del cierre documental | `ec52b678e7058f556e49b46cab4b0f38967e50d4` (CI **30293863850**, 4/4) — delta contra el candidato: **solo** `docs/automation/state/I-35.yml`, sin cambio de binario |
| Suites al integrar | **1612** `RackCad.Tests` + **491** `RackCad.UI.Tests`, cero fallos, cero omitidas |
| Builds Debug | UI 0 errores / 0 advertencias; Plugin 0 errores propios y 2 `MSB3277` conocidas, con AutoCAD cerrado |
| Rebase | **no necesario**: `origin/main` no avanzó desde la base `52ce27f` |
| **MERGE_SHA** | vive en `git log --first-parent main`; este documento **no lo inventa** (se escribe antes del merge) |
| Limpieza | rama local, rama remota y worktree **eliminados** tras la CI post-merge verde |

Qué dejó integrado: el **editor avanzado de módulos de Push Back** (PB-011) — edición longitudinal de
cabeceras y separadores, configuración transaccional, altura manual de cabecera, refuerzo total o parcial
del poste derivado, cantidad y separación globales de separadores, y restauración individual y global. El
detalle funcional completo está en §1 y el contrato en
[`initiatives/I-35-editor-avanzado-push-back.md`](initiatives/I-35-editor-avanzado-push-back.md).

**Deuda que hereda quien siga:** ninguna nueva. Las que ya existían —la decisión del Owner sobre
`DesviadorCellsAreByPost`, la **defensa** que I-34 dejó fuera y el **preview visual** diferido por I-18—
siguen abiertas y **no** las toca I-35.

### I-34 — INTEGRADA en `main` (2026-07-27)

El Owner **aprobó toda la validación manual en AutoCAD 2025**. La iniciativa queda **integrada**; no
queda acción pendiente de I-34.

| Campo | Valor |
|---|---|
| Rama (eliminada tras integrar) | `feature/edicion-masiva-seguridad` |
| **CODE_SHA / BUILD_SHA aprobado** por el Owner | `dbdda74860052c481998da8b63383cf68ec499cc` |
| CI del candidato | **30283957763**, 4/4 sobre `dbdda74` |
| Base | `origin/main` `7e48b5c06afb790621d4997aa93e44e0b53e8af7` — **no avanzó** desde el reclamo, así que **no hubo rebase** y el árbol que el Owner validó es exactamente el integrado (WORKFLOW §6) |
| **DLL Debug** verificado en el cierre | `AssemblyInformationalVersion = 1.0.0+dbdda74860052c481998da8b63383cf68ec499cc`, SHA-256 `5353C298B5B099BA9DEDAA42C2252DD6891952C7FE83EFD4C0261E4B82796E39` — **bit a bit el aprobado** |
| Suites en el cierre | `RackCad.Tests` 1522, `RackCad.UI.Tests` 469 (+71 sobre la base) |

**Qué aprobó el Owner**: desviador, tope y **parrilla** del Selectivo; desviador y guía del Dinámico;
desviador y **tope posterior** de Push Back; los alcances Celda / Nivel / Frente-o-Poste / Todo; matrices
dentadas y celdas ausentes; los **contadores vivos de parrilla**; dibujo, BOM, persistencia, reapertura,
actualización y GUID; el incremento de altura de los diálogos; `Desactivar` como estado inicial; y la
regresión compartida de los demás diálogos.

**Qué entregó**: una fundación pura sobre `SelectionMatrixModel` (celda primaria transitoria, estado
Activar/Desactivar, cuatro alcances, celdas ausentes ignoradas, **una** notificación agregada por
operación y **sin rebuild**), la fila WPF compartida `SelectionMatrixBulkBar`, y la adopción por los
**cuatro** diálogos. La **parrilla** entró por addendum del Owner conservando su **contador vivo**,
resuelto con un **adorno opt-in y neutral** del control (`CellAdornment` + `RefreshAdornments`) que deja
los otros tres diálogos sin una sola línea de cambio. Corrigió además un defecto propio: un valor **no
definido** de `SelectionMatrixScope` se interpretaba como «Todo» y reescribía la rejilla entera; ahora
falla cerrado.

**Alcance vivo en `RackCad.UI` únicamente**: Domain, Application y Plugin no tienen un solo cambio, y
catálogos, bloques DWG, `deploy/` y los workflows de CI quedaron intactos.

**La defensa NO entró y NO bloqueó**: pasa a `ideas-futuras.md` como **candidato futuro independiente**,
desligado de I-34, con la decisión que habría que tomar antes de abordarla.

**Siguiente**: **I-25** (`feature/guardas-traseras`) e **I-23** (namespaces, cierra la Fase 5).
**I-35** (`feature/editor-avanzado-push-back`, PB-011) está **en curso y detenida esperando decisión del
Owner**; su rama no fue modificada por esta integración. Al rebasar sobre el nuevo `main` encontrará un
conflicto **mecánico y documental** en `docs/initiatives/README.md` (ambas iniciativas añaden su entrada
al índice) y probablemente otro adyacente en `docs/ideas-futuras.md` (I-34 reescribió el bullet PB-007,
que queda justo antes del PB-011 que I-35 amplió). Ninguno es funcional.

### I-33 — INTEGRADA en `main` (2026-07-27)

El Owner **aprobó toda la validación manual**, incluida la **ronda focalizada de fronteras físicas**. La
iniciativa queda **integrada**; no queda acción pendiente de I-33.

| Campo | Valor |
|---|---|
| Rama (eliminada tras integrar) | `feature/frente-en-blanco` |
| **CODE_SHA / BUILD_SHA aprobado** por el Owner | `b840cfe24578bc9faa3b13dad8b11d90d47aad84` |
| CI del candidato | **30240730244**, 4/4 sobre `b840cfe` |
| Punta de la rama antes del commit documental | `caaad8851780fb0ff33fc3de1fe5866850db4515` (CI **30240912689**, 4/4) — delta contra `b840cfe`: **solo** `docs/automation/state/I-33.yml`, sin cambio de binario |
| **DLL Debug** verificado en el cierre | `AssemblyInformationalVersion = 1.0.0+caaad8851780fb0ff33fc3de1fe5866850db4515`, SHA-256 `51F3FA7F6A9957EFF70689C782790A2C22644F882334FF7092569D73C21A7509` |
| Suites al integrar | **1522** `RackCad.Tests` + **398** `RackCad.UI.Tests`, cero fallos, cero omitidas |
| Builds Debug | UI 0 errores / 0 advertencias; Plugin 0 errores y 2 `MSB3277` conocidos, con AutoCAD cerrado |
| Rebase | **no necesario**: `origin/main` no avanzó desde la base `0e505d8` |
| **MERGE_SHA** | vive en `git log --first-parent main`; este documento **no lo inventa** (se escribe antes del merge) |
| Limpieza | rama local, rama remota y worktree **eliminados** tras la CI post-merge verde |

Qué dejó integrado: el **frente en blanco** (PB-014) para el **Dinámico** y **Push Back**, con la autoridad
única `DynamicFrontActivation` y —decisión del Owner— la **frontera compartida por dos frentes en blanco
que no existe**. El detalle funcional completo está en §1 y el contrato en
[`initiatives/I-33-frente-en-blanco.md`](initiatives/I-33-frente-en-blanco.md).

**Deuda que hereda quien siga:** la decisión sobre `DesviadorCellsAreByPost` del **Dinámico** sigue
**pendiente del Owner** — I-33 corrigió la **forma** de la rejilla del desviador (ya recibe la lista por
poste), pero la **lectura de la celda** en el dibujo continúa siendo por frente. Registrada en
`ideas-futuras.md`.

### I-32 — INTEGRADA en `main` (2026-07-27)

El Owner ejecutó la revalidación manual dirigida y confirmó **«Listo, todo correcto»**. La iniciativa
quedó **integrada**; no queda acción pendiente de I-32.

| Campo | Valor |
|---|---|
| Rama (eliminada tras integrar) | `fix/correcciones-push-back`, punta final `98cfbe3a5e84fac84d6127c1753292feb66dfc1e` |
| **MERGE_SHA** | `236619d9281041f9aead884f11a1f93d6f4c8599` (merge `--no-ff`, dos padres: `91eb53c` + `98cfbe3`) |
| CI del merge | **30228331452**, 4/4 sobre `236619d` |
| **CODE_SHA** funcional | `f911d75350702fb176e123a59a105d40f63690ec` |
| **BUILD_SHA validado** (el que el Owner cargó) | `a0c3f27c2447a4e1f85707ef9f3ad311765e3a43` |
| **DLL SHA-256** aprobado | `B7B15802D19C90BBE40B19546423F9CC1850645051C1DA971DA2552778B2E931` |
| CI del candidato | **30226757221**, 4/4 sobre `a0c3f27` |
| Limpieza | rama local, rama remota y worktree **eliminados** |

**Qué corrigió.** Diez de los catorce hallazgos del reporte del Owner sobre el Push Back ya integrado
(PB-002…006, 008…010, 012, 013), cada uno con su regresión observada fallando sin el fix. Además:

- **PB-004 — elevaciones.** El larguero **posterior** es el ancla y conserva su troquel; el de
  entrada/salida se deriva y se ajusta al suyo. Una sola autoridad, `PushBackElevations`, y un
  **override opt-in** que llega a los builders compartidos como último parámetro opcional en sus
  **cuatro ámbitos** —frente, poste, proyección y envolvente— sin que el Selectivo ni el Dinámico
  cambien una línea de comportamiento.
- **Seguridad.** `SafetySide` mezclaba **tres ejes ortogonales** —pertenencia por poste, orientación y
  extremo longitudinal—; ahora se resuelven por separado. Un `Right` en Push Back se dibuja **delante**,
  espejado, nunca atrás. Y el **default** del protector lateral vuelve a poner uno en **cada poste
  extremo**: el primero sin espejo, el último espejado, ninguno interior.

**La regla geométrica asimétrica final de la cama** —lo que costó cuatro validaciones rechazadas:

1. **Entrada/Salida** — mate `LARGUERO_IN_OUT.TROQUEL_CAMA` ↔ `RIEL_DE_CINTA_CALIBRE_12.TROQUEL_IN`.
2. **Posterior e intermedios** — tangentes a la **línea del ORIGEN** del bloque, que es una recta
   **paralela** a la anterior y **distinta** de ella.
3. **Una sola `RotationRadians`** para todo el bloque, resuelta por `PushBackBedRotation`.
4. El larguero **posterior** es el **ancla** y queda fijo en su troquel.
5. El larguero **bajo** se selecciona **globalmente** por menor error contra 7/192, sobre la retícula de 2".
6. **`LONGITUD` = fondo estructural completo**; el riel puede sobresalir por detrás, y eso es esperado.

> **Trampa que costó cuatro rechazos:** derivar la rotación como `atan2(HighMate − ExitMate)` trata los
> dos contactos como si compartieran recta. **No la comparten.** Su firma inconfundible es que el contacto
> posterior queda a **exactamente 1.25"** de la línea del origen — la separación entre las dos paralelas.
> Si vuelve a aparecer ese 1.25", es esto.

**No queda acción pendiente de I-32.** La integración se hizo con `git merge --no-ff` sobre la punta
remota, sin squash, sin force y sin PR; la limpieza de rama y worktree quedó completada. Los **cuatro
DLL** de las validaciones rechazadas —`2210e67`, `557858d`, `2641830` y `9a87c7c`— siguen **obsoletos**;
el único artefacto válido es el de `a0c3f27` con SHA-256 `B7B15802…`, que **no se recompiló** en ningún
momento del cierre.

Evidencia completa en
[`automation/evidence/I-32-autocad-validation.md`](automation/evidence/I-32-autocad-validation.md).

### I-18 — cerrada

**I-18 (Push Back) quedó integrada en `main` el 2026-07-25** — merge `--no-ff` `77031be` desde
`feature/push-back` (`4f93abe`), CI verde en los cuatro jobs (run 30139506411), rama y worktree
eliminados. No queda acción pendiente de I-18.

Qué dejó integrado: Push Back como **primer sistema construido sobre el patrón de módulos** —descriptor,
documento versionado, resolver y builders por vista, BOM, editor sobre el shell común y draw adapter—
**componiendo** la cama `FlowBedType.Pushback` y la geometría del Dinámico **sin editar** el código de los
otros sistemas, que era el criterio de salida de la Fase 4. El registro es aditivo: `RackSystemKind`,
`SystemRegistry`, `EditorModuleRegistry`, `KindHandlerRegistry`, menú, comandos `RACKPUSHBACK`/`RPB`,
inserción y persistencia con metadata I-11 y carga legacy; los consumidores (`RACKEDITAR`,
`RACKBOMTOTAL`, `RACKDUPLICAR`, `RACKLAYOUT`) lo adoptan por el registro, sin una sola rama nueva.

Cerró además dos deudas transversales: nace [`docs/guias/agregar-un-sistema.md`](guias/agregar-un-sistema.md)
desde la experiencia real (retira el apéndice temporal de `ARCHITECTURE.md`, DOC-02 de I-06), y se extrae la
**infraestructura de preview compartida** del renderer Dinámico, ya consumida por los dos editores, con la
equivalencia del Dinámico **medida** (misma firma de escena sobre 736 primitivas antes y después).

**Deuda abierta que hereda quien siga:** el **preview visual** sigue siendo insatisfactorio para el Owner y
su estandarización completa se **difiere a una iniciativa transversal futura** que abarque a los tres
editores. Parte de una sola tubería compartida, no de dos painters divergentes. **No está aprobado
visualmente** y no debe presentarse como tal.

**Siguiente:** quedan **I-25** (`feature/guardas-traseras`, sobre I-22) e **I-23** (namespaces, cierra
la Fase 5, depende de todas).

## 5. Última verificación vigente

**Perfil propio para las pruebas (`fix/pruebas-perfil-aislado-main`) — 2026-12-30:** las suites, los builds, la CI, la cobertura y la revisión del
Candidato `4f525436e` están en su [evidencia](automation/evidence/fix-pruebas-perfil-aislado.md). El commit de cierre, solo documental, se acredita con su
propia CI (ADR-0083). No lleva fila en ROADMAP ni tag de integración, y no pide validación en AutoCAD porque las rutas de producción no cambian.

**`TROQUEL_TOPE` sin repetir (`fix/troquel-tope-duplicado`) — 2026-12-30:** las suites, los builds, la CI, la cobertura y la revisión del Candidato
`2fdf29048` están en su [evidencia](automation/evidence/fix-troquel-tope-duplicado.md). El commit de cierre, solo documental, se acredita con su propia CI
(ADR-0083). No lleva fila en ROADMAP ni tag de integración, y no pide validación en AutoCAD porque no cambia ninguna colocación.

**I-81 — 2026-12-20:** las suites, los builds, la CI, la cobertura y la conformidad del Candidato están en su
[evidencia](automation/evidence/I-81-evidence.md) §12; la prueba técnica en AutoCAD, del Candidato anterior, en §9. El cierre, el merge y su CI, en el tag
`integration/I-81`.

**I-80 — 2026-12-20:** las suites, los builds, la CI, la conformidad y la comprobación en AutoCAD del Candidato están en su
[evidencia](automation/evidence/I-80-evidence.md) §13. El cierre, el merge y su CI, en el tag `integration/I-80`.

**Pruebas del clásico no obligatorias (`fix/pruebas-del-clasico-no-obligatorias`) — 2026-12-20:** sobre el Candidato `35166dc66`:
- Core Full en local, sobre ese SHA exacto y con el árbol limpio: 23 343 = 22 940/0/403; build Debug de la solución, con UI y Plugin, con 0 errores;
- CI de push 50644251758 en verde y cobertura 50644258143: corrieron 4 072 pruebas de ventanas y 23 343 de Core, ninguna Legacy, y las líneas y ramas
  cubiertas suman lo mismo que en `main` `8d278dfce`;
- **UI Full en local: no se repitió sobre ese SHA.** El Owner dio por buena la de ese mismo día sobre `8d278dfce`, entonces todavía con las Legacy:
  4 523 = 4 475/0/48. La rama no toca `src/`, `tests/` ni `assets/`.

`main` no avanzó desde la base de la rama. El commit de cierre, solo documental, se acredita con su propia CI (ADR-0083). No lleva fila en ROADMAP ni tag de
integración. No hay validación en AutoCAD porque no cambia el producto.

**Pruebas más cortas y sin repeticiones (`fix/calculo-push-back`) — 2026-12-20:** sobre el Candidato `93004391b`, que reúne las tres ramas:
- Core Full en local, sobre ese SHA exacto y con el árbol limpio: 23 378 = 22 975/0/403;
- build Debug de la solución, con UI y Plugin, con 0 errores;
- CI de push 50632819231 en verde y cobertura 50632821235: 86 724 de 93 715 líneas y 42 110 de 52 445 ramas; trabajo Core con cobertura, de 4.9 a 8.1 minutos en cuatro muestras, tres de ellas sobre `c91f93377`;
- **UI Full en local:** el Owner la dejó para después de integrar. Se corrió ese mismo día sobre el merge `8d278dfce`: 4 523 = 4 475/0/48;
- **sin validación en AutoCAD:** el cambio no altera lo que se dibuja, y el Owner ordenó integrar sabiéndolo.

`main` no avanzó desde la base de las ramas. El commit de cierre, solo documental, se acredita con su propia CI (ADR-0083). Como los arreglos puntuales
anteriores, no lleva fila en ROADMAP ni tag de integración.

**Arreglo de la suite de ventanas de la CI (`fix/ci-pruebas-de-ventanas`) — 2026-12-19:** el Candidato y sus corridas están en su
[evidencia](automation/evidence/fix-ci-pruebas-de-ventanas.md). La suite de ventanas no se corrió en local porque quita el foco; cuenta la de la CI.

**Arreglo de los tiempos de la CI (`fix/ci-tiempo-de-cobertura`) — 2026-12-19:** sobre el Candidato `d668e7c5`, la punta con el cambio completo:
- las dos suites Full en local, sobre ese SHA exacto y con el árbol limpio (Core 23 342 = 22 939/0/403; UI 4 523 = 4 475/0/48);
- build Debug de la solución, con UI y Plugin, con 0 errores;
- CI de push 50577091012 en verde, 4 de 4, y cobertura 50577114431, 50577118475 y 50577122698: 86 718 de 93 708 líneas y 42 107 de 52 443 ramas, sin una
  distinta de las de `main` `f765cdad3` (50553926871);
- trabajo Core con cobertura: de 7.9 a 12.5 minutos en nueve muestras; antes, de 12.1 a 17.9 en las que terminaban.

`main` no avanzó desde la base de la rama, así que no hubo rebase. No hay Owner Validation en AutoCAD porque no cambia el producto. El commit de cierre, solo
documental, lleva su propio CI y sus dos suites Full en local. Como los arreglos puntuales anteriores, no lleva fila en ROADMAP ni tag de integración: la CI posterior al merge se lee en
la corrida de `push` del merge en `main`.

**Cierre de I-75 e I-76 — 2026-12-14:** sobre el Candidato `a0c0cae0`, el último commit de producto de la rama:
- las dos suites Full en local, sobre ese SHA exacto y con el árbol limpio (Core 21 452 = 21 049/0/403; UI 3 684 = 3 636/0/48);
- builds Debug de UI y Plugin;
- CI de push 49300608798 en verde, 4 de 4.

Owner Validation «Todo pass» con el DLL combinado `50e9b753` (desviación). `main` no avanzó desde la base de las ramas, así que no
hubo rebase. El commit de cierre, solo documental, lleva su propio CI y sus dos suites Full. El merge `--no-ff`, la CI posterior al
merge con cobertura, la cobertura diferida del Candidato y la limpieza se registran en los tags `integration/I-75` e `integration/I-76`.
Detalle en la [evidencia](automation/evidence/I-76-evidence.md) §5.

**Cierre de I-74 (Lote 01) — 2026-12-09:** Candidato final `f8ef8d45` con las dos suites Full en local sobre ese SHA exacto y con el árbol limpio,
builds Debug de UI y Plugin, CI de push exacta en verde, conformidad del Architect (Codex, conformidad 4) y del Coordinador (SAME-SESSION ROLE), y
Owner Validation aprobada con el DLL combinado `a44b2557`, desviación aceptada por el Owner. Sobre esa fusión pasaron también las dos suites Full.
El commit de cierre, solo documental, lleva su propio CI. El merge `--no-ff`, la CI posterior al merge con cobertura, la cobertura diferida del
Candidato y la limpieza se registran en `integration/I-74`. SHAs y conteos, en la [evidencia](automation/evidence/I-74-evidence.md) §§11–12.

**Cierre de I-72 — 2026-12-08:** Candidato final `8be9134d` con las dos suites Full en local sobre ese SHA exacto y con el árbol limpio, builds
Debug de UI y Plugin, CI de push exacta en verde al primer intento, conformidad del Architect y del Coordinador (SAME-SESSION ROLE) y Owner Validation
aprobada. READY-09 pidió A-18, por tres ediciones de A-6 posteriores a su versión, y movió el Candidato de `2dff8f8e` a `8be9134d`. El commit de
cierre, solo documental, lleva su propio CI. El merge `--no-ff`, la CI posterior al merge con cobertura, la cobertura diferida del Candidato y la
limpieza se registran en `integration/I-72`. SHAs y conteos, en la [evidencia](automation/evidence/I-72-evidence.md) §§69–70.

**Cierre de I-73 — 2026-12-08:** Candidato final `48ed5f01` con las dos suites Full en local sobre ese SHA exacto y con el árbol limpio, builds Debug
de UI y Plugin, CI de push exacta (el primer intento rojo por la prueba de foco de I-73 con la lista abierta; el Coordinador aceptó el segundo, verde, sobre el mismo SHA y la misma rama), conformidad del Architect y del Coordinador, y Owner Validation aprobada sobre el DLL exacto (sin smoke de la sesión en esa
ronda, por orden del Owner; G1, READY y el Candidato después de la OV, según A-2). El commit de cierre, solo documental, lleva su propio CI. El merge
`--no-ff`, la CI posterior al merge con cobertura, la cobertura diferida del Candidato y la limpieza se registran en `integration/I-73`. SHAs y conteos,
en la [evidencia](automation/evidence/I-73-evidence.md) §11.

**Cierre de I-71 — 2026-11-28:** Candidato final con las dos suites Full en local sobre ese SHA exacto y con el árbol limpio, builds Debug de UI y Plugin,
CI de push exacta (el primer intento rojo por las seis pruebas de binding de I-70; el Coordinador aceptó el segundo, verde, sobre el mismo SHA y la misma
rama), conformidad del Architect y del Coordinador, y Owner Validation aprobada sobre el DLL exacto. El commit de cierre, solo documental, lleva su propio
CI y sus suites Full. El merge `--no-ff`, la CI posterior al merge con cobertura, la cobertura diferida del Candidato y la limpieza se registran en
`integration/I-71`. SHAs y conteos, en la [evidencia](automation/evidence/I-71-evidence.md) §5, §8, §9 y §11.

**Cierre de I-70 — 2026-11-28:** Candidato con CI de push exacta, las dos suites Full en local sobre ese SHA exacto (UI Full en su 2.ª corrida, con la 1.ª
registrada como no determinismo y aceptada por el Owner), builds Debug, cobertura del Candidato y smoke sobre el DLL exacto. READY y la conformidad de
Architect + Coordinator las dispensó el Owner. El commit de cierre, solo documental, lleva su propio CI. El merge `--no-ff`, la CI posterior al merge con
cobertura, la cobertura diferida del Candidato y la limpieza se registran en `integration/I-70`. SHAs y conteos, en la
[evidencia](automation/evidence/I-70-evidence.md) §9.

**Cierre de I-64 — 2026-11-27:** Candidato `c0dd7a6b` con CI de push exacta, las dos suites en local sobre ese SHA, revisiones
independientes por parte, smokes de la sesión en AutoCAD y la validación del Owner por prueba guiada, con su excepción a la regla del SHA
exacto. Sin paquetes por fase, READY ni conformidad del Architect: el 2026-11-24 el Owner ordenó construir ventana por ventana, sin contrato
ni Architect. El commit de cierre (solo documental) lleva su propio CI. El merge `--no-ff`, la CI posterior al merge con cobertura, la
cobertura diferida del Candidato y la limpieza se registran en `integration/I-64`.

**Cierre de I-68 — 2026-11-09:** Candidato `68d9fb9a` con READY PASS (Architect y Coordinator CONFORMING), evidencia local Full, builds, CI exacta, cobertura y humo en
Excel real, y Owner Validation PASS. El commit de cierre (solo documental) lleva su propia evidencia. El merge `--no-ff`, la CI posterior con cobertura y la limpieza se registran en
`integration/I-68`.

**Cierre de I-67 — 2026-11-09:** Candidato `b6b988fb` con READY PASS (Architect y Coordinator CONFORMING), evidencia local Full, builds, CI exacta y cobertura,
y Owner Validation APROBADA. El commit de cierre (solo documental) lleva su propia evidencia. El merge `--no-ff`, la CI posterior con cobertura y la limpieza se registran en
`integration/I-67`.

**Cierre de I-65 — 2026-11-03:** Candidato final con READY PASS (Architect y Coordinator CONFORMING), evidencia local Full, builds y
CI exacta, y Owner Validation APROBADA (W-R1a, W-R1b y W-R2). El commit de cierre (solo documental) lleva su propio CI. El merge
`--no-ff`, la CI posterior al merge con cobertura y la cobertura diferida del Candidato se registran en `integration/I-65`; la limpieza,
por orden del Owner, va después del tag.

**Cierre de I-63 — 2026-10-04:** Candidato final con READY PASS (Architect y Coordinator CONFORMING), evidencia local Full, builds y
CI exacta; Owner Validation NOT APPLICABLE. El commit de cierre (solo documental) lleva su propio CI; merge `--no-ff`, CI posterior al
merge con cobertura, cobertura diferida del Candidato y limpieza se registran en `integration/I-63`.

**Cierre de I-61 — 2026-10-01:** Candidato final aprobado por el Owner con evidencia local Full, CI y cobertura exactas; el commit de cierre (solo documental) lleva su
propio CI; merge `--no-ff`, CI posterior al merge con cobertura y limpieza se registran en `integration/I-61`.

**Cierre de I-60 — 2026-09-30:** Candidato `ae628890` aprobado por el Owner con CI y cobertura exactos; el commit de cierre (solo documental) lleva sus propias
suites, builds y CI; merge `--no-ff`, CI posterior al merge con cobertura y limpieza se registran en `integration/I-60`.

**Cierre de I-55 — 2026-09-30:** Candidato `6dcd6595` aprobado por el Owner con CI y cobertura exactos; el commit de cierre (solo documental) lleva sus propias
suites, builds y CI; merge `--no-ff`, CI posterior al merge con cobertura y limpieza se registran en `integration/I-55`.

**Baseline Candidate de I-59 — 2026-09-24** (pendiente de evidencia propia del cierre e integracion):

- F1..F4 y READY-01..09 completos; Coordinator y Architect CONFORMING sobre el mismo Candidate;
- Core Full, UI Full, builds Debug UI/Plugin y CI exacta de push PASS;
- cobertura exacta del Candidate PASS y artifact identificado en la evidencia canonica;
- Owner Validation OV-I59-01..04 PASS en AutoCAD 2025, veredicto APPROVED y cero fallos comunicados;
- FOUNDATIONS conformada publicada por este cierre; Freeze V3 y A-1 permanecen inmutables;
- compuertas pendientes: Full/builds/CI del cierre, fetch final, merge, CI+coverage post-merge, cleanup y
  `integration/I-59`;
- recuperacion: ruta R si avanza main; si falla post-merge, no limpiar ni etiquetar y corregir desde I-59.

**Baseline Candidate de I-57 — 2026-09-21** (pendiente de Closure CI e integracion):

- `FINAL_CANDIDATE_SHA`: `419bf7d82569bc0740db3db39bf6b3ee8fd788d5`;
- T0 **71/71**, T1 **571/571**, Core Full **8236/8236**, UI Full **1581 PASS / 17 skip historicos**;
- Debug UI y Plugin PASS; CI de `push` **35528278845**, SHA exacto, **4/4 success**;
- Owner Validation real PASS en AutoCAD 2025; build exacto no suministrado; OV-FND-01..04 PASS;
- AUTH-01..13 `CONFORMING`; AUTH-15 no implementada;
- compuertas pendientes: CI propia del Closure, merge, T3, ambas coberturas, tag `integration/I-57` y cleanup;
- recuperacion: preservar cualquier `MERGE_SHA` fallido, no limpiar, corregir en I-57 y repetir una ronda completa
  si cambia producto.

**Baseline correctiva de I-56 — 2026-09-17** (integrada y cerrada; tag `integration/I-56`):

- Workflow V2 **EFFECTIVE** desde `8a021fb67c16dfccd6afc18448ea7e6a71a32364`; V1 §4.5.6 y §4.5.7
  originales **PASS**; ese SHA histórico no cambia con la corrección;
- Candidato correctivo: `06aa6f4d4f6928a606d28b416b1645580733d3bd`; Architect y Coordinator
  **CONFORMING**; CI de `push` **35276150157**, SHA exacto y 4/4 `success`;
- Core Full **7240/7240**, UI Full **1568 PASS / 17 omitidas / 1585 total**, UI Debug sin errores ni
  advertencias y Plugin Debug sin errores, solo los dos `MSB3277` conocidos;
- Owner Validation **NOT APPLICABLE**, determinado por el diff real exclusivamente documental;
- archivo canónico materializado; cierre documental correctivo: `ab3c48d45ae2f097f953674c70e14ed158699bf7`,
  separado del Candidato y sin sustituirlo;
- merge correctivo `ac64b0f5b9b71fca1aae1c075c2caf63b2993097`: CI de `main` **35280701994** y cobertura del
  Candidato **35281169385**, según el tag;
- pausa de activación **TERMINADA** el `2026-09-17T22:30:00Z`; ruleset **23505961**.

**Baseline integrada de I-53D E3 — 2026-09-13** (la vigente):

- candidato **funcional** aprobado por el Owner: `a57bd506172bc70e6f415146dae245662baabd28` —el G7 rebasado sobre la
  integración de I-54, sin commit ni rebase posterior— (CI de `push` **34800174492**, **success**, `headSha` = ese mismo
  SHA, **4/4 jobs**, con «SHA verificado» en el checkout);
- **cierre documental previo a la integración**: este commit, **docs-only** —no recompila ni revalida nada, y **no
  reemplaza** al candidato funcional—;
- **validación manual del Owner: PASS** (E3-V) sobre el DLL Debug construido exactamente desde el candidato
  (`1.0.0+a57bd506172bc70e6f415146dae245662baabd28`, SHA-256
  `703B86BE0C0459F4FFA8131297151F19A4592375676B2265274EB8F0BA5A1DA3`);
- `origin/main` avanzó **durante** la primera validación del candidato (`d280197`, BLOCKED) con la integración de I-54: el
  Coordinador ordenó rebasar antes de declararlo (E3-C.1), y desde `ba497f14581d81e83a27514852d6ec082ff57635` **no
  avanzó**: **sin rebase final**, de modo que la validación corresponde exactamente al contenido integrado; ni la evidencia
  de `d280197` ni su CI se reutilizaron;
- suites locales sobre el candidato, árbol limpio y SDK **8.0.423**, ejecutadas **después** del rebase y sobre su SHA:
  **RackCad.Tests 7240/7240** (0 omitidas; E3 no añade pruebas netas de núcleo) y **RackCad.UI.Tests 1568 correctas / 17
  omitidas / 1585 totales** (E3 añade 44 a las 1541 de la base; las mismas 17 omitidas); focales D-26 **5/5**, D-27
  **9/9**, D-28 **1/1**, D-29 **1/1**, D-30 **1/1**, D-31 **2/2**, D-32 **7/7**, D-33 **6/6**, D-34 **4/4**, D-35 **1/1**,
  D-36 **1/1**, D-37 **2/2** (e histórico de persistencia **7/7**), D-38 **4/4**, D-39 **11/11**, Fact1 **1/1**, Fact3
  **2/2**, Fact5 **3/3**, Fact7 **1/1**, G6 **61/61** y G3 **50/50**; impacto Dinámico Core **295/295** y UI **82/82**,
  `DynamicRackRebuild` Core **43/43** y UI **10/10**, `DynamicHeaderBatch` Core **61/61** y UI **19/19**, ensamblador
  **8/8**, persistencia **22/22**, BOM **26/26**, I-24 Dinámico **9/9**, Push Back Core **1967/1967** y UI **456/456**,
  I-35 **15/15**, Selectivo UI **272/272** y guardas de ventanas **71 + 4 omitidas**; Debug de UI (0 advertencias, 0
  errores) y del Plugin (0 errores, sólo los **dos** MSB3277 conocidos), reconstruidos sin incremental; los seis
  ensamblados estampados con `1.0.0+a57bd50...`, ninguno con un SHA anterior;
- invariantes **E3-INV-1..10 PASS** sobre `git diff c560678..a57bd50`: productivo solo en `RackDynamicSystemWindow.xaml(.cs)`
  y `DynamicEditorDesignAssembler.cs`; `RackFrameConfigurator*` idénticos a `main`; ensamblador sin el par ordinal; ningún
  `BuildDefault(` en la ventana; cero presets; un `MessageBox.Show` y cinco `ShowDialog` antes y después;
- **rojo demostrado** en G7 por aserción contra un andamiaje compilable sin comportamiento, en dos pasos; D-28..D-31 vistos
  fallar;
- **compuertas posteriores al merge**: el `MERGE_SHA` no existe todavía cuando se escribe esto, así que el CI del merge,
  con su artifact `rackcad-coverage-cobertura`, y la comprobación diferida de la cobertura del Candidato siguen
  **pendientes** ([WORKFLOW.md](WORKFLOW.md) §4.5 pasos 6 y 7); la rama y el worktree **no** se retiran hasta que pasen.

**Baseline integrada de I-54 — 2026-09-13** (anterior; sus compuertas posteriores al merge ya pasaron, ver §4):

- Candidato aprobado por el Owner: `02987bd18ef0904a0332556928503a9afaeddcd1` —la punta de G7-CLOSE, sin commit ni
  rebase posterior— (CI de `push` **34794374450**, **success**, `headSha` = ese mismo SHA, **4/4 jobs**);
- **cierre documental previo a la integración**: este commit, **docs-only** —no recompila ni revalida nada y **no
  reemplaza** al Candidato—;
- **validación manual del Owner en AutoCAD: PASS**, OV-01..OV-14, sobre el DLL Debug construido desde el Candidato
  (`1.0.0+02987bd18ef0904a0332556928503a9afaeddcd1`, SHA-256
  `5D289A811F4FDF699E7AF5F4931B6CF540671CFDB1684290957264FE85AA6441`);
- `origin/main` **no avanzó** desde la base `104ef3a1b1df249d6e0a56dc4ad3846912b24f12`: **sin rebase final**, de modo
  que la validación corresponde exactamente al contenido integrado;
- suites locales sobre el Candidato, con el árbol limpio y SDK **8.0.423**, ejecutadas **después** de crear su commit:
  **RackCad.Tests 7240/7240** (0 omitidas) y **RackCad.UI.Tests 1524 correctas / 17 omitidas / 1541 totales** (las
  mismas 17 omitidas de la base); Debug de UI (0 advertencias, 0 errores) y del Plugin (0 errores, sólo los **dos**
  MSB3277 conocidos), reconstruidos sin incremental; ensamblados estampados con `1.0.0+02987bd...`;
- **rojo demostrado** antes del comportamiento en G4B, G5, G6 y G7, y guardas T-GRD-01..08 en rojo con violaciones
  temporales nunca versionadas;
- **compuertas posteriores al merge**: el `MERGE_SHA` no existe todavía cuando se escribe esto, así que el CI del merge,
  con su artifact `rackcad-coverage-cobertura`, y la comprobación diferida de la cobertura del Candidato siguen
  **pendientes** ([WORKFLOW.md](WORKFLOW.md) §4.5 pasos 6 y 7); la rama y el worktree **no** se retiran hasta que pasen.

**Baseline integrada de I-53S E2 — 2026-09-13** (anterior; sus compuertas posteriores al merge ya pasaron, ver §4):

- candidato **funcional** aprobado por el Owner: `e528ef20007256f903dc87604209e8ae891698d0` —el SHA de G5, sin commit ni
  rebase posterior— (CI de `push` **34779766360**, **success**, `headSha` = ese mismo SHA, **4/4 jobs**, con «SHA
  verificado» en el checkout);
- **cierre documental previo a la integración**: este commit, **docs-only** —no recompila ni revalida nada, y **no
  reemplaza** al candidato funcional—;
- **validación manual del Owner en AutoCAD 2025: PASS** en todos los escenarios de E2-V, sobre el DLL Debug construido
  exactamente desde el candidato;
- `origin/main` **no avanzó** desde la base `1b091bedafceb67ca57054a9eb3bf5259efff774`: **sin rebase final**, de modo que
  la validación manual corresponde exactamente al contenido integrado;
- suites locales sobre el candidato, árbol limpio y SDK **8.0.423**, ejecutadas **después** de crear su commit —la
  corrida de G5 fue anterior al commit y sus ensamblados llevaban el SHA del padre, así que no cuenta para el
  Candidato—: **RackCad.Tests 6451/6451** (0 omitidas; E2 no añade pruebas de núcleo) y **RackCad.UI.Tests 1394
  correctas / 17 omitidas / 1411 totales** (E2 añade 33 a las 1378 de la base); focales S-27 **2/2**, S-28 **5/5**, S-29
  **1/1**, S-30 **5/5**, S-31 **3/3**, S-32 **5/5**, S-23 WPF **1/1**, L-7 **2/2**, I-53S **33/33**, G3 **50/50**, G4
  **52/52**, I-43 Core **242/242** y ventana **132/132**, I-50 Selectivo Core **641/641** y UI **11/11**, I-24 Selectivo
  **9/9**, I-52 C2-4 **1/1**, impacto Selectivo UI **272/272** y Selectivo Core **1078/1078**; Debug de UI (0
  advertencias, 0 errores) y del Plugin (0 errores, sólo los **dos** MSB3277 conocidos), reconstruidos sin incremental;
  todos los ensamblados estampados con `1.0.0+e528ef2...`;
- invariantes **E2-INV-1..7 PASS** sobre `git diff 6ac42ca..e528ef2`: productivo solo en `RackSelectiveWindow.xaml(.cs)`;
  pruebas solo en `RackCad.UI.Tests`; `RackFrameConfigurator*` idénticos a `main`; `ApplyCabeceraToTargets` solo en
  «Restablecer poste»; sin escritura anticipada de `PostPeraltes`; cuatro `MessageBox.Show` y cuatro `ShowDialog` antes y
  después;
- **rojo demostrado** en G5 por aserción contra un andamiaje compilable sin comportamiento, en dos pasos —sin gesto y con
  la captura de intención ya hecha—; S-23 WPF y S-31 estándar son caracterización;
- **compuertas posteriores al merge**: el `MERGE_SHA` no existe todavía cuando se escribe esto, así que el CI del merge,
  con su artifact `rackcad-coverage-cobertura`, y la comprobación diferida de la cobertura del Candidato siguen
  **pendientes** ([WORKFLOW.md](WORKFLOW.md) §4.5 pasos 6 y 7); la rama y el worktree **no** se retiran hasta que pasen.

**Baseline integrada de I-53 E1 — 2026-09-13** (anterior; sus compuertas posteriores al merge ya pasaron, ver §4):

- candidato **funcional** aprobado por el Owner: `f271fd578b3e583f1261d9f30e97d90a838bb7fe` —el SHA de G6, sin commit ni
  rebase posterior— (CI de `push` **34750678118**, **success**, `headSha` = ese mismo SHA, **4/4 jobs**, con «SHA
  verificado» en el checkout);
- **cierre documental previo a la integración**: este commit, **docs-only** —no recompila ni revalida nada, y **no
  reemplaza** al candidato funcional—;
- **validación manual del Owner en AutoCAD 2025: PASS** —smoke de E1: Selectivo, Dinámico, Actualizar/Insertar vista y
  `RACKBOMTOTAL`—, sobre el DLL Debug construido exactamente desde el candidato;
- `origin/main` **no avanzó** desde la base `f8deb675c6d1ef0e64693b157d69c4cc170d7b24`: **sin rebase final**, de modo que
  la validación manual corresponde exactamente al contenido integrado;
- suites locales sobre el candidato, árbol limpio y SDK **8.0.423**: **RackCad.Tests 6451/6451** (0 omitidas; E1 añade
  163 —G3 50, G4 52 y G6 61— a las 6288 de la base) y **RackCad.UI.Tests 1361 correctas / 17 omitidas / 1378 totales**
  (sin pruebas de UI nuevas); focales G3 **50/50**, G4 **52/52**, G6 **61/61**, I-43 **242/242**, I-35 Fact1..Fact7
  **15/15**, I-35/I-40 compartido **160/160**, Push Back **1967/1967** y firmas de dibujo I-24 **18/18**; Debug de UI
  (0 advertencias, 0 errores) y del Plugin (0 errores, sólo los **dos** MSB3277 conocidos); todos los ensamblados
  estampados con `1.0.0+f271fd5...`;
- invariantes **E1-INV-1..5 PASS** sobre `git diff 5efaf7e..f271fd5`: sin UI, Plugin, `assets`, `deploy`, `eng`,
  `.github` ni docs; sin llamadores de producción; ninguna prueba existente modificada; cambios solo aditivos; Push Back
  sin diff;
- **rojo demostrado** en cada gate por aserción contra un andamiaje compilable sin comportamiento —G3, G4 y G6—, más
  mutaciones temporales, revertidas, sobre las guardas de G6;
- **compuertas posteriores al merge**: el `MERGE_SHA` no existe todavía cuando se escribe esto, así que el CI del merge,
  con su artifact `rackcad-coverage-cobertura`, y la comprobación diferida de la cobertura del Candidato siguen
  **pendientes** ([WORKFLOW.md](WORKFLOW.md) §4.5 pasos 6 y 7); la rama y el worktree **no** se retiran hasta que pasen.

**Baseline integrada de I-50 — 2026-09-12** (anterior):

- Candidate **funcional** aprobado por el Owner: `6cd2970c36a906cb9e784797008bed5e8111e433` (CI de `push`
  **34732123814**, **success**, `headSha` = ese mismo SHA, **4/4 jobs**; cobertura del Candidate por dispatch
  **34733326111**, **4/4**: objetivo y checkout verificado = ese mismo SHA, artifact `rackcad-coverage-cobertura`
  presente);
- **cierre documental previo a la integración**: este commit, **docs-only** —no recompila ni revalida nada, y
  **no reemplaza** al Candidate—;
- **validación manual del Owner en AutoCAD 2025: PASS** —OV-1..OV-10—, sobre el DLL Debug construido exactamente
  desde el Candidate;
- suites locales sobre el Candidate: **RackCad.Tests 6249/6249** (0 omitidas; la base traía 5476) y
  **RackCad.UI.Tests 1361 correctas / 17 omitidas / 1378 totales** (la base: 1324 / 17 / 1341); focal de I-50
  **Core 773/773** y **UI 72/72**; T-03, T-04 y T-05 **19/19** con sus **148** pines intactos desde `974c709`;
  Debug de UI (0 advertencias, 0 errores) y del Plugin (0 errores, sólo los **dos** MSB3277 conocidos); CE-01
  vacío;
- **rojo demostrado** antes de cada cambio de producto —sobre superficie inerte o sobre producción sin el sitio de
  copia en G4 y G5, T-08 sobre producción intacta antes de `C-15` en G6 y, en G3, sobre la superficie inerte de
  cada ventana más una prueba de sensibilidad de la supresión de carga—; la caracterización T-03..T-05 y la guarda
  de invariancia T-16 pasan por diseño;
- `origin/main` **avanzó** desde la base `a4d88f18a1f42263d366c44dc05dd18a6786f152` —nueve commits de I-51, sin
  archivos productivos comunes—: por orden del Coordinador **no hay rebase final**, y el merge `--no-ff` se valida
  en local sobre el árbol combinado antes del push de `main`;
- **compuertas posteriores al merge**: el `MERGE_SHA` no existe todavía cuando se escribe esto, así que el CI del
  merge, con su artifact `rackcad-coverage-cobertura`, y la comprobación diferida de la cobertura del Candidate
  siguen **pendientes** ([WORKFLOW.md](WORKFLOW.md) §4.5 pasos 6 y 7); la rama y el worktree **no** se retiran
  hasta que pasen.

**Baseline integrada de I-51 — 2026-09-12** (anterior):

- candidato **funcional** aprobado por el Owner: `cd96c1b86cdcb3ed02fc1fa4ecd73c3b00d4a29e`
  (CI de `push` **34721967891**, **success**, `headSha` = ese mismo SHA, **4/4 jobs**; cobertura del Candidato
  por dispatch **34723143392**: `candidate_sha`, checkout medido y `measured-sha.txt` = ese mismo SHA, artifact
  `rackcad-coverage-cobertura` presente, líneas **89.49 %** y ramas **75.56 %**);
- **cierre documental previo a la integración**: este commit, **docs-only** —no recompila ni revalida nada, y
  **no reemplaza** al candidato funcional—;
- **validación manual del Owner en AutoCAD 2025: PASS TOTAL** —M1..M9 y guardar/reabrir—, sobre el DLL Debug
  construido exactamente desde el candidato;
- `origin/main` **no avanzó** desde la base `a4d88f18a1f42263d366c44dc05dd18a6786f152`: **sin rebase final**, de
  modo que la validación manual corresponde exactamente al contenido integrado;
- suites locales sobre el candidato: **RackCad.Tests 5515/5515** (0 omitidas; `main` traía 5476) y
  **RackCad.UI.Tests 1324 correctas / 17 omitidas / 1341 totales** (las mismas 17 omitidas que `main`); Debug de UI
  (0 advertencias, 0 errores) y del Plugin (0 errores, sólo los **dos** MSB3277 conocidos);
- **rojo demostrado** en cada gate de producto: T1–T13 contra un andamiaje sin comportamiento en G3, y `G-R1`..`G-R6`
  más la guarda de cableado mediante violaciones temporales **que compilan**, restauradas byte a byte y nunca
  commiteadas, en G4 y G5;
- **compuertas posteriores al merge**: el `MERGE_SHA` no existe todavía cuando se escribe esto, así que el CI del
  merge, con su artifact `rackcad-coverage-cobertura`, sigue **pendiente** ([WORKFLOW.md](WORKFLOW.md) §4.5 paso
  6). La comprobación de cobertura del Candidato (paso 7) ya está cubierta por el dispatch **34723143392**. La
  rama y el worktree **no** se retiran hasta que pase el paso 6.

**Baseline integrada de I-48 — 2026-09-12** (anterior):

- candidato **funcional** aprobado por el Owner: `b0547990f9ffcbd015feed9a9efa95c9ff3b24b5`
  (CI de `push` **34657252232**, **success**, `headSha` = ese mismo SHA, **4/4 jobs**);
- **cierre documental previo a la integración**: este commit, **docs-only** —no recompila ni revalida
  nada, y **no reemplaza** al candidato funcional—;
- **validación manual del Owner en AutoCAD 2025: PASS**, sobre el DLL Debug construido exactamente desde
  el candidato, incluido el cambio deliberado de que el campo gobernado ya no es de sólo lectura;
- `origin/main` **no avanzó** desde la base `e8ed2bcc3ad32b9418be3e98d26f3fcbfeee5918`: **sin rebase
  final**, de modo que la validación manual corresponde exactamente al contenido integrado;
- suites locales sobre el candidato: **RackCad.Tests 5476/5476** (0 omitidas) y **RackCad.UI.Tests
  1324 correctas / 17 omitidas / 1341 totales**; Debug de UI (0 advertencias, 0 errores) y del Plugin
  (0 errores, sólo los **dos** MSB3277 conocidos);
- **el cuelgue de `UI Tests` que rechazó los candidatos de G4E y G4F quedó cerrado por causa probada**,
  no por reintento: la pila del minidump lo situó en un `MessageBox` de producción alcanzado desde
  «Actualizar», y el correctivo `G4G.3` es **sólo de pruebas**. Las dos hipótesis anteriores
  —inferidas, no medidas— quedaron **refutadas** y sus parches **no** se integraron;
- **compuertas posteriores al merge**: el `MERGE_SHA` no existe todavía cuando se escribe esto, así que
  el CI del merge y la comprobación diferida de la cobertura del Candidato siguen **pendientes**
  ([WORKFLOW.md](WORKFLOW.md) §4.5 pasos 6 y 7); la rama y el worktree **no** se retiran hasta que pasen.

**Baseline integrada de I-47 — 2026-09-09** (anterior):

- candidato **funcional** aprobado por el Owner: `af572393dab5c755a8f272c746bdce20848b7dd0`
  (CI de `push` **34427341491**, **success**, `headSha` = ese mismo SHA, **4/4 jobs**; y cobertura del
  Candidato por `workflow_dispatch` **34427649290**, 4/4, con su artifact `rackcad-coverage-cobertura`);
- **cierre documental previo a la integración**: `31d7f3b44d503f32c1b40c809532d5e7193e8a75`, **docs-only**
  —no recompila ni revalida nada, y **no reemplaza** al candidato funcional—;
- **validación manual del Owner en AutoCAD 2025: PASS** — `PV-1..PV-5`, `PV-17.1..PV-17.8` y `OV-1..OV-9`,
  sobre el DLL Debug construido exactamente desde el candidato;
- `origin/main` **no avanzó** desde la base `306e18ed4676e5e96b54d59402c9a230efb137d3`: **sin rebase
  final**, de modo que la validación manual corresponde exactamente al contenido integrado;
- **merge `--no-ff`**: `MERGE_SHA` = `507921f4839f59219928a42beb146d285225579c`, con dos padres; el **CI
  posterior al merge** —corrida **34430762596**— quedó **4/4 `success`** y produjo el artifact
  `rackcad-coverage-cobertura` por ser trunk, con lo que **ambas compuertas** de
  [WORKFLOW.md](WORKFLOW.md) §4.5 (pasos 6 y 7) están **pasadas**;
- suites locales sobre el merge: **RackCad.Tests 5253/5253** (0 omitidas) y **RackCad.UI.Tests
  1284 correctas / 17 omitidas / 1301 totales**; Debug de UI (0 advertencias, 0 errores) y del Plugin
  (0 errores, sólo los **dos** MSB3277 conocidos);
- rama y worktree de la iniciativa **retirados** tras pasar las dos compuertas.

**Baseline integrada de I-46 — 2026-09-08** (anterior):

- candidato **funcional** aprobado por el Owner: `259aa2e08a1a08c2451cb873c3f634d0fde9b2e6`
  (CI de `push` **34274626718**, **success**, `headSha` = ese mismo SHA, **4/4 jobs**);
- **validación manual del Owner en AutoCAD 2025: PASS TOTAL — 7/7**, **sin rondas rechazadas**, sobre el
  DLL Debug construido exactamente desde ese candidato;
- `origin/main` **no avanzó** desde la base `e85c588757433592ba05d1533049fe0431dcb808`: **sin rebase
  final**, de modo que la validación manual corresponde exactamente al contenido integrado;
- **merge `--no-ff`**: su `MERGE_SHA` **todavía no existe** y por eso no se anota; el CI posterior al merge
  y la comprobación diferida de la cobertura del Candidato siguen **pendientes** ([WORKFLOW.md](WORKFLOW.md)
  §4.5 pasos 6 y 7);
- suites locales sobre el candidato: **RackCad.Tests 4763/4763** (0 omitidas) y **RackCad.UI.Tests
  1256 correctas / 17 omitidas / 1273 totales**; Debug de UI (0 advertencias, 0 errores) y del Plugin
  (0 errores, sólo los **dos** MSB3277 conocidos);
- **26 pruebas de contrato verificadas en ROJO antes del arreglo** y verdes después sin modificarlas
  —10 de `SelectiveTopeSideTests` y 16 de `SelectiveTopeSideMultiFondoContractTests`—; la
  caracterización multi-fondo quedó **46/46**, con **12 filas movidas declaradas una a una** y su valor
  previo anotado, y las **10 del centinela del compartido con hueco real intactas**;
- **producción: cuatro archivos**, +81 / −18 líneas; **cero** en Domain, Persistence, Push Back,
  Dinámico, catálogos, build o workflows;
- **sin ADR nuevo**: I-46 no toma ninguna decisión de arquitectura; el contrato de lados lo fijó el dueño
  y vive en el contrato de la iniciativa, §15.1.

**Baseline integrada de I-44 — 2026-09-03** (previa):

- candidato **funcional** aprobado por el Owner: `4947a1b5e43a291b01e8e43b5a8ff36d74c99186`
  (CI run `33797723636`, **success**). El SHA final de rama difiere del aprobado **sólo en documentación
  de cierre**: el binario funcional es idéntico;
- **merge `--no-ff`**: `1165240ad780f32851ebccf18c7da89525d32167`, padres `085ca2f` y `0e13410`,
  con CI verde post-merge sobre el merge ya en `main`;
- `origin/main` **no avanzó** desde la base `085ca2f5b33541cfb93c8cdec8cbc8f0368c899f`: **sin rebase
  final**, de modo que la validación manual corresponde exactamente al contenido integrado;
- **validación manual del Owner en AutoCAD 2025: APROBADA** sobre el **DWG real que presentaba el
  defecto**: el BOM volvió a coincidir, con `ProfileId`, `Length`, `Peralte` y `Quantity` correctos por
  cama. **Sin rondas rechazadas**;
- suites locales sobre el HEAD de rama: **RackCad.Tests 4425/4425** y **RackCad.UI.Tests 1070 correctas /
  17 omitidas / 1087 totales**; Debug de UI (0 advertencias, 0 errores) y del Plugin (0 errores, sólo los
  MSB3277 conocidos);
- filtros dirigidos, todos con descubrimiento no vacío: I-44 **22/22**, I-41 fondo y tarima por celda
  **86/86**, compuesto I-42 **304/304**, corrida · runs · solo-A · solo-B · ambos sentidos **234/234**;
- **6 reproducciones** verificadas en rojo antes del fix y verdes después, sin modificarlas; de las **4**
  pruebas nuevas de contrato, **3** verificadas en rojo sin el fix (la cuarta es la guarda de preservación
  de `Build`, verde a ambos lados por diseño);
- **sin ADR nuevo**: I-44 aplica el contrato ya enunciado en ADR-0031 §8-bis.

**Baseline integrada de I-42 — 2026-09-02** (previa):

- candidato **funcional** aprobado por el Owner: `077d35ad418615bed4c1d8375ea9cfc0de9fca24`
  (CI run `33578565581`, **success** en los cuatro jobs). El SHA final de rama es `9ea11d6` y difiere del
  aprobado **sólo en documentación de cierre** (CI run `33648079222`, **success** en los cuatro jobs);
- **merge `--no-ff`**: `e6bb6d7ce9790e1e9c495cb30e580a9304bccd44`, padres `088c7b9` y `9ea11d6`, con CI
  run `33650124713` **success** en los cuatro jobs sobre el merge ya en `main`;
- `origin/main` **no avanzó** desde la base `088c7b9abac4bb024369238cac6abce8c871b104`: **sin rebase
  final**, de modo que la validación manual corresponde exactamente al contenido integrado;
- **validación manual del Owner en AutoCAD 2025: APROBADA — 8/8 escenarios** (retícula compartida;
  corrida y hueco; restauración con B dormido; despertar fallido; edición confirmada sin recalcular;
  `RACKEDITAR`; restauración, rangos no anidados y seguridad de los dos pasillos; bloqueo de salidas),
  con el escenario 2 **APROBADO CON OBSERVACIÓN** no bloqueante (**CORRIDA GAP STORAGE**, registrada y
  **no** implementada por decisión del dueño);
- **ocho rondas rechazadas** antes de la aprobación (`6c9f778`, `e90442a`, `3b55ca7`, `36fe5d3`,
  `67a24d0`, `d6e6372`, `5a73b92`, `82e918b`), todas corregidas en la misma rama;
- suites locales sobre el HEAD de rama: **RackCad.Tests 4403/4403** y **RackCad.UI.Tests 1070 correctas /
  17 omitidas / 1087 totales**; Debug de UI y del Plugin con **0 errores** (sólo los MSB3277 conocidos);
- **[ADR-0031](adr/0031-push-back-compuesto-estructura-unica-y-configuracion-por-lado.md) `aceptado`**
  por el dueño.

**Baseline integrada de I-41 — 2026-08-23** (previa):

- candidato **funcional** aprobado por el Owner: `c41aee1b8bcbfc0d6fed7a38b8c4767538648cd2`
  (CI run `32627802845`, **success**). El SHA final de rama difiere del aprobado **solo en documentación
  de cierre**;
- **merge `--no-ff`**: `a28c9b73965f528ffbf3c2cd893e52da36995063`, padres `43181a3` y `638c009`;
- `origin/main` **no avanzó** desde la base `43181a33c391eb56c81dcf10b755a603743dc276`: **sin rebase
  final**, de modo que la validación manual corresponde exactamente al contenido integrado;
- **validación manual del Owner en AutoCAD 2025: APROBADA**, sobre fondos distintos por celda,
  restauración al fondo del frente, los cinco alcances de fondo y de tarima, tarimas por celda en el
  lateral seccionado y en los dos cortes frontales, su ausencia del BOM, la regresión de I-40 con
  cabeceras personalizadas por línea y el caso legacy;
- **una ronda de representación rechazada** antes de la aprobación: las tarimas se veían escalonadas en
  el lateral —dibujadas horizontales sobre la línea del ORIGEN del riel en vez de tangentes a los
  rodillos— y desalineadas respecto de su calle en frontal y posterior. Corregido en `c41aee1`;
- suites locales sobre el HEAD de rama: **RackCad.Tests 3133/3133** y **RackCad.UI.Tests 834 correctas /
  17 omitidas / 851 totales**; Debug de UI (0 advertencias, 0 errores) y del Plugin (0 errores, solo los
  MSB3277 conocidos);
- **22 filtros dirigidos** auditados sin que ninguno descubra cero pruebas;
- **[ADR-0030](adr/0030-fondo-por-celda-push-back-y-envolvente-derivada.md) `aceptado`** por el dueño.

**Baseline integrada de I-40 — 2026-08-23** (previa):

- candidato **funcional** aprobado por el Owner: `b43fcb433eb717ad5484b67f400fb5b77bc03826`
  (CI run `32621965348`, **success** en los cuatro jobs: Tests, Build UI, UI Tests y Build Plugin). El
  SHA final de rama, `2673aab`, difiere del aprobado **solo en documentación de cierre**, y su propio CI
  (run `32622721354`) también quedó **success** en los cuatro jobs;
- **merge `--no-ff`**: `bf327b353fc181d3ca5192641c54b9abf96ea39d`, padres `8a54a4d` y `2673aab`;
- `origin/main` **no avanzó** desde la base `8a54a4d`: **sin rebase final**, de modo que la validación
  manual corresponde exactamente al contenido integrado;
- **validación manual del Owner en AutoCAD 2025: APROBADA**, sobre personalización de cabeceras,
  persistencia tras Actualizar, reapertura con RACKEDITAR, copia de configuraciones, selección
  cartesiana en sus cinco combinaciones (una×una, una×todas, varias×varias, todas×una, todas×todas),
  poste derivado por línea, frontal y posterior sincronizados con los cortes físicos y **no**
  envolventes, líneas intermedias independientes, protector lateral del último corte, Cancelar y
  geometría general;
- suites locales sobre el HEAD de rama: **RackCad.Tests 3037/3037** y **RackCad.UI.Tests 818 correctas /
  17 omitidas / 835 totales**; Debug de UI (0 advertencias, 0 errores) y del Plugin (0 errores, solo los
  MSB3277 conocidos);
- **cinco rondas rechazadas** antes de la aprobación (`e31902b`, `3669adc`, `b515dc5`, `73325cf`,
  `04f76cf`). Cada una dejó su causa raíz escrita en
  [`initiatives/I-40-cabeceras-push-back.md`](initiatives/I-40-cabeceras-push-back.md): la frontera del
  configurador que devolvía una instancia obsoleta, la regeneración desde plantilla del modo rápido,
  dibujar sin confirmar la sesión, la sesión que sobrevivía a cargar otro rack, el alcance acoplado al
  configurador y la envolvente de altura en las dos vistas.

**Baseline integrada de I-37C — 2026-07-29** (histórica):

- candidato de **código** aprobado por el Owner y por CI:
  `e1c3cab24d16ea0a6565fc43a81dcc0f2e31c694` (CI run `30510202275`, **success** en los cuatro jobs). El SHA
  final de rama difiere del aprobado **solo en documentación de cierre**. `origin/main` **no avanzó** desde
  la base `0610adb`: **sin rebase final**;
- **validación en AutoCAD: NO APLICA.** `requires_autocad: false`, `requires_owner_validation: false` —
  I-37C todavía no dibuja. Es la tercera y última de la línea cuyo gate se resuelve **sobre el código**:
  I-37D sí exigirá `NETLOAD` y el veredicto manual del Owner;
- **ADR-0026 ACEPTADO**, veredicto `OWNER_APPROVED_ADR_0026`, con sus **veintidós** puntos enumerados:
  estación sencilla o doble, una columna compartida en doble, una o dos bases, niveles compartidos, templates
  sin autoridades duplicadas, default más overrides de celda con comparación **estructural**, claro cuerpo a
  cuerpo, ajuste obligatorio hacia arriba a troqueles, retícula regular única con **acumulación preservada**
  y **dominio numérico derivado**, métricas de conexión compartidas con I-37B, pase final completo, altura
  automática o manual con `TopClearFactor >= 1/3`, estación inmutable, BOM derivado de la geometría resuelta,
  columna–base y brazo como componentes, piezas planas identificadas por receta, placas medidas en su plano y
  lado excluido de la identidad de un brazo. **No se reabren en I-37D**;
- suites **2565** + **544**, cero fallos, cero omitidas (base 2355 + **210** nuevas: 81 de estación, 78 de la
  ronda de corrección, 16 y 9 de las dos caracterizaciones, y el archivo de guardas de 63 a **89**); builds
  Debug de Domain, Application y UI con **0 errores y 0 advertencias**, y Plugin con 0 errores y las 2
  `MSB3277` conocidas;
- **dos caracterizaciones previas**, escritas ANTES de cada extracción: la de la retícula regular atrapó una
  desviación numérica real —con pitch no diádico, `27.599999999999998` acumulado contra `27.6` multiplicado—,
  y la de las métricas de conexión demostró que la autoridad compartida no movió nada de I-37B;
- **veintitrés regresiones verificadas en rojo** y revertidas: catorce en la primera ronda —entre ellas la
  doble como dos subensambles, la columna duplicada, el claro redondeado, el ajuste hacia abajo, los troqueles
  compartidos, la placa ignorada, `TopClearFactor` ignorado, la altura manual normalizada, dos componentes
  columna–base y el BOM desde el diseño— y **nueve** en la de corrección: el tope de 250, la fórmula de
  `BodyTopZ` del prelayout, el `DeepCopy` incondicional, la comparación por referencia, el `ProfileId`
  genérico, los spans mundiales, la firma sin brazos, los ternarios de enum y `Math.Max(2, count)`;
- **bundle no ejecutado y no exigible**: el diff no toca `assets/`, catálogos, `deploy/` ni `.github/`;
- **sin default aprobado**, y por tanto entradas obligatorias que el resolver rechaza si faltan: los dos
  offsets de troquel de I-37A y el margen vertical de la placa de conexión del brazo de I-37B. **I-37C no
  añadió ninguno.**

**Baseline anterior — I-37B, 2026-07-29:**

- candidato de **código** aprobado por el Owner y por CI:
  `00d8126eb687a46bafc156480ea6f080f295a771` (CI run `30499888210`, **success**). El SHA final de rama
  difiere del aprobado **solo en documentación de cierre**, así que el árbol técnico aprobado y el integrado
  son el mismo. `origin/main` **no avanzó** desde la base `e0f319f`: **sin rebase final**;
- **validación en AutoCAD: NO APLICA.** `requires_autocad: false`, `requires_owner_validation: false` —
  I-37B no cambia dibujo ni interfaz, igual que I-37A;
- **ADR-0025 ACEPTADO**, veredicto `OWNER_APPROVED_ADR_0025_WITH_CURRENT_DATUM`: cuerpo como colección de
  miembros, los tres arreglos, canales dobles en contacto sin campo de separación, colocación derivada de
  `Bounds`, longitud capturada como corte del perfil con
  `NominalCutLength == GeometricLength == Body.CutLength`, `SlopeRisePer12` como única autoridad, extremo
  libre ascendiendo en ambos lados, selección contigua de troqueles existentes, pitch observado de la
  columna, placa creciendo hacia arriba, bloqueo cuando el cuerpo no cabe, tapa y tope como modos de una
  misma placa, placa final perpendicular al eje inclinado, elegibilidad por
  `StructuralSectionId + Arrangement`, validación exhaustiva de modos y enums, rango de índices sin
  overflow, rechazo diagnóstico de la pendiente que colapsa el marco, **datum actual** del plano de corte
  sobre la cara exterior de la placa, **intrusión y holgura** como aproximación visual declarada con
  magnitudes independientes, coincidencia por `CantileverPunchDatum`, y el **PTR no tratado como alias de
  HSS**. **No** autoriza estación, niveles, doble cara, separadores, arriostres, línea, BOM, peso,
  persistencia, `RackSystemKind`, registros, editor, preview, vistas, AutoCAD, bloques, preparación de
  extremos, fabricación, cálculo resistente ni cambios funcionales en I-36 o I-37A;
- suites **2355** + **544**, cero fallos, cero omitidas (base 2224 + **131** nuevas: 117 de invariantes del
  brazo y el archivo de guardas de fuente de 49 a **63**); builds Debug de Domain, Application y UI con
  **0 errores y 0 advertencias**, y Plugin con 0 errores y las 2 `MSB3277` conocidas;
- **regresiones verificadas en rojo** y revertidas: las ocho de la primera pasada —doble canal reducido a un
  miembro, separación distinta de cero, pendiente invertida en el lado negativo, el brazo recalculando el
  pitch, filas creciendo hacia abajo, placa aceptando un cuerpo más alto, tapa modificando el corte y un
  campo de separación— más las **cuatro** de la ronda de corrección: la suma vulnerable del índice, el gate
  de pendiente desactivado, el `default` retirado de la validación de modo, e intrusión y holgura
  colapsadas en un solo número;
- **bundle no ejecutado y no exigible**: el diff no toca `assets/`, catálogos, `deploy/` ni `.github/`;
- **sin default aprobado**, y por tanto entradas obligatorias que el resolver rechaza si faltan: el margen
  vertical de la placa de conexión del brazo (`MountingPlateVerticalEndOffset`), más los dos offsets de
  troquel que I-37A dejó sin default.

**Baseline anterior — I-37A, 2026-07-29:**

- candidato de **código** aprobado por el Owner y por CI:
  `15523679e655364c146917ece338c7cecbe24023` (CI run `30488839172`, **success**). El SHA final de rama
  difiere del aprobado **solo en documentación de cierre**, así que el árbol técnico aprobado y el
  integrado son el mismo;
- **validación en AutoCAD: NO APLICA.** `requires_autocad: false`, `requires_owner_validation: false` —
  I-37A no cambia dibujo ni interfaz. Es la primera iniciativa de la Fase 6 cuyo gate se resolvió **sobre
  el código** y no sobre el dibujo;
- **ADR-0024 ACEPTADO**, veredicto `OWNER_APPROVED_ADR_0024`: diseño en Domain con ids textuales, frontera
  única de resolución, modelo híbrido por naturaleza física, `PrismaticSectionInstance` como autoridad de
  colocación, patrón compartido base–columna, igualdad exacta del datum con comparación geométrica
  separada, autoridad única de marcos, longitud nominal no liberada para fabricación, geometría exterior
  derivada de I-36, elegibilidad por combinaciones exactas, datum declarado y validaciones de ajuste de
  troqueles. **No** autoriza vistas, UI, AutoCAD, persistencia, brazos, estaciones, separadores,
  arriostres, BOM, peso, cálculo, fabricación ni cambios a I-36;
- suites **2224** + **544**, cero fallos, cero omitidas (base 2094 + **130** nuevas: 81 de invariantes y 49
  de guardas de fuente); builds Debug de Domain, Application y UI con **0 errores y 0 advertencias**, y
  Plugin con 0 errores y las 2 `MSB3277` conocidas;
- **once regresiones verificadas en rojo** y revertidas, entre ellas los tres troqueles sobre la base, la
  transición de 2 in a 4 in, la autoridad compartida, el patrón simétrico de la placa inferior, la igualdad
  del datum, el marco cableado fuera de su autoridad, y una validación de offset y una de pitch;
- **bundle no ejecutado y no exigible**: el diff no toca `assets/`, catálogos, `deploy/` ni `.github/`, que
  es lo que el bundle inventariaría;
- **sin default aprobado**, y por tanto entradas obligatorias que el resolver rechaza si faltan: el offset
  desde los extremos de la placa inferior de la columna a sus troqueles, y el offset superior de la columna
  al último troquel regular.

**Baseline anterior, de I-36D — 2026-07-28**:

- candidato de **código** aprobado por el Owner y por CI:
  `3ffe4dff3ac623dcb53fc715ebc5b81ed6bcde68` (CI run `30410876362`, **success** 4/4). El SHA final de
  rama difiere del validado **solo en documentación**, así que el árbol técnico validado y el integrado
  son el mismo;
- **validación en AutoCAD APROBADA**, **sin observaciones**, veredicto `OWNER_APPROVED_ADR_0023`, sobre
  el DLL Debug `6A88D9FE…` (121 856 bytes);
- **ADR-0023 ACEPTADO**: separación de autoridades, pendiente `1:6` como convención declarada de
  RackCad, radio visual deducido, punta aguda, autoridad ortogonal a la fidelidad, residuo de área
  diagnóstico, advertencia obligatoria, y W/HSS/C/L sin cambios;
- catálogo neutral: **1 011** secciones, `S` = **28**, cuatro CSV previos **byte-idénticos**,
  `secciones.csv` intacto, `mapperVersion` `I-36D.1`;
- suites **2094** + **544**, cero fallos, cero omitidas; builds Debug de Application, UI y Plugin sin
  errores propios; bundle **153** comprobaciones y harness **10/10**.

**Baseline anterior, de I-36C — 2026-07-28**:

- candidato de **código** aprobado por el Owner y por CI:
  `86867e62bba9c52bd0855719b1f51ba99c3edcaa` (CI run `30386035953`, **success** 4/4). El SHA final de
  rama difiere del validado **solo en documentación**, así que el árbol técnico validado y el integrado
  son el mismo;
- **validación en AutoCAD APROBADA**, siete puntos, **sin observaciones**: botón visible, posición y
  estilo, cancelación del inspector, cancelación del punto, inserción de `W12X26`, **equivalencia con
  `RACKSECCION`** y sistemas existentes sin regresiones;
- suites **2071** + **534**, cero fallos, cero omitidas; builds Debug de Application, UI y Plugin sin
  errores propios; bundle **147 comprobaciones**;
- **cero duplicación del generador**: cada pieza del caso de uso la menciona exactamente un archivo del
  Plugin; **cero cambios geométricos**; **cero cambios en catálogos**; **cero cambios en sistemas**;
- **sin rebase**: `origin/main` no avanzó desde la base `14317a5`; rebase final **no-op**.

Anterior: **baseline integrada de I-36B — 2026-07-28**:

- candidato de **código** aprobado por el Owner y por CI:
  `30ef95c56c9ce6d3120e13c29f971c40dd65fbec` (CI run `30378134540`, **success** 4/4). El SHA final de
  rama difiere del aprobado **solo en documentación** —cero archivos de `src`, `tests`, `tools`,
  `assets`, `deploy` o `.github`—, así que el árbol técnico validado y el integrado son el mismo;
- **validación en AutoCAD APROBADA**: smoke focalizado de cinco puntos **y** checklist completo de doce,
  sobre el DLL Debug del worktree de la rama, sin bloqueos;
- suites **2043** + **523**, cero fallos, cero omitidas; builds Debug de Application, UI y Plugin sin
  errores propios; bundle **147 comprobaciones**;
- **983 secciones** generan geometría en los **dos** niveles de detalle sin una sola excepción: **289**
  `TabulatedComplete`, **694** `TabulatedDerived`, **cero** degradadas. Ningún diagnóstico silencioso;
- el error de área por familia está **medido y documentado**, no ajustado: el del HSS es una diferencia
  de **definición** —AISC calcula `A` con `tdes` y la geometría dibuja `tnom`, y una prueba lo acredita
  reconstruyendo el mismo contorno con `tdes`—, y el de C es la conicidad y el radio de punta que la
  fuente no publica, **aceptado por decisión del Owner**;
- **ADR-0022 aceptado**; el requisito futuro de **IPS/S y geometría visual mejorada** queda registrado en
  cinco documentos y **sin rama abierta**;
- **sin rebase**: `origin/main` no avanzó desde la base `eafb785`; rebase final **no-op**.

Anterior: **baseline integrada de I-36A — 2026-07-28**:

- candidato de **código** aprobado por el Owner y por CI:
  `5cd526cca252ffcd30dc0e598c8e3049632ea4ec` (CI run `30354958938`, **success** 4/4). El SHA final de
  rama, `c899a367fa76cd16218f364d438bc3491908cd2e` (CI `30363426285`, 4/4), difiere del aprobado
  **solo en documentación** —cero archivos de `src`, `tests`, `tools`, `assets`, `deploy` o `.github`—,
  así que el árbol técnico validado y el integrado son el mismo;
- **sin validación en AutoCAD**, por decisión expresa del Owner: I-36A no cambia dibujo, bloques,
  comandos ni el comportamiento visible de ningún sistema;
- suites **1851** + **494**, cero fallos, cero omitidas; builds Debug de UI y Plugin sin errores propios;
  bundle **147 comprobaciones** con los siete archivos nuevos dentro;
- **983 secciones** importadas —289 / 525 / 32 / 137— con **cero** filas seleccionadas rechazadas, y los
  cuatro CSV de familia **byte-idénticos** entre reimportaciones; `--check` contra el libro oficial da OK
  tanto en los datos reproducibles como en el overlay local;
- que la CI sea verde **en Linux** importa aquí de forma específica: el job de pruebas corre en ubuntu
  sobre un checkout limpio y recalcula el SHA-256 de cada CSV distribuido contra el manifiesto, lo que
  demuestra que la regla `-text` de `.gitattributes` hace su trabajo con `core.autocrlf=true`;
- **sin rebase**: `origin/main` no avanzó desde la base `a35374f`.

Anterior: **baseline integrada de I-23 — 2026-07-27**:

- candidato de **código** aprobado por el Owner en AutoCAD 2025 y por CI:
  `5d49a6cc990c5fc72e321aea37dd5bc2d3d4a128` (CI run `30304742946`, **success** 4/4), 11 ahead / 0 behind
  sobre la base. La punta de la rama antes del cierre documental fue 12 ahead; su delta contra el candidato
  es **solo** documentación (0 archivos de `src`, `tests`, `assets`, `deploy` o `.github`), así que el
  binario validado y el integrado son el mismo árbol de código;
- **DLL Debug** validado por el Owner:
  `AssemblyInformationalVersion = 1.0.0+5d49a6cc990c5fc72e321aea37dd5bc2d3d4a128`, SHA-256
  `D2944E25C20098CD57AA15DA143EB2C7412710ED61A78BE548B8CD87146D43EE`, en
  `…-refactor-namespaces-sistemas/src/RackCad.Plugin/bin/Debug/net8.0-windows/RackCad.Plugin.dll`;
- suites **1619** + **494**, cero fallos, cero omitidas; builds Debug de UI y Plugin sin errores propios;
- **7 goldens byte-idénticos** y **superficie de API idéntica** a la base tras normalizar namespace y el
  único renombre autorizado; bundle 105 comprobaciones + harness 10/10;
- **sin rebase**: `origin/main` no avanzó desde la base `b43b5d1`.

Anterior: **baseline integrada de I-35 — 2026-07-27**:

- candidato de **código** aprobado por el Owner en AutoCAD 2025 y por CI:
  `f2be30c20a7ff8958a24ddf078a5310dab5dbfe0` (CI run `30293536290`, **success** 4/4). La punta de la rama
  antes del cierre documental fue `ec52b678e7058f556e49b46cab4b0f38967e50d4` (CI run `30293863850`,
  **success** 4/4); su delta contra el candidato es **solo** `docs/automation/state/I-35.yml`, así que el
  binario validado y el integrado son el mismo árbol de código;
- **DLL Debug** validado por el Owner:
  `AssemblyInformationalVersion = 1.0.0+f2be30c20a7ff8958a24ddf078a5310dab5dbfe0`, SHA-256
  `4FE530EFA0FFAEF005B20253A1C0F68BF99D321A82766D4FF559A3367E99C101`, ruta
  `…-feature-editor-avanzado-push-back\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`;
- suites **1612** + **491**, cero fallos, cero omitidas; builds Debug de UI y Plugin sin errores propios;
- **sin rebase**: `origin/main` no avanzó desde la base `52ce27f`.

Anterior: **baseline integrada de I-34 — 2026-07-27**:

- candidato de **código** aprobado por el Owner en AutoCAD y por CI:
  `dbdda74860052c481998da8b63383cf68ec499cc` (CI run `30283957763`, **success** 4/4). Es también la punta
  de la rama **antes del commit documental de cierre**, así que el binario validado y el árbol de código
  integrado son el mismo. `origin/main` **no avanzó** desde la base `7e48b5c…`, de modo que **no hubo
  rebase** y la validación del Owner vale sobre el árbol integrado (WORKFLOW §6). Este documento **no
  inventa** el SHA del merge: vive en `git log --first-parent main`;
- **DLL Debug** verificado en el cierre:
  `AssemblyInformationalVersion = 1.0.0+dbdda74860052c481998da8b63383cf68ec499cc` (el sufijo `+<sha>`
  **coincide con el SHA exacto de la rama**), SHA-256
  `5353C298B5B099BA9DEDAA42C2252DD6891952C7FE83EFD4C0261E4B82796E39`, ruta
  `…-feature-edicion-masiva-seguridad\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`.
  Recompilado en la sesión de cierre y **bit a bit idéntico** al que el Owner aprobó;
- suites completas **verdes**: **1522** `RackCad.Tests` + **469** `RackCad.UI.Tests`, cero fallos y cero
  omitidas. Las nuevas de I-34 son, todas en UI: `SelectionMatrixBulkEditTests` (13),
  `SelectionMatrixBulkEditorStaTests` (12), `SelectionMatrixScopeGuardTests` (11),
  `SafetyGridBulkAdoptionTests` (22) y `SafetyParrillaBulkAdoptionTests` (13). El core **no cambia**:
  la iniciativa vive entera en `RackCad.UI`;
- **filtros dirigidos**, todos con conteo no cero: UI `SelectionMatrix` 63, `SelectionMatrixBulkEdit` 25,
  `SelectionMatrixScopeGuard` 11, `SafetyGridBulkAdoption` 22, `SafetyParrillaBulkAdoption` 13,
  `SafetyGrid` 38, `Parrilla` 14, `Desviador` 28, `Tope` 35, `BlankFront` 36, `Selective` 32,
  `PushBack` 132; core `Parrilla` 28, `Safety` 129, `Selective` 324, `Persistence` 119, `Bom` 106,
  `Frontal` 75, `Lateral` 161, `Equivalence` 11, `Catalog` 118;
- **builds Debug**: UI 0 errores / 0 advertencias; Plugin 0 errores con los 2 `MSB3277` conocidos;
- **intactos respecto de `origin/main`**: `assets/` (catálogos), bloques DWG, `deploy/`, `.github/`
  (workflows de CI) y los tres proyectos `RackCad.Domain`, `RackCad.Application` y `RackCad.Plugin`.

**Baseline anterior — I-33, 2026-07-27:**

- candidato de **código** aprobado por el Owner en AutoCAD y por CI:
  `b840cfe24578bc9faa3b13dad8b11d90d47aad84` (CI run `30240730244`, **success** 4/4). La punta de la rama
  antes del commit documental fue `caaad8851780fb0ff33fc3de1fe5866850db4515` (CI run `30240912689`,
  **success** 4/4); su delta contra el candidato es **solo** `docs/automation/state/I-33.yml`, así que el
  binario validado y el integrado son el mismo árbol de código. Este documento **no inventa** el SHA del
  merge: vive en `git log --first-parent main`;
- **DLL Debug** verificado en el cierre:
  `AssemblyInformationalVersion = 1.0.0+caaad8851780fb0ff33fc3de1fe5866850db4515` (el sufijo `+<sha>`
  **coincide con el SHA exacto de la rama**), SHA-256
  `51F3FA7F6A9957EFF70689C782790A2C22644F882334FF7092569D73C21A7509`, ruta
  `…-feature-frente-en-blanco\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`;
- suites completas **verdes**: **1522** `RackCad.Tests` + **398** `RackCad.UI.Tests`, cero fallos y cero
  omitidas. Las nuevas de I-33 son `BlankFrontTests` (28), `BlankFrontSafetyTests` (9) y
  `BlankFrontBoundaryTests` (15) en el core, más `BlankFrontEditorTests` (8), `BlankFrontSafetyGridTests`
  (11) y `BlankFrontDesviadorHandoffTests` (14) en UI;
- **filtros dirigidos**, todos con conteo no cero: core `BlankFront` 52, `BlankFrontBoundaryTests` 15,
  validador de catálogos 25, `PushBack` 444, `Dynamic` 197, `Selective` 324, `Persistence` 119; UI
  `BlankFront` 33, `Safety` 46, `Dynamic` 38, `PushBack` 129, `Selective` 32;
- **builds Debug**: UI 0 errores / 0 advertencias; Plugin 0 errores con los 2 `MSB3277` conocidos, con
  AutoCAD cerrado;
- **catálogos intactos**: `git diff origin/main..HEAD -- assets/` vacío y el validador conserva su baseline
  aprobado.

**Baseline anterior de I-31 — 2026-07-24:**

- candidato de **código** validado por el Owner en AutoCAD y por CI:
  `b638653b10bdba5cd5c1d9f814f196c177f18c3e` (CI run `30108459424`, **success**); el commit documental
  de **registro de aprobación** recibe su propio CI verde (`dc9b974`, run `30110856533`) y el **merge de
  `main`** su CI verde (run `30111201050`); este documento **no inventa** el SHA del merge (vive en
  `git log --first-parent main`: merge **`ad0ea1f`**);
- **DLL Debug validado**: `AssemblyInformationalVersion = 1.0.0+b638653b10bdba5cd5c1d9f814f196c177f18c3e`
  (el sufijo `+<sha>` **termina en el SHA completo**), ruta
  `…-refactor-selective-visual-shell\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; el
  Owner **aprobó los 12 puntos** funcionales y visuales del Selectivo migrado (§2);
- suite completa **verde**: **1016** `RackCad.Tests` + **237** `RackCad.UI.Tests` (218 de la baseline de
  I-30 + **19** `SelectiveShellMigrationTests`: raíz = shell, 45 `x:Name` en slot, acciones por
  categoría con motivos, selección/alcance, matrices jagged, selector de fondo, previews frontal/lateral,
  insertar frontal/lateral/planta y actualizar por handlers reales, mínimo mostrado sin recorte);
  **ningún filtro devuelve cero pruebas**; builds Debug de UI, Plugin y solución con **0 errores** (los
  `MSB3277` de las referencias de AutoCAD no cuentan);
- `origin/main` **no avanzó** desde `40a2c8e` durante todo el ciclo de I-31 (merge-base = `origin/main`;
  I-31 **6 commits delante, 0 detrás** antes del merge): **sin rebase final**, la validación en AutoCAD
  vale sobre el árbol integrado (WORKFLOW §6);
- el diff final se limita a `src/RackCad.UI/RackSelectiveWindow.xaml` (su `.cs` **no** cambia),
  `tests/RackCad.UI.Tests/` (`SelectiveShellMigrationTests.cs` + `EditorWindowTestSupport.cs`) y
  documentación de I-31; **no** toca `Shell/`, `Themes/`, Plugin, Application, Domain, persistencia,
  catálogos ni `feature/push-back` (`b2d9e9d`, intacta);
- **ADR-0019** ya aceptado cubre la migración; **handoff obligatorio**: **reanudación de I-18** (rebasar
  `feature/push-back` sobre el nuevo `origin/main`).

**Baseline integrada de I-30 — 2026-07-24:**

- candidato de **código** validado por el Owner en AutoCAD y por CI:
  `d443ee226651c7a80840c8a97e0383163c48d60c` (CI run `30099517253`, **cuatro jobs verdes** —Tests
  (Domain+Application), Build UI, UI Tests (WPF, net8.0-windows) y Build Plugin without AutoCAD); el commit
  documental de cierre recibe su propio CI verde antes del merge; este documento **no inventa** el SHA del
  merge de `main` (vive en `git log --first-parent main`);
- **DLL Debug validado**: `AssemblyInformationalVersion = 1.0.0+d443ee226651c7a80840c8a97e0383163c48d60c`
  (reconstruido con `--no-incremental` desde ese HEAD; el sufijo `+<sha>` **termina en el SHA completo**),
  ruta `…-architecture-editor-visual-shell\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`;
  el Owner **aprobó los 12 puntos** funcionales y visuales (§2);
- suite completa **verde**: **1016** `RackCad.Tests` + **218** `RackCad.UI.Tests` (204 fundación + 8
  migración + 6 de tamaño/estado: contrato de tamaño, mínimo mostrado, holgura, paleta por tokens y `Require`
  ruidoso); **ningún filtro devuelve cero pruebas**; builds Debug de UI, Plugin y solución con **0 errores**
  (los `MSB3277` de las referencias de AutoCAD no cuentan);
- `origin/main` **no avanzó** desde `8a1bce5` durante todo el ciclo de I-30 (merge-base = `origin/main`;
  I-30 **19 commits delante, 0 detrás**): **sin rebase final**, la validación en AutoCAD vale sobre el árbol
  integrado (WORKFLOW §6);
- el diff final **no** toca `RackSelectiveWindow` (I-31) ni `feature/push-back` (`b2d9e9d`, intacta): la
  producción se limita a `src/RackCad.UI/Shell/`, `src/RackCad.UI/Themes/`, la composición de
  `RackDynamicSystemWindow.xaml` (su `.cs` no cambia) y `tests/RackCad.UI.Tests/`;
- **ADR-0019** (shell por composición y slots) **aceptado por el Owner**; **handoff obligatorio**:
  **I-31 → reanudación de I-18**.

**Baseline integrada de I-07 — 2026-07-22 (solo documentación):**

- iniciativa **solo documental**: **no cambia código, pruebas ni build**; el baseline de pruebas se
  mantiene en el de I-03 (**1004** `RackCad.Tests` + **184** `RackCad.UI.Tests`), sin cambio; diff **vacío**
  bajo `src/`, `assets/` y `deploy/` (solo `docs/adr/`, `docs/initiatives/` y `docs/automation/`);
- `origin/main` **no avanzó** desde `6d080eb` durante el ciclo de I-07: **sin rebase** (merge-base =
  `origin/main`; I-07 **6 commits delante, 0 detrás**); el candidato aprobado por el dueño es `600b22e`;
- el dueño **aceptó** los **ADR-0006 a 0018** el 2026-07-22 («Sí, apruebo»; registro en
  `docs/automation/decisions/I-07.md`): estados `propuesto` → `aceptado`, secciones normativas inmutables
  con nota posterior; la aceptación **conserva** las limitaciones sobre fecha, decisores y evidencia
  originales y **no** amplía I-07 ni absorbe I-18/I-23/I-25;
- cierre documental: se retiran las **trece decisiones** de HANDOFF §7 con su aviso temporal (cubiertas por
  los ADRs; §7 queda como puntero a `docs/adr/`) y se marca I-07 `integrada (2026-07-22)` en ROADMAP;
- CI de rama **verde** sobre el candidato `600b22e` (run `29965115445`, **cuatro jobs verdes** —Tests
  (Domain+Application), Build UI, UI Tests (WPF controls, net8.0-windows) y Build Plugin without AutoCAD—) y
  re-verde sobre el **commit documental final** antes del merge; este documento **no inventa** el SHA del
  merge de `main` (vive en `git log --first-parent main`).

**Baseline integrada de I-17 — 2026-07-22:**

- candidato de **código** validado por CI: `28e5cfeeccfbfe60ab844f1555d3580405ebfbb8` (CI run `29952433309`,
  **cuatro jobs verdes** —Tests (Domain+Application), Build UI, UI Tests (WPF controls, net8.0-windows) y Build
  Plugin without AutoCAD); el commit documental de cierre recibe su propio CI verde antes del merge; este documento
  **no inventa** el SHA del merge de `main` (vive en `git log --first-parent main`);
- `origin/main` **no avanzó** desde la base `f674bd4` durante el ciclo de I-17: **sin rebase** (merge-base =
  `origin/main`, 0 commits detrás); I-03 (`refactor/fallos-silenciosos`) e I-07 (`docs/adr-retroactivos`) siguen
  activas en remoto pero **no** integradas, así que no hubo conflicto con `RackFrameProjectStore.cs` (el cambio de
  I-17 es aditivo); la rama se integra por `git merge --no-ff`;
- suite `RackCad.Tests`: **993/993 verdes** (981 base + **12** de I-17: 11 en `RackFrameConfigurationDeepCopyTests`
  —modelo persistido por forma de alambre, **excepciones sin compartir referencias**, **modelo derivado
  miembro-a-miembro** superiores y por panel, independencia, idempotencia, `null`, equivalencia con las dos rutas
  previas y la **guarda por reflexión** de clasificación de propiedades— + **1** regresión de **I-11** en
  `PersistenceReopenPreservationTests`); suite `RackCad.UI.Tests`: **184/184 verdes** (183 base + 1 de restore del
  configurador); filtro persistencia/I-11/DeepCopy **143/143**; la prueba de excepciones se verificó **fallando**
  con el reanexado desactivado (1 fallo/11 ok) y se restauró el fix;
- build UI Debug: **0 errores y 0 advertencias propias**; build solución completa Debug (Plugin incl., AutoCAD
  cerrado): **0 errores**, únicamente las dos familias `MSB3277` conocidas del Plugin;
- diff vs `origin/main`: **10 archivos** (`RackFrameProjectStore.cs` **aditivo**: `DeepCopy` + `CloneException`,
  sin tocar `Serialize`/`Deserialize`/`Save`/`Load`; 3 `.cs` de UI —dinámico/selectivo/configurador: comentarios +
  delegación + reasignación—; 2 archivos de prueba nuevos/modificados con la regresión I-11; 3 docs), **sin** tocar
  XAML, DTO (`RackFrameProjectDocument`), formato físico, catálogos, geometría, BOM, GUID ni los stores de **I-03**;
- objetivo entregado (hallazgo **U4**): **un solo** deep-clone de `RackFrameConfiguration` vía el store de
  serialización, con preservación **completa** del estado (persistido + derivado + excepciones runtime).

**Baseline integrada de I-03 — 2026-07-22:**

- punta de **código** de la rama: `ff6f460` (últimos cambios de código de la revisión de defectos 1-4:
  producción `52da117` + tests `ff6f460`); el commit de estado `c3a9c47` (candidato revisado) y este cierre
  documental **no cambian código**; el commit documental final recibe su propio CI verde antes del merge; este
  documento **no inventa** el SHA del merge de `main` (vive en `git log --first-parent main`);
- `origin/main` **avanzó** de `f674bd4` a `b60f142` (Merge I-17) durante la integración: la rama se **rebasó** sobre
  `b60f142` reconciliando **sólo** documentación compartida (HANDOFF/ROADMAP/README/`ideas-futuras`) y **preservando
  el contenido integrado de I-17**; el código de I-03 e I-17 es disjunto salvo `RackFrameProjectStore.cs` (aditivo
  por ambos lados: I-17 añade `DeepCopy`, I-03 cambia `Save`, auto-fusionado); `ff6f460` es la punta de código y
  `c3a9c47` la previa al commit documental (ambos anteriores al rebase); la rama se integra por `git merge --no-ff`;
- suite `RackCad.Tests`: **1004/1004 verdes** (981 baseline + **19** iniciales de I-03 —`RackLogFormatter`,
  `RackDiagnosticsLog`, `AtomicFile`, distinción de carga en settings/templates— + **4** de la revisión —fachada
  redirigida y **3 negativos deterministas**—; **rojo→verde** demostrado en los 2 negativos de lógica: un error de
  lectura ≠ ausente no se registraba bajo la guarda `File.Exists`, y el fallo de cuarentena era silencioso, ambos
  verdes tras los fixes); suite `RackCad.UI.Tests`: **183/183 verdes** (sin cambio; I-03 no toca UI);
- build UI Debug y solución completa Debug: **0 errores**, únicamente las dos familias `MSB3277` conocidas del
  Plugin; el build del Plugin se ejecutó con **AutoCAD 2025 cerrado** (DLL no bloqueado);
- CI de rama verde sobre `c3a9c47` (run `29952811337`, **cuatro jobs verdes** —Tests (Domain+Application), Build UI,
  UI Tests (WPF controls, net8.0-windows) y Build Plugin without AutoCAD—) y re-verde sobre el **commit documental
  final** antes del merge;
- objetivo entregado (P1/D2): logger mínimo best-effort a `%AppData%\RackCad\logs`
  (`RackLog`/`RackDiagnosticsLog`/`RackLogFormatter`, nunca lanza, thread-safe); `Report()` **con stack**
  conservando su mensaje; los **14 `catch`** antes silenciosos del Plugin y `RackCatalogLoader` (fallo de carga +
  aviso de catálogo vacío) registran; **escritura atómica** (`AtomicFile`, temp + `File.Replace`/`Move`, sin crear
  el directorio destino) en los 4 stores; carga que **distingue por excepción** archivo ausente de ilegible
  (`.bad` + log) en `UserSettingsStore`/`UserTemplateStore`, con `CorruptFile` registrando el fallo secundario de
  cuarentena; seam de prueba mínimo `RackLog.RedirectForTests` (**ninguna prueba escribe en el `%AppData%` real**);
- validación manual: **no requerida** (`requires_autocad: false`, `requires_owner_validation: false`; ROADMAP no la
  marca con ✋); **sin validaciones pendientes**;
- invariantes preservados (**compatibilidad I-11**): **sin** cambios de versiones, metadata, geometría, BOM, GUID,
  formatos/DTO persistidos, fallback legacy ni la clave del Xrecord; comandos, alias y mensajes de línea de comandos
  **idénticos**; catálogos, `deploy/`, workflows, `.csproj` del Plugin, `.sln` y DWG **intactos**; **sin**
  dependencias NuGet nuevas (solo `InternalsVisibleTo(RackCad.Tests)` en el `.csproj` de Application); dirección de
  dependencias intacta;
- alcance: `src/RackCad.Application/Diagnostics/{RackLog,RackDiagnosticsLog,RackLogFormatter,CorruptFile}.cs`,
  `Persistence/AtomicFile.cs` + los `Save` de `{RackProjectStore,RackFrameProjectStore}.cs`,
  `RackFrames/UserTemplateStore.cs`, `Settings/UserSettings.cs` y el `.csproj` de Application;
  `src/RackCad.Plugin/{RackCommandSupport,RackCatalogLoader,RackEnvelopeRestamp,RackInventarioCommands.BomTotal,
  RackLayoutCommands,RackLayoutCommands.Fill}.cs` + `Headers/{BlockLibraryImporter,BlockPlacement,
  LateralHeaderDrawer,LateralHeaderDrawService,RackBlockRenamer}.cs`; pruebas (`RackLogTests`, `RackLogTestSupport`,
  `AtomicFileTests`, `UserSettingsStoreTests`, `UserTemplateStoreTests`, `DiagnosticsNegativeTests`); y
  contrato/estado/índice/`ideas-futuras` de I-03.

**Baseline integrada de I-22 — 2026-07-22:**

- punta de **código** validada por CI y por el dueño (AutoCAD): `3ce71394f8858cf600b1e28d042ecebc5ba6a7c2`
  (ancestro de la punta publicada `1e78b2c`; CI run `29944500977` sobre `1e78b2c`, **cuatro jobs verdes**); los
  commits posteriores a `3ce7139` son **solo documentales** (registro de la validación + este cierre de
  integración) y **no cambian código**; el commit documental final recibe su propio CI verde antes del merge; este
  documento **no inventa** el SHA del merge de `main` (vive en `git log --first-parent main`);
- `origin/main` **avanzó dos veces** durante el ciclo de I-22 (`9a895e4` Merge I-20 → **`a50c4ec`** Merge I-05 →
  **`27ffdf3`** Merge I-24): la rama quedó **rebasada** sobre la punta vigente `27ffdf3` (merge-base = `origin/main`,
  **0 commits detrás**); la reconciliación fue **exclusivamente documental** (índice de iniciativas;
  `ideas-futuras` auto-fusionado); I-05 (guardia de unidades en el Plugin) e I-24 (pruebas de UI + seam dinámico)
  tocan código **disjunto** de I-22, **cero solapamiento**, por lo que la validación en AutoCAD **se conserva**
  (WORKFLOW §6); la rama se integra por `git merge --no-ff`;
- suite `RackCad.Tests`: **981/981 verdes** (incluye la caracterización **golden** de 7 baselines —multiset
  frontal/lateral/planta + BOM, con medio frente y cuádruple profundidad—, los planes/DTO por familia, el
  round-trip por subtipo y **5 nuevas** de `SelectiveTopePlan.BuildFrontal`; sin regresión); suite
  `RackCad.UI.Tests`: **183/183 verdes** (154 de I-22 —adopción de rejillas + celdas ausentes— coexistiendo con las
  **29** de I-24 tras el rebase; sin regresión);
- build UI Debug: **0 errores y 0 advertencias propias**; builds Plugin y solución completa Debug: **0 errores**,
  únicamente las dos familias `MSB3277` conocidas del Plugin;
- CI de rama verde sobre `1e78b2c` (run `29944500977`) y re-verde sobre el **commit documental final** antes del
  merge (los **cuatro** jobs —Tests (Domain+Application), Build UI, UI Tests (WPF controls, net8.0-windows) y Build
  Plugin without AutoCAD— en `success`);
- objetivo entregado (E6/E7 de la seguridad del selectivo): **planes/servicios puros de colocación por familia**
  parametrizados por vista (`SelectiveTopePlan` con su resultado **frontal** propio `BuildFrontal`,
  `SelectiveTarimaPlacement`, `SelectiveSeparadorPlan`, unificación de `SelectiveParrillaPlan` `Cells`/`DeckCells`)
  con los builders y el BOM como orquestadores (mueren `TallyByTramo`/`ParrillaExistsAt` y las fórmulas copiadas de
  subida-y-snap); **configuraciones por subtipo** (`SelectiveSafetyConfig`) con `DeepCopy` propio y **DTO reales por
  familia** (`SafetySelectionDocuments.cs`) que aplanan/desaplanan contra el `SafetySelectionDocument` **plano**
  (wire format byte-idéntico, fallback legacy, round-trip por subtipo); **paso de troquel único**
  (`SelectiveRackDefaults.TroquelPaso` en los 5 sitios); y **adopción de `SelectionMatrix`** con **celda ausente**
  (`CellCount`/`Toggle`) por las rejillas tope/desviador/guía;
- validación manual: AutoCAD **requerido** (`requires_autocad: true`) y **aprobado** por el dueño sin observaciones
  («Listo, probé todo, parece estar correcto»): topes/parrillas/tarimas/separadores y elementos relacionados; BOM;
  frontal/lateral/planta; medio frente y múltiples fondos; actualización y vistas ligadas con el **mismo GUID**;
  persistencia/biblioteca/round-trip; y **apariencia e interacción** de las rejillas `SelectionMatrix`;
  **owner-validation aprobada**; DLL Debug del worktree I-22 (código `3ce7139`, **SHA-256**
  `969580AE67EAC69C8018304F3A9DD963C7DDD77307D5A26E913C32CC1A31038C`); evidencia en
  [`automation/evidence/I-22-autocad-validation.md`](automation/evidence/I-22-autocad-validation.md);
- invariantes preservados: **sin** cambios de geometría, coordenadas, planes, BOM, GUID, identidad, inserción/
  actualización, persistencia ni metadatos **I-11**, catálogos, nombres de bloque, mensajes, selección, defaults,
  interacción visible ni comportamiento multivista (fijado por los **7 golden idénticos**); el **formato serializado**
  permanece byte-idéntico; catálogos, `deploy/`, workflows, `.csproj`, `.sln` y DWG **intactos**; **sin** dependencias
  NuGet nuevas; dirección de dependencias intacta (Application no referencia UI/AutoCAD);
- alcance: `src/RackCad.Application/Systems/Selective{TopePlan,TarimaPlacement,SeparadorPlan,SeparadorPlacement,
  ParrillaPlan,ParrillaPlacement,FrontalBuilder,LateralBuilder,PlantaBuilder,BomBuilder,GeometryResolver,TopePlacement}.cs`,
  `src/RackCad.Application/Persistence/{SafetySelectionDocuments,SelectivePalletDesignDocument}.cs`,
  `src/RackCad.Domain/Systems/{SelectivePalletDesign,SelectiveSafetyConfig}.cs`,
  `src/RackCad.UI/Controls/SelectionMatrix{,Model}.cs` + `Safety{Tope,Desviador,GuiaEntrada}GridWindow.cs`, más las
  pruebas (`SelectiveSafetyEquivalenceTests` +2 golden, `SafetySelectionDocumentsTests`, `SelectiveSafetyConfigTests`,
  `Selective{Tope,Tarima,Separador,Parrilla}PlacementTests`, `SelectiveTopePlanFrontalTests`,
  `SelectionMatrixAbsentCellTests`, `SafetyGridAdoptionTests`) y contrato/estado/evidencia/índice de I-22.

**Baseline integrada de I-05 — 2026-07-22:**

- punta de **código** validada por CI y por el dueño (AutoCAD): `f78baaf209c118d168c68620e236341996f9d93e`
  (run `29932135203`, **cuatro jobs verdes**); los commits posteriores de la rama son **solo documentales**
  (registro de aprobaciones + este cierre de integración) y **no cambian código**; el commit documental final
  recibe su propio CI verde antes del merge; este documento **no inventa** el SHA del merge de `main` (vive en
  `git log --first-parent main`);
- `origin/main` **no avanzó** desde `9a895e4` (Merge I-20) durante esta integración: **sin rebase**; `f78baaf`
  (implementación validada) es **ancestro** de la punta final de la rama; la rama se integra por
  `git merge --no-ff`;
- suite `RackCad.Tests`: **936/936 verdes** (base 913 de I-20 + **23 nuevas**: `DrawingUnitsAdvisoryTests` (6,
  decisión pura) y `RackUnitsGuardSourceTests` (17, source-guards del cableado, con demostración **rojo→verde**
  contra la baseline sin cablear); sin regresión); suite `RackCad.UI.Tests`: **139/139 verdes** (sin cambio;
  I-05 no toca UI);
- build UI Debug: **0 errores y 0 advertencias propias**; builds Plugin y solución completa Debug: **0 errores**,
  únicamente las dos familias `MSB3277` conocidas del Plugin;
- CI de rama verde sobre `f78baaf` (run `29932135203`) y re-verde sobre el commit documental de cierre antes del
  merge (los **cuatro** jobs —Tests (Domain+Application), Build UI, UI Tests (WPF controls, net8.0-windows) y
  Build Plugin without AutoCAD— en `success`);
- objetivo entregado: `RackUnitsGuard` en `RackCad.Plugin` (**único lector de `INSUNITS`**, mapeo
  `UnitsValue`→`DrawingUnits`, **una** advertencia no bloqueante antes de la primera modificación) + política
  **pura** `DrawingUnitsAdvisory` en `RackCad.Application.Drawing` (sin AutoCAD); cableada una vez por operación
  en las rutas de inserción (menú, `RACKSELECTIVO`/`RACKSISTEMADINAMICO`/`QUICKCAMA`/`RACKCABECERA`/
  `QUICKCABECERA`), en `RACKEDITAR` solo al insertar vista nueva (`!UpdateOnly`, antes del primer
  `RedrawInPlace`) y en `RACKLAYOUT`/`RACKRELLENAR` antes de sus prompts; `RACKDUPLICAR` fuera por diseño;
  **ADR-0005 aceptado** (`docs/adr/0005-estrategia-de-unidades.md`);
- validación manual: AutoCAD **requerido** (`requires_autocad: true`) y **aprobado** por el dueño sin
  observaciones (pulgadas sin aviso; no-pulgadas y unitless con una advertencia; aviso no bloqueante y sin
  conversión; `RACKEDITAR` actualiza vs inserta; layout/relleno/alias correctos; «Ok, todo funciona»);
  **owner-validation aprobada**; **owner-decision** (ADR-0005) **aprobada**;
- invariantes preservados: **sin** cambios de geometría, coordenadas, BOM, GUID, capas, persistencia/DTO,
  payload/Xrecord, comandos, alias ni mensajes ajenos; catálogos, `deploy/`, workflows, `.csproj` y `.sln`
  **intactos**; **sin** dependencias NuGet nuevas; dirección de dependencias intacta (Application no referencia
  AutoCAD); diff exclusivamente **aditivo**;
- alcance: `src/RackCad.Application/Drawing/DrawingUnitsAdvisory.cs` (nuevo),
  `src/RackCad.Plugin/RackUnitsGuard.cs` (nuevo) + 7 comandos del Plugin (cableado),
  `tests/RackCad.Tests/DrawingUnitsAdvisoryTests.cs` (+6) y `RackUnitsGuardSourceTests.cs` (+17), más ADR-0005,
  contrato/estado/decisión/evidencia e índices de I-05.

**Baseline integrada de I-24 — 2026-07-22:**

- punta de **código** validada por CI: `59dbf0bf5844aa5c228ac3de2d3e16fdcb95763f` (run `29941597964`, **cuatro
  jobs verdes**) antes del rebase final; tras rebasar sobre `origin/main` (`a50c4ec`) el código es **idéntico**
  (el rebase sólo reconcilió el índice de iniciativas), y tanto el **SHA rebasado** como el **commit documental
  de cierre** reciben su propio CI verde antes del merge; este documento **no inventa** el SHA del merge de `main`
  (vive en `git log --first-parent main`);
- `origin/main` **avanzó** de `9a895e4` (Merge I-20) a **`a50c4ec`** (Merge I-05) durante la sesión de I-24: la
  rama se **rebasó** sobre esa punta; la reconciliación fue **exclusivamente documental** (`docs/initiatives/README.md`,
  conservando **íntegras** las entradas de I-05 e I-24); I-05 e I-24 tocan código **disjunto** (I-05 = guardia de
  unidades en el Plugin; I-24 = pruebas de UI + un seam en la ventana dinámica), **cero solapamiento** de código;
- suite `RackCad.Tests`: **936/936 verdes** (sin regresión: I-24 no toca esa suite; las 936 vienen de la base
  rebasada con I-05); suite `RackCad.UI.Tests`: **168/168 verdes** (139 de la base + **29 nuevas**: 13 del
  `RackFrameConfiguratorViewModel`, 8 del dinámico, 4 del selectivo, 4 de la cama);
- build UI Debug: **0 errores y 0 advertencias propias**; builds Plugin y solución completa Debug: **0 errores**,
  únicamente las dos familias `MSB3277` conocidas del Plugin;
- CI de rama verde sobre `59dbf0b` (run `29941597964`, pre-rebase) y re-verde sobre el **SHA rebasado** y el
  **commit documental final** antes del merge (los **cuatro** jobs —Tests (Domain+Application), Build UI, UI Tests
  (WPF controls, net8.0-windows) y Build Plugin without AutoCAD— en `success`);
- objetivo entregado: **29 pruebas** en `tests/RackCad.UI.Tests` que cubren el cableado WPF inalcanzable por la
  suite pura: el `RackFrameConfiguratorViewModel` (antes sin pruebas), la adopción del estado dinámico por su
  ventana caracterizada por **firma COMPLETA del dibujo** (cortes laterales + frontal salida/entrada + planta, por
  instancia, **incluidas anotaciones y cotas**, con el `Name` normalizado antes de comparar) por **punto fijo del
  doble build**, y la identidad/inserción/actualización round-trip de las ventanas selectiva y de cama; las pruebas
  de inserción/actualización recorren los **handlers WPF reales** (`RaiseEvent(ButtonBase.ClickEvent)`) verificando
  identidad/nombre/vista/sección/`UpdateOnly`, el tipo concreto de `InsertionRequest`, la **correspondencia estricta**
  del payload (`request.Design` resuelto == `request.System`) y la metadata de origen **I-11**;
- validación manual: AutoCAD **no ejecutado ni requerido** (`requires_autocad: false`) y **owner-validation no
  requerida** (`requires_owner_validation: false`): el único cambio de producción es un **seam interno sin
  comportamiento** (`RackDynamicSystemWindow.BuildDesignForTest`, reenvía a `Recompose`, +10 líneas, no usado en
  producción); la cobertura se sostiene con las suites automatizadas y el CI verde de la rama;
- invariantes preservados: **sin** cambios de XAML, geometría, BOM, GUID, inserción/actualización, persistencia,
  handlers, Draw Services, catálogos, bloques ni reglas de producto; el diff de producción vs `a50c4ec` es
  **exclusivamente** el seam de 10 líneas en `src/RackCad.UI/RackDynamicSystemWindow.xaml.cs`; **sin** dependencias
  NuGet nuevas; dirección de dependencias intacta (las pruebas de UI no referencian AutoCAD);
- alcance: `src/RackCad.UI/RackDynamicSystemWindow.xaml.cs` (seam +10), `tests/RackCad.UI.Tests/` (5 archivos:
  `EditorWindowTestSupport`, `RackFrameConfiguratorViewModelTests`, `DynamicEditorWindowTests`,
  `SelectiveEditorWindowTests`, `FlowBedEditorWindowTests`), más contrato/estado/índice de I-24 y un hallazgo en
  `docs/ideas-futuras.md` (laguna de cobertura pura `ApplyScope` Level/Front en `DynamicFrontMatrixTests`).

**Baseline integrada de I-20 — 2026-07-21:**

- punta de **código** validada por CI y por el dueño (AutoCAD): `0f430879cdc8f2a369406836db9d8661b8103e3b`
  (run `29888005513`, **cuatro jobs verdes**); tras la aprobación se añadieron una **corrección de comentario
  obsoleto** (doc-comment **sin cambio de comportamiento**) y el **cierre documental**, y la rama se
  **rebasó sobre `main` con I-21** (siguiente viñeta); el **SHA final rebasado** recibe su propio CI verde antes
  del merge; como el comportamiento del selectivo no cambia, la validación en AutoCAD y la owner-validation **se
  conservan** (WORKFLOW §6); este documento **no inventa** el SHA del merge de `main` (vive en
  `git log --first-parent main`);
- `origin/main` **avanzó** de `bfda406` (Merge I-15) a **`2a30fef`** (Merge I-21) durante esta tanda de
  integración serializada: I-20 quedó **rebasada** sobre esa punta (merge-base = `origin/main`); la
  reconciliación fue **sólo de documentación compartida** (HANDOFF, ROADMAP e índice de iniciativas), pues I-21
  sólo toca el editor **dinámico** y su código es **disjunto** del selectivo (cero solapamiento de archivos de
  código/pruebas); la rama se integra por `git merge --no-ff`;
- suite `RackCad.Tests`: **913/913 verdes** (base con I-21 = 889; + **24 nuevas** de `SelectiveEditorStateTests`;
  sin regresión); suite `RackCad.UI.Tests`: **139/139 verdes** (135 de la base + **4** de
  `SelectiveEditorStateAdoptionTests`, caracterización **STA** que fija el dibujo resuelto `load→build`);
- build UI Debug: **0 errores y 0 advertencias propias**; builds Plugin y solución completa Debug: **0 errores**,
  únicamente las dos familias `MSB3277` conocidas del Plugin;
- CI de rama verde sobre la punta pre-rebase `0f43087` (run `29888005513`, cuatro jobs) y re-verde sobre el
  **SHA final rebasado** antes del merge (los **cuatro** jobs —Tests (Domain+Application), Build UI, UI Tests
  (WPF controls, net8.0-windows) y Build Plugin without AutoCAD— en `success`);
- objetivo entregado: `SelectiveEditorState` + `SelectiveEditorCell`/`SelectiveEditorFondoMatrix`/
  `SelectiveApplyScope`/`SelectiveDesignInputs` en `RackCad.Application.Systems` (estado + operaciones puras del
  editor selectivo, hallazgos U1/U3); `RackSelectiveWindow` **observa** ese estado (propiedades de acceso) y
  **delega** las operaciones, conservando el pintado, el editor de celda, los eventos, la recomputación
  coalescida (shell I-15) y el resolve/preview ligado al catálogo; la **superficie pública que consume el
  Plugin no cambia**;
- validación manual: AutoCAD **requerido** (`requires_autocad: true`) y **aprobado** por el dueño sin
  observaciones (matriz, «Aplicar a:» por alcance, cambios de fondo doble/triple, previews frontal/lateral,
  «Insertar frontal», `RACKEDITAR` «Actualizar»/«Insertar lateral-planta» con **mismo GUID**, geometría/BOM sin
  diferencias, **I-11 preservado**, round-trip y reapertura desde biblioteca); **owner-validation aprobada**;
- invariantes preservados: **sin** cambios de geometría, BOM, GUID, inserción/actualización, persistencia
  (Xrecord/**I-11** intactos), catálogos, formatos ni **XAML visible** (`RackSelectiveWindow.xaml` **byte-idéntico**
  a `main`); el diff de I-20 **no toca** el editor **dinámico** (I-21), I-22, DrawServices, DTO/persistencia ni
  generados; **sin** dependencias NuGet nuevas; equivalencia `load→build` fijada por la caracterización STA
  (antes y después del refactor); asimetría de estilos de cota **no** tocada (fuera de alcance);
- alcance: `src/RackCad.Application/Systems/` (5 archivos nuevos: `SelectiveEditorState`, `SelectiveEditorCell`,
  `SelectiveEditorFondoMatrix`, `SelectiveApplyScope`, `SelectiveDesignInputs`),
  `src/RackCad.UI/RackSelectiveWindow.xaml.cs` (observa/delega; −256 líneas netas),
  `tests/RackCad.Tests/SelectiveEditorStateTests.cs` (+24) y
  `tests/RackCad.UI.Tests/SelectiveEditorStateAdoptionTests.cs` (+4 STA), más contrato/estado/índice de I-20.

**Baseline integrada de I-21 — 2026-07-21:**

- punta de **código** validada por CI y por el dueño: `779ee0c4ea06f2a84bc2c5738979449ed25c269f` (run
  `29887985687`, **cuatro jobs verdes** sobre la punta publicada `2470de2`); los commits posteriores de la
  rama son **solo documentales** (registro de validación + este cierre) y **no cambian código**; este
  documento **no inventa** el SHA del merge de `main` (vive en `git log --first-parent main`);
- `origin/main` **no avanzó** desde la base de I-21 (`bfda406`, Merge I-15): **sin rebase**; la rama se integra
  por `git merge --no-ff` en esta sesión;
- suite `RackCad.Tests`: **889/889 verdes** (842 de la base + **47 nuevos** de caracterización/equivalencia:
  `DynamicEditorCell`, `DynamicEditorSafety`, `DynamicFrontMatrix`, `DynamicEditorDesignAssembler`, incluida la
  resolución del diseño armado por el pipeline real); suite `RackCad.UI.Tests`: **135/135 verdes** (la adopción
  STA construye la ventana real y confirma que sigue tomando identidad/inserción de la sesión del shell);
- build UI Debug: **0 errores y 0 advertencias**; builds Plugin y solución Debug: **0 errores**, únicamente las
  dos familias `MSB3277` conocidas del Plugin;
- CI de rama verde sobre la punta de código `2470de2` (run `29887985687`): los **cuatro** jobs —Tests
  (Domain+Application), Build UI, UI Tests (WPF controls, net8.0-windows) y Build Plugin without AutoCAD— en
  `success`;
- objetivo entregado: estado puro del editor dinámico en `src/RackCad.Application/Systems/`
  (`DynamicEditorCell`/`DynamicEditorFront`/`DynamicEditorValues`; `DynamicFrontMatrix` con la matriz
  frente×nivel, la selección y todas las mutaciones —alta/baja, ajuste, toggle, commit, `ApplyScope` vía
  `DynamicRackCellScopeResolver`, snapshot/rollback, refresco/restauración desde el sistema resuelto,
  `BuildFrontDesigns`—; `DynamicEditorSafety`; `DynamicAnnotationOptions`+`DynamicEditorDesignAssembler` con
  `MustRebuild`/`Snapshot`-`RestoreHeaderFondos`/`UpdateHeaderHeightInPlace`/`BuildDesign`); la ventana
  `RackDynamicSystemWindow` lo **consume** (mueren los tipos privados `DynamicFrontRow`/`DynamicCellRow`/
  `DynamicEditorValues` y los helpers movidos) y solo coordina controles/eventos/render/diálogo sobre el
  Editor Shell; code-behind de ~3,339 a ~2,838 líneas;
- validación manual: AutoCAD **requerido** (`requires_autocad: true`) y **aprobado** por el dueño (módulo
  dinámico a profundidad: matriz/selecciones/alcance, cabeceras calculadas y personalizadas,
  seguridad/IN-OUT/intermedios, previews y vistas vinculadas, geometría/BOM, biblioteca/legacy/round-trip,
  actualización en sitio con el mismo GUID); **owner-validation aprobada**;
- invariantes preservados: **sin** cambios de geometría, planes, recetas BOM, GUID, nombre, `Section`, edición
  multivista, persistencia (Xrecord/I-11 intactos), metadatos desconocidos, fallbacks legacy, cabeceras legacy
  ni cama integrada; XAML byte-idéntico; **cero** cambios en Domain, catálogos, `deploy/`, Plugin o `.csproj`;
  **sin** dependencias NuGet nuevas; dirección de dependencias intacta (el estado nuevo vive en Application);
  única remoción incidental: el método privado muerto `EnsureIntermediateBeamDepthCount`;
- alcance: producto en `src/RackCad.Application/Systems/` (7 archivos nuevos) y
  `src/RackCad.UI/RackDynamicSystemWindow.xaml.cs` (adopción, −~500 líneas netas); 4 archivos de pruebas nuevos
  en `tests/RackCad.Tests/`; contrato `docs/initiatives/I-21-dynamic-editor-state.md`, estado
  `docs/automation/state/I-21.yml`, evidencia `docs/automation/evidence/I-21-autocad-validation.md` e índice.

**Baseline integrada de I-15 — 2026-07-21:**

- punta de **código** validada por CI y por el dueño: `2bd5703ee2635019dc15caf3358c6fbdf4d83fa7` (run
  `29879550816`, **cuatro jobs verdes**); el commit posterior de la rama es **solo documental** (este cierre +
  estado versionado) y **no cambia código**, recibiendo su propio CI antes del merge; este documento **no
  inventa** el SHA del merge de `main` (vive en `git log --first-parent main`);
- `origin/main` en `646614d` (Merge I-19 sobre I-12) al momento del gate: I-15 quedó **linealmente rebasada**
  sobre él (merge-base = `origin/main`); **rebase único** ya aplicado (base previa `abc1a53`, Merge I-14), **sin**
  otro rebase; la rama se integra por `git merge --no-ff`;
- suite `RackCad.Tests`: **842/842 verdes** (sin regresión: I-15 no toca Domain/Application; las 842 vienen de la
  base rebasada con I-19); suite `RackCad.UI.Tests`: **135/135 verdes** (85 de I-14 + 45 unitarias del shell + 5
  de **adopción STA** que construyen las ventanas reales);
- build UI Debug: **0 errores y 0 advertencias**; builds Plugin y solución completa Debug: **0 errores**,
  únicamente las dos familias `MSB3277` conocidas del Plugin;
- CI de rama verde sobre la punta de código `2bd5703` (run `29879550816`): los **cuatro** jobs —Tests
  (Domain+Application), Build UI, UI Tests (WPF controls, net8.0-windows) y Build Plugin without AutoCAD— en
  `success`;
- objetivo entregado: `RackEditorSession<TDesign,TSystem>` (catálogo + `RackEditorIdentity` + `RecomputeGate`/
  `RecomputeDebouncer` + contrato de inserción/actualización), `RackInsertionRequest` por `Kind`, e
  `IRackEditorModule`+`EditorModuleRegistry` **explícito sin reflexión**; el **menú** y la **biblioteca** consumen
  el registro (mata ~19 props O(N) + 5 handlers de `RackMainMenuWindow`); el Plugin (`RackMenuCommands.RackCad`)
  despacha el `RackInsertionRequest` por `Kind` a los mismos `Draw*`; las **cuatro ventanas ricas** (selectivo,
  dinámico, cama, cabecera) **adoptan** el shell (props públicas = getters sobre la sesión), verificado por
  `EditorShellAdoptionTests`; larguero no adopta;
- validación manual: AutoCAD **requerido** (`requires_autocad: true`) y **aprobado** por el dueño (menú,
  biblioteca, `RACKSELECTIVO`/`RACKDINAMICO`/`RACKCAMA`, `RACKEDITAR` round-trip con mismo GUID, geometría/BOM sin
  diferencias, I-11 preservado, previews fluidos, larguero sin inserción); **owner-validation aprobada**;
- invariantes preservados: **sin** cambios de geometría, BOM, GUID, edición multivista, persistencia (Xrecord/
  I-11 intactos), formatos ni UI; `RackMainMenuWindow.xaml` **byte-idéntico** a `main`; **cero** archivos de
  Domain/Application/catálogos/DrawServices; estado interno de selectivo/dinámico **reservado a I-20/I-21**; **sin**
  dependencias NuGet nuevas; reconciliación del rebase: conflicto **manual único** en `docs/initiatives/README.md`
  (preservando I-14/I-19), auto-merge verificado en los dos `.csproj` (LangVersion/Nullable de I-12 heredados +
  `InternalsVisibleTo`/copia de catálogos de I-15) y `docs/ideas-futuras.md`; **sin** código funcional de I-19 en UI;
- alcance: `src/RackCad.UI/Editor/` (11 archivos nuevos), las cuatro ventanas adoptadas +
  `RackMainMenuWindow.xaml.cs`, `src/RackCad.Plugin/RackMenuCommands.cs`, `RackCad.UI.csproj` (`InternalsVisibleTo`)
  y `RackCad.UI.Tests.csproj` (copia de catálogos), seis clases de pruebas del shell + `EditorShellAdoptionTests`, y
  contrato/estado/índice/ideas-futuras de I-15.

**Baseline integrada de I-19 — 2026-07-21:**

- punta validada por CI: `fcdc287` (run `29876393665`, **cuatro jobs verdes**); el commit documental de cierre
  posterior **no cambia código**; este documento **no inventa** el SHA del merge de `main` (vive en `git log --first-parent main`);
- `origin/main` en `e2057d7` (Merge I-12) al momento del gate: I-19 quedó **linealmente rebasada** sobre él
  (merge-base = `origin/main`); **rebase único** ya aplicado (base previa `de72287`), **sin** otro rebase;
- suite `RackCad.Tests`: **842/842 verdes** (51 nuevas de I-19; sin regresión sobre las 791 de la base); suite
  `RackCad.UI.Tests`: **85/85 verdes** (I-19 no toca UI);
- build `RackCad.Application` Debug: **0 errores y 0 advertencias**; build UI: **0 advertencias**; build Plugin sin
  AutoCAD: **0 errores**, únicamente las `MSB3277` conocidas;
- CI de rama verde sobre la punta rebasada `fcdc287` (run `29876393665`): los **cuatro** jobs —Tests (Domain+Application),
  Build UI, UI Tests (WPF controls, net8.0-windows) y Build Plugin without AutoCAD— en `success`;
- objetivo entregado: validador puro con severidades (5 categorías) + manifiesto esperado de `blocks-library.dwg`
  (bloques + parámetros dinámicos reales + huella + comparación versión/huella) + modo estricto; guardia por
  **igualdad exacta** builder→manifiesto por `PieceId+View+BlockName` (13 familias) con matriz de cobertura bidireccional;
- diagnóstico del catálogo distribuido (**baseline aprobado por el dueño**): 1 error `DUPLICATE_ID` (`TROQUEL_TOPE`,
  pre-existente, **no** corregido) + 2 advertencias `UNRESOLVED_BLOCK_PIECE` (`TARIMA_GENERICA`); huella esperada
  `1a31c1a91f00a27130b5d8778eacc174adec1e818e78722e814174685e30df40` (90 bloques), fijada por `ShippedCatalogIntegrityTests`. El error se corrigió el 2026-12-30 (H05);
- validación manual: AutoCAD **no ejecutado ni requerido** (`requires_autocad: false`); **owner-validation aprobada**
  (baseline aceptado + catálogos/DWG intactos confirmados);
- invariantes preservados: **sin** cambios de catálogos (`git diff` vacío en `assets/catalogs/*`), **ningún** `.dwg`
  (el código nunca abre el DWG), **sin** cambios de geometría, BOM, persistencia ni reglas de producto; I-12, I-14 y su
  proyecto/gate `RackCad.UI.Tests` preservados; reconciliación: **único** conflicto en `docs/initiatives/README.md`
  (I-14 vs I-19), resuelto preservando ambas entradas;
- alcance: `src/RackCad.Application/Catalogs/` (`SeccionRoles`, `CatalogBlockParameters`, `Validation/*`, costura de
  `JsonRackCatalogProvider`), consolidación de nombres de parámetro en el dominio (`SelectiveRackDefaults`/
  `SelectiveSafetyDefaults`, `SelectiveSafetyPlacement`, `LateralHeaderParameters`, `DynamicSystemLateralBuilder`,
  `FlowBedLateralBuilder`), cinco clases de pruebas nuevas y contrato/estado/evidencia de I-19.

**Baseline integrada de I-12 — 2026-07-21:**

- punta de **código** validada por CI y por el dueño: `5d5f0dc650bad5aa9ef24b5a49d1d47a58acebd7`; el commit posterior de
  la rama (`5e62a42`) es **solo documental** (registro de la validación AutoCAD); este documento **no inventa** el SHA
  del merge de `main` (vive en `git log --first-parent main`);
- `origin/main` **no avanzó** desde la base rebaseada de I-12 (`abc1a53`, Merge I-14): **sin rebase final** en esta
  sesión; la rama se integra por `git merge --no-ff`;
- suite `RackCad.Tests`: **791/791 verdes** (sin regresión: I-12 no toca Domain/Application); suite `RackCad.UI.Tests`:
  **85/85 verdes** (I-12 solo elimina el `LangVersion`/`Nullable` duplicado del `.csproj`, ahora heredado);
- build UI Debug: **0 errores y 0 advertencias**; builds Plugin y solución completa Debug: **0 errores**, únicamente las
  dos familias `MSB3277` conocidas del Plugin;
- CI de rama verde sobre la punta `5e62a42` (run `29874100238`): los **cuatro** jobs —Tests (Domain+Application), Build
  UI, UI Tests (WPF controls, net8.0-windows) y Build Plugin without AutoCAD— en `success`; la guarda de ADR-0003 publica
  el Plugin y ejecuta `verify-bundle.ps1` (fail-closed) + el harness del verificador;
- objetivo entregado: **versión única** (`RackCadVersion`) en `Directory.Build.props` que alimenta ensamblados y
  manifiesto; **SHA estampado** reproducible en `InformationalVersion` (fallback definido sin git); `PackageContents.xml`
  **generado** desde plantilla; bundle por **`dotnet publish`** con `deploy/build-bundle.ps1` + `deploy/verify-bundle.ps1`
  fail-closed (DLL≡publish, catálogos≡`assets/catalogs`, versión/series, **cero DLL Autodesk**) y su harness
  `deploy/test-verify-bundle.ps1`; `install-bundle.ps1` usa el flujo verificado y **rechaza** `-Build`+`-SourceBundlePath`;
  **ADR-0004** (una serie a la vez, `SeriesMin = SeriesMax = R25.0`, solo AutoCAD 2025) **aceptado por el dueño**;
- reproducibilidad: dos `dotnet publish` del mismo commit → **inventario y hashes idénticos** (bundle determinista);
- validación manual: el dueño **aprobó la autocarga del bundle en AutoCAD 2025** (instalación en
  `%APPDATA%\Autodesk\ApplicationPlugins\RackCad.bundle`, autocarga sin `NETLOAD` **PASS**, `RACKCAD` **PASS**);
  evidencia en `docs/initiatives/I-12-autocad-validation.md`;
- invariantes preservados: **sin** cambios de producto, UI, catálogos, persistencia, handlers, geometría, BOM ni dibujo;
  ADR-0003 intacto (referencias Autodesk compile-only, cero DLL Autodesk en output/bundle/artifacts); **sin** dependencias
  NuGet nuevas; **sin tocar** `RackCad.sln` ni `.github/workflows/ci.yml`;
- alcance: `Directory.Build.props`/`Directory.Build.targets`, los cinco `.csproj` + `RackCad.UI.Tests.csproj` (rebase),
  `src/RackCad.Plugin/RackCad.Plugin.csproj` (target), `deploy/` (`build-bundle`, `verify-bundle`, `test-verify-bundle`,
  `install-bundle`, `test-install-bundle`, plantilla `PackageContents`, borrado el `.xml` estático),
  `eng/ci/verify-autocad-references.ps1`, `docs/guias/despliegue.md`, ADR-0004 + índice, y contrato/estado/evidencia de I-12.

**Baseline integrada de I-14 — 2026-07-21:**

- punta de **código** validada por CI: `cf8ee1faf7cc71849699a39024e4f709ee5b1cd3` (commit único de corrección de la
  ronda 2 de revisión); el commit posterior de la rama es **solo documental** (estado versionado + este cierre); este
  documento **no inventa** el SHA del merge de `main` (vive en `git log --first-parent main`);
- `origin/main` **no avanzó** desde la base de I-14 (`de72287`, Merge I-11): **sin rebase final**; la rama se integra
  por `git merge --no-ff` en esta sesión;
- suite `RackCad.UI.Tests`: **85/85 verdes** (lógica pura de los controles + instanciación STA de las vistas), sin
  fallos ni omitidas; suite `RackCad.Tests`: **791/791 verdes** (sin regresión: I-14 no toca Domain/Application);
- build UI Debug: **0 errores y 0 advertencias**; builds Plugin y solución completa Debug: **0 errores**, únicamente
  las dos familias `MSB3277` conocidas del Plugin;
- CI de rama verde sobre la punta de código `d8ed898` (run `29867946030`): los **cuatro** jobs —Tests
  (Domain+Application), Build UI, **UI Tests (WPF controls, net8.0-windows)** (nuevo) y Build Plugin without AutoCAD—
  en `success`; el commit de cierre documental no altera código y recibe su propio CI antes del merge;
- objetivo entregado: cinco controles WPF reutilizables en `src/RackCad.UI/Controls/` con lógica pura separada de la
  vista (`SelectionMatrix`+`SelectionMatrixModel`; `NumericField`+`NumericFieldValidation`; `CatalogCombo`+
  `CatalogComboSelection`; `PreviewCanvas`+`PreviewProjection`+`PreviewPalette`; base `RackDialogWindow`); el proyecto
  `tests/RackCad.UI.Tests` (`net8.0-windows`, runner STA propio **sin dependencias nuevas**) y su gate de CI `ui-tests`
  en `windows-latest`;
- **sin migración de ventanas** (patrón strangler): ninguna ventana existente cambia de comportamiento ni de
  apariencia; la adopción de los controles la harán I-15/I-20/I-21/I-22;
- invariantes preservados: **sin** cambios de geometría, recetas BOM, GUID, persistencia ni dibujo; **sin** tocar
  Domain, Application ni el Plugin (que sigue compilando: UI lo referencia transitivamente); **sin** dependencias
  NuGet nuevas; dirección de dependencias intacta (UI no referencia AutoCAD; los controles no dependen del Plugin);
- validación manual: AutoCAD **no ejecutado ni requerido** (`requires_autocad: false`; ROADMAP no marca I-14 con ✋);
  owner-validation **no requerida** (`requires_owner_validation: false`);
- alcance: producto en `src/RackCad.UI/Controls/` (10 archivos nuevos), pruebas en `tests/RackCad.UI.Tests/` (proyecto
  nuevo); modificados `RackCad.sln` (alta del proyecto), `.github/workflows/ci.yml` (job `ui-tests`, **sin tocar** el
  del Plugin) y `docs/initiatives/README.md`; contrato `docs/initiatives/I-14-ui-controls.md` y estado
  `docs/automation/state/I-14.yml`; sin cambios en Domain, Application, Plugin, catálogos ni deploy.

**Baseline integrada de I-11 — 2026-07-21:**

- punta de **código** validada por CI y por el dueño: `eea1c1113dd8a33e33fa31dd61720c24c844ad4f`; los commits
  posteriores de la rama son **solo documentales** (no alteran código); este documento **no inventa** el SHA
  del merge de `main` (vive en `git log --first-parent main`);
- `origin/main` no avanzó desde la base rebaseada de I-11 (`6e18874`, que ya incluye el fix posterior a I-10):
  sin rebase final adicional; la rama se integra por `git merge --no-ff` en esta sesión;
- suite `RackCad.Tests`: **791/791 verdes**, sin fallos ni omitidas (sobre `eea1c11`; incluye los 7 archivos
  de pruebas nuevos de persistencia y la caracterización existente);
- build UI Debug: **0 errores y 0 advertencias**; build solución completa Debug: **0 errores**, únicamente las
  dos familias `MSB3277` conocidas del Plugin;
- CI de rama verde sobre la punta de código `eea1c11` (los tres jobs: Tests, Build UI, **Build Plugin without
  AutoCAD**, en `success`); el commit de cierre documental no altera código;
- objetivo entregado: `FlowBedDocument`/`LargueroDocument` versionados + preservación de campos JSON
  desconocidos y de una versión de esquema **no degradada** en los cuatro límites (`RackEmbedDocument`,
  `RackProjectDocument` —incluido el diseño interior de los embeds dinámico/cabecera y los wrappers de
  biblioteca—, `FlowBedDocument`, `LargueroDocument`); `SchemaVersionPolicy` central; `RackEmbedComposer`
  puro; preflight discriminado (`ResolveInnerSource`/`PreflightInnerSources`:
  Success/BenignFallback/IncompatibleMajor/WrongKind) que **aborta la edición completa** ante un MAJOR interior
  incompatible o un `Kind` incorrecto (sin actualización parcial); transporte biblioteca↔DWG por sidecars de
  salida vía `RackMenuCommands` (transporte mínimo);
- invariantes preservados: geometría, recetas BOM, GUID y el **formato físico del Xrecord** (clave
  `RACKCAD_SELECTIVE`, chunk 255, `DxfCode.Text`) **intactos**; sin tocar `RackEnvelopeRestamp` ni el despacho
  por `Kind` de I-10; sin cambios en Draw Services, `RackBlockData` ni Domain; sin dependencias nuevas;
- validación en **AutoCAD 2025 aprobada** por el dueño (matriz §10 del contrato por `NETLOAD`, código
  `eea1c11`, incluidos B5, B6 y S7; `automation/evidence/I-11-autocad-validation.md`); **owner-validation
  aprobada**; gate `owner-decision` resuelto (`automation/decisions/I-11.md`);
- exclusión aprobada: `RackFrameProjectDocument` (biblioteca de cabecera desnuda por `RackFrameProjectStore`,
  quinto DTO) queda fuera de alcance por decisión del dueño; su preservación de desconocidos es deuda posterior;
- alcance: producto en `src/RackCad.Application/Persistence` (12 archivos), `src/RackCad.Plugin` (6, con
  `RackMenuCommands` solo como transporte) y `src/RackCad.UI` (5); 7 archivos de pruebas nuevos y el contrato
  de I-11; sin cambios en Domain, catálogos, deploy ni `.csproj`; sin dependencias nuevas.

**Corrección posterior a I-10 (`fix/kind-handler-missing-errors`) — 2026-07-21:**

- punta técnica revisada de la rama: `5fc631a9830024ce1535fe93a5322820d7e96dab`; este documento **no inventa**
  el SHA del merge de `main` (vive en `git log --first-parent main`);
- **corrección posterior**, no una reimplementación: I-10 permanece históricamente integrada en
  `c9f2d61ee14a1afe85d3d941080405371187670e`;
- `origin/main` no avanzó desde la base de la rama (`c9f2d61`): sin rebase final; se integra por `git merge --no-ff`;
- hallazgos corregidos: BOM parcial ante handler ausente (ahora preflight + abort de todo el comando), layout
  enlazado sin gate (ahora gate incondicional antes de abrir la ventana), restamp silencioso (ahora lanza),
  inmutabilidad del registro (ahora `ReadOnlyCollection` vía la `KindDispatch<T>` pura de Application), y
  cobertura de rutas negativas (`KindDispatch.TryResolveAll` puro + source-guards, sin cargar Autodesk — ADR-0003);
- suite `RackCad.Tests`: **718/718 verdes**, sin fallos ni omitidas; build UI Debug **0 errores y 0 advertencias**;
  builds Plugin y solución Debug **0 errores** (solo las dos familias `MSB3277` conocidas);
- CI de rama verde sobre `5fc631a` (run `29849342527`): los tres jobs (Tests, Build UI, **Build Plugin without
  AutoCAD**) en `success`;
- **validación manual en AutoCAD aprobada por el dueño** sobre el DLL Debug del worktree correspondiente a
  `5fc631a` (SHA-256 `0B39BDE316B9D861C19286C0911A2226433F4ED94CD0EFAD65607CBC9975FFE3`): confirmó que funcionó
  bien; la validación se conserva porque `origin/main` no avanzó (WORKFLOW §6);
- equivalencia mecánica: **26 `[CommandMethod]`** idénticos a `origin/main`, cero duplicados; **5** `Guid.NewGuid`;
  **7** ubicaciones de `Regen`; sin cambios en geometría, recetas BOM, formatos persistidos, catálogos, Draw
  Services ni referencias AutoCAD fuera del Plugin; sin dependencias nuevas;
- alcance: producto en `src/RackCad.Plugin` (`KindHandlers/` + los consumidores migrados) y
  `src/RackCad.Application/Persistence/KindDispatch.cs`; tests en `tests/RackCad.Tests`; sin cambios en
  Domain/UI/catálogos/deploy/csproj.

**Baseline integrada de I-10 — 2026-07-21:**

- punta de implementación revisada de `architecture/kind-handlers`:
  `532eb038306a3de68277496ce47457f270200944`; este documento **no inventa** el SHA del merge de `main` (vive
  en `git log --first-parent main`);
- `origin/main` no avanzó desde la base de I-10 (`c5a4082`): sin rebase final; la rama se integra por
  `git merge --no-ff` en esta sesión;
- suite `RackCad.Tests`: **694/694 verdes**, sin fallos ni omitidas (línea base y post-refactor idénticas;
  Domain+Application no se tocan);
- build UI Debug: **0 errores y 0 advertencias**; build solución completa Debug: **0 errores**, únicamente
  las dos familias `MSB3277` conocidas del Plugin;
- CI de rama verde sobre `532eb03` (run `29836270208`, `headSha 532eb038…0944`): los tres jobs (Tests,
  Build UI, **Build Plugin without AutoCAD**) en `success`;
- objetivo entregado: `IRackKindHandler` + `KindHandlerRegistry` en `src/RackCad.Plugin/KindHandlers/`
  (registro explícito, inmutable, sin reflexión, que rechaza handlers nulos, claves vacías y duplicadas;
  `TryGet` Ordinal + `TryGetIgnoreCase`) con los cuatro handlers embebidos (`selective`, `dynamic`,
  `cabecera`, `cama`) y `Default`; RACKEDITAR, RACKBOMTOTAL (`BuildRackBom` + `KindLabel`) y el restamp
  despachan por el registro; **0** `switch`/cadena por el `Kind` del sobre restante en alcance; `Larguero` no
  registrado;
- equivalencia mecánica: **26 `[CommandMethod]`** idénticos a `origin/main`, cero duplicados; **5**
  `Guid.NewGuid` (una en el restamp); **7** ubicaciones de `Regen`; mensaje "tipo de rack no reconocido" y
  etiquetas de BOM (Selectivo/Dinámico/Cabecera/Cama) **verbatim**; constantes de Kind/View intactas;
- frontera de registros: `SystemRegistry` (Application, I-08, `RackSystemKind`) y `KindHandlerRegistry`
  (Plugin, string del sobre) **no** se unifican; `RackListBuilder` (Application, RACKLISTA) queda intacto por
  la dirección de dependencias (Application no depende del Plugin);
- alcance: producto solo en `src/RackCad.Plugin` (6 archivos nuevos en `KindHandlers/` + 3 consumidores:
  `RackMenuCommands`, `RackInventarioCommands.BomTotal`, `RackEnvelopeRestamp`); documentación el contrato de
  I-10 y su índice; sin cambios en Domain/Application/UI/catálogos/deploy/csproj; sin dependencias nuevas;
- validación manual: AutoCAD **no ejecutado ni requerido** (`requires_autocad: false`; ROADMAP no marca I-10
  con ✋); owner-validation no requerida (`requires_owner_validation: false`), por analogía directa con I-09;
  no se declara AutoCAD validado.

**Baseline integrada de I-08 — 2026-07-21:**

- punta de implementación revisada de `architecture/system-registry`:
  `997fb8e459af11f0d42ac0eb13029cb8c4b287d3`; este documento no inventa el SHA futuro del merge de `main`;
- `origin/main` no avanzó desde la base de I-08 (`0849152`): sin rebase final; la rama se integra por
  `git merge --no-ff` en esta sesión;
- suite `RackCad.Tests`: **686/686 verdes**, sin fallos ni omitidas; incluye la caracterización golden
  F1–F1.1 (wire format PascalCase, schema `2.0`, cinco nombres de enum, nulos, legacy sin `Kind`,
  reconstrucción física, `kind` sin payload, degenerado, versión futura, string desconocido, `Kind: 999`,
  reglas laxas de cama/larguero, etiquetas/precedencia/orden/tolerancia) verde tras el refactor;
- build UI Debug: **0 errores y 0 advertencias**;
- build Plugin Debug: **0 errores**; únicamente las dos familias `MSB3277` conocidas;
- CI de rama verde sobre `997fb8e`: los tres jobs (Tests, Build UI, Build Plugin without AutoCAD) en
  success;
- objetivo entregado: `SystemDescriptor` + `SystemRegistry` en Application como fuente única de los cinco
  `RackSystemKind`; `RackProjectStore`, la validación genérica y `RackDesignLibrary` despachan por el
  registro; **`RackDesignKind` y `MapKind` eliminados por completo** (búsqueda global de `RackDesignKind`
  en `.cs`/`.xaml` = cero); sin `switch`/cadena por `RackSystemKind` en el store ni en la biblioteca; sin
  un segundo registro manual de los cinco sistemas;
- compatibilidad preservada: formato JSON, schema, nombres persistidos del enum, fallback legacy y
  etiquetas visibles idénticos; `RackSystemKind` intacto (sin renombrar ni reordenar);
- owner-validation **aprobada** por el dueño (checklist de biblioteca, cinco etiquetas, editores y
  cabecera legacy); AutoCAD no ejecutado ni requerido (`requires_autocad: false`); no se declara
  validación formal de geometría;
- alcance: producto en `RackProjectStore.cs`, `RackDesignLibrary.cs`, `RackMainMenuWindow.xaml.cs` y los
  tipos nuevos del registro (`SystemDescriptor`, `SystemRegistry`, `SystemRegistry.Default`); tests; el
  contrato de I-08 y su índice; sin cambios en `src/RackCad.Plugin`, `RackEmbedDocument`,
  `RackListBuilder`, DrawServices, DTOs, geometría, BOM ni catálogos; sin dependencias nuevas. **I-10 e
  I-16 fuera de alcance.**

**Baseline integrada de I-16 — 2026-07-21:**

- punta de rama integrada `f3a84bc44faf498c94dcd26b0d469f33e49a697a` (rebaseada sobre `origin/main` `549870b`
  tras integrarse I-08); integrada en `main` por **merge `--no-ff` `2c3bee734511740ab8636894c29a74687ab1cafd`**
  (primer padre `549870b`, segundo padre `f3a84bc`);
- suite `RackCad.Tests`: **694/694 verdes** sobre el árbol combinado (686 de `main`/I-08 + 8 golden de I-16),
  sin fallos ni omitidas (build local con el SDK de usuario);
- build UI Debug: **0 errores y 0 advertencias**; build Plugin Debug: **0 errores**, únicamente las dos
  familias `MSB3277` conocidas;
- CI de rama verde en los tres jobs (Tests, Build UI, Build Plugin without AutoCAD) sobre la punta `f3a84bc`;
- validación manual en **AutoCAD 2025 aprobada** por el dueño sobre el DLL Debug del worktree I-16 (build de
  la punta F4, SHA-256 `6AEF0F4D5A49B89F6F5AAA35D4E287715473641E81D379B4BC671B55CC52906B`), matriz por
  familia (selectivo, dinámico con `postIndex`/entrada-salida, cama, cabecera, cancelación del jig,
  persistencia) sin observaciones (registro en `initiatives/I-16-autocad-validation.md`); el avance por I-08
  no toca la superficie de dibujo, así que la validación se conserva (WORKFLOW §6);
- equivalencia mecánica: las siete fachadas `*DrawService` conservan firmas públicas; infraestructura
  compartida extraída (`RackCatalogLoader`, `BlockPlacement`, `ViewBlockDraw`, `SystemBlockWriter.ApplyRegen`);
  invariantes preservados (nombres de bloque y sufijos, mensajes, `postIndex`, `DynamicRackEnd`, all-loose,
  payload/GUID, BOM, geometría, persistencia y **7 ubicaciones efectivas de `Regen`**);
- alcance: producto solo en `src/RackCad.Plugin`; golden solo en `tests/RackCad.Tests`; documentación el
  contrato, la línea base y el registro de validación de I-16; sin cambios en Domain/UI/catálogos/deploy;
- diff del merge contra su primer padre (`549870b`): únicamente el alcance acumulado de I-16 (19 archivos);
  **I-08 permanece intacta** (`RackDesignKind` eliminado, `SystemRegistry` presente).

**Baseline integrada de I-09 — 2026-07-20:**

- punta de implementación revisada de `refactor/plugin-commands`:
  `09de768cc7dfabdd29e313b4d8798abd783ec4a9`; este documento no inventa el SHA futuro del merge de
  `main`;
- `origin/main` no avanzó desde la base de I-09 (`6136fcb`): sin rebase final; la rama se integra por
  `git merge --no-ff` en esta sesión;
- suite `RackCad.Tests`: **636/636 verdes**, sin fallos ni omitidas;
- build UI Debug: **0 errores y 0 advertencias**;
- build Plugin Debug: **0 errores**; únicamente las dos familias `MSB3277` conocidas;
- CI de rama verde sobre `09de768`: los tres jobs (Tests, Build UI, Build Plugin without AutoCAD) en
  success;
- equivalencia mecánica verificada: **26 `[CommandMethod]`** con nombres idénticos a `origin/main`,
  cero duplicados, **13 principales + 13 aliases** con los mismos destinos; conjuntos idénticos de
  literales de código (prompts, keywords, mensajes, `SetRejectMessage`, nombres de bloque), `case`
  por `Kind`, DrawServices, stores, colores ACI, `directOnly`/`forceValidity`; conteos iguales de
  `Regen` (7), `Guid.NewGuid` (5), purgas (6) y `catch`/`Report` (18); el tipo y los archivos
  `RackFrameCommands` quedaron eliminados;
- alcance: producto solo en `src/RackCad.Plugin`; documentación solo el contrato de I-09 y su índice;
  sin cambios en Domain/Application/UI/tests/catálogos/deploy; sin dependencias nuevas; sin
  `[assembly: CommandClass]`;
- AutoCAD: no ejecutado; no requerido por contrato al conservar comportamiento mediante equivalencia
  mecánica, builds y CI (ROADMAP no marca I-09 con ✋).

**Baseline integrada de I-13 — 2026-07-20:**

- punta técnica final `849dff931ac5055c955ea2371c2388ec279b74b4`, contenida en `main` por
  `773feea3732497e04746c45451eb1b4e775d8961`;
- suite `RackCad.Tests`: **636/636 verdes**, sin fallos ni omitidas;
- build UI Debug: **0 errores y 0 advertencias**;
- build Plugin Debug: **0 errores**; únicamente las dos familias `MSB3277` conocidas;
- CI de rama #64: tests, build UI y build Plugin without AutoCAD verdes; único artifact
  `rackcad-coverage-cobertura`, sin artifacts del Plugin ni material Autodesk;
- la validación post-merge #63 detectó que el job conservaba la condición temporal de la rama de
  promoción; I-13 la retiró antes de la limpieza para que el Plugin se compile en cada push;
- CI post-merge #65 verde sobre `773feea3732497e04746c45451eb1b4e775d8961`: ejecutó los tres
  jobs, incluido Build Plugin without AutoCAD, y publicó solo la cobertura Cobertura;
- las tres anotaciones de CI son la deprecación heredada de Node.js 20 en las acciones usadas;
- ADR-0003 aceptado con decisión I-29 B, matriz 14/14, rollback y nueva revisión obligatoria;
- AutoCAD: no ejecutado ni requerido porque la iniciativa cambia infraestructura de compilación y
  documentación, no dibujo ni runtime;
- evidencia experimental y respaldo pre-rebase conservados en las etiquetas
  `archive/i-13-experiment-final-4e084d2` y `archive/i-13-pre-rebase-a6febd2` antes de retirar las
  ramas y worktrees de I-13.

**Baseline integrada de I-26 — 2026-07-19:**

- punta de implementación validada de `refactor/test-catalog-ids`:
  `2cf3f12684dbe495403f0a16eeaa882e4873e3c6`;
- suite `RackCad.Tests`: **636/636 verdes**, sin fallos ni omitidas;
- guardián de catálogos canónicos: verde contra IDs, bloques/vistas, conexiones, relaciones
  esenciales, defaults, plantillas y constantes equivalentes de producto;
- build UI Debug: **0 errores y 0 advertencias**;
- cobertura local observada: **91.77 % de líneas** y **75.26 % de ramas** en `RackCad.Domain` y
  `RackCad.Application`; es evidencia, no un umbral contractual;
- CI de rama #40: verde sobre la punta validada, según confirmación del dueño; el artifact
  `rackcad-coverage-cobertura` fue descargado y contiene `coverage.cobertura.xml`;
- diff bajo `src/`, `assets/catalogs/` y `deploy/`: vacío; no hubo cambios de producto ni datos;
- AutoCAD: no ejecutado ni requerido para esta iniciativa de infraestructura de pruebas;
- el commit documental final de integración requiere su propio CI antes del merge y no se declara
  verde anticipadamente.

**Baseline documental de I-06 que lleva este merge — 2026-07-17:**

- punta validada de `docs/reestructura`: `39cd54189457e8737f08cf95dbf948bc2e564dd3`;
- suite `RackCad.Tests`: **635/635 verdes**, sin fallos ni omitidas;
- build UI Debug: **0 errores y 0 advertencias**;
- build Plugin Debug: **0 errores**; únicamente los `MSB3277` conocidos;
- `git diff origin/main --check`: limpio;
- documentación Markdown: **52 documentos**, **123 enlaces locales** y **0 enlaces rotos**;
- Context Packs: nueve IDs únicos, con rutas, globs, gates y exclusiones válidos;
- diff bajo `src/`: solo el comentario XML autorizado en `RackCommandReference.cs`;
- CI de rama: verde para `39cd54189457e8737f08cf95dbf948bc2e564dd3`, según la confirmación del
  dueño; la corrección administrativa posterior requiere repetir CI antes del nuevo merge;
- AutoCAD: no ejecutado ni requerido para esta iniciativa documental.

La baseline integrada anterior correspondía a I-04 (`8e52828` como punta de integración):

- suite `RackCad.Tests`: **635/635 verdes**, sin fallos ni omitidas;
- build UI Debug: **0 errores y 0 advertencias**;
- build Plugin Debug y Release: **0 errores**, únicamente las familias `MSB3277` conocidas;
- harness del instalador: **25/25 verificaciones** en rutas temporales;
- CI de I-04: Success sobre `f82a49f`.

La evidencia técnica de la rama I-06 se conserva bajo [automation/runs/](automation/runs/). Este
documento no inventa el SHA futuro del merge de `main`.

## 6. Preguntas abiertas

1. ¿La cantidad de parrilla debe poder variar por frente/nivel, o basta el valor global según el
   uso real?

## 7. Decisiones vigentes (registradas como ADR)

**ADR-0045 — Workflow V2: Initiative lifecycle, evidence and integration governance — `aceptado` el
2026-09-15** (iniciativa I-56). El Owner aceptó el ADR materializado en
`5da6feef2b528aaa44ed5ce581f976ea63251609`, blob revisado
`0a74817ae1d48bb8a7f7ada8dfd6abeb173878af`, como decisión durable correspondiente a la Proposal V4
aprobada. Su aceptación no activó por sí sola Workflow V2; la efectividad llegó después, con el merge
normativo y las compuertas de activación registradas por I-56.

Las trece decisiones que esta sección conservaba temporalmente quedaron retro-documentadas y
**aceptadas** por el dueño el **2026-07-22** («Sí, apruebo») como **ADR-0006 a ADR-0018** (iniciativa
I-07). Ya no se conservan aquí: viven en [`docs/adr/`](adr/README.md), una decisión por ADR. La
correspondencia decisión → ADR está en el
[contrato de I-07](initiatives/I-07-adr-retroactivos.md) y el registro de aceptación en
[`docs/automation/decisions/I-07.md`](automation/decisions/I-07.md).

Decisiones posteriores, cada una en su ADR: **ADR-0019** a **ADR-0023**, y **ADR-0024** —fundación
Cantilever base–columna— **aceptada el 2026-07-29** con veredicto `OWNER_APPROVED_ADR_0024`. Es la primera
ADR del lado **consumidor** del catálogo neutral, y la primera de la Fase 6 aceptada **sobre el código** en
vez de sobre el dibujo, porque la iniciativa que la trae no dibuja nada. Las decisiones vinculantes del
Owner para **toda** la línea I-37 —troqueles y placas visuales dentro; cálculo y fabricación fuera; peso
diferido; pendiente del brazo parametrizable; frontal, lateral y planta obligatorias en el MVP— viven en
[`docs/automation/decisions/I-37.md`](automation/decisions/I-37.md).

**ADR-0030 — el fondo de Push Back es de la CELDA; el del frente es una envolvente derivada —
`aceptado` el 2026-08-23** (iniciativa I-41). El dueño la acepta **con el modelo tal como quedó
implementado**, tras validar manualmente en AutoCAD 2025 el DLL construido exactamente desde
`c41aee1b8bcbfc0d6fed7a38b8c4767538648cd2`, e **incluye expresamente la limitación declarada**: el corte
lateral **NO seccionado** no dibuja tarimas, por ser una envolvente y no una celda. Su contenido es
**inmutable** desde ahora; solo pueden cambiar su Estado y sus enlaces.

**ADR-0031 — el Push Back compuesto tiene UNA estructura física y DOS configuraciones funcionales —
`aceptado` el 2026-09-02** (iniciativa I-42). El dueño la acepta **con el modelo tal como quedó
implementado**, tras validar manualmente en AutoCAD 2025 el DLL construido exactamente desde
`077d35ad418615bed4c1d8375ea9cfc0de9fca24` con veredicto **8/8 escenarios**, e **incluye expresamente sus
seis limitaciones declaradas**, entre ellas la observación no bloqueante del escenario 2 (**CORRIDA GAP
STORAGE**), que queda registrada y **no** implementada. Su contenido es **inmutable** desde ahora; sólo
pueden cambiar su Estado y sus enlaces.

**I-48 no produjo ADR, y eso es deliberado.** Su contrato fija
[ADR-0034](adr/0034-project-variables-autoridad-drawing-level.md) como **entrada**, no como objeto: I-48
podía cambiar **por dónde** se ejerce la semántica de las variables de proyecto, nunca **qué** semántica
se ejerce. El propio contrato dice que tocar esa doctrina sería «ADR nuevo y decisión del dueño, no un
ajuste de alcance», y no se tocó. El acuerdo técnico de I-48 vive en su **Proposal V8**
(`32e37500766212e685d617c462f32e616c65f104`, congelada y sin cambio), no en un ADR.

**I-51 no produjo ADR, y eso es deliberado.** I-51 **aplica**
[ADR-0009](adr/0009-identidad-guid-embebida-en-dwg.md) —la identidad vive en la definición— y
[ADR-0034](adr/0034-project-variables-autoridad-drawing-level.md) §9 y §12 —una copia es otro rack con la misma
variable— **sin cambiarlos**. Sus decisiones de producto (PD-1..PD-7) y la reconciliación de la revisión de
Arquitecto viven en [`docs/automation/decisions/I-51.md`](automation/decisions/I-51.md), que fija también las
condiciones que habrían exigido un ADR; ninguna se activó.

**ADR-0035 — la visibilidad de cotas es del rack por tipo de vista — `aceptado` el 2026-09-12** (iniciativa
I-50). El Owner la aceptó **antes de cualquier código productivo**, sobre la Proposal **V1.2** congelada
(`0e91c52f41f26b3302af8cabd9dd8b293f2d3cbd`) y con el consenso de Coordinator y Architect sobre ese mismo SHA
([registro](automation/decisions/I-50.md)). La implementación la cumplió sin cambiarla: su contenido es
**inmutable**; sólo pueden cambiar su Estado y sus enlaces.

**ADR-0037 — reutilizar una configuración de cabecera es copiarla y distribuirla por lotes — `aceptado` el
2026-09-12** (iniciativa I-53). El Owner la aceptó en el freeze de G2 («Acepto el ADR»), **antes de cualquier código
productivo**, sobre la Proposal V2 congelada y con `ARCHITECT_V2 = AGREED`
([registro](automation/decisions/I-53.md) §10.4). La Entrega 1 implementa su fundación —destinos propios de cada
sistema, preparación pura todo-o-nada, una copia independiente por destino con el clon canónico y autoridades de
normalización de cada sistema— **sin cambiarla**; I-53S (Selectivo) e I-53D (Dinámico) la cablearon en las ventanas,
también **sin cambiarla** y con la validación del Owner en cada entrega, así que con I-53D queda implementada en toda la
línea. Su contenido es **inmutable**; sólo pueden cambiar su Estado y sus enlaces.

**ADR-0039 — contrato de persistencia y autoridad de Custom Properties — `aceptado` el 2026-09-13** (iniciativa
I-54). El Owner la aceptó en el Consensus Freeze («Acepto»), **antes de cualquier código productivo**, sobre
la Proposal V5 congelada (`26ca923492576185b753d6dbf2a852969df2accf`) y con `Coordinator = AGREED` y
`Architect = AGREED` sobre ese mismo SHA ([registro](automation/decisions/I-54.md) §11). Fija el documento solo texto
con identidad estable, la entrada propia del NOD para el Proyecto y el miembro del sobre para el Rack, la autoridad por
`RackId` con su orden único, los estados no escribibles que nunca se tratan como vacío, la unificación segura y el
reparto entre Application, que decide, y el Plugin, que lee y escribe. G3..G7 lo implementaron **sin cambiarlo**, y el
Owner validó el resultado en G9. Su contenido es **inmutable**; sólo pueden cambiar su Estado y sus enlaces.

**ADR-0052 — el editor clásico queda como legacy; la ventana RackCad es el editor soportado — `aceptado` el 2026-11-27** (iniciativa
I-64). El Owner revirtió la eliminación del clásico al final de I-64 (SD-02) y lo dejó legacy: sin funciones nuevas ni arreglos, con sus
pruebas separadas, no borradas, en una iniciativa corta posterior, y con su retiro condicionado a que la ventana cubra antes todo lo que hoy
solo hace el clásico ([registro](automation/evidence/I-64-pilot/VENTANA-RACKCAD/construido.md), «Cierre de I-64 (2026-11-27)»).
