# ADR-0081: La torre de picking lleva elementos de seguridad, y su página tiene las pestañas de los demás editores

- **Estado:** aceptado por delegación (decisión 14 de las «Quince decisiones»; los dos puntos los pidió el Owner el 2026-12-18, citado en las
  [decisiones de I-79](../automation/decisions/I-79.md) §13). El Owner puede corregirlo.
- **Fecha:** 2026-12-18
- **Decisores:** Owner (pidió los dos cambios); sesión de I-79 (redactó)
- **Iniciativa relacionada:** I-79 (Torres de picking), Lote 9, rama `feature/i79-l09-seguridad-y-pestanas-de-la-torre`

## Contexto

Con el Lote 8 ([ADR-0079](0079-la-torre-de-picking-se-edita-como-los-demas-racks.md)) la torre ya tenía los botones, las variables y las plantillas de
los demás editores, pero toda su página era una sola columna. El Owner pidió separarla en pestañas, como los demás, y agregar los elementos de
seguridad: botas, protectores laterales, desviadores, defensas y guías de entrada.

Los demás sistemas ya tienen las dos cosas. Sus elementos de seguridad son una lista compartida (`SelectiveSafetySelection`), con una tabla por poste y
un inspector también compartidos; sus partidas calculadas del BOM (ADR-0063) y sus propiedades personalizadas son pestañas compartidas. La pregunta era
qué de eso le sirve tal cual a una torre, que tiene **dos caras de carga**, túneles donde el poste no baja al piso y frentes en blanco.

## Decisión

1. **La torre usa la seguridad compartida**, en el diseño de la torre y con las reglas del Dinámico. El lado A es su salida y el lado B, su entrada.
   Las dos son caras donde trabaja un montacargas. No se agrega ningún campo al modelo compartido.
2. **Una sola lista de piezas.** Las botas, los protectores laterales, los desviadores y las defensas se colocan una vez (`PickTowerSafetyPlan`), y de esa
   lista leen el corte, las dos frontales, las plantas, el BOM y la tabla por poste. No pueden contradecirse.
3. **Cada pieza va donde la pone el Dinámico**, en las dos caras:
   - el protector lateral sigue la regla de los extremos: el primer poste, el último y los que quedan junto a un frente en blanco, en las dos caras. Mide
     lo que las cabeceras de su lado, hasta el túnel, y reemplaza la bota de su cara;
   - la defensa es de 12" en los extremos y de 36" entre ellos, salvo la que se escriba;
   - el desviador va en el piso y bajo el larguero de cada nivel, solo donde se carga un frente de al lado;
   - la guía de entrada es de la cama: una pareja en cada cama dinámica o corrida, en el lado por donde se carga. La dibuja el motor de camas.
4. **Donde un túnel transversal levanta el poste no hay nada en el piso**: ni bota, ni protector lateral, ni defensa, ni desviador de piso.
5. **Una torre nueva trae la seguridad de un Dinámico nuevo. Una guardada abre sin ella** y se dibuja igual que antes; cada familia se agrega en su
   inspector. El dato es opcional y el esquema sigue en 2.0.
6. **Dos frentes comparten corte solo si su seguridad también es igual.** Por eso el corte de un extremo puede ser otro.
7. **La página tiene seis pestañas, en el orden de Push Back:** Rack, Matriz, Extremos y seguridad, Avanzado, Partidas del BOM y Propiedades. Abre en
   «Matriz». Los errores y los avisos quedan arriba de las pestañas, a la vista en todas.
8. **La torre tiene partidas calculadas y propiedades**, con las reglas comunes: las partidas van en cada vista con cualquier escritura; las
   propiedades, después de «Actualizar» o de insertar una torre nueva. Las fórmulas usan medidas de la torre (`Rack.Frentes`, `Rack.Niveles`…).
   RACKPROPIEDADES sobre una torre abre su pestaña.

## Alternativas consideradas

- **Un modelo de seguridad propio para la torre**, con dos caras declaradas. Repetiría las reglas, la tabla, el inspector y el BOM de los demás racks. Los
  lados de la seguridad compartida alcanzan.
- **Ponerle seguridad a las torres ya guardadas al abrirlas.** Cambiaría su dibujo y su BOM sin que nadie lo pidiera.
- **Pestañas solo para la torre**, con otros nombres. El pedido fue parecerse a los demás editores.
- **Contar la seguridad con fórmulas aparte del dibujo.** Es la forma de que un día digan cosas distintas.

## Consecuencias

- **Positivas:**
  - quien conoce «Extremos y seguridad» en otro editor la conoce en la torre;
  - el BOM de la torre incluye su seguridad, y acepta piezas propias con fórmulas;
  - abrir una torre guardada no la cambia.
- **Costos aceptados:**
  - La tabla y el inspector compartidos tienen un sistema más: un cambio en ellos también se prueba con una torre.
  - Los campos de seguridad de la torre todavía no aceptan variables del proyecto; en el Dinámico y el Push Back sí. Es lo siguiente.
  - Una torre del ejemplo tiene un corte más que antes (el de los extremos).

## Notas posteriores

- **2026-12-19, Lote 10.** El segundo costo aceptado termina: los campos de seguridad de la torre aceptan variables del proyecto, los mismos trece del
  Dinámico, con el lado A como salida y el lado B como entrada. Un vínculo sigue a su poste, a su nivel o a su cama; resolver una torre con vínculos de
  seguridad necesita el catálogo, que dice de qué familia es cada elemento. Detalle en las [decisiones de I-79](../automation/decisions/I-79.md) §14.

## Referencias

- [ADR-0079](0079-la-torre-de-picking-se-edita-como-los-demas-racks.md), [ADR-0076](0076-la-torre-de-picking-por-frente.md),
  [ADR-0063](0063-partidas-calculadas-del-bom.md), ADR-0039 (propiedades personalizadas).
- [Contrato del Lote 9](../initiatives/I-79-L09-seguridad-y-pestanas-de-la-torre.md).
