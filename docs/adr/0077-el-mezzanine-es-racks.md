# ADR-0077: Un mezzanine modulado es un solo rack guardado, y cada una de sus líneas se arma como un Selectivo

- **Estado:** aceptado por delegación (decisión 14 de las «Quince decisiones»); el producto lo aprobó el Owner sobre un boceto el 2026-12-18
  ([decisiones de I-78](../automation/decisions/I-78.md) §8). El Owner puede corregirlo.
- **Fecha:** 2026-12-18
- **Decisores:** Owner (rechazó la plataforma de perfiles, pidió el mezzanine modulado, aprobó el boceto y dejó fuera las zonas HSS/IPR); sesión de I-78 (redactó)
- **Iniciativa relacionada:** I-78, Lote 5, rama `feature/i78-l05-mezzanine-modulado`

## Contexto

En un mezzanine modulado cada línea es un rack: cabeceras, largueros de carga y, a la altura de cada piso, largueros de piso. RackCad ya sabe dibujar y
contar todo eso como Selectivo, incluidos el larguero trasero distinto, el larguero de un solo lado y el barandal. Lo que falta no es una pieza: es que
las líneas se describan juntas, porque el larguero de una cara depende de si el **pasillo de enfrente** lleva piso, y eso no es de ningún rack solo.

Los Lotes 2 a 4 de I-78 modelaron otra cosa (una plataforma de columnas y vigas de perfil). El Owner los rechazó y no se integran.

## Decisión

1. **El mezzanine es UN rack del dibujo**, con su clase (`RackSystemKind.Mezzanine`, 8), su envoltura (`mezzanine`), su lugar en `RackProjectDocument` y su
   página. Guarda lo que el usuario decide (celdas, líneas, tipos de frente, pisos, pasillos, cabeceras, orillas, cambios a mano), nunca lo que se calcula.
2. **Cada línea se arma como un `SelectiveRackSystem` ya resuelto** por cada tramo seguido de celdas ocupadas, y de ahí en adelante manda el motor del
   Selectivo: frontal, lateral, planta y BOM. El mezzanine no vuelve a escribir ninguna de esas reglas. No pasa por `SelectivePalletDesign` ni por su
   resolvedor, porque ese calcula alturas a partir de tarimas y el mezzanine ya dice a qué altura va cada larguero.
3. **Una línea de puros postes se arma igual y se queda con su cara de adelante**: los postes, las placas y los largueros de esa cara.
4. **El larguero de piso es una regla del mezzanine**, en un solo lugar (contrato §3.1), que leen el dibujo, el BOM y la página. Un cambio a mano se guarda
   por línea, celda, piso y cara.
5. **Un solo paso de celdas para todas las líneas.** Por eso el peralte del poste es del mezzanine, no de cada cabecera: con postes distintos, las líneas
   no quedarían alineadas.
6. **Todo a la retícula del troquel.** Las alturas se escriben como se quiera y se dibujan en el troquel más cercano (pisos) o en el que sigue
   (separaciones), como en el Selectivo.
7. **Las piezas sin bloque se dibujan con líneas** en una capa propia y se cuentan con su nombre. Cuando la biblioteca tenga el bloque, cambia el dibujo,
   no lo guardado.
8. **Los niveles tomados de una plantilla o de un Selectivo son una copia con su origen**, como las plantillas de dibujo (ADR-0061): el mezzanine se dibuja
   y se cuenta solo, también en otro dibujo. La página los compara con su origen cada vez que lee el dibujo, los pone al día y lo dice; el dibujo no cambia
   hasta «Actualizar». Guarda también los niveles del origen completos, sin cortar: si se mueve un piso, se vuelven a cortar a su altura sin leer el dibujo.
9. **Una orden de insertar pone las vistas elegidas, acomodadas como una lámina,** con un solo punto y en una sola operación. Si el mezzanine ya está en el dibujo,
   vuelve a dibujar las otras en esa misma operación: todas las vistas guardan siempre el mismo diseño, y un solo «Deshacer» regresa todo.
10. **Cada línea tiene un número que no se repite**, ni después de quitarla: es el que dicen sus vistas del dibujo. Por eso el mezzanine guarda el último que
    dio. Quitada una línea, «Actualizar» borra sus vistas y lo dice, y ninguna línea nueva las hereda.

11. **El barandal es una regla del mezzanine, en un solo lugar** (`MezzanineRails`), que leen el dibujo, el BOM, la página y los errores. Los separadores van de poste
    a poste en los finales de pasillo que dicen «Barandal» y los largueros a lo largo de una línea donde de un lado se camina y del otro no hay nada. Se dice por nivel, con la
    planta baja como uno más: ahí solo lleva largueros, en las líneas de postes, para arriostrarlas. Es uno de varios tipos
    (`MezzanineRailingKind`): otro barandal agrega su valor y sus piezas. Los largueros se arman con el motor del Selectivo, como los de piso; los
    separadores son los bloques de siempre.
12. **Qué hay al final de un pasillo es un dato del pasillo,** por lado y por piso (`MezzanineEnd`): barandal, entrada, puerta, elevador, otro mezzanine, pared u otro. No depende
    del tipo de barandal, y lo que no es barandal se dibuja pero no se cuenta: no es del mezzanine. **En la cara de un frente** es lo mismo, por línea, celda, nivel y cara; solo se
    guarda donde no es barandal (`MezzanineRack.Openings`), porque lo normal es que lo sea.
13. **Lo que amarra los postes que suben es parte de su cabecera.** Donde suben los dos, la cabecera lleva más horizontales y más paneles arriba de su altura, con su mismo
    claro; su altura y sus postes no cambian, así que el dibujo lateral y el BOM la toman como una sola. Donde sube uno, lleva una diagonal más, sin horizontales.
14. **Un rack de varios fondos son varias líneas seguidas unidas con separadores,** no un dato nuevo: cada fondo ya necesita su corrida, sus niveles, su cabecera y sus vistas. Qué
    líneas son un mismo rack se lee de los separadores (`MezzanineRules.RackOf`), y las operaciones de la página lo mueven, lo repiten y lo alargan entero.

## Alternativas consideradas

- **Un Selectivo guardado por línea, agrupados por un nombre.** Reutiliza más, pero nadie sería dueño del pasillo: mover un piso obligaría a corregir los
  largueros de dos racks, que es justo el trabajo a mano que se quiere quitar.
- **Un motor propio de cabeceras y largueros.** Duplicaría las reglas del Selectivo, y los arreglos de uno no llegarían al otro.
- **El mezzanine como un Selectivo de muchos fondos.** Los fondos comparten una sola corrida y no tienen pasillo con piso; tampoco hay líneas de puros postes
  ni líneas que empiecen en otra celda.

## Consecuencias

- **Positivas:** las piezas, los bloques y el conteo son los de siempre; un arreglo del Selectivo llega al mezzanine; el larguero de piso no se captura.
- **Costos aceptados:** un mezzanine grande lleva muchas piezas, así que las vistas agrupan las iguales (ADR-0011). Un RackCad anterior no abre un
  mezzanine. Solo hay cabeceras formadas mientras el catálogo no tenga largueros de piso para el troquel redondo.

## Referencias

- [Contrato del Lote 5](../initiatives/I-78-L05-mezzanine-modulado.md), [guía del entrepiso con racks](../guias/entrepiso-selectivo.md), ADR-0009, ADR-0010,
  ADR-0011, ADR-0061 y [ADR-0071](0071-larguero-de-un-solo-lado-por-celda.md).

## Notas posteriores

**2026-12-29 — nota aprobada por el Owner. El registro sigue aceptado.**

**Si el origen es una plantilla que no se puede leer, el mezzanine conserva los niveles que tenía (H264).** No los toma de la copia de un
rack. Si lo que no se puede leer es el registro completo, el origen puede ser la copia de un rack, como antes; el dibujo no cambia hasta
«Actualizar».
