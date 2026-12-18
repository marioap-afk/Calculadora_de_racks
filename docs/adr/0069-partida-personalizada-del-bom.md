# ADR-0069: Una partida del BOM puede ser una pieza personalizada: una descripción libre

- **Estado:** aceptado (2026-12-17, por delegación del Owner: decisión 14 de «Acepto todo», en las [decisiones del Lote 15 de I-74](../automation/decisions/I-74-L15.md) §5.
  El Owner puede corregirlo)
- **Fecha:** 2026-12-17
- **Decisores:** Owner del repositorio (la necesidad y la regla: «debería dejarme ingresar elementos que no existen… simplemente será una descripción para el
  bom»); la sesión de I-77-L03 (Claude), la forma.
- **Iniciativa relacionada:** I-77-L03 — `feature/i77-l03-partida-personalizada`
  ([contrato](../initiatives/I-77-L03-partida-personalizada.md), [decisiones](../automation/decisions/I-77-L03.md)).
- **Modifica a:** [ADR-0063](0063-partidas-calculadas-del-bom.md) §2 y su respuesta P-2 («Solo una pieza del catálogo»). Lo demás de ADR-0063 sigue igual.
  No reemplaza a ninguno.

## En pocas palabras

- **Hoy** una partida del BOM es una pieza del catálogo. Una pieza que se fabrica una sola vez para un cliente no está, y no tiene caso darla de alta.
- **Con esta decisión** la lista de piezas de una partida empieza con «Personalizada · escribe la descripción…». Al elegirla aparece debajo un campo
  «Descripción», de texto libre. La cantidad sigue siendo una fórmula, como en cualquier partida.
- **Lo que notará quien usa RackCad:** el BOM trae un renglón de categoría «Personalizada» con esa descripción y su cantidad, marcado como calculado. Los
  dibujos no cambian.

## Contexto

- ADR-0063 P-2 preguntó si una partida podía ser un texto libre; el Owner contestó que no, «para que el BOM consolide por id».
- El 2026-12-17, al ver las partidas, el Owner: «a veces un cliente pide un elemento de seguridad super especial, que no hemos fabricado nunca y seguramente
  no se volverá a fabricar nunca, entonces no tiene caso añadirlo a rackcad, es uno por frente… debería dejarme ingresar elementos que no existen, no solo
  una lista, simplemente será una descripción para el bom entonces no tiene caso que exista muchas validaciones respecto al nombre».
- El BOM junta los renglones por categoría, perfil (el id de la pieza) y longitud. Una pieza sin id del catálogo necesita otro perfil para no juntarse con
  otra distinta.

## Decisión

1. **La opción.** La lista de piezas de cada partida empieza con «Personalizada · escribe la descripción…». Elegirla enseña debajo el campo «Descripción».
   Elegir después una pieza del catálogo deja la partida como antes.
2. **La única regla del nombre:** no puede quedar vacío. Los espacios, tabuladores y saltos de línea seguidos cuentan como un espacio, y se quitan los de los
   extremos. Cualquier carácter vale. El campo admite hasta 250 caracteres.
3. **En el BOM** la partida es un renglón de categoría «Personalizada». Su perfil es la descripción en mayúsculas, y su descripción, la que se escribió. Así
   la misma pieza escrita con otras mayúsculas o espacios, en otra partida o en otro rack, es un solo renglón del total; dos descripciones distintas nunca
   se juntan.
4. **Lo demás es como cualquier partida:** la cantidad es una fórmula (variables, medidas del rack y condiciones), redondeada hacia arriba; la longitud es
   opcional; el BOM y el Excel la marcan como calculada; viaja con el rack al copiarlo, duplicarlo y a la biblioteca, donde la descripción no depende del
   catálogo.
5. **Cómo se guarda.** La partida guarda su descripción en un campo nuevo y ninguna pieza. Una partida del catálogo se guarda exactamente como antes.
6. **Lo que no cambia.** El editor clásico no gana partidas (ADR-0052). No hay precio, peso, unidad ni categoría elegible.

## Consecuencias

- Una versión anterior que ya tiene partidas (las de I-77 e I-77-L02, aún sin integrar; main no tiene ninguna) trata distinto el campo nuevo:
  - un Selectivo, o un rack de una sola vista: abre el rack, conserva la partida sin tocarla y no la cuenta; su BOM dice que a esa partida le falta la
    pieza;
  - un Dinámico, un Push Back o un Cantiléver con varias vistas: no reconoce el campo al comparar las vistas, así que no abre el rack en la ventana, no da
    su BOM y dice que no pudo comprobar sus vistas.

  En los dos casos es visible y el dibujo no cambia, nunca un cero en silencio (ADR-0063 §5). Un dibujo con partidas personalizadas se abre con esta
  versión o una posterior.
- El total junta las personalizadas solo por su texto: «Protector especial» y «Protector especial tipo X» son dos renglones.
- El perfil de una personalizada no es un id del catálogo: nada busca en el catálogo con él.

## Alternativas descartadas

- **Dar de alta la pieza en el catálogo.** Es lo que el Owner quiere evitar para una pieza de una sola vez.
- **Dejar el perfil vacío.** El BOM juntaría en un renglón todas las personalizadas, sin importar su descripción; separarlas exigía cambiar cómo se junta
  todo el BOM.
- **Validar el nombre** (longitud mínima, caracteres, que no repita uno del catálogo). El Owner: «no tiene caso que exista muchas validaciones».
