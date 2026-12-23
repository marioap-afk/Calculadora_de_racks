# I-88: guía de la Owner Validation

- **Qué se prueba:** la página «Nuevo › Viga». Son doce casos, los VG-01 a VG-12, unos 40 minutos.
- **Quién:** el Owner, en AutoCAD 2025. Los casos 1 a 11, en un dibujo nuevo en pulgadas. El 12, en una **copia** de un dibujo tuyo anterior.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el número del caso y el texto exacto que sale, y sigue con el siguiente.

## 1. Preparación

1. Cierra AutoCAD del todo y ábrelo con un dibujo nuevo en pulgadas (`INSUNITS` = 1).
2. `NETLOAD` y elige `D:\i88-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`. Si pregunta, «Load Once».
3. `RACKCAD`, y en «Nuevo» pulsa «Viga». También la abre la orden `RACKVIGA`.

## 2. Casos

### VG-01. Una viga con un punto

1. En la pestaña «Viga» busca `21x44` y elige W21X44. Escribe `292 3/8` en el largo y pulsa Enter.
2. «Insertar vista…», deja marcadas las tres primeras y «Un punto». «Insertar en el dibujo» y pica un punto.

**Debe verse:** la frontal en ese punto, la planta debajo y la lateral izquierda a la derecha. La página dice «Del dibujo» y la viga se llama «Viga 1». Sale en la
lista de racks de la ventana.

### VG-02. Una viga con dos puntos

1. «Viga nueva». «Insertar vista…», deja solo «Frontal» y elige «Dos puntos».
2. «Insertar en el dibujo» y pica dos puntos en diagonal, de derecha a izquierda.

**Debe verse:** la viga queda entre los dos puntos, sin quedar de cabeza, y el largo de la página es la distancia entre ellos.

### VG-03. Las placas de los extremos

1. En la lista de racks elige «Viga 1» y pulsa «Editar aquí».
2. En «Extremos», cambia el espesor a «Calibre 10»; después elige «Personalizado…» y escribe `5/16`.
3. Cambia el ancho a `6`. Lee el aviso y mira en rojo los barrenos que nombra.
4. Regresa el ancho a `8`. Quita «Los dos iguales», pasa a «Derecho» y elige «Placa de apoyo».

**Debe verse:** el dibujo de la placa y su vista en 3D cambian con cada medida, y sus cotas dicen lo que escribiste. El izquierdo conserva su placa.

### VG-04. Ángulos y despatinado

1. En «Extremos», extremo derecho, elige «Ángulos en el alma».
2. En «Despatinado», extremo derecho, elige W24X55 en «Viga que la recibe» y pulsa «Calcular el recorte».

**Debe verse:** el patín de arriba recortado, con la otra viga en gris al lado, y «Sin avisos: libra a la otra viga».

### VG-05. Atiesadores, cartabones y troqueles

1. En «Atiesadores» agrega uno; pon 3 lugares cada 60 desde el extremo izquierdo, a 60.
2. En «Cartabones» agrega uno y cierra el cartabón con su placa. Lee el aviso: la placa de extremo no alcanza.
3. En «Extremos», izquierdo: alto `28`, altura «Sube sobre la viga» con `0`, y marca «Una fila más, abajo».
4. En «Troqueles» agrega un grupo en el alma y otro en «Los dos patines», ovalado, repetido 4 veces cada 48.

**Debe verse:** el aviso del cartabón se quita con la placa más alta. En «Troqueles», abajo, salen los dos grupos en toda la viga.

### VG-06. Actualizar y un solo «U»

1. «Actualizar».
2. Escribe `U` en AutoCAD. Después `REDO`.

**Debe verse:** «Actualizar» redibuja las tres vistas en su lugar. Un solo `U` las regresa todas como estaban, y `REDO` las pone otra vez.

### VG-07. Una vista más y el BOM

1. Vuelve a abrir «Viga 1» con `RACKEDITAR`, picándola en el dibujo.
2. «Insertar vista…», marca «Lateral derecha» y colócala.
3. Mira la pestaña «BOM», y después el BOM del dibujo en la sección «BOM y lista de racks».

**Debe verse:** la vista nueva, sin cambiar las otras. En el BOM, el perfil con su largo de corte y cada placa, ángulo, atiesador y cartabón con su cantidad; sin peso y
sin tornillos.

### VG-08. Guardar y tomar una plantilla

1. Con «Viga 1» abierta: «Guardar como plantilla…», escribe `Trabe A` y guarda.
2. «Viga nueva». En «Plantilla» elige `Trabe A`, escribe otro largo e inserta su frontal.

**Debe verse:** la nueva sale igual que «Viga 1», con su propio largo. La página dice «Igual que «Trabe A»; la usan 2 vigas del dibujo».

### VG-09. Actualizar la plantilla con sus vigas

1. En la viga que tienes abierta cambia el perfil a W18X35. La página dice que ya no es igual a la plantilla.
2. Pulsa «Actualizar plantilla y su otra viga».
3. `U` en AutoCAD.

**Debe verse:** cambian las dos vigas en el dibujo, cada una con su largo. Un solo `U` regresa las dos, y la página avisa que el dibujo cambió: pulsa «Volver a leer
del dibujo» y la viga abierta regresa también en la página.

### VG-10. Renombrar, eliminar y la lista de plantillas

1. En la ventana abre «Plantillas de dibujo»: abajo sale «Vigas», con `Trabe A`. Púlsala: abre la página «Viga».
2. Renómbrala a `Trabe B` y después elimínala.

**Debe verse:** las vigas quedan como estaban y ya no siguen ninguna.

### VG-11. Copiar, biblioteca y otros perfiles

1. Abre una viga y pulsa «Copiar como nueva»; insértala. La del dibujo no cambia y la copia toma el siguiente nombre.
2. «Guardar en biblioteca…», y ábrela después desde la biblioteca.
3. «Viga nueva» con un HSS y otra con un canal. Mira qué ofrecen «Despatinado» y «Atiesadores» en el HSS.
4. En el canal elige la posición «Alma vertical, abierto atrás» y agrega un troquel en «El patín de arriba».

**Debe verse:** el HSS dice que no se despatina ni lleva atiesadores; el canal sí. El troquel queda en el patín de arriba, también con el canal volteado.

### VG-12. Un dibujo tuyo anterior

1. En una **copia** de un dibujo con racks y plantillas de cabecera, inserta una viga y guarda una plantilla de viga.
2. Revisa «Plantillas de dibujo» y el BOM total.

**Debe verse:** tus plantillas y racks de antes siguen igual; la viga se suma.

## 3. Lo que este lote no hace, a propósito

- La página «Columna», los marcos rígidos y los demás accesorios de la investigación: lotes siguientes.
- Perfiles propios de RackCad: los quitaste del alcance.
- Peso, tornillos y cálculo estructural.
- `RACKRENOMBRAR`, `RACKLAYOUT` y `RACKPROYECTAR` no toman una viga todavía, y lo dicen.

## 4. Tu respuesta

Di qué casos pasaron y cuáles no. Si todo está bien y quieres que entre a RackCad, di «integra»: la integración espera tu orden.
