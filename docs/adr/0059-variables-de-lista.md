# ADR-0059: Variables de proyecto de lista, y las elecciones de lista del Selectivo se vinculan a ellas por referencia directa

- **Estado:** aceptado (2026-12-14, por el Owner en el chat; literal en [decisiones](../automation/decisions/I-74-L07.md) §8)
- **Fecha:** 2026-12-14
- **Decisores:** Owner del repositorio. Redactado por la sesión de I-74-L07 (Claude).
- **Iniciativa relacionada:** I-74-L07 — `architecture/ampliacion-sistema-parametrico-l07`
  ([contrato](../initiatives/I-74-L07-elecciones-de-lista.md), [decisiones](../automation/decisions/I-74-L07.md)).
- **Extiende a:** [ADR-0055](0055-propiedades-vinculables-una-fila-validador-unico-e-insercion-acreditada.md),
  [ADR-0056](0056-vinculos-por-elemento-del-selectivo.md), [ADR-0057](0057-plantillas-de-la-biblioteca-con-vinculos.md) y
  [ADR-0058](0058-variables-si-no.md). No reemplaza a ningún ADR.

## En pocas palabras

- **Hoy** una variable de proyecto es una longitud o un Sí/No, y lo que se elige de una lista (el larguero, el poste, la variante de un tope…)
  no se puede vincular.
- **Con esta decisión** hay variables **de lista**: cada una pertenece a una lista (Larguero, Poste, Cotas, Variante de tope…) y vale una de
  sus opciones. Las elecciones del Selectivo se vinculan a una variable de su misma lista escribiendo su nombre (`=LARGUERO_A`).
- **Lo que notará quien usa RackCad:**
  - En «Variables» hay un botón «Nueva variable de lista», que pregunta de qué lista. Su valor se elige en una lista desplegable.
  - Cada elección conserva su lista desplegable y gana a su lado un campo para vincularla. Vinculada, sigue a su variable: al cambiarla,
    cambian todos los racks que la usan.
  - Una versión anterior de RackCad no lee las variables de un dibujo que tenga una variable de lista.

## Contexto

El registro de variables admite una longitud y, desde ADR-0058, un Sí/No, y trata un tipo que no conoce como un error. Todo lo que viene
después de leer el registro (vínculos, propagación, comprobación antes y después) trabaja con números. Las elecciones de lista valen un
texto: el id de un larguero o de un poste del catálogo, la variante de una familia de seguridad o un nivel de cotas. El Owner pidió seguir
con ellas, después de los sí/no (CD-L03-02).

## Decisión

1. **Un tipo de variable por lista** (`ChoiceBeam` para el larguero, `ChoicePost` para el poste, y así cada lista), que la ventana llama
   «Lista: Larguero», «Lista: Poste»… Su valor es una opción de esa lista y **no tiene fórmula**. Ser un tipo por lista hace que la regla
   que ya existe, «una propiedad solo se vincula a una variable de su tipo» (ADR-0055), impida vincular el poste a una variable de largueros.
2. **El registro guarda el texto de la opción**: el id del catálogo o el nombre de la opción, nunca su posición, para que añadir o reordenar
   el catálogo no cambie lo que vale una variable. Por dentro, mientras RackCad está abierto, cada texto tiene un número propio con el que
   viaja por los mismos caminos que una medida; ese número nunca se guarda.
3. **Los tipos no se mezclan** (ADR-0058 §2): una variable de lista no entra en la fórmula de una longitud, una elección solo se vincula a
   una variable de su lista, y la lista de una variable no cambia después de crearla.
4. **Una elección se vincula solo por referencia directa**: `=NOMBRE` de una variable de su lista. Cualquier otra fórmula se rechaza y dice
   por qué.
5. **Una elección vinculable es una fila más del catálogo** (ADR-0055), con un dominio de lista, y vive donde vive su valor: el rack, una
   familia de seguridad o una celda (ADR-0056). Un valor se escribe con lo mismo que hace a mano: un larguero que no admite el peralte de la
   celda la deja en su primer peralte. El poste se vincula solo en un rack de cabecera formada, con la misma regla que su peralte
   (`SelectiveFormedOnlyBinding`, ADR-0057): en una cabecera estructural el poste da el peralte. Un valor que la elección no ofrece en ese
   rack (un poste que no es formado, un tope que no va en sus postes, una variante de otra familia, un id que ya no está en el catálogo) no
   se escribe: el cambio se rehúsa y lo dice.
6. **La lista desplegable se queda**, como la casilla de un sí/no (ADR-0058 §5): sin vincular, cambia el valor como siempre; vinculada,
   enseña el de la variable y no se cambia a mano. Una variable no quita una familia: su lista no tiene «Sin variante».
7. **Lo que no cambia.** El formato del rack (mismo mapa de vínculos, misma línea de esquema). El editor clásico no crea variables de lista
   ni vincula elecciones (ADR-0052), y no puede escribir un rack cuya elección vinculada cambiaría.

## Consecuencias

- **Una versión anterior no lee el registro** de un dibujo que tenga una variable de lista, como con una Sí/No (ADR-0058): ninguna de sus
  variables, no solo esa. Abrir ese dibujo con una versión anterior no lo daña.
- Una versión anterior rechaza, sin dañarlo, un rack con una elección vinculada.
- Si el catálogo pierde una opción que una variable usa, la variable conserva su texto y los racks que la usan no se cambian con ella
  hasta que se elija otra opción.
- Cada lista nueva es un tipo nuevo: vincular otra elección más adelante (el tipo de cabecera, el estilo de cota) añade su tipo.
- Solo el Selectivo, el único sistema con campos vinculables.

## Alternativas descartadas

- **Un solo tipo «Lista» con la lista como dato aparte.** Obligaría a comprobar la lista en cada sitio que hoy compara el tipo; un tipo por
  lista reutiliza esa comprobación tal cual.
- **Guardar la posición de la opción en la lista.** Añadir un larguero al catálogo cambiaría en silencio lo que vale cada variable.
- **Una variable de texto libre.** Nada impediría escribir un larguero que no existe; la lista desplegable de la variable evita el error.
- **Admitir también condiciones** (`=ALTO > 200 ? A : B`). Fuera, como en ADR-0058.
