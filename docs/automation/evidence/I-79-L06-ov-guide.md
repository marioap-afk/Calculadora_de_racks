# I-79 Lote 6: guía de la Owner Validation

- **Candidato:** `2aa6cdd13a74ce2db1d34f4fffcacb74b272cede` (rama `feature/i79-l06-las-camas-de-los-carriles`).
- **Qué se prueba:** cada carril de la torre es una **cama de RackCad** (la misma de la «Cama» suelta) y entra al **BOM** de la torre con sus
  piezas: riel, tope, rodillos y, en el Dinámico, frenos (uno menos que las posiciones). El dibujo de la torre no cambia. Son cinco casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión, con un solo DLL y en un dibujo nuevo (salvo OV-05, en una copia de un dibujo tuyo).
- **Orden:** haz los casos en este orden.
- **Si algo falla:** anota el caso y el texto exacto, y sigue con el siguiente.
- **Este DLL ya incluye los Lotes 1 a 5.** Sus guías se pueden hacer con este mismo DLL. Lo único distinto: el BOM de una torre trae, después
  de la línea de cabeceras, sus camas (el OV-04 del Lote 4 sigue igual para la línea de cabeceras).
- **Recorrido antes:** las pruebas de la torre, la suite completa de Core y la CI pasaron sobre el Candidato; una revisión independiente no encontró nada que dañe dibujos, y lo que encontró está corregido (D-52); la prueba de sensibilidad detectó los errores puestos a propósito. **No se hizo prueba de humo en AutoCAD**: esta sesión no manejó la pantalla. Esta guía es la primera vez
  que se ve en AutoCAD.

## 1. Preparación

1. Cierra del todo cualquier AutoCAD que tenga cargado otro DLL de RackCad. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` › `D:\i79-l06-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Si pregunta, «Load Once». Su SHA-256 es `36A26E7242AE53E782412A1A291EF6C571A68E16CC051A3B66A1BE3BF15B0866`. Si no coincide, el DLL no es el de este Candidato.
3. Escribe `RACKCAD`. En la ventana, «Nuevo» › tarjeta «Torre de picking». Deja el «Nombre» en blanco e inserta la torre del ejemplo con
   todas las vistas («Insertar en el dibujo…» y un punto). Es «Torre 1».

## 2. Casos

### OV-01. Las camas de la torre del ejemplo en el BOM
1. En la ventana, página «BOM». Despliega «Torre 1».

Debe verse, después de «Línea de cabeceras de la torre (684" de fondo)» (21 veces, como en el Lote 4), tres componentes de cama:
- «Cama de Dinámico de 192" (4 posiciones)», **40** veces (nivel 1: 20 frentes × 2 carriles);
- «Cama de Push Back de 294"», **80** veces (niveles 2 y 3: 20 frentes × 4 carriles);
- «Cama de Dinámico de 633" (13 posiciones)», **20** veces (nivel 4, a la izquierda).

Está mal si: falta una cama, sobra una, o las cantidades no son esas.

### OV-02. Las piezas de una cama
1. En el mismo BOM, mira las piezas de cada cama.

Debe verse, por cama:
- la de Dinámico de 192": un riel de 192", un tope, 85 rodillos de 1.9" y **3 frenos** (4 posiciones, un freno menos);
- la de Push Back de 294": un riel de 294", un tope, 144 rodillos de 1.9" y **ningún freno**;
- la de Dinámico de 633": un riel de 633", un tope, 283 rodillos de 1.9" y **12 frenos** (13 posiciones).

Y en el total de piezas: 140 rieles (uno por cama), 140 topes, 20,580 rodillos y 360 frenos (40 × 3 + 20 × 12).

**Una pregunta para ti:** la cama suelta de RackCad cuenta **un riel** por cama, y la torre cuenta igual. Si una cama real lleva **dos
rieles** (uno por lado de la tarima), anótalo: se corrige en la cama y la torre lo hereda.

Está mal si: una cama no trae piezas, el Push Back trae frenos, o los frenos no son uno menos que las posiciones.

### OV-03. Una cama suelta igual da lo mismo
1. En la ventana, «Nuevo» › «Cama en esta ventana». «Tipo de cama»: Dinámico; «Profundidad de la cama»: 192; «Profundidad de tarima»: 48;
   el «Rodillo» de siempre (1.9"); «Paso de rodillos» y «Freno cada N rodillos» vacíos.
2. Mira la cuenta de la cama.

Debe verse: «85 rodillos · 3 frenos», los mismos que la cama de Dinámico de 192" del OV-02. No hace falta insertarla.

Está mal si: la cama suelta da otra cuenta: la torre y la cama deben usar la misma regla.

### OV-04. Cambiar un carril cambia sus camas
1. En la lista, «Torre 1» › «Editar aquí». En el nivel 1, cambia el carril de la izquierda a «Célula de picking» (deja 4 posiciones).
2. «Actualizar en el dibujo». Mira la página «BOM».

Debe verse: «Cama de célula de picking de 196"» 20 veces, con un riel de 196", un tope, rodillos y ningún freno, y «Cama de Dinámico de
192" (4 posiciones)» 20 veces (solo queda la de la derecha). Las demás camas no cambian. El dibujo de la torre se ve como antes, salvo el
carril que cambiaste.

Está mal si: la célula trae frenos, o las demás camas cambian.

### OV-05. Tus dibujos de siempre no cambian
1. Abre una **copia** de un dibujo tuyo que tenga racks de RackCad (Selectivo, Dinámico, Push Back…). Nunca el original.
2. Mira la lista de la ventana y la página «BOM», y escribe `RACKBOMTOTAL`.

Debe verse lo mismo que con tu DLL de siempre: los mismos racks, grupos y cantidades; las camas del Dinámico y del Push Back, como siempre.

Está mal si: un rack falta, cambia de grupo o de cantidades, o sale algún error. Cierra la copia sin guardar.

## 3. Al terminar

Cierra el dibujo nuevo sin guardar, o guárdalo con otro nombre si quieres conservar la torre. La Owner Validation y la integración en main son
tuyas: anota el resultado de cada caso.
