# I-79 Lote 3: guía de la Owner Validation

- **Candidato:** `6cdbe0c3559845d46f04e879753291971359ff4b` (rama `feature/i79-l03-la-estructura`).
- **Qué se prueba:** la vista lateral de la torre dibuja su estructura, con bloques provisionales:
  - las cabeceras para pickeo con sus separadores;
  - el poste de orilla del túnel;
  - la viga del túnel;
  - las cabeceras sobre la viga.

  Además hay una vista nueva, «Piezas de la estructura», que cuenta esas piezas. No se guarda nada y no se tocan los racks del dibujo. Son
  siete casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión, con un solo DLL y en un dibujo nuevo.
- **Orden:** haz los casos en este orden.
- **Si algo falla:** anota el caso y el texto exacto, y sigue con el siguiente.
- **Este DLL ya incluye los Lotes 1 y 2.** Sus guías, `I-79-L01-ov-guide.md` e `I-79-L02-ov-guide.md`, se pueden hacer con este mismo DLL.
  Lo único distinto es que la lateral ya no dibuja los postes y la viga como líneas sueltas, sino como piezas, y que hay una vista más.
- **Recorrido antes:** las pruebas automáticas (140 de la torre, 26 de la página y la suite Core completa, 22955 correctas) y la CI pasan. **No se hizo prueba de humo en AutoCAD**: la torre se inserta desde la ventana y esta sesión no manejó
  la pantalla. Esta guía es la primera vez que la estructura se ve en AutoCAD.
- **Los bloques provisionales** y cómo reemplazarlos están en `I-79-bloques-provisionales.md`. Sus nombres todavía no están en el catálogo de
  bloques (`blocks.csv`); llegan ahí con el Lote 4 (D-18).

## 1. Preparación

1. Cierra del todo cualquier AutoCAD que tenga cargado otro DLL de RackCad. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` › `D:\i79-l03-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Si pregunta, «Load Once». Su SHA-256 es `2946E8D860F4A4F9D8935B980EEA23EEDCBC22FF6804B1E22EC8340F447155F3`. Si no coincide, el DLL no es el de este Candidato.
3. Escribe `RACKCAD`. En la ventana, «Nuevo» › tarjeta «Torre de picking».

## 2. Casos

### OV-01. Los campos y la casilla nuevos
1. Mira los campos de la torre.
2. Mira «Vistas a insertar» y la lista de «Vista previa».

Debe verse:
- en el 1, después de «Fondo del bloque derecho (in)», dos campos nuevos: «Fondo de cabecera (in)», en 50, y «Fondo de cabecera sobre viga
  (in)», en 42. Al pasar el ratón, cada uno dice para qué es;
- en el 2, una quinta casilla marcada, «Piezas de la estructura». La lista de «Vista previa» tiene nueve vistas, y la última es «Piezas de la
  estructura».

Está mal si: falta un campo, o la casilla sale sin marcar.

### OV-02. La estructura en la lateral
Elige «Lateral (corte)» en la vista previa y míralo con calma.

Debe verse, además de los carriles, las tarimas y las flechas del Lote 1:
- **en cada bloque**, dos cabeceras de 50" de fondo. Cada cabecera tiene sus dos postes, horizontales abajo y arriba y diagonales. La primera
  va pegada a la cara de afuera. Entre cabecera y cabecera, y entre la segunda y el túnel, hay un hueco de 46" con un separador justo debajo
  de cada nivel;
- **en cada orilla del túnel**, un poste angosto, de piso a la altura de los postes;
- **sobre el túnel**, la viga, de orilla a orilla, a la altura del claro libre (87");
- **sobre la viga**, tres cabeceras de 42", con huecos de 41.5" y un separador debajo de cada nivel que cruza el túnel (N2, N3 y N4; N1 queda
  debajo de la viga y no lleva).

Está mal si: una pieza se sale de la torre, dos se enciman, o falta la viga o algún poste.

### OV-03. La tabla de piezas
Elige «Piezas de la estructura» en la vista previa.

Debe verse una tabla con las columnas Pieza, Medida, Por línea, Líneas y Total, y estas seis filas:

| Pieza | Medida | Por línea | Líneas | Total |
|---|---|---|---|---|
| Cabecera para pickeo | 50" × 305" | 4 | 21 | 84 |
| Poste de orilla del túnel | 4" × 305" | 2 | 21 | 42 |
| Viga del túnel | 14" × 292" | 1 | 21 | 21 |
| Cabecera sobre viga | 42" × 204" | 3 | 21 | 63 |
| Separador de cabecera | 41.5" | 12 | 21 | 252 |
| Separador de cabecera | 46" | 16 | 21 | 336 |

Arriba, el título «Torre 1: piezas de la estructura · 21 líneas de cabeceras». Son 21 líneas porque una torre de 20 frentes tiene una línea de
cabeceras más que frentes.

Está mal si: los totales no son «Por línea» × 21, o falta una fila.

### OV-04. Los fondos de cabecera cambian la estructura
Con «Lateral (corte)» en la vista previa:
1. «Fondo de cabecera»: escribe 100.
2. Escríbele 190.
3. Escríbele 0, después `x`, y después regrésalo a 50.
4. «Peralte de la viga (in)»: escribe 0, y después regrésalo a 14.
5. En la fila N2, cambia «Elevación (in)» a 101 (justo sobre la viga). Después regrésala a 105.

Debe verse:
- en el 1, una sola cabecera por bloque, con un hueco de 92" hasta el poste;
- en el 2, ninguna cabecera en los bloques y dos avisos (no son errores, se puede insertar):
  - «Bloque izquierdo: en 196" no cabe una cabecera de 190" con un separador de 12" y el poste de orilla de 4"; se dibuja sin cabeceras.»;
  - «Bloque derecho: …», igual;
- en el 3, «Fondo de cabecera: debe ser mayor que 0.» y después «Fondo de cabecera: escribe una medida en pulgadas.»;
- en el 4, sin viga ni cabeceras sobre el túnel, y el aviso «Sobre el túnel: sin viga (peralte 0) no hay dónde apoyar cabeceras; los niveles de
  arriba se dibujan sin ellas.»;
- en el 5, N2 se apoya en la viga: sobre el túnel ya no lleva separadores (no caben debajo), y en los bloques sí, justo debajo de N2. Nada
  queda dentro de la viga.

Está mal si: deja insertar con el 0 o la `x` del paso 3.

### OV-05. Insertar con los bloques provisionales
1. Con las cinco casillas marcadas, «Insertar en el dibujo…» y haz clic en el dibujo.
2. `ZOOM` › `E`.
3. Escribe `INSERT` y mira la pestaña de los bloques del dibujo actual. Cierra la paleta sin insertar nada.

Debe verse:
- en el 1, la ventana dice que AutoCAD insertó la torre en 9 bloques: los tres primeros nombres y «y 6 más»;
- en el 2, las nueve vistas en fila, sin encimarse. La lateral está donde hiciste clic, con la misma estructura que en la vista previa. La
  última vista es la tabla de piezas;
- en el 3, además de los nueve `RACKCAD_TORRE_…`, seis bloques que empiezan con `TORRE_`, uno por cada pieza de la tabla:
  - `TORRE_CABECERA_PARA_PICKEO_50_X_305_LATERAL`;
  - `TORRE_POSTE_DE_ORILLA_DE_TUNEL_4_X_305_LATERAL`;
  - `TORRE_VIGA_DE_TUNEL_14_X_292_LATERAL`;
  - `TORRE_CABECERA_SOBRE_VIGA_42_X_204_LATERAL`;
  - `TORRE_SEPARADOR_DE_CABECERA_41.5_LATERAL`;
  - `TORRE_SEPARADOR_DE_CABECERA_46_LATERAL`.

Está mal si: falta una pieza en la lateral, o los bloques `TORRE_` tienen otros nombres.

### OV-06. Tu bloque manda y nunca se redefine
1. Dibuja un círculo de radio 2 con centro en 0,0. Con `BLOCK`, haz un bloque llamado `TORRE_POSTE_DE_ORILLA_DE_TUNEL_4_X_305_LATERAL`, con
   punto base 0,0, que tenga solo el círculo. AutoCAD avisará que el bloque ya existe: acepta redefinirlo.
2. `REGEN`. Mira los postes de orilla de la lateral insertada en el OV-05.
3. «Insertar en el dibujo…» otra vez y haz clic más abajo. `ZOOM` › `E`.

Debe verse:
- en el 2, en lugar de cada poste de orilla, tu círculo: en el poste izquierdo, en su esquina inferior izquierda; en el derecho, en su esquina
  inferior **derecha**, porque las piezas del bloque derecho van en espejo (D-23). Esto es lo que pasa cuando dibujes tus piezas: las torres ya
  insertadas toman tu bloque;
- en el 3, la lateral nueva también lleva tu círculo, en los mismos lugares, y el bloque sigue teniendo solo el círculo. **RackCad no regresó
  el poste provisional.**

Está mal si: en el 3 el poste provisional vuelve a aparecer, en la torre nueva o en la vieja, o los dos círculos quedan del mismo lado de su
poste.

### OV-07. Deshacer
Escribe `U`, uno por uno, y mira el dibujo después de cada uno. Algunas órdenes, como `ZOOM`, cuentan como un paso más: el `U` que
deshace una de ellas solo regresa la vista.

Debe verse, en este orden:
- un `U` quita las nueve vistas de la segunda inserción a la vez; la primera torre sigue con tu círculo;
- más adelante, un `U` deshace tu `BLOCK`: vuelve el poste provisional en la primera torre, y el círculo suelto del paso 1 del OV-06 queda
  otra vez en 0,0;
- después, un `U` quita las nueve vistas de la primera inserción a la vez.

Está mal si: un `U` deja una inserción a medias.

## 3. Al terminar

Si el dibujo es solo de prueba, ciérralo sin guardar. Nada de este lote se guarda en el dibujo, salvo las vistas y los bloques que hayas dejado.
