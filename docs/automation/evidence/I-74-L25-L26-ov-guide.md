# I-74 Lotes 25 y 26: guía única de la Owner Validation

- **Copia de validación:** `53fe208fb3eff0b90b14e624a1e547a549bb8329` (CI verde, ejecución 50467888223). Une los dos Candidatos, sin cambiar su código:
  - Lote 25: `125c27e4a7c281a97ed53246c21c23e391d28ecc`;
  - Lote 26: `8f623bf4d64694cd7a2bae88beb5d0b2eb549b08`.
- **Qué se prueba:**
  - **Parte A, Lote 26** (casos 1 a 6): un solo tipo de variable, «Número», con unidades entre corchetes;
  - **Parte B, Lote 25** (casos 7 a 13): un Selectivo abierto ofrece las variables nuevas, y la plantilla de cabecera elige el peralte de sus postes. El
    caso 12 es nuevo y cruza los dos lotes.

  Son 13 casos, unos 30 minutos.
- **Quién:** el Owner, en AutoCAD 2025, con un solo DLL y un solo dibujo nuevo. Sustituye a las dos guías por separado.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el número del caso y el texto exacto que sale, y sigue con el siguiente. Puedes aprobar un lote y dejar el otro.
- **No uses este dibujo con un DLL anterior:** un rack que siga a una variable creada aquí puede quedar bloqueado en él. No se daña.

## 1. Preparación

1. Cierra AutoCAD del todo y ábrelo con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD`, elige este archivo y, si pregunta, «Load Once»:

```text
D:\i74-ov-l25-l26\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
SHA-256  156F5AAF31F33E422A75EF48FFE8C87324DB551348989A71FECC88164EE9D5D0
```

3. Escribe `RACKCAD`: se abre la ventana.

## 2. Parte A: un solo tipo de número, con unidades (Lote 26)

### Caso 1. Un solo botón, y todo dice «Número»

1. Ve a «Variables». Mira los botones que empiezan con «Nueva variable».
2. «Nueva variable»: nombre `NIV`, valor `5`. Pulsa Enter.

**Debe verse:**
- los botones «Nueva variable», «Nueva variable Sí/No», «Nueva variable de texto» y «Nueva variable de lista»; ya no está «Nueva variable de número»;
- a la derecha, `NIV` dice «Número», y su valor es «5», sin «in»;
- la ayuda de «Valor o fórmula» dice que en una medida el número es en pulgadas y en una cantidad no lleva unidad, y da el ejemplo `2.5[m]`.

### Caso 2. Una variable definida en metros

1. «Nueva variable»: nombre `ANCHO`, valor `1.2[m]`, sin «=». Pulsa Enter.
2. Pulsa «Actualizar».
3. Elige otra variable y vuelve a `ANCHO`.

**Debe verse:**
- el valor escrito sigue siendo `1.2[m]`;
- su valor es 47.244 (las pulgadas de 1.2 m).

**Está mal si:** el valor escrito cambia a 47.244, o sale un error.

### Caso 3. Una medida y una cantidad siguen a la misma clase de variable

1. «Nuevo» › «Selectivo», como sale. «Insertar en el dibujo…» y colócalo. Ábrelo desde la lista de racks.
2. En «Lo esencial» › «Tarima», en el ancho de la tarima, escribe `=` y elige `ANCHO`. Pulsa Enter.
3. En «Lo esencial» › «Estructura» › «Niveles», escribe `=` y elige `NIV`. Pulsa Enter.
4. Pulsa «Actualizar».

**Debe verse:**
- al escribir `=` en el ancho, la lista ofrece `ANCHO` y `NIV`; en «Niveles», también los dos;
- el ancho de la tarima queda en 47.244 in, y el rack, con 5 niveles.

**Está mal si:** una de las dos listas no ofrece la variable, o sale «Esa variable es de otro tipo».

### Caso 4. Una cantidad juzga el valor con su regla

1. En «Variables», cambia `NIV` a `2.5`. Pulsa Enter.

**Debe verse:** la página dice que el Selectivo «no se podría redibujar con este borrador», porque los niveles deben ser un entero, y «Actualizar» no lo escribe.

2. Vuelve a poner `NIV` en `5`.

### Caso 5. Una medida con su unidad, sin «=»

1. En el Selectivo, «Lo esencial» › «Tarima», en el alto de la tarima, escribe `120[cm]`. Pulsa Enter.
2. En «Niveles», escribe `3[m]`. Pulsa Enter.

**Debe verse:**
- el alto de la tarima queda en 47.244 in, como un número, sin «=» ni vínculo;
- en «Niveles» sale «Este campo es una cantidad, sin unidad: escribe solo el número.», y los niveles siguen en 5.

Pulsa Escape en «Niveles».

### Caso 6. Una unidad mal escrita dice cuáles hay

1. En «Variables», «Nueva variable»: nombre `MAL`, valor `2[M]`. Pulsa Enter.

**Debe verse:** «Unidad no admitida: usa [mm], [cm], [m], [in] o [ft].».

2. Cámbialo a `=ANCHO + 30[cm]`. Pulsa Enter.

**Debe verse:** el valor es 59.055 (47.244 + 11.811).

3. Pulsa «Actualizar» en «Variables» y, en el Selectivo, también «Actualizar». Cierra ese Selectivo en la ventana.

## 3. Parte B: el peralte de los postes en la plantilla de cabecera (Lote 25)

**Antes de empezar, en el mismo dibujo:**

1. «Variables» › «Nueva variable»: `PER` = 3.5. Pulsa «Actualizar».
2. «Nuevo» › «Selectivo», con cabeceras formadas, como sale. «Insertar en el dibujo…» y colócalo. Es otro rack, aparte del de la Parte A.
3. Ábrelo desde la lista de racks. En los casos que siguen, «el Selectivo» es este.

### Caso 7. La variable nueva sale en el rack abierto (el reporte)

1. Con el Selectivo abierto, ve a «Variables» › «Nueva variable»: `PER2` = 4. Pulsa «Actualizar».
2. Vuelve al Selectivo. En «Lo esencial» › «Peralte del poste», escribe `=` y elige `PER2`, o escribe `=PER2`. Pulsa Enter.

**Debe verse:**
- al escribir `=`, la lista ofrece `PER` y `PER2`, además de las variables de la Parte A;
- tras Enter, debajo dice «Variable de proyecto «PER2»» y «En vigor: 4 in».

**Está mal si:**
- la lista no ofrece `PER2`;
- sale «La fórmula nombra una variable que no existe».

Pulsa «Desvincular» y escribe `3` en el campo, para seguir desde ahí.

### Caso 8. Plantilla con «El de cada rack»: el rack da el peralte con una variable

1. En «Avanzado» › «Postes y cabeceras», en P1, pulsa «Hacer plantilla…» y llámala `CAB`. Pulsa «Actualizar».
2. En «Lo esencial» › «Peralte del poste», escribe `=PER` y pulsa Enter. Pulsa «Actualizar».
3. Ve a «Plantillas de dibujo» › `CAB`.

**Debe verse:**
- en el paso 2, el campo lo toma («En vigor: 3.5 in») y P1 también lleva 3.5;
- en el paso 3, «Peralte de los postes» tiene marcado «El de cada rack»;
- la nota dice que el fondo y el peralte los pone cada rack.

**Está mal si:** el campo no acepta la variable con la plantilla puesta en P1.

### Caso 9. «El de la plantilla», con una variable

1. En `CAB`, marca «El de la plantilla: N in».
2. Pulsa «Modificar cabecera…». En «Peralte del poste» escribe `=PER2` y pulsa Enter. Aplica el cambio a la plantilla.
3. Pulsa «Actualizar 1 rack…» y confirma.

**Debe verse:**
- en el paso 1, «Cambios» dice «Peralte: El de cada rack → N in»;
- en el paso 2, el campo del peralte acepta la variable («En vigor: 4 in»);
- con «El de cada rack» marcado, el campo quedaba cerrado.

**Está mal si:** el campo del peralte sigue cerrado con «El de la plantilla» marcado.

### Caso 10. El rack lleva el peralte de la plantilla

Abre el Selectivo.

**Debe verse:**
- en «Avanzado» › «Postes y cabeceras», el peralte propio de P1 dice 4, en gris, con «Lo da la plantilla «CAB».»;
- los otros postes siguen con el del rack, 3.5;
- «Lo esencial» › «Peralte del poste» sigue con `=PER` y dice «P1 lleva el peralte de su plantilla.»;
- en el dibujo, P1 tiene 4 in de peralte en la planta.

**Está mal si:** P1 sigue con 3.5, o su campo se deja escribir.

### Caso 11. Cambia la variable de la plantilla

1. «Variables»: pon `PER2` = 5 y pulsa «Actualizar».
2. «Plantillas de dibujo» › `CAB`: pulsa «Actualizar 1 rack…» si lo ofrece, y confirma.
3. Abre el Selectivo.

**Debe verse:** P1 dice 5, y en el dibujo P1 tiene 5 in de peralte en la planta.

**Está mal si:** P1 se queda en 4.

### Caso 12. El peralte de la plantilla, en centímetros (los dos lotes juntos)

1. «Variables»: pon `PER2` = `10[cm]`, sin «=», y pulsa «Actualizar».
2. «Plantillas de dibujo» › `CAB`: pulsa «Actualizar 1 rack…» si lo ofrece, y confirma.
3. Abre el Selectivo.

**Debe verse:**
- en «Variables», el valor escrito sigue siendo `10[cm]` y su valor es 3.937;
- en «Avanzado» › «Postes y cabeceras», P1 dice 3.937, en gris, con «Lo da la plantilla «CAB».».

**Está mal si:** P1 se queda en 5, o sale un error por la unidad.

### Caso 13. De vuelta a «El de cada rack»

1. En `CAB`, marca «El de cada rack».
2. Pulsa «Actualizar 1 rack…» y confirma.
3. Abre el Selectivo.

**Debe verse:**
- en el paso 1, un aviso de que el peralte deja de seguir su variable;
- en el paso 3, P1 vuelve a 3.5, el del rack con `=PER`, y su campo se puede escribir otra vez.

**Está mal si:** P1 se queda con el peralte de la plantilla.

Al terminar, cierra AutoCAD sin guardar, o guarda el dibujo donde quieras.

## 4. Lo que no se prueba aquí

- **Dinámico y Push Back** con una plantilla con «El de la plantilla»: pruebas automáticas.
- **Dos fondos de un Selectivo** con plantillas de peraltes distintos en una misma línea: el rack lo rechaza. Pruebas automáticas.
- **Dibujos de antes:** toda plantilla guardada se lee con «El de cada rack» y se escribe igual, byte por byte. Prueba automática.

## 5. Resultado

Pendiente: lo declara el Owner, por lote.
