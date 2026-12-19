# Guía de la validación: posición, tamaño y monitores de la ventana RackCad

- **Qué se prueba:** un botón nuevo en la cabecera de la ventana RackCad, «Posición y tamaño de la ventana», con un menú para moverla entre monitores, maximizarla,
  ponerla a media pantalla, centrarla, acoplarla y devolverle su tamaño. Y el arreglo de H175: la ventana ya no salta de sitio al pedir `RACKCAD`.
- **Cuánto es:** ocho casos, unos 15 minutos, con tus dos monitores.
- **Dibujo:** uno nuevo, o uno tuyo. Nada de esto cambia el dibujo.
- **Si algo falla:** anota el caso y el texto que sale, y sigue con el siguiente.

## Antes de empezar

1. Cierra AutoCAD del todo y vuelve a abrirlo. Este DLL trae solo este cambio: no incluye lo que tienes pendiente de probar en otros DLL.
2. `NETLOAD`, elige este archivo y, si pregunta, «Load Once»:

```text
D:\i80-ov\RackCad.Plugin.dll
```

3. Escribe `RACKCAD`. El botón está arriba a la derecha, junto a la ayuda. `Esc` o un segundo clic cierran el menú.

## Caso 1. Cambiar de monitor

1. Con la ventana suelta, abre el menú y pulsa el otro monitor. Después, «Mover al siguiente monitor».
2. «Maximizar», y otra vez «Mover al siguiente monitor».
3. «Restaurar tamaño anterior». Estírala con el ratón casi hasta el tamaño del monitor grande, pásala al otro monitor y tráela de vuelta.

**Debe verse:** va al monitor que pediste y entera. Maximizada, llega maximizada. La grande se encoge en el monitor chico y al volver recupera su tamaño.

## Caso 2. Maximizar y restaurar

1. «Maximizar» dos veces seguidas y luego «Restaurar tamaño anterior».

**Debe verse:** llena el monitor sin tapar la barra de tareas, y vuelve al tamaño y al sitio que tenía.

## Caso 3. Medias pantallas y centrar

1. «Mitad izquierda», «Mitad derecha», «Centrar en pantalla» y «Restaurar tamaño anterior».

**Debe verse:** cada mitad ocupa media pantalla del monitor donde está la ventana. Al centrar conserva el tamaño que tiene en ese momento, el de la mitad. Al restaurar
vuelve el tuyo.

## Caso 4. Acoplar

1. «Acoplar a la izquierda» y «Desacoplar». Después, «Acoplar a la derecha».
2. Acoplada, pulsa «Maximizar». Luego «Restaurar tamaño anterior».

**Debe verse:** se pega al marco de AutoCAD con su ancho normal, y al desacoplarla vuelve a su tamaño y su sitio. «Maximizar» la suelta sola.

## Caso 5. Que no salte de sitio (H175)

1. Arrástrala hasta que quede repartida entre los dos monitores. Ciérrala con su X y escribe `RACKCAD`.
2. Arrástrala hasta que casi no se vea, por ejemplo hacia abajo. Ciérrala y escribe `RACKCAD`.

**Debe verse:** en el paso 1 aparece donde la dejaste. En el 2 vuelve entera a la pantalla.

## Caso 6. Con un borrador abierto

1. Abre o crea un rack en la ventana, cambia un dato sin actualizar el dibujo y repite los casos 2, 3 y 4.
2. Cambia a otro dibujo y vuelve.

**Debe verse:** el borrador sigue abierto, con el cambio que hiciste.

## Caso 7. Cerrar y volver a abrir AutoCAD

1. Descarta el borrador del caso 6: con cambios sin escribir, RackCad no deja cerrar el dibujo. Con el menú, deja la ventana en el segundo monitor.
2. Cierra AutoCAD con su X, **con un dibujo abierto**. Ábrelo, carga el DLL y escribe `RACKCAD`.

**Debe verse:** aparece en el segundo monitor, entera y en el mismo sitio.

## Caso 8. Ventana estrecha y restablecer

1. Estrecha la ventana todo lo que deje y abre el menú.
2. «Restablecer posición y tamaño».

**Debe verse:** el botón se ve entero y el menú se puede usar, con desplazamiento si hace falta. La ventana queda centrada y con su tamaño inicial.

## Lo que ya se sabe

- Si cierras el último dibujo y después AutoCAD, AutoCAD no recuerda dónde quedó la ventana. Con un dibujo abierto, sí.
- Repartida entre los dos monitores se respeta al pedir `RACKCAD`. Al reiniciar, AutoCAD la pone entera en el monitor donde se veía más.
- «Acoplar» funciona aunque «Allow Docking» esté apagado en la ventana: AutoCAD no deja leer esa opción.
- En el ancho mínimo, el botón «Mostrar la lista» sale recortado. Ya pasaba antes.
- Monitor vertical, un solo monitor y monitor desconectado solo están probados con simulación.

## Resultado

Escríbeme «posición de la ventana: todo bien», o el número del caso que falló y lo que salió.
