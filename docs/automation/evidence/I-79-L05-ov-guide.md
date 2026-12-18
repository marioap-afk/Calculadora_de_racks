# I-79 Lote 5: guía de la Owner Validation

- **Candidato:** `8ee9dcec74bb4eee0500253424c588a42ed22f9d` (rama `feature/i79-l05-la-torre-en-la-ventana`).
- **Qué se prueba:** una torre del dibujo **se reabre** en la página «Torre de picking» (con «Editar aquí» de la lista o con `RACKEDITAR`) y
  **«Actualizar en el dibujo» la vuelve a dibujar en su lugar**, con un solo «U» para deshacerlo. Son nueve casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión, con un solo DLL y en un dibujo nuevo (salvo OV-09, en una copia de un dibujo tuyo).
- **Orden:** haz los casos en este orden.
- **Si algo falla:** anota el caso y el texto exacto, y sigue con el siguiente.
- **Este DLL ya incluye los Lotes 1 a 4.** Sus guías se pueden hacer con este mismo DLL. Lo único distinto: `RACKEDITAR` sobre una torre ya no
  explica que no se reabre (OV-06 del Lote 4): ahora la abre en la ventana, y la lista ofrece «Editar aquí» en una torre.
- **Recorrido antes:** las pruebas de la torre, la suite completa de Core y la CI pasaron sobre el Candidato; una revisión independiente encontró un mayor y varios menores, todos corregidos (D-44); la prueba de sensibilidad detectó 15 de 15 errores puestos a propósito. **No se hizo prueba de humo en AutoCAD**: esta sesión no manejó la pantalla. Esta guía es la primera vez
  que se ve en AutoCAD.

## 1. Preparación

1. Cierra del todo cualquier AutoCAD que tenga cargado otro DLL de RackCad. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` › `D:\i79-l05-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Si pregunta, «Load Once». Su SHA-256 es `73BF8FDAFAC8C330799C0CEED564C9A9C0D2A51872283D660CD740B8C98253F6`. Si no coincide, el DLL no es el de este Candidato.
3. Escribe `RACKCAD`. En la ventana, «Nuevo» › tarjeta «Torre de picking». Deja el «Nombre» en blanco e inserta la torre con todas las vistas
   («Insertar en el dibujo…» y un punto). Es «Torre 1», con nueve vistas.

## 2. Casos

### OV-01. «Editar aquí» abre la torre en su página
1. En la lista de la ventana, elige «Torre 1» (grupo «Torre de picking»).
2. Pulsa «Editar aquí» en el recuadro «Esta es una torre de picking…».

Debe verse:
- en el 1, el recuadro con el botón «Editar aquí»;
- en el 2, la página «Torre de picking» con una banda arriba: «Editando la torre «Torre 1» del dibujo. «Actualizar en el dibujo» la vuelve a
  dibujar en su lugar; «Insertar en el dibujo…» inserta otra torre.», y en sus campos el corte que insertaste (el ejemplo, con «Torre 1» en
  el «Nombre»);
- abajo, el botón «Actualizar en el dibujo» encendido, junto a «Insertar en el dibujo…».

Está mal si: no hay «Editar aquí», la página abre con otro corte, o sale un error.

### OV-02. «Actualizar en el dibujo» la vuelve a dibujar en su lugar
1. Cambia «Frentes» a 12 y la altura del nivel 2 a 110.
2. «Actualizar en el dibujo».
3. `ZOOM` › `E`, y mira la página «BOM».

Debe verse:
- en la página: «AutoCAD volvió a dibujar la torre «Torre 1» en su lugar: sus 9 vistas. Un «U» lo deshace.»;
- en la línea de órdenes, la misma frase, empezando con «RackCad: »;
- las nueve vistas en el mismo lugar que antes (no se pide ningún punto), ya con 12 frentes y el nivel 2 más arriba; la tabla de posiciones y
  la de piezas, con las cuentas nuevas;
- en «BOM» (vuelve a leerla), la torre con las líneas de cabeceras de 12 frentes (13 líneas).

Está mal si: AutoCAD pide un punto, aparece una segunda torre, alguna vista queda como estaba, o una vista se mueve.

### OV-03. Un «U» lo deshace
1. Sin hacer `ZOOM` ni nada después del OV-02, escribe `U` una vez.
2. Pulsa «Editar aquí» otra vez.

Debe verse: en el 1, las nueve vistas como estaban antes del OV-02 (20 frentes), en la pantalla y sin `REGEN`. En el 2, la página lee la torre
otra vez y muestra 20 frentes.

Recuerda: si haces un `ZOOM` entre la actualización y el `U`, el primer `U` solo regresa la vista.

Está mal si: queda alguna vista con 12 frentes, o el `U` se lleva la torre entera.

### OV-04. El nombre de la página pasa a la torre
1. En la página (con «Torre 1» abierta), escribe «Torre Sur» en el «Nombre» y pulsa «Actualizar en el dibujo».
2. Mira la lista y los títulos de las vistas.
3. Borra el «Nombre» (en blanco) y pulsa «Actualizar en el dibujo» otra vez.

Debe verse: en el 2, la torre se llama «Torre Sur» en la lista, y los títulos de sus vistas empiezan con «Torre Sur». Los nombres de los bloques
no cambian (siguen con `RACKCAD_TORRE_Torre_1`). En el 3, el nombre en blanco conserva «Torre Sur», y la página lo vuelve a mostrar.

Está mal si: la torre se queda sin nombre, la lista no cambia, o un título dice el nombre anterior.

### OV-05. Un nivel menos borra su planta; uno más lo avisa
1. Quita el último nivel («Quitar» de su fila) y pulsa «Actualizar en el dibujo».
2. Vuelve a agregar un nivel («Agregar nivel») y pulsa «Actualizar en el dibujo».

Debe verse:
- en el 1: «… sus 8 vistas, y borró la planta de un nivel que ya no tiene. Un «U» lo deshace.» La planta de ese nivel desaparece del dibujo;
  la lista muestra la torre con una planta menos;
- en el 2: «… sus 8 vistas. Un nivel nuevo no tiene planta en el dibujo: para verla, inserta la torre otra vez. Un «U» lo deshace.» La
  lateral y las caras ya muestran el nivel nuevo; su planta no aparece.

Está mal si: queda la planta del nivel quitado, o aparece una planta nueva.

### OV-06. RACKEDITAR abre la torre en la ventana
1. Ve a la página «BOM» de la ventana.
2. `RACKEDITAR` y elige cualquier vista de la torre (por ejemplo la tabla de posiciones).
3. `RACKPROPIEDADES` y elige la misma vista.

Debe verse:
- en el 2, la ventana va a la página «Torre de picking» con la torre abierta (la banda «Editando la torre «Torre Sur»…»), y en la línea de
  órdenes «RackCad: la torre en «Torre de picking» de la ventana RackCad: se abrió la torre «Torre Sur».» No se abre ninguna ventana clásica;
- en el 3, en la línea de órdenes: «RackCad: «Propiedades» del rack en la ventana RackCad: la torre de picking no tiene pestaña
  «Propiedades»: «Editar aquí» de la lista, o RACKEDITAR, la abre en su página.»

Está mal si: se abre otro editor, sale el texto de antes («todavia no se reabre»), o la página no carga la torre.

### OV-07. Con cambios sin escribir no abre otra; «Dejar de editarla» la suelta
1. Inserta otra torre desde la página con «Insertar en el dibujo…» (déjale el nombre que tiene la página).
2. Cambia «Frentes» a 15, sin actualizar. Elige la torre nueva en la lista y pulsa «Editar aquí».
3. Elige otra vez «Torre Sur» en la lista y pulsa «Editar aquí».
4. Pulsa «Dejar de editarla» en la banda. Luego elige la torre nueva y pulsa «Editar aquí».
5. Pulsa «Volver al ejemplo» y otra vez «Editar aquí».

Debe verse:
- en el 1, la torre nueva se llama con el siguiente número («Torre 2» o el que siga), no «Torre Sur»; la página sigue editando «Torre Sur»;
- en el 2, la ventana dice «La página tiene cambios sin escribir de la torre «Torre Sur»: escríbelos con «Actualizar en el dibujo» o
  descártalos con «Volver al ejemplo» antes de abrir otra.», y la página no cambia;
- en el 3, la ventana muestra la página y dice «La torre «Torre Sur» ya está abierta en la página, con cambios sin escribir.»; los 15 frentes
  siguen ahí;
- en el 4, la banda y el botón «Actualizar en el dibujo» desaparecen y la página se queda con 15 frentes. El dibujo no cambia. La torre nueva
  todavía no se abre: la ventana dice «La página «Torre de picking» tiene un corte sin insertar: insértalo o pulsa «Volver al ejemplo» antes de
  abrir una torre del dibujo.»;
- en el 5, la página abre la torre nueva con su banda.

Está mal si: la página abre otra torre encima de los cambios, pierde los 15 frentes antes del 5, o el dibujo cambia en el 3 o el 4.

### OV-08. Una copia de RACKDUPLICAR se corrige al actualizarla
1. `RACKDUPLICAR` con todas las vistas de «Torre Sur»; colócala arriba.
2. En la lista, elige la copia («Torre Sur - copia»), «Editar aquí» y «Actualizar en el dibujo» sin cambiar nada.

Debe verse: en el 2, los títulos de la copia ya dicen «Torre Sur - copia» (antes de actualizar decían «Torre Sur»). La original no cambia.

Está mal si: cambia la original, o la copia sigue con los títulos de la original.

### OV-09. Tus dibujos de siempre no cambian
1. Abre una **copia** de un dibujo tuyo que tenga racks de RackCad (Selectivo, Dinámico, Push Back…). Nunca el original.
2. `RACKEDITAR` sobre un rack de los de siempre, y cancélalo sin cambiar nada. Mira la lista de la ventana y la página «BOM».

Debe verse lo mismo que con tu DLL de siempre: el editor de siempre, los mismos racks, grupos y cantidades. Ningún recuadro de torre.

Está mal si: un rack falta, cambia de grupo o de cantidades, `RACKEDITAR` abre otra cosa, o sale algún error. Cierra la copia sin guardar.

## 3. Al terminar

Cierra el dibujo nuevo sin guardar, o guárdalo con otro nombre si quieres conservar las torres. La Owner Validation y la integración en main son
tuyas: anota el resultado de cada caso.
