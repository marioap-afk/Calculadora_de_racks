# I-74 Lote 26: guía de la Owner Validation

- **Candidato:** `8f623bf4d64694cd7a2bae88beb5d0b2eb549b08` (CI verde, ejecución 50463191055).
- **Qué se prueba:**
  - que las variables de longitud y de número son una sola clase, «Número», con un solo botón;
  - que una medida toma cualquier variable de número en pulgadas, y una cantidad sin unidad;
  - que una unidad entre corchetes, `[m]`, `[cm]`, `[mm]`, `[in]` o `[ft]`, sirve para definir una variable y para escribir una medida.

  Son seis casos, unos 15 minutos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.

## 1. Preparación

1. Cierra AutoCAD del todo y ábrelo con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD`, elige este archivo y, si pregunta, «Load Once»:

```text
D:\i74-l26-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
SHA-256  2E97D1E83AB37A75182F05175F5A0D6F95D602D7608912AEA40A91829C66B2B1
```

3. Escribe `RACKCAD`: se abre la ventana.

## 2. Casos

### OV-01. Un solo botón, y todo dice «Número»

1. Ve a «Variables». Mira los botones que empiezan con «Nueva variable».
2. «Nueva variable»: nombre `NIV`, valor `5`. Pulsa Enter.

**Debe verse:**
- los botones «Nueva variable», «Nueva variable Sí/No», «Nueva variable de texto» y «Nueva variable de lista»; ya no está «Nueva variable de número»;
- a la derecha, `NIV` dice «Número», y su valor es «5», sin «in»;
- la ayuda de «Valor o fórmula» dice que en una medida el número es en pulgadas y en una cantidad no lleva unidad, y da el ejemplo `2.5[m]`.

### OV-02. Una variable definida en metros

1. «Nueva variable»: nombre `ANCHO`, valor `1.2[m]`, sin «=». Pulsa Enter.
2. Pulsa «Actualizar».
3. Elige otra variable y vuelve a `ANCHO`.

**Debe verse:**
- el valor escrito sigue siendo `1.2[m]`;
- su valor es 47.244 (las pulgadas de 1.2 m).

**Está mal si:** el valor escrito cambia a 47.244, o sale un error.

### OV-03. Una medida y una cantidad siguen a la misma clase de variable

1. «Nuevo» › «Selectivo», como sale. «Insertar en el dibujo…» y colócalo. Ábrelo desde la lista de racks.
2. En «Lo esencial» › «Tarima», en el ancho de la tarima, escribe `=` y elige `ANCHO`. Pulsa Enter.
3. En «Lo esencial» › «Estructura» › «Niveles», escribe `=` y elige `NIV`. Pulsa Enter.
4. Pulsa «Actualizar».

**Debe verse:**
- al escribir `=` en el ancho, la lista ofrece `ANCHO` y `NIV`; en «Niveles», también los dos;
- el ancho de la tarima queda en 47.244 in, y el rack, con 5 niveles.

**Está mal si:** una de las dos listas no ofrece la variable, o sale «Esa variable es de otro tipo».

### OV-04. Una cantidad juzga el valor con su regla

1. En «Variables», cambia `NIV` a `2.5`. Pulsa Enter.

**Debe verse:** la página dice que el Selectivo «no se podría redibujar con este borrador», porque los niveles deben ser un entero, y «Actualizar» no lo escribe.

2. Vuelve a poner `NIV` en `5`.

### OV-05. Una medida con su unidad, sin «=»

1. En el Selectivo, «Lo esencial» › «Tarima», en el alto de la tarima, escribe `120[cm]`. Pulsa Enter.
2. En «Niveles», escribe `3[m]`. Pulsa Enter.

**Debe verse:**
- el alto de la tarima queda en 47.244 in, como un número, sin «=» ni vínculo;
- en «Niveles» sale «Este campo es una cantidad, sin unidad: escribe solo el número.», y los niveles siguen en 5.

Pulsa Escape en «Niveles».

### OV-06. Una unidad mal escrita dice cuáles hay

1. En «Variables», «Nueva variable»: nombre `MAL`, valor `2[M]`. Pulsa Enter.

**Debe verse:** «Unidad no admitida: usa [mm], [cm], [m], [in] o [ft].».

2. Cámbialo a `=ANCHO + 30[cm]`. Pulsa Enter.

**Debe verse:** el valor es 59.055 (47.244 + 11.811).

Al terminar, cierra AutoCAD sin guardar, o guarda el dibujo donde quieras.

## 3. Resultado

Pendiente: lo declara el Owner.
