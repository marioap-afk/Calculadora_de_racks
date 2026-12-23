# RackCad | Paridad funcional por sistema

21 de diciembre de 2026. Auditoría documental de 68 comportamientos en 11 columnas. El [checklist](NEW-SYSTEM-CHECKLIST.md) añade cinco comprobaciones de cierre y catorce controles de arquitectura. Ver [arquitectura y controles adicionales](CAPABILITIES.md).

## Cómo leer la matriz

Los ocho primeros perfiles se revisaron en main `aa6b06bf0`. Push Back se prueba en sus dos modos. PIC corresponde a I-79 L15 `a3ef02fbe`. COL y VIG se revisaron en I-88 `da6f3ca6a`, cuyo primer lote se dirige a Viga. La columna de Columna registra alcance futuro. Las funciones de estas ramas de desarrollo no se atribuyen a producción.

- **F** indica una ausencia identificada en la versión revisada. Antes de implementarla, confirmar que corresponda al objeto.
- **P** indica soporte parcial. Comprobar la limitación de la fila y el informe de su familia.
- **V** requiere inspección adicional o validación en el entorno real. No implica un defecto.
- **S** señala soporte localizado en código. No acredita una prueba manual de esta versión.
- **N** indica que el criterio no aplica al objeto o a su alcance actual.

Los totales orientan la revisión. No equivalen a porcentajes de calidad ni a una lista automática de bugs. Los sistemas compuestos y las piezas independientes tienen alcances diferentes.

## Resumen

<!-- paridad:inicio resumen -->
| Clave | Sistema | Falta | Parcial | Por verificar | Soporte | No aplica |
|---|---|---:|---:|---:|---:|---:|
| SEL | Selectivo | 3 | 20 | 1 | 42 | 2 |
| DIN | Dinámico | 3 | 27 | 1 | 35 | 2 |
| PB1 | Push Back de un sentido | 4 | 23 | 2 | 37 | 2 |
| PB2 | Push Back de dos sentidos | 4 | 26 | 3 | 33 | 2 |
| CAN | Cantilever | 12 | 27 | 1 | 21 | 7 |
| CAM | Cama de rodamiento | 12 | 25 | 1 | 13 | 17 |
| CAB | Cabecera | 14 | 24 | 1 | 20 | 9 |
| MEZ | Mezzanine modulado | 10 | 26 | 2 | 27 | 3 |
| PIC | Torre de picking | 8 | 31 | 4 | 24 | 1 |
| COL | Columna | 0 | 0 | 0 | 0 | 68 |
| VIG | Viga | 18 | 27 | 4 | 11 | 8 |
<!-- paridad:fin resumen -->

## Lectura para decidir el siguiente lote

**Empezar por el recorrido de inserción en Picking y por el resumen del proyecto.** El primero afecta el trabajo diario. El segundo puede omitir sistemas al contar racks. Tratar los demás puntos como alcance pendiente, decisiones de diseño o comprobaciones, según la evidencia.

| Sistema | Qué revisar primero | Prueba de aceptación propuesta |
|---|---|---|
| Torre de picking | V04–V06, V11. Las cinco familias parten marcadas. Se eligen por grupo, con un punto para el conjunto. El selector de detalle de cotas ya existe en L15. | Insertar únicamente la planta 2, la frontal B y un corte concreto. Probar primero cada uno por separado. Confirmar si se requiere colocar cada vista con su propio punto. |
| Torre de picking | P06–P08, T04, T06. Puede aplicar plantillas de cabecera y vincular variables. Falta guardar y reabrir una torre completa en la biblioteca, renombrarla por lote e incluirla en el resumen. | Guardar una torre con expresiones, abrirla como borrador y comprobar identidad, vínculos, BOM, nombre y recuento. |
| Mezzanine modulado | C01–C08. Ya permite elegir plantas. Sus cotas son fijas. P02, M05 y U08 muestran diferencias en variables, partidas calculadas y Actualizar todo. | Cambiar el detalle sin modificar materiales. Probar el mismo dibujo con una torre y un mezzanine para T04 y T06 al reunir ambas versiones. |
| Selectivo | V12 y T02. Verificar la cancelación tras colocar la primera de varias vistas y la entrada por el editor clásico. | Comparar el mensaje con lo que permanece en el dibujo. Mantener diferido cualquier cambio de editor hasta autorización. |
| Dinámico | P06 y V10. Distinguir aplicar una plantilla de cabecera, crear una configuración completa y filtrar vistas faltantes. | Partir de un rack con una vista existente, agregar otra y comprobar duplicados. |
| Push Back de un sentido | M08. Comprobar la identidad de las camas de igual longitud y distinto BFR. | Dos camas materialmente distintas se distinguen sin perder las cantidades. Contrastar con H210. |
| Push Back de dos sentidos | P08, M05 y M09. Verificar la biblioteca y la salida de ambos lados con datos distintos. | Guardar y reabrir con lados A y B diferentes. Comparar las partidas y las copias en Excel. |
| Cantilever | C01–C07 y P06. Definir la acotación de niveles y qué configuración merece una plantilla. | Diferenciar las cotas del dibujo de los valores numéricos del editor. |
| Cama de rodamiento | T03 y P06. Comprobar el nombre al duplicar y la reutilización de configuraciones. | Revisar tanto el nombre en la lista como el del diseño al reabrir. No exigir vistas de un rack completo a una pieza. |
| Cabecera | P06–P08. Distinguir guardar como plantilla de abrir un diseño de la biblioteca en la propia ventana. | Probar cabecera formada y estructural por separado. Conservar las restricciones de cada variante. |
| Viga | U08, P02, T04 y T06. Verificar la cobertura de herramientas compartidas. La pieza ya cuenta con plantillas propias. | Repetir la selección de extremos y el cambio de dibujo después de los ajustes de I-88. |
| Columna | I-88 comenzó por Viga. La página de Columna queda fuera del corte evaluado. | Aplicar la checklist cuando tenga un editor. No contabilizar su ausencia como decenas de defectos. |

### Tres comprobaciones antes de ampliar sistemas

1. **Resumen del proyecto.** En ProjectPopulation y las pruebas del resumen, verificar un DWG mixto con un elemento de cada sistema. Comprobar la diferencia entre tipo desconocido, métrica no disponible y exclusión intencional. Decidir explícitamente si una pieza independiente cuenta como rack (T06 y X01).
2. **Cancelación del lote común (V12).** I-90 corrigió el aviso. Cancelar después de colocar una vista conserva lo ya insertado. El lote no se revierte en conjunto.
3. **Ramas concurrentes.** Antes de combinar I-79 e I-88 verificar registros de tipos, enumeraciones, lectura de JSON, nombres y censos de pruebas en un mismo árbol. No deducir compatibilidad conjunta de dos ramas revisadas por separado (X02, X04, X06 y X12).

### Qué significa «piezas recicladas»

El control M01 cubre reutilizar componentes, definiciones y catálogos existentes. M02 y M03 se interpretaron como **procedencia física nueva o reciclada**, con efectos en el BOM y en la copia. No se encontró ese atributo transversal en los modelos revisados. Es una interpretación pendiente de confirmar, no una regresión atribuida a Picking. Si se trata de reaprovechar piezas de un diseño previo, probar también copia, plantilla y biblioteca (P06–P09).

### Actualización de la rama I-88

El análisis exhaustivo corresponde a da6f3ca6a. Se revisó adicionalmente la diferencia hasta 2e3346805, incluidos 5c2c49bd0 y 2e3346805. Cambiaron la orientación de perfiles, validaciones de piezas, separación de partidas del BOM y comportamiento de plantillas, deshacer y cambio de dibujo. Usar la revisión nueva para comprobar M08, U07, U09 y P07. Las pruebas añadidas incluyen ATemplateOfAnotherDrawingDoesNotReachTheBeamsOfThisOne y AChangeOfTheDrawingIsSaidAndReadAgain. No se ejecutaron. La matriz conserva el corte original para comparación.

### Vigencia de los cortes revisados (22 de diciembre de 2026)

La auditoría conserva sus SHA. Comprobación posterior, sin repetir el análisis:

- **Base inicial de main** en `aa6b06bf0`. Solo las ocho primeras columnas describen producción.
- **I-79 L15** (torre de picking) sigue en `a3ef02fbe`, el corte revisado. No está en main.
- **I-88** (columnas y vigas) tiene su Candidato en `c868e6a9c`, que contiene `da6f3ca6a` y `2e3346805`. Después de `2e3346805` solo cambian pruebas y el nombre accesible de la caja de la plantilla de viga. La columna VIG no cambia. No está en main.
- **I-90 integrada.** Las filas V02, V03, V10, V11 y V12 incorporan el [candidato validado](automation/evidence/I-90-evidence.md) `ab9faf3aa`. Los prototipos externos no cuentan como soporte.

## Qué revisar por sistema

Las claves remiten a la tabla de criterios. Los casos por verificar se mantienen separados de las carencias comprobadas.

<!-- paridad:inicio por-sistema -->
### Selectivo

- **Falta**. M02, M03, T09.
- **Parcial**. V06, V12, V13, V14, U02, U03, U04, U07, U08, U09, U10, P04, P09, M04, M08, T02, T05, T06, T08, T10.
- **Por verificar**. C09.

### Dinámico

- **Falta**. M02, M03, T09.
- **Parcial**. V06, V12, V13, V14, V15, U01, U02, U03, U04, U06, U07, U08, U09, U10, P04, P06, P07, P09, M04, M06, M08, T01, T02, T05, T06, T08, T10.
- **Por verificar**. C09.

### Push Back de un sentido

- **Falta**. M02, M03, M08, T09.
- **Parcial**. V06, V12, V13, V14, V15, U02, U04, U06, U07, U08, U09, U10, P04, P06, P07, P09, M04, M06, T02, T05, T06, T08, T10.
- **Por verificar**. C09, U03.

### Push Back de dos sentidos

- **Falta**. M02, M03, M08, T09.
- **Parcial**. V06, V12, V13, V14, V15, U02, U04, U06, U07, U08, U09, U10, P04, P06, P07, P09, P10, M04, M05, M06, M09, T02, T05, T06, T08, T10.
- **Por verificar**. C09, U03, P08.

### Cantilever

- **Falta**. C01, C02, C03, C04, C05, C06, C07, C08, C10, P06, M02, M03.
- **Parcial**. V06, V12, V13, V14, V15, U01, U02, U04, U05, U06, U07, U08, U09, U10, P04, P09, M04, M06, M07, M08, M10, T02, T05, T06, T08, T09, T10.
- **Por verificar**. U03.

### Cama de rodamiento

- **Falta**. C01, C02, C03, C04, C05, C06, C07, C08, C10, P06, M02, M03.
- **Parcial**. V11, V12, V13, V14, V15, V16, U02, U04, U05, U06, U07, U08, U09, U10, P04, P09, M04, M06, M08, M10, T01, T02, T06, T08, T10.
- **Por verificar**. U03.

### Cabecera

- **Falta**. C01, C02, C03, C04, C05, C06, C07, C08, C10, P06, P08, M02, M03, T09.
- **Parcial**. V12, V13, V14, V15, U02, U04, U05, U06, U07, U08, U09, U10, P04, P09, M04, M06, M07, M08, M10, T02, T05, T06, T08, T10.
- **Por verificar**. U03.

### Mezzanine modulado

- **Falta**. U08, P02, P04, P08, M02, M03, M05, T04, T06, T09.
- **Parcial**. V11, V13, V14, V15, U02, U04, U05, U06, U07, U09, U10, P01, P03, P06, P07, P09, P10, M04, M06, M07, M08, M09, T02, T03, T08, T10.
- **Por verificar**. C09, U03.

### Torre de picking

- **Falta**. V04, V05, P08, M02, M03, T04, T06, T09.
- **Parcial**. C04, C10, C11, V02, V06, V11, V13, V14, V15, V16, U02, U04, U05, U06, U07, U08, U09, U10, P04, P06, P07, P09, M04, M06, M07, M08, M09, T01, T03, T08, T10.
- **Por verificar**. C09, U03, M10, T07.

### Columna


### Viga

- **Falta**. C01, C02, C03, C04, C05, C06, C07, C08, C10, U08, P02, P04, M02, M03, M05, T04, T06, T09.
- **Parcial**. V02, V11, V12, V13, V14, V15, U02, U04, U05, U06, U07, U09, U10, P01, P03, P07, P09, P10, M04, M06, M07, M08, M09, T02, T03, T08, T10.
- **Por verificar**. V10, U03, M10, T07.
<!-- paridad:fin por-sistema -->

## Criterios y evidencia

[A. Vistas y cotas](paridad/A.md) · [B. Edición y plantillas](paridad/B.md) · [C. Materiales y comandos](paridad/C.md) · [Índice de propiedades](paridad/CAMPOS.md)

<!-- paridad:inicio criterios -->
### Cotas

| Clave | Criterio | SEL | DIN | PB1 | PB2 | CAN | CAM | CAB | MEZ | PIC | COL | VIG |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C01 | Reconocer el detalle predeterminado al crear. | S | S | S | S | F | F | F | S | S | N | F |
| C02 | Quitar todas las cotas sin borrar entidades a mano. | S | S | S | S | F | F | F | S | S | N | F |
| C03 | Elegir el detalle máximo y comprobar qué medidas añade. | S | S | S | S | F | F | F | S | S | N | F |
| C04 | Volver a estándar y comprobar que no queden cotas anteriores. | S | S | S | S | F | F | F | S | P | N | F |
| C05 | Encender y apagar cotas frontales. | S | S | S | S | F | F | F | S | S | N | F |
| C06 | Encender y apagar cotas laterales o de corte. | S | S | S | S | F | F | F | S | S | N | F |
| C07 | Encender y apagar cotas de planta. | S | S | S | S | F | F | F | S | S | N | F |
| C08 | Comprobar qué controles son globales, por familia o por vista individual. | S | S | S | S | F | F | F | S | S | N | F |
| C09 | Revisar unidades, redondeo, textos, nombres, niveles y solapes en casos extremos. | V | V | V | V | N | N | N | V | V | N | N |
| C10 | Modificar después de insertar y verificar las vistas ya colocadas y las futuras. | S | S | S | S | F | F | F | S | P | N | F |
| C11 | Guardar, reabrir y duplicar conservando los ajustes. | S | S | S | S | N | N | N | S | P | N | N |
| C12 | Abrir un dibujo anterior sin campos de cotas y verificar su valor predeterminado. | S | S | S | S | N | N | N | S | S | N | N |

| Clave | Diferencias y alcance | Evidencia de código |
|---|---|---|
| C01 | SEL, DIN y PB crean con Ninguna (valor del dominio) y el combo Cotas lo muestra. PIC (a3ef02fbe, sin integrar) crea con Estándar: diferencia de valor predeterminado sin decidir. MEZ (I-91) crea con Estándar, como PIC, y la lista Cotas de su pestaña Mezzanine lo muestra. CAN, CAM, CAB y VIG no emiten cotas en el dibujo. COL no existe en ninguna base revisada. | src/RackCad.Domain/Systems/Selective/SelectiveRackSystem.cs Dimensions=None; src/RackCad.Domain/Systems/Dynamic/DynamicRackSystem.cs Dimensions=None; src/RackCad.Application/Systems/PushBack/PushBackEditableState.cs constructor Dimensions=None; src/RackCad.UI/VentanaRackCad/SelectiveEditorViewModel.cs DimensionDetails; a3ef02fbe src/RackCad.Application/Persistence/PickTowerDocument.cs ToDomain Standard; src/RackCad.Application/Systems/Mezzanine/MezzanineViews.cs Sheet.Measure; src/RackCad.UI/VentanaRackCad/CantileverEditorView.xaml texto cotas de nivel en otra entrega; da6f3ca6a docs/initiatives/I-88-columnas-y-vigas.md página Columna diferida; src/RackCad.Domain/Systems/Mezzanine/MezzanineRack.cs Dimensions=Standard; src/RackCad.UI/VentanaRackCad/MezzaninePageViewModel.Tabs.cs DimensionLevels |
| C02 | Ninguna gana siempre en DimensionViewPolicy.EffectiveDetail y Actualizar redibuja en sitio. MEZ (I-91) aplica la misma regla en MezzanineViews.DetailOf. PIC en a3ef02fbe con la misma regla. Resultado gráfico sin duplicados se confirma en AutoCAD. | src/RackCad.Application/Systems/Shared/DimensionViewPolicy.cs EffectiveDetail; tests/RackCad.Tests/DimensionViewsNoneWinsTests.cs; tests/RackCad.Tests/PushBackDimensionViewsTests.cs T08; a3ef02fbe src/RackCad.Application/Systems/PickTower/PickTowerViews.cs DetailOf; tests/RackCad.Tests/Mezzanine/MezzanineDimensionsTests.cs NoneDrawsNoDimensionAndTheRestOfTheViewsStays FromDetailedToNoneAndBackToStandardIsTheReference |
| C03 | Detallado agrega elevaciones por nivel y cada tramo o frente según el emisor de cada sistema. PB1 y PB2 reciben las cotas por lado después de quitar las de la estructura compartida. PIC Detallado agrega cada frente, módulo y elevación de nivel. MEZ Detallado agrega la elevación de cada piso desde el suelo, a partir del Piso 2, en frontales, cortes y laterales; en las plantas es igual a Estándar. | src/RackCad.Application/Systems/Selective/SelectiveDimensions.cs AddFrontal AddLateralCorte AddPlanta; src/RackCad.Application/Systems/Dynamic/DynamicViewDecorations.cs; src/RackCad.Application/Systems/PushBack/PushBackSystemLateralBuilder.cs WithoutDecorations; a3ef02fbe src/RackCad.UI/VentanaRackCad/PickTowerPageViewModel.Dimensions.cs DimensionsHint; tests/RackCad.Tests/SelectiveDimensionsTests.cs; tests/RackCad.Tests/Mezzanine/MezzanineDimensionsTests.cs DetailedAddsTheElevationOfEachFloorFromTheSecondInTheElevations |
| C04 | El redibujo en sitio redefine el bloque y registra el bloque anónimo de cada cota para purgarlo. Hallazgo H3 de ideas-futuras: la inserción cancelada y EraseViewBlocks no purgan esos bloques anónimos, sin efecto visible verificado. PIC P: redibujo en sitio en la rama, sin prueba de purga localizada. MEZ: MezzanineWriter redefine cada vista y purga después del commit; la prueba sin pantalla de I-91 cuenta un bloque anónimo por cota tras cada cambio. | src/RackCad.Plugin/Drawing/LateralHeaderDrawer.cs AppendDimension DimBlockId; docs/ideas-futuras.md H3; tests/RackCad.Tests/DimensionViewsRestampTests.cs; a3ef02fbe src/RackCad.Plugin/Drawing/PickTower/PickTowerUpdateService.cs; src/RackCad.Plugin/Drawing/Mezzanine/MezzanineWriter.cs PurgeAfterCommit; docs/automation/evidence/I-91-evidence.md |
| C05 | Casilla Mostrar cotas en la frontal. SEL: frontales de cada fondo. DIN: salida y entrada. PB: cortes frontales entrada o salida y posterior de cada lado. PIC: frontales de los lados A y B. MEZ: casilla Frontales, la frontal de cada cara de cada línea. | src/RackCad.Domain/Systems/Shared/DimensionViewVisibility.cs Frontal; src/RackCad.UI/VentanaRackCad/SelectiveEditorView.xaml Mostrar cotas en la frontal; src/RackCad.UI/VentanaRackCad/DynamicEditorView.xaml; src/RackCad.UI/VentanaRackCad/PushBackEditorView.xaml; a3ef02fbe src/RackCad.UI/VentanaRackCad/PickTowerPageView.xaml TowerDimensionsFrontal; tests/RackCad.Tests/SelectiveDimensionViewsTests.cs; src/RackCad.UI/VentanaRackCad/MezzaninePageViewModel.Tabs.cs DimensionsIn; tests/RackCad.Tests/Mezzanine/MezzanineDimensionsTests.cs AFamilyTurnedOffDrawsNoneAndTheOthersStay |
| C06 | El bit Lateral cubre el lateral entero y todos sus cortes por poste. PIC lo llama Cotas en los cortes. No hay control por corte individual. MEZ: casilla Cortes y laterales, los cortes por celda y el lateral de cada línea. | src/RackCad.Application/Systems/Shared/DimensionViewPolicy.cs DimensionViewKind.Lateral; src/RackCad.Application/Systems/Selective/SelectiveLateralBuilder.cs AddLateralCorte; tests/RackCad.Tests/DynamicDimensionViewsTests.cs; a3ef02fbe src/RackCad.UI/VentanaRackCad/PickTowerPageView.xaml TowerDimensionsLateral; src/RackCad.Application/Systems/Mezzanine/MezzanineViews.cs FamilyOf; tests/RackCad.Tests/Mezzanine/MezzanineDimensionsTests.cs TheFamiliesAreTheRealViewsOfTheMezzanine |
| C07 | Bit Planta. PIC aplica la casilla a todas las plantas de nivel a la vez. MEZ: casilla Plantas, la planta general, la de cada piso y la de cada línea. | src/RackCad.Application/Systems/Selective/SelectivePlantaBuilder.cs AddPlanta; src/RackCad.Application/Systems/Dynamic/DynamicViewDecorations.cs Planta; a3ef02fbe src/RackCad.UI/VentanaRackCad/PickTowerPageView.xaml TowerDimensionsPlanta; tests/RackCad.Tests/Mezzanine/MezzanineDimensionsTests.cs AFamilyTurnedOffDrawsNoneAndTheOthersStay |
| C08 | Nivel de detalle y estilo globales del rack. Visibilidad por familia de vista (frontal, lateral y planta), según ADR-0035. Ningún sistema tiene control por vista individual ni por instancia insertada: está decidido en ADR-0035, no es un olvido. MEZ (I-91) sigue la misma regla: un nivel para todo el mezzanine y una casilla por familia. | src/RackCad.Domain/Systems/Shared/DimensionViewVisibility.cs comentario I-50 ADR-0035; tests/RackCad.Tests/SelectiveDimensionViewsAuthorityTests.cs; tests/RackCad.Tests/DimensionViewsCopySitesTests.cs; src/RackCad.Application/Systems/Mezzanine/MezzanineViews.cs FamilyOf DetailOf |
| C09 | Unidades, redondeo, textos y solapes en casos extremos solo se juzgan sobre el dibujo. N donde el sistema no dibuja cotas. VIG tiene cotas solo en la vista previa de la página, no en el dibujo. | src/RackCad.Plugin/Drawing/LateralHeaderDrawer.cs RotatedDimension; src/RackCad.Application/ProjectVariables/DrawingDimensionStyles.cs; tests/RackCad.Tests/LinkedDimensionStyleTests.cs; da6f3ca6a src/RackCad.UI/VentanaRackCad/SteelBeamPictures.cs SteelBeamLooks.Dimension |
| C10 | Actualizar reescribe el diseño en todas las vistas con el mismo GUID y las futuras se preparan del mismo diseño. PIC P: PickTowerUpdateService redibuja cada vista, sin prueba específica de cotas localizada. MEZ: Actualizar redibuja en su sitio todas las vistas con el diseño nuevo, e Insertar vista usa el mismo. | src/RackCad.Plugin/RackSelectivoCommands.cs ApplySelectiveEdit; tests/RackCad.Tests/RackSiblingRedrawTests.cs; tests/RackCad.Tests/DimensionViewsRestampTests.cs; tests/RackCad.UI.Tests/SelectiveDimensionViewsWindowTests.cs; a3ef02fbe src/RackCad.Plugin/Drawing/PickTower/PickTowerUpdateService.cs; src/RackCad.Plugin/Drawing/Mezzanine/MezzanineWriter.cs; tests/RackCad.UI.Tests/Workspace/RackCadMezzaninePageTests.cs UpdateAndInsertHandTheDimensionsOfThePage |
| C11 | Persistencia con campos nullable y pruebas de ida y vuelta. RACKDUPLICAR clona la definición con su envolvente. PIC P: escribe Dimensions solo si no es Estándar y DimensionViews tal cual, sin prueba de duplicado localizada. N donde no hay ajustes de cotas que conservar. MEZ escribe Dimensions solo si no es Estándar y DimensionViews tal cual; la copia de RACKDUPLICAR conserva los dos (MezzanineDesign.Renamed). | src/RackCad.Application/Persistence/SelectivePalletDesignDocument.cs Dimensions DimensionViews; src/RackCad.Application/Persistence/DynamicRackSystemDocument.cs; tests/RackCad.Tests/SelectiveDimensionViewsDocumentTests.cs; tests/RackCad.Tests/DynamicDimensionViewsDocumentTests.cs; src/RackCad.Plugin/RackDuplicarCommands.cs RackCloner.CloneDefinition; a3ef02fbe src/RackCad.Application/Persistence/PickTowerDocument.cs; src/RackCad.Application/Persistence/MezzanineDocument.cs Dimensions DimensionViews; tests/RackCad.Tests/Mezzanine/MezzanineDimensionsTests.cs TheDimensionsAreSavedAndReadBack AnIndependentCopyKeepsTheDimensions |
| C12 | Si el documento antiguo no trae el campo, SEL, DIN y PB lo leen como Ninguna y sin política: se dibuja en todas las vistas, como el legacy. PIC lo lee como Estándar: es la mayor diferencia de valor predeterminado entre sistemas. MEZ lo lee como Estándar con todas las familias, como PIC: dibuja las mismas cotas que antes. | src/RackCad.Application/Persistence/SelectivePalletDesignDocument.cs ToDimensionDetail; src/RackCad.Application/Persistence/DynamicRackSystemDocument.cs ValidDimensions; tests/RackCad.Tests/DimensionViewsLegacyJsonTests.cs; a3ef02fbe src/RackCad.Application/Persistence/PickTowerDocument.cs Dimensions null Standard; tests/RackCad.Tests/Mezzanine/MezzanineDimensionsTests.cs OneSavedBeforeTheDimensionsIsInStandardWithEveryFamily TheDimensionsOfBeforeAreTheReference |

### Inserción de vistas

| Clave | Criterio | SEL | DIN | PB1 | PB2 | CAN | CAM | CAB | MEZ | PIC | COL | VIG |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| V01 | Comparar Insertar en el dibujo con Insertar vista en un rack existente. | S | S | S | S | S | N | S | S | S | N | S |
| V02 | Identificar las vistas preseleccionadas y la cantidad antes de confirmar. | S | S | S | S | S | N | S | S | P | N | P |
| V03 | Desactivar todos los grupos salvo uno y comprobar el resultado. | S | S | S | S | S | N | S | S | S | N | S |
| V04 | Elegir una planta concreta por nivel cuando corresponda. | N | N | N | N | N | N | N | S | F | N | N |
| V05 | Elegir solo una cara o lado. | S | S | S | S | N | N | N | S | F | N | S |
| V06 | Elegir un corte concreto e identificar los frentes equivalentes. | P | P | P | P | P | N | N | S | P | N | N |
| V07 | Incluir o excluir tablas y despieces independientemente de la geometría. | N | N | N | N | N | N | N | N | S | N | N |
| V08 | No permitir una inserción vacía. Explicar por qué está deshabilitada. | S | S | S | S | S | N | S | S | S | N | S |
| V09 | Añadir otra vista sin crear otro rack. | S | S | S | S | S | N | S | S | S | N | S |
| V10 | Insertar solo faltantes sin duplicar las existentes. | S | S | S | S | S | N | S | S | S | N | V |
| V11 | Comprobar orden, punto, separación, escala y posibilidad de colocar cada vista por separado. | S | S | S | S | S | P | S | P | P | N | P |
| V12 | Cancelar antes de colocar y durante la colocación. No dejar residuos. | P | P | P | P | P | P | P | S | S | N | P |
| V13 | Deshacer la operación completa y rehacerla. | P | P | P | P | P | P | P | P | P | N | P |
| V14 | Guardar y reabrir. Comprobar asociación, posición y cantidades. | P | P | P | P | P | P | P | P | P | N | P |
| V15 | Mover o borrar una vista y actualizar el rack sin regenerar vistas descartadas por sorpresa. | S | P | P | P | P | P | P | P | P | N | P |
| V16 | Distinguir entre guardar cambios del borrador e insertar vistas nuevas. | S | S | S | S | S | P | S | S | P | N | S |

| Clave | Diferencias y alcance | Evidencia de código |
|---|---|---|
| V01 | SEL, DIN, PB, CAN y CAB comparten el panel Insertar vista: rack nuevo con la primera vista de cada grupo, rack del dibujo vacío. MEZ, PIC y VIG usan su propia página, con un comportamiento equivalente. CAM es de una sola vista por diseño: RackViewExposure solo permite CreateFirst. VIG en da6f3ca6a, sin integrar. | src/RackCad.UI/VentanaRackCad/RackViewInsertPanelViewModel.cs; src/RackCad.Application/VentanaRackCad/RackViewInsertChoice.cs SeedFirstOfEachGroup; src/RackCad.Application/Views/Policy/RackViewExposure.cs; src/RackCad.UI/VentanaRackCad/MezzaninePageViewModel.Rack.cs ViewsChanged; a3ef02fbe src/RackCad.UI/VentanaRackCad/PickTowerPageViewModel.Tower.cs; da6f3ca6a src/RackCad.UI/VentanaRackCad/SteelBeamPageViewModel.cs |
| V02 | Panel: casillas numeradas con su puesto en el orden, Orden de colocación y botón Insertar con N vistas. MEZ: preselecciona todas las plantas y el primer corte, con resumen y total visible. PIC: cinco grupos activados, sin total de bloques. VIG: preselecciona Frontal, Planta y Lateral izquierda, sin total. | src/RackCad.UI/VentanaRackCad/RackViewInsertPanelViewModel.cs InsertLabel NumberText; src/RackCad.Application/Systems/Mezzanine/MezzanineViews.cs DefaultKeys; a3ef02fbe src/RackCad.UI/VentanaRackCad/PickTowerPageViewModel.Tower.cs _includeSections; da6f3ca6a src/RackCad.UI/VentanaRackCad/SteelBeamPageViewModel.Beam.cs ChosenViews; tests/RackCad.Tests/Workspace/RackViewInsertChoiceTests.cs; docs/automation/evidence/I-90-evidence.md |
| V03 | El panel permite seleccionar todas o ninguna globalmente y por grupo, además de las vistas individuales. MEZ añade Todas las plantas a sus marcadores. PIC mantiene la selección por grupo. | src/RackCad.Application/VentanaRackCad/RackViewInsertChoice.cs Toggle MarkAllCuts UnmarkAllCuts; src/RackCad.UI/VentanaRackCad/MezzaninePageViewModel.Rack.cs ViewMarks; a3ef02fbe src/RackCad.Application/Systems/PickTower/PickTowerViews.cs PickTowerViewSet; docs/automation/evidence/I-90-evidence.md |
| V04 | Solo MEZ y PIC tienen planta por nivel. MEZ ofrece la planta del piso 0 y de cada piso por separado. PIC solo ofrece el grupo Planta de cada nivel: no se puede pedir solo el nivel 2. Los demás sistemas tienen una sola planta (dirección Whole). | src/RackCad.Application/Views/Policy/RackViewExposure.cs Planta Whole; src/RackCad.UI/VentanaRackCad/MezzaninePageViewModel.Rack.cs plans; a3ef02fbe src/RackCad.UI/VentanaRackCad/PickTowerPageView.xaml TowerIncludePlans |
| V05 | SEL: lado izquierdo y derecho de cada fondo. DIN: salida y entrada. PB1: entrada o salida y posterior del lado A. PB2: las mismas del lado B. MEZ: cara de arriba y de abajo de cada línea. VIG: lateral izquierda y derecha. PIC: las frontales de A y B van juntas. CAN y CAB tienen una sola frontal o lateral. | src/RackCad.Application/VentanaRackCad/SelectiveDoorInsertion.cs ViewOptions; src/RackCad.UI/VentanaRackCad/RackCadModalDialogs.cs DynamicViewOptions; src/RackCad.UI/VentanaRackCad/PushBackEditorViewModel.Ins.cs InsertOptions IsTwoSided; a3ef02fbe src/RackCad.UI/VentanaRackCad/PickTowerPageView.xaml TowerIncludeFaces; da6f3ca6a src/RackCad.Application/Systems/SteelBeams/SteelBeamViews.cs SteelBeamViewKind |
| V06 | Panel: se elige un corte concreto por poste o por estación, pero no se agrupan ni se señalan los postes de corte idéntico. MEZ: Solo los cortes distintos y el texto igual en la celda tal. PIC: identifica los grupos de frentes iguales con CutsText, pero no deja elegir un solo corte. | src/RackCad.Application/Systems/Selective/SelectiveLateralBuilder.cs Cortes; src/RackCad.Application/VentanaRackCad/RackViewInsertChoice.cs IsIndexedCut; src/RackCad.UI/VentanaRackCad/MezzaninePageViewModel.Rack.cs CutText; a3ef02fbe src/RackCad.UI/VentanaRackCad/PickTowerPageViewModel.Tower.cs CutsText |
| V07 | Entre los perfiles revisados solo PIC (a3ef02fbe) inserta tablas en el dibujo: la de posiciones y la de piezas de la estructura, cada una en su grupo independiente. Los demás sacan el BOM por ventana o Excel, no como tabla del dibujo. | a3ef02fbe src/RackCad.Application/Systems/PickTower/PickTowerViews.cs PickTowerViewKind Positions Structure; src/RackCad.UI/RackBomWindow.xaml |
| V08 | Panel: CanInsert exige una vista y ningún motivo de bloqueo, y el botón dice Elige al menos una vista. MEZ y VIG: CanInsert y NoViewsText. PIC: CanInsert, InsertReason y NoViewsText. CAM no tiene elección. | src/RackCad.UI/VentanaRackCad/RackViewInsertPanelViewModel.cs CanInsert Reason; src/RackCad.UI/VentanaRackCad/MezzaninePageViewModel.cs InsertRefusal; src/RackCad.Application/VentanaRackCad/MezzanineDoor.cs NoViewsText; a3ef02fbe src/RackCad.Application/VentanaRackCad/PickTowerDoor.cs RefusalOf; da6f3ca6a src/RackCad.UI/VentanaRackCad/SteelBeamPageViewModel.cs InsertRefusal |
| V09 | La vista hermana se enlaza con el mismo GUID. CAM no la ofrece por decisión de producto: el lote rechaza FLOW_BED_BATCH_UNSUPPORTED. | src/RackCad.Application/Views/Insertion/RackSiblingInsertRun.cs; src/RackCad.Application/Views/Batch/RackViewBatchPlan.cs FLOW_BED_MULTI_VIEW_REJECTED; tests/RackCad.Tests/RackSiblingInsertRunTests.cs; src/RackCad.Application/VentanaRackCad/MezzanineDoor.cs MezzanineWriteRequest |
| V10 | El panel usa las direcciones de la última lectura válida. Ante datos dudosos o una lista desactualizada se desactiva el filtro. MEZ compara la clave exacta al escribir. PIC reconoce un corte por grupo. VIG sigue por verificar en su rama. | src/RackCad.Application/Workspace/BrowserRackSummaries.cs; src/RackCad.UI/VentanaRackCad/RackListViewModel.Views.cs; src/RackCad.UI/VentanaRackCad/RackViewInsertPanelViewModel.cs CanOnlyMissing; src/RackCad.Application/VentanaRackCad/MezzanineDoor.cs Insert Distinct Has; a3ef02fbe src/RackCad.Application/VentanaRackCad/PickTowerDoor.cs KeysOf OnlyMissing; da6f3ca6a src/RackCad.Application/VentanaRackCad/SteelBeamDoor.cs ViewsOf; docs/automation/evidence/I-90-evidence.md |
| V11 | Panel con orden editable y colocación manual por defecto o automática en fila hacia +X mundial. Separación de 120 unidades. Respeta vistas RackCad medibles y vuelve a manual si falla la lectura. La escala depende del diseño. MEZ y PIC usan un punto. VIG admite dos para el largo. | src/RackCad.Application/Views/Placement/RackViewRowLayout.cs; src/RackCad.Plugin/Views/RackViewRowPlacer.cs; src/RackCad.Application/VentanaRackCad/RackViewInsertChoice.cs MoveUp MoveDown; src/RackCad.Plugin/Views/RackViewBatchDriver.cs Place; src/RackCad.Application/Views/Placement/RackJigPrompt.cs; src/RackCad.Plugin/RackMezzanineCommands.cs Written GetPoint; a3ef02fbe src/RackCad.Plugin/Drawing/PickTower/PickTowerMaterializer.cs; da6f3ca6a src/RackCad.Plugin/RackVigaCommands.cs GetPoint; docs/automation/evidence/I-90-evidence.md |
| V12 | El aviso y el resultado indican qué vistas se conservan al cancelar. El panel sigue parcial para el criterio de cancelación sin residuos porque no revierte el lote completo ni la actualización previa. MEZ y PIC piden el punto antes de escribir. VIG requiere verificar el segundo punto. | src/RackCad.Application/Views/Batch/RackViewBatchPlan.cs RackViewBatchOutcome; src/RackCad.UI/VentanaRackCad/RackViewInsertPanelViewModel.cs CancelNote; src/RackCad.Plugin/RackSelectivoCommands.cs InsertSelectiveViews PlacedCount; tests/RackCad.Tests/RackViewBatchPlanTests.cs; src/RackCad.Plugin/RackMezzanineCommands.cs Written; docs/automation/evidence/I-90-evidence.md |
| V13 | Cada inserción corre dentro de un solo CommandMethod sin NoUndoMarker. MEZ, PIC y VIG lo documentan como una transacción y un U. Deshacer y rehacer completos solo se confirman en AutoCAD. | src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorCommands.cs RACKSELECTIVOINSERTAR; src/RackCad.Plugin/Drawing/Mezzanine/MezzanineWriter.cs; a3ef02fbe src/RackCad.Plugin/Drawing/PickTower/PickTowerMaterializer.cs; da6f3ca6a src/RackCad.Application/VentanaRackCad/SteelBeamDoor.cs |
| V14 | La asociación se hace por GUID en el Xrecord de la envolvente. Posición y cantidades después de reabrir solo se confirman en AutoCAD. | src/RackCad.Application/Persistence/RackEmbedDocument.cs; src/RackCad.Plugin/RackCommandSupport.cs FindRackBlocks; tests/RackCad.Tests/Workspace/RackSiblingDesignsTests.cs |
| V15 | SEL: Actualizar redibuja en sitio las vistas con el mismo GUID, sin tocar sus referencias, y solo borra las que el borrador perdió. Una vista borrada a mano no vuelve. Los demás siguen el mismo patrón en sitio sin prueba equivalente localizada. | src/RackCad.Plugin/RackSelectivoCommands.cs ApplySelectiveEdit; tests/RackCad.Tests/RackSiblingRedrawTests.cs; src/RackCad.Plugin/Drawing/Mezzanine/MezzanineWriter.cs; a3ef02fbe src/RackCad.Plugin/Drawing/PickTower/PickTowerUpdateService.cs |
| V16 | Actualizar e Insertar vista son botones distintos. Insertar escribe antes el borrador en las vistas existentes y la nota del panel lo dice (decisión 10 del Dinámico). CAM solo inserta como rack nuevo. PIC sin revisión detallada de su texto. | src/RackCad.UI/VentanaRackCad/RackViewInsertPanelViewModel.cs Note; src/RackCad.Plugin/VentanaRackCad/RackCadRackDoorCommands.cs InsertSelectiveViews; src/RackCad.Plugin/RackMezzanineCommands.cs RACKMEZZANINEINSERTAR RACKMEZZANINEAPLICAR; da6f3ca6a src/RackCad.Application/VentanaRackCad/SteelBeamDoor.cs |

### Interfaz

| Clave | Criterio | SEL | DIN | PB1 | PB2 | CAN | CAM | CAB | MEZ | PIC | COL | VIG |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| U01 | Crear y editar en la paleta sin bloquear AutoCAD. | S | P | S | S | P | S | S | S | S | N | S |
| U02 | Localizar por nombre, filtro y selección desde el dibujo. | P | P | P | P | P | P | P | P | P | N | P |
| U03 | Comparar orden, nombres, ayudas y valores predeterminados con el editor de referencia. | P | P | V | V | V | V | V | V | V | N | V |
| U04 | Comprobar estados habilitado, deshabilitado y motivo de bloqueo. | P | P | P | P | P | P | P | P | P | N | P |
| U05 | Editar valores globales y excepciones por frente, nivel, fondo y lado. | S | S | S | S | P | P | P | P | P | N | P |
| U06 | Restablecer automático o herencia donde corresponda. | S | P | P | P | P | P | P | P | P | N | P |
| U07 | Actualizar, descartar y cancelar sin perder cambios ajenos. | P | P | P | P | P | P | P | P | P | N | P |
| U08 | Probar Actualizar todo con un borrador inválido y después con todos válidos. | P | P | P | P | P | P | P | F | P | N | F |
| U09 | Cambiar de dibujo y volver sin mezclar borradores. | P | P | P | P | P | P | P | P | P | N | P |
| U10 | Revisar desplazamiento, foco, teclado y nombres accesibles en paleta estrecha. | P | P | P | P | P | P | P | P | P | N | P |

| Clave | Diferencias y alcance | Evidencia de código |
|---|---|---|
| U01 | Paleta no modal en los sistemas de la ventana; IRackCadModalPort se asigna pero ningún editor lo llama en aa6b06bf0. DIN parcial: las cabeceras de los módulos («Editar cabecera…», «Copiar a otros módulos…») siguen solo en el clásico. CAN parcial: la pieza suelta sigue en los configuradores clásicos (RCT, CT5-08). PIC solo en a3ef02fbe y VIG solo en da6f3ca6a, sin integrar. COL: no hay módulo en ningún SHA revisado (I-88 D-08 y D-10, vigas primero) | src/RackCad.Plugin/Workspace/WorkspacePaletteHost.cs PaletteSet; src/RackCad.UI/VentanaRackCad/RackCadModalDialogs.cs IRackCadModalPort; RackCadWindowViewModel.cs campo _modal sin uso; docs/ideas-futuras.md sección Retirar el editor clásico; a3ef02fbe RackCadWindowViewModel.PickTower.cs; da6f3ca6a RackCadWindowViewModel.SteelBeam.cs; tests RackCadMezzaninePageTests RackCadPickTowerPageTests RackCadSteelBeamPageTests |
| U02 | El nombre, el filtro por sistema y los grupos están en código y en pruebas para todos los tipos de la lista. La selección desde el dibujo es genérica por RackId y solo se prueba con dobles del puerto, así que falta confirmarla en AutoCAD. Picking (picktower) existe en la lista solo en a3ef02fbe y Viga solo en da6f3ca6a. La biblioteca de diseños filtra por sistema pero no muestra Mezzanine ni Picking | src/RackCad.UI/VentanaRackCad/RackListViewModel.cs KindOrder SearchText SelectedKind; src/RackCad.Plugin/Workspace/AutoCadEventBridge.cs ImpliedSelectionChanged; src/RackCad.UI/Workspace/WorkspaceNavigationViewModel.cs; src/RackCad.Plugin/Workspace/WorkspaceNavigationEffects.cs SetImpliedSelection; tests WorkspaceNavigationViewModelTests RackCadBomPageTests SearchText |
| U03 | Comparación manual de orden, nombres, ayudas y valores predeterminados. Solo SEL y DIN tienen pruebas de equivalencia entre el borrador de la ventana y el editor de referencia. El clásico no cuenta como paridad, aunque se usa como referencia de valores | tests/RackCad.UI.Tests/Workspace/SelectiveDraftEditorEquivalenceTests.cs; DynamicDraftEditorEquivalenceTests.cs; WorkspaceDraftPilotValidationParityTests.cs |
| U04 | Los botones dependen de CanUpdate, UpdateReason y SaveRefusal, con el motivo en la cabecera. ToolTipService.ShowOnDisabled solo aparece en las páginas propias: MEZ 1, PIC 6 y VIG 2. Los seis editores no lo usan en su XAML y dan el motivo en la cabecera compartida. Hay que verlo en pantalla | src/RackCad.UI/VentanaRackCad/RackCadWindowView.xaml; SelectiveEditorViewModel.Library.cs SaveRefusal; MezzaninePageView.xaml UpdateTip; tests RackCadEditorHeadTests |
| U05 | SEL: el valor global y la matriz por celda, por fondo y por lado (larguero de un solo lado, ADR-0071). DIN y PB1: celdas por frente y nivel (SelectivePlace.DynamicCell). PB2: además Lado A, Lado B o Ambos. CAN: por brazo y columna, sin una matriz frente por nivel comparable. CAM: por tramo. CAB: por tramo o panel, sin frentes ni fondos. MEZ: por tipo de frente, celda y pasillo, sin variables. PIC: por lado, nivel y frente, falta validarlo. VIG: por extremo A o B | src/RackCad.Application/ProjectVariables/SelectivePlace.cs; PushBackEditorViewModel.Links.cs HoldsLinks; PushBackEditorView.xaml SideBButton; SelectiveBeamSidesOptions.cs; tests SelectiveBeamSidesLinksTests SelectiveSafetyCellLinksTests PushBackLinkFieldsTests |
| U06 | SEL: panel Restablecer (SelectiveEditorViewModel.Restore.cs), «Calculadas» y Desvincular. Los demás tienen «vacío = calculada», la opción Calculadas de la plantilla de cabecera y Desvincular, pero no un restablecimiento general equivalente. MEZ tiene Deshacer, «Volver al ejemplo» y altura automática por cabecera. VIG tiene «Volver a la plantilla» | src/RackCad.UI/VentanaRackCad/SelectiveEditorViewModel.Restore.cs; DynamicEditorViewModel.Templates.cs ManualHeightField; MezzaninePageView.xaml MezzanineResetButton MezzanineUndoButton; da6f3ca6a SteelBeamPageView.xaml; tests SelectiveRestorePanelTests |
| U07 | Los seis editores tienen Actualizar y Descartar, y la marca «El dibujo cambió» en su parcial DrawingChange. MEZ no tiene Descartar ni esa marca: solo Deshacer y «Volver al ejemplo». VIG tiene Cancelar y Deshacer, sin marca de cambio del dibujo en da6f3ca6a. Que no se pierdan cambios ajenos se confirma en AutoCAD | src/RackCad.UI/VentanaRackCad/RackEditorDrawingChange.cs; *EditorViewModel.DrawingChange.cs; RackCadWindowViewModel.DrawingChange.cs; MezzaninePageView.xaml; tests RackCadDrawingChangeTests |
| U08 | «Actualizar todo» es todo o nada y señala el borrador que falla. La lógica está probada; la escritura en el dibujo es manual. MEZ falta: UpdateAllSystem no tiene Mezzanine en aa6b06bf0. VIG falta: UpdateAllSystem no tiene SteelBeam en da6f3ca6a. PIC está incluido en a3ef02fbe | src/RackCad.Application/VentanaRackCad/RackCadUpdateAll.cs enum UpdateAllSystem; src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.UpdateAll.cs; a3ef02fbe RackCadUpdateAll.cs PickTower; tests RackCadUpdateAllTests |
| U09 | Los borradores se guardan por la pareja SessionId y RackId y se podan al cerrar el dibujo. MEZ, PIC y VIG son páginas de una sola instancia ligadas a una sesión y no tienen varios «Borrador N». Falta probar el cambio real de dibujo | src/RackCad.UI/VentanaRackCad/RackCadDrafts.cs; RackCadWindowViewModel.Prune.cs; RackCadWindowViewModel.Cabecera.cs _cabeceraDrafts; RackCadWindowViewModel.Mezzanine.cs _mezzanineState PruneMezzanineOpened; da6f3ca6a RackCadWindowViewModel.SteelBeam.cs _steelBeamAsked; tests RackCadNewDraftsTests WorkspacePanelContextTests |
| U10 | Hay nombres accesibles y desplazamiento en todas las vistas. Recuento de AutomationProperties.Name: SEL 74, DIN 28, PB 36, CAN 53, CAM 18, CAB 60, MEZ 21 (más el estilo de celda), PIC 71, VIG 27. El foco y el teclado en una paleta estrecha se comprueban en AutoCAD | src/RackCad.UI/VentanaRackCad/*EditorView.xaml; MezzaninePageView.xaml estilo con AutomationProperties.Name ligado a Name; a3ef02fbe PickTowerPageView.xaml; da6f3ca6a SteelBeamPageView.xaml; tests RackCadStructuralSectionPageScrollTests EditorVisualShellTests |

### Variables y plantillas

| Clave | Criterio | SEL | DIN | PB1 | PB2 | CAN | CAM | CAB | MEZ | PIC | COL | VIG |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| P01 | Inventariar los campos editables y distinguir calculados y de solo lectura. | S | S | S | S | S | S | S | P | S | N | P |
| P02 | Probar por campo literal, variable, fórmula y desvinculación. Incluir listas y casillas aplicables. | S | S | S | S | S | S | S | F | S | N | F |
| P03 | Validar unidades, límites, ciclos, referencias ausentes y mensajes. | S | S | S | S | S | S | S | P | S | N | P |
| P04 | Cambiar una variable y revisar vista previa, dibujo, cálculos y BOM. | P | P | P | P | P | P | P | F | P | N | F |
| P05 | Exportar e importar variables con sus dependencias y conflictos. | S | S | S | S | S | S | S | N | S | N | N |
| P06 | Crear, guardar y aplicar una plantilla de configuración. | S | P | P | P | F | F | F | P | P | N | S |
| P07 | Editar una plantilla y comprobar qué ocurre con excepciones locales. | S | P | P | P | N | N | N | P | P | N | P |
| P08 | Guardar un diseño en biblioteca y abrirlo como borrador. | S | S | S | V | S | S | F | F | F | N | S |
| P09 | Duplicar y verificar independencia de identidad y referencias compartidas. | P | P | P | P | P | P | P | P | P | N | P |
| P10 | Comprobar que guardar y reabrir conserva expresiones y valores calculados. | S | S | S | P | S | S | S | P | S | N | P |

| Clave | Diferencias y alcance | Evidencia de código |
|---|---|---|
| P01 | Cada sistema vinculable tiene un catálogo de propiedades con pruebas de censo, y los campos dados por otra fuente salen de solo lectura (isReadOnly). MEZ y VIG tienen campos propios sin catálogo de propiedades vinculables | src/RackCad.Application/ProjectVariables/SelectiveLinkedProperties.cs DynamicLinkedProperties.cs PushBackLinkedProperties.cs CantileverLinkedProperties.cs CamaLinkedProperties.cs CabeceraLinkedProperties.cs; a3ef02fbe PickTowerLinkedPropertyTests TheCatalogueHasTheFieldsOfThePage; tests PushBackLinkedPropertyTests |
| P02 | La opción «Variable…» de las listas, las casillas Sí/No y Desvincular cubren los seis sistemas (ADR-0068 §9). PB2: la casilla «Rack de dos sentidos» admite una variable (TwoWayLink). MEZ falta: diferido en ideas-futuras (Variables en los campos del mezzanine). VIG falta: no hay vínculos en el código de la viga en da6f3ca6a. PIC tiene vínculos en a3ef02fbe | docs/adr/0068-variable-dentro-de-la-lista.md; DraftLinkFields.cs; SelectiveLinkedFieldItem.cs; PushBackEditorViewModel.Boxes.cs TwoWayLink; docs/ideas-futuras.md I-78 Lote 5; tests SelectiveChoiceLinksTests SelectiveYesNoLinksTests CantileverLinkFieldsTests CamaLinkFieldsTests CabeceraLinkFieldsTests; a3ef02fbe RackCadPickTowerLinksTests |
| P03 | Los ciclos, las unidades entre corchetes (ADR-0080), los límites por dominio y las referencias ausentes los valida el mismo motor para todos. MEZ y VIG solo validan sus números propios y sus avisos, sin variables | src/RackCad.Application/ProjectVariables/ProjectVariablesBatch.cs ExpressionDiagnosticCode.Cycle; ProjectVariableMutationPreflight.cs; LinkedPropertyDomains.cs; docs/adr/0080-un-solo-tipo-de-numero-y-unidades-entre-corchetes.md; MezzaninePageView.xaml HelpText Problem; tests ProjectVariablesDocumentTests ExpressionSyntaxGrammarTests |
| P04 | La propagación a los racks vinculados y al BOM está en código. La vista previa y el dibujo se comprueban en AutoCAD. MEZ falta: copia los niveles de una fuente en el momento de tomarla y no está en KeepsLinksInTheDesign. VIG falta: no tiene variables. Las dos faltas derivan de P02 | src/RackCad.Application/ProjectVariables/LinkedVariableRacks.cs; ProjectVariableScanEntry.cs KeepsLinksInTheDesign; ProjectVariableConsumerDiscovery.cs; src/RackCad.Application/Systems/Mezzanine/MezzanineSources.cs OfDrawing; IRackKindHandler.BuildBom projectVariables |
| P05 | La biblioteca de variables (I-84, en aa6b06bf0) exporta las dependencias e importa con estados New, Same, Conflict e Incompatible y las opciones Rename, UseExisting y Skip. No depende del sistema. MEZ y VIG no aplican: ningún campo suyo sigue una variable. PIC la hereda por el merge de main e1cfa2f88 | src/RackCad.Application/ProjectVariables/ProjectVariablesLibrary.cs LibraryImportStatus LibraryConflictChoice ProjectVariablesLibraryExport AddedDependencies; src/RackCad.UI/VentanaRackCad/VariablesPageViewModel.Library.cs; tests ProjectVariablesLibraryTests VariablesLibraryPageTests |
| P06 | SEL crea en su editor y aplica plantillas de cabecera, de frente y de nivel. DIN, PB1, PB2 y PIC aplican una plantilla de cabecera para todo el rack, pero se crea en la página Plantillas. CAN y CAM no tienen ningún tipo de plantilla. CAB no aplica plantillas y le falta «Guardar como plantilla…» (CB-11). MEZ toma plantillas de frente como origen de sus niveles. VIG guarda, toma, actualiza, renombra y elimina su propia plantilla en da6f3ca6a | SelectiveEditorViewModel.Templates.cs; SelectiveEditorViewModel.Systems.cs; DynamicEditorViewModel.Templates.cs; PushBackEditorViewModel.Templates.cs; src/RackCad.Application/Persistence/DrawingTemplatesDocument.cs; MezzanineSources.cs OfTemplate; a3ef02fbe PickTowerCabeceraTemplate.cs; da6f3ca6a SteelBeamTemplates.cs SteelBeamTemplateDocument; docs/ideas-futuras.md CB-11; tests SelectiveTemplatesEditorTests RackCadTemplatesPageTests PickTowerTemplateTests |
| P07 | SEL: el enlace por Id dura mientras el contenido coincide, y «Actualizar N racks» deja que un rack conserve su versión (TemplateUpdateRow keepsOwn). DIN, PB y PIC guardan una copia por rack. MEZ sigue la plantilla de frente cuando se abre en su página. VIG tiene «Volver a la plantilla» y la actualización con sus vigas. CAN, CAM y CAB no aplican porque no tienen plantillas (ver P06) | docs/adr/0061-plantillas-de-dibujo-copia-por-rack-y-enlace-por-id.md; TemplatesPageViewModel.cs TemplateUpdateRow; SystemTemplatesViewModel.cs MezzaninesText; src/RackCad.Application/VentanaRackCad/DrawingTemplatesRules.cs; tests RackCadTemplatesPageTests RackCadSystemTemplatesPageTests RackCadTemplateLinksTests |
| P08 | Se guarda con sus fórmulas (ADR-0057) y se abre como «Borrador N». SEL, DIN y PB rechazan en la biblioteca un rack con cabeceras estructurales (ADR-0054). PB2 no tiene una prueba específica de biblioteca. CAB falta: OpensHere excluye RackSystemKind.Selective y el diseño se abre en el configurador clásico (T7cab-S9); además no hay «Guardar en biblioteca» de la cabecera. MEZ falta: no está en KindOrder de la biblioteca, diferido. PIC falta en a3ef02fbe: no hay ni guardado ni apertura | src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.Utilities.cs OpensHere StartSaveToLibrary; RackCadLibraryViewModel.cs KindOrder; src/RackCad.Application/Persistence/RackProjectStore.cs RefuseStructuralInTheLibrary LeaveLinksInTheDrawing; da6f3ca6a RackCadWindowViewModel.Utilities.cs SteelBeam; tests DynamicLibraryLinksTests RackCadUtilitiesTests.Lib RackCadPushBackEditorTests.Lib RackCadCamaWindowTests.Lib RackCadCantileverWindowTests.Lib |
| P09 | Todos los manejadores tienen RestampDesign (RACKDUPLICAR independiente) y las copias enlazadas de la ventana. Las plantillas y las variables se comparten por Id. MEZ solo se copia con RACKDUPLICAR: en su página solo se duplican tipos de frente y cabeceras. PIC y VIG tienen «Copiar como nueva». La identidad en el dibujo se comprueba en AutoCAD | src/RackCad.Plugin/KindHandlers/IRackKindHandler.cs RestampDesign; MezzanineKindHandler.cs; RackDuplicarCommands.cs; MezzaninePageViewModel.Tabs.cs DuplicateFrame; a3ef02fbe PickTowerKindHandler.cs; da6f3ca6a SteelBeamKindHandler.cs; tests RackCadDraftLinkedCopyTests MezzanineDesignTests |
| P10 | Hay pruebas de ida y vuelta de los vínculos y del valor en vigor en los seis sistemas y en PIC. PB2 solo tiene pruebas del compuesto con vínculos, sin una ida y vuelta completa del lado B. MEZ y VIG conservan los valores al reabrir, pero no tienen expresiones | tests/RackCad.Tests PushBackCompositeCorrectionTests; tests RackCadDraftReopenTests; a3ef02fbe PickTowerLinkedPropertyTests EveryFieldTakesWhatItsVariableGivesAndKeepsItInTheDrawing; da6f3ca6a SteelBeamDoorTests EveryValueOfABeamIsStoredAndReadBack; tests/RackCad.Tests/Mezzanine/MezzanineDesignTests.cs |

### Materiales y BOM

| Clave | Criterio | SEL | DIN | PB1 | PB2 | CAN | CAM | CAB | MEZ | PIC | COL | VIG |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| M01 | Reutilizar catálogos, perfiles, bloques y componentes comunes donde apliquen. | S | S | S | S | S | S | S | S | S | N | S |
| M02 | Elegir piezas nuevas o recicladas según las reglas vigentes del sistema. | F | F | F | F | F | F | F | F | F | N | F |
| M03 | Probar una combinación de piezas nuevas y recicladas y conservar la clasificación al duplicar. | F | F | F | F | F | F | F | F | F | N | F |
| M04 | Verificar dimensiones, perfiles, cantidades y procedencia por pieza. | P | P | P | P | P | P | P | P | P | N | P |
| M05 | Probar partidas personalizadas y calculadas. | S | S | S | P | S | N | N | F | S | N | F |
| M06 | Comparar el BOM individual con el consolidado y el detalle por rack. | S | P | P | P | P | P | P | P | P | N | P |
| M07 | Verificar que copias multiplica una sola vez y que varias vistas no multiplican materiales. | S | S | S | S | P | S | P | P | P | N | P |
| M08 | Separar partidas materialmente distintas aunque midan lo mismo. | P | P | F | F | P | P | P | P | P | N | P |
| M09 | Probar exportación individual y consolidada con filtros, cantidades numéricas y tabla dinámica donde corresponda. | S | S | S | P | S | S | S | P | P | N | P |
| M10 | Cambiar cotas y vistas sin alterar el BOM físico. | S | S | S | S | P | P | P | S | V | N | V |

| Clave | Diferencias y alcance | Evidencia de código |
|---|---|---|
| M01 | Cada sistema reutiliza los catálogos y los constructores de BOM comunes. DIN usa BomBuilder.SystemComponents. PB compone SystemBomBuilder. MEZ arma cada línea con SelectiveBomBuilder y BomBuilder. CAN y VIG usan el catálogo de secciones estructurales. PIC (solo a3ef02fbe) reutiliza BomBuilder, SystemBomBuilder y PushBackBomBuilder. COL no tiene código en ninguna SHA revisada. | src/RackCad.Application/Systems/Dynamic/SystemBomBuilder.cs:62 BomBuilder.SystemComponents; src/RackCad.Application/Systems/PushBack/PushBackBomBuilder.cs:16 SystemBomBuilder.Build; src/RackCad.Application/Systems/Mezzanine/MezzanineBom.cs:87 SelectiveBomBuilder.Build; src/RackCad.Application/Systems/Cantilever/CantileverLineBomBuilder.cs:248 StructuralSection; a3ef02fbe:src/RackCad.Application/Systems/PickTower/PickTowerBom.cs:86-107; da6f3ca6a:src/RackCad.Application/Systems/SteelBeams/SteelBeamBom.cs:27 Build(SteelBeam StructuralSectionCatalog); da6f3ca6a:src/RackCad.Domain/Systems/Shared/RackSystemKind.cs sin Column |
| M02 | No se encontró un modelo de procedencia física nueva o reciclada en ninguna de las tres SHA. No hay campo, regla, catálogo ni texto de interfaz. Tampoco hay una regla vigente documentada en ROADMAP, ideas-futuras ni ADR. Antes de programar, el Owner debe definir la regla. | git grep -i reciclad o recycl o usad en src y assets de aa6b06bf0 a3ef02fbe y da6f3ca6a sin resultados de dominio; src/RackCad.Application/Bom/BillOfMaterials.cs BomLine (Category ProfileId Description Length Quantity Calculated); src/RackCad.Application/BomItems/BomItemDocument.cs sin procedencia |
| M03 | Sin procedencia no hay combinación de piezas nuevas y recicladas, ni nada que conservar al duplicar. RACKDUPLICAR conserva el diseño completo: cuando exista ese campo en el diseño, viajará con la copia. Hoy no hay nada que heredar. | src/RackCad.Plugin/RackDuplicarCommands.cs Prepare; src/RackCad.Plugin/RackEnvelopeRestamp.cs RestampEnvelope; src/RackCad.Application/Bom/BillOfMaterials.cs BomLine |
| M04 | Dimensión, perfil y cantidad por pieza: sí. Procedencia: no. CAB: la partida toma el perfil del poste izquierdo, límite aceptado en I-83. PB1 y PB2: la cama sale como Cama sin BFR. VIG: sin peso, por el alcance del primer lote de I-88. PIC: añade la columna Parte en a3ef02fbe. | src/RackCad.Application/Bom/BillOfMaterials.cs BomLine y BomComponent; docs/initiatives/I-83-bom-total-y-excel-individual.md §4 límites conocidos; da6f3ca6a:docs/initiatives/I-88-columnas-y-vigas.md §4.1 punto 4; a3ef02fbe:src/RackCad.Application/Bom/BillOfMaterials.cs Part |
| M05 | Partidas calculadas y personalizadas (I-77, ADR-0063 y ADR-0069) en SEL, DIN, PB, CAN y PIC (rama). PB2 pasa por el mismo RackItemSource.Of(PushBackSystem), pero no se encontró una prueba propia de compuesto. CAM y CAB quedan fuera por decisión (I-77-L02 §2: no son rack). MEZ: su handler no llama a RackBomItems. VIG: tampoco, y su primer lote no lo incluye. | src/RackCad.Application/BomItems/RackBomItems.cs Build; src/RackCad.Application/BomItems/RackItemSource.cs:54-84; src/RackCad.Plugin/KindHandlers/MezzanineKindHandler.cs BuildBom; src/RackCad.Plugin/KindHandlers/CamaKindHandler.cs BuildBom; docs/initiatives/I-77-L02-bom-otros-sistemas.md §2; a3ef02fbe:src/RackCad.Plugin/KindHandlers/PickTowerKindHandler.cs BuildBom; da6f3ca6a:src/RackCad.Plugin/KindHandlers/SteelBeamKindHandler.cs BuildBom; tests/RackCad.Tests/BomItemsTests.cs; tests/RackCad.Tests/CustomBomItemTests.cs |
| M06 | El BOM individual, el consolidado y el detalle por rack salen del mismo handler. Solo SEL prueba que todas sus vistas dicen lo mismo antes de cotizar. Los demás tipos, sin vínculos ni partidas, cotizan la primera vista en el orden de la tabla de bloques sin comparar el resto. DIN, PB y CAN sí comparan cuando hay vínculos o partidas. | src/RackCad.Application/Bom/BomAuthoredAuthority.cs Resolve (rama !IsSelective); src/RackCad.Application/ProjectVariables/SelectiveAuthoredAuthority.cs; src/RackCad.Application/VentanaRackCad/RackBomPage.cs Compose; src/RackCad.Plugin/RackInventarioCommands.BomTotal.cs; tests/RackCad.Tests/Workspace/RackBomReadingTests.cs; tests/RackCad.Tests/ConsolidatedBomBuilderTests.cs |
| M07 | Copias = máximo de referencias directas entre las vistas de un rack, multiplicado una sola vez. Las vistas no suman. Una referencia enlazada extra de una sola vista cuenta como copia física. Una referencia anidada dentro de otro bloque no cuenta. Para CAN, CAB y MEZ es el mismo código, pero no se encontró prueba de lectura del BOM de ese tipo. MEZ tiene muchas vistas por piso. | src/RackCad.Application/VentanaRackCad/RackBomPage.cs:230 DirectReferenceCount; src/RackCad.Plugin/RackInventarioCommands.BomTotal.cs:108-113; src/RackCad.Application/Bom/ConsolidatedBom.cs ConsolidatedBomBuilder.Build; tests/RackCad.Tests/Workspace/RackBomReadingTests.cs (KindSelective KindDynamic KindPushBack KindCama) |
| M08 | El total separa por categoría, perfil, descripción, longitud y receta (I-83). La suma plana de piezas del BOM de un rack agrupa solo por categoría, perfil y longitud, sin la descripción. PB1 y PB2: dos Push Back de distinto BFR y el mismo largo salen como una partida (límite conocido de I-83). CAB: perfil del poste izquierdo. No hay atributo de acabado ni de procedencia. | src/RackCad.Application/Bom/BillOfMaterials.cs FlattenToPieceTotals; src/RackCad.Application/Bom/ConsolidatedBom.cs TotalKeyOf y Recipe; docs/initiatives/I-83-bom-total-y-excel-individual.md §4; tests/RackCad.Tests/BomExcel/I83BomTotalAndRackTableTests.cs |
| M09 | Excel de un rack con tabla nativa y filtros. Excel consolidado con Por rack (tabla), Total del dibujo y Resumen (tabla dinámica). Las cantidades salen como números. Los exportadores son genéricos. Las pruebas de Excel con sistemas reales cubren SEL, DIN, PB de un sentido, CAN, CAB y CAM. PB2 y MEZ no tienen fixture. PIC cambia los exportadores en a3ef02fbe (columna Parte). VIG sin prueba de Excel. | src/RackCad.Application/Bom/BomXlsxExporter.cs TableName; src/RackCad.Application/Bom/ConsolidatedBomXlsxExporter.cs SummaryPivot; src/RackCad.Application/Bom/XlsxPivotParts.cs; tests/RackCad.Tests/BomExcel/BomExcelRealSystems.cs; tests/RackCad.Tests/BomExcel/I83BomTotalAndRackTableTests.cs; a3ef02fbe:src/RackCad.Application/Bom/ConsolidatedBomXlsxExporter.cs |
| M10 | El BOM se construye desde el diseño, no desde las vistas. SelectiveBomBuilder apaga cotas, tarimas y nombre al contar. Hay prueba de invariancia del BOM con cotas para SEL de dos fondos, DIN y PB de uno y dos sentidos. CAN, CAB y CAM siguen el mismo patrón, sin prueba de invariancia. MEZ (I-91) tiene la suya: el BOM, sus piezas y lo dibujado, salvo las cotas, no cambian con el nivel ni con las familias. PIC y VIG sin evidencia propia. | tests/RackCad.Tests/DimensionViewsPhysicalAndBomInvarianceTests.cs (selectivo-2-fondos dinamico pushback-un-sentido pushback-compuesto); src/RackCad.Application/Systems/Selective/SelectiveBomBuilder.cs:58; src/RackCad.Plugin/KindHandlers/*KindHandler.cs BuildBom; tests/RackCad.Tests/Mezzanine/MezzanineDimensionsTests.cs APiecesBomOrWeightNeverChangesWithTheDimensions |

### Comandos e integración

| Clave | Criterio | SEL | DIN | PB1 | PB2 | CAN | CAM | CAB | MEZ | PIC | COL | VIG |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| T01 | Verificar RACKLISTA y el nombre visible del sistema. | S | P | S | S | S | P | S | S | P | N | S |
| T02 | Probar RACKEDITAR y Propiedades en cada vista compatible. | P | P | P | P | P | P | P | P | S | N | P |
| T03 | Duplicar con RACKDUPLICAR y comprobar identidad y numeración. | S | S | S | S | S | S | S | P | P | N | P |
| T04 | Probar RACKRENOMBRAR junto con otros sistemas y deshacer. | S | S | S | S | S | S | S | F | F | N | F |
| T05 | Revisar RACKLAYOUT y herramientas de almacén aplicables. | P | P | P | P | P | N | P | N | N | N | N |
| T06 | Comprobar parámetros calculados y resumen del proyecto. | P | P | P | P | P | P | P | F | F | N | F |
| T07 | Revisar protecciones de Rendimiento y Aligerar con bloques compartidos. | S | S | S | S | S | S | S | S | V | N | V |
| T08 | Comprobar lectura de dibujos antiguos, guardado y recuperación de datos desconocidos. | P | P | P | P | P | P | P | P | P | N | P |
| T09 | Registrar compatibilidad con RAM Elements si aplica y delimitar el alcance validado. | F | F | F | F | P | N | F | F | F | N | F |
| T10 | Actualizar ayuda, atajos y mensajes visibles. | P | P | P | P | P | P | P | P | P | N | P |

| Clave | Diferencias y alcance | Evidencia de código |
|---|---|---|
| T01 | Hay tres tablas de etiquetas. RACKLISTA dice Sistema dinámico y Cama de rodamiento. La ventana y el BOM dicen Dinámico y Cama. PIC: el handler dice Torre y la lista dice Torre de picking (a3ef02fbe). PB1 y PB2 comparten la etiqueta Push Back. ideas-futuras todavía dice que RACKLISTA no traduce Push Back: el código ya lo traduce. | src/RackCad.Application/Persistence/RackListBuilder.cs KindLabel; src/RackCad.UI/VentanaRackCad/RackListViewModel.cs:35 KindOrder; src/RackCad.Application/VentanaRackCad/RackBomPage.cs:154 KindOrder; src/RackCad.Plugin/KindHandlers/*KindHandler.cs BomLabel; docs/ideas-futuras.md:2651; a3ef02fbe:src/RackCad.Plugin/KindHandlers/PickTowerKindHandler.cs BomLabel |
| T02 | RACKEDITAR abre el editor clásico Legacy en SEL, DIN, PB, CAN, CAB y CAM, o lo rehúsa (cabecera estructural o campos con variables). La ruta soportada es RACKPROPIEDADES o RPR, o Editar aquí en la ventana. MEZ y VIG abren la ventana con RACKEDITAR, pero no tienen pestaña Propiedades. PIC abre la ventana y tiene Propiedades (rama). La prueba en cada vista es manual. | src/RackCad.Plugin/RackMenuCommands.cs:264 RackEditar; src/RackCad.Plugin/KindHandlers/SelectiveKindHandler.cs:23 Edit; src/RackCad.Plugin/RackLegacyEditorAdvisory.cs; src/RackCad.Plugin/RackPropiedadesCommands.cs; src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.Shortcuts.cs:145-201 MezzanineDoorRules.NoPropertiesText; a3ef02fbe:src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.Shortcuts.cs:212; da6f3ca6a:src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.Shortcuts.cs:171-174 |
| T03 | Identidad nueva por grupo y nombre «- copia» o «- copia N». Re-estampado previo y transacción por destino. DIN, PB y CAM no guardan nombre dentro del diseño. MEZ, PIC y VIG re-estampan su nombre interno, pero sin prueba de duplicado propia. El cambio del rótulo dibujado de MEZ y PIC por RackViewBaseName queda sin verificar. | src/RackCad.Application/Persistence/RackDuplicationPlan.cs:528; src/RackCad.Plugin/RackDuplicarCommands.cs Prepare; src/RackCad.Plugin/RackCloner.cs CloneDefinition; src/RackCad.Plugin/KindHandlers/MezzanineKindHandler.cs RestampDesign; tests/RackCad.Tests/RackDuplicationPlanTests.cs; tests/RackCad.Tests/DimensionViewsRestampTests.cs |
| T04 | I-81 integrada y validada por el Owner, con un solo U y REDO. MEZ, PIC (a3ef02fbe) y VIG (da6f3ca6a) se rehúsan con su motivo. Límite conocido: tras un U, la lista de la ventana conserva el nombre deshecho hasta volver a leerla. | src/RackCad.Application/Renaming/RackRenameReading.cs:144; a3ef02fbe:src/RackCad.Application/Renaming/RackRenameReading.cs:148; da6f3ca6a:src/RackCad.Application/Renaming/RackRenameReading.cs:146; src/RackCad.Application/Renaming/RackDesignName.cs; docs/automation/evidence/I-81-evidence.md N-18; docs/ideas-futuras.md:2652; tests/RackCad.Tests/I81RunTests.cs |
| T05 | La rejilla y el relleno son puros y genéricos sobre la planta del rack semilla. La lectura de la huella por sistema solo se valida en AutoCAD. CAM no tiene vista en planta. MEZ, por diseño, ya es un acomodo. VIG se copia, no se acomoda. PIC: RACKLAYOUT y la ventana lo rehúsan. RACKRELLENAR y RACKALMACENLEER no tienen ese rehúse explícito en a3ef02fbe: falta verificar qué mensaje dan. | src/RackCad.Plugin/RackLayoutCommands.cs:129 IsMezzanine; src/RackCad.Plugin/RackLayoutCommands.Fill.cs:59; src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.Warehouse.cs:46-59; a3ef02fbe:src/RackCad.Plugin/RackLayoutCommands.cs KindPickTower; a3ef02fbe:src/RackCad.Plugin/RackLayoutCommands.Fill.cs; da6f3ca6a:src/RackCad.Plugin/RackLayoutCommands.cs SaysItIsASteelBeam; tests/RackCad.Tests/WarehouseGridPlannerTests.cs; tests/RackCad.UI.Tests/Workspace/RackCadWarehousePageTests.cs |
| T06 | Hay resumen del proyecto y parámetros calculados (I-63, ADR-0049) solo en Application, sin pantalla ni orden que lo consuma: no hay un resumen visible que probar en ningún sistema. Solo SEL declara métricas Supported (Rack.Frentes y Rack.FrentesVacios). DIN, PB y CAN dan NotSupported. CAB y CAM dan NotApplicable. MEZ, PIC y VIG no están en KnownKinds ni en SystemOrder: quedan excluidos como tipo desconocido y no cuentan en totalRacks. Las métricas de partidas (RackItemMetrics) existen para SEL, DIN, PB y CAN. | src/RackCad.Application/ComputedParameters/ProjectSummary.cs sin consumidores en src/RackCad.UI ni src/RackCad.Plugin; docs/HANDOFF.md I-63 sin UI ni comandos; src/RackCad.Application/ComputedParameters/ProjectPopulation.cs:175 SystemOrder; src/RackCad.Application/ComputedParameters/RackMetricDefinitionProjection.cs:48 KnownKinds; src/RackCad.Application/ComputedParameters/ProjectPopulationAggregator.cs:84-101; src/RackCad.Application/ComputedParameters/RackMetricOrchestrator.cs:144; tests/RackCad.Tests/ComputedParameters/ComputedParametersSummaryTests.cs |
| T07 | Analizar y Aligerar no dependen del tipo. Solo ofrecen definiciones sin referencias y purgables. Protegen xref, datos de RackCad u otra aplicación, la biblioteca o el catálogo, y los nombres que aparecen en los datos de RackCad. Todo o nada en una transacción con un U. La validación de I-82 fue una aceptación general sin acta por caso. PIC y VIG no cambian este código, pero sus familias de bloques no se verificaron. | src/RackCad.Application/Performance/DrawingPerformanceAnalyzer.cs:54-69; src/RackCad.Application/Performance/DrawingLightenRules.cs; src/RackCad.Plugin/RackAligerarCommands.cs; tests/RackCad.Tests/Performance/I82AnalyzerTests.cs; tests/RackCad.Tests/Performance/I82LightenRulesTests.cs; docs/automation/evidence/I-82-I-87-conjunta.md |
| T08 | Todos tienen DTO versionado con SchemaGuard y JsonExtensionData en la raíz. Los datos desconocidos anidados se pierden en una lectura y escritura tipadas (no es recursivo). RACKRENOMBRAR conserva el texto. MEZ es de primera persistencia congelada. PIC rehúsa el esquema 1 de prueba con un mensaje (a3ef02fbe). El dibujo antiguo real solo se valida en AutoCAD. | src/RackCad.Application/Persistence/SchemaGuard.cs; src/RackCad.Application/Persistence/RackEmbedDocument.cs:83; src/RackCad.Application/Persistence/MezzanineDocument.cs:107; src/RackCad.Application/Renaming/RackDesignName.cs:16-17; a3ef02fbe:src/RackCad.Application/Persistence/PickTowerDocument.cs:23-33; da6f3ca6a:src/RackCad.Application/Persistence/SteelBeamDocument.cs:41 |
| T09 | RACKRAMPAQUETE exporta una sola estación de un Cantilever. La tabla de secciones y materiales tiene dos filas verificadas (W12X26 y HSS4X4X1/4). Rehúsa cualquier otro tipo con su mensaje. Las cargas siguen diferidas (ADR-0017). CAM no aplica: la cama no es estructura principal. En los demás, F significa no soportado, no que sea obligatorio. | src/RackCad.Plugin/RackRamElementsCommands.cs:76-78; assets/structural-analysis/ram-elements/section-material-map.json; docs/guias/interoperabilidad-ram-elements.md; docs/adr/0050-interoperabilidad-analisis-estructural.md |
| T10 | La ayuda de la ventana lista 22 órdenes. No incluye RACKRENDIMIENTO, RACKALIGERAR ni RACKRAMPAQUETE, y la nota de puertas no las excluye. Atajos por sistema: RS, RSD, RPB, RCT, RCB, QCM. RACKMEZZANINE no tiene alias. PIC y VIG añaden RACKTORRE y RACKVIGA a la referencia en sus ramas. Los mensajes de la línea de órdenes del Plugin van sin acentos por convención. | src/RackCad.UI/RackCommandReference.cs; src/RackCad.UI/VentanaRackCad/RackCadHelpPage.xaml:89; src/RackCad.Plugin/RackAligerarCommands.cs:23 y 41; src/RackCad.Plugin/RackRamElementsCommands.cs:41; tests/RackCad.UI.Tests/Workspace/RackCadUtilitiesTests.cs:829-832; a3ef02fbe:src/RackCad.UI/RackCommandReference.cs; da6f3ca6a:src/RackCad.UI/RackCommandReference.cs |
<!-- paridad:fin criterios -->

## Actualización para el siguiente lote

1. Registrar el SHA y comparar el editor con su referencia funcional. Revisar tanto el caso nuevo como la edición de un dibujo anterior.
2. Al añadir un sistema, completar una columna. Al añadir una función, recorrer las columnas de la fila y justificar los casos que no apliquen.
3. Actualizar el archivo de datos A, B o C en paridad y regenerar la matriz con `pwsh -NoProfile -File docs/paridad/verificar-paridad.ps1 -Escribir`. Registrar la evidencia con un símbolo localizable y el SHA.
4. Mantener un hallazgo por comportamiento pendiente. Anotar el resultado de la prueba en AutoCAD, su versión y la decisión del responsable antes de darlo por cerrado.
5. Un sistema nuevo se añade en `paridad/sistemas.psv` y como columna en A, B y C. Un criterio nuevo se añade al [checklist](NEW-SYSTEM-CHECKLIST.md) y como fila en su archivo; un grupo nuevo, en `paridad/grupos.psv`. El verificador rechaza la columna o el criterio que quede sin clasificar.

Fuente de verdad: los `.psv` de `paridad/` y los textos del checklist. El resumen, las listas por sistema y las tablas de criterios están entre marcas `paridad:` y se generan; lo demás de este documento se edita a mano. Sin `-Escribir`, el verificador solo comprueba; `paridad/probar-verificar-paridad.ps1` prueba sus casos positivos y negativos. Ninguno de los dos forma parte del CI. La prosa (este documento fuera de las marcas y `paridad/A.md`, `B.md`, `C.md`) no se verifica: al cambiar un estado, revisar si la menciona.
