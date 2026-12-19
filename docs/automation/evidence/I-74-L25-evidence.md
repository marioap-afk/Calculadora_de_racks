# Evidencia — integración de I-74-L25 (el peralte de los postes en la plantilla de cabecera)

Fecha: 2026-12-19. Workflow V2, con el proceso corto (CD-L03-05). La escribe la sesión que hizo el lote.

- **Unidad / iniciativa:** I-74-L25 / I-74. **Claim-Id:** `80ed5e32-5e6b-4913-9a49-0e17bf7d2807`.
- **Base del reclamo:** `main` `a2be103d0e765eb881f5fb39a0b9e7e08a03fb48`, que ya contiene el SHA efectivo de Workflow V2 (WORKFLOW §11.3, T4).

## 1. Órdenes del Owner

- Un solo DLL para validar los Lotes 25 y 26: «Sí, júntalos».
- Owner Validation: «Listo, funciona todo bien» ([decisiones](../decisions/I-74-L25.md) §8).
- Integración: «Sí, intégralos» ([decisiones](../decisions/I-74-L25.md) §9).

## 2. Qué entra

La rama `feature/i74-l25-peralte-en-plantilla-de-cabecera`: un Selectivo abierto ofrece las variables creadas después de abrirlo, y la plantilla de cabecera
elige el peralte de sus postes ([ADR-0078](../../adr/0078-peralte-de-los-postes-en-la-plantilla-de-cabecera.md)). `main` no avanzó mientras tanto, así que no
hubo rebase.

## 3. El Candidato

- `FINAL_CANDIDATE_SHA`: `125c27e4a7c281a97ed53246c21c23e391d28ecc`.
- **CI de push:** ejecución `50425263823` sobre ese SHA, los cuatro trabajos en verde. Core: 23 322 pruebas = 22 919 correctas, 0 fallos, 403 omitidas. UI:
  4 523 = 4 475 correctas, 0 fallos, 48 omitidas.
- **Core Full en local**, sin filtro, sobre el árbol de ese SHA y antes de la Owner Validation: 23 322 pruebas = 22 919 correctas, 0 fallos, 403 omitidas.
- **UI Full en local: no se corrió** (§5).
- **Build Debug** del Plugin, que compila también la UI, sobre ese SHA: 0 errores. DLL en `D:\fix-peralte-ov`, SHA-256
  `D17BF0EA0BB162A627CEEB73D1BBFFB5D9A8422D1B451C521606973C13D47087`.

## 4. Owner Validation

APROBADA, sin detalle caso por caso, con un DLL que une los Lotes 25 y 26:
- **DLL:** `D:\i74-ov-l25-l26\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, SHA-256
  `156F5AAF31F33E422A75EF48FFE8C87324DB551348989A71FECC88164EE9D5D0`.
- **Commit:** `53fe208fb3eff0b90b14e624a1e547a549bb8329`, en la rama de prueba `experiment/ov-i74-l25-l26`. Une las dos ramas sin conflictos en el código. CI de
  push `50467888223`, los cuatro trabajos en verde.
- **Guía:** trece casos; los del Lote 25 son del 7 al 13, y el 12 cruza los dos lotes.

## 5. Desviaciones

1. **El DLL validado no es el del Candidato** (WORKFLOW §4.5.3): es el de la unión de los dos lotes, por orden del Owner. El código del Lote 25 entra entero en esa
   unión, y las dos integraciones se hacen una tras otra.
2. **UI Full en local**, en el Candidato y en el cierre: la suite abre ventanas y quita el foco de la computadora del Owner. Cuenta la del CI sobre el mismo SHA.
3. **Lo que el proceso corto no hace:** Discovery con DC-01 a DC-09, revisión del Architect, Freeze, y READY-01 a READY-09 con su conformidad.
4. **El contrato §8 y la Owner Validation de las decisiones copian SHA, corridas y conteos**, que en V2 van aquí (WORKFLOW §11.4). Se dejan como están.

## 6. Métricas (INITIATIVE_LIFECYCLE §11)

| Métrica | Valor |
| --- | --- |
| Arquetipo inicial / final y disparadores | FOUNDATION EVOLUTION / FOUNDATION EVOLUTION; M-04 y M-08 |
| Rondas de Discovery y EXP | 0 con el formato DC; el contrato §3 describe el diseño. Sin EXP; la causa se reprodujo en AutoCAD (decisiones §3) |
| Rondas Architect y modo | 0. Una revisión independiente sobre `21a763ff8`, con dos bloqueos, dos menores y dos notas, y su verificación sobre `f1ef3a9a3` |
| Gates totales / verificables | Sin gates intermedios (proceso corto) |
| Full locales | Core: 1 sobre el Candidato y 1 sobre el cierre (va en el tag). UI: 0 |
| Intentos de Candidato e invalidaciones | 1 entregado al Owner, sin invalidaciones |
| Intentos de CI y rojos no leídos | 6 corridas de push antes del cierre, 1 roja (`21a763ff8`), leída y corregida en `7c0172c07`; 0 rojos no leídos |
| Rondas del Owner | 1 de producto (Owner Validation), sin hallazgos |
| Desviaciones | Las de §5 |
| Invalidaciones de Freeze | No aplica: no hay Freeze |
| Hallazgos escapados después del merge | UNKNOWN al cerrar |
| Duración activa del Owner | UNKNOWN (no declarada) |

## 7. Después

Los commits posteriores al Candidato solo tocan `docs/`. El cierre, su CI y su suite Core en local, el merge en `main`, su CI y la cobertura del Candidato se
registran en el tag `integration/I-74-L25` (WORKFLOW §11.6), que se crea después de la limpieza.
