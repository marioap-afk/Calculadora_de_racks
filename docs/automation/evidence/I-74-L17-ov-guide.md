# I-74 Lote 17: guía de la Owner Validation

- **Candidato:** `4460aba595709f164a96560b0e632592e7c071be`.
- **Qué se prueba:** que los campos de un **Push Back** se gobiernan con variables en la ventana RackCad, cada lado con las suyas cuando el rack es de
  dos sentidos; y que un cambio en «Variables» redibuja juntos Selectivos, Dinámicos y Push Back. Son ocho casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Antes:** las guías de los Lotes [15](I-74-L15-ov-guide.md) y [16](I-74-L16-ov-guide.md), con este mismo DLL: son el Dinámico.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Sin recorrer:** nadie ha abierto este lote en AutoCAD. Los textos entre «» son los del Candidato.

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i74-l17-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si
   pregunta, «Load Once». Si ya tenías cargado otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `A6F9ABA66146CF29C45E210798624B633A7A9F39F2DD181F45611ECF4764D5BF`; si no coincide, el DLL no es el de este Candidato.
2. Escribe `RACKCAD`: se abre la ventana.

Los gestos que se repiten son los del §1 de la guía del Lote 15. «Nuevo Push Back» es «Nuevo» › «Push Back en esta ventana», y escribir su nombre.

Crea antes estas variables y pulsa «Actualizar»:

| Nombre | Tipo | Valor |
|---|---|---|
| `FR` | Número | 3 |
| `NIV` | Número | 3 |
| `CLARO` | Longitud | 6 |
| `HUECO` | Longitud | 12 |
| `SI` | Sí/No | No |
| `CAMA` | Lista › Camas de la celda | «Encontradas (dos camas)» |
| `LADO` | Lista › Lado de seguridad | «Automático» |
| `DEF` | Longitud | 24 |

## 2. Casos

### OV-01. Un Push Back con variables
1. **Nuevo Push Back** `P`. En «Rack» › «Lo esencial»: en «Frentes» escribe `=FR` y Enter; en «Niveles», `=NIV`; en «Claro sobre la tarima», `=CLARO`.
2. **Insertar todas**. **Cerrar**. **BOM de P**.
3. **Poner NIV = 4**. Mira todas las vistas. **BOM de P**.

Debe verse: debajo de cada campo, su variable y su valor «En vigor». El rack mide 396 in de largo. En el 3, todas las vistas pasan a 4 niveles, el
mensaje lo dice y el BOM sube con ellas.
Está mal si: cambia una sola vista, o el BOM no cambia.

### OV-02. Un rack de dos sentidos, con su lado B
1. **Abrir** `P`. En «Dos sentidos (lado B)», en «Variable Sí/No», escribe `=SI` y Enter. «Actualizar». **Cerrar**.
2. **Poner SI = Sí**. Mira la lateral y la planta.
3. **Abrir** `P`. En «Hueco entre lados» escribe `=HUECO` y Enter. En «Niveles» escribe otra vez `=NIV` y Enter, para que también valga en el lado B.
   «Actualizar». **Cerrar**. **Poner HUECO = 24**. Mira la lateral.

Debe verse: en el 1 nada cambia. En el 2 el rack pasa a tener lado B, igual que el A, y mide 792 in. En el 3 el hueco entre los dos lados crece de 12 a
24 in, y el rack de 804 a 816.
Está mal si: en el 2 el lado B sale vacío.

### OV-03. Cada lado con lo suyo
1. **Abrir** `P`. «Matriz» › «Lado B» › celda F1 · N2. En «Claro sobre la tarima» escribe `=HUECO` y Enter.
2. «Lado A». Mira la misma celda. «Actualizar». Mira la lateral.

Debe verse: solo el lado B toma 24 in en esa celda; el lado A sigue con `=CLARO`.
Está mal si: cambian los dos lados.

### OV-04. Las camas
1. Con `P` abierto: «Matriz» › celda F2 · N1. En «Camas: variable de lista» escribe `=CAMA` y Enter. «Actualizar». **Cerrar**.
2. En «Variables», cambia `CAMA` a «Corrida A → B». «Actualizar». Mira la lateral de esa celda. **BOM de P**.
3. Regresa `CAMA` a «Encontradas (dos camas)».

Debe verse: en el 2, esa celda pasa a una sola cama que cruza los dos lados, y en el 3 vuelve a las dos de antes. Las demás no cambian.
Está mal si: cambian otras celdas, o en el 3 no vuelve como estaba.

### OV-05. Un frente en blanco, y lo que no puede ser
1. **Abrir** `P`. «Matriz» › «Ambos lados» › F3. En «Frente en blanco: variable Sí/No» escribe `=SI` y Enter. «Actualizar». Mira la planta.
2. En ese campo, «Desvincular», y luego el botón «Activar el frente». «Actualizar».
3. En «Profundidad de tarima» de «Lo esencial» escribe `=NIV-4` y Enter. Lee el motivo y pulsa Esc. **Cerrar**.

Debe verse: en el 1, F3 queda sin camas ni largueros en los dos lados. En el 2 vuelve con lo que tenía. En el 3 se rehúsa y dice que debe ser un número
mayor que cero.
Está mal si: F3 vuelve con otros datos, o se admite el 0.

### OV-06. Botas y defensa por lado y por poste
1. **Abrir** `P`. «Extremos y seguridad» › Botas. En «Ubicación general · lado A: variable de lista», `=LADO` y Enter.
2. Defensa › «Con variable, en el poste» P1 › en la del lado A, `=DEF` y Enter. «Actualizar». Mira la planta.
3. Cambia `LADO` a otra opción y **Poner DEF = 36**. Mira la planta.

Debe verse: en el 3 cambian las botas del lado A y la defensa de P1 de ese lado. El lado B y los demás postes no.
Está mal si: cambia el otro lado u otro poste.

### OV-07. Los tres sistemas a la vez
1. **Nuevo Dinámico** `D` y **Nuevo rack** `S`: en «Niveles» de cada uno, `=NIV`. **Insertar todas** en cada uno.
2. **Poner NIV = 3**. Mira los tres racks. En AutoCAD, una sola vez, `U`.

Debe verse: los tres pasan a 3 niveles, y un solo `U` los regresa a 4.
Está mal si: alguno se queda atrás, o el `U` deshace solo una parte.

### OV-08. La biblioteca
1. **Abrir** `P`. «Guardar en biblioteca…». **Cerrar**.
2. Abre otro dibujo nuevo. Crea solo `NIV` = 2. «Biblioteca» › `P` › «Abrir».

Debe verse: en el 1 dice que se guardó. En el 2 se abre un Push Back nuevo con 2 niveles y su variable. Lo que nombraba una variable que este dibujo
no tiene queda con el número guardado, y el mensaje dice cuáles.
Está mal si: no se guarda, o se abre sin ninguna variable.
Al terminar, borra `P` de la biblioteca.

## 3. Lo que ya se sabe

- El tipo de cabecera, el estilo de cota y una longitud de 0 van en el Lote 18.
- Una variable no pone ni quita una familia de seguridad. Primero se elige a mano; después la variable cambia su tipo o su lado.
- Un lado B que aparece con una variable copia los números del lado A, no sus vínculos: se vuelven a vincular en los dos lados (OV-02).
- Un lado B con todos sus frentes en blanco todavía no lleva variables: el rack aún no es de dos sentidos.
- Los niveles no tienen un tope superior: con una variable equivocada (por ejemplo, el peso) la ventana puede tardar minutos en responder.

## 4. Lo que lo respalda

Las pruebas automáticas del CI sobre este Candidato (ejecución 49756788108: Domain y Application, UI, la compilación de la UI y la del Plugin) y la
revisión independiente, en dos pasadas: cuatro fallos mayores y ocho menores, todos corregidos y con una prueba cada uno. Los casos OV-01 a OV-05 se
ensayaron contra el motor, sin AutoCAD, y dieron estos números. El DLL se compiló de una copia limpia del Candidato.

## 5. Resultado

Escribe en el chat «OV del Lote 17: pass» o, si algo falló, el caso y lo que salió.
