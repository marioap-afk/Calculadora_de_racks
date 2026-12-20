# I-81: guía de la Owner Validation

- **Qué se prueba:** `RACKRENOMBRAR`, que da nombres en secuencia a varios racks a la vez. Son diez casos, unos 25 minutos. Es la matriz OV-01 a OV-10 del
  [Freeze](../../initiatives/I-81-freeze.md) §7.
- **Quién:** el Owner, en AutoCAD 2025, con el DLL de abajo y un dibujo nuevo en pulgadas. El caso 10 usa una **copia** de un dibujo tuyo anterior.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el número del caso y el texto exacto que sale, y sigue con el siguiente.

## 1. Preparación

1. Cierra AutoCAD del todo y ábrelo con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` y elige el DLL del Candidato. Su ruta y su SHA-256 están en la [evidencia](I-81-evidence.md) §9. Si pregunta, «Load Once».
3. `RACKCAD`. En «Nuevo» inserta cuatro Selectivos en vista frontal, en una fila, con uno, dos, dos y un fondo. Activa en ellos «Colocar nombre de rack».
   Al segundo insértale también la planta y el lateral.

## 2. Casos

### Caso 1. El orden de los clics (OV-01)

1. `RACKRENOMBRAR`. Haz clic en el tercero, el primero y el cuarto. Enter.
2. Prefijo `VNA `, con un espacio al final.

**Debe verse:** la tabla los trae en el orden en que los elegiste, con `VNA 1`, `VNA 2` y `VNA 3`. El nombre escrito en el dibujo no cambia todavía.

3. «Aplicar».

**Debe verse:** los nombres nuevos en el dibujo, sin hacer Regen, y en la lista de la ventana RackCad.

### Caso 2. Con ventana y por direcciones (OV-02)

1. Gira un rack con `ROTATE` y refleja otro con `MIRROR`.
2. `RACKRENOMBRAR`, elige todos con una ventana. Cambia «Orden»: «De izquierda a derecha», «De derecha a izquierda», «De arriba abajo» y «De abajo arriba».
3. «Cancelar». Gira el SCP 90° (`UCS`, `Z`, `90`) y repite. Al terminar, `UCS`, `W`.

**Debe verse:** la tabla sigue la dirección que se ve en pantalla con ese SCP. Al cancelar no cambia nada.

### Caso 3. Un nombre por fondo (OV-03)

1. `RACKRENOMBRAR`, elige los cuatro de izquierda a derecha. Marca «Considerar fondos de Selectivo».

**Debe verse:** `VNA 1`, `VNA 2 - 3`, `VNA 4 - 5` y `VNA 6`, y «6 identificadores usados».

2. Elige letras, inicio `Z` y prefijo `SEL `.

**Debe verse:** `SEL Z`, `SEL AA - AB`, `SEL AC - AD` y `SEL AE`. «Aplicar».

### Caso 4. Quitar, devolver y mover (OV-04)

1. `RACKRENOMBRAR`, elige los cuatro. Quita el primero, devuélvelo, y sube el último con el botón de mover.
2. «Cancelar».

**Debe verse:** los nombres nuevos se recalculan en cada paso. El quitado sale sin nombre nuevo. Al cancelar, el dibujo queda igual.

### Caso 5. Todas las vistas, y la etiqueta correcta (OV-05)

1. Ponle el nombre `1` al rack de tres vistas, con «Numerar frentes» activado.
2. `RACKRENOMBRAR`, elige **solo su planta**, prefijo `VNA `, «Aplicar».

**Debe verse:** cambian el nombre de las tres vistas y sus tres etiquetas. El número del frente 1 sigue siendo `1`.

### Caso 6. Intercambiar nombres (OV-06)

1. Deja un rack con el nombre `SEL A` y otro con `SEL B`.
2. `RACKRENOMBRAR`, letras, prefijo `SEL `, inicio `A`. Elige primero `SEL B` y luego `SEL A`. «Aplicar».

**Debe verse:** se intercambian los nombres.

3. Dibuja un círculo y hazlo un bloque llamado `VNA 1`. Renombra uno de los dos racks a `VNA 1`.

**Debe verse:** un aviso dice qué bloque conserva su nombre de AutoCAD, y el rack pasa a llamarse `VNA 1`.

### Caso 7. Un solo `U` (OV-07)

1. Con la ventana RackCad abierta, renombra tres racks. Escribe `U` **una** vez, y luego `REDO`.

**Debe verse:** con `U` vuelven los tres nombres en el dibujo, y con `REDO` regresan los nuevos. La lista de la ventana enseña los nombres nuevos al aplicar.
Después de un `U` escrito a mano hay que pulsar «Volver a leer la lista», como tras cualquier otra orden.

### Caso 8. Trabajo sin escribir (OV-08)

1. En la ventana abre dos racks en el editor. En uno cambia algo y no pulses «Actualizar». El otro déjalo abierto sin cambios.
2. `RACKRENOMBRAR`, elige los dos.

**Debe verse:** el que tiene cambios sale con su motivo y «Aplicar» está apagado. «Quitar los que tienen error» lo deja fuera y el otro se renombra. El
borrador sigue en la ventana.

### Caso 9. Un nombre que ya existe (OV-09)

1. Renombra un rack con el nombre de otro que no elegiste.

**Debe verse:** un aviso dice que otro rack se llama igual, y «Aplicar» sigue encendido.

### Caso 10. Los seis sistemas, guardar y BOM (OV-10)

1. Abre una **copia** de un dibujo tuyo con varios sistemas (Selectivo, Dinámico, Push Back, Cantilever, Cabecera y Cama, los que tengas).
2. Saca el BOM de un rack y el total, y guárdalos.
3. Renombra varios. Guarda, cierra y vuelve a abrir.
4. Abre uno con `RACKEDITAR` y pulsa «Actualizar». Saca los dos BOM otra vez.

**Debe verse:** los nombres nuevos siguen ahí, y los BOM tienen las mismas partidas y cantidades.

## 3. Lo que no hace

- No renombra al duplicar ni al rellenar un almacén, y no cambia los nombres de un solo fondo.
- `U` después de «Cancelar» gasta un paso vacío de AutoCAD y no cambia el dibujo.
- No entra en los editores clásicos: solo cambia el nombre que guardan los racks.
