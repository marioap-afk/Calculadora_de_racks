# I-74 Lote 19: guía de la Owner Validation

- **Candidato:** `82ea87d05c66314f07ab7460eb6153601062381a`.
- **Qué se prueba:** que hay variables de **texto** (el cliente, la obra) y que las «Propiedades» de un rack y las del proyecto las siguen: se cambia la
  variable una vez y cambian todas, sin redibujar nada. Son cinco casos.
- **Quién:** el Owner, en AutoCAD 2025, en una sola sesión y con un solo DLL. Basta un dibujo nuevo.
- **Orden:** haz los casos en este orden. Cada uno usa lo que dejó el anterior.
- **Si algo falla:** anota el caso y el texto exacto que sale, y sigue con el siguiente.
- **Sin recorrer:** nadie ha abierto este lote en AutoCAD. Los textos entre «» son los del Candidato.

## 1. Preparación

1. Abre AutoCAD con un dibujo nuevo en pulgadas (`INSUNITS` = 1). `NETLOAD` › `D:\i74-l19-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`; si
   pregunta, «Load Once». Si ya tenías cargado otro DLL de RackCad, cierra antes AutoCAD del todo.
   Su SHA-256 es `5A1B41FB8754CA4191873CA32EAA8ED4586AE53775AA34FD80E5DC66C59549AD`; si no coincide, el DLL no es el de este Candidato.
2. Escribe `RACKCAD`: se abre la ventana.

Los gestos que se repiten son los del §1 de la [guía del Lote 15](I-74-L15-ov-guide.md).

## 2. Casos

### OV-01. Una variable de texto
1. «Variables» › «Nueva variable de texto». Nombre `CLIENTE`, texto `Acme Norte`. Otra: `OBRA`, texto `=Nave 3`. «Actualizar».

Debe verse: las dos en la lista, con su texto tal cual. El de `OBRA` empieza por «=» y no es una fórmula.
Está mal si: pide un número, o dice que la fórmula no es válida.

### OV-02. Las propiedades la siguen
1. **Nuevo rack** `S` y **Nuevo Dinámico** `D`. En la pestaña «Propiedades» de cada uno: «Nueva propiedad», nombre `Cliente`; debajo del valor, en la lista
   «Variable», elige `CLIENTE`. **Insertar todas** en cada uno. **Cerrar**.
2. «Nuevo» › «Cama» `C`, con la misma propiedad, e insértala. **Cerrar**.
3. «Variables» › «Propiedades del proyecto»: una propiedad `Cliente` con la variable `CLIENTE`. «Actualizar».

Debe verse: al elegir la variable, el valor pasa a `Acme Norte` y no se escribe a mano.
Está mal si: la lista «Variable» no sale, o el valor se puede escribir.

### OV-03. Cambiarla una vez
1. «Variables»: cambia `CLIENTE` a `Acme Sur`. «Actualizar». Lee el mensaje.
2. **Abrir** `S`, `D` y `C`, y mira su pestaña «Propiedades». Mira también «Propiedades del proyecto».
3. En AutoCAD, `U` una vez. «Variables» › «Volver a leer del dibujo».

Debe verse: el mensaje nombra los tres racks; los tres y el proyecto dicen `Acme Sur`, y ningún dibujo cambia. En el 3 vuelve `Acme Norte`.
Está mal si: alguno se queda con el texto anterior.

### OV-04. «Actualizar todo» con una cama abierta
1. **Abrir** `C`, cambia una medida y no la escribas. «Variables»: cambia `CLIENTE` a `Acme Este`. Pulsa «Actualizar todo».
2. **Abrir** `C` otra vez y mira «Propiedades».

Debe verse: se escriben las dos cosas, y la cama dice `Acme Este`.
Está mal si: la cama vuelve al texto anterior. Es lo que encontró la revisión.

### OV-05. Eliminarla
1. «Variables»: elige `CLIENTE`. Mira que «Eliminar» no se ofrece, y quién la usa.
2. «Desvincular todos y eliminar…» y confirma. «Actualizar». **Abrir** `S` y mira «Propiedades».

Debe verse: la propiedad conserva `Acme Este` y ya se puede escribir a mano.
Está mal si: la propiedad queda vacía.

## 3. Lo que ya se sabe

- El nombre del rack sigue a mano.
- Un texto no entra en fórmulas ni se puede unir con otro («CLIENTE - OBRA»).
- La ventana clásica muestra las variables de texto y no las cambia.
- Un «Nuevo» de Cantiléver, cama o cabecera ofrece los textos que la ventana ya leyó en ese dibujo. Si no salen, abre antes la página «Variables».

## 4. Lo que lo respalda

Las pruebas automáticas de Domain y Application y de la interfaz, en el CI de este Candidato (ejecución 49776707482), y la revisión independiente: un hallazgo
mayor y nueve menores, todos respondidos ([decisiones](../decisions/I-74-L19.md) §4). Los casos no se han recorrido en AutoCAD. El DLL se compiló de una copia
limpia del Candidato.

## 5. Resultado

Escribe en el chat «OV del Lote 19: pass» o, si algo falló, el caso y lo que salió.
