# Guía de la validación: tarimas por celda (ID2)

- **DLL:** pendiente. La ruta y su SHA-256 se dan con el Candidato, fuera de este documento. No uses otro.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Estado:** sin ejecutar.

## Antes de empezar

1. Cierra AutoCAD y vuelve a abrirlo. `NETLOAD` con el DLL del Candidato y abre un dibujo nuevo.
2. `RACKCAD` › «Nuevo» › «Selectivo en esta ventana». Nombre `A1`, 4 frentes, 2 fondos, 3 niveles y 2 tarimas por nivel.
3. En «Avanzado» marca «Mostrar tarimas» y los números de nivel, y pon las cotas. En «Extremos y seguridad» elige una bota, un tope y un desviador.
4. Inserta las frontales de los dos fondos, la planta y todos los cortes laterales. Guarda el BOM de `A1`: es la referencia de todos los casos.

## Casos

**A1. Un puente.** Selecciona F2 · N1 y pon «Dibujar tarimas» en «No». Actualiza.
**Debe verse:** en F2 desaparecen solo las tarimas de N1, con su larguero en su sitio. La celda dice «sin tarima». El BOM es igual al de referencia.
**Está mal si:** se mueve algo, cambia el BOM o falta una tarima de otra celda.

**A2. Un solo fondo.** Elige «Fondo 2» y quita las tarimas de F3 · N2.
**Debe verse:** faltan en la frontal del fondo 2 y siguen en la del fondo 1. En los cortes de los postes de F3 se sigue viendo la tarima del frente vecino.
**Está mal si:** cambia el fondo 1.

**A3. Guardar y abrir.** Guarda, cierra, abre el dibujo y `RACKEDITAR` sobre `A1`. Después, una `U` y un `REDO` tras cambiar una celda.
**Debe verse:** cada celda conserva lo elegido, y la `U` y el `REDO` devuelven cada estado.

**A4. La casilla general.** Quita «Mostrar tarimas» y vuelve a ponerla.
**Debe verse:** sin ella no sale ninguna; al ponerla vuelven todas menos las que quitaste.
