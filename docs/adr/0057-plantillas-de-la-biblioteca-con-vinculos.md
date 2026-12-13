# ADR-0057: Las plantillas del Selectivo guardan sus vínculos, y al abrirlas cada uno busca su variable por el nombre

- **Estado:** aceptado (2026-12-13, por el Owner en el chat; literal en [decisiones](../automation/decisions/I-74-L05.md) §5)
- **Fecha:** 2026-12-13
- **Decisores:** Owner del repositorio. Redactado por la sesión de I-74-L05 (Claude).
- **Iniciativa relacionada:** I-74-L05 — `architecture/ampliacion-sistema-parametrico-l05`
  ([contrato](../initiatives/I-74-L05-plantillas-con-vinculos.md), [decisiones](../automation/decisions/I-74-L05.md)).
- **Reemplaza en parte a:** [ADR-0043](0043-motor-expresiones-parametricas-causas-multiples-y-recuperacion-segura.md) D11, la frase de la
  exportación a biblioteca (P24.9). El resto de D11 no cambia. **Extiende a:** [ADR-0055](0055-propiedades-vinculables-una-fila-validador-unico-e-insercion-acreditada.md)
  y [ADR-0056](0056-vinculos-por-elemento-del-selectivo.md).

## En pocas palabras

- **Hoy** una plantilla de la biblioteca guarda solo números. Al abrirla en otro dibujo hay que volver a vincular cada medida a mano.
- **Con esta decisión**, la plantilla guarda también sus vínculos: cada medida vinculada con su fórmula escrita como se teclea, con los nombres
  de las variables (`=CLA`, `=CLA * 3.5`).
- **Lo que notará quien usa RackCad:**
  - Al abrir la plantilla en la ventana RackCad, cada medida vuelve a seguir a la variable **del mismo nombre** de ese dibujo, con el valor que tenga allí.
  - Si el dibujo no tiene esa variable, la medida entra con el número de la plantilla y la ventana lo dice (decisión del Owner, CD-L03-25).
  - Una versión anterior de RackCad, y el editor clásico, siguen abriendo la plantilla: ven sus números.

## Contexto

ADR-0043 D11 decidió que exportar a la biblioteca materializa el valor en vigor y quita los vínculos (P24.9). La razón sigue siendo cierta: una
variable pertenece a su dibujo y su identificador no significa nada en otro. Copiar el identificador daría una referencia rota desde el primer
segundo o, peor, una que encuentra por casualidad otra variable. El Owner pidió que las plantillas guarden sus variables y fórmulas, con un ADR
nuevo que él acepte (CD-L03-25, «Sí, con un ADR nuevo»), y que en un dibujo sin la variable la plantilla entre con el número y avise.

## Decisión

1. **Qué se guarda.** «Guardar en biblioteca…» del Selectivo en la ventana RackCad guarda, además de los números de siempre, una sección de
   vínculos: cada medida vinculada (del rack, de una familia o de un elemento, ADR-0056) con su fórmula **escrita como se teclea**, con los
   nombres de las variables (`=CLA`, `=CLA * 3.5`). El identificador de la variable no se guarda. Una fórmula que lee dos variables del mismo
   nombre no se puede escribir así, y el guardado se niega y dice cuál.
2. **Los números siguen siendo la plantilla.** El diseño guardado lleva el valor en vigor de cada medida y el archivo sigue en la línea literal
   `1.0`. Una versión anterior y el editor clásico ignoran la sección de vínculos y abren los números.
3. **Al abrir en la ventana, cada fórmula se vuelve a teclear en ese dibujo**, con las mismas reglas que a mano: cada nombre busca la variable
   del mismo nombre. Si la fórmula vale, la medida queda vinculada y toma el valor del dibujo; la ventana dice qué medidas cambiaron de valor
   respecto a la plantilla. Si no vale (falta una variable, o el valor no cabe en la medida), la medida entra con el número de la plantilla y la
   ventana dice cuál y por qué.
4. **Las mismas reglas que a mano.** Si con los valores del dibujo el rack incumple una regla (un medio frente que deja de caber, parrillas que no
   caben), la plantilla se abre con sus números, sin vínculos, y la ventana dice por qué, como un rack nuevo sin variables (ADR-0055).
5. **Una plantilla abre como un rack nuevo**: sus medidas se pueden vincular desde el borrador, tenga vínculos guardados o no. Sus vínculos entran
   como cambios sobre sus números, igual que los de una copia (I-74 Lote 03): el borrador nace «Modificado» si trae alguno, «Duplicar» los
   conserva y «Descartar» vuelve a los números de la plantilla.
6. **La sección de vínculos solo vale en la biblioteca.** Nunca pasa al dibujo: el rack insertado lleva sus vínculos en su sitio de siempre.
7. **Lo que no cambia.** Un vínculo que no se puede resolver al guardar sigue impidiendo guardar. El editor clásico guarda solo números y abre
   solo números (ADR-0052); guardar desde él encima de una plantilla con vínculos la deja sin ellos.

## Consecuencias

- Una variable con el mismo nombre en otro dibujo puede significar otra cosa. La plantilla la usa igual; al abrirla, la ventana enseña los
  valores que cambiaron, para que se note.
- Renombrar una variable después de guardar la plantilla no la cambia: al abrirla se busca el nombre que tenía al guardar.
- Una plantilla guardada antes de este ADR no tiene vínculos y se abre como hoy, con números, pero ya se puede vincular desde el borrador.
- Solo el Selectivo, el único sistema con medidas vinculables.

## Alternativas descartadas

- **Crear en el dibujo la variable que falta.** El Owner eligió número y aviso (CD-L03-03, CD-L03-25).
- **Buscar la variable por su identificador.** Solo coincide en el mismo dibujo, y en otro puede encontrar una que no tiene nada que ver.
- **Llevar los vínculos en el mismo sitio que en el dibujo y subir la versión del archivo.** Una versión anterior dejaría de abrir la plantilla.
