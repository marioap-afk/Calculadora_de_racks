# ADR-0056: Cada fondo, frente, celda o poste del Selectivo guarda su propio vínculo, identificado por su posición

- **Estado:** aceptado (2026-12-12, por el Owner en el chat; literal en [decisiones](../automation/decisions/I-74-L04.md) §5)
- **Fecha:** 2026-12-12
- **Decisores:** Owner del repositorio. Redactado por la sesión de I-74-L04 (Claude).
- **Iniciativa relacionada:** I-74-L04 — `architecture/ampliacion-sistema-parametrico-l04`
  ([contrato](../initiatives/I-74-L04-vinculos-por-elemento.md), [decisiones](../automation/decisions/I-74-L04.md)).
- **Extiende a:** [ADR-0055](0055-propiedades-vinculables-una-fila-validador-unico-e-insercion-acreditada.md),
  [ADR-0034](0034-project-variables-autoridad-drawing-level.md) y
  [ADR-0043](0043-motor-expresiones-parametricas-causas-multiples-y-recuperacion-segura.md). No los reemplaza.

## En pocas palabras

- **Hoy** solo se vinculan medidas de todo el rack. Si el ancho de tarima cambia por celda, no hay dónde guardar el vínculo.
- **Con esta decisión**, cada elemento guarda el suyo: N2 del frente 3 puede usar `=ANCHO_A` y N3 usar `=ANCHO_B` o un número.
- **Lo que notará quien usa RackCad:**
  - Con varias celdas elegidas, escribir `=ANCHO_A` vincula todas a la vez. Cada una queda con su propio vínculo.
  - Un fondo, frente, nivel o poste nuevo nace con número, sin vínculo, aunque copie las medidas del de al lado.
  - Quitar el elemento quita su vínculo.
  - Si las celdas elegidas no tienen lo mismo, el campo dice «Varía».
- **Lo que no cambia:** los racks que no usan variables, el archivo guardado de los que ya las usan, y el editor clásico.

## Decisión

1. **El vínculo lleva el lugar de su elemento**: `medida@fondo`, `medida@separación`, `medida@fondo.frente`, `medida@fondo.frente.nivel` o
   `medida@poste`, contados desde uno como los muestra la ventana. Hay una sola forma de escribir cada lugar; cualquier otra es una propiedad desconocida.
2. **La posición es la identidad del elemento.** Vale porque un rack Selectivo solo agrega y quita fondos, frentes, niveles y postes por el final.
   Si un día se puede insertar o reordenar en medio, esa función deberá mover los vínculos en la misma operación.
3. **Una medida sigue siendo una fila del catálogo** (ADR-0055 §1). La fila dice en qué tipo de elemento vive; de ella salen todos sus lugares.
4. **Quitar el elemento quita su vínculo, y un elemento nuevo nace con número.** Escribir un vínculo nunca crea un elemento. Un rack guardado con un
   vínculo a un elemento que no existe no se abre y dice cuál.
5. **Vacío sigue siendo automático.** Altura manual, largo, claro, profundidad de cabecera, peralte propio y ancho de parrilla se pueden dejar
   vacíos. Un vínculo en ellos debe dar un número mayor que cero: un vínculo nunca significa «automático».
6. **Un campo escribe en todos los lugares que muestra, o en ninguno.** Desvincular deja a cada lugar con el valor que tenía en ese momento.
7. **Ningún cambio pisa un vínculo en silencio.** Escribir un número en el campo lo sustituye, porque es lo que se pidió. Un cambio hecho por otro
   camino que modificaría una medida vinculada se rechaza y dice cuál. Las dos excepciones son los gestos que quitan la medida propia a propósito,
   «Aplicar a todos» del peralte y «Restaurar layout…»: quitan también su vínculo y lo dicen.
8. **El formato guardado no cambia de versión.** Los vínculos con lugar van en el mismo mapa; una versión anterior no los conoce y no abre el rack.

## Alternativas consideradas

- **Un identificador propio para cada elemento.** Aguanta reordenar, que hoy no existe, y cambia el formato guardado de todos los racks.
- **Un vínculo por fondo o por rack que valga para todas sus celdas.** Más corto de guardar, pero el Owner eligió «Cada elemento, su vínculo», y una
  celda distinta no tendría cómo salirse.
- **Guardar el vínculo dentro de cada celda.** Reparte los vínculos por todo el documento; la página Variables y la reparación tendrían que aprender
  a buscarlos en cada sitio.

## Consecuencias

- Activar otra medida por elemento cuesta una fila y su acceso en el borrador.
- Un rack con muchas celdas vinculadas guarda un vínculo por celda; los textos los agrupan («Ancho de tarima (24 celdas)»).
- La longitud de los tramos de «Medio frente» queda fuera: se escriben juntas y deben sumar el ancho del frente.
