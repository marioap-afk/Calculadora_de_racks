# I-81: guía de la Owner Validation

- **Qué se prueba:** `RACKRENOMBRAR`, que da nombres en secuencia a varios racks a la vez. Son diez casos, los OV-01 a OV-10 del
  [Freeze](../../initiatives/I-81-freeze.md) §7, unos 35 minutos.
- **Quién:** el Owner, en AutoCAD 2025. Los casos 1 a 9, en un dibujo nuevo en pulgadas. El 10, en **copias** de dibujos tuyos anteriores.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el número del caso y el texto exacto que sale, y sigue con el siguiente.
- **En todos:** primero eliges los racks en el dibujo y pulsas Enter; después se abre «Renombrar racks» con sus opciones. Cada vez que se abre empieza sin
  prefijo, en el número 1 y sin considerar fondos.

## 1. Preparación

1. Cierra AutoCAD del todo y ábrelo con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` y elige el DLL del Candidato. Su ruta y su SHA-256 están en la [evidencia](I-81-evidence.md) §9. Si pregunta, «Load Once».
3. `RACKCAD`. Con «Nuevo» inserta estos cinco racks **en escalera**: cada uno más a la derecha y más abajo que el anterior. En los Selectivos activa «Numerar
   frentes» y «Colocar nombre de rack», y en el Dinámico «Colocar nombre de rack».

| Rack | Sistema | Fondos | Vistas |
|---|---|---|---|
| A | Selectivo | 1 | Frontal |
| B | Selectivo | 2 | Frontal, y aparte su lateral y su planta |
| C | Selectivo | 3 | Frontal |
| D | Selectivo | 1 | Frontal |
| E | Dinámico | — | Lateral |

Coloca el lateral y la planta de B lejos de la escalera, para poder elegir la escalera sola.

4. En la ventana RackCad pulsa «Volver a leer la lista». Deben salir los cinco racks.

## 2. Casos

### Caso 1. El orden de los clics (OV-01)

1. `RACKRENOMBRAR`. Haz clic en C, luego en A y luego en D. Enter.
2. Prefijo `VNA `, con un espacio al final.

**Debe verse:** la tabla trae C, A y D en ese orden, con `VNA 1`, `VNA 2` y `VNA 3`. En el dibujo no cambia nada todavía.

3. «Aplicar».

**Debe verse:** los nombres nuevos sobre los racks, sin hacer Regen, y en la lista de la ventana RackCad.

### Caso 2. Con ventana y por direcciones (OV-02)

1. Gira el frontal de B con `ROTATE`, unos 30°, con el punto base en su centro. Refleja C con `MIRROR`, con un eje vertical por su centro, y borra el
   original. Los cinco deben seguir en escalera.
2. `RACKRENOMBRAR`, elige la escalera (A a E) con una sola ventana. Enter.
3. En «Orden» prueba las cuatro direcciones. Mira la tabla después de cada una.

**Debe verse:** «De izquierda a derecha» y «De arriba abajo» dan A, B, C, D, E; «De derecha a izquierda» y «De abajo arriba» dan E, D, C, B, A. También un aviso de
que los racks no comparten una misma clase de vista, porque E solo tiene lateral.

4. «Cancelar». Escribe `UCS`, `Z`, `90`, y luego `PLAN` y Enter, para que la pantalla gire con el SCP. Repite los pasos 2 y 3.

**Debe verse:** el orden sigue lo que ves ahora en pantalla: «De izquierda a derecha» da E, D, C, B, A, y «De arriba abajo» da A, B, C, D, E.

5. «Cancelar». Escribe `UCS`, `W`, y luego `PLAN` y Enter.

**Debe verse:** los nombres del dibujo no cambiaron en todo el caso.

### Caso 3. Un identificador por fondo (OV-03)

1. `RACKRENOMBRAR`. Haz clic en A, B, C y D. Enter.
2. Prefijo `VNA `. Marca «Considerar fondos de Selectivo».

**Debe verse:** `VNA 1`, `VNA 2 - 3`, `VNA 4 - 5 - 6` y `VNA 7`, y «7 identificadores usados».

3. Cambia a letras, con inicio `Z` y prefijo `SEL `. Elige la fila de A y pulsa «Quitar».

**Debe verse:** B `SEL Z - AA`, C `SEL AB - AC - AD` y D `SEL AE`. A sale como quitado y sin nombre nuevo.

4. «Aplicar».

### Caso 4. Quitar, devolver y mover (OV-04)

1. `RACKRENOMBRAR`. Haz clic en A, B, C, D y E. Enter.
2. Elige la fila de A y pulsa «Quitar»; luego «Devolver». Elige la de E y pulsa «Subir».

**Debe verse:** los nombres nuevos se recalculan en cada paso, y E queda antes que D.

3. «Cancelar».

**Debe verse:** el dibujo queda igual.

### Caso 5. Todas las vistas, y la etiqueta correcta (OV-05)

1. `RACKRENOMBRAR`. Elige B y Enter. Sin prefijo, «Aplicar»: B pasa a llamarse `1`.
2. `RACKRENOMBRAR`. Elige **solo la planta** de B y Enter. Prefijo `VNA `, «Aplicar».

**Debe verse:** la frontal, el lateral y la planta de B dicen `VNA 1`. El número del frente 1 sigue siendo `1`.

El caso 10 lo repite sobre un dibujo anterior.

### Caso 6. Intercambiar nombres (OV-06)

1. `RACKRENOMBRAR`. Haz clic en A y luego en D. Enter. Letras, prefijo `SEL `, «Aplicar»: A es `SEL A` y D es `SEL B`.
2. `RACKRENOMBRAR`. Haz clic en **D** y luego en **A**. Enter. Letras, prefijo `SEL `, «Aplicar».

**Debe verse:** ahora D es `SEL A` y A es `SEL B`. Con un clic en cada rack, la paleta de propiedades de AutoCAD dice ese mismo nombre de bloque.

3. Dibuja un círculo y hazlo un bloque llamado `AJENO 1`.
4. `RACKRENOMBRAR`. Elige A y Enter. Prefijo `AJENO `.

**Debe verse:** un aviso dice que el bloque `SEL B` conserva su nombre de AutoCAD porque el nuevo lo tiene otro bloque, y «Aplicar» sigue encendido.

5. «Aplicar».

**Debe verse:** A dice `AJENO 1` en el dibujo y en la lista, y su bloque se sigue llamando `SEL B`.

### Caso 7. Un solo `U` (OV-07)

1. Con la ventana RackCad abierta, `RACKRENOMBRAR`. Haz clic en A, C y E. Enter. Prefijo `LOTE `, «Aplicar».

**Debe verse:** la lista de la ventana ya dice `LOTE 1`, `LOTE 2` y `LOTE 3`.

2. Escribe `U` **una** vez.

**Debe verse:** vuelven los tres nombres anteriores en el dibujo.

3. Justo después, escribe `REDO`.

**Debe verse:** regresan los tres nombres nuevos en el dibujo. La lista de la ventana no se entera sola de un `U` ni de un `REDO`: después de probarlos, pulsa
«Volver a leer la lista».

### Caso 8. Trabajo sin escribir (OV-08)

1. En la ventana abre A en el editor, cambia algo y **no** pulses «Actualizar». Abre también D, sin cambiar nada.
2. `RACKRENOMBRAR`. Haz clic en A y en D. Enter. Prefijo `BOR `.

**Debe verse:** A sale con el motivo de que tiene trabajo sin escribir, y «Aplicar» está apagado.

3. Pulsa «Quitar los que tienen error».

**Debe verse:** A queda quitado, D tiene el nombre nuevo `BOR 1` y «Aplicar» se enciende.

4. «Aplicar».

**Debe verse:** D se llama `BOR 1`. A conserva su nombre, y su cambio sin escribir sigue en la ventana. Descártalo antes de seguir.

### Caso 9. Un nombre que ya existe (OV-09)

1. `RACKRENOMBRAR`. Elige E y Enter. Prefijo `BOR `.

**Debe verse:** antes de aplicar, un aviso dice que otro rack del dibujo se llama igual (es D), y «Aplicar» está encendido.

2. «Aplicar».

**Debe verse:** E y D se llaman `BOR 1`.

### Caso 10. Dibujos anteriores, los seis sistemas y el BOM (OV-10, y OV-05 con datos anteriores)

1. Usa **copias** de dibujos hechos con una versión anterior que tengan, entre todas, los seis sistemas: Selectivo, Dinámico, Push Back, Cantilever,
   Cabecera y Cama. Si ninguno los tiene todos, repite el caso con varias copias. El Selectivo debe tener varias vistas y «Colocar nombre de rack».
2. En una de las copias, usa un Selectivo con frontal, lateral y planta, frentes numerados y el nombre dibujado. Repite con él los dos pasos del caso 5.

**Debe verse:** lo mismo que en el caso 5. Las tres vistas dicen `VNA 1`, y el número del frente 1 sigue siendo `1`.

3. Saca el BOM de un rack y el total con `RACKBOMTOTAL`, y guárdalos.
4. `RACKRENOMBRAR`. Elige **solo una vista** de cada rack, de los seis sistemas. Enter. Prefijo `OV `, «Aplicar».

**Debe verse:** cambia el nombre de todas las vistas de cada rack, también de las que no elegiste, y la etiqueta de las que ya la tenían. Cantilever, Cabecera y
Cama no dibujan el nombre: mira el suyo en la lista de la ventana. Los números de los frentes siguen igual.

5. Guarda, cierra y vuelve a abrir. Abre con `RACKEDITAR` un Selectivo, un Dinámico o un Push Back y pulsa «Actualizar». Saca los dos BOM otra vez.

**Debe verse:** los nombres nuevos siguen ahí, y los BOM tienen las mismas partidas y cantidades. El BOM usa el nombre de una Cabecera y de una Cama como
descripción de la pieza, así que ahí, y en el total, puede salir el nombre nuevo.

## 3. Lo que no hace

- No renombra al duplicar ni al rellenar un almacén, y no cambia el nombre de un solo fondo.
- El `U` que sigue a un «Cancelar» puede gastar un paso vacío de AutoCAD. No cambia el dibujo.
- No cambia los editores clásicos: al abrirlos enseñan el nombre nuevo.
