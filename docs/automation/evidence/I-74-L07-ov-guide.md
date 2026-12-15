# I-74 Lote 07: guía de la Owner Validation

- **Candidato:** `8d72cc7722dd695fb22e111f00ae28bda046a254`.
- **Qué se prueba:** que hay variables de lista, y que ocho elecciones del Selectivo se pueden vincular a una de ellas por su nombre
  (`=NOMBRE`): el larguero de una celda, el poste, las cotas y la variante de cinco familias de seguridad (tope, parrilla, bota,
  protector lateral y desviador). Mientras la variable las gobierna, la lista dice lo que dice la variable, no se cambia a mano y el rack
  dibujado la sigue. Son siete casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Antes:** los Lotes 02 a 06 tienen su propia validación. Este DLL los incluye, pero esta guía no los sustituye.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Recorrido de la sesión:** la sesión recorrió los siete casos el 2026-12-15 en su propio AutoCAD, con el DLL del Lote 13, que
  contiene este Candidato (un smoke, no la Owner Validation): seis bien; en OV-05 el campo del poste no salía, y está corregido en el
  Lote 13. La guía se precisó en OV-01, OV-02, OV-05 y OV-06 ([contrato §8.1](../../initiatives/I-74-L07-elecciones-de-lista.md)).

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i74-l07-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si pregunta, «Load Once». Si ya tenías cargado
   otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `999CF60149F1DE433EC09A9B95012CBDAFD9C1751330BB2973EEA5E5DA5DF7B3`; si no coincide, el DLL no es el de este Candidato.
2. Escribe `RACKCAD`: se abre la ventana.

Los **gestos que se repiten** (Nuevo rack, Insertar 2 vistas, Cerrar, Abrir y BOM) son los del §3 de la
[guía del Lote 03](I-74-L03-ov-guide.md). Lo nuevo:

- **Crear una variable de lista.** «Variables» › «Nueva variable de lista ▾» › la lista (por ejemplo «Cotas»). Escribe el «Nombre» y pulsa
  Enter. Debajo sale la lista con sus opciones; empieza en la primera. Elige la que diga el paso. «Actualizar».
- **Cambiar su opción** (por ejemplo `COT = Mínimo`). Primero **Cerrar** los editores de los racks del dibujo. «Variables» › «Volver a leer
  del dibujo». Elige la variable, elige la opción en su lista y pulsa «Actualizar».
- **El campo de la variable** sale justo debajo de su lista y se llama «Variable de lista».
- **Vincular una lista.** En su campo «Variable de lista» escribe `=COT` (o lo que diga el paso) y pulsa Enter.
- **Desvincular.** El botón de desvincular del campo; la lista se queda con la opción que tiene.

## 2. Casos

### OV-01. Crear variables de lista
1. **Crear una variable de lista** de «Cotas» llamada `COT` y elige «Detallado». **Crear una variable de lista** de «Larguero» llamada `LAR`
   y elige un larguero distinto del que trae un rack nuevo. «Actualizar».
2. «Nueva variable» (la de siempre). Nombre `X`; en «Valor o fórmula» escribe `=COT + 1` y pulsa Enter. Después pulsa «Descartar».

Debe verse: en la lista, `COT` vale «Detallado» y `LAR` el nombre del larguero, sin «in». (El tipo, «Lista: Cotas», no sale con el DLL de
este lote; con el del Lote 13 sale al elegir la variable.)
En el 2 sale «"COT" es una variable de lista (Cotas): no entra en una fórmula.» y `X` no se guarda.
Está mal si: una variable de lista sale con un número o con «in», o `X` se guarda.

### OV-02. Vincular «Cotas»
1. **Nuevo rack** `S`. En «Rack» › «Poste y anotaciones», «Cotas» dice «Ninguna» (lo de fábrica).
2. Debajo, en su campo «Variable de lista», escribe `=COT` y pulsa Enter. Intenta abrir la lista «Cotas».
3. **Insertar 2 vistas**. **Cerrar**.

Debe verse: al vincular, «Cotas» pasa a «Detallado» y se pone gris, con «Lo decide su variable de lista: cámbiala, o desvincula su campo.»;
el campo muestra `=COT` y «En vigor: Detallado». La lista no se abre. En el dibujo, `S` sale con todas sus cotas.
Está mal si: la lista se puede cambiar a mano, o el dibujo sale sin cotas («Ninguna»).

### OV-03. La variable cambia el rack dibujado
1. **Cambiar su opción**: `COT = Mínimo`. Mira las dos vistas de `S`.
2. En «Variables», elige `COT` y mira qué racks la usan.

Debe verse: las dos vistas de `S` quedan con las cotas mínimas. La lista dice «S · Cotas».
Está mal si: `S` no cambia, o cambia una sola vista.

### OV-04. El larguero de una celda
1. **Abrir** `S`. «Matriz» › clic en la celda F1 · N2. Debajo de «Larguero» sale su campo «Variable de lista». (En N1 no sale: un rack
   nuevo no lleva larguero a piso, y ahí la celda no tiene larguero.)
2. Escribe `=LAR` y pulsa Enter. Mira la lista «Larguero» y su «Peralte».
3. Clic en la celda F2 · N2 y mira su larguero. «Actualizar». **Cerrar**. Mira la frontal y el BOM.

Debe verse: en el 2 la celda toma el larguero de `LAR` y su lista se pone gris; si el catálogo no admite el peralte que tenía, el peralte
pasa al primero que sí admite. F2 · N2 sigue con su larguero y se cambia a mano. En la frontal, F1 · N2 lleva el larguero de `LAR`, y el BOM
lo cuenta.
Está mal si: F2 también cambia, la lista de F1 · N2 se cambia a mano, o el BOM sigue contando el larguero anterior en esa celda.

### OV-05. El poste
1. **Cerrar**. Crea una variable de lista de «Poste» llamada `POS` (su lista son los postes formados del catálogo; hoy hay uno). **Abrir** `S`.
   Con el DLL de este lote el campo de «Poste» no sale (lo encontró el smoke de la sesión): haz este caso con el DLL del Lote 13.
2. En «Rack» › «Lo esencial», debajo de «Poste», escribe `=POS` y pulsa Enter.
3. En «Tipo de cabecera» elige «Estructural».

Debe verse: en el 2 «Poste» toma el de `POS` y se pone gris. En el 3 el rack sigue siendo de poste formado y sale «… Desvincula primero el
poste.». En un rack de cabecera estructural el campo del poste no se puede usar: allí del poste sale el peralte.
Está mal si: el rack pasa a estructural con el poste vinculado.

### OV-06. La variante de una familia de seguridad
1. **Cerrar**. Crea una variable de lista de «Variante de tope» llamada `TOP` con la segunda variante de la lista (con los editores cerrados).
2. **Abrir** `S`. «Extremos y seguridad» › abre la tarjeta «Topes» y elige en «Variante» la primera. Debajo de «Variante» sale su campo
   «Variable de lista».
3. Escribe `=TOP` y pulsa Enter. «Actualizar». **Cerrar**. Mira la vista donde salen los topes.

Debe verse: «Variante» toma la de `TOP` y se pone gris, con «La gobierna su variable de lista: cámbiala en su campo, o desvincúlala.». El
dibujo y el BOM traen esa variante.
Está mal si: la variante se cambia a mano mientras está vinculada, o el dibujo no hace caso a la variable.

### OV-07. Lo que una lista no admite
1. **Abrir** `S`. En el campo de «Cotas» escribe, una cada vez y pulsando Enter: `Mínimo`, `=COT + 0`, `=LAR`.
2. Pulsa Esc. **Cerrar**.
3. En «Variables», «Más…» › «Abrir el menú clásico (RACKMENU), con la ventana clásica de Variables». Elige `COT` en la lista y cierra la
   ventana sin cambiar nada.

Debe verse, en el 1: «Elige el valor en su lista, o escribe «=» y el nombre de una variable de esa lista.», después «Una elección solo se
vincula a una variable de su lista: escribe «=» y su nombre, o elígela en la lista.», y con `=LAR` «Ese nombre no es de una variable de la
lista «Cotas» del dibujo: elige una de la lista.». En el 2 el campo vuelve a lo que tenía. La ventana clásica abre y muestra `COT`; al
elegirla dice «Valor: Mínimo. Es una variable de lista: se elige en la ventana RackCad, en «Variables».». No crea variables de lista ni las
cambia (ADR-0052).
Está mal si: alguno de los tres se acepta, o la ventana clásica no abre.

## 3. Lo que no recorre esta guía

Las pruebas automáticas cubren las variantes de parrilla, bota, protector lateral y desviador, que funcionan igual que la del tope; el
larguero de todo el rack desde «Lo esencial»; un rack guardado con una fórmula en una elección (no abre y dice por qué); una variable cuya
opción ya no está en el catálogo; una plantilla con una elección vinculada cuyo dibujo no tiene la variable; varias celdas con distinto
larguero («Varía»); que una variable de lista no tiene fórmula ni puede valer otra cosa que una opción de su lista, tampoco desde la
ventana clásica; que desvincular un larguero desde «Variables» conserva el peralte con el que está dibujado, y que repararlo le deja un
peralte que admite; que cambiar el tipo de cabecera no toca un larguero que gobierna su variable; y que el BOM total juzga un rack
estructural con sus variables, como se dibuja.

## 4. Resultado

| Caso | Qué | Bien | Mal | Nota |
|---|---|---|---|---|
| OV-01 | Crear variables de lista | | | |
| OV-02 | Vincular «Cotas» | | | |
| OV-03 | La variable cambia el rack dibujado | | | |
| OV-04 | El larguero de una celda | | | |
| OV-05 | El poste | | | |
| OV-06 | La variante de una familia de seguridad | | | |
| OV-07 | Lo que una lista no admite | | | |
