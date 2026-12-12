# ADR-0055: Una propiedad vinculable del Selectivo es una fila de catálogo; un solo validador compara antes y después, y un rack nuevo se inserta con sus vínculos acreditados

- **Estado:** propuesto
- **Fecha:** 2026-12-11 (redacción)
- **Decisores:** Owner del repositorio (**pendiente**: lo acepta o lo rechaza antes del Freeze de I-74-L03). Redactado por la sesión de
  I-74-L03 (Claude) por la condición 10 del Coordinador ([ronda 3](../automation/evidence/I-74-L03-coordinator-r1.md)).
- **Iniciativa relacionada:** I-74-L03 — `architecture/ampliacion-sistema-parametrico-l03`
  ([contrato](../initiatives/I-74-L03-cimientos-sistema-parametrico.md), [Proposal V1](../initiatives/I-74-L03-proposal-v1.md),
  [decisiones](../automation/decisions/I-74-L03.md)).
- **Extiende a:** [ADR-0034](0034-project-variables-autoridad-drawing-level.md) (variables de proyecto) y
  [ADR-0043](0043-motor-expresiones-parametricas-causas-multiples-y-recuperacion-segura.md) (expresiones). No los reemplaza.

> Alcance: solo el editor Selectivo de la ventana RackCad y las propiedades **de todo el rack** (la unidad U1). Los vínculos por fondo, frente,
> celda o poste (U2) y las plantillas de biblioteca con vínculos (U3) tendrán su propia decisión. Mientras este ADR esté `propuesto`, no
> autoriza implementación.

## Contexto

El Owner quiere que todo parámetro del Selectivo se pueda vincular a una variable de proyecto o a una fórmula. Hoy añadir una propiedad cuesta
un lote entero. Medido en el código (Lote 02 incluido, aún sin integrar):

1. **Cada propiedad se repite en varias tablas**: el descriptor, sus textos, el campo de la ventana, la lectura y escritura del borrador y la
   lista de las que entran en el encaje. Trece archivos de Application llaman directamente a los accesores del descriptor.
2. **El descriptor supone que la propiedad siempre existe.** El saque del tope y las medidas del desviador viven en un elemento de seguridad que
   puede no estar, y solo el catálogo de productos dice de qué familia es cada elemento. El resolutor del valor efectivo tiene 18 llamadas en
   9 archivos, y la mayoría no recibe ese catálogo.
3. **El juicio del dominio tiene dos casos y un «si no».** Un tercer dominio se juzgaría en silencio como «mayor que cero».
4. **Las reglas que comparan antes y después están repartidas.** La del medio frente corre a mano y por variable. La de la altura de cabecera
   solo corre al escribir una cabecera: subir una holgura vertical puede dejarla baja sin decirlo.
5. **Un rack nuevo no puede llevar vínculos**, y «Duplicar» en la ventana los pierde, aunque ADR-0043 (P24.8) dice que duplicar los conserva.

## Decisión

1. **Una propiedad es una fila.** El catálogo cerrado de propiedades vinculables del Selectivo es la única fuente de: token, tipo, nombre y
   formas del texto, campo de la ventana, dominio, destino y participación en el encaje con su causa.
   - Añadir una propiedad de rack con un dominio y un destino que ya existen cuesta una fila. Una prueba lo acredita.
   - La fila contiene datos y accesores mecánicos. No contiene reglas, servicios, interfaz ni fórmulas (I-48 R-02).

2. **El destino es el rack o una familia.** Una propiedad de familia lleva como dato la clave de su tipo de elemento.
   - Un lector y escritor puro de Application, con el catálogo de productos como argumento, es el único que usa los accesores.
   - Gobierna la primera selección guardada de la familia. Escribir nunca crea una selección, elige otra ni descarta un vínculo en silencio.
   - Distingue valor, valor heredado que usa el respaldo, familia ausente y productos no disponibles. El vínculo inválido y el vínculo sin
     destino se diagnostican aparte.
   - Sin catálogo de productos, un rack con un vínculo de familia falla cerrado. Un rack sin ellos no cambia.

3. **El dominio es exhaustivo y falla cerrado.** Un solo juicio y una sola tabla de textos. Un dominio desconocido no admite ningún valor.
   - El del desviador es «finito y entero par mayor de 8», con el predicado que ya existe y sin redondear.
   - El respaldo heredado es solo del literal. Un vínculo inválido nunca se dibuja con el respaldo.

4. **Un solo validador compara antes y después.** Función pura de Application que compone a los dueños de cada regla y devuelve hallazgos con
   lugar y severidad, bloqueo o aviso.
   - No tiene criterios numéricos propios.
   - Por variable bloquea exactamente lo que bloquea a mano en la ventana, nunca más. Lo que a mano avisa, por variable avisa.
   - Solo cuenta lo nuevo o lo que empeora. Un defecto que ya estaba no bloquea.
   - Decide si una escritura se hace. **No** decide si un rack puede salir a BOM, cotización o dibujo: eso sigue siendo
     `RackOutputVerdict` ([ADR-0054](0054-rack-con-cabeceras-estructurales-linea-de-esquema-y-entradas.md), decisión 4).

5. **La altura de cabecera se avisa en todos los caminos.** [ADR-0032](0032-selectivo-pendiente-comprometido-y-autoridades-por-fondo.md) D9 no cambia:
   se avisa, no se corrige ni se bloquea. Cambia cuándo corre: también cuando la altura resuelta cambia sin tocar la cabecera.
   - El aviso se calcula sobre lo que se escribe y llega con la respuesta. Una escritura rechazada no lo presenta como confirmado.
   - Si no se puede comprobar, lo dice y se escribe.

6. **Un rack nuevo se inserta con sus vínculos acreditados, o no se inserta.** Vale para un rack nuevo y para «Duplicar», que conserva cada
   vínculo con un mapa propio.
   - Se acredita **una vez**, contra el registro releído en la misma orden y antes de colocar la primera vista.
   - Application genera **un** documento. Todas las vistas llevan ese documento, idéntico.
   - Cada vista se coloca en su transacción, como fijó I-55. ADR-0034 §7 (una transacción) sigue rigiendo la **propagación**, que escribe
     registro, geometría y payloads a la vez; la inserción no escribe el registro ni otro rack.
   - Se confirma solo si lo releído es el documento escrito y los estados enviados.

7. **El editor clásico no gana funciones** ([ADR-0052](0052-editor-clasico-legacy-ventana-rackcad-soportada.md)). Conserva los vínculos que no
   gestiona y rechaza la escritura que los cambiaría, con remisión a la ventana.

> **Pendiente antes de aceptar.** El tercer punto de la decisión 6 es la lectura que la sesión propone para el hallazgo C-R3-1 del
> [Discovery](../initiatives/I-74-L03-discovery-delta.md). La condición del Coordinador pedía «una sola transacción», y eso choca con I-55.
> Si el Coordinador o el Architect no la aceptan, este ADR se revisa antes de presentarse al Owner.

## Alternativas consideradas

- **Seguir con una tabla por asunto y un censo que las compare.** Es lo de hoy. El censo evita olvidos, pero cada propiedad sigue tocando cinco
  sitios.
- **Un descriptor con funciones de negocio** (aplicabilidad, validación, dibujo). Flexible, pero reparte las reglas por las filas y revierte
  I-48 R-02.
- **Accesores que reciben el catálogo y buscan la familia ellos mismos.** Cada fila repetiría la búsqueda y la regla de «gana la primera».
- **Un marco genérico para todos los sistemas.** Solo hay un consumidor real. Dinámico y Push Back necesitan su propia familia de descriptor; se
  generaliza cuando exista.
- **Bloquear por altura de cabecera cuando el cambio viene de una variable.** Más estricto que a mano, y contrario a ADR-0032 D9.
- **Tratar «familia ausente» como una propiedad que no está.** Impediría vincular el saque de un tope añadido en el mismo borrador: la puerta
  rechaza lo que no tiene observación.
- **Colocar todas las vistas en una transacción.** Sustituye la inserción de I-55, que coloca vista a vista con el usuario.
- **Insertar literal y vincular después, en automático.** Deja un estado intermedio en el dibujo y dos escrituras que pueden separarse.

## Consecuencias

- Positivas:
  - Las medidas de rack que faltan se activan con una fila y una lista de tokens actualizada.
  - Una batería de pruebas recorre todas las propiedades por todas las rutas.
  - La misma regla a mano y por variable, con un solo sitio donde mirarla.
  - Un rack nuevo nace paramétrico, y duplicar no pierde nada.
- Negativas / costos aceptados:
  - El catálogo de productos pasa a ser necesario para abrir, medir o propagar un rack con un vínculo de familia.
  - Retirar una variante del catálogo de productos puede dejar un vínculo sin destino. Se diagnostica y se repara retirando el vínculo.
  - Una versión anterior de RackCad no abre un rack con los tokens nuevos. Es la conducta vigente ante un token desconocido.
  - Conviven un tiempo dos formas de cada firma. Una guarda de fuente impide usar la antigua en producción.
  - El aviso de alturas aparecerá en dibujos que hoy cambian en silencio.
  - Un vínculo por lugar necesitará otro caso de destino, con su propia decisión.

## Referencias

- [Discovery delta de I-74-L03](../initiatives/I-74-L03-discovery-delta.md), revisiones 1 a 3 (mediciones y contradicciones).
- [Consulta 1](../automation/evidence/I-74-L03-architect-q1.md) y [consulta 2](../automation/evidence/I-74-L03-architect-q2.md) del Architect.
- Decisiones del Owner y del Coordinador: CD-L03-01, 17, 23, 24, 36, 37 y 45 a 50 ([decisiones](../automation/decisions/I-74-L03.md)).
- [I-48, R-02](../initiatives/I-48-proposal-v2.md); [I-55, INV-TX-1](../initiatives/I-55-proposal-v5.md);
  [I-74 Lote 01](../initiatives/I-74-proposal-v5.md); [I-74 Lote 02](../initiatives/I-74-L02-proposal-v3.md).
