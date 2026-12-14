# ADR-0058: Variables de proyecto Sí/No, y los sí/no del Selectivo se vinculan a ellas por referencia directa

- **Estado:** aceptado (2026-12-13, por el Owner en el chat; literal en [decisiones](../automation/decisions/I-74-L06.md) §5)
- **Fecha:** 2026-12-13
- **Decisores:** Owner del repositorio. Redactado por la sesión de I-74-L06 (Claude).
- **Iniciativa relacionada:** I-74-L06 — `architecture/ampliacion-sistema-parametrico-l06`
  ([contrato](../initiatives/I-74-L06-variables-si-no.md), [decisiones](../automation/decisions/I-74-L06.md)).
- **Extiende a:** [ADR-0055](0055-propiedades-vinculables-una-fila-validador-unico-e-insercion-acreditada.md),
  [ADR-0056](0056-vinculos-por-elemento-del-selectivo.md) y [ADR-0057](0057-plantillas-de-la-biblioteca-con-vinculos.md). No reemplaza a
  ningún ADR.

## En pocas palabras

- **Hoy** una variable de proyecto solo guarda una longitud, y solo las medidas del Selectivo se pueden vincular.
- **Con esta decisión** hay un segundo tipo de variable, **Sí/No**, y los sí/no del Selectivo (dibujar placa base, mostrar tarimas, larguero a
  piso de un frente, dibujar la parrilla en la frontal…) se vinculan a una variable Sí/No escribiendo su nombre (`=DIBUJAR_PLACA`).
- **Lo que notará quien usa RackCad:**
  - En «Variables», junto a «Nueva variable» (una longitud) está «Nueva variable Sí/No». Una Sí/No vale Sí o No y se elige con una
    casilla.
  - Cada sí/no conserva su casilla y gana a su lado un campo, «Variable Sí/No», para vincularlo. Vinculado, sigue a su variable: al cambiarla, cambian todos los racks que
    la usan.
  - Una versión anterior de RackCad no lee las variables de un dibujo que tenga una Sí/No.

## Contexto

El registro de variables (I-64) admite un solo tipo, `Length`, y trata un tipo que no conoce como un error: nunca lo ignora, para no perder una
variable en silencio. Las propiedades vinculables (ADR-0055) ya comparan el tipo de la variable con el de la propiedad, pero todo lo que viene
después supone un número. El Owner pidió variables de verdadero o falso para los sí/no y, preguntado entre vincular solo a una variable o
también admitir condiciones (`=ALTO > 200`), eligió empezar con solo variables (CD-L03-02 ya dejaba los sí/no para después de los numéricos).

## Decisión

1. **Un tipo nuevo, `Boolean`, que la ventana llama «Sí/No».** Su valor es Sí o No. En el registro se guarda como el número 1 o 0, en el mismo
   sitio que el valor de una longitud, y el tipo dice cómo leerlo. Una variable Sí/No **no tiene fórmula**.
2. **Los tipos no se mezclan.** Una variable Sí/No no entra en la fórmula de una longitud, una longitud no se vincula a un sí/no y una Sí/No no
   se vincula a una medida. El tipo de una variable no cambia después de crearla.
3. **Un sí/no se vincula solo por referencia directa**: `=NOMBRE` de una variable Sí/No. Cualquier otra fórmula se rechaza y dice por qué.
   Las condiciones, si llegan, serán otro ADR.
4. **Un sí/no vinculable es una fila más del catálogo** (ADR-0055), con un dominio propio que solo admite Sí o No, y vive donde vive su
   valor: el rack, una familia de seguridad o un elemento (ADR-0056). Todo lo demás es igual que para una medida: el vínculo se guarda en el
   mismo mapa del rack, se reconcilia igual, se congela igual, se dice igual en «Variables» y viaja igual en una plantilla (ADR-0057).
5. **La casilla se queda.** Sin vincular, la casilla cambia el valor como siempre. Vinculado, enseña el valor de la variable y no se cambia a
   mano; para cambiarlo, se cambia la variable o se desvincula.
6. **Lo que no cambia.** El formato del rack (mismo mapa, misma línea de esquema). El editor clásico no crea variables Sí/No ni vincula sí/no
   (ADR-0052), y no puede escribir un rack cuyo sí/no vinculado cambiaría, como ya pasa con una medida.

## Consecuencias

- **Una versión anterior no lee el registro** de un dibujo que tenga una variable Sí/No: ninguna de sus variables, no solo esa. Es la regla de
  I-64 para un tipo desconocido, y se mantiene porque ignorar la variable haría que sus racks perdieran el vínculo sin aviso. Abrir ese dibujo
  con una versión anterior no lo daña.
- Una versión anterior rechaza, sin dañarlo, un rack con un sí/no vinculado, como ya rechaza un vínculo que no conoce (ADR-0056).
- Sin condiciones, decidir un sí/no según una medida (por ejemplo, «larguero a piso si el claro es mayor de 10 in») sigue siendo a mano.
- Solo el Selectivo, el único sistema con campos vinculables.

## Alternativas descartadas

- **Admitir también condiciones** (`=ALTO > 200`, «y», «o», «no»). El Owner eligió empezar con solo variables; obliga a dar tipos al motor de
  fórmulas.
- **Una longitud de valor 0 o 1 en vez de un tipo nuevo.** Una longitud se mide en pulgadas y admite cualquier número; nada impediría escribir
  2 o vincular una medida a ella por error.
- **Ignorar en una versión anterior el tipo que no conoce.** Perdería en silencio la variable y los vínculos de sus racks.
