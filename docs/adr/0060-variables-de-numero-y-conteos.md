# ADR-0060: Variables de proyecto de número, y los números y conteos del Selectivo se vinculan a ellas, también los que cambian su estructura

- **Estado:** aceptado (2026-12-14, por el Owner en el chat; literal en [decisiones](../automation/decisions/I-74-L08.md) §9)
- **Fecha:** 2026-12-14
- **Decisores:** Owner del repositorio. Redactado por la sesión de I-74-L08 (Claude).
- **Iniciativa relacionada:** I-74-L08 — `architecture/ampliacion-sistema-parametrico-l08`
  ([contrato](../initiatives/I-74-L08-numeros-y-conteos.md), [decisiones](../automation/decisions/I-74-L08.md)).
- **Extiende a:** [ADR-0055](0055-propiedades-vinculables-una-fila-validador-unico-e-insercion-acreditada.md),
  [ADR-0056](0056-vinculos-por-elemento-del-selectivo.md), [ADR-0058](0058-variables-si-no.md) y
  [ADR-0059](0059-variables-de-lista.md). No reemplaza a ningún ADR.

## En pocas palabras

- **Hoy** una variable de proyecto es una longitud en pulgadas, un Sí/No o una opción de una lista. Los números que no son medidas (la escala
  del texto, cuántas tarimas van por nivel, cuántas parrillas) y los conteos que dan forma al rack (fondos, frentes, niveles) no se pueden
  vincular.
- **Con esta decisión** hay variables **de número**: un número sin unidad, que puede tener fórmula. Esos campos del Selectivo se vinculan a
  una de ellas (`=FRENTES`), y un conteo vinculado hace crecer o encoger el rack como si se escribiera el número en su campo.
- **Lo que notará quien usa RackCad:**
  - En «Variables» hay un botón «Nueva variable de número». Su valor es un número o una fórmula, como el de una longitud, sin «in».
  - En una fórmula se combinan números y longitudes: `=FRENTES*ANCHO`.
  - Al cambiar `FRENTES` de 5 a 3, los racks que la usan pierden sus dos últimos frentes, con los vínculos de esos frentes, y el aviso del
    cambio lo dice. Al subirla, los frentes nuevos copian el último, con los valores que se ven y sin vínculos.
  - Una versión anterior de RackCad no lee las variables de un dibujo que tenga una variable de número.

## Contexto

El Owner ordenó «nada debe de quedar sin variable». Después de las medidas (ADR-0055, ADR-0056), los sí/no (ADR-0058) y las elecciones de
lista (ADR-0059), al Selectivo le quedan sus números sin unidad y sus conteos. CD-L03-02 los deja al final de los numéricos porque un conteo
no es un valor dentro del rack: es su forma. Hoy, por ADR-0056 §4, escribir un vínculo nunca crea un elemento y un rack con un vínculo a un
elemento que no existe no se abre. Un conteo vinculado crea y quita elementos, así que necesita sus propias reglas.

## Decisión

1. **Un tipo de variable nuevo, «Número»** (`Number`): un número sin unidad, mayor que cero, que puede ser una fórmula. En una fórmula,
   números y longitudes se combinan (`=FRENTES*ANCHO`, `=LARGO/ANCHO`); como hoy, el motor no comprueba unidades. Un Sí/No y una variable de
   lista siguen fuera de las fórmulas (ADR-0058 §2, ADR-0059 §3).
2. **Cada propiedad pide su tipo** (ADR-0055): una medida en pulgadas, una variable de longitud; la escala del texto y los conteos, una
   variable de número. Un tipo no se vincula a la propiedad del otro. Lo que pide un entero (los conteos) rechaza un valor que no lo es, al
   vincular y al cambiar la variable, y dice qué rack lo impide. «Fondos» admite de 1 a 4, como su campo.
3. **Lo que se vincula**, cada uno donde vive su valor (ADR-0056): la escala del texto y el número de fondos, del rack; los frentes, de cada
   fondo; los niveles, de cada frente; las tarimas por nivel, de cada celda; la cantidad de parrillas por nivel, de la familia parrilla. Un
   campo que escribe varios elementos («Frentes» con varios fondos, «Niveles» y «Tarimas por nivel» de la pestaña «Rack») los vincula todos a
   la vez, cada uno con su propio vínculo (ADR-0056 §6).
4. **Un conteo vinculado cambia la estructura como si se escribiera el número en su campo**, desde la ventana o al cambiar la variable:
   crece por el final, y lo nuevo copia el último (un fondo nuevo copia el fondo 1) con los valores que se ven en el dibujo y **sin
   vínculos** (ADR-0056 §4); encoge por el final, y lo que se quita **se lleva sus vínculos**. Cuando lo hace un cambio de variable, el aviso
   del cambio dice qué rack cambia de forma y cómo. Primero se aplican los demás vínculos y después los conteos: fondos, frentes y niveles.
5. **Un conteo no guarda un número aparte: es la estructura del rack.** Desvincularlo deja el rack como está; un vínculo de conteo roto
   tampoco cambia nada de la estructura.
6. **«Vacío» sigue siendo automático solo a mano** (ADR-0056 §5): la cantidad de parrillas vacía es «las que quepan»; un vínculo da un
   entero mayor que cero y sigue la regla de su campo (las que no caben se rechazan).
7. **Lo que no cambia.** El formato del rack (mismo mapa de vínculos, misma línea de esquema). El editor clásico no crea variables de número
   ni vincula estos campos (ADR-0052); las enseña con su valor.

## Consecuencias

- **Una versión anterior no lee el registro** de un dibujo que tenga una variable de número, como con una Sí/No o una de lista: ninguna de
  sus variables, no solo esa. Abrir ese dibujo con una versión anterior no lo daña.
- Una versión anterior rechaza, sin dañarlo, un rack con uno de estos campos vinculado.
- Bajar una variable de conteo quita elementos y sus vínculos en todos los racks que la usan. No se pide confirmación aparte: el aviso del
  cambio lo dice, y el cambio se deshace con la variable (los elementos vuelven como copias del último, sin sus vínculos de antes). Las
  vistas colocadas de un fondo o de un poste que se quitan se borran del dibujo, como hace «Actualizar»; si fueran todas las vistas del rack,
  el cambio se cancela sin tocar nada, porque borrarlas borraría el rack. Las frontales que quedan toman el nombre que les da «Actualizar»,
  que lleva «frente F*n*» solo con más de un fondo.
- Cambiar un conteo por variable sigue las mismas reglas que la ventana, porque usa el mismo camino: lo que la ventana rehúsa al escribir el
  número, el cambio de variable también lo rehúsa.
- Solo el Selectivo, el único sistema con campos vinculables.

## Alternativas descartadas

- **Contar en una variable de longitud.** Un conteo se enseñaría como «5 in» y una longitud podría vincular un conteo.
- **Rehusar el cambio de variable que quitaría un elemento con vínculos.** Vincular todas las celdas a una variable es lo habitual, y
  entonces ningún conteo podría bajar nunca.
- **Guardar el conteo vinculado aparte de la estructura** (la forma del rack, congelada, y la que se dibuja, de la variable). Dos formas del
  mismo rack: la ventana, la reparación y los vínculos por elemento tendrían que decidir cuál vale en cada sitio.
- **Admitir condiciones** (`=ALTO > 200 ? 5 : 4`). Fuera, como en ADR-0058 y ADR-0059.
