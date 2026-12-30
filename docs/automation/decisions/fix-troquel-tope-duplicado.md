# fix/troquel-tope-duplicado · Decisión del Owner

**Fecha de registro:** 2026-12-30. **Origen:** aprobación del Owner transmitida por la Coordinación; aquí no se copia su texto literal.

## Lo aprobado

Quitar de `assets/catalogs/connection-points.csv` la segunda fila de `TROQUEL_TOPE`, la redundante. Es esta, línea 9 en `8a95e885c`
(el carácter dañado viene así en el archivo):

```
TROQUEL_TOPE,Troquel donde se coloca el tope,Troquel donde se coloca el or�gen del tope,FlowBed
```

## Excepciones que cubre

| Regla | Qué dice | Excepción |
|---|---|---|
| [WORKFLOW](../../WORKFLOW.md) §7 | Los catálogos son append-only: filas nuevas al final, sin reordenar ni cambiar la codificación | Se elimina **esa única fila** |
| I-19, [evidencia](../evidence/I-19-validador-catalogos.md) e [ideas-futuras](../../ideas-futuras.md) | El duplicado se reporta y no se corrige; la prueba de integridad fija ese error como estado conocido | Se corrige, y la prueba pasa a exigir **cero errores** |

## Lo que no cubre

- Ninguna otra fila, archivo de catálogo ni edición de textos. La fila conservada, `TROQUEL_TOPE` con rol `Poste`, queda literal.
- Ningún cambio de orden, codificación, identificador o posición.
- La regla no cambia: WORKFLOW §7 sigue vigente y esta excepción no es precedente para otro catálogo.
- No autoriza el merge a `main`.