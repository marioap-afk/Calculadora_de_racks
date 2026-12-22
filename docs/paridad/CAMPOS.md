# Variables por sistema

## Qué comprobar en cada campo

La tabla identifica declaraciones literales de propiedades candidatas en ProjectVariables. Una clave permite localizar el código. No demuestra que el editor la exponga, que todas las variantes la acepten o que se conserve al reabrir. No contar las claves como funciones terminadas.

Para cada propiedad aplicable de P01 a P05, registrar dónde se edita, si acepta literal y expresión, qué pasa al desvincularla y el resultado al cambiar la variable, duplicar y volver a abrir. Comparar el valor visible con la geometría y la partida de BOM que consume la propiedad.

Mantener separadas las dimensiones de tarima de la cantidad de frentes o fondos. En campos por nivel, lado o celda, probar también el valor general y una excepción. En Push Back repetir en A y B. Para la torre distinguir planta, nivel, frente, túnel y celda.

## Orden de comprobación solicitado

1. Peralte de poste.
2. Peralte de larguero.
3. Longitud de larguero.
4. Frente de tarima.
5. Fondo de tarima.
6. Alto de tarima.
7. Claros.
8. Frentes.
9. Fondos.
10. Longitud de separador.

## Cobertura de la búsqueda

Se leyeron las declaraciones públicas literales de PropertyId y las constantes de texto terminadas en Token de src/RackCad.Application/ProjectVariables en aa6b06bf0 y los archivos PickTower de a3ef02fbe. Se excluyen claves construidas en ejecución, como las de brazo de Cantilever en CantileverLinkedProperties.cs. La falta de una clave literal no acredita que falte el control. Revisar por separado los editores de Mezzanine e I-88 según el informe B.

## Cabecera

| Propiedad declarada | Archivo y línea | Versión |
|---|---|---|
| `cabecera.celosiaStart` | CabeceraLinkedProperties.cs:128 | aa6b06bf0 |
| `cabecera.depth` | CabeceraLinkedProperties.cs:121 | aa6b06bf0 |
| `cabecera.diagonalEnd` | CabeceraLinkedProperties.cs:130 | aa6b06bf0 |
| `cabecera.diagonalStart` | CabeceraLinkedProperties.cs:129 | aa6b06bf0 |
| `cabecera.height` | CabeceraLinkedProperties.cs:120 | aa6b06bf0 |
| `cabecera.plate` | CabeceraLinkedProperties.cs:126 | aa6b06bf0 |
| `cabecera.platePeralte` | CabeceraLinkedProperties.cs:127 | aa6b06bf0 |
| `cabecera.post` | CabeceraLinkedProperties.cs:119 | aa6b06bf0 |
| `cabecera.postPeralte` | CabeceraLinkedProperties.cs:122 | aa6b06bf0 |
| `cabecera.reinforced` | CabeceraLinkedProperties.cs:123 | aa6b06bf0 |
| `cabecera.reinforcementHeight` | CabeceraLinkedProperties.cs:125 | aa6b06bf0 |
| `cabecera.reinforcementPost` | CabeceraLinkedProperties.cs:124 | aa6b06bf0 |
| `cabecera.template` | CabeceraLinkedProperties.cs:118 | aa6b06bf0 |
| `cabecera.type` | CabeceraLinkedProperties.cs:117 | aa6b06bf0 |

## Cama de rodamiento

| Propiedad declarada | Archivo y línea | Versión |
|---|---|---|
| `cama.brakes` | CamaLinkedProperties.cs:83 | aa6b06bf0 |
| `cama.length` | CamaLinkedProperties.cs:80 | aa6b06bf0 |
| `cama.palletDepth` | CamaLinkedProperties.cs:81 | aa6b06bf0 |
| `cama.roller` | CamaLinkedProperties.cs:79 | aa6b06bf0 |
| `cama.rollerPitch` | CamaLinkedProperties.cs:82 | aa6b06bf0 |
| `cama.type` | CamaLinkedProperties.cs:78 | aa6b06bf0 |

## Selectivo

| Propiedad declarada | Archivo y línea | Versión |
|---|---|---|
| `selective.cell.backBeam` | SelectiveLinkedProperties.cs:467 | aa6b06bf0 |
| `selective.cell.beam` | SelectiveLinkedProperties.cs:464 | aa6b06bf0 |
| `selective.cell.beamLength` | SelectiveLinkedProperties.cs:384 | aa6b06bf0 |
| `selective.cell.beamPeralte` | SelectiveLinkedProperties.cs:387 | aa6b06bf0 |
| `selective.cell.beamSides` | SelectiveLinkedProperties.cs:470 | aa6b06bf0 |
| `selective.cell.clear` | SelectiveLinkedProperties.cs:388 | aa6b06bf0 |
| `selective.cell.palletCount` | SelectiveLinkedProperties.cs:407 | aa6b06bf0 |
| `selective.cell.palletFront` | SelectiveLinkedProperties.cs:382 | aa6b06bf0 |
| `selective.cell.palletHeight` | SelectiveLinkedProperties.cs:383 | aa6b06bf0 |
| `selective.dimensionStyle` | SelectiveLinkedProperties.cs:482 | aa6b06bf0 |
| `selective.dimensions` | SelectiveLinkedProperties.cs:476 | aa6b06bf0 |
| `selective.dimensionsFrontal` | SelectiveLinkedProperties.cs:513 | aa6b06bf0 |
| `selective.dimensionsLateral` | SelectiveLinkedProperties.cs:514 | aa6b06bf0 |
| `selective.dimensionsPlanta` | SelectiveLinkedProperties.cs:515 | aa6b06bf0 |
| `selective.drawBasePlate` | SelectiveLinkedProperties.cs:503 | aa6b06bf0 |
| `selective.drawPallets` | SelectiveLinkedProperties.cs:507 | aa6b06bf0 |
| `selective.drawRackName` | SelectiveLinkedProperties.cs:506 | aa6b06bf0 |
| `selective.fondo.cabeceraDepth` | SelectiveLinkedProperties.cs:390 | aa6b06bf0 |
| `selective.fondo.fronts` | SelectiveLinkedProperties.cs:444 | aa6b06bf0 |
| `selective.fondo.palletDepth` | SelectiveLinkedProperties.cs:389 | aa6b06bf0 |
| `selective.fondo.separator` | SelectiveLinkedProperties.cs:391 | aa6b06bf0 |
| `selective.fondos` | SelectiveLinkedProperties.cs:441 | aa6b06bf0 |
| `selective.front.floorBeam` | SelectiveLinkedProperties.cs:397 | aa6b06bf0 |
| `selective.front.floorBeamRise` | SelectiveLinkedProperties.cs:392 | aa6b06bf0 |
| `selective.front.headerHeight` | SelectiveLinkedProperties.cs:393 | aa6b06bf0 |
| `selective.front.levels` | SelectiveLinkedProperties.cs:447 | aa6b06bf0 |
| `selective.headerType` | SelectiveLinkedProperties.cs:479 | aa6b06bf0 |
| `selective.numberFronts` | SelectiveLinkedProperties.cs:504 | aa6b06bf0 |
| `selective.numberLevels` | SelectiveLinkedProperties.cs:505 | aa6b06bf0 |
| `selective.palletTolerance` | ProjectPropertyIds.cs:35 | aa6b06bf0 |
| `selective.post.peralte` | SelectiveLinkedProperties.cs:394 | aa6b06bf0 |
| `selective.post.railingBack` | SelectiveLinkedProperties.cs:420 | aa6b06bf0 |
| `selective.post.railingFront` | SelectiveLinkedProperties.cs:417 | aa6b06bf0 |
| `selective.postPeralte` | ProjectPropertyIds.cs:49 | aa6b06bf0 |
| `selective.postProfile` | SelectiveLinkedProperties.cs:473 | aa6b06bf0 |
| `selective.safety.botaLado` | SelectiveSafetyProperties.cs:17 | aa6b06bf0 |
| `selective.safety.botaVariante` | SelectiveLinkedProperties.cs:486 | aa6b06bf0 |
| `selective.safety.desviadorLado` | SelectiveSafetyProperties.cs:20 | aa6b06bf0 |
| `selective.safety.desviadorVariante` | SelectiveLinkedProperties.cs:488 | aa6b06bf0 |
| `selective.safety.lateralVariante` | SelectiveLinkedProperties.cs:487 | aa6b06bf0 |
| `selective.safety.parrillaCantidad` | SelectiveLinkedProperties.cs:430 | aa6b06bf0 |
| `selective.safety.parrillaFrontal` | SelectiveLinkedProperties.cs:509 | aa6b06bf0 |
| `selective.safety.parrillaLateral` | SelectiveLinkedProperties.cs:510 | aa6b06bf0 |
| `selective.safety.parrillaVariante` | SelectiveLinkedProperties.cs:485 | aa6b06bf0 |
| `selective.safety.topeContra` | SelectiveSafetyProperties.cs:23 | aa6b06bf0 |
| `selective.safety.topeDonde` | SelectiveSafetyProperties.cs:22 | aa6b06bf0 |
| `selective.safety.topeFrontal` | SelectiveLinkedProperties.cs:508 | aa6b06bf0 |
| `selective.safety.topeVariante` | SelectiveLinkedProperties.cs:484 | aa6b06bf0 |
| `selective.safetyCell.parrilla` | SelectiveLinkedProperties.cs:404 | aa6b06bf0 |
| `selective.safetyCell.tope` | SelectiveLinkedProperties.cs:403 | aa6b06bf0 |
| `selective.safetyPost.botaLado` | SelectiveSafetyProperties.cs:18 | aa6b06bf0 |
| `selective.safetyPost.lateralLado` | SelectiveSafetyProperties.cs:19 | aa6b06bf0 |
| `selective.safetyPostLevel.desviador` | SelectiveSafetyProperties.cs:21 | aa6b06bf0 |
| `selective.segment.length` | SelectiveLinkedProperties.cs:413 | aa6b06bf0 |
| `selective.segment.loaded` | SelectiveLinkedProperties.cs:414 | aa6b06bf0 |
| `selective.textScale` | SelectiveLinkedProperties.cs:427 | aa6b06bf0 |
| `selective.verticalClearance` | ProjectPropertyIds.cs:20 | aa6b06bf0 |

## Dinámico

| Propiedad declarada | Archivo y línea | Versión |
|---|---|---|
| `dynamic.cell.clear` | DynamicLinkedProperties.cs:148 | aa6b06bf0 |
| `dynamic.cell.guia` | DynamicSafetyProperties.cs:45 | aa6b06bf0 |
| `dynamic.cell.inOutPeralte` | DynamicLinkedProperties.cs:175 | aa6b06bf0 |
| `dynamic.cell.intermediatePeralte` | DynamicLinkedProperties.cs:176 | aa6b06bf0 |
| `dynamic.cell.palletFront` | DynamicLinkedProperties.cs:145 | aa6b06bf0 |
| `dynamic.cell.palletHeight` | DynamicLinkedProperties.cs:146 | aa6b06bf0 |
| `dynamic.cell.palletWeight` | DynamicLinkedProperties.cs:147 | aa6b06bf0 |
| `dynamic.dimensions` | DynamicLinkedProperties.cs:164 | aa6b06bf0 |
| `dynamic.dimensionsFrontal` | DynamicLinkedProperties.cs:165 | aa6b06bf0 |
| `dynamic.dimensionsLateral` | DynamicLinkedProperties.cs:166 | aa6b06bf0 |
| `dynamic.dimensionsPlanta` | DynamicLinkedProperties.cs:167 | aa6b06bf0 |
| `dynamic.drawRackName` | DynamicLinkedProperties.cs:163 | aa6b06bf0 |
| `dynamic.front.beamLength` | DynamicLinkedProperties.cs:169 | aa6b06bf0 |
| `dynamic.front.blank` | DynamicLinkedProperties.cs:170 | aa6b06bf0 |
| `dynamic.front.brakes` | DynamicLinkedProperties.cs:173 | aa6b06bf0 |
| `dynamic.front.depthStart` | DynamicLinkedProperties.cs:168 | aa6b06bf0 |
| `dynamic.front.firstLevel` | DynamicLinkedProperties.cs:144 | aa6b06bf0 |
| `dynamic.front.lanes` | DynamicLinkedProperties.cs:141 | aa6b06bf0 |
| `dynamic.front.levels` | DynamicLinkedProperties.cs:142 | aa6b06bf0 |
| `dynamic.front.palletsDeep` | DynamicLinkedProperties.cs:143 | aa6b06bf0 |
| `dynamic.front.roller` | DynamicLinkedProperties.cs:171 | aa6b06bf0 |
| `dynamic.front.rollerPitch` | DynamicLinkedProperties.cs:172 | aa6b06bf0 |
| `dynamic.front.slope` | DynamicLinkedProperties.cs:174 | aa6b06bf0 |
| `dynamic.fronts` | DynamicLinkedProperties.cs:140 | aa6b06bf0 |
| `dynamic.headerType` | DynamicLinkedProperties.cs:151 | aa6b06bf0 |
| `dynamic.manualHeight` | DynamicLinkedProperties.cs:155 | aa6b06bf0 |
| `dynamic.numberFronts` | DynamicLinkedProperties.cs:161 | aa6b06bf0 |
| `dynamic.numberLevels` | DynamicLinkedProperties.cs:162 | aa6b06bf0 |
| `dynamic.palletDepth` | DynamicLinkedProperties.cs:138 | aa6b06bf0 |
| `dynamic.post` | DynamicLinkedProperties.cs:154 | aa6b06bf0 |
| `dynamic.postPeralte` | DynamicLinkedProperties.cs:139 | aa6b06bf0 |
| `dynamic.reinforced` | DynamicLinkedProperties.cs:158 | aa6b06bf0 |
| `dynamic.reinforcement` | DynamicLinkedProperties.cs:159 | aa6b06bf0 |
| `dynamic.safety.botaLado` | DynamicSafetyProperties.cs:34 | aa6b06bf0 |
| `dynamic.safety.botaVariante` | DynamicSafetyProperties.cs:33 | aa6b06bf0 |
| `dynamic.safety.desviadorLado` | DynamicSafetyProperties.cs:39 | aa6b06bf0 |
| `dynamic.safety.desviadorLongitud` | DynamicSafetyProperties.cs:40 | aa6b06bf0 |
| `dynamic.safety.desviadorPrimerNivel` | DynamicSafetyProperties.cs:41 | aa6b06bf0 |
| `dynamic.safety.desviadorVariante` | DynamicSafetyProperties.cs:38 | aa6b06bf0 |
| `dynamic.safety.lateralVariante` | DynamicSafetyProperties.cs:36 | aa6b06bf0 |
| `dynamic.safetyPost.botaLado` | DynamicSafetyProperties.cs:35 | aa6b06bf0 |
| `dynamic.safetyPost.defensaEntrada` | DynamicSafetyProperties.cs:44 | aa6b06bf0 |
| `dynamic.safetyPost.defensaSalida` | DynamicSafetyProperties.cs:43 | aa6b06bf0 |
| `dynamic.safetyPost.lateralLado` | DynamicSafetyProperties.cs:37 | aa6b06bf0 |
| `dynamic.safetyPostLevel.desviador` | DynamicSafetyProperties.cs:42 | aa6b06bf0 |
| `dynamic.separatorCount` | DynamicLinkedProperties.cs:156 | aa6b06bf0 |
| `dynamic.separatorSpacing` | DynamicLinkedProperties.cs:157 | aa6b06bf0 |
| `dynamic.textScale` | DynamicLinkedProperties.cs:160 | aa6b06bf0 |

## Push Back

| Propiedad declarada | Archivo y línea | Versión |
|---|---|---|
| `pushback.cell.beamLength` | PushBackLinkedProperties.cs:150 | aa6b06bf0 |
| `pushback.cell.clear` | PushBackLinkedProperties.cs:141 | aa6b06bf0 |
| `pushback.cell.drawPallet` | PushBackLinkedProperties.cs:143 | aa6b06bf0 |
| `pushback.cell.fondo` | PushBackLinkedProperties.cs:142 | aa6b06bf0 |
| `pushback.cell.inOutBeam` | PushBackLinkedProperties.cs:145 | aa6b06bf0 |
| `pushback.cell.inOutPeralte` | PushBackLinkedProperties.cs:146 | aa6b06bf0 |
| `pushback.cell.intermediateBeam` | PushBackLinkedProperties.cs:147 | aa6b06bf0 |
| `pushback.cell.intermediatePeralte` | PushBackLinkedProperties.cs:148 | aa6b06bf0 |
| `pushback.cell.palletFront` | PushBackLinkedProperties.cs:138 | aa6b06bf0 |
| `pushback.cell.palletHeight` | PushBackLinkedProperties.cs:139 | aa6b06bf0 |
| `pushback.cell.palletWeight` | PushBackLinkedProperties.cs:140 | aa6b06bf0 |
| `pushback.cell.rearPeralte` | PushBackLinkedProperties.cs:149 | aa6b06bf0 |
| `pushback.cell.tope` | PushBackLinkedProperties.cs:144 | aa6b06bf0 |
| `pushback.centralSeparator` | PushBackLinkedProperties.cs:108 | aa6b06bf0 |
| `pushback.derivedHeight` | PushBackLinkedProperties.cs:121 | aa6b06bf0 |
| `pushback.dimensions` | PushBackLinkedProperties.cs:116 | aa6b06bf0 |
| `pushback.dimensionsFrontal` | PushBackLinkedProperties.cs:117 | aa6b06bf0 |
| `pushback.dimensionsLateral` | PushBackLinkedProperties.cs:118 | aa6b06bf0 |
| `pushback.dimensionsPlanta` | PushBackLinkedProperties.cs:119 | aa6b06bf0 |
| `pushback.drawRackName` | PushBackLinkedProperties.cs:115 | aa6b06bf0 |
| `pushback.front.blank` | PushBackLinkedProperties.cs:136 | aa6b06bf0 |
| `pushback.front.depthStart` | PushBackLinkedProperties.cs:134 | aa6b06bf0 |
| `pushback.front.firstLevel` | PushBackLinkedProperties.cs:135 | aa6b06bf0 |
| `pushback.front.lanes` | PushBackLinkedProperties.cs:131 | aa6b06bf0 |
| `pushback.front.levels` | PushBackLinkedProperties.cs:132 | aa6b06bf0 |
| `pushback.front.palletsDeep` | PushBackLinkedProperties.cs:133 | aa6b06bf0 |
| `pushback.fronts` | PushBackLinkedProperties.cs:104 | aa6b06bf0 |
| `pushback.gap` | PushBackLinkedProperties.cs:107 | aa6b06bf0 |
| `pushback.headerType` | PushBackLinkedProperties.cs:109 | aa6b06bf0 |
| `pushback.manualHeight` | PushBackLinkedProperties.cs:120 | aa6b06bf0 |
| `pushback.numberFronts` | PushBackLinkedProperties.cs:113 | aa6b06bf0 |
| `pushback.numberLevels` | PushBackLinkedProperties.cs:114 | aa6b06bf0 |
| `pushback.palletDepth` | PushBackLinkedProperties.cs:105 | aa6b06bf0 |
| `pushback.post` | PushBackLinkedProperties.cs:110 | aa6b06bf0 |
| `pushback.postPeralte` | PushBackLinkedProperties.cs:111 | aa6b06bf0 |
| `pushback.rackCell.beds` | PushBackLinkedProperties.cs:153 | aa6b06bf0 |
| `pushback.rackCell.runFondo` | PushBackLinkedProperties.cs:154 | aa6b06bf0 |
| `pushback.reinforced` | PushBackLinkedProperties.cs:122 | aa6b06bf0 |
| `pushback.reinforcement` | PushBackLinkedProperties.cs:123 | aa6b06bf0 |
| `pushback.safety.desviadorLongitud` | PushBackSafetyProperties.cs:31 | aa6b06bf0 |
| `pushback.safety.desviadorPrimerNivel` | PushBackSafetyProperties.cs:32 | aa6b06bf0 |
| `pushback.safety.desviadorVariante` | PushBackSafetyProperties.cs:30 | aa6b06bf0 |
| `pushback.safety.lateralVariante` | PushBackSafetyProperties.cs:28 | aa6b06bf0 |
| `pushback.safetyPost.defensaPosterior` | PushBackSafetyProperties.cs:27 | aa6b06bf0 |
| `pushback.safetyPost.lateralLado` | PushBackSafetyProperties.cs:29 | aa6b06bf0 |
| `pushback.safetyPostLevel.desviador` | PushBackSafetyProperties.cs:33 | aa6b06bf0 |
| `pushback.separatorCount` | PushBackLinkedProperties.cs:124 | aa6b06bf0 |
| `pushback.separatorSpacing` | PushBackLinkedProperties.cs:125 | aa6b06bf0 |
| `pushback.side.botaLado` | PushBackSafetyProperties.cs:24 | aa6b06bf0 |
| `pushback.side.botaVariante` | PushBackSafetyProperties.cs:23 | aa6b06bf0 |
| `pushback.side.structure` | PushBackLinkedProperties.cs:127 | aa6b06bf0 |
| `pushback.side.topeSaque` | PushBackLinkedProperties.cs:129 | aa6b06bf0 |
| `pushback.side.topeVariante` | PushBackLinkedProperties.cs:128 | aa6b06bf0 |
| `pushback.sidePost.botaLado` | PushBackSafetyProperties.cs:25 | aa6b06bf0 |
| `pushback.sidePost.defensa` | PushBackSafetyProperties.cs:26 | aa6b06bf0 |
| `pushback.textScale` | PushBackLinkedProperties.cs:112 | aa6b06bf0 |
| `pushback.tolerance` | PushBackLinkedProperties.cs:106 | aa6b06bf0 |
| `pushback.twoWay` | PushBackLinkedProperties.cs:103 | aa6b06bf0 |

## Torre de picking

| Propiedad declarada | Archivo y línea | Versión |
|---|---|---|
| `picktower.cell.guia` | PickTowerSafetyProperties.cs:63 | a3ef02fbe |
| `picktower.cell.pallets` | PickTowerLinkedProperties.cs:152 | a3ef02fbe |
| `picktower.crossTunnelBeam` | PickTowerLinkedProperties.cs:142 | a3ef02fbe |
| `picktower.dimensions` | PickTowerLinkedProperties.cs:167 | a3ef02fbe |
| `picktower.dimensionsFrontal` | PickTowerLinkedProperties.cs:168 | a3ef02fbe |
| `picktower.dimensionsLateral` | PickTowerLinkedProperties.cs:169 | a3ef02fbe |
| `picktower.dimensionsPlanta` | PickTowerLinkedProperties.cs:170 | a3ef02fbe |
| `picktower.drawPallets` | PickTowerLinkedProperties.cs:131 | a3ef02fbe |
| `picktower.floors.has` | PickTowerLinkedProperties.cs:173 | a3ef02fbe |
| `picktower.floors.joists` | PickTowerLinkedProperties.cs:175 | a3ef02fbe |
| `picktower.floors.peralte` | PickTowerLinkedProperties.cs:174 | a3ef02fbe |
| `picktower.floors.railHeight` | PickTowerLinkedProperties.cs:177 | a3ef02fbe |
| `picktower.floors.rails` | PickTowerLinkedProperties.cs:176 | a3ef02fbe |
| `picktower.front.width` | PickTowerLinkedProperties.cs:149 | a3ef02fbe |
| `picktower.frontWidth` | PickTowerLinkedProperties.cs:127 | a3ef02fbe |
| `picktower.fronts` | PickTowerLinkedProperties.cs:126 | a3ef02fbe |
| `picktower.hasTunnel` | PickTowerLinkedProperties.cs:138 | a3ef02fbe |
| `picktower.header.height` | PickTowerLinkedProperties.cs:158 | a3ef02fbe |
| `picktower.headerDepth` | PickTowerLinkedProperties.cs:135 | a3ef02fbe |
| `picktower.headerType` | PickTowerLinkedProperties.cs:132 | a3ef02fbe |
| `picktower.headersA` | PickTowerLinkedProperties.cs:133 | a3ef02fbe |
| `picktower.headersB` | PickTowerLinkedProperties.cs:134 | a3ef02fbe |
| `picktower.height` | PickTowerLinkedProperties.cs:137 | a3ef02fbe |
| `picktower.level.elevation` | PickTowerLinkedProperties.cs:146 | a3ef02fbe |
| `picktower.level.floor` | PickTowerLinkedProperties.cs:180 | a3ef02fbe |
| `picktower.palletDepth` | PickTowerLinkedProperties.cs:129 | a3ef02fbe |
| `picktower.palletFront` | PickTowerLinkedProperties.cs:128 | a3ef02fbe |
| `picktower.palletHeight` | PickTowerLinkedProperties.cs:130 | a3ef02fbe |
| `picktower.post` | PickTowerLinkedProperties.cs:161 | a3ef02fbe |
| `picktower.reinforced` | PickTowerLinkedProperties.cs:164 | a3ef02fbe |
| `picktower.safety.botaLado` | PickTowerSafetyProperties.cs:46 | a3ef02fbe |
| `picktower.safety.botaVariante` | PickTowerSafetyProperties.cs:45 | a3ef02fbe |
| `picktower.safety.desviadorLado` | PickTowerSafetyProperties.cs:51 | a3ef02fbe |
| `picktower.safety.desviadorLongitud` | PickTowerSafetyProperties.cs:52 | a3ef02fbe |
| `picktower.safety.desviadorPrimerNivel` | PickTowerSafetyProperties.cs:53 | a3ef02fbe |
| `picktower.safety.desviadorVariante` | PickTowerSafetyProperties.cs:50 | a3ef02fbe |
| `picktower.safety.lateralVariante` | PickTowerSafetyProperties.cs:48 | a3ef02fbe |
| `picktower.safetyPost.botaLado` | PickTowerSafetyProperties.cs:47 | a3ef02fbe |
| `picktower.safetyPost.defensaA` | PickTowerSafetyProperties.cs:59 | a3ef02fbe |
| `picktower.safetyPost.defensaB` | PickTowerSafetyProperties.cs:60 | a3ef02fbe |
| `picktower.safetyPost.lateralLado` | PickTowerSafetyProperties.cs:49 | a3ef02fbe |
| `picktower.safetyPostLevel.desviador` | PickTowerSafetyProperties.cs:56 | a3ef02fbe |
| `picktower.separatorDepth` | PickTowerLinkedProperties.cs:136 | a3ef02fbe |
| `picktower.through.pallets` | PickTowerLinkedProperties.cs:155 | a3ef02fbe |
| `picktower.tunnelBeam` | PickTowerLinkedProperties.cs:141 | a3ef02fbe |
| `picktower.tunnelClear` | PickTowerLinkedProperties.cs:140 | a3ef02fbe |
| `picktower.tunnelWidth` | PickTowerLinkedProperties.cs:139 | a3ef02fbe |
| `picktower.upperHeaderDepth` | PickTowerLinkedProperties.cs:143 | a3ef02fbe |

## Cantilever

| Propiedad declarada | Archivo y línea | Versión |
|---|---|---|
| `cantilever.baseFollows` | CantileverLinkedProperties.cs:112 | aa6b06bf0 |
| `cantilever.baseFrontPlate` | CantileverLinkedProperties.cs:115 | aa6b06bf0 |
| `cantilever.baseGusset` | CantileverLinkedProperties.cs:117 | aa6b06bf0 |
| `cantilever.baseLength` | CantileverLinkedProperties.cs:114 | aa6b06bf0 |
| `cantilever.baseRearPlate` | CantileverLinkedProperties.cs:116 | aa6b06bf0 |
| `cantilever.baseSection` | CantileverLinkedProperties.cs:113 | aa6b06bf0 |
| `cantilever.bottomPlatePitch` | CantileverLinkedProperties.cs:124 | aa6b06bf0 |
| `cantilever.braceDiameter` | CantileverLinkedProperties.cs:128 | aa6b06bf0 |
| `cantilever.braceKind` | CantileverLinkedProperties.cs:127 | aa6b06bf0 |
| `cantilever.braceSection` | CantileverLinkedProperties.cs:129 | aa6b06bf0 |
| `cantilever.centralGap` | CantileverLinkedProperties.cs:132 | aa6b06bf0 |
| `cantilever.clear` | CantileverLinkedProperties.cs:105 | aa6b06bf0 |
| `cantilever.columnBottomPlate` | CantileverLinkedProperties.cs:111 | aa6b06bf0 |
| `cantilever.columnPitch` | CantileverLinkedProperties.cs:123 | aa6b06bf0 |
| `cantilever.columnSection` | CantileverLinkedProperties.cs:110 | aa6b06bf0 |
| `cantilever.connectionAboveBase` | CantileverLinkedProperties.cs:121 | aa6b06bf0 |
| `cantilever.connectionPitch` | CantileverLinkedProperties.cs:120 | aa6b06bf0 |
| `cantilever.doubleFace` | CantileverLinkedProperties.cs:101 | aa6b06bf0 |
| `cantilever.firstPunch` | CantileverLinkedProperties.cs:104 | aa6b06bf0 |
| `cantilever.levels` | CantileverLinkedProperties.cs:100 | aa6b06bf0 |
| `cantilever.manualHeight` | CantileverLinkedProperties.cs:103 | aa6b06bf0 |
| `cantilever.panelCount` | CantileverLinkedProperties.cs:130 | aa6b06bf0 |
| `cantilever.panelHeight` | CantileverLinkedProperties.cs:131 | aa6b06bf0 |
| `cantilever.plantaArms` | CantileverLinkedProperties.cs:107 | aa6b06bf0 |
| `cantilever.plantaBraces` | CantileverLinkedProperties.cs:108 | aa6b06bf0 |
| `cantilever.punchDiameter` | CantileverLinkedProperties.cs:118 | aa6b06bf0 |
| `cantilever.punchEndOffset` | CantileverLinkedProperties.cs:119 | aa6b06bf0 |
| `cantilever.rearPlateEndOffset` | CantileverLinkedProperties.cs:122 | aa6b06bf0 |
| `cantilever.separatorSection` | CantileverLinkedProperties.cs:126 | aa6b06bf0 |
| `cantilever.side` | CantileverLinkedProperties.cs:102 | aa6b06bf0 |
| `cantilever.spacing` | CantileverLinkedProperties.cs:99 | aa6b06bf0 |
| `cantilever.stations` | CantileverLinkedProperties.cs:98 | aa6b06bf0 |
| `cantilever.topClearFactor` | CantileverLinkedProperties.cs:106 | aa6b06bf0 |

## Plantillas

| Propiedad declarada | Archivo y línea | Versión |
|---|---|---|
| `template.frente.floorBeam` | SystemTemplateLinkedProperties.cs:88 | aa6b06bf0 |
| `template.frente.floorBeamRise` | SystemTemplateLinkedProperties.cs:89 | aa6b06bf0 |
| `template.frente.levels` | SystemTemplateLinkedProperties.cs:90 | aa6b06bf0 |
| `template.level.backBeam` | SystemTemplateLinkedProperties.cs:95 | aa6b06bf0 |
| `template.level.beam` | SystemTemplateLinkedProperties.cs:94 | aa6b06bf0 |
| `template.level.beamLength` | SystemTemplateLinkedProperties.cs:97 | aa6b06bf0 |
| `template.level.beamPeralte` | SystemTemplateLinkedProperties.cs:96 | aa6b06bf0 |
| `template.level.clear` | SystemTemplateLinkedProperties.cs:98 | aa6b06bf0 |
| `template.level.palletCount` | SystemTemplateLinkedProperties.cs:93 | aa6b06bf0 |
| `template.level.palletFront` | SystemTemplateLinkedProperties.cs:91 | aa6b06bf0 |
| `template.level.palletHeight` | SystemTemplateLinkedProperties.cs:92 | aa6b06bf0 |
| `template.level.parrilla` | SystemTemplateLinkedProperties.cs:99 | aa6b06bf0 |
| `template.level.tope` | SystemTemplateLinkedProperties.cs:100 | aa6b06bf0 |
