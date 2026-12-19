# I-74 Lote 25: guía de la Owner Validation

- **Candidato:** `125c27e4a7c281a97ed53246c21c23e391d28ecc` (CI verde, ejecución 50425263823).
- **Qué se prueba:**
  - que un Selectivo abierto ofrece las variables creadas después de abrirlo;
  - que la plantilla de cabecera elige el peralte de sus postes, «El de cada rack» o «El de la plantilla», y que los dos tienen variable.

  Son seis casos, unos 15 minutos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.

## 1. Preparación

1. Cierra AutoCAD del todo y ábrelo con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD`, elige este archivo y, si pregunta, «Load Once»:

```text
D:\fix-peralte-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
SHA-256  D17BF0EA0BB162A627CEEB73D1BBFFB5D9A8422D1B451C521606973C13D47087
```

3. Escribe `RACKCAD`: se abre la ventana.
4. «Variables» › «Nueva variable»: `PER` = 3.5. Pulsa «Actualizar».
5. «Nuevo» › «Selectivo», con cabeceras formadas, como sale. «Insertar en el dibujo…» y colócalo.
6. Ábrelo desde la lista de racks.

## 2. Casos

### OV-01. La variable nueva sale en el rack abierto (el reporte)

1. Con el Selectivo abierto, ve a «Variables» › «Nueva variable»: `PER2` = 4. Pulsa «Actualizar».
2. Vuelve al Selectivo. En «Lo esencial» › «Peralte del poste», escribe `=` y elige `PER2`, o escribe `=PER2`. Pulsa Enter.

**Debe verse:**
- al escribir `=`, la lista ofrece `PER` y `PER2`;
- tras Enter, debajo dice «Variable de proyecto «PER2»» y «En vigor: 4 in».

**Está mal si:**
- la lista no ofrece `PER2`;
- sale «La fórmula nombra una variable que no existe».

Pulsa «Desvincular» y escribe `3` en el campo, para seguir desde ahí.

### OV-02. Plantilla con «El de cada rack»: el rack da el peralte con una variable

1. En «Avanzado» › «Postes y cabeceras», en P1, pulsa «Hacer plantilla…» y llámala `CAB`. Pulsa «Actualizar».
2. En «Lo esencial» › «Peralte del poste», escribe `=PER` y pulsa Enter. Pulsa «Actualizar».
3. Ve a «Plantillas de dibujo» › `CAB`.

**Debe verse:**
- en el paso 2, el campo lo toma («En vigor: 3.5 in») y P1 también lleva 3.5;
- en el paso 3, «Peralte de los postes» tiene marcado «El de cada rack»;
- la nota dice que el fondo y el peralte los pone cada rack.

**Está mal si:** el campo no acepta la variable con la plantilla puesta en P1.

### OV-03. «El de la plantilla», con una variable

1. En `CAB`, marca «El de la plantilla: N in».
2. Pulsa «Modificar cabecera…». En «Peralte del poste» escribe `=PER2` y pulsa Enter. Aplica el cambio a la plantilla.
3. Pulsa «Actualizar 1 rack…» y confirma.

**Debe verse:**
- en el paso 1, «Cambios» dice «Peralte: El de cada rack → N in»;
- en el paso 2, el campo del peralte acepta la variable («En vigor: 4 in»);
- con «El de cada rack» marcado, el campo quedaba cerrado.

**Está mal si:** el campo del peralte sigue cerrado con «El de la plantilla» marcado.

### OV-04. El rack lleva el peralte de la plantilla

Abre el Selectivo.

**Debe verse:**
- en «Avanzado» › «Postes y cabeceras», el peralte propio de P1 dice 4, en gris, con «Lo da la plantilla «CAB».»;
- los otros postes siguen con el del rack, 3.5;
- «Lo esencial» › «Peralte del poste» sigue con `=PER` y dice «P1 lleva el peralte de su plantilla.»;
- en el dibujo, P1 tiene 4 in de peralte en la planta.

**Está mal si:** P1 sigue con 3.5, o su campo se deja escribir.

### OV-05. Cambia la variable de la plantilla

1. «Variables»: pon `PER2` = 5 y pulsa «Actualizar».
2. «Plantillas de dibujo» › `CAB`: pulsa «Actualizar 1 rack…» si lo ofrece, y confirma.
3. Abre el Selectivo.

**Debe verse:** P1 dice 5, y en el dibujo P1 tiene 5 in de peralte en la planta.

**Está mal si:** P1 se queda en 4.

### OV-06. De vuelta a «El de cada rack»

1. En `CAB`, marca «El de cada rack».
2. Pulsa «Actualizar 1 rack…» y confirma.
3. Abre el Selectivo.

**Debe verse:**
- en el paso 1, un aviso de que el peralte deja de seguir su variable;
- en el paso 3, P1 vuelve a 3.5, el del rack con `=PER`, y su campo se puede escribir otra vez.

**Está mal si:** P1 se queda con el peralte de la plantilla.

## 3. Lo que no se prueba aquí

- **Dinámico y Push Back:** con una plantilla con «El de la plantilla», su «Peralte de poste» dice «Lo da la plantilla «X».». Lo cubren pruebas
  automáticas.
- **Dos fondos de un Selectivo** con plantillas de peraltes distintos en una misma línea: el rack lo rechaza. Pruebas automáticas.
- **Dibujos de antes:** toda plantilla guardada se lee con «El de cada rack» y se escribe igual, byte por byte. Prueba automática.
