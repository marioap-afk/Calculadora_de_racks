# Revisión de arquitectura: los marcos rígidos (I-88) y el acero de los túneles de la torre (I-79-L16)

- **Fecha:** 2026-12-23.
- **Árbol revisado:** rama `feature/i79-l16-vigas-columnas-marcos` en `7a2e993f6`, que trae `main` hasta I-88 (`2e47ceecc`) y el Lote 16 de la
  torre (Candidato `c0e4526ee`).
- **Pedida por el Owner**, tras su prueba del Lote 16: «Siento que no funciona bien lo de los marcos rígidos tanto en los pickings como su motor
  […] creo que es algo muy intuitivo que simplemente se respeta la altura libre o el nivel del suelo de las cabeceras, no debería ser tan difícil», y
  «Errores básicos, no se genera un borrador visible en la interfaz de rackcad».
- **Qué es:** un registro de hallazgos y una propuesta. No cambia código ni decide por el Owner; las decisiones abiertas están en el §6.
- **Método:** lectura del código de la torre y de la ventana por la sesión de I-79, y una lectura independiente del motor de I-88 por un revisor que
  no escribió ese código. Cada hallazgo lleva su archivo y línea; lo que es inferencia lo dice.

## 1. Resumen

Los dos problemas que vio el Owner tienen causa de arquitectura, no de detalle:

1. **En la torre, la altura de los túneles no es un solo dato.** Un nivel de las camas puede mover el acero (T-2, T-3), y entonces se rompe la unión del
   túnel central con los transversales (T-4). Por eso falla justo la combinación que el Owner fabrica: W21 en los túneles y W24 en la transferencia.
   La regla venía de cuando la viga del túnel era solo un número.
2. **El motor de marcos no tiene un «nivel».** Mide desde la parte de abajo de las placas base, no desde el piso. Su «Libre» incluye las uniones,
   aunque su decisión diga otra cosa, y editar una unión mueve todo el marco (M-1 a M-4). Por eso la torre rehace las alturas por fuera (M-7).
3. **En la ventana, los cinco sistemas nuevos no crean borrador** (V-1): la torre, el mezzanine, la viga, la columna y el marco.

La propuesta (§6) tiene tres partes:

- una sola altura, el **piso de las cabeceras**, de la que cuelga todo el acero de los túneles;
- un motor de marcos que reciba ese nivel y diga lo que queda libre;
- los sistemas nuevos como borradores.

## 2. Lo que el Owner espera

Un túnel con marcos se define con **una sola altura**, que el usuario fija de una de dos maneras:

- **Por el alto libre:** lo que pide debajo del acero. El acero cuelga de ahí hacia arriba y sus cabeceras empiezan donde termina el acero.
- **Por el piso de las cabeceras:** donde empiezan los postes de arriba. El acero cuelga de ese piso, y lo que queda libre debajo es lo que dé.

Todo el acero de los túneles (marcos del central, marcos de transferencia y marcos de los transversales) tiene su parte de arriba en ese piso. Una viga
más honda cuelga más abajo, con su aviso; nada sube ni baja por un nivel de las camas. Un nivel que cae dentro del acero no pasa sobre el túnel, igual
que hoy no pasa uno que cae dentro del alto libre.

## 3. Hallazgos en la torre (I-79-L16)

### T-1. Hay nueve números para una sola altura

La altura a la que empieza lo de arriba de los túneles está repartida en: `TunnelClear`, `TunnelBeam`, `CrossTunnelBeam`, `TunnelTop` y
`CrossTunnelTop` (`src/RackCad.Domain/Systems/PickTower/PickTowerRack.cs:320`, `:323`); `PickTowerStand.Base` y `Drop` del túnel central y de los
transversales (`src/RackCad.Application/Systems/PickTower/PickTowerLayout.cs:60`, `:224-254`); `CentralTop` y `AcrossTop` del plan del acero
(`PickTowerSteelPlan.cs:204`, `:207`), y el `Drop` guardado de cada túnel transversal (`PickTowerSteelSizes.cs:60-64`). Con el acero encendido,
`TunnelBeam` y `CrossTunnelBeam` valen siempre lo mismo (`PickTowerSteelSizes.cs:54-58`): solo se separan cuando un nivel baja uno de los dos túneles.

**Por qué importa:** cada número tiene su regla y su mensaje. El Owner piensa en uno solo.

### T-2. Un nivel de las camas mueve el acero

`PickTowerLayout.Stands` (`PickTowerLayout.cs:224-254`) busca el larguero más bajo de los niveles que pasan sobre cada túnel y, si queda abajo de donde
termina la viga, **baja los postes y la viga del túnel hasta él**. La regla es del Lote 7, cuando la viga del túnel era un número sin acero detrás:
adaptar la viga a los niveles era razonable. Con marcos reales invierte la prioridad. El alto libre deja de mandar, el acero de los transversales baja
6.34" en la torre de ejemplo y el del central no, y la unión se rompe (T-4).

**Por qué importa:** es la causa del error rojo que vio el Owner con W21 y W24, que es justo como fabrica sus túneles.

### T-3. «Bajo el túnel» se mide contra el alto libre, no contra donde termina el acero

`PickTowerLayout.IsUnderTunnel` (`PickTowerLayout.cs:422`) dice que un nivel va bajo el túnel solo si su cama queda abajo del **alto libre**
(86.6"). El nivel 1 de la torre de ejemplo, a 109", queda dentro del acero (de 86.6" a 111.1"), pero cuenta como un nivel que pasa sobre el túnel. Por
eso T-2 lo toma y baja el acero.

**Por qué importa:** con el piso de las cabeceras como referencia (§2), ese nivel quedaría bajo el túnel, como cualquier nivel dentro del alto libre, y
no movería nada.

### T-4. La unión falla por alturas que el propio modelo separa

`TransferFrame.CheckJoints` (`PickTowerSteelPlan.cs:684-693`) da error si `CentralTop` y `AcrossTop` no coinciden. Solo dejan de coincidir por T-2.
El marco de transferencia es de los dos túneles a la vez: sus postes de arriba son de un túnel transversal, así que baja con él, y le llegan las vigas
del central, que se quedan arriba.

**Por qué importa:** el error no habla de la unión, sino de un nivel. Con una sola altura (§2) no puede ocurrir.

### T-5. Una causa, tres mensajes con cifras distintas

Con el nivel 1 a 109" la torre da un error y dos avisos que vienen de la misma causa (`PickTowerSteelPlan.cs:308`, `:311`, `:692`;
`PickTowerRules.cs:285-293`). Las cifras de lo libre no coinciden: «quedan 80.26" libres» se calcula con la viga más honda de todas
(`PickTowerLayout.cs:253`) y «bajo sus marcos quedan 84.06"» con la de cada marco.

**Por qué importa:** el Owner no entendió los mensajes («No entiendo eso»).

### T-6. Valores calculados guardados como datos del rack

`PickTowerSteelSizes.Settled` (`PickTowerSteelSizes.cs:33-67`) escribe en el rack `TunnelWidth`, `TunnelBeam`, `CrossTunnelBeam` y el `Drop` de cada
túnel transversal, que con el acero encendido dejan de ser datos y pasan a ser resultados. Los demás cálculos los leen como si los hubiera escrito el
usuario.

**Por qué importa:** son dos fuentes de verdad. Toda regla nueva tiene que recordar llamar a `Settled` antes, y un valor guardado viejo se puede leer
como bueno (la revisión independiente del Lote 16 ya encontró casos así, D-186 a D-196).

### T-7. La única palanca de alturas es global y solo para la transferencia

«Bajo los marcos de transferencia: Respeta el alto libre / Más bajo, con aviso» (`PickTowerPageViewModel.Steel.cs:183-191`) decide si la viga más honda
sube a todas o cuelga. No hay forma de decir «el piso de las cabeceras va a tal altura».

## 4. Hallazgos en el motor de I-88

Lectura independiente del motor; las afirmaciones principales se comprobaron después en el código.

### M-1. El cero del marco no es el piso

Las alturas del marco suben desde la parte de abajo de las placas base (`src/RackCad.Domain/Systems/SteelFrames/SteelFrame.cs:8`). El grout
(1.5" por omisión, `SteelColumnEditing.cs:37`, `:42`) queda debajo del cero y no cuenta. La vista frontal dibuja el piso en −grout, pero mide desde 0
(`src/RackCad.UI/VentanaRackCad/SteelFramePictures.cs:91`, `:101-102`). Un «Libre 120» queda a 121.5" de la línea de piso que se ve. En la torre,
el marco se pone con su cero en el piso de la torre, así que el grout queda bajo el piso (`PickTowerSteelViews.cs:42`; es inferencia del revisor que
se dibuje).

### M-2. «Libre» no es lo que dice su decisión, y es una sola cifra para todo el claro

D-78 de I-88 dice que «Libre» va «hasta la viga» (`docs/automation/decisions/I-88.md:299`). El código mide hasta lo más bajo de las uniones: placas
de extremo, cartabones, asientos, ménsulas y placas de patín (`SteelFrame.cs:26`; `SteelFrameParts.cs:259`, `:279-288`). Es una sola cifra: un
cartabón junto a la columna baja el «Libre» de todo el claro, también en el centro.

### M-3. Con «Libre», editar una unión mueve todo el marco

En el modo «Libre», la parte de arriba de la viga es lo escrito + el peralte + lo que cuelga, en dos pasadas con un supuesto de 48"
(`SteelFrameParts.cs:163-178`). Cambiar el peralte, una placa, un cartabón o un asiento sube la viga y las dos columnas. El marco por omisión ya trae
cartabón (`SteelFrameEditing.cs:28`). Las vistas de antes y después de un arreglo alinean las dos partes de arriba, así que el cambio no se ve
(`SteelFrameDetails.cs:185`).

### M-4. Saltos que el usuario no pidió

- Con la viga sobre la columna, un cartabón bajo la tapa, aunque sea chico, hace saltar lo que cuelga de 0 a placa + tapa + cartabón
  (`SteelFrameParts.cs:282`).
- Que la viga vaya «sobre la columna» no se declara: se adivina por sus barrenos cuando su extremo no lo dice (`SteelFrameEnds.cs:95-101`).
  Al cambiar, cada columna cambia en peralte + placa de apoyo + «sigue arriba» (`SteelFrameParts.cs:139`). D-99 de I-88 registra un cambio así por
  accidente.

### M-5. El asiento sigue a la viga para la que se hizo la columna

El marco sube el asiento de la columna a la parte de arriba de su viga (`SteelFrameParts.cs:141-143`), pero lo arma con la viga que la columna trae
(`SteelColumnParts.cs:351-353`). Con otra viga en el marco, la unión sale «no coincide» (`SteelFrameCheck.cs:180-183`). Es coherente con D-80
(«cada pieza entera, como su página la hace»), pero quien cambia la viga del marco tiene que rehacer la columna.

### M-6. Tres maneras de calcular lo que cuelga bajo la viga

`UnderOf` en el marco (`SteelFrameParts.cs:279-288`), `NearOf` en los detalles (`SteelFrameDetails.cs:70`) y las de la torre, que solo miran
placas (`PickTowerSteelSizes.cs:107-112`; `PickTowerSteelPlan.cs:526-530`). Pueden no coincidir.

### M-7. Lo que el motor no puede decir, y por eso la torre lo rehace

No puede decir:

- una altura desde el piso;
- una altura compartida con otros marcos (un nivel);
- una columna que termina abajo de la viga de su lado (`SteelFrameRules.cs:52`);
- una altura guardada en la plantilla (ADR-0087 §11).

Para saber cuánto cuelga un marco, la torre arma uno de usar y tirar, de 240" por 200" (`PickTowerSteelSizes.cs:101-105`). Luego arma cada marco
dos o tres veces: sin atiesadores para la punta, con ellos, y otra vez para el error (`PickTowerSteelPlan.cs:412-414`, `:630-638`, `:760-761`).

### M-8. Números fijos sin nombre

Hay números fijos sin nombre en `SteelFrameParts.cs` (48, 60, 2 y −3: `:133`, `:141`, `:178`, `:199`), en `SteelFrameEnds.cs:63-66`, `:145`, en
`SteelFrameRules.cs:20-25` y en `SteelFrameDetails.cs:70-71`. Las reglas de libre mínimo (24") y de «no pasa una persona» (78") no cuentan el grout
(`SteelFrameRules.cs:63`, `:122`). Lo pendiente de I-88 sigue en `docs/ideas-futuras.md:2668-2679`.

## 5. Hallazgos en la ventana

### V-1. Los sistemas nuevos no crean borrador

Solo seis sistemas entran al modelo de borradores de «Nuevo» (`src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.Drafts.cs:275-306`): Selectivo,
Dinámico, Cama, Cantilever, Push Back y Cabecera. Cada «Nuevo» de esos crea un «Borrador N» en la columna lateral (`RackCadDrafts.cs:169-170`), que
se ve, se puede tener varias veces y avisa al cerrar el dibujo. La torre, el mezzanine, la viga, la columna y el marco rígido son, cada uno, **una sola
página** de la ventana (`RackCadWindowViewModel.cs:19-44`, `RackCadWindowViewModel.SteelFrame.cs:34-41`): no aparecen como borrador, no se pueden
tener dos nuevos a la vez, y lo que no se ha insertado no se ve en ninguna lista.

**Por qué importa:** es el «no se genera un borrador visible» del Owner. Cada sistema nuevo copió la forma de una página en lugar de entrar al modelo
de borradores, que ya resuelve esto para los otros seis. Cada uno repite además su propio estado de «sin escribir» (`SteelFrameDraftState`,
`PickTowerDraftState`).

## 6. Propuesta

### 6.1 La regla

1. **Una sola altura manda en los túneles: el piso de las cabeceras.** Se fija por el alto libre (el piso queda en alto libre + peralte de las vigas
   de los túneles) o se escribe.
2. **Todo el acero de los túneles tiene su parte de arriba en ese piso:** los marcos del central, de transferencia y de los transversales. Una viga
   más honda cuelga más abajo, con un aviso de lo que queda libre bajo ella. La unión «Recortada, al ras» queda siempre al ras; la de «Al alma» baja
   las vigas que llegan por lo que pide el patín, como hoy.
3. **Los niveles se acomodan al acero, nunca al revés.** Un nivel cuya cama cae abajo del piso de las cabeceras no pasa sobre los túneles: cambia la
   prueba de `IsUnderTunnel` del alto libre al piso. La torre dice cuántas posiciones se pierden y a qué altura subirlo. `Stands` deja de mover el
   acero cuando el acero está encendido.
4. **Un solo mensaje por causa,** con la cifra de cada viga.

### 6.2 El motor

1. **Un nivel explícito.** El marco se pone con «la parte de arriba de su viga en Z», sobre un piso que se dice, y devuelve lo que queda libre bajo
   cada cosa. La torre (y luego el mezzanine) lo usa en lugar de armar marcos de usar y tirar.
2. **Una sola definición de «Libre»,** escrita en una decisión, con una sola función de lo que cuelga, que usen el marco, sus detalles y la torre.
3. **«Sobre la columna» se declara,** no se adivina por los barrenos.
4. **En el modo «Libre», un arreglo de una unión dice que mueve la viga** y cuánto, antes de aplicarlo.

### 6.3 La ventana

La torre, el mezzanine, la viga, la columna y el marco entran al modelo de borradores de «Nuevo» (`RackCadDrafts`): «Borrador N» en la columna,
varios a la vez y su aviso al cerrar. El mezzanine es de la sesión de I-78: su parte va allá o en la integración.

### 6.4 El orden

| Paso | Qué | Dónde |
|---|---|---|
| 1 | El motor con su nivel y una sola definición de «Libre» (§6.2) | Una iniciativa nueva desde `main`, porque I-88 ya está ahí |
| 2 | Los sistemas nuevos como borradores (§6.3) | Desde `main`; la torre y el mezzanine, cuando estén en `main` |
| 3 | La torre con una sola altura (§6.1) | Un lote nuevo de la torre, encima del paso 1 |
| 4 | Owner Validation e integración | Del Owner |

### 6.5 La integración en main

La torre no está en `main`: sus dieciséis lotes están en ramas apiladas, y la última mezcla con `main` tuvo 26 conflictos de censos. Integrar la
torre **hasta el Lote 15**, sin el acero, dejaría los pasos 1 a 3 trabajando sobre `main` y frenaría que la rama se aleje. El Lote 16 no conviene
integrarlo como está: llevaría a `main` justo las reglas de alturas que esta revisión propone cambiar. Integrar es decisión del Owner, igual que su
Owner Validation.

### 6.6 Lo que decide el Owner

1. Si la regla del §6.1 es la correcta.
2. Desde dónde se mide la altura de un marco: desde el piso (contando el grout) o desde la placa base, como hoy.
3. Un nivel que cae dentro del acero: ¿se quita sobre los túneles, con aviso, o la torre da error y pide subirlo?
4. Si se integra en `main` la torre hasta el Lote 15 antes de arreglar.
