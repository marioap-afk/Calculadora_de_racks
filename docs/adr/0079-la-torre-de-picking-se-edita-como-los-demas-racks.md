# ADR-0079: La torre de picking se edita como los demás racks: altura calculada, variables, plantillas y «Actualizar»

- **Estado:** aceptado por delegación (decisión 14 de las «Quince decisiones»; los cinco puntos los pidió el Owner el 2026-12-18 en una revisión
  rápida, citada en las [decisiones de I-79](../automation/decisions/I-79.md) §12). El Owner puede corregirlo.
- **Fecha:** 2026-12-18
- **Decisores:** Owner (pidió los cinco cambios); sesión de I-79 (redactó)
- **Iniciativa relacionada:** I-79 (Torres de picking), Lote 8, rama `feature/i79-l08-la-torre-como-los-demas-editores`

## Contexto

El Lote 7 ([ADR-0076](0076-la-torre-de-picking-por-frente.md)) describe la torre frente por frente y la arma con los bloques de RackCad, pero su
página era distinta de los otros editores. El Owner la usó y encontró cinco cosas:
- la altura de las cabeceras se quedaba igual al agregar niveles;
- sobre un túnel transversal, los postes empezaban arriba de su larguero;
- las medidas no decían que se escriben en pulgadas;
- los botones estaban abajo, con otra forma, y no había «Actualizar»;
- la torre no aceptaba variables del proyecto ni plantillas.

Las variables (I-74) y las plantillas de cabecera (I-76) ya tienen un motor común para los demás racks: un borrador que guarda vínculos, una tabla
que dice qué campos se pueden vincular y con qué reglas, y las páginas «Variables» y «Plantillas», que cambian todos los racks del dibujo. La
pregunta era si la torre entra a ese motor o lleva uno propio.

## Decisión

1. **La torre entra a los motores comunes.** Su borrador hereda de `LinkedDraftEditor`, sus vínculos se guardan como los de los demás racks
   (`ValueLinks`), sus campos vinculables están en una tabla (`PickTowerLinkedProperties`) y las páginas «Variables», «Plantillas» y
   «Actualizar todo» la tratan como un rack más.
2. **Se puede vincular cada número de la página**, el tipo de cabecera, el túnel central y las tarimas dibujadas. No se vinculan los fondos de
   «Avanzado», los frentes de un túnel transversal ni qué es un frente o una celda: son la forma de la torre, no un valor. Una variable no quita
   un fondo cambiado a mano en «Avanzado»; solo otro ancho del túnel quita los de arriba del túnel, porque es su suma.
3. **La altura la calculan los niveles**, con la regla del Dinámico y del Push Back: la parte más alta de las camas del último nivel, su larguero y
   un tercio del claro de la carga, hasta el siguiente pie. Una altura escrita a mano se respeta; borrarla regresa a la calculada.
4. **Cada tipo de túnel tiene el alto de su viga**: uno para el central y otro para los transversales. Los postes se apoyan en su viga. Si un nivel
   queda más bajo que la viga, los postes bajan hasta su larguero y la página avisa.
5. **La torre lleva una sola plantilla de cabecera**, para todas sus cabeceras, con la regla común de cada tipo (formada o estructural). Una
   plantilla de altura fija también da la altura. Las cabeceras de arriba de un túnel toman su celosía a la altura que les queda.
6. **La cabecera de la página es la de los otros editores**: «Actualizar», «Insertar en el dibujo…» (o «Insertar vista…» con una torre abierta),
   «Descartar», «Copiar como nueva» y «Cerrar el editor», con el estado de lo que falta por escribir.
7. **«Insertar vista…» agrega vistas a la misma torre**, con su identidad: primero escribe el diseño de la página en las vistas que ya están y luego
   inserta las nuevas, en una sola operación. Nunca quedan dos vistas de una torre con diseños distintos.
8. **El esquema sigue en 2.0.** Los datos nuevos son opcionales. Una torre guardada por el Lote 7 se lee con su altura como escrita a mano y con
   una sola viga para todos sus túneles: abrirla no la cambia. Cuando se escribe, sus postes de arriba de los túneles toman la base del punto 4.

## Alternativas consideradas

- **Un motor propio de variables y plantillas para la torre.** Serían dos versiones de las mismas reglas, y «Actualizar todo» no la alcanzaría.
- **Poner las torres ya guardadas en altura calculada al abrirlas.** Cambiaría su altura sin que nadie lo pidiera.
- **Quitar la altura escrita a mano.** Los demás editores la permiten, y hay bodegas donde la altura la da el techo.
- **Una plantilla por cabecera.** La torre tiene una sola altura y un solo tipo de cabecera; una por pieza pide otro «Avanzado». Queda para después si
  hace falta.
- **Seguir con «Insertar en el dibujo…» como torre nueva cuando hay una abierta.** Es lo que hacía el Lote 5 (D-40), y no es lo que hacen los demás
  editores: para una torre nueva está «Copiar como nueva».

## Consecuencias

- **Positivas:**
  - quien sabe usar un editor de RackCad sabe usar el de la torre;
  - una variable o una plantilla cambia también las torres del dibujo, en la misma operación que los demás racks;
  - un arreglo en los motores comunes también le llega a la torre.
- **Costos aceptados:**
  - La torre participa en los censos de la ventana (variables, plantillas, «Actualizar todo», cambios del dibujo), así que un cambio en ellos también
    tiene que probarse con una torre.
  - Una plantilla no llega a las cabeceras que no quepan en la altura que deja el túnel: la página la rechaza y dice por qué.
  - Las plantillas de frente y de nivel siguen siendo solo de los sistemas que ya las tenían.

## Notas posteriores

- **2026-12-19, Lote 10.** Con [ADR-0080](0080-un-solo-tipo-de-numero-y-unidades-entre-corchetes.md), toda casilla de medida de la torre acepta un número con
  su unidad, `3[m]`, también las que no toman variable; y con [ADR-0078](0078-peralte-de-los-postes-en-la-plantilla-de-cabecera.md), el peralte propio de
  una plantilla vale para toda la torre. Detalle en las [decisiones de I-79](../automation/decisions/I-79.md) §14.

## Referencias

- [ADR-0076](0076-la-torre-de-picking-por-frente.md) (se modifica su punto 4: una viga por tipo de túnel, y postes que llegan a su larguero),
  [ADR-0073](0073-la-torre-de-picking-como-rack-guardado.md), ADR-0054 a ADR-0070 (variables), ADR-0061 (plantillas de dibujo), ADR-0009.
- [Contrato del Lote 8](../initiatives/I-79-L08-la-torre-como-los-demas-editores.md).
