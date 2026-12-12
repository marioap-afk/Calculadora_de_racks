# ADR-0055: Una propiedad vinculable del Selectivo es una fila de catálogo; un solo validador compara antes y después, y un rack nuevo se inserta con sus vínculos acreditados

- **Estado:** propuesto
- **Fecha:** 2026-12-11 (redacción; corregido el mismo día con las revisiones del Coordinador y del Architect)
- **Decisores:** Owner del repositorio (**pendiente**: lo acepta o lo rechaza antes del Freeze de I-74-L03). Redactado por la sesión de
  I-74-L03 (Claude) por la condición 10 del Coordinador ([ronda 3](../automation/evidence/I-74-L03-coordinator-r1.md)).
- **Iniciativa relacionada:** I-74-L03 — `architecture/ampliacion-sistema-parametrico-l03`
  ([contrato](../initiatives/I-74-L03-cimientos-sistema-parametrico.md), [Proposal V2](../initiatives/I-74-L03-proposal-v2.md),
  [decisiones](../automation/decisions/I-74-L03.md)).
- **Extiende a:** [ADR-0034](0034-project-variables-autoridad-drawing-level.md) (variables de proyecto) y
  [ADR-0043](0043-motor-expresiones-parametricas-causas-multiples-y-recuperacion-segura.md) (expresiones; su decisión D18 gana un caso, decisión 8
  de aquí). No los reemplaza.

> Alcance: solo el editor Selectivo de la ventana RackCad y las medidas **de todo el rack**. Los vínculos por fondo, frente, celda o poste y las
> plantillas de biblioteca con vínculos tendrán su propia decisión. Mientras este ADR esté `propuesto`, no autoriza implementación.

## En pocas palabras

- **Hoy**, hacer que una medida se pueda vincular a una variable cuesta un lote de trabajo, porque hay que tocar muchos sitios del programa.
- **Con esta decisión**, cada medida es una fila de una tabla. Añadir la siguiente medida sencilla será añadir su fila.
- **Lo que notará quien usa RackCad:**
  - Un rack nuevo se puede vincular a variables antes de insertarlo, y «Duplicar» conserva los vínculos.
  - El saque del tope, la longitud del desviador y su primer nivel también se vinculan.
  - Cambiar una variable bloquea y avisa igual que cambiar el mismo número a mano.
  - RackCad avisa cuando un cambio deja mal la altura de una cabecera. Avisa, pero no lo impide.
- **Lo que no cambia:** los racks que no usan variables se dibujan igual, y el editor clásico no gana funciones.

Cuatro palabras que se usan abajo:
- **Vínculo:** la medida no es un número escrito, sale de una variable (`=HOLG`) o de una fórmula (`=HOLG+1`).
- **Familia:** un tipo de elemento de seguridad, como el tope o el desviador. Un rack puede no tenerlo.
- **Bloqueo y aviso:** un bloqueo no deja hacer el cambio. Un aviso lo deja hacer y lo dice.
- **Fallar cerrado:** ante la duda, no abrir o no escribir, y decir por qué. Nunca dibujar un número inventado.

## Preguntas al Owner

Se responden junto con la aceptación. El texto de abajo está escrito con la opción recomendada en las dos. Con la otra, cambia lo que se indica.

**1. Duplicas un rack nuevo que usa una variable, y esa variable ya no existe o no se pudo leer. ¿Qué hace RackCad?**
- **No seguir y decir por qué (recomendado).** Nunca pierdes un vínculo sin saberlo. Para continuar, desvinculas ese campo. Cambia, solo para
  estas copias, lo que dijiste antes.
- **Entrar con el número y avisar.** Es lo que dijiste antes. La copia queda sin vínculo y hay que ponerlo otra vez a mano. Este ADR lo
  recogería como excepción en la decisión 6: hoy un vínculo roto nunca cae solo al número.

**2. Pediste el aviso de altura de cabeceras al cambiar la holgura vertical. ¿También con otros cambios a mano que muevan las alturas, como
añadir un nivel?**
- **Con cualquier cambio que las mueva (recomendado).** Una sola regla: avisa solo de lo nuevo o peor, nunca bloquea, e incluye cabeceras que
  quedan distintas sin quedar cortas. Verás avisos en ediciones hoy silenciosas.
- **Solo con la holgura vertical.** Menos avisos, pero añadir un nivel puede dejar corta una cabecera sin decirlo. Cambiaría la decisión 5.

## Contexto

El Owner quiere que todo parámetro del Selectivo se pueda vincular a una variable de proyecto o a una fórmula. Medido en el código (Lote 02
incluido, aún sin integrar):

1. **Cada medida se repite en varias tablas**: sus textos, su campo en la ventana, cómo se lee y se escribe, y si entra en la regla del medio
   frente. Trece archivos acceden directamente a esos datos.
2. **El programa supone que la medida siempre existe.** El saque del tope vive en un elemento que el rack puede no tener, y solo el catálogo de
   productos dice de qué tipo es cada elemento. La mayoría de los sitios que calculan el valor no reciben ese catálogo.
3. **La regla de qué números valen tiene dos casos y un «si no».** Un tercer caso se juzgaría en silencio como «mayor que cero».
4. **Las reglas que comparan antes y después están repartidas.** La del medio frente corre a mano y por variable. La de altura de cabecera solo
   corre al escribir una cabecera: subir una holgura vertical puede dejarla baja sin decirlo.
5. **Un rack nuevo no puede llevar vínculos**, y «Duplicar» en la ventana los pierde, aunque ADR-0043 (P24.8) dice que duplicar los conserva.

## Decisión

1. **Una medida es una fila.** El catálogo cerrado de propiedades vinculables del Selectivo es la única fuente de su identificador, nombre,
   campo de la ventana, números válidos, dónde vive y si entra en la regla del medio frente.
   - Una medida nueva cuesta una fila **si** vale para todo el rack o para una familia que el panel ya edita, usa una regla de números que ya
     existe y no necesita comparaciones nuevas con otras medidas. Una prueba lo acredita en la ventana real.
   - Si necesita comparaciones nuevas, cuesta la fila **y** esa regla. El ancho de la parrilla es un ejemplo.
   - La fila contiene datos. No contiene reglas, servicios, interfaz ni fórmulas (I-48 R-02).

2. **La medida vive en el rack o en una familia.** Una sola pieza del programa lee y escribe esos valores.
   - Si hay varios elementos de la familia, manda el primero guardado, como hoy. Escribir nunca crea un elemento ni cambia de elemento.
   - **Quitar el elemento quita también su vínculo**, en una sola operación. La pregunta de la ventana lo dice antes.
   - Sin catálogo de productos, o si el catálogo no conoce un elemento y no se puede saber cuál manda, un rack con un vínculo de familia falla
     cerrado. Un rack sin esos vínculos no nota nada.

3. **Los números válidos se juzgan con una sola regla por medida**, que falla cerrada.
   - Las medidas del desviador admiten enteros pares mayores de 8, con la regla que ya existe y sin redondear.
   - Un número heredado de un dibujo antiguo sigue dibujando como hoy (18 en el desviador). Eso vale solo para el número escrito: un **vínculo**
     que da un valor no válido se dice y nunca se dibuja con 18.

4. **Un solo validador compara antes y después.** Reúne las reglas que ya existen y dice qué está mal, dónde, y si es bloqueo o aviso.
   - No tiene criterios propios.
   - Por variable bloquea exactamente lo que bloquea a mano en la ventana, nunca más. Lo que a mano avisa, por variable avisa.
   - Al comparar medios frentes y al avisar, solo cuenta lo nuevo o lo que empeora: un defecto que ya estaba no bloquea.
   - Los **números válidos de un vínculo son distintos: bloquean siempre**, aunque el valor malo ya estuviera. Un número heredado que nadie
     tocó no se juzga.
   - Decide si un cambio se escribe. **No** decide si un rack puede salir a BOM, cotización o dibujo: eso sigue siendo `RackOutputVerdict`
     ([ADR-0054](0054-rack-con-cabeceras-estructurales-linea-de-esquema-y-entradas.md), decisión 4).

5. **La altura de cabecera se avisa con cualquier cambio que la mueva**, a mano o por variable (**pendiente del Owner, pregunta 2**).
   [ADR-0032](0032-selectivo-pendiente-comprometido-y-autoridades-por-fondo.md) D9 no cambia: se avisa, no se corrige ni se bloquea.
   - Hay dos avisos: el **severo**, cuando la cabecera queda por debajo del nivel de carga más alto, y el **informativo**, cuando queda distinta de
     la altura que le toca sin quedar corta. Son los que ya existen.
   - Solo se dice lo nuevo o lo que empeora. Si el cambio no se escribe, no se da por hecho. Si no se puede comprobar, se dice y se escribe.
   - Por variable se avisa también de dos cosas que a mano ya avisa el panel: desviadores sin espacio y lugares donde no cabe ninguna parrilla.

6. **Un rack nuevo se inserta con sus vínculos comprobados, o no se inserta.**
   - Antes de colocar la primera vista se comprueban las variables. Si un valor cambió desde que se veía en la ventana, no se inserta nada y se
     dice el valor de antes y el de ahora. El borrador no se actualiza solo.
   - Todas las vistas llevan el mismo documento completo. Si se cancela a mitad, las vistas ya colocadas quedan bien.
   - Después se vuelve a leer el dibujo. El rack se da por bueno solo si el documento, los vínculos **y los valores** son exactamente los
     comprobados. Si no, el rack queda en el dibujo y la ventana dice qué hacer.
   - **«Duplicar» conserva cada vínculo**, y cada copia tiene los suyos. Usa los valores vigentes, y no duplica si con ellos dejara de caber un medio
     frente que cabía.
   - **Si un vínculo no se puede comprobar, no duplica y dice por qué** (**pendiente del Owner, pregunta 1**).
   - Cada vista se coloca en su propia transacción, como fijó I-55. ADR-0034 §7 (una sola transacción) sigue rigiendo el cambio de una variable, que
     escribe las variables y varios racks a la vez.

7. **El editor clásico no gana funciones** ([ADR-0052](0052-editor-clasico-legacy-ventana-rackcad-soportada.md)). Puede abrir y guardar un rack
   con estos vínculos, y los conserva. **Si se intenta cambiar una medida vinculada o quitar su elemento, rechaza todo el guardado** y remite a
   la ventana RackCad. El diálogo «Editar seguridad…» de la ventana sigue la misma regla.

8. **Un vínculo sin elemento se puede quitar.** Amplía la reparación de ADR-0043 D18 con un solo caso: el dibujo guarda un vínculo del tope y el
   rack no tiene tope.
   - El rack no abre y se dice. La página Variables ofrece quitar ese vínculo, con confirmación. No hay número que pase a mandar, y se dice.
   - Si al confirmar el elemento ha reaparecido, o no se puede comprobar, no se escribe nada.
   - Lo que D18 ya bloquea entero, como una referencia que no se entiende, sigue mandando sobre esta reparación.

## Alternativas consideradas

- **Seguir con una tabla por asunto y una prueba que las compare.** Es lo de hoy. Evita olvidos, pero cada medida sigue tocando cinco sitios.
- **Una fila con reglas dentro** (cuándo aplica, cómo se valida, cómo se dibuja). Flexible, pero reparte las reglas por las filas y revierte I-48
  R-02.
- **Un marco genérico para todos los sistemas.** Solo hay un consumidor real. Dinámico y Push Back se generalizan cuando haga falta.
- **Bloquear por altura de cabecera cuando el cambio viene de una variable.** Más estricto que a mano, y contrario a ADR-0032 D9.
- **Tratar «el rack no tiene tope» como si la medida no existiera.** Impediría vincular el saque de un tope recién añadido.
- **Colocar todas las vistas en una transacción.** Sustituye la inserción de I-55, que coloca vista a vista con el usuario.
- **Insertar con números y vincular después, en automático.** Deja un estado intermedio en el dibujo y dos escrituras que pueden separarse.
- **Actualizar el borrador cuando cambia una variable.** Adopta en silencio un valor que nadie comprobó. «Duplicar» ya da esa salida, comprobada.

## Consecuencias

- Positivas:
  - Las medidas de rack sencillas que faltan se activan con una fila. Las que necesitan reglas cruzadas, con su fila y su regla.
  - Las mismas pruebas recorren todas las medidas por todos los caminos.
  - La misma regla a mano y por variable, en un solo sitio.
  - Un rack nuevo nace paramétrico, y duplicar no pierde nada.
- Negativas / costos aceptados:
  - El catálogo de productos pasa a ser necesario para abrir, medir o actualizar un rack con un vínculo de familia.
  - **Si se retira del catálogo de productos una variante que un rack usa**, un rack con vínculo de familia puede dejar de abrir hasta que se
    devuelva. No se arregla quitando el vínculo: RackCad no puede saber a qué elemento pertenecía. El mensaje dice qué variante falta.
  - Crear o duplicar un Selectivo en la ventana espera una lectura del dibujo, la misma que hace abrir un rack.
  - Una versión anterior de RackCad no abre un rack con los vínculos nuevos. Es lo que ya hace ante un vínculo que no conoce.
  - Aparecerán avisos de altura en cambios que hoy son silenciosos.
  - Vincular por fondo, frente o celda necesitará otra decisión.

## Referencias

- [Discovery delta de I-74-L03](../initiatives/I-74-L03-discovery-delta.md), revisiones 1 a 3 (mediciones y contradicciones).
- Architect: [consulta 1](../automation/evidence/I-74-L03-architect-q1.md), [consulta 2](../automation/evidence/I-74-L03-architect-q2.md) y
  [revisión R1](../automation/evidence/I-74-L03-architect-r1.md).
- Decisiones del Owner y del Coordinador: CD-L03-01, 17, 23, 24, 36, 37, 45 a 50 y 51 a 64 ([decisiones](../automation/decisions/I-74-L03.md)).
- [I-48, R-02](../initiatives/I-48-proposal-v2.md); [I-55, INV-TX-1](../initiatives/I-55-proposal-v5.md);
  [I-74 Lote 01](../initiatives/I-74-proposal-v5.md); [I-74 Lote 02](../initiatives/I-74-L02-proposal-v3.md).
