# Evidencia — una plantilla que no se lee no bloquea las demás del dibujo

Fecha: 2026-12-28. Workflow V2, arreglo puntual (WORKFLOW §2, caso b), sin iniciativa ni commit de reclamo. La escribe la sesión que hizo
el arreglo.

- **Unidad:** `fix-plantilla-incompleta-no-bloquea`. **Claim-Id:** no tiene.
- **Base:** `main` `3a401de9a`. **Rama:** `fix/plantilla-incompleta-no-bloquea`, local, sin publicar.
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
  el dibujo. Si el registro completo no se puede leer, las copias de los racks se siguen ofreciendo, como antes.

## 4. Validación exacta: pendiente

Sobre el SHA que se declare Candidato, con el árbol limpio y con turno de máquina: Core Full, UI Full, builds, CI de la rama, cobertura y
Owner Validation. No se ejecutó ninguna suite completa.

**Para la Owner Validation:** abrir un dibujo cuyo registro tenga una plantilla dañada, preparado para la prueba; comprobar el aviso y las
demás plantillas; guardar otra, reabrir y ver que el aviso sigue. En un dibujo normal no debe cambiar nada.

## 5. Nota propuesta para los ADR, sin aplicar

Informativa, no cambia ninguna decisión. Ningún ADR se editó; aplicarla la decide la coordinación.

**ADR-0061, en una sección nueva «Notas posteriores»:**

> **Una plantilla del registro que no se puede leer no impide usar las demás (H264).** Se nombra con su motivo y no se modifica: no se
> ofrece a otros racks ni aparece en la página; el rack que ya la usa conserva su copia. Toda escritura del registro la conserva con el
> texto que tenía. Su identificador queda reservado: la copia de un rack no la sustituye, tampoco como origen de un mezzanine. Dos
> plantillas con el mismo identificador siguen bloqueando el registro completo, se puedan leer o no.

**ADR-0066, en una sección nueva «Notas posteriores»:**

> **Los vínculos de una plantilla que no se puede leer se conservan con ella (H264).** Mientras siga así, no se elimina una variable que
> esos vínculos nombren. Cambiar una variable sí se permite, con aviso de que esa plantilla no toma el valor nuevo si la sigue; las demás
> sí lo toman. **Es una excepción al punto 5** («lleva consigo la plantilla y sus racks, o no cambia nada»). Los vínculos que no se pueden
> leer siguen dejando el registro completo sin leer (punto 8).

## 6. Lo que no lleva un arreglo puntual

Discovery, Freeze, revisión del Architect, READY-01 a READY-09, fila en ROADMAP y tag de integración.
