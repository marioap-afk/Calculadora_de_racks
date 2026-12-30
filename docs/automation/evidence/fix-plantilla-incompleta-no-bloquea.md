# Evidencia — una plantilla que no se lee no bloquea las demás del dibujo

Fecha: 2026-12-28. Workflow V2, arreglo puntual (WORKFLOW §2, caso b), sin iniciativa ni commit de reclamo. La escribe la sesión que hizo
el arreglo.

- **Unidad:** `fix-plantilla-incompleta-no-bloquea`. **Claim-Id:** no tiene.
- **Base:** `main` `3a401de9a`. **Rama:** `fix/plantilla-incompleta-no-bloquea`, local, sin publicar.
- **Se entrega en** `fix/cambios-datos-dibujo-y-copias`, con otros arreglos, sobre `main` `8a95e885c`. Los SHA de este documento son los
  locales, anteriores a ese cambio de base.
- **Origen:** H264 del registro del Owner.

## 1. Qué pasaba

Con una sola plantilla incompleta, de una versión más nueva o con un dato de otro tipo, `DrawingTemplatesRegister.Parse` daba por ilegible
todo el registro. En un dibujo con cinco plantillas buenas, una de cada clase, y una mala, se perdían las cinco: no se listaban, no se
ofrecían en los editores y no se podía guardar ninguna.

## 2. Qué entra

- **Lectura:** cada plantilla se lee por separado. La que no se lee se nombra con su motivo; las demás quedan disponibles.
- **Aviso:** sale en la página «Plantillas de dibujo» y al leer las plantillas de las páginas Viga, Columna y Marco.
- **Guardar:** toda escritura del registro devuelve la plantilla mala con el texto y los vínculos que tenía.
- **Identificador reservado:** la copia que lleva un rack no ocupa el lugar de la plantilla mala, y guardar otra con su identificador se
  rechaza con aviso.
- **Variables:** no se elimina una variable que siga una plantilla que no se lee. Si cambia, se avisa que esa no toma el valor nuevo.

**Sigue ilegible y protegido, como antes:** el JSON dañado, un registro de una versión más nueva, una lista que no es lista, los vínculos
que no se pueden leer y dos plantillas con el mismo identificador (H147), se lean las dos, una o ninguna. Se aíslan solo los tipos de
error que el registro ya trataba como datos ilegibles; cualquier otro fallo sigue saliendo como antes. Los marcos de la versión de prueba se siguen omitiendo sin aviso (I-88).

El formato guardado no cambia. Una versión anterior de RackCad sigue sin leer un registro con una plantilla mala.

**Pruebas que cambian de resultado.** Cuatro fijaban que una entrada mala volvía ilegible el registro: un caso de
`Register_WhatCannotBeReadIsNeverWrittenOver` y el final de las pruebas del registro de Viga, Columna y Marco. Ahora comprueban lo que
protegían: la plantilla se avisa y nunca se sobrescribe. Las tres de versión 9.0 exigen además el motivo (`UnreadText`) al rechazar.
Arquitectura consideró el cambio compatible con ADR-0061 y ADR-0066.

## 3. Evidencia previa al commit

Con el árbol **sucio**, sobre `3a401de9a` más estos cambios. Orienta, pero **no acredita ningún SHA** (AGENTS.md, «Reutilización de
evidencia»).

- **RED**, `DrawingTemplatesUnreadEntryTests` sin el arreglo: 14 seleccionadas, 8 fallan, 6 pasan. Siete eran de lectura y una de guardar y
  eliminar las demás. El caso de Marcos usaba entonces un marco sin versión, que es de la versión de prueba y no debe avisarse; después del
  RED se cambió por uno de versión 9.0, y ese caso no se corrió sin el arreglo.
- La prueba de variables (`Follow_OneThatIsNotReadKeepsItsLinksAndItsVariables`) se escribió con el arreglo ya puesto: no tiene RED.
- **GREEN**, Core, filtro `Template|SteelBeam|SteelColumn|SteelFrame|Mezzanine` sin Legacy: 1031 correctas, 0 fallos, 0 omitidas. Incluye
  el recorrido normal: guardar y eliminar otras plantillas, y el mismo texto cuando todas se leen.
- **UI**, solo las páginas de plantillas: `TemplatesPageTests|TemplateVariablesPageTests`, 67 correctas, 0 fallos, 0 omitidas.
- **Build Debug** de Plugin, que incluye UI: 0 errores, 0 advertencias.

**Segunda parte, identificadores repetidos entre dos plantillas que no se leen.** Con el árbol sucio sobre `08c41a27a`, que en ese caso
dejaba el registro legible:

- **RED:** los 6 casos de `TwoThatAreNotReadWithOneIdBlockTheRegister` fallan. Las tres pruebas de versión 9.0 ya pasaban, porque el
  motivo existía desde `08c41a27a`; para comprobar que lo exigen se quitó temporalmente el rechazo de cada puerta, y las tres fallaron.
- **GREEN**, Core, filtro `Template|SteelBeamDoor|SteelColumnDoor|SteelFrameDoor` sin Legacy: 518 correctas, 0 fallos, 0 omitidas.

**Tercera parte, la copia de un rack como origen de un mezzanine.** Caso anterior a H264, señalado en la revisión de `91daedcf1`:
`MezzanineSources.OfDrawing` ofrecía la copia de un rack aunque su identificador fuera el de una plantilla que no se lee. Ahora no la
ofrece, con el mismo criterio que los demás selectores (`IsUnread`). El rack conserva su copia, su frente se sigue ofreciendo como frente
y el registro no cambia. Con el árbol sucio sobre `91daedcf1`:

- **RED**, `DrawingTemplatesUnreadEntryTests` sin el arreglo: 23 seleccionadas, 2 fallan, 21 pasan. Fallan los dos casos de
  `AMezzanineIsNotOfferedTheCopyOfARack` (Sistemas y Cabeceras), porque se ofrecía la copia.
- **GREEN**, Core, filtro `Template|SteelBeam|SteelColumn|SteelFrame|Mezzanine` sin Legacy, en dos partes sin pruebas comunes: 808 y 232
  correctas, 1040 en total, 0 fallos, 0 omitidas.
- **Límites conocidos:** un mezzanine que ya seguía a esa plantilla conserva sus niveles, pero la página dice que su origen ya no está en
  el dibujo, y no es exacto: sigue ahí, sin poder leerse. Si el registro completo no se puede leer, las copias de los racks se siguen
  ofreciendo, como antes, y un mezzanine ya vinculado **sigue la copia**: toma sus niveles sin avisar de dónde vienen. El dibujo no cambia
  hasta «Actualizar». Abrir un mezzanine vinculado en estos dos casos no tiene prueba propia; se leyó en el código.

**Sobre commits limpios, tampoco Candidatos.** Las mismas 1040 de Core pasaron en `3485da4b0`, último commit del arreglo. Las focales de la
unión con los demás arreglos pasaron en `1c090f451`: 5375 de Core y 253 de interfaz, 0 fallos, 0 omitidas. Esos SHA son anteriores a las
notas de §5 y al cambio de base: **no acreditan el Candidato**.

## 4. Validación exacta: pendiente

Sobre el SHA que se declare Candidato, con el árbol limpio y con turno de máquina: Core Full, UI Full, builds, CI de la rama, cobertura y
Owner Validation. No se ejecutó ninguna suite completa.

**Para la Owner Validation:** abrir un dibujo cuyo registro tenga una plantilla dañada, preparado para la prueba; comprobar el aviso y las
demás plantillas; guardar otra, reabrir y ver que el aviso sigue. En un dibujo normal no debe cambiar nada.

## 5. Notas en los ADR, aplicadas

El Owner aprobó tres notas el 2026-12-29 y están en la sección «Notas posteriores» de cada registro, en esta misma rama. El texto vigente
es el del ADR; aquí no se repite. Los tres registros siguen aceptados.

| ADR | Qué precisa la nota |
|---|---|
| [ADR-0061](../../adr/0061-plantillas-de-dibujo-copia-por-rack-y-enlace-por-id.md) | Una plantilla que no se lee no impide usar las demás. Su identificador queda reservado **si se puede leer**; con el registro completo ilegible no hay reserva |
| [ADR-0066](../../adr/0066-variables-en-las-plantillas-de-dibujo.md) | Sus vínculos se conservan con ella. Es una excepción declarada al punto 5 |
| [ADR-0077](../../adr/0077-el-mezzanine-es-racks.md) | Si el origen de un mezzanine no se puede leer, conserva los niveles que tenía. Con el registro completo ilegible, el origen puede ser la copia de un rack |

La primera redacción, de dos notas, se corrigió antes de aprobarse: no decía «si se puede leer», ni qué pasa con el registro completo
ilegible, ni mencionaba ADR-0077.

## 6. Lo que no lleva un arreglo puntual

Discovery, Freeze, revisión del Architect, READY-01 a READY-09, fila en ROADMAP y tag de integración.
