# I-74 Lote 18: guía de la Owner Validation

- **Candidato:** `015199121d0732e7103248f1b4b5f9c534c5b8f2`.
- **Qué se prueba:** lo que faltaba del **Selectivo** con variables (el lado de las botas, el sitio del tope, el desviador por poste y nivel), el **tipo de
  cabecera** en los tres sistemas, el **estilo de cota** y que una variable de longitud pueda valer **0**. Son siete casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Sin recorrer:** nadie ha abierto este lote en AutoCAD. Los textos entre «» son los del Candidato.

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i74-l18-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si
   pregunta, «Load Once». Si ya tenías cargado otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `B02C570585737920DC3ECC73EF6B872F0219E3C7D4D318BF9BCE4E3BA02A3EAF`; si no coincide, el DLL no es el de este Candidato.
2. En AutoCAD, con `DIMSTYLE`, crea un estilo de cota llamado `Obra`.
3. Escribe `RACKCAD`: se abre la ventana.

Los gestos que se repiten son los del §1 de la [guía del Lote 15](I-74-L15-ov-guide.md), y crear una variable de lista, los del §1 de la
[guía del Lote 07](I-74-L07-ov-guide.md). Crea antes estas variables y pulsa «Actualizar»:

| Nombre | Tipo | Valor |
|---|---|---|
| `LADO` | Lista › Lado de seguridad | «Ambos lados» |
| `SITIO` | Lista › Dónde va el tope | «Entre fondo 1 y fondo 2» |
| `CONTRA` | Lista › Contra qué fondo | «El fondo de la izquierda» |
| `DESV` | Sí/No | Sí |
| `TIPO` | Lista › Tipo de cabecera | «Formada» |
| `ESTILO` | Lista › Estilo de cota | «Obra» |
| `HOLG` | Longitud | 4 |

## 2. Casos

### OV-01. El lado de las botas
1. **Nuevo rack** `S`, con 2 fondos. «Extremos y seguridad» › «Botas»: elige una variante. En el campo de variable de su lado, `=LADO` y Enter.
2. En «Con variable, en el poste», P2: en «Botas en P2», `=LADO` y Enter. **Insertar 2 vistas**. **Cerrar**.
3. Cambia `LADO` a «Izquierda o salida». Mira la planta.

Debe verse: en el 3 las botas cambian de lado a la vez en todo el rack y en P2. «Automático» también está en la lista, pero el lado general lo rehúsa y dice
por qué: solo un poste puede ir en automático.
Está mal si: P2 se queda con el lado anterior.

### OV-02. El sitio del tope
1. **Abrir** `S`. «Topes»: elige una variante y enciende el tope en las celdas. En el campo de «Dónde va el tope», `=SITIO`; en el de «Contra qué fondo»,
   `=CONTRA`. «Actualizar». **Cerrar**. Mira la lateral.
2. Cambia `SITIO` a «Cara izquierda». Mira la lateral. Cámbiala de nuevo a «Entre fondo 1 y fondo 2» y mírala otra vez.
3. Cambia `SITIO` a «Entre fondo 2 y fondo 3» y pulsa «Actualizar». Lee el motivo. «Descartar».

Debe verse: en el 2 el tope va a la cara y **vuelve exactamente como estaba**, contra el fondo de la izquierda. En el 3 se rehúsa y dice que el rack no tiene
ese hueco.
Está mal si: al volver queda contra otro fondo, o en el 3 se escribe algo.

### OV-03. El desviador por poste y nivel
1. **Abrir** `S`. «Desviadores»: elige una variante. «Con variable, en el poste» P2: en «Desviador en P2 · N2», `=DESV` y Enter. «Actualizar».
2. Cambia `DESV` a «No». Mira la frontal.

Debe verse: solo se va el desviador de ese nivel de ese poste.
Está mal si: cambian otros postes.

### OV-04. El tipo de cabecera, en los tres sistemas
1. **Cerrar**. **Nuevo Dinámico** `D` y **Nuevo Push Back** `P`. En cada uno, en «Tipo de cabecera: variable de lista», `=TIPO` y Enter. **Insertar todas**.
   **Cerrar**.
2. **Abrir** `S`. En el campo de variable de «Tipo de cabecera», `=TIPO`. «Actualizar». **Cerrar**.
3. Cambia `TIPO` a «Estructural atornillada». Mira los tres racks. En AutoCAD, una sola vez, `U`.

Debe verse: los tres pasan a cabecera estructural con el poste propio de ese tipo, y un solo `U` los regresa. Si `S` tiene un tope o un barandal que no cabe en
el otro tipo, el cambio se rehúsa entero y dice qué es.
Está mal si: cambia uno solo.

### OV-05. El estilo de cota
1. **Abrir** `S`. En «Cotas» elige «Detallado». En el campo de variable de «Estilo de cota», `=ESTILO`. «Actualizar». **Cerrar**. Mira las cotas.
2. Cambia `ESTILO` a «Standard». Mira las cotas.

Debe verse: las cotas usan el estilo `Obra`, y en el 2 el otro.
Está mal si: no cambian.

### OV-06. Un estilo que ya no está
1. Deja `ESTILO` en «Obra». En AutoCAD pon `S` a un lado, borra el estilo `Obra` (`DIMSTYLE` › «Suprimir»); si AutoCAD no deja porque está en uso, cámbiale el nombre.
2. **Abrir** `S`. Cambia su holgura y pulsa «Actualizar».

Debe verse: el rack se abre. Al escribirlo se rehúsa y dice que el dibujo no tiene el estilo «Obra», que es el de su variable.
Está mal si: no se abre, o se escribe con otro estilo sin decirlo.

### OV-07. Una longitud de 0
1. Vuelve a dejar un estilo que exista. **Abrir** `S`. En «Holgura horizontal», `=HOLG`. «Actualizar». **Cerrar**.
2. **Poner HOLG = 0**. Mira la frontal.
3. **Abrir** `S`. En «Ancho de tarima», `=HOLG` y Enter. Lee el motivo y pulsa Esc.

Debe verse: en el 2 las tarimas quedan juntas, sin holgura. En el 3 se rehúsa y dice que debe ser mayor que cero.
Está mal si: «Variables» no admite el 0.

## 3. Lo que ya se sabe

- Los desviadores de los postes intermedios de un medio frente siguen a mano.
- Dinámico y Push Back no tienen campo de estilo de cota.
- En Push Back, un peralte de poste de 0 significa «el de la cabecera», también con una variable.
- Los textos de «Propiedades» van en el Lote 19.

## 4. Lo que lo respalda

La batería completa de Domain y Application (22,333 pruebas, sin fallos), el CI de este Candidato (ejecución 49775767281) y la revisión independiente: nueve
hallazgos, ocho corregidos con una prueba cada uno y uno que no era un fallo ([decisiones](../decisions/I-74-L18.md) §4). Los casos no se han recorrido en
AutoCAD. El DLL se compiló de una copia limpia del Candidato.

## 5. Resultado

Escribe en el chat «OV del Lote 18: pass» o, si algo falló, el caso y lo que salió.
