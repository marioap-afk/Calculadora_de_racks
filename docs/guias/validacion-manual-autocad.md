# Validación manual de RackCad en AutoCAD

Esta guía describe cómo comprobar un build de RackCad con los bloques DWG reales. Los comandos
canónicos y la definición de terminado viven en [AGENTS.md](../../AGENTS.md); los gates de
integración, en [WORKFLOW.md](../WORKFLOW.md). Un build verde demuestra que el código compila y que
las pruebas automatizadas pasan; **no demuestra que AutoCAD dibuje, edite o persista correctamente**.

> **Vigencia:** Workflow V2 esta efectivo desde el 2026-09-17 ([WORKFLOW §11](../WORKFLOW.md)). Estas
> reglas de Owner Validation no cambian por si mismas la clasificacion de I-56 ni de los reclamos V1.

## 1. Preparar el entorno

Requisitos:

- Windows y AutoCAD 2025 completo, no LT;
- .NET SDK compatible con `net8.0-windows`;
- `blocks-library.dwg` real del dueño configurado desde `RACKCAD`;
- worktree y commit exactos que se pretenden validar.

Antes de compilar:

1. Cierra AutoCAD por completo y confirma que no exista un proceso `acad`.
2. Verifica rama, commit y árbol limpio con `git status`, `git branch --show-current` y
   `git rev-parse HEAD`.
3. Usa el worktree de la iniciativa. No cargues un DLL del worktree principal para validar otra
   rama.

AutoCAD bloquea `RackCad.Plugin.dll` mientras está cargado. Si el build falla con `MSB3021` o
`MSB3027`, cierra AutoCAD y vuelve a compilar; ese fallo de copia no debe ocultarse como error de
código. Los avisos `MSB3277` conocidos provienen de las referencias de AutoCAD, pero no justifican
errores o advertencias propias nuevas.

## 2. Compilar y seleccionar el DLL correcto

Ejecuta desde la raíz del worktree:

```powershell
dotnet test tests/RackCad.Tests/RackCad.Tests.csproj -c Debug
dotnet build src/RackCad.UI/RackCad.UI.csproj -c Debug
dotnet build src/RackCad.Plugin/RackCad.Plugin.csproj -c Debug
```

Si AutoCAD está instalado en otra ruta:

```powershell
dotnet build src/RackCad.Plugin/RackCad.Plugin.csproj -c Debug `
  -p:AutoCADInstallDir="C:\Program Files\Autodesk\AutoCAD 2025"
```

El DLL que se carga es siempre el Debug producido dentro del worktree validado:

```text
<worktree>\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
```

Registra el SHA de Git, la ruta absoluta del DLL, su fecha y, cuando la validación sea gate de
integración, su SHA-256. Un DLL sin trazabilidad no valida la rama.

> **Si este NETLOAD es para una validación del dueño, el SHA tiene que ser un Candidato.** Los tres
> comandos de arriba **no** bastan para eso: un Candidato exige además la **suite de UI completa en
> local** y CI verde sobre ese SHA exacto (AGENTS.md, «Pruebas — definicion de terminado», punto 1;
> forma de declararlo en §7.1). Una carga exploratoria durante la iteración ordinaria no necesita esa
> evidencia; una ronda de validación del dueño, sí. Sin ella, el resultado de §6 no se sostiene sobre
> nada: se estaría aprobando un dibujo producido por un SHA del que no consta que pasara la UI.

## 3. Cargar con NETLOAD

1. Abre AutoCAD 2025 con un dibujo de prueba recuperable.
2. Ejecuta `NETLOAD`.
3. Selecciona el DLL exacto del worktree.
4. Ejecuta `RACKCAD` y confirma que la ventana RackCad abre sin excepciones (el menú clásico es `RACKMENU`).
5. Verifica en el menú la ruta de `blocks-library.dwg`; no inventes bloques faltantes ni sustituyas
   nombres catalogados.

Si una pieza falta, registra el `pieceId`, la vista y el `blockName` esperado. Un stretch que
funciona manualmente pero no mediante API puede indicar dirección incorrecta del grip en el bloque,
no una regla geométrica defectuosa.

## 4. Comandos que deben considerarse

| Comando | Comprobación principal |
|---|---|
| `RACKCAD` | Ventana RackCad (no bloquea AutoCAD): secciones, lista de racks del dibujo y acceso a los editores. El menú clásico es `RACKMENU`. |
| `RACKCABECERA` / `QUICKCABECERA` | Cabecera estándar, edición y colocación. `RACKCABECERA` abre la ventana RackCad en «Nuevo» › «Cabecera en esta ventana»; el configurador clásico está en `RACKMENU` › «Diseñar cabecera». |
| `RACKSISTEMADINAMICO` | Sistema dinámico y sus vistas ligadas. |
| `QUICKCAMA` | Cama de rodamiento dinámica o pushback. |
| `RACKSELECTIVO` | Selectivo, matriz, fondos, vistas y seguridad. |
| `RACKEDITAR` | Recuperación del diseño y redibujo en sitio. |
| `RACKDUPLICAR` | Identidad independiente frente a COPY de AutoCAD; varios racks y vistas en un gesto (§5.7). |
| `RACKRENOMBRAR` | Nombres en secuencia de varios racks: orden, todas sus vistas, etiquetas y bloques, en una sola transacción (§5.10). |
| `RACKPROYECTAR` / `RPY` | Proyección de racks a otra clase de vista como vistas enlazadas del mismo rack, en una sola transacción (§5.9). |
| `RACKLISTA` | Inventario de racks, vistas y copias. |
| `RACKBOMTOTAL` | BOM consolidado sin duplicar vistas. |
| `RACKLAYOUT` / `RACKRELLENAR` | Colocación y relleno determinista. |
| `RACKAYUDA` | Referencia vigente de comandos y alias. |

El contrato de la iniciativa determina qué subconjunto debe recorrerse. No se declara validación
total si solo se ejecutó un smoke test.

## 5. Checklist funcional

### 5.1 Dibujo y redibujo

- Inserta la vista principal con el mouse y confirma origen, orientación, escala y capas.
- Comprueba bloques y parámetros dinámicos con los nombres catalogados.
- Modifica una dimensión que produzca un cambio visible y usa `Actualizar`.
- Confirma que el bloque se redefine en sitio y que ninguna copia se desplaza.
- Comprueba que un cambio multi-vista termina coherente en todas las vistas ligadas.

### 5.2 Edición y round-trip

- Guarda el DWG, ciérralo, vuelve a abrirlo y ejecuta `RACKEDITAR`.
- Confirma `Kind`, nombre, GUID, vista/sección y valores editables.
- Edita desde cada clase de vista aplicable: frontal, lateral o planta.
- Confirma que `Actualizar` conserva identidad y posición.
- Confirma que `Insertar {vista}` crea una vista ligada al mismo GUID, no un rack huérfano.
- Usa `RACKDUPLICAR` y verifica que el duplicado obtenga GUID nuevo; contrástalo con COPY, que
  comparte definición e identidad.

### 5.3 Vistas ligadas y multivista

- Selectivo: frontal por fondo, cortes laterales por poste y planta.
- Dinámico: laterales por poste, frontal de salida, frontal de entrada y planta.
- Cabecera: lateral y planta.
- Confirma que la `Section` seleccionada reaparece correctamente y que todos los bloques con el
  mismo GUID se redibujan una sola vez, sin vistas huérfanas.
- Primera vista libre: crea cada sistema con una primera vista distinta de la histórica (planta, lateral,
  frontal de entrada o de salida) y agrega después las demás con `RACKEDITAR` → `Insertar`; `Esc` o `Enter` en
  el jig de la primera vista no deja ninguna definición con datos de rack.
- Cola de vistas: coloca varias vistas de una vez, con `Esc` en una intermedia y `Enter` en la última; lo ya
  actualizado y colocado se conserva y lo que faltaba no se crea. Todas comparten el GUID del rack.
- Descripción para el usuario en la [guía de vistas ligadas y proyección](vistas-ligadas-y-proyeccion.md).

### 5.4 BOM

- Abre el BOM desde cada editor incluido en el alcance.
- Compara físicamente piezas, componentes, cantidades, longitudes y peraltes con el dibujo.
- Ejecuta `RACKBOMTOTAL` sobre un dibujo con varias vistas y copias.
- Confirma que una pieza física no se duplique por aparecer proyectada en otra vista.
- Cuando aplique, exporta CSV/XLSX y revisa encabezados, totales y caracteres.

### 5.5 Persistencia y escenarios legacy

- Repite guardar/cerrar/abrir y `RACKEDITAR` después de modificar campos nuevos.
- Comprueba que un documento legacy representativo abre con los fallbacks documentados.
- Guarda el legacy actualizado y vuelve a abrirlo para comprobar el segundo round-trip.
- En dinámico y Push Back, abrir y guardar no cambian el dibujo. `RACKEDITAR` + **Actualizar** adopta la separación
  corregida por I-67, y el BOM y `RACKPROYECTAR` ya la usan antes de actualizar.
- Rechaza versiones futuras incompatibles de manera visible; no aceptes pérdida silenciosa.
- En seguridad selectiva, comprueba selección, `DeepCopy`, redibujo y persistencia de cada campo
  afectado.

### 5.6 Escenarios por sistema

Para cabecera, comprueba horizontales ordenadas, paneles consecutivos, arreglos, placa base y
restauración estándar. Para selectivo, cubre al menos troquel, piso, fondos, medio frente, seguridad,
cotas y tarimas. Para dinámico, cubre fondos/niveles variables, IN/OUT, intermedios, camas, seguridad
y sus cuatro clases de vista. Para cama standalone, comprueba riel, rodillos, frenos, tope y el tipo
seleccionado.

Para la **cabecera estructural atornillada** (I-72; ver
[cabecera-estructural-atornillada.md](cabecera-estructural-atornillada.md)), en la ventana RackCad:

- crea una con «Nuevo» › «Cabecera en esta ventana» y «Tipo de cabecera»: Estructural atornillada, e inserta la **lateral**:
  postes, placas base, una placa M por poste en cada horizontal, travesaños en el troquel 1 y diagonales en zigzag que
  arrancan en el poste **derecho**;
- inserta la **planta**: placas M y miembros por lado;
- cambia «Lado» (travesaños en ambos lados, diagonales en A) y «Actualizar»: el dibujo y el BOM siguen de acuerdo;
- BOM de la cabecera y `RACKBOMTOTAL`: piezas, cantidades y largos de corte (largo entre barrenos + dos sobrantes);
- guarda, cierra y reabre el DWG; `RACKDUPLICAR`; «Insertar vista…»: nada se pierde y la copia sigue siendo estructural;
- el selector de la cabecera formada y las plantillas del clásico **no** listan nada estructural; una cabecera formada que ya
  estaba se dibuja igual. Selectivo, Dinámico y Push Back sí ofrecen «Estructural atornillada» como tipo del rack (OV-12…OV-15,
  abajo);
- `RACKEDITAR` sobre la estructural: aviso en la línea de comandos, sin ventana clásica;
- poste reforzado con altura parcial: caja en la zona, placa M en la cara plana abajo y en el alma arriba, línea «Refuerzo» en
  el BOM; una altura que deja una placa a caballo se rechaza con su texto;
- quita una fila de conexión del poste en el CSV y «Actualizar»: el motivo sale en «Comprobación» y ningún bloque cambia.

Para **OV-10 de I-72 A-1**, repite en una cabecera suelta formada y otra estructural de 132 in de alto:

- En **Alzado**, escribe 50 in en **Claro general** y elige **Aplicar claro general**. Cancela una vez y comprueba
  que se conservó el borrador. Repite y confirma. La altura sigue en 132 in y los paneles regulares quedan a 50 in.
- Selecciona P1, escribe 70 in en **Nuevo claro** y elige **Cambiar y recalcular arriba**. Revisa las nuevas elevaciones
  y aplica. P1 queda en 70 in, el claro general sigue en 50 in y cada construcción conserva su remate.
- Prueba un claro que exceda la altura y comprueba el motivo. Actualiza o inserta la cabecera, cierra y reabre el
  dibujo y verifica el alto, el claro general y las elevaciones.

Para **OV-11 de I-72**, cambia una cabecera suelta de 132 in a estructural. En **Lo esencial** comprueba los
campos **Plantilla** y **Poste**, y el nombre **Estructural estándar**. Elige el canal de 4 in y confirma
el perfil y peralte mostrados. Abre **Restaurar estándar…**, comprueba el nombre del arreglo y cancela.
Si tienes otra plantilla de configuración en el catálogo, aplícala y comprueba que el perfil de cada poste se conserva.
Comprueba el perfil de 2 in en travesaños y diagonales, y en planta mide el peralte de 5 in de la placa base.
Compara su longitud con la placa del canal de 3 in en la misma vista. Comprueba que la altura y los paneles se
conservan. Actualiza, guarda y reabre el dibujo. Verifica las piezas y largos de corte en el BOM.
Comprueba también la selección de un solo poste en **Postes y placas**. En la cabecera mixta, la placa de 5 in
corresponde al poste de 4 in. Conserva un solo canal de 4 in y comprueba que la celosía sigue en 2 in.
Cambia el último a 3 in. En **Estructural estándar**, travesaños y diagonales recuperan el perfil de 1½ in,
con el mismo alto y las mismas elevaciones. Repite cambiando ambos canales a 3 in desde **Poste**.

Para **OV-12…OV-15 de I-72** (cabeceras estructurales en Selectivo, Dinámico y Push Back; enmiendas A-6…A-17; ver
[cabecera-estructural-atornillada.md](cabecera-estructural-atornillada.md) §8), usa un dibujo **sin** el bloque viejo de la placa
soldada y la biblioteca que tiene el bloque nuevo. Los pasos vigentes, ya con lo que cada enmienda cambió:

- **En los tres sistemas (OV-12, OV-13 y OV-14).**
  - En «Rack → Lo esencial» elige «Estructural atornillada» y un canal CPS, y vuelve a «Formada»: el editor sigue abierto, «Poste»
    ofrece los perfiles del tipo y la barra de estado dice qué poste y qué peralte toma el rack.
  - Con una cabecera personalizada, cambia el tipo: se rechaza con su motivo y «Tipo de cabecera» sigue en «Formada». Devuélvela a la
    calculada («Volver a la calculada» en el Selectivo, «Restaurar layout…» en Dinámico y Push Back) y cambia el tipo: ahora cambia.
    Ningún «Avanzado» ofrece un tipo por línea.
  - `RACKEDITAR` sobre el rack estructural dibujado escribe el aviso y no abre el editor clásico; sobre uno formado abre como siempre.
  - Guarda, cierra y vuelve a abrir el dibujo: el rack se lee completo y las vistas y el BOM coinciden con los de antes.
  - La placa soldada queda debajo del arranque del poste en la frontal y en el corte lateral. La bota, el protector lateral y la
    defensa apoyan en su cara de abajo, como en un rack formado. La planta no cambia.
- **OV-12, Selectivo.**
  - La matriz muestra el larguero de troquel redondo en los niveles que tenían el predeterminado. Elige a mano otro larguero en un
    nivel: el editor dice «Frente n: el larguero … no conecta con el poste estructural» y no deja actualizar ni insertar. Vuelve a
    «Formada»: los niveles recuperan el predeterminado y el elegido a mano se conserva.
  - «Editar cabecera…» de un poste no muestra «Tipo de cabecera». En doble profundidad, comprueba formada con formada y CPS con CPS.
  - Con las tres vistas dibujadas, cambia un valor y usa «Actualizar» dos veces: AutoCAD responde `frontal x1, lateral x1, planta
    x1` las dos veces y el lateral cambia.
  - Medio frente, en dos fondos: parte en el fondo 1 dos frentes seguidos, el primero con el larguero al principio y el segundo al
    final. Entre los dos huecos no queda cabecera ni separador, y el BOM cuenta una menos. Los postes intermedios llevan bota, y la
    tabla por poste de «Seguridad» los lista y deja quitársela. En el segundo frente, el tramo calculado es el hueco; al marcar el
    otro, las medidas no cambian. La frontal dibuja el poste intermedio estructural.
  - En la cabecera de un poste, pon «Troquel de arriba» en «Lado A» en una horizontal: el corte lateral dibuja el travesaño de
    arriba y el BOM cuenta uno más.
  - Elige la variante «Poste tope de 3 x 1 5/8» y marca topes: «Variante» no ofrece el larguero tope y la ventana no dice
    «pendiente». Tras «Actualizar», en el corte lateral, en la planta y, con «Dibujar también en la frontal», en la frontal, el poste
    tope entra en el troquel del CPS. El BOM cuenta los topes.
- **OV-13, Dinámico.** Con el poste reforzado, el lateral y la planta muestran dos canales CPS en caja sobre una placa base, y el
  BOM lista «Poste reforzado» con dos postes y una placa. En el poste derivado, el larguero intermedio va en el origen del canal
  primario.
- **OV-14, Push Back.**
  - Lo mismo que en OV-13, y «Restaurar layout…» con «Cabeceras personalizadas» para poder cambiar el tipo.
  - Rack de ocho fondos con el poste derivado reforzado y una cama de cuatro: en el corte lateral, el larguero de salida de esa cama
    arranca con la caja de los dos canales, como los intermedios.
  - «Tipo de tope» ofrece el poste tope y «Ninguno», no el larguero tope, y la ventana no dice «pendiente». Marca topes y
    «Actualizar»: en el corte lateral, la frontal posterior y la planta, el poste tope entra en el troquel del CPS, a la altura del
    tope de un Push Back formado. El BOM cuenta un tope posterior por celda marcada. Un Push Back formado sigue igual.
  - Si el dibujo de validación lo tiene, un rack de dos sentidos.
- **OV-15, separador.** En planta, 3/3, 4/4, 3/4 y 4/3 in: el origen de cada separador coincide con el del poste y toma 3, 4, 3 y
  3 in. En el corte lateral, su origen queda sobre el troquel. El BOM los cuenta. Una unión de omega con CPS no se puede construir.

Además, en la cabecera suelta: **OV-3** (A-13), en una horizontal pon «Lado» y «Troquel de arriba» en «Ambos lados» y «Actualizar»:
el corte lateral dibuja dos travesaños en esa placa M y el BOM cuenta cuatro para esa horizontal. **OV-11** (A-17), la placa
soldada queda debajo del arranque del poste en el corte lateral.

En **dinámico y Push Back** (I-67), cada intervalo entre niveles queda en el primer troquel real que cumple o supera su
separación requerida (peralte + tarima + holgura), medido desde la elevación real del nivel anterior: un requisito de
45" sobre troqueles de 2" da 46" en todos los intervalos, nunca 44". En dinámico, todos los niveles conservan la subida
de cama del nivel 1.

Para **Push Back**, además de lo del dinámico, cubre la configuración por celda (I-41):

- un **fondo distinto por celda** dentro de un mismo frente: cada nivel debe terminar en su propio
  larguero posterior, con su propia cama y su propia pendiente, y la estructura del frente (cabeceras,
  separadores y postes derivados) debe dimensionarse por el nivel MÁS PROFUNDO;
- **restaurar el fondo** de una celda: vuelve a heredar el «Fondos frente» y la envolvente baja con él;
- los cinco alcances (`Celda / Selección / Nivel / Frente / Todo`) de «Aplicar fondo» y «Aplicar
  tarima»: deben cambiar SOLO esa propiedad, sin tocar claro, largo ni largueros de las demás celdas;
- **tarimas por celda**: aparecen en los cortes laterales y en los dos cortes frontales, siguen la
  altura de su celda, y **no aparecen en el BOM** (compruébalo con `RACKBOMTOTAL`). El lateral NO
  seccionado no las dibuja: es una envolvente, no una celda;
- **regresión de I-40**: con un rack que tenga cabeceras personalizadas por línea, cambiar un fondo
  INTERNO (sin mover el más profundo) no debe perder ninguna de esas cabeceras;
- **legacy**: un rack Push Back dibujado antes de I-41 debe reabrirse y redibujarse igual —todos sus niveles al
  mismo fondo y sin ninguna tarima—, salvo la separación entre niveles que corrige I-67 al actualizar.

Y, desde I-42, el **Push Back compuesto (lado A / lado B)**:

- **declarar el lado B**: con «Rack de dos sentidos» apagado el rack es el de siempre y toda la sección
  compuesta está deshabilitada; al encenderlo aparece la segunda mitad sobre la MISMA estructura, sin que
  el lado A cambie de sitio ni de altura;
- **selector de lado**: la matriz Frente x Nivel, la celda seleccionada y los cinco alcances pasan a
  trabajar sobre el lado elegido; al volver al otro, su selección y su configuración siguen intactas;
- **el número de frentes es del RACK**: subirlo crece los DOS lados a la vez. Con 4 frentes y 3 niveles
  aplicados a todo, los CUATRO frentes deben traer sus camas en los tres niveles y en los dos lados —
  ninguno puede quedarse sólo con cabeceras y postes;
- **A = 3 y B = 4**: se declara con «La ranura existe en este lado» en el frente que sobra. La cuarta
  ranura existe solo en B, su estructura vive solo en la mitad de B y la retícula transversal (líneas de
  postes y BFR) es una sola para los dos lados. Quitar una ranura que quedaría sin ningún lado, o la
  última de un lado, debe rehusarse y explicarse;
- **topes por lado**: «Tope lado A» y «Tope lado B» deciden las cuatro combinaciones (ninguno / A / B /
  ambos) con los mismos cinco alcances. Con una sola cama, la casilla del lado que no tiene extremo alto
  queda deshabilitada con su motivo y conserva lo elegido — al volver a encontradas reaparece;
- **niveles y elevaciones independientes**: con 2 niveles en A y 5 en B, los postes se dimensionan por la
  mayor demanda y cada lado dibuja SUS elevaciones;
- **topologías distintas entre niveles del mismo frente**: nivel 1 corrida, nivel 2 encontradas, nivel 3
  solo A y nivel 4 solo B deben coexistir en el mismo frente;
- **encontradas**: DOS camas físicas con pendientes opuestas y sus extremos altos enfrentados en el
  centro, cada una con su propio tope (ninguno / A / B / ambos desde Seguridad);
- **corrida**: UNA sola cama que atraviesa A + hueco + B, con una sola pendiente continua y como mucho UN
  tope, en su extremo alto. Cámbiale el sentido (A→B y B→A) y comprueba que el extremo ALTO se mueve
  físicamente al otro lado y que el tope lo sigue;
- **el extremo BAJO de una corrida no se mueve**: por donde se carga queda pegado al poste EXTERIOR de su
  lado. Al reducir su fondo, el que se mete hacia dentro es el ALTO. Compruébalo con 6, 8 y 10 fondos en el
  mismo rack, y en los dos sentidos;
- **alturas por lado**: con 4 niveles en A y 2 en B, las cabeceras de B NO se estiran hasta la altura de A, y
  las dos líneas de la interfaz —terminal de A e inicial de B— pueden medir distinto. Cambia solo los niveles
  de A y comprueba que ninguna pieza de B se mueve;
- **seguridad en los DOS pasillos**: un rack compuesto nuevo la trae en A y en B sin activarla a mano;
- **los cuatro cortes frontales**: con el compuesto encendido, el selector de la barra de vistas dice de qué
  lado es el corte. Entrada/salida y posterior de cada lado son cuatro dibujos distintos;
- **«Ambos lados»**: aplica los mismos niveles y fondos a A y B en una sola acción. Con valores distintos entre
  lados el campo aparece VACÍO —ni el de A ni el de B—, y escribir uno lo aplica a los dos. Lo que es de un
  lado por definición (presencia del frente, ajuste de estructura) queda deshabilitado con su motivo;
- **fondo contra estructura**: «Fondos frente» es almacenamiento; «Estructura longitudinal del lado» es hasta
  dónde llega el acero, con propuesta, efectiva y ajuste manual. Cambiar una NO cambia la otra;
- **fondo de la cama corrida**: con la celda en corrida, el campo de fondo pasa a llamarse «Fondo de cama
  corrida» y edita la profundidad TOTAL de esa cama. Sobre una estructura 5 + 8, escribir **10** debe dar
  una cama de 10 fondos —ni 13, ni 5, ni 8— sin mover ninguna de las dos estructuras. Devuelve la celda a
  encontradas: las dos camas por lado deben reaparecer intactas, y al volver a corrida el 10 sigue escrito;
- **dónde APOYA la cama**: su extremo bajo debe caer siempre sobre una línea de módulo. Una corrida que
  atraviesa el rack arranca en el PRIMER fondo (con hueco 0 y con hueco positivo); una corrida corta
  arranca en el apoyo que le corresponde, nunca a media posición;
- **largueros intermedios en PLANTA**: deben existir en las cuatro topologías **y en TODOS los frentes**,
  no sólo en el primero. Con una corrida corta, deben cubrir todo su recorrido —incluida la parte que pisa
  el otro lado— y ninguno por delante de su extremo bajo;
- **cada corte lateral**: recórrelos todos. Cada uno trae los niveles y los largueros de los frentes que
  tiene al lado; ninguno puede quedarse sólo con la estructura;
- **una estructura más larga que la cama**: sube la estructura del lado a 8 fondos y deja una celda en 4.
  Esa cama ocupa 4 y en el tramo sobrante NO hay riel, rodillo, intermedio ni tarima; otro nivel del mismo
  rack puede usar los 8 a la vez. La estructura es capacidad, no longitud obligatoria;
- **ninguna tarima dentro del hueco**: una corrida que lo cruza lo atraviesa, pero no almacena en él;
- **gap**: llévalo de 0 a un valor positivo y comprueba que el rack se ALARGA esa misma medida y que las
  dos líneas de postes de la interfaz siguen existiendo también con 0;
- **separador central**: con hueco positivo aparece UNA sola pieza —la misma que usa el rack— y se cuenta
  una vez en `RACKBOMTOTAL`; con hueco 0 se avisa y no se coloca;
- **estructura efectiva por lado**: sube la estructura del lado activo por encima de la propuesta y
  comprueba que el rack crece; bájala por debajo y comprueba que NO se corrige sola, que se avisa y que
  las celdas que no caben quedan bloqueadas con su motivo; «Restaurar estructura» vuelve a la propuesta;
- **fondos y tarimas por celda en los DOS lados**: son independientes; las tarimas siguen la pendiente de
  SU cama y siguen fuera del BOM;
- **cortes frontales**: los cuatro (entrada/salida y posterior de cada lado) se insertan y se actualizan;
  una celda corrida NO debe mostrar larguero posterior en la línea interior de su lado BAJO;
- **planta y laterales**: llevan las etiquetas **A** y **B** y muestran un larguero de entrada/salida en
  los DOS pasillos;
- **BOM**: la estructura NO se duplica por tener dos lados; una corrida cuenta UNA cama, a la longitud
  FÍSICA que se dibuja —la de su apoyo, que con fondo propio es menor que el rack—, y dos encontradas
  cuentan DOS;
- **round trip**: guarda, cierra, reabre con `RACKEDITAR` y comprueba que topología, sentido, hueco,
  separador, estructura manual y las dos configuraciones vuelven idénticas; `RACKDUPLICAR` produce una
  copia independiente;
- **legacy**: un rack Push Back dibujado antes de I-42 debe reabrirse como de un solo sentido, sin pedir
  ninguna reconfiguración, y redibujarse igual, salvo la separación entre niveles que corrige I-67 al actualizar.

### 5.7 Duplicación con `RACKDUPLICAR`

`RACKDUPLICAR` copia **lo seleccionado** —uno o varios racks, varias vistas de un rack, referencias enlazadas— a
uno o varios destinos. Recorre lo que el alcance exija:

- **Una referencia**, en `Multiple` y en `Unica`: el resultado es el histórico —un clon, una referencia, nombres
  «… - copia», «… - copia 2»— y las palabras clave no consumen numeración.
- **Varias vistas de un rack** (frontal, lateral, planta): cada destino recibe **esas** vistas y ninguna otra;
  comparten **un** GUID nuevo y un nombre, `RACKEDITAR` sobre la copia redibuja sus vistas juntas y el original
  queda intacto.
- **Varios racks**, también con **UCS girado** y origen desplazado: cada rack copiado lleva su propio GUID y
  nombre; se conservan la disposición relativa y la rotación, la escala y la capa de cada referencia, y la posición
  en WCS corresponde al desplazamiento pedido en el UCS.
- **Referencias enlazadas** de una misma definición: en la copia siguen enlazadas —editar una cambia la otra— y
  `RACKLISTA`/`RACKBOMTOTAL` cuentan lo mismo que en el origen.
- **Selección mixta** con líneas, textos o bloques sin datos de rack, y referencias en **Paper Space**: se ignoran
  con aviso y el resto se duplica.
- **Rack con vínculos a variables de proyecto**: la copia conserva los mismos vínculos, aparece como consumidora y
  un cambio de valor la alcanza.
- **Datos de rack inutilizables** (por ejemplo, un payload de MAJOR futuro): el comando falla **antes** de pedir
  el punto base y no dibuja nada.
- **`UNDO`** tras varios destinos: observa y registra cuántos pasos deshace.
- **Guardar y reabrir**: las copias conservan identidad, nombre, vistas y enlaces.

### 5.8 Cotas por tipo de vista

Desde I-50, **Selectivo, Dinámico y Push Back** deciden en su editor —«Mostrar cotas en»: Frontal, Lateral,
Planta— en qué **tipos** de vista se dibujan las cotas
([ADR-0035](../adr/0035-visibilidad-de-cotas-por-tipo-de-vista.md)). En la ventana RackCad, el Dinámico los ofrece en
**Rack › «Poste y anotaciones»** (plegado al abrir): la lista «Cotas» y las casillas Frontal, Lateral y Planta (I-71). Un Dinámico nuevo
abre con «Ninguna» y las tres casillas marcadas, así que para ver cotas hay que elegir un nivel. Recorre lo que el alcance exija:

- **Selección por tipo**: con un nivel de «Cotas» distinto de «Ninguna» y las tres casillas marcadas, el rack
  dibuja como siempre. Desmarca una: todas las vistas de ese tipo pierden sus cotas y colocan sus etiquetas como
  con «Ninguna», y las de los otros tipos no cambian.
- **Tipo, no instancia**: todos los cortes laterales, la salida y la entrada del Dinámico, y los cortes frontales
  de Push Back —los cuatro en un compuesto A/B, que comparte una sola política— siguen la MISMA casilla.
- **Nivel y estilo globales**: con «Ninguna» no se dibuja ninguna cota, marque lo que marque; el nivel y el estilo
  siguen siendo uno por rack.
- **`RACKEDITAR` / `Actualizar`**, **guardar y reabrir**, **vistas hermanas** e **`Insertar {vista}`** después del
  cambio: las casillas reaparecen igual y valen para todas las vistas del rack, también para las nuevas.
- **Geometría y BOM**: no cambian con las casillas; compruébalo con `RACKBOMTOTAL`.
- **`RACKLAYOUT`**: con las cotas de Planta ocultas, la huella de la rejilla puede reducirse, porque se mide por
  los *extents* del bloque. Es consecuencia aceptada: regístrala, no la reportes como defecto.
- **Legacy**: un rack dibujado antes de I-50 abre con las tres casillas marcadas y se redibuja igual, salvo la
  separación entre niveles de dinámico y Push Back que corrige I-67;
  guardarlo sin tocarlas no cambia su dato.

### 5.9 Proyección con `RACKPROYECTAR`

`RACKPROYECTAR` (alias `RPY`) crea vistas enlazadas de otra clase para racks ya dibujados. Tras la clase pregunta
`Orientacion [PRoyectada/PREdeterminada] <PRoyectada>` (Enter = Proyectada). Recorre lo que el alcance exija (la
matriz completa OV-ID19, OV-C16-06 y OV-UNNAMED vive en la guía de validación del gate G16 de I-55):

- **Orientación**: solo gira la referencia de bloque, entera (geometría, textos, cotas); la definición no cambia.
  Proyectada: el eje compartido con la vista origen conserva su dirección y sentido en el dibujo (la vista nueva
  puede quedar de lado o de cabeza). Predeterminada: la presentación normal de RackCad.
- **Misma clase** (Planta → Planta): con Proyectada, disposición y giros conservados, solo trasladados; con
  Predeterminada, el grupo se gira para dejar sus vistas sin girar (el punto base cae en el destino) y se rechaza
  si los racks tienen giros distintos (`SourceRotationsDiffer`). `Origin ≠ 0` en la definición fuente no desplaza
  la vista nueva.
- **Planta → Frontal / Lateral** y **Frontal / Lateral → Planta**: las vistas quedan sobre una línea común con el
  orden y la separación sobre el eje compartido. Con Predeterminada, con racks girados 180° el sentido no depende
  de cuántos estén girados; con Proyectada, racks opuestos se rechazan antes del punto
  (`SourceOrientationDivergent`).
- **Racks sin nombre**: se proyectan y siguen sin nombre («(sin nombre)» en `RACKLISTA`).
- **Frontal ↔ Lateral** (C16-07): se proyecta sobre la altura; la vista nueva se alinea por su línea de suelo. Proyectada: la referencia conserva
  el giro de la vista origen; Predeterminada: sin girar. La cabecera (sin frontal) se rechaza antes del punto (`PairNotExposed`); frontales opuestas
  en Proyectada, con `SourceOrientationDivergent`.
- **Avisos antes del punto**: superposición entre vistas nuevas y cercanía al límite del sentido; no bloquean.
- **Bloqueos antes del punto**, con todos los ofensores: mezclas de clases, xref, `MINSERT`, escala distinta de 1,
  reflexión, un rack con varias definiciones, cama de rodamiento; una pieza requerida sin bloque o sin biblioteca.
- **Puntos**: `Esc`, `Enter` o un error no escriben ni importan nada.
- **Una sola transacción**: un fallo al escribir deja el dibujo como estaba (sin definiciones huérfanas; `PURGE`
  no encuentra definiciones de rack sin referencias).
- **Identidad y conteo**: las vistas nuevas conservan el GUID del rack; `RACKLISTA` y `RACKBOMTOTAL` cuentan los
  mismos racks y el mismo BOM.
- **Guardar y reabrir**: las vistas persisten y `RACKEDITAR` desde una vista proyectada actualiza todas las del
  rack.

### 5.10 Nombres en secuencia con `RACKRENOMBRAR`

`RACKRENOMBRAR` cambia el nombre de varios racks lógicos a la vez. Recorre lo que el alcance exija (la matriz completa OV-01 a OV-10 está en el
[Freeze de I-81](../initiatives/I-81-freeze.md) §7):

- **Orden**: de uno en uno, el de los clics; con ventana, de izquierda a derecha. Las cuatro direcciones siguen el SCP activo, también girado, y un
  rack girado o reflejado cuenta por el centro de sus piezas.
- **Un rack, un nombre**: elegir una vista renombra todas las del rack; dos vistas elegidas del mismo rack son una fila. Una copia de
  `RACKDUPLICAR` es otro rack.
- **Qué cambia**: el nombre del rack, la etiqueta de «Colocar nombre de rack» y los nombres de sus bloques. **Qué no**: posición, giro, capa,
  geometría, números de frentes, propiedades, variables, plantillas y partidas del BOM.
- **Bloqueos**: un rack con trabajo sin escribir en la ventana RackCad, con una etiqueta o una referencia en una capa bloqueada, con vistas que
  divergen o con una variable rota, sale con su motivo y «Aplicar» queda cerrado hasta quitarlo.
- **Dibujo que cambia con la tabla abierta**: si un rack elegido se borró, cambió de nombre o se movió de forma que cambia el orden, «Aplicar» no
  escribe: enseña la tabla nueva y pide confirmarla.
- **Repetidos**: avisa y deja aplicar.
- **Una sola transacción**: un `U` devuelve todo y `REDO` lo repite. Cancelar, o aplicar los nombres que ya tienen, no escribe nada; AutoCAD puede
  dejar un paso vacío: el primer `U` no cambia el dibujo y el siguiente sigue con lo que había antes.
- **Guardar y reabrir**: `RACKLISTA`, `RACKBOMTOTAL`, la ventana RackCad y `RACKEDITAR` dicen el nombre nuevo.

## 6. Criterios de aprobación

Una validación manual se aprueba solo si:

- identifica commit y DLL exactos;
- no hay pérdida de datos ni error silencioso;
- dibujo, redibujo, BOM y round-trip concuerdan en el alcance declarado;
- las vistas ligadas conservan GUID, sección y posición;
- los bloques reales y sus parámetros se comportan correctamente;
- todo fallo se clasifica con pasos reproducibles y severidad;
- la persona que validó declara explícitamente el resultado.

La suite y los builds pueden estar verdes mientras un bloque DWG, un jig, una transacción o un
round-trip falla dentro de AutoCAD. Por eso ambos tipos de evidencia se registran por separado.

## 7. Formato de evidencia

```text
Fecha y zona:
Validador:
Iniciativa / rama:
Commit:
Worktree:
Ruta del DLL Debug:
SHA-256 del DLL:
Versión de AutoCAD:
DWG / escenario:
Bloques reales disponibles:

Pruebas automatizadas:
Build UI:
Build Plugin:

Checklist ejecutado:
- [ ] NETLOAD y menú
- [ ] dibujo / colocación
- [ ] actualización en sitio
- [ ] round-trip tras reabrir DWG
- [ ] vistas ligadas / multivista
- [ ] BOM y consolidado
- [ ] persistencia / legacy
- [ ] escenarios específicos de la iniciativa

Resultado por punto:
Fallos y severidad:
Evidencia adjunta:
Resultado global: aprobado | rechazado | parcial
Confirmación explícita del validador:
```

Una validación parcial no desbloquea un gate que exige el checklist completo.

**Reutilizar una validación anterior exige el mismo SHA exacto**, más la misma versión de AutoCAD y
la misma biblioteca de bloques (§7.1). Que el árbol sea idéntico, o que `main` no haya avanzado, **ya
no autoriza nada**: un rebase o un commit documental producen un SHA nuevo, y el SHA se estampa en el
ensamblado, así que el binario validado y el binario nuevo **no son el mismo binario**.

### 7.1 Declarar un Candidato

Un **Candidato** es el SHA exacto que se entrega para validar o integrar. En Workflow V2, este bloque
vive junto a la evidencia de la ronda en
`docs/automation/evidence/<unit>-evidence.md`; el cuerpo del commit puede enlazarlo. Los contratos V1
y sus registros historicos conservan su forma y no se reescriben.

```text
Candidate SHA:        <sha exacto>
Arbol limpio:         SI            <- al producir la evidencia local
SDK resuelto:         <dotnet --version>
Core Full local:      PASS
UI Full local:        PASS
Debug UI build:       PASS
Debug Plugin build:   PASS
CI exact SHA:         GREEN (run <id>, job ui-tests success)
Owner validation:     required | not required | pending | pass
Biblioteca de bloques: <ruta resuelta>  SHA-256 <hash>   <- solo si hay validacion del dueño
```

La última línea **solo aplica si esa ronda incluye validación del dueño**; con
`Owner validation: not required` se omite, y su ausencia entonces no descompleta el bloque. La
versión de AutoCAD —el cuarto dato de procedencia— ya vive en el bloque de §7 y no se repite aquí.

Estas líneas de procedencia existen por una razón concreta: junto con la versión de AutoCAD de §7,
cubren los invalidadores de AGENTS.md, «Reutilización de evidencia», que son lo que hace falta para
decidir después si esa evidencia puede reutilizarse. Sin ellas, la respuesta a «¿sigue valiendo?» es
`UNKNOWN`, y `UNKNOWN` no autoriza reutilizar.

Reglas, y son cortas:

- **El SHA es exacto.** No vale «la punta de la rama», ni un SHA parecido, ni el de un commit vecino.
- **`UI Full local: PASS` es obligatorio.** LC-UI retira la corrida de UI de la *iteración ordinaria*,
  no del Candidato. Un Candidato sin UI Full local **no es Candidato**, aunque su CI esté verde.
- **`CI exact SHA: GREEN` exige el job `ui-tests`** —publicado como `UI Tests (WPF controls,
  net8.0-windows)`— **en `success` sobre ese mismo `head_sha`.** Ni el workflow verde con ese job sin
  correr, ni otra rama, ni otro commit.
- **Si falta cualquiera de las líneas, no hay Candidato.** No se rellena por analogía con un SHA
  anterior o posterior, ni se hereda de un push agrupado.
- **La evidencia local se ejecuta DESPUÉS de crear el commit**, con el árbol limpio, sobre ese `HEAD`
  exacto. Una suite corrida antes de commitear estampa `git rev-parse HEAD`, que entonces es el
  **padre**: no vale para este SHA.
- **La biblioteca de bloques no tiene versión**, así que se identifica por su **ruta resuelta** y su
  **SHA-256** en el momento de validar. No se versiona el DWG y no se toca.

  La ruta es la que resuelve el producto (`BlockLibraryLocator.ResolvePath`): el **override** guardado
  en `%APPDATA%\RackCad\settings.json` (`BlockLibraryPath`) **si está definido**, y si no, el
  `blocks-library.dwg` que acompaña a los catálogos. Con override, el archivo **puede llamarse de otro
  modo**: no se asume el nombre, y un nombre con aspecto de versión **no es** un campo de versión.

  ```powershell
  $s    = Join-Path $env:APPDATA 'RackCad\settings.json'
  $over = if (Test-Path -LiteralPath $s) { (Get-Content -LiteralPath $s -Raw | ConvertFrom-Json).BlockLibraryPath } else { $null }
  $lib  = if ([string]::IsNullOrWhiteSpace($over)) { '<catalogs>\blocks-library.dwg' } else { $over }
  (Get-FileHash -LiteralPath $lib -Algorithm SHA256).Hash
  ```

- Los hashes van aquí, en el registro de la ronda, donde ya viven el commit y el SHA-256 del DLL. No
  se copian a documentos normativos.

### 7.2 Matriz y asignacion de Owner Validation

La matriz OV es **aditiva** al checklist de §§5–7 y a los criterios de aprobación: nunca los sustituye
ni reduce. Vive en el Freeze, Freeze delta o una enmienda A-n, con esta forma minima:

```text
OV-id | Escenario | Disparador de aplicabilidad | Sistemas | Datos nuevo/legacy |
Resultado esperado | Unidad(es) asignada(s) | Hito intermedio adicional: si/no
```

- La aplicabilidad se decide por el comportamiento que cambia. Los campos
  `requires_owner_validation: false` o `requires_autocad: false` no crean una exencion.
- Cada escenario conceptual tiene al menos una unidad asignada y cada unidad ejecuta todos los
  escenarios que le aplican. READY-08 verifica la asignacion completa antes del Candidato.
- El Coordinator puede añadir escenarios mediante A-n. Retirar o sustituir un escenario, o retirar
  su ultima asignacion, exige decision explicita del Owner. Reasignar exige A-n.
- Todos los escenarios aplicables, incluidos los de esta guia, se ejecutan sobre el
  `FINAL_CANDIDATE_SHA`. Una validacion intermedia es adicional.
- Una ronda intermedia solo cubre la final si su SHA sigue siendo exactamente
  `FINAL_CANDIDATE_SHA`, conserva proposito y alcance y cumple las condiciones de reutilizacion de
  AGENTS: misma version de AutoCAD y misma biblioteca, sin otro invalidante aplicable.

Antes de entregar el DLL al Owner, el Executor verifica que fue construido desde el Candidato y
registra ambas identidades:

```powershell
$dll = '<worktree>\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll'
[System.Diagnostics.FileVersionInfo]::GetVersionInfo($dll).ProductVersion  # InformationalVersion; debe identificar FINAL_CANDIDATE_SHA
(Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash
```

El registro de entrega incluye `FINAL_CANDIDATE_SHA`, la `InformationalVersion` observada y el
SHA-256 del DLL antes de NETLOAD. Un valor ausente o que no identifica ese Candidato detiene la
entrega; no se completa por nombre de archivo, fecha o igualdad de arbol.

## 8. Duración activa del dueño (métrica EXPERIMENTAL de I-45)

Esta sección **no cambia qué se valida, ni cuánto, ni con qué criterio se aprueba**. No añade ninguna
casilla al checklist de §7 ni ninguna condición a la lista de aprobación de §6, y **no debe añadirlas
nunca**. Es un experimento de proceso de la iniciativa I-45.

> **La ausencia de este dato NO es una validación fallida, ni parcial, ni incompleta.** Es un dato
> experimental ausente. El veredicto funcional —aprobado, rechazado o parcial— se decide por los
> criterios de §6 y por el bloque de evidencia de §7, exactamente como antes de que existiera esta
> sección: **este campo no participa en esa decisión**, y su falta no exime de ningún otro campo. Que
> falte, o que nadie lo preguntara, **no impide que un cambio esté terminado y no bloquea ninguna
> integración**. Una ronda aprobada sin duración declarada está aprobada, sin matices y sin nota al
> pie.

Origen de la métrica: [ADR-0033](../adr/0033-validacion-por-clase-de-evidencia-y-sha-exacto.md) §11.
Ese ADR está en estado `propuesto`, así que **esta sección se sostiene por sí sola** y no delega en él
ninguna de sus salvaguardas. El plan de la iniciativa lo dice en una línea:
[`I-45-plan.md`](../initiatives/I-45-plan.md), gate G4, «No gobierna ningún nivel de validación».

### 8.1 Qué ronda cuenta

Una ronda es **elegible** cuando el dueño **ejecutó realmente una validación manual**: cargó el
candidato en AutoCAD y operó el producto.

**No** son rondas elegibles, aunque terminen en un veredicto:

- revisión de código;
- revisión arquitectónica;
- aprobación de un plan o de un contrato;
- leer capturas o vídeos sin ejecutar el producto;
- esperar un candidato, un build o el CI;
- una pregunta al dueño que no implicó ejecución manual;
- una ronda que el agente propuso y el dueño no llegó a realizar.

### 8.2 La pregunta

En el **mismo turno** en que el dueño entrega el veredicto de una ronda elegible, el agente pregunta,
con este texto:

```
Duración activa aproximada de esta validación: ___ min
```

Una sola vez por ronda. No se insiste, no se reformula para obtener una cifra y no se pregunta por
rondas pasadas.

### 8.3 Qué mide, y qué no

**Incluye** el tiempo **activo** dedicado a: abrir y cargar el candidato; operar AutoCAD; recorrer los
escenarios aplicables; inspeccionar resultados; registrar el veredicto.

**Excluye**: espera de CI; espera de builds; tiempo de agentes; correcciones; pausas e inactividad; y
el tiempo transcurrido entre mensajes.

### 8.4 Solo lo declara el dueño

El único declarante es **el dueño**. El agente puede preguntar, registrar la respuesta literal y
contar cuántas rondas elegibles la tienen.

El agente **no puede** estimar, redondear por su cuenta, deducir ni reconstruir el valor a posteriori.
**Nunca se infiere de marcas de tiempo**, ni de git, ni de Actions, ni del hueco entre dos mensajes.
La latencia entre entregar un candidato y recibir la respuesta **no es** duración activa: I-45 midió
un caso de 2 d 16 h de latencia con cero minutos demostrados de trabajo.

Si el dueño dice «como 12 minutos», se registra `12 min`. Si dice «no sé», la ronda **sigue siendo
elegible** y queda **sin duración**: eso es un dato válido del experimento, no un fallo de nadie.

> La regla de AGENTS.md «la duración de cada suite se mide, no se declara» habla de las **suites
> automatizadas**. Esta métrica es lo contrario por diseño y no la contradice: el tiempo humano
> resultó **estructuralmente inmedible** por reconstrucción, y por eso solo se admite declarado.

### 8.5 Dónde se registra

**Una línea, pegada al veredicto de esa ronda, en el registro vivo de la ronda.** No se crea ningún
archivo, tabla, CSV, base de datos ni panel, y **no** existe un registro central de duraciones.

```
Veredicto (2026-09-02): APROBADA — 8/8 escenarios
Duración activa declarada por el dueño: 12 min
```

El contenedor es el que ya tenga el veredicto de esa ronda, en este orden:

1. **el contrato de la iniciativa** en `docs/initiatives/`, en la sección de esa ronda o de criterio
   de aprobación — es donde vive el patrón reciente, y donde el checklist ya se escribe antes de la
   ronda y recibe el veredicto al terminar;
2. si la iniciativa no tiene contrato, **el cuerpo del commit** que registra el veredicto.

Si el dueño no dio duración, **no se escribe la línea** y no se escribe ninguna otra en su lugar. Una
línea que diga «duración: desconocida» no aporta nada y sugiere una carencia que no existe.

### 8.6 Cuándo se evalúa el experimento, y cuándo se retira

Se evalúa cuando existan **≥ 10 rondas elegibles** repartidas en **≥ 3 iniciativas distintas**.

```
tasa de captura = rondas elegibles con duración explícita / rondas elegibles totales
```

- `tasa de captura ≥ 80 %` → la métrica **puede conservarse**.
- `tasa de captura < 80 %` → la métrica **se retira del proceso**, y esta sección con ella.

Se dice **tasa de captura**, y no «cumplimiento», a propósito: en esta iniciativa «cumplimiento»
nombra la violación de un campo **obligatorio**, y este no lo es. Una ronda sin duración no incumple
nada; solo no aporta el dato.

**De dónde sale el denominador.** Una ronda elegible se identifica por **su veredicto**, en el mismo
contenedor donde ese veredicto vive (§8.5). Ahí se cuenta: las que llevan la línea de duración son el
numerador, y las rondas elegibles con veredicto, el denominador. No hace falta ningún registro
adicional, y por eso no se crea ninguno.

El umbral no se renegocia al llegar. Se retira en vez de sobrevivir como obligación fantasma. Y si al
cerrar I-45 ese corpus **no** se ha alcanzado, el gate de cierre de la iniciativa decide si la sección
sigue abierta o se retira: una métrica que nunca llega a evaluarse es la obligación fantasma que esta
regla existe para evitar.

### 8.7 No se rellena hacia atrás

Las iniciativas anteriores a esta sección quedan con `OwnerActiveDurationMinutes = UNKNOWN`, y así se
quedan. No se reconstruye, no se estima y **no se le pregunta al dueño por rondas pasadas**. Solo
tendría valor un valor explícito que el dueño ya hubiera dado en su momento; a fecha de esta sección
no existe ninguno.
