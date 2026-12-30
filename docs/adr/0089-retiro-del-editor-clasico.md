# ADR-0089: Retirar el editor clásico; la selección en el dibujo abre el editor

- **Estado:** propuesto. Se acepta al ordenar la retirada (I-95-R), con la paridad ya validada
- **Fecha:** 2026-12-29
- **Decisores:** Owner (ordenó el retiro y sus condiciones); redactado por la sesión de I-95
- **Iniciativa relacionada:** I-95 ([contrato](../initiatives/I-95-ventana-releva-clasico.md), [inventario](../automation/evidence/I-95-inventario.md))
- **Reemplazaría a:** [ADR-0052](0052-editor-clasico-legacy-ventana-rackcad-soportada.md) y, con él, a
  [ADR-0084](0084-las-pruebas-del-editor-clasico-no-son-obligatorias.md). Hasta entonces los dos siguen vigentes

## Contexto

ADR-0052 dejó el clásico hasta que la ventana cubriera todo lo que solo hace él. El 2026-12-29 el Owner ordenó completar esa cobertura y retirarlo.

## Decisión propuesta

1. **La ventana RackCad es el único editor.** Se eliminan las ventanas clásicas y el código que solo ellas usan.
2. **Un clic en una vista editable abre su editor.** Solo lee: no redibuja, no recalcula lo guardado y no deja marca de Deshacer. Nunca reemplaza un borrador.
3. **RACKMENU y RACKEDITAR se eliminan sin alias,** también RED. Desaparece «Editar aquí».
4. **Los nombres útiles con operación equivalente se conservan hacia la ventana:** RACKNUEVO, RACKBIBLIOTECA, RACKSELECTIVO (RS), RACKPUSHBACK (RPB) y RACKCANTILEVER
   (RCT). Por confirmar con el Owner.
5. **Las pruebas exclusivas del clásico se eliminan.** Una comprobación de lógica compartida pasa antes a Core o a la ventana nueva. La categoría Legacy y su filtro
   se quitan cuando no les quede ningún consumidor.
6. **Los diálogos de seguridad que usa la ventana no son parte del clásico** y se conservan.

## Condiciones para aceptarlo

- Los cuatro flujos que faltaban, y los dos huecos hallados después (módulos de Dinámico y cabeceras por línea de Push Back), validados en AutoCAD.
- Validado en AutoCAD lo que antes solo abría RACKEDITAR: un rack cuyas vistas tienen diseños distintos y los otros dos casos de G7. El código está en la rama de I-95.
- La matriz de selección del inventario, comprobada en AutoCAD entrada por entrada.
- Ningún texto, menú, ayuda o botón apunta a una orden retirada.

## Alternativas consideradas

- **Conservar RACKEDITAR como alias.** El Owner la descartó.
- **Retirar y migrar en la misma entrega.** No permitiría validar la paridad con el clásico todavía presente.
- **Mantener el clásico como legacy.** Son dos editores por sistema, y sus defectos no se corrigen.

## Consecuencias

- Un solo editor y una suite de ventanas más corta.
- Quien escriba RACKEDITAR recibirá «comando desconocido» de AutoCAD. Las guías deben decir qué hacer en su lugar.
- Con PICKFIRST apagado no hay selección previa: la lista de racks sigue siendo la otra entrada.
