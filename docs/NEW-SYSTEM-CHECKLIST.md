# RackCad | Checklist de paridad por sistema

[Matriz por sistema](FEATURE-PARITY.md) · [Arquitectura](CAPABILITIES.md) · [Campos vinculables](paridad/CAMPOS.md)

Sistema __________  ·  Versión o SHA __________  ·  Referencia funcional __________  ·  Fecha __________

Crear una copia por sistema. Para una función transversal, repetir sus filas en cada sistema afectado. Comparar el recorrido del usuario con el editor que mejor resuelve esa tarea. Registrar las diferencias intencionales.

Marcar [x] solo con evidencia del resultado esperado. Para cada casilla abierta indicar «Sin revisar», «Parcial», «Falta», «Diferido» o «No aplica». Justificar los dos últimos. Si falta una parte, enlazar el hallazgo y la entrega prevista. Una prueba de código acredita la lógica. La interacción con el dibujo se valida en AutoCAD sobre una copia.

## Primer caso de prueba | Torre de picking

Usar una torre con dos lados, tres niveles y dos frentes con cortes diferentes. Conservar una copia del DWG y el BOM inicial. Probar tanto una torre nueva como una ya guardada.

| Prueba | Acción del usuario | Resultado que se debe comprobar |
|---|---|---|
| C01–C04 | Pasar de estándar a sin cotas, después al máximo detalle y volver a estándar | Las cotas cambian en el dibujo, sin duplicados ni cambios en las cantidades |
| C05–C07 | Dejar cotas solo en cortes | Se acotan los cortes. Las frontales y las plantas quedan limpias |
| V02 | Abrir Insertar sin confirmar | Identificar todo lo preseleccionado y cuántos bloques se crearán |
| V03 | Dejar únicamente plantas | No se insertan cortes, frontales, tablas ni piezas |
| V04 | Pedir únicamente la planta del nivel 2 | Una sola planta. Registrar si el editor obliga a insertar los tres niveles |
| V05 | Pedir únicamente la frontal B | Una sola frontal. Registrar si también impone A |
| V06 | Pedir un solo corte distinto | Identificar el corte por frente y comprobar qué se dibujó |
| V09–V11 | Insertar una vista adicional y después pedir solo faltantes | Mantener el vínculo y la posición de las existentes, sin duplicarlas |
| V12–V14 | Cancelar, deshacer, rehacer, guardar y reabrir | No quedan inserciones parciales. Verificar identidad, vistas, cotas y BOM |

### Evidencia inicial de Picking

Revisión estática de I-79 L15, a3ef02fbe. No se ejecutó AutoCAD. Esta rama es independiente de la versión de main revisada, aa6b06bf0.

- PickTowerPageView.xaml, líneas 328–355 y 552–574. Se muestran cinco grupos, «Solo las que faltan en el dibujo», un selector de cotas y controles por familia de vistas.
- PickTowerPageViewModel.Tower.cs, líneas 49–53 y 916–919. Los grupos parten activados. La selección agrupa ambas frontales y las plantas de cada nivel. No se encontró selección individual en ese panel. V04–V06 son propuestas de control más fino, pendientes de validar.
- PickTowerDocument.cs, líneas 104, 184 y 233. El detalle estándar es el valor predeterminado y se conserva el valor distinto al guardar. Verificar la salida gráfica en la versión utilizada.
- Si el usuario desmarca un grupo y aun así se inserta, registrar un defecto con los pasos y la versión. Si se inserta lo marcado pero cuesta elegir solo una vista, registrar una mejora de interacción. No cambiar los valores predeterminados sin decidirlo.

## Checklist reutilizable

### Cotas y anotaciones

- [ ] C01 — Reconocer el detalle predeterminado al crear.
- [ ] C02 — Quitar todas las cotas sin borrar entidades a mano.
- [ ] C03 — Elegir el detalle máximo y comprobar qué medidas añade.
- [ ] C04 — Volver a estándar y comprobar que no queden cotas anteriores.
- [ ] C05 — Encender y apagar cotas frontales.
- [ ] C06 — Encender y apagar cotas laterales o de corte.
- [ ] C07 — Encender y apagar cotas de planta.
- [ ] C08 — Comprobar qué controles son globales, por familia o por vista individual.
- [ ] C09 — Revisar unidades, redondeo, textos, nombres, niveles y solapes en casos extremos.
- [ ] C10 — Modificar después de insertar y verificar las vistas ya colocadas y las futuras.
- [ ] C11 — Guardar, reabrir y duplicar conservando los ajustes.
- [ ] C12 — Abrir un dibujo anterior sin campos de cotas y verificar su valor predeterminado.

### Selección e inserción de vistas

- [ ] V01 — Comparar Insertar en el dibujo con Insertar vista en un rack existente.
- [ ] V02 — Identificar las vistas preseleccionadas y la cantidad antes de confirmar.
- [ ] V03 — Desactivar todos los grupos salvo uno y comprobar el resultado.
- [ ] V04 — Elegir una planta concreta por nivel cuando corresponda.
- [ ] V05 — Elegir solo una cara o lado.
- [ ] V06 — Elegir un corte concreto e identificar los frentes equivalentes.
- [ ] V07 — Incluir o excluir tablas y despieces independientemente de la geometría.
- [ ] V08 — No permitir una inserción vacía. Explicar por qué está deshabilitada.
- [ ] V09 — Añadir otra vista sin crear otro rack.
- [ ] V10 — Insertar solo faltantes sin duplicar las existentes.
- [ ] V11 — Comprobar orden, punto, separación, escala y posibilidad de colocar cada vista por separado.
- [ ] V12 — Cancelar antes de colocar y durante la colocación. No dejar residuos.
- [ ] V13 — Deshacer la operación completa y rehacerla.
- [ ] V14 — Guardar y reabrir. Comprobar asociación, posición y cantidades.
- [ ] V15 — Mover o borrar una vista y actualizar el rack sin regenerar vistas descartadas por sorpresa.
- [ ] V16 — Distinguir entre guardar cambios del borrador e insertar vistas nuevas.

### Ventana y edición

- [ ] U01 — Crear y editar en la paleta sin bloquear AutoCAD.
- [ ] U02 — Localizar por nombre, filtro y selección desde el dibujo.
- [ ] U03 — Comparar orden, nombres, ayudas y valores predeterminados con el editor de referencia.
- [ ] U04 — Comprobar estados habilitado, deshabilitado y motivo de bloqueo.
- [ ] U05 — Editar valores globales y excepciones por frente, nivel, fondo y lado.
- [ ] U06 — Restablecer automático o herencia donde corresponda.
- [ ] U07 — Actualizar, descartar y cancelar sin perder cambios ajenos.
- [ ] U08 — Probar Actualizar todo con un borrador inválido y después con todos válidos.
- [ ] U09 — Cambiar de dibujo y volver sin mezclar borradores.
- [ ] U10 — Revisar desplazamiento, foco, teclado y nombres accesibles en paleta estrecha.

### Variables, plantillas y biblioteca

- [ ] P01 — Inventariar los campos editables y distinguir calculados y de solo lectura.
- [ ] P02 — Probar por campo literal, variable, fórmula y desvinculación. Incluir listas y casillas aplicables.
- [ ] P03 — Validar unidades, límites, ciclos, referencias ausentes y mensajes.
- [ ] P04 — Cambiar una variable y revisar vista previa, dibujo, cálculos y BOM.
- [ ] P05 — Exportar e importar variables con sus dependencias y conflictos.
- [ ] P06 — Crear, guardar y aplicar una plantilla de configuración.
- [ ] P07 — Editar una plantilla y comprobar qué ocurre con excepciones locales.
- [ ] P08 — Guardar un diseño en biblioteca y abrirlo como borrador.
- [ ] P09 — Duplicar y verificar independencia de identidad y referencias compartidas.
- [ ] P10 — Comprobar que guardar y reabrir conserva expresiones y valores calculados.

### Materiales y BOM

- [ ] M01 — Reutilizar catálogos, perfiles, bloques y componentes comunes donde apliquen.
- [ ] M02 — Elegir piezas nuevas o recicladas según las reglas vigentes del sistema.
- [ ] M03 — Probar una combinación de piezas nuevas y recicladas y conservar la clasificación al duplicar.
- [ ] M04 — Verificar dimensiones, perfiles, cantidades y procedencia por pieza.
- [ ] M05 — Probar partidas personalizadas y calculadas.
- [ ] M06 — Comparar el BOM individual con el consolidado y el detalle por rack.
- [ ] M07 — Verificar que copias multiplica una sola vez y que varias vistas no multiplican materiales.
- [ ] M08 — Separar partidas materialmente distintas aunque midan lo mismo.
- [ ] M09 — Probar exportación individual y consolidada con filtros, cantidades numéricas y tabla dinámica donde corresponda.
- [ ] M10 — Cambiar cotas y vistas sin alterar el BOM físico.

### Comandos, persistencia y herramientas

- [ ] T01 — Verificar RACKLISTA y el nombre visible del sistema.
- [ ] T02 — Probar RACKEDITAR y Propiedades en cada vista compatible.
- [ ] T03 — Duplicar con RACKDUPLICAR y comprobar identidad y numeración.
- [ ] T04 — Probar RACKRENOMBRAR junto con otros sistemas y deshacer.
- [ ] T05 — Revisar RACKLAYOUT y herramientas de almacén aplicables.
- [ ] T06 — Comprobar parámetros calculados y resumen del proyecto.
- [ ] T07 — Revisar protecciones de Rendimiento y Aligerar con bloques compartidos.
- [ ] T08 — Comprobar lectura de dibujos antiguos, guardado y recuperación de datos desconocidos.
- [ ] T09 — Registrar compatibilidad con RAM Elements si aplica y delimitar el alcance validado.
- [ ] T10 — Actualizar ayuda, atajos y mensajes visibles.

### Cierre de la revisión

- [ ] Q01 — Comparar con al menos un sistema de referencia y registrar diferencias intencionales.
- [ ] Q02 — Añadir pruebas de regresión de lógica y de interfaz para los defectos corregidos.
- [ ] Q03 — Confirmar en AutoCAD las operaciones gráficas y guardar evidencia de la versión probada.
- [ ] Q04 — Asignar un ID a cada omisión relevante y dejar por escrito los diferidos.
- [ ] Q05 — Actualizar la matriz de sistemas cuando se agregue una nueva capacidad transversal.

### Controles de arquitectura

Fuentes y alcance en [CAPABILITIES.md, sección 7](CAPABILITIES.md). Son criterios de revisión propuestos para cada cambio.

- [ ] X01 — Todo `Kind` conocido aparece en `ProjectPopulation.SystemOrder`, o el descriptor declara que el resumen no lo cubre. Un rack de un sistema vigente nunca se clasifica `KindUnknown`
- [ ] X02 — Un hueco nuevo de `RackProjectDocument` actualiza **todas** las listas literales de huecos JSON, incluida la de un fichero de Push Back
- [ ] X03 — `RACKEDITAR` sobre un sistema con página en la ventana RackCad abre la ventana, o el mensaje dirige a `RACKPROPIEDADES`. No abre Legacy sin avisarlo
- [ ] X04 — Toda enumeración `RackSystemKind` lleva **número explícito**. Dos ramas en paralelo no pueden fijar la misma cuenta
- [ ] X05 — Una sola fuente de nombre visible por `Kind`; lista, BOM, biblioteca, nombre lógico y variables coinciden o difieren por decisión escrita
- [ ] X06 — Prueba de paridad de registros: `IsKnownKind` = claves de `KindHandlerRegistry` = descriptores con `Kind` embebido. Larguero es la única excepción declarada
- [ ] X07 — «Actualizar todo» incluye todo sistema con página editable, o la página lo dice
- [ ] X08 — `RACKPROYECTAR` y las vistas hermanas dan un motivo propio para un sistema sin sesión de proyección, no el genérico `UnexposedKindSession`
- [ ] X09 — `OutputBlockedReason(embed, catalog, projectVariables)` evalúa el diseño efectivo en todo sistema con variables
- [ ] X10 — Al copiar (`RACKDUPLICAR`), el nombre nuevo queda en sobre **y** diseño, o se documenta que el diseño no guarda nombre
- [ ] X11 — Push Back de dos sentidos: un solo predicado de dominio. `HasSideB` (frente activo en B) se usa solo donde esa diferencia importa
- [ ] X12 — Los literales de cardinalidad («seis sistemas», `Length == 8`) en pruebas y comentarios se derivan del registro o se listan en la guía de sistema nuevo
- [ ] X13 — La tabla de archivos calientes de WORKFLOW §7 incluye los ficheros que toca **todo** sistema nuevo (§4: 38 ficheros comunes)
- [ ] X14 — Un sistema del arquetipo B declara qué no soporta (variables, partidas, cotas, plantillas, proyección) en su contrato §2 «Fuera» **y** en el descriptor

## Registro de resultados

| Código | Sistema | Estado | Resultado y diferencia | Evidencia y versión | Hallazgo o decisión |
|---|---|---|---|---|---|
| | | | | | |

Se puede cerrar una entrega parcial con omisiones explícitas. Una casilla sin probar queda abierta.
