# ADR-0065: Variables de texto y propiedades personalizadas que las siguen

- **Estado:** aceptado (2026-12-16, por delegación del Owner: decisión 14 de «Acepto todo», en las [decisiones del Lote 15](../automation/decisions/I-74-L15.md) §5.
  El Owner puede corregirlo)
- **Fecha:** 2026-12-16
- **Decisores:** Owner del repositorio (que haya variables de texto para «Propiedades», decisión 4 de la misma lista); la sesión de I-74-L19 (Claude),
  la forma.
- **Iniciativa relacionada:** I-74-L19 — `architecture/ampliacion-sistema-parametrico-l19`
  ([contrato](../initiatives/I-74-L19-textos-de-propiedades.md), [decisiones](../automation/decisions/I-74-L19.md)).
- **Complementa a:** [ADR-0039](0039-custom-properties-persistencia-autoridad.md) (propiedades personalizadas), ADR-0034 (registro de variables) y
  ADR-0059 (variables de lista). No reemplaza a ninguno.

## En pocas palabras

- **Hoy** el nombre del cliente, la obra o la ubicación se escriben a mano en las «Propiedades» de cada rack y del proyecto.
- **Con esta decisión** hay variables de **texto**. Una propiedad puede seguir una: su valor es el texto de la variable, y al cambiarla cambian todas
  las propiedades que la siguen, sin redibujar ningún rack.

## Contexto

- El valor de una propiedad es siempre un texto literal (ADR-0039 §1), y lo leen el BOM, el Excel y la ventana clásica.
- Una propiedad no está en el diseño del rack. Está en el sobre de cada una de sus vistas, en los seis sistemas, y en un registro propio del proyecto.
- ADR-0039 §3 hace independientes las propiedades del proyecto y el registro de variables: uno dañado no bloquea al otro.

## Decisión

1. **Un tipo de variable más, «Texto».** Se escribe tal cual: un texto que empieza por «=» es ese texto, no una fórmula. No está vacío y cumple las
   reglas del valor de una propiedad (hasta 1000 caracteres). No entra en ninguna fórmula ni se vincula a ningún campo del rack.
2. **La propiedad guarda el vínculo y el texto.** Cada propiedad tiene un miembro opcional, `VariableId`, y su `Value` sigue siendo el texto de ahora.
   Quien no conoce el vínculo lee la misma propiedad. Es un miembro informativo: una colección con algún vínculo se escribe con la versión `1.1`, y una
   sin vínculos, como hasta hoy, byte por byte. La versión no baja: una colección que tuvo vínculos sigue en `1.1` aunque ya no le quede ninguno.
3. **Mientras sigue a una variable, el valor no se escribe a mano.** Ni en la ventana RackCad ni en la clásica. Al quitar el vínculo se queda el texto.
4. **Cambiar el texto escribe las propiedades en la misma orden**, con un solo «U»: las de cada vista de cada rack, de los seis sistemas, y las del
   proyecto. Solo cambia el dato; no se redibuja nada. Antes de escribir se comprueba que las propiedades son las que se leyeron. Cada vista que se
   escribe queda con el texto de **todas** sus variables, también el de otra que hubiera quedado atrasado.
5. **Una variable que alguna propiedad sigue no se elimina sin más.** «Desvincular todos y eliminar…» conserva el texto en cada una.
6. **Un vínculo a una variable que no está conserva su texto y lo dice** (un rack traído de otro dibujo). No se inventa otro valor.
7. **La independencia de ADR-0039 se mantiene, con una sola puerta.** Las propiedades no leen el registro: quien escribe les da los textos. Con un
   registro que no se puede leer, los vínculos y sus textos se quedan como están y lo demás se escribe. Una colección de un rack que esta versión no puede
   escribir y que nombra la variable detiene **solo** el cambio de esa variable, y lo dice con el nombre del rack. Lo mismo hacen un rack de un tipo que
   esta versión no conoce (ADR-0039 §7) y las propiedades del proyecto de una versión posterior.
8. **Los racks de una referencia externa no cuentan.** Sus propiedades son de otro dibujo (ADR-0039 §8): ni siguen a estas variables ni se escriben.
9. **El editor clásico no gana funciones** (ADR-0052): muestra una variable de texto y no la cambia ni la elimina.

## Alternativas consideradas

| Alternativa | Por qué no |
|---|---|
| Escribir `=CLIENTE` en el valor de la propiedad | Una propiedad puede decir «=…» hoy, y cada lector (BOM, Excel, versiones anteriores) tendría que resolverla |
| Guardar solo el vínculo, sin el texto | El BOM y las versiones anteriores leerían una propiedad vacía |
| Vincular también el nombre del rack | El nombre identifica al rack: el Owner pidió que siga a mano |

## Consecuencias

- Un registro con una variable de texto no lo lee una versión anterior de RackCad, como ya pasa con cada tipo de variable nuevo (ADR-0059).
- Un rack traído de otro dibujo con el mismo identificador de variable y otro texto muestra el de este dibujo y queda «Modificado», hasta «Actualizar».
- Una propiedad **del proyecto** con un texto atrasado muestra el de su variable y «Actualizar» lo escribe, pero no es un borrador: la página «Variables» se
  puede volver a leer y no hay nada que descartar.
