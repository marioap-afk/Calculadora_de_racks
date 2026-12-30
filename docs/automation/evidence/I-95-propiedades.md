# I-95 · Lo que solo hacía la ventana clásica de Propiedades

Rama `fix/i95-clic-abre-todo`, después de `8c49abf14`. **Estado (2026-12-30):** Plugin y UI compilan en Debug; focales Core 496/496 y UI 154/154, y vecinas de UI 527/527, en un
escritorio aislado. Las suites completas de `7578ab373` dieron un rojo de Core, corregido después sin compilar ni probar (sección 5). Faltan los builds y las dos suites sobre la punta
nueva, la CI y AutoCAD. La ventana clásica, RACKMENU y los bloques sueltos no cambian.

## 1. Inventario

La clásica lee las propiedades sin abrir el diseño. Por eso era la única vía en cinco casos:

| Acción | Mezzanine | Viga | Columna | Marco rígido | Editor que no abre |
|---|---|---|---|---|---|
| Ver propiedades y el contenido de cada vista | Solo clásica | Solo clásica | Solo clásica | Solo clásica | Solo clásica |
| Crear, renombrar, cambiar y eliminar | Solo clásica | Solo clásica | Solo clásica | Solo clásica | Solo clásica |
| Unificar vistas con propiedades distintas | Solo clásica | Solo clásica | Solo clásica | Solo clásica | Solo clásica |
| Decir por qué son de solo lectura | Solo clásica | Solo clásica | Solo clásica | Solo clásica | Solo clásica |
| Escribir sin redibujar el rack | Solo clásica | Solo clásica | Solo clásica | Solo clásica | Solo clásica |

Los seis sistemas con pestaña «Propiedades» ya tenían todo salvo la última fila, que ahí no hace falta para retirar la clásica. Las del proyecto ya están en «Variables».

## 2. Qué se trasladó

Todo lo de la tabla, en **un solo panel** encima de la página, con la misma tabla que usan los editores:

- **Dónde sale.** El botón «Propiedades de «X»…» aparece en la página propia del mezzanine, la viga, la columna o el marco abiertos, y en la página de cualquier rack de la lista que
  no tenga abierto un editor con pestaña.
- **Leer.** Solo ese botón o RACKPROPIEDADES. El clic en el dibujo ni lee ni escribe propiedades.
- **Escribir.** Solo «Actualizar propiedades»: una transacción, un «U», sin redibujar. Usa el mismo borde que «Actualizar».
- **RACKPROPIEDADES.** En esos cuatro sistemas abre el panel. Si el editor no abre, dice el motivo y lee las propiedades en la misma orden.
- **Órdenes internas nuevas:** RACKPROPIEDADESABRIR (solo lee, sin marca de deshacer) y RACKPROPIEDADESAPLICAR.

| Si ocurre esto | Qué hace |
|---|---|
| Otra orden cambió las propiedades desde la lectura | No escribe; conserva el borrador y dice cómo releer |
| AutoCAD ocupado, otro dibujo o error al escribir | No escribe; conserva el borrador |
| Datos ilegibles, de otra versión o tipo desconocido | Solo lectura, con el motivo |
| Cerrar el panel o el dibujo con cambios | Pregunta, o impide cerrar el dibujo, como los demás borradores |
| Se escriben, pero falla la relectura | Dice que se escribieron y por qué no se releyeron; el panel queda en solo lectura, sin borrador, y ofrece «Volver a leer del dibujo» |
| No se pueden leer | Lo dice y remite a la clásica, que sigue ahí |

**Diferencia con la clásica:** ella unifica al momento; el panel lo deja en el borrador hasta «Actualizar propiedades».

**Riesgo heredado, corregido después de `7578ab373`:** si AutoCAD escribía y fallaba la relectura inmediata, el borde respondía que no se escribieron. Ahora separa los dos
resultados, también en la pestaña «Propiedades» de los editores. «Actualizar todo» sigue anulando el conjunto si no puede releer. **Sin compilar ni probar:** las cifras de arriba
son de antes de este cambio.

## 3. Qué falta para retirar la clásica

1. Pasar esta matriz y las suites.
2. Decidir los bloques sueltos y sus metadatos.
3. Cambiar los textos que remiten a RACKMENU: `ProjectVariablesBatch.cs`, `RackCadShortcuts.cs`, `RackSiblingCustomPropertiesGate.cs`, `RackProjectionRemedy.cs` y la página «Variables».

## 4. Matriz de AutoCAD (pendiente, 0 de 16)

P-01 a P-06 se repiten en mezzanine, viga, columna, marco rígido y un rack cuyo editor no abra (un Selectivo vinculado a una variable que falta).

| Caso | Pasos | Se espera |
|---|---|---|
| P-01 | Guardar, clic en el bloque, mirar `DBMOD` | `DBMOD` 0; ni lectura de propiedades ni pasos de Deshacer. El botón está a la vista |
| P-02 | Pulsar el botón | Aparecen las propiedades de ese rack; `DBMOD` sigue en 0 |
| P-03 | Crear una, renombrar otra, cambiar un valor y eliminar otra; «Actualizar propiedades» | Se escriben en todas las vistas; el dibujo del rack no cambia |
| P-04 | Un «U» | Vuelven todas las anteriores de una vez; el panel no se marca hasta ese «U» |
| P-05 | Guardar, cerrar y abrir | Siguen ahí y la clásica muestra lo mismo |
| P-06 | RACKPROPIEDADES y elegir el rack; repetir con el rack ya seleccionado | Una sola orden; el panel queda abierto. Si el editor no abre, la línea de órdenes dice el motivo |
| P-07 | Vistas con propiedades distintas: elegir una, unificar y actualizar | Nada se escribe antes del final; después todas coinciden |
| P-08 | Leer, cambiar con la clásica, y actualizar desde el panel | No escribe; conserva el borrador |
| P-09 | Con cambios: «Cerrar», elegir otro rack, volver, cerrar el dibujo | Pregunta; el borrador sigue; el dibujo no se cierra |
| P-10 | Dos dibujos con el mismo rack; cambiar de dibujo con el borrador abierto | Cada uno conserva el suyo; nunca se escribe en el otro |
| P-11 | Texto a medio escribir en la línea de órdenes y pulsar «Actualizar propiedades»; «Dejar de esperar» | No se escribe; el borrador queda |
| P-12 | Viga con cambios en su página y propiedades escritas desde el panel; luego «Actualizar» de la viga | Quedan el diseño nuevo y las propiedades nuevas |
| P-13 | Rack de una referencia externa, bloque sin identidad y tipo de otra versión | No se escribe; se dice el motivo |
| P-14 | Propiedad vinculada a una variable de texto; cambiar la variable | El panel enseña el texto nuevo |
| P-15 | Selectivo, Dinámico, Push Back, Cantilever, cama y cabecera | Con el editor abierto no hay panel: siguen usando su pestaña |
| P-16 | Panel abierto con la ventana estrecha, a 100 % y 150 %, en claro y oscuro | Botones legibles; la página de abajo se puede usar |

## 5. Suites completas de `7578ab373` y su rojo

Sin filtro, en Debug, en un escritorio aislado:

| Suite | Pasan | Fallan | Omitidas | Tiempo |
|---|---|---|---|---|
| UI | 4959 | 0 | 48 | 17 min 06 s |
| Core | 24329 | 1 | 403 | 13 min 35 s |

**El rojo:** `I81SourceGuardTests.NothingElseOfTheProductUsesTheRenaming`. «Recuperar» (`3219eefd2`) usaba `RackDesignName`, que es de la orden de renombrar.

**La corrección**, sin tocar la guarda ni añadir excepciones:

- `Persistence/RackDesignText.cs` tiene solo lo común: cambiar un texto del diseño y dejar igual todo lo demás. No conoce tipos de rack ni nombres.
- `RackDesignName` conserva dónde está el nombre de cada tipo, qué nombre vale y la comprobación de que se lee de vuelta.
- `RackIdentityRecovery` lee el diseño con el almacén de su tipo, como antes, y ya no usa nada de `Renaming`.

**Regresiones:** la propia guarda de I-81; `RackDesignTextTests` (5); y `ADesignItsStoreCannotReadIsNotMadeARack` (7 tipos). **Nada de esto se ha compilado ni ejecutado.**
Tampoco los dos avisos de `000bc032f` y `7f4dc8f00`, que están debajo en la misma rama.
