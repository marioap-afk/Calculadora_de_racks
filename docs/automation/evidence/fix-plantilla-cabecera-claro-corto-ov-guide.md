# Guía de la validación: plantillas de cabecera que crecían sin diagonales

- **Fecha:** 2026-12-17.
- **Qué se prueba:** una plantilla de cabecera con los paneles acortados, o muy baja, se ponía en un poste más alto y los paneles de arriba quedaban **sin diagonal**,
  en el dibujo y en el BOM. Ahora la llevan.
- **Cuánto es:** tres casos, unos 10 minutos. En el 1 y el 2 no tienes que crear nada: te dejo un dibujo hecho con la versión anterior, que tiene el fallo.
- **Lo que ya hice yo:** estos tres casos en mi AutoCAD, y salieron bien. No sustituye a tu validación.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.

## Antes de empezar

1. Cierra AutoCAD del todo y vuelve a abrirlo.
2. `NETLOAD`, elige este archivo y, si pregunta, «Load Once». Es otro DLL, no el de la guía de 28 casos:

```text
D:\fix-claro-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll
SHA-256  E230FBCB9FCCAE25BE5BA538F0C7CEAE645B77736F541B48D891A870B45B6996
```

3. Abre `D:\ov-todo-guia\Cabeceras-antes.dwg` y escribe `RACKCAD`.

El dibujo tiene cuatro racks y dos plantillas. Todos sus postes usan la plantilla que dice la tabla:

| Rack | Sistema | Plantilla | Diagonales por cabecera, en el dibujo | Las que debe llevar |
|---|---|---|---|---|
| `S1` | Selectivo | `CORTA`: paneles de 36 in | 2 | 6 |
| `D1` | Dinámico | `CORTA` | 2 | 5 |
| `S2` | Selectivo | `BAJA`: cabecera de 48 in | 0 | 5 |
| `P1` | Push Back | `BAJA` | 0 | 4 |

## Caso 1. Abrir un dibujo de antes

1. Mira en el dibujo la lateral de `S1` y la de `S2`.
2. En la ventana: «BOM y lista de racks» › `S1` › despliega la cabecera y mira el renglón «Diagonal». Haz lo mismo con `S2`.

**Debe verse:** el dibujo sigue como estaba, con las diagonales que faltan. El BOM ya cuenta las correctas: 6 por cabecera en `S1` y 5 en `S2`.
**Está mal si:** algún rack cambia solo al abrir el dibujo, o el BOM dice 2 o 0.

## Caso 2. Corregir todos los racks de una plantilla

1. «Plantillas de dibujo» › `CORTA`. Dice «Al día», aunque sus racks estén mal dibujados: la página compara la plantilla, no el dibujo. Ya se sabe y no es parte de este
   arreglo.
2. «Modificar cabecera…» › «Alzado» › elige `H1` › en «Notas» escribe cualquier cosa. «Aplicar al borrador».
3. «Actualizar 2 racks…» y confirma con «Actualizar 2 racks». Mira las laterales de `S1` y `D1`.
4. En AutoCAD, una sola `U`. Mira otra vez, y luego `REDO`.
5. Haz los pasos 1 a 3 con `BAJA` y mira `S2` y `P1`.

**Debe verse:** cada cabecera lleva las diagonales de la última columna de la tabla. Arriba solo queda sin diagonal el remate, que es más corto que un panel entero. En
`S1` y `D1` también cambian de lugar las horizontales de arriba y hay una menos. La `U` deja los dos racks como estaban, y el `REDO` los vuelve a corregir.
**Está mal si:** queda sin diagonal algún panel entero, cambia un rack que no usa esa plantilla, o la `U` deshace solo uno de los dos.

## Caso 3. Una plantilla nueva

1. «Plantillas de dibujo» › «Nueva cabecera…», nombre `NUEVA`, partir de «Cabecera estándar formada».
2. «Modificar cabecera…» › «Alzado». Elige `P1` y pon su «Claro» en 36; haz lo mismo con `P2`. «Aplicar al borrador» › «Guardar en el dibujo».
3. «Nuevo» › «Selectivo en esta ventana», nombre `S3`. «Avanzado» › «Cabecera de cada poste» › «Todos», elige `NUEVA` y pulsa «Aplicar a 3».
4. «Insertar en el dibujo…», con la lateral marcada.

**Debe verse:** los postes miden 240 in y cada cabecera lleva 6 paneles con diagonal, más el remate de arriba sin ella: igual que `S1` ya corregido.
**Está mal si:** falta alguna diagonal.

## Lo que ya se sabe

- El cambio solo alcanza a las plantillas con «El que calcula cada poste». Las de alto fijo salen igual que antes.
- Si ya cotizaste o fabricaste con una plantilla así, compara el BOM de antes con el de ahora: faltaban diagonales.

## Resultado

Escríbeme «plantillas de cabecera: todo bien», o el número del caso que falló y lo que salió.
