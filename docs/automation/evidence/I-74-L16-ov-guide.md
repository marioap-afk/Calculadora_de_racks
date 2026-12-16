# I-74 Lote 16: guía de la Owner Validation

- **Candidato:** `8d9b5bdeabadccebaddf330f3077e88703852fe9`.
- **Qué se prueba:** que el resto de los campos de un **Dinámico** también se gobiernan con variables en la ventana RackCad: la cama, «Avanzado», las
  casillas y listas de «Poste y anotaciones», los peraltes de las celdas, «Frente en blanco» y la seguridad; y que un Dinámico guardado en la
  biblioteca conserva sus variables. Son ocho casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Antes:** haz primero la [guía del Lote 15](I-74-L15-ov-guide.md), con este mismo DLL: son los campos de «Lo esencial».
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Sin recorrer:** nadie ha abierto este lote en AutoCAD. Los textos entre «» son los del Candidato.

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i74-l16-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si
   pregunta, «Load Once». Si ya tenías cargado otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `0C91195C92E92E84E1651726C65FE44535AA1AFDE14E0A331B27BE97E3B205BF`; si no coincide, el DLL no es el de este Candidato.
2. Escribe `RACKCAD`: se abre la ventana.

Los gestos que se repiten son los del §1 de la guía del Lote 15. Las variables de lista se crean como en la [guía del Lote 07](I-74-L07-ov-guide.md), y
las de Sí/No como en la [guía del Lote 06](I-74-L06-ov-guide.md).

Crea antes estas variables y pulsa «Actualizar»:

| Nombre | Tipo | Valor |
|---|---|---|
| `ROD` | Lista › Rodillo | la de 2.5" |
| `PASO` | Longitud | 4 |
| `ALT` | Longitud | 300 |
| `SI` | Sí/No | Sí |
| `LADO` | Lista › Lado de seguridad | el de «Salida» |
| `DEF` | Longitud | 24 |

## 2. Casos

### OV-01. La cama
1. **Nuevo Dinámico** `D`. En «Frentes» escribe 2. En «Matriz», elige «Todo». En «Avanzado» › «Cama y pendiente», en «Paso de rodillos» escribe
   `=PASO` y Enter; en «Rodillo: variable de lista», `=ROD` y Enter.
2. **Insertar todas**. Mira la cama en la lateral. **BOM de D**.
3. **Poner PASO = 2**. Lee el motivo y pulsa «Descartar».

Debe verse: los rodillos son los de 2.5" cada 4 in, en el dibujo y en el BOM. En el 3 se rehúsa, dice que el paso no puede ser menor que el
rodillo y cuál es el mínimo, y no cambia nada.
Está mal si: el dibujo conserva los de 1.9", o se escribe un paso de 2.

### OV-02. Altura manual, y volver a la calculada
1. **Abrir** `D`. «Avanzado» › «Altura manual de cabecera»: `=ALT` y Enter. «Actualizar». Mira las vistas.
2. **Poner ALT = 320**. Mira las vistas.
3. **Abrir** `D`. En ese campo, «Desvincular». «Actualizar».

Debe verse: las cabeceras suben a 300 in y luego a 320. Al desvincular, el campo queda vacío y las cabeceras vuelven a la altura calculada.
Está mal si: al desvincular queda 320.

### OV-03. Casillas y cotas
1. Con `D` abierto: «Rack» › «Poste y anotaciones». Al lado de «Numerar frentes», en «Variable Sí/No», escribe `=SI` y Enter. «Actualizar».
2. **Poner SI = No**. Mira la frontal.

Debe verse: la casilla se marca y queda gris; los números de los frentes salen en el dibujo, y en el 2 desaparecen.
Está mal si: la casilla se puede cambiar a mano mientras tiene variable.

### OV-04. Un frente en blanco
1. **Poner SI = Sí**. **Abrir** `D`. «Matriz» › F2. En «Frente en blanco: variable Sí/No» escribe `=SI` y Enter. «Actualizar». Mira la planta.
2. **Poner SI = No**.

Debe verse: en el 1, F2 queda sin camas ni largueros y conserva sus niveles guardados. En el 2 vuelve con todo lo que tenía.
Está mal si: F2 vuelve con otros niveles, o F1 cambia.

### OV-05. Botas y protector lateral por poste
1. **Abrir** `D`. «Extremos y seguridad» › Botas. En «Lado general: variable de lista», `=LADO` y Enter.
2. En «Con variable, en el poste» elige P2. En «Botas en P2» escribe `=LADO` y Enter.
3. Protector lateral › «Con variable, en el poste» P1 › `=LADO` y Enter. Lee el mensaje. «Actualizar».
4. Cambia la opción de `LADO` a la de «Entrada». Mira la planta.

Debe verse: las botas van en la salida y, en el 4, pasan a la entrada. En el 3, el mensaje dice que el protector lateral «va ahora por poste:
ya no se recalcula al añadir o quitar frentes» y cómo deshacerlo.
Está mal si: solo cambia un poste en el 1, o el mensaje no sale.

### OV-06. Defensa y desviador por poste
1. **Abrir** `D`. Defensa › «Con variable, en el poste» P1 › «Defensa en salida en P1»: `=DEF` y Enter.
2. Desviador › «Con variable, en el poste» P3 › «Desviador en P3 · N2»: `=SI` y Enter. «Actualizar». Mira la lateral y la planta.
3. **Poner DEF = 0**. Mira la planta.

Debe verse: en el 1 y el 2, una defensa de 24 in en la salida de P1, y P3 · N2 sin desviador (porque `SI` es No). En el 3, P1 se queda sin
defensa en la salida.
Está mal si: cambian otros postes u otros niveles.

### OV-07. Guía de entrada y peralte de una celda
1. **Poner SI = No**. **Abrir** `D`. «Matriz» › celda F1 · N1. En «Guía de entrada: variable Sí/No», `=SI` y Enter. En «Peralte IN/OUT» escribe `=ALT`
   y Enter; lee el motivo y pulsa Esc. «Actualizar».

Debe verse: esa celda pierde la G, y las demás la conservan. El peralte se rehúsa y dice cuáles tiene el catálogo.
Está mal si: se admite un peralte que no existe.

### OV-08. La biblioteca
1. Con `D` abierto, «Guardar en biblioteca». **Cerrar**.
2. Abre otro dibujo nuevo. Crea solo `ALT` = 250 y `PASO` = 5. «Biblioteca» › `D` › «Abrir».

Debe verse: se abre un Dinámico nuevo. El paso es 5, con su variable. Lo que nombraba una variable que este dibujo no tiene queda con el
número guardado, y el mensaje dice cuáles.
Está mal si: se abre sin ninguna variable, o no dice qué quedó sin ella.
Al terminar, borra `D` de la biblioteca.

## 3. Lo que ya se sabe

- El tipo de cabecera, el estilo de cota y los textos de «Propiedades» no se vinculan todavía: van en el lote de lo que falta del Selectivo, para
  todos los sistemas a la vez.
- Una variable no pone ni quita una familia de seguridad. Primero se elige a mano; después la variable cambia la variante o el lado.
- Si una pieza con vínculo desaparece del catálogo, el rack dice que no la tiene y hay que quitar el vínculo en su editor.

## 4. Lo que lo respalda

Las pruebas automáticas del CI sobre este Candidato (ejecución 49719647259: Domain y Application, UI, la compilación de la UI y la del Plugin) y la
revisión independiente, que dejó cuatro hallazgos, los cuatro corregidos. El DLL se compiló de una copia limpia del Candidato.

## 5. Resultado

Escribe en el chat «OV del Lote 16: pass» o, si algo falló, el caso y lo que salió.
