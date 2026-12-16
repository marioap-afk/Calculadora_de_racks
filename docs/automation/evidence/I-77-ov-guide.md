# I-77: guía de la Owner Validation

- **Candidato:** `4f80b79395ed103ee130907921395737595e1c0a`.
- **Qué se prueba:** que un rack Selectivo puede llevar en su BOM piezas que no dibuja, con la cantidad dada por una fórmula: `=Rack.Frentes * 2`. Son seis
  casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Sin recorrer:** nadie ha abierto este Candidato en AutoCAD. Los textos entre «» son los suyos.

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i77-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si
   pregunta, «Load Once». Si ya tenías cargado otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `CA395425369ADAD428487C4BA795C04BFAEDD83F601CFD84C1C329252C2BD613`; si no coincide, el DLL no es el de este Candidato.
2. Escribe `RACKCAD`: se abre la ventana.

Los gestos que se repiten son los del §1 de la guía del Lote 15 de I-74 (`docs/automation/evidence/I-74-L15-ov-guide.md`).

## 2. Casos

### OV-01. Una partida con una medida del rack
1. **Nuevo rack** `S` (2 frentes y 4 niveles). Pestaña «Partidas del BOM» › «Nueva partida». Pieza: «Guía de entrada». Cantidad: `=Rack.Frentes * 2`.
2. **Insertar todas**.
3. Página «BOM».

Debe verse: «Ahora da» dice 4. En el BOM sale un renglón «Guía de entrada» con 4 piezas, que dice «calculada con una fórmula». El dibujo no cambia.
Está mal si: el renglón no sale, o sale sin la marca.

### OV-02. Cambia el rack y cambia la cantidad
1. En `S`, pon 3 frentes y **Actualizar**. Vuelve a la página «BOM».

Debe verse: la guía pasa a 6.
Está mal si: se queda en 4.

### OV-03. Con una variable del dibujo
1. «Variables»: un número `POR_FRENTE` = 1.5. «Actualizar».
2. En `S`, cambia la cantidad a `=Rack.Frentes * POR_FRENTE`. **Actualizar**.
3. «Variables»: cambia `POR_FRENTE` a 2. «Actualizar». Página «BOM».

Debe verse: en el 2, 3 × 1.5 = 4.5 sube a 5. En el 3, 6. El dibujo de `S` no se vuelve a hacer.
Está mal si: redondea hacia abajo, o hay que abrir `S` para que cambie.

### OV-04. Lo que no se puede contar
1. En `S`, escribe la cantidad `=Rack.Frentes - 10`. Intenta **Actualizar**. Después escribe `=Rack.Fronts` y vuelve a intentarlo.
2. Vuelve a `=Rack.Frentes * POR_FRENTE` y **Actualizar**.
3. «Variables»: intenta eliminar `POR_FRENTE`.

Debe verse: en el 1 la partida dice por qué no vale, la pestaña se llama «Partidas del BOM (con problemas)» y el rack no se escribe. En el 3 no deja
eliminarla, y dice en qué rack y en qué pieza se usa.
Está mal si: escribe una cantidad negativa, o la variable se elimina.

### OV-05. El total y el Excel
1. Inserta otro Selectivo `S2` sin partidas. Escribe `RACKBOMTOTAL` y guarda el Excel y el CSV.

Debe verse: los dos archivos traen la columna «Calculadas», con 6 en el renglón de la guía y nada inventado en los demás.
Está mal si: el total no suma la guía, o la columna sale con números en piezas que sí se dibujan.

### OV-06. Duplicar y guardar en la biblioteca
1. **Duplicar** `S` e insértalo. Página «BOM».
2. Guarda `S` en la biblioteca y ábrelo en un dibujo nuevo que no tenga variables. Al terminar, borra ese diseño de la biblioteca.

Debe verse: la copia lleva su partida. En el dibujo nuevo la partida se abre con su fórmula escrita, dice que `POR_FRENTE` no está y no deja insertar hasta
corregirla.
Está mal si: la partida se pierde, o el rack se inserta con una cantidad inventada.

## 3. Lo que ya se sabe

- Solo el Selectivo tiene partidas. Dinámico, Push Back y Cantiléver siguen sin ellas.
- Las piezas salen del catálogo: no se escriben piezas nuevas.
- La ventana clásica no muestra las partidas. Las conserva, no da el BOM de un rack que las tiene y dice dónde pedirlo.
- La cantidad a mano de la seguridad sigue en su diálogo de siempre. Si el rack ya cuenta esa pieza a mano, la partida avisa de que se suman.
- Un dibujo con partidas abierto en una versión anterior de RackCad las conserva y no las cuenta.

## 4. Lo que lo respalda

Las pruebas automáticas de Domain y Application y de la interfaz, en el CI de este Candidato (ejecución 49789118732), y la revisión independiente: un hallazgo
bloqueante, cinco importantes y siete menores, todos corregidos con su prueba ([decisiones](../decisions/I-77.md) §6). Los casos no se han recorrido en
AutoCAD. El DLL se compiló de una copia limpia del Candidato.

## 5. Resultado

Escribe en el chat «OV del BOM calculado: pass» o, si algo falló, el caso y lo que salió.
