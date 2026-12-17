# Plantillas de cabecera sin diagonales: guía de la Owner Validation

- **Commit que se valida:** `72e64aca18528a41d2b2ceae14cfa9b79714143d`, rama `fix/plantilla-cabecera-claro-corto`.
- **Qué se prueba:** que una plantilla de dibujo de cabecera, puesta en un poste más alto, crece **con sus diagonales**. Antes crecía con paneles enteros sin ellas.
- **Quién:** el Owner, en AutoCAD 2025. Son cinco casos en un dibujo nuevo, y uno opcional con un dibujo hecho con el DLL anterior.
- **Orden:** haz los casos seguidos. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y lo que salió, y sigue con el siguiente.
- **De dónde salen los números:** los da el código de este mismo DLL, recorrido paso a paso sin abrir AutoCAD.

## 1. Cargar el DLL

1. Cierra AutoCAD del todo y ábrelo con un **dibujo nuevo en pulgadas** (`INSUNITS` = 1). No uses un plano de trabajo.
2. `NETLOAD`, elige este archivo y, si pregunta, «Load Once»:

```text
D:\fix-claro-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
SHA-256  e230fbcb9fccae25be5ba538f0c7ceae645b77736f541b48d891a870b45b6996
```

3. Escribe `RACKCAD`: se abre la ventana.

**Este DLL** lleva el Lote 20 (con lo que traía de los anteriores) y este arreglo. No lleva el BOM con fórmulas de Dinámico, Push Back y Cantiléver, ni los racks de
2 de fondo: esos siguen en el DLL de la guía única.

**Gestos que se repiten:**

- **Nuevo rack X.** «Nuevo» › «Selectivo en esta ventana» (o el botón «… en esta ventana» del Dinámico o del Push Back). Escribe X en «Nombre del rack» y pulsa
  Tab. Si hay un borrador abierto, pulsa antes «Todos los borradores».
- **Insertar todas.** «Insertar en el dibujo…», el botón «Insertar con …» y un clic por vista.
- **Cerrar X.** «Volver a leer la lista», elige X y «Cerrar el editor».
- **Ver el BOM de X.** «BOM y lista de racks» › «Calcular» › X. Despliega el componente «Cabecera …» y mira el renglón «Diagonal», columna «c/u».

Un **remate** es el panel de arriba que sobra, más corto que un panel entero. No lleva diagonal, y es correcto.

## 2. Casos

### 1. Las dos plantillas

1. «Plantillas de dibujo» › «Nueva cabecera…»: nombre `Corta`, «Partir de» = «Cabecera estándar formada», «Crear plantilla».
2. «Modificar cabecera…» › pestaña «Alzado». Clic en `P1` y Ctrl+clic en `P2`. En «Claro» escribe 36 y pulsa Enter. «Aplicar al borrador» y «Guardar en el dibujo».
3. «‹ Plantillas de dibujo» › «Nueva cabecera…»: nombre `Baja`, la misma estándar, «Crear plantilla».
4. «Modificar cabecera…» › pestaña «Cabecera»: en «Alto» escribe 48 y pulsa Enter. «Aplicar al borrador» y «Guardar en el dibujo».

**Debe verse:** las dos quedan «Al día», con «El que calcula cada poste» marcado. La vista de `Corta` mide 116 in, con diagonal en los 2 paneles de abajo. La de `Baja`
mide 48 in y **no lleva ninguna diagonal**: es correcto, porque no le cabe un panel entero.
**Está mal si:** una de las dos no se guarda, o sale marcado «El mismo en todos los postes».

### 2. Un Selectivo con `Corta`

1. **Nuevo rack** `A`. «Avanzado» › «Cabecera de cada poste»: «Todos», elige `Corta` en la lista y «Aplicar a 3».
2. **Insertar todas**. Mira la lateral. **Cerrar**. **Ver el BOM** de `A`.

**Debe verse:** postes de 240 in con **6 paneles iguales de 36 in, los 6 con diagonal**, y arriba un solo remate de 16. El BOM da 6 diagonales y 8 horizontales por cabecera.
**Está mal si:** algún panel de 36 in sale sin diagonal. Antes llevaban diagonal 2 de 8.

### 3. Un Selectivo con `Baja`

1. **Nuevo rack** `B`, igual que `A` pero con `Baja`.
2. **Insertar todas**. Mira la lateral. **Cerrar**. **Ver el BOM** de `B`.

**Debe verse:** **5 paneles de 44 in, los 5 con diagonal sencilla**, y arriba un remate de 12. El BOM da 5 diagonales y 7 horizontales por cabecera.
**Está mal si:** la cabecera sale sin diagonales, o el BOM no las cuenta. Antes no llevaba ninguna.

### 4. Dinámico y Push Back

1. **Nuevo Dinámico** `D`. «Rack» › «Plantilla de cabecera» = `Corta`. **Insertar todas**. **Cerrar**.
2. **Nuevo Push Back** `PB`. «Rack» › «Plantilla de cabecera» = `Baja`. **Insertar todas**. **Cerrar**.
3. Mira las laterales y **ve el BOM** de los dos.

**Debe verse:**

| Rack | Alto de la cabecera | Paneles con diagonal | Remate de arriba | Diagonales por cabecera en el BOM |
|---|---|---|---|---|
| `D` | 204 in | 5 de 36 in | 16 in | 5 |
| `PB` | 192 in | 4 de 44 in | 8 in | 4 |

**Está mal si:** alguna cabecera de estos racks tiene un panel entero sin diagonal, o el BOM no coincide con el dibujo.

### 5. Cambiar la plantilla y actualizar sus racks

1. «Plantillas de dibujo» › `Corta` › «Modificar cabecera…» › «Alzado»: `P1` y `P2`, «Claro» = 40, Enter. «Aplicar al borrador».
2. «Actualizar 2 racks…» › «Actualizar 2 racks». Mira las laterales de `A` y de `D`.
3. Haz clic una vez en el dibujo, escribe `U` y pulsa Enter. Si no se refresca, `REGEN`.

**Debe verse:** en el paso 2, `A` pasa a 5 paneles de 40 in con diagonal y dos remates de 16, y `D`, a 4 paneles de 40 in con diagonal y dos remates de 18. `B` y `PB` no cambian. Con la
`U`, `A` y `D` vuelven a como estaban en los casos 2 y 4.
**Está mal si:** solo cambia uno de los dos, aparece un panel de 40 in sin diagonal, o la `U` deja el dibujo a medias.

### 6. Opcional: un dibujo hecho antes del arreglo

Es lo que verás en tus dibujos si alguno ya usa una plantilla de estas. Pide cerrar y abrir AutoCAD dos veces.

1. Cierra AutoCAD y ábrelo con un dibujo nuevo en pulgadas. Carga el DLL **anterior**:

```text
D:\i74-l20-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
SHA-256  cf1620f5a935fb5ad2e034cad7695b57735802e8fff24660f9daa506b7a73bcb
```

2. Haz `Corta` (pasos 1 y 2 del caso 1) y un rack `V` con ella (como `A`). La lateral sale con el fallo: 2 de 8 paneles con diagonal. Guarda el dibujo y cierra AutoCAD.
3. Abre AutoCAD, carga el DLL **nuevo** (§1) y abre ese dibujo. Mira la lateral, **ve el BOM** de `V` y mira `Corta` en «Plantillas de dibujo».
4. «Plantillas de dibujo» › `Corta` › «Modificar cabecera…» › «Alzado»: clic en `H1`, escribe `x` en «Notas» y pulsa Enter. «Aplicar al borrador», «Actualizar 1 rack…» y
   «Actualizar 1 rack».

**Debe verse:** en el paso 3 **el dibujo sigue como estaba**, con 2 diagonales por cabecera; el BOM ya dice 6, y `Corta` dice «Al día». En el paso 4 la lateral se corrige y queda como
la de `A` en el caso 2: 6 de 7.
**Está mal si:** el dibujo cambia solo al abrirlo, o el paso 4 no lo corrige.

## 3. Lo que ya se sabe

- «Plantillas de dibujo» dice «Al día» en un rack dibujado antes del arreglo, aunque le falten diagonales: compara la plantilla, no el dibujo. Para corregirlo hace falta el paso 4 del caso 6, o
  cualquier otro cambio en el rack.
- Una plantilla de 48 in hecha desde «Alta (4 paneles, X)» crece con X; desde una estándar tuya, con diagonal sencilla.
- Las plantillas con «El mismo en todos los postes» no crecen, así que no cambian.
- En una plantilla recién creada, antes de modificarla, «Claros» dice «4 de 0 in». Es un texto mal calculado que ya estaba; no afecta al dibujo ni al BOM.

## 4. Lo que lo respalda

- Pruebas de Domain y Application en local: 22 575 pasan, 0 fallan, 403 omitidas. Las de ventanas corrieron solo en el CI, no en local, porque quitan el foco de la pantalla.
- CI de este commit exacto (ejecución 49980670847): los 4 trabajos en verde.
- Comparación de antes y después y pruebas que fallan sin el arreglo: [resumen](fix-plantilla-cabecera-claro-corto.md) §3 y §4.
- El DLL se compiló en Debug de una copia limpia del commit. Entre el DLL anterior del caso 6 y este solo cambian dos archivos de código, los del arreglo.

## 5. Resultado

| Caso | Qué prueba | Resultado | Notas |
|---|---|---|---|
| 1 | Las dos plantillas | | |
| 2 | Selectivo con `Corta` | | |
| 3 | Selectivo con `Baja` | | |
| 4 | Dinámico y Push Back | | |
| 5 | Cambiar la plantilla y actualizar | | |
| 6 | Opcional: un dibujo hecho antes | | |

Escribe en el chat «Plantillas de cabecera: todo bien» o, si algo falló, el número del caso y lo que salió.
