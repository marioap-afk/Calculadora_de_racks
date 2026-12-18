# I-74 Lote 24: guía de la Owner Validation

- **Candidato:** `b0ac955da22a14531aa3b1f6821298fdc4c6fb80` (CI verde, ejecución 50240624139).
- **Qué se prueba:** que una plantilla de frente o de nivel tiene **un solo formulario**: las variables se escriben en su tabla, ya no hay sección
  «Variables y fórmulas», y un renglón «Todos» escribe en todos los niveles. Son seis casos, unos 15 minutos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Lo guardado no cambia:** una prueba automática compara byte por byte lo que guarda la tabla con lo que guardaba la sección de antes. Aquí se prueba la
  ventana.

## 1. Preparación

1. Cierra AutoCAD del todo y ábrelo con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD`, elige este archivo y, si pregunta, «Load Once»:

```text
D:\i74-l24-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
SHA-256  956B98156DA063D4C3C8E83001C6A277D07FEEEFF1C88B8F7B6E80A572AABC3D
```

3. Escribe `RACKCAD`: se abre la ventana. Si la ventana es angosta, la tabla se corta a la derecha (Parrilla y Tope): agrándala, como con la tabla de
   antes.
4. «Variables»: crea estas y pulsa «Actualizar».
   - «Nueva variable»: `ALTO` = 50.
   - «Nueva variable de número»: `NIVELES` = 4.
   - «Nueva variable Sí/No»: `SI` = Sí.
5. «Plantillas de dibujo» › «Nueva de frente…», nombre `PRUEBA`. Si no tiene 3 niveles, escribe `3` en «Niveles» y pulsa Enter.

## 2. Casos

### OV-01. Un solo formulario

Mira la plantilla `PRUEBA`.

**Debe verse:** arriba «Niveles», «Larguero a piso» (sin marcar) con su botón «Variable…» y «Elevación del larguero a piso». Debajo, la tabla: el primer
renglón es «Todos» y luego N3, N2 y N1, con los valores de los niveles en gris. Cada lista termina en «Variable…». **No** hay sección «Variables y fórmulas».
**Está mal si:** falta «Todos», sigue la sección aparte, o algún nivel no está en gris cuando todos los niveles tienen lo mismo.

### OV-02. Una variable para todos los niveles

1. En «Todos», casilla «Alto», escribe `=ALTO + 5` y pulsa Enter.
2. «Guardar en el dibujo».
3. «Variables»: pon `ALTO` = 60 y «Actualizar». Vuelve a «Plantillas de dibujo» › `PRUEBA`.

**Debe verse:** en el paso 1, la casilla «Alto» de los tres niveles dice «=ALTO + 5» en gris, y debajo de «Todos» se lee «Alto: =ALTO + 5  En vigor:
55 in» con «Desvincular». Tras el paso 3, esa línea dice «En vigor: 65 in».
**Está mal si:** algún nivel no cambia, o «Guardar» no se deja pulsar.

### OV-03. Un nivel con lo suyo

1. En N2, casilla «Alto», escribe `=ALTO + 9` y pulsa Enter.
2. En N1, casilla «Alto», escribe `48` y pulsa Enter.
3. En N2, debajo de su renglón, pulsa «Desvincular».

**Debe verse:** tras el paso 1, la casilla «Alto» de «Todos» dice «varía», la de N2 dice «=ALTO + 9» y su línea de debajo «En vigor: 69 in»; los otros
dos niveles ya no van en gris en esa columna. Tras el paso 2, N1 dice 48. Tras el paso 3, N2 se queda en 69 sin variable.
**Está mal si:** cambiar un nivel cambia otro, o «Todos» no dice «varía».

### OV-04. Una lista con «Variable…»

1. En «Todos», lista «Parrilla», elige «Variable…». Debajo del renglón aparece un campo: escribe `=SI` (si ya trae el «=», solo `SI`) y pulsa Enter.
2. Ahora, en la misma lista de «Todos», elige «Sin».

**Debe verse:** tras el paso 1, las listas «Parrilla» de los niveles dicen «Variable…» en gris y, debajo de «Todos», el campo dice `=SI` y «En vigor: Sí».
Tras el paso 2, la variable se va y todos los niveles dicen «Sin».
**Está mal si:** la ventana se cierra o AutoCAD se cierra al elegir con el ratón, o algún nivel se queda con otro valor.

### OV-05. Arriba de la tabla

1. En «Niveles», escribe `=NIVELES` y pulsa Enter.
2. En «Elevación del larguero a piso», escribe `=ALTO / 10` y pulsa Enter.
3. Pulsa el botón «Variable…» de «Larguero a piso»: aparece un campo con «=». Escribe `SI` después del «=» y pulsa Enter.
4. «Guardar en el dibujo».

**Debe verse:** la tabla pasa a 4 niveles (N4 a N1) y «Añadir nivel» queda apagado; el N4 nuevo copia los números del de abajo, sin variables. La
elevación dice «En vigor: 6 in»; la casilla «Larguero a piso» queda marcada y no se cambia a mano. Al guardar, el estado vuelve a «Al día».
**Está mal si:** el número de niveles no sigue a `NIVELES`, o algo de lo anterior se pierde al guardar.

### OV-06. Una plantilla de nivel

1. Vuelve a la lista («‹ Plantillas de dibujo») › «Nueva de nivel…», nombre `UNO`.
2. En su renglón, casilla «Tarimas», escribe `=NIVELES - 1` y Enter. «Guardar en el dibujo».

**Debe verse:** un solo renglón, sin «Todos», sin «Niveles» y sin «Larguero a piso». «Tarimas» dice 3 y, debajo, «=NIVELES - 1» y «En vigor: 3».
**Está mal si:** aparece «Todos» o la sección «Variables y fórmulas».

## 3. Si todo sale bien

Dime «OV de L24 aprobada» (o lo que falló, con su caso). La integración en `main` la decides tú aparte.
