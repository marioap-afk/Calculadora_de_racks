# I-74 Lote 20: guía de la Owner Validation

- **Candidato:** `15c6ed49ee93b2e0e7c34d23e6335baaf3443898`.
- **Qué se prueba:** que los campos de un **Cantiléver**, de una **cama suelta** y de una **cabecera suelta** siguen a una variable o a una fórmula, y que
  una variable no borra lo que hiciste a mano en una cabecera. Son ocho casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Recorrido antes:** la sesión probó lo esencial de este lote en su propio AutoCAD, con la guía única ([decisiones](../decisions/I-74-L20.md) §7). Los textos
  entre «» son los del Candidato.

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i74-l20-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si
   pregunta, «Load Once». Si ya tenías cargado otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `cf1620f5a935fb5ad2e034cad7695b57735802e8fff24660f9daa506b7a73bcb`; si no coincide, el DLL no es el de este Candidato.
2. Escribe `RACKCAD`: se abre la ventana.
3. «Variables»: crea estas y pulsa «Actualizar».
   - «Nueva variable»: `SEP` = 96, `LARGO` = 120, `ALTO` = 132.
   - «Nueva variable de número»: `ESTACIONES` = 3.
   - «Nueva variable Sí/No»: `REFUERZO` = No.
   - «Nueva variable de lista» › «Plantilla de cabecera suelta»: `PLANTILLA` = «Estandar (3 paneles)».
   - «Nueva variable de lista» › «Placa de extremo»: `EXTREMO` = «Ninguna».

Los gestos que se repiten (**Poner X = …**, **Cerrar**, **Abrir**, **Insertar**) son los del §3 de la [guía del Lote 03](I-74-L03-ov-guide.md). Para vincular un
campo, escribe `=LARGO` en él y pulsa Enter. Una lista o una casilla lleva al lado su propio campo para escribir la variable.

## 2. Casos

### OV-01. Un Cantiléver
1. «Nuevo» › «Cantilever en esta ventana», nombre `K`. «Estaciones»: `=ESTACIONES`. «Separación entre centros»: `=SEP`. Niveles: 3. Columna W10X33. Longitud de
   base: 48. En «Brazos» › «Cambiar el brazo por omisión»: sección HSS4X4X1/4 y longitud de corte 36.
2. Insértalo con todas sus vistas. **Cerrar**.
3. **Poner** `ESTACIONES` = 4 y `SEP` = 100.

Debe verse: la ventana nombra `K`, y todas sus vistas pasan a 4 columnas separadas 100 in.
Está mal si: alguna vista se queda con 3 columnas, o hay que abrir `K` para que cambie.

### OV-02. El brazo de una celda
1. **Abrir** `K`. En «Brazos» elige una sola celda y escribe su longitud de corte: `=SEP / 2`. **Actualizar**. **Cerrar**.
2. **Poner** `SEP` = 90.
3. **Abrir** `K`. «Brazos» › «Cambiar el brazo por omisión»: en el campo de al lado de «Placa de extremo: tipo», `=EXTREMO`; en «Altura extra de tope», 3.
   **Actualizar**. **Cerrar**.
4. **Poner** `EXTREMO` = «Placa con tope». Mira la lateral. Después, otra vez «Ninguna».

Debe verse: en el 1, solo esa celda cambia a 50 y lleva «E» (excepción). En el 2, pasa a 45; los demás brazos siguen en 36. En el 4 los demás brazos llevan su
tope de 3 in, y después lo pierden.
Está mal si: cambian todos los brazos en el 1 o en el 2, o el tope no se deja poner.

### OV-03. Una cama suelta
1. «Nuevo» › «Cama en esta ventana», nombre `C`. «Profundidad de la cama»: `=LARGO`. Insértala. **Cerrar**.
2. **Poner** `LARGO` = 144. Mira la cama, y su renglón en la página «BOM».

Debe verse: la cama se alarga a 144 in, y el BOM cuenta los rodillos de ese largo.
Está mal si: el dibujo cambia y el BOM no, o al revés.

### OV-04. Una cabecera suelta
1. «Nuevo» › «Cabecera en esta ventana», nombre `CAB`. Pestaña «Cabecera»: «Alto» `=ALTO`; en el campo de al lado de «Plantilla», `=PLANTILLA`. Pestaña «Postes y
   placas»: en el campo de al lado de «Poste reforzado», `=REFUERZO`.
2. Insértala con la lateral y la planta. **Cerrar**.
3. **Poner** `ALTO` = 156 y `REFUERZO` = Sí, a la vez, y «Actualizar».

Debe verse: la lateral pasa a 156 in, y los dos postes salen reforzados en las dos vistas.
Está mal si: una vista cambia y la otra no.

### OV-05. Lo hecho a mano no se pierde
1. **Abrir** `CAB`. En «Alzado» elige el panel `P1` y cambia su «Arreglo» a otro. **Actualizar**. **Cerrar**.
2. **Poner** `ALTO` = 180.
3. Ahora cambia `PLANTILLA` a «Compacta (2 paneles)». Pulsa «Comprobar», lee el motivo y «Descartar».
4. Cambia `ALTO` a 48. Pulsa «Comprobar», lee el motivo y «Descartar».

Debe verse: en el 2, la cabecera crece a 180 y `P1` conserva el arreglo que le pusiste. En el 3, «Actualizar» se apaga con «CAB no
admite este borrador…», y «Comprobar» dice que la cabecera tiene cambios hechos a mano y que una variable no los borra; no cambia nada. En el 4 también: dice que en 48 in se perdería lo de `P1`.
Está mal si: `P1` vuelve a su arreglo de siempre en cualquiera de los pasos.

### OV-06. A mano sigue preguntando
1. **Abrir** `CAB`. Escribe 200 en «Alto».

Debe verse: pregunta antes de generar la cabecera otra vez y dice que se pierde el cambio de `P1`. Cancela: el «Alto» sigue en `=ALTO` y 180.
Está mal si: cambia sin preguntar.

### OV-07. «Volver a abrir»
1. «Nuevo» › «Cama en esta ventana», nombre `D`, «Profundidad de la cama» `=LARGO`. No la insertes.
2. En AutoCAD escribe `U` hasta que vuelva un valor anterior de `LARGO` (el 120 del principio).
3. En la ventana, inserta `D`.

Debe verse: si el valor cambió, no se inserta y sale «Pulsa «Volver a abrir» para seguir con los de ahora», con ese botón a la vista. Al pulsarlo, `D` toma el
valor del dibujo y ya se puede insertar.
Está mal si: el mensaje pide un botón que no está.

### OV-08. La orden `RACKCABECERA`
1. Escribe `RACKCABECERA` en AutoCAD.

Debe verse: se abre «Nuevo» con una cabecera nueva, y la línea de comandos dice el nombre del borrador («Borrador …») y cómo se coloca.
Está mal si: la línea de comandos no dice nada más que el nombre de la página.

## 3. Lo que ya se sabe

- El larguero suelto no tiene variables: su página todavía no guarda ni dibuja nada.
- Siguen a mano los tramos de la secuencia «Avanzada» de un Cantiléver, y los paneles, los horizontales y el claro general de una cabecera.
- De una cabecera estructural no se vinculan el poste, su peralte, el tipo de refuerzo ni el peralte de la placa: salen del poste que eliges.
- Los dos postes de una cabecera comparten la variable. Si son distintos, vincular el campo los iguala.
- La lista de plantillas son las que trae RackCad, no las tuyas. Si en tu computadora cambiaste una de ellas, la variable usa la tuya, como a mano.
- Un tensor estructural por variable pide que la línea ya haya tenido una sección elegida una vez.

## 4. Lo que lo respalda

Las pruebas automáticas de Domain y Application y de la interfaz, en el CI de este Candidato (ejecución 49936060108), y la revisión independiente: tres pasadas,
la última con un arreglo propuesto y probado por el revisor ([decisiones](../decisions/I-74-L20.md) §4 a §6). El smoke de la sesión está en el
§7 de las mismas decisiones. El DLL se compiló de una copia limpia del Candidato.

## 5. Resultado

Escribe en el chat «OV del Lote 20: pass» o, si algo falló, el caso y lo que salió.
