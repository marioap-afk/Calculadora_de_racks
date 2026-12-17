# I-77 Lote 2: guía de la Owner Validation

- **Candidato:** `d7fef8e09b41afd31d6e405ad2c407c46ce230e9`.
- **Qué se prueba:** que un **Dinámico**, un **Push Back** y un **Cantiléver** pueden llevar en su BOM piezas que no dibujan, con la cantidad dada por una
  fórmula, como ya lo hacía el Selectivo. Son nueve casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Recorrido antes:** la sesión recorrió lo mismo en su propio AutoCAD 2025, en otro dibujo, con el DLL que junta todo lo pendiente y que
  lleva este Candidato. Salió bien ([decisiones](../decisions/I-77-L02.md) §5). Es un smoke: no sustituye a esta validación.

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i77-l02-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si
   pregunta, «Load Once». Si ya tenías cargado otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `26D888FEFE30EB33759D537903B1F4DA22DC060E1FD603DBEF5501A74387CAB0`; si no coincide, el DLL no es el de este Candidato.
2. Escribe `RACKCAD`: se abre la ventana.
3. «Variables» › «Nueva variable de número»: `POR_CAMA` = 1.5. «Actualizar».

Los gestos que se repiten son los del §1 de la [guía del Lote 15 de I-74](I-74-L15-ov-guide.md). **Nueva partida** es: pestaña «Partidas del BOM» ›
«Nueva partida», elegir la pieza «Guía de entrada» y escribir la cantidad.

## 2. Casos

### OV-01. Un Dinámico
1. «Nuevo» › «Dinámico en esta ventana», nombre `D`, 2 frentes (trae 3 niveles y 8 posiciones de fondo). **Nueva partida** con `=Rack.Camas * POR_CAMA`.
2. **Insertar todas**. Página «BOM».

Debe verse: «Ahora da» dice 9 (6 camas por 1.5). En el BOM sale un renglón «Guía de entrada» con 9 piezas, que dice «calculada con una fórmula». El dibujo no
lleva nada nuevo. Si el rack dibuja sus propias guías, salen en otro renglón, con su longitud y sin la marca.
Está mal si: el renglón no sale, o sale sin la marca.

### OV-02. Cambia el rack y cambia la cantidad
1. En `D`, pon 3 frentes. Mira la partida antes de escribir. **Actualizar**. Página «BOM».
2. «Variables»: cambia `POR_CAMA` a 2. «Actualizar». Página «BOM».

Debe verse: en el 1, 9 camas por 1.5 son 13.5, que sube a 14. En el 2, 18, y el dibujo de `D` no se vuelve a hacer.
Está mal si: redondea hacia abajo, o hay que abrir `D` para que cambie.

### OV-03. Un Push Back
1. «Nuevo» › «Push Back en esta ventana», nombre `P`, 2 frentes. **Nueva partida** con `=Rack.Camas * POR_CAMA`. **Insertar todas**.
2. «Matriz» › F2 › «Dejar el frente en blanco». Mira la partida. **Actualizar**. Página «BOM».

Debe verse: 12 en el 1. En el 2, 6: el frente en blanco ya no lleva camas. La medida `Rack.Frentes` sigue en 2 y `Rack.FrentesVacios` pasa a 1.
Está mal si: se queda en 12.

### OV-04. Un Cantiléver
1. «Nuevo» › «Cantilever en esta ventana», nombre `K`: 3 estaciones, separación 96, 3 niveles, columna W10X33, longitud de base 48. En «Brazos» › «Cambiar el brazo por
   omisión»: sección HSS4X4X1/4 y longitud de corte 36.
2. **Nueva partida** con `=Rack.Brazos`. Después escribe `=Rack.Frentes`, lee el motivo, y regrésala a `=Rack.Brazos`. **Insertar todas**. Página «BOM».

Debe verse: 9, uno por columna y nivel. Con `=Rack.Frentes` dice que el rack no tiene esa medida: un Cantiléver no tiene frentes.
Está mal si: acepta `Rack.Frentes`.

### OV-05. Lo que no se puede contar
1. En `D`, escribe la cantidad `=Rack.Frentes - 10`. Intenta **Actualizar**. Regrésala a `=Rack.Camas * POR_CAMA`.
2. «Variables» › «Más…» › «Volver a leer del dibujo». Elige `POR_CAMA` y mira si se puede eliminar.

Debe verse: en el 1, la partida dice por qué no vale, la pestaña se llama «Partidas del BOM (con problemas)» y el rack no se escribe. En el 2 los dos botones de eliminar
están apagados, y el texto nombra los dos racks que la usan, `D` y `P`.
Está mal si: escribe una cantidad negativa, o la variable se elimina.

### OV-06. El total y el Excel
1. Escribe `RACKBOMTOTAL` y guarda el Excel.

Debe verse: la columna «Calculadas» trae 33 en el renglón de la guía (18 + 6 + 9) y nada inventado en los demás.
Está mal si: falta alguno de los tres racks.

### OV-07. Duplicar, y la biblioteca
1. **Duplicar** `P` e insértalo. Página «BOM».
2. Guarda `D` en la biblioteca y ábrelo en un dibujo nuevo, que no tenga variables. Al terminar, borra ese diseño de la biblioteca.

Debe verse: la copia lleva su partida. En el dibujo nuevo la partida se abre con su fórmula escrita, dice que `POR_CAMA` no está y no deja insertar hasta
corregirla.
Está mal si: la partida se pierde, o el rack se inserta con una cantidad inventada.

### OV-08. La ventana clásica
1. Escribe `RACKEDITAR` y elige `D`. Pulsa «Exportar BOM (CSV)». Pon 4 niveles en el frente elegido, «Todos los frentes» y «Actualizar».
2. Abre `D` en la ventana RackCad.

Debe verse: en el 1 no da un BOM: dice que el rack tiene una partida calculada y dónde pedirlo. En el 2 la partida sigue ahí, ahora con 24 (12 camas por 2).
Está mal si: da un BOM sin la guía y no lo dice, o la partida se pierde.

### OV-09. «Escribir encima»
1. **Abrir** `K`. Cambia la cantidad de su partida a `=Rack.Brazos * 2` y **Actualizar**. En AutoCAD, una sola `U`.
2. Sin volver a leer, cambia el nombre a `K1` y **Actualizar**. A la pregunta, «Escribir encima». Página «BOM».

Debe verse: el editor avisa de que el dibujo cambió y pregunta. Al escribir encima, la partida queda con 18, la del borrador.
Está mal si: el editor dice 18 y el BOM dice 9.

## 3. Lo que ya se sabe

- La cama, la cabecera y el larguero sueltos no tienen partidas: no son un rack y no hay frentes ni niveles que medir.
- No hay `Rack.Fondos` en estos sistemas. La profundidad ya va en `Rack.PosicionesTarima`.
- Las piezas salen del catálogo: no se escriben piezas nuevas.
- La ventana clásica conserva las partidas y no las muestra.
- Un rack con partidas y más de una vista no se abre en la ventana de una versión anterior de RackCad: dice que no pudo comprobar las vistas. Con `RACKEDITAR` sí, y no
  las pierde.

## 4. Lo que lo respalda

Las pruebas automáticas de Domain y Application y de la interfaz, en el CI de este Candidato (ejecución 50036128263), y la revisión independiente
([decisiones](../decisions/I-77-L02.md) §4). El DLL se compiló de una copia limpia del Candidato.

## 5. Resultado

Escribe en el chat «OV del BOM de los otros sistemas: pass» o, si algo falló, el caso y lo que salió.
