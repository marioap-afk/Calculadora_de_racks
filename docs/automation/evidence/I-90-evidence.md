# I-90 · Evidencia de integración

## Identidad y alcance

- Unidad I-90, Workflow V2, rama `codex/i90-vistas`. Claim-Id `128e0861-43c8-41ac-bd43-e486b0f3cfc7`.
- FINAL_CANDIDATE_SHA `ab9faf3aab98db3a24b8057bf86d1440d1a2bc6d`. [Contrato y pruebas de la primera ronda](../../initiatives/I-90-vistas-homologadas.md).
- La rama incorpora el avance de main por I-89 (`212a1f861`) en el cierre, sin reescribir la historia publicada. El candidato validado es el primer padre. La única diferencia respecto a ese candidato está en AGENTS.md y docs/. El cierre tiene comprobaciones propias.

## Validación

El 22 de diciembre de 2026 el Owner confirmó que todo funcionaba bien en AutoCAD y autorizó la integración de I-90. Aprobación conjunta del recorrido de §7 y del panel ampliado. No se atribuyen mediciones ni resultados individuales que no se informaron.

| Comprobación del candidato | Resultado |
|---|---|
| Core sin Legacy | 23 778 aprobadas, 0 fallidas, 403 omitidas |
| UI sin Legacy | 4 212 aprobadas, 0 fallidas, 34 omitidas |
| Debug, solución completa | 0 errores, 117 advertencias. Los cuatro ensamblados corresponden al candidato |
| CI de rama | [50973882657](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/50973882657), seis trabajos aprobados |
| Revisión | Revisión independiente del panel y de la vuelta a manual. Las correcciones finales de dos guardas admiten llamadas en varias líneas y comprueban el argumento de colocación |

## Paridad y límites

- V02 y V03. Resumen de selección y botones de grupo en el panel común. Mezzanine incluye el total y Todas las plantas.
- V10. La lista suministra direcciones verificables. Si la lectura no es fiable, el filtro queda inactivo. Mezzanine usa claves exactas en la operación de escritura.
- V11. Manual por defecto o automática hacia la derecha del eje X mundial con separación de 120 unidades. Considera vistas RackCad medibles en espacio modelo. No evita toda la geometría del DWG. Si la lectura falla, vuelve al modo manual.
- V12. El texto refleja el resultado parcial. Cancelar no revierte las vistas ya colocadas. Se conserva P por ese límite. V13 y V14 mantienen la valoración conservadora de la auditoría al no haber resultados desglosados por sistema.
- Picking y Viga se revisarán al incorporar I-79 e I-88. El prototipo externo de Picking no forma parte del candidato. Cama conserva su vista única.
