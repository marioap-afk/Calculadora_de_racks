# I-95 · Que todo lo editable se abra con el clic

Rama `fix/i95-clic-abre-todo`, sobre `44a2a0135`. Compila y pasan sus focales (2026-12-30; cifras en [I-95-propiedades.md](I-95-propiedades.md)). Las suites completas de `7578ab373` dieron un rojo
de Core, corregido sin compilar ni probar ([sección 5](I-95-propiedades.md)). Faltan los builds y las dos suites sobre la punta nueva, la CI y AutoCAD.

## 1. Qué cambia

| Caso | Antes | Ahora |
|---|---|---|
| Push Back con la mitad de un lado B que no usa | La puerta lo negaba y mandaba a RACKEDITAR | Abre y lo avisa. Con un solo sentido, «Actualizar» quita esa mitad y antes pregunta. Con el lado B en uso la conserva. «Descartar» la devuelve |
| Bloque antiguo sin ID | El clic no decía cómo seguir | El clic sigue sin cambiar nada y ofrece «Recuperar». Solo ese botón escribe, por la orden interna RACKIDENTIDADRECUPERAR |
| Vista que el diseño ya no tiene | RACKPROYECTAR pedía «Actualizar», pero el botón estaba apagado sin cambios | «Actualizar» queda encendido y pregunta antes de quitarla |
| Deshacer el «Actualizar» que igualó las vistas | El clic en otra vista no leía nada | El editor lo avisa y el clic lee esa vista. Con cambios sin escribir no se reemplaza el borrador |

«Actualizar todo» pide confirmación por los mismos motivos que cada editor.

## 2. Contra el clásico

- **Push Back.** El clásico abre ese rack y, al escribirlo con un solo sentido, quita la mitad sin decirlo. La ventana escribe lo mismo, pero antes pregunta.
- **Bloque sin ID.** El clásico le da un ID nuevo, sin decirlo, al redibujarlo. «Recuperar» no toca el dibujo, el nombre, el diseño ni los datos que esta versión no conoce.
- **Regenerar.** El clásico siempre deja «Actualizar». La ventana lo enciende sin cambios solo cuando hay algo que corregir.

## 3. Casos ambiguos: se identifican, no se deciden

| Caso | Qué hace |
|---|---|
| Varios bloques sin ID que parecen vistas del mismo rack | Los cuenta y pregunta. Recupera solo el elegido, como rack aparte. **Nunca los une** |
| El diseño del bloque nombra un rack que sí está en el dibujo | Lo dice y pregunta. No lo une a ese rack |
| Datos ilegibles, de otra versión o de una referencia externa | No escribe y dice el motivo |
| El bloque sin ID es anónimo (nombre puesto por AutoCAD) | «Recuperar» no escribe y dice ese motivo; antes decía que ya no estaba en el dibujo. Añadido después de `7578ab373`, sin compilar ni probar |
| Todas las vistas del rack sobran según su diseño | No ofrece «Actualizar»: el remedio es insertar otra vista |
| No se sabe con certeza qué vistas hay | No avisa de vistas sobrantes |
| Deshacer con cambios sin escribir | La puerta sigue negando la escritura si las vistas difieren. Hay que releer, y eso descarta los cambios |
| Dinámico antiguo no admitido por RACKPROYECTAR | El texto existe, pero ningún código produce ese caso. No se tocó |

## 4. Variables y Propiedades: ventana clásica contra página nueva

Por lectura del código. No se retiró ninguna orden ni botón.

| Función | Clásica | Página nueva |
|---|---|---|
| Variables: crear, renombrar, cambiar, eliminar, desvincular todos y eliminar | Sí; solo escribe longitudes | Sí, en todos los tipos, con borrador |
| Variables: reparar vínculos rotos | Sí | Sí, con confirmación |
| Variables: importar, exportar, comprobar, conflictos | No | Sí |
| Propiedades del proyecto | Sí | Sí |
| Propiedades de un rack de los seis sistemas con pestaña | Sí | Sí, también antes de insertarlo |
| Unificar propiedades distintas entre vistas | Sí, escribe al momento | Sí, en el borrador |
| Propiedades de mezzanine, viga, columna y marco rígido | Sí | Sí, en un panel sobre la página ([I-95-propiedades.md](I-95-propiedades.md)) |
| Propiedades de un rack cuyo editor no abre (por ejemplo, un vínculo a una variable que falta) | Sí: no necesita abrir el diseño | Sí, en el mismo panel |
| Escribir solo las propiedades | Sí | Sí en ese panel; en los editores con pestaña, «Actualizar» también redibuja el rack |

**Variables:** no se encontró nada que solo haga la clásica. **Propiedades:** lo que faltaba se trasladó en una segunda entrega (I-95-propiedades.md). Quedan textos que
remiten a RACKMENU: `ProjectVariablesBatch.cs`, `RackCadShortcuts.cs`, `RackSiblingCustomPropertiesGate.cs`, `RackProjectionRemedy.cs` y la página «Variables».

## 5. Falta comprobar en AutoCAD

- Un clic en un bloque sin ID no marca el dibujo como modificado ni añade pasos de Deshacer.
- «Recuperar» es un solo paso de Deshacer, y después se abre el editor.
- Deshacer el «Actualizar» que igualó las vistas, y hacer clic en cada una.
- RACKPROYECTAR toma el rack después de quitar la vista sobrante.
- Un Push Back real con la mitad guardada: abrir, cancelar, activar el lado B y escribir.
