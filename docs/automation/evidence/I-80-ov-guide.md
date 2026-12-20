# Guía de la validación: posición, tamaño y monitores de la ventana RackCad

- **Qué se prueba:** un botón nuevo en la cabecera de la ventana RackCad, «Posición y tamaño de la ventana», con un menú para moverla entre monitores, maximizarla,
  ponerla a media pantalla, centrarla, acoplarla y devolverle su tamaño. Y el arreglo de H175: la ventana ya no salta de sitio al pedir `RACKCAD`.
- **Qué cambió desde el DLL anterior:** «Maximizar» en la laptop la dejaba a cuatro quintas partes de la pantalla. La laptop está al 125 % y el otro monitor al
  100 %, y RackCad no contaba con esa diferencia. También afectaba a las mitades y a centrar. Empieza por el caso 1, que es ese.
- **Cuánto es:** ocho casos, unos 20 minutos, con tus monitores de siempre.
- **Dibujo:** uno nuevo, o uno tuyo. Nada de esto cambia el dibujo.
- **Si algo falla:** anota el caso y el texto que sale, y sigue con el siguiente.

## Antes de empezar

1. Cierra AutoCAD del todo y vuelve a abrirlo. Este DLL trae solo este cambio: no incluye lo que tienes pendiente de probar en otros DLL.
2. `NETLOAD`, elige este archivo y, si pregunta, «Load Once»:

```text
D:\i80-ov2\RackCad.Plugin.dll
```

3. Escribe `RACKCAD`. El botón está arriba a la derecha, junto a la ayuda. `Esc` o un segundo clic cierran el menú.

## Caso 1. Maximizar en cada monitor

1. Con AutoCAD en el monitor grande, lleva RackCad a la laptop y pulsa «Maximizar». Púlsalo otra vez y después «Restaurar tamaño anterior».
2. Haz lo mismo con RackCad en el monitor grande, y en el tercero si lo tienes conectado.
3. Pasa AutoCAD a la laptop y repite los pasos 1 y 2. Si al arrastrar RackCad cambia de tamaño, es Windows: «Maximizar» lo
   corrige.

**Debe verse:** llena todo el monitor sin tapar la barra de tareas, esté donde esté AutoCAD. Al restaurar vuelve al tamaño y al sitio que tenía.

## Caso 2. Medias pantallas y centrar

1. En la laptop y en el monitor grande: «Mitad izquierda», «Mitad derecha», «Centrar en pantalla» y «Restaurar tamaño anterior».
2. Repítelo con AutoCAD en el otro monitor.

**Debe verse:** cada mitad ocupa media pantalla del monitor donde está la ventana. Al centrar conserva el tamaño que tiene en ese momento, el de la mitad. Al restaurar
vuelve el tuyo.

## Caso 3. Cambiar de monitor

1. Con la ventana suelta, abre el menú y pulsa el otro monitor. Después, «Mover al siguiente monitor».
2. «Maximizar», y otra vez «Mover al siguiente monitor».
3. «Restaurar tamaño anterior». Estírala con el ratón casi hasta el tamaño del monitor grande, pásala al otro monitor y tráela de vuelta.
4. Repite los pasos 1 y 2 con AutoCAD en el otro monitor.

**Debe verse:** va al monitor que pediste y entera. Maximizada, llega maximizada y lo llena. Si no cabe, se encoge, y al volver recupera su tamaño.

## Caso 4. Acoplar

1. «Acoplar a la izquierda» y «Desacoplar». Después, «Acoplar a la derecha».
2. Acoplada, pulsa «Maximizar». Luego «Restaurar tamaño anterior».

**Debe verse:** se pega al marco de AutoCAD con su ancho normal, y al desacoplarla vuelve a su tamaño y su sitio. «Maximizar» la suelta sola.

## Caso 5. Que no salte de sitio (H175)

1. Arrástrala hasta que quede repartida entre los dos monitores. Ciérrala con su X y escribe `RACKCAD`.
2. Arrástrala hasta que casi no se vea, por ejemplo hacia abajo. Ciérrala y escribe `RACKCAD`.

**Debe verse:** en el paso 1 aparece donde la dejaste. En el 2 vuelve entera a la pantalla.

## Caso 6. Con un borrador abierto

1. Abre o crea un rack en la ventana, cambia un dato sin actualizar el dibujo y maximízala, ponla a media pantalla, acóplala y desacóplala.
2. Cambia a otro dibujo y vuelve.

**Debe verse:** el borrador sigue abierto, con el cambio que hiciste.

## Caso 7. Cerrar y volver a abrir AutoCAD

1. Descarta el borrador del caso 6: con cambios sin escribir, RackCad no deja cerrar el dibujo. Con el menú, deja la ventana en el segundo monitor.
2. Cierra AutoCAD con su X, **con un dibujo abierto**. Ábrelo, carga el DLL y escribe `RACKCAD`.

**Debe verse:** aparece en el segundo monitor, entera.

## Caso 8. Ventana estrecha y restablecer

1. Estrecha la ventana todo lo que deje y abre el menú.
2. «Restablecer posición y tamaño».

**Debe verse:** el botón se ve entero y el menú se puede usar, con desplazamiento si hace falta. La ventana queda centrada y con su tamaño inicial.

## Lo que ya se sabe

- Si cierras el último dibujo y después AutoCAD, AutoCAD no recuerda dónde quedó la ventana. Con un dibujo abierto, sí.
- Si la dejas a la derecha de la laptop con AutoCAD en el monitor grande, al reiniciar AutoCAD la abre en la laptop, pero más a la izquierda. «Mitad derecha» la
  vuelve a poner en su sitio. Es AutoCAD quien la guarda así.
- Maximizada en un monitor con otra escala que la de AutoCAD queda una línea libre de un píxel en un borde.
- Repartida entre los dos monitores se respeta al pedir `RACKCAD`. Al reiniciar, AutoCAD la pone entera en el monitor donde se veía más.
- «Acoplar» funciona aunque «Allow Docking» esté apagado en la ventana: AutoCAD no deja leer esa opción.
- En el ancho mínimo, el botón «Mostrar la lista» sale recortado. Ya pasaba antes.
- En AutoCAD lo he probado con tu laptop al 125 % y tu monitor al 100 %, y con la laptop sola. Tres monitores, uno vertical, desconectar uno con AutoCAD abierto y las
  pantallas al 150 o al 200 % solo están probados con simulación.
- Si llevas AutoCAD a un monitor con otra escala y después arrastras RackCad, Windows la agranda o la encoge. Pulsa «Maximizar» otra vez y queda bien.
- Con un monitor mucho más grande que los demás y con otra escala (por ejemplo un 4K junto a una laptop al 200 %), «Maximizar» en él puede no quedar bien. El menú lo
  avisa y la ventana queda a la vista. Con tus monitores no pasa.

## Resultado

Escríbeme «posición de la ventana: todo bien», o el número del caso que falló y lo que salió.
