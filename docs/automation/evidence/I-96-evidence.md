# I-96 — Evidencia

```text
Unit / Initiative: I-96 / I-96      Workflow: V2
Claim-Id: 8225e0c9-02e5-494f-a2cd-be67906783de
Reclamo: dd7c3e468defb0072de05bb8be756c8e0c0a81dd, aceptado por el remoto el 2026-12-30 (21:26 UTC), sin force
Base: origin/main 955f12240b7c6a57d223f2d7bff2beaebcc385e6
Rama: architecture/paridad-registros-sistemas
Clasificación: V2 (WORKFLOW §11.3, T4): reclamo posterior a la vigencia y base que la contiene
G0: conforme sobre 4ca1a6ea62700cb64bc8ca21667f915eb6a714f4, dictamen del Coordinator (decisiones §5)
Discovery: docs/initiatives/I-96-discovery.md, revisión 2, en 2a6ebf2052f4f1bcf380bdd3059a140d23f95c58, conforme
Freeze: docs/initiatives/I-96-freeze.md, versión 1, congelado en 28f36d18ee693e10eb11767eff43add9b737bc03 (decisiones §8)
FINAL_CANDIDATE_SHA: ninguno
Conformidad: pendiente
Owner Validation: no aplica (Freeze §11, matriz vacía)
Tag: integration/I-96, pendiente
```

[Contrato](../../initiatives/I-96-paridad-registros-sistemas.md) · [Decisiones](../decisions/I-96.md)

## CI del registro (G0)

Tres pushes, solo de documentación. Cada corrida es del evento `push`, sobre su SHA exacto, al primer intento y con sus seis trabajos en verde.

| Push | SHA | Corrida |
|---|---|---|
| Reclamo | `dd7c3e468defb0072de05bb8be756c8e0c0a81dd` | [52843355582](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/52843355582) |
| Bootstrap y autorización | `b53921a102a72fe3f6738bd71af9b9873dd14479` | [52843439200](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/52843439200) |
| Estado | `4ca1a6ea62700cb64bc8ca21667f915eb6a714f4` | [52843492843](https://github.com/marioap-afk/Calculadora_de_racks/actions/runs/52843492843) |

**Estas corridas no miden la prueba de paridad.** Ninguno de los tres commits la contiene: acreditan que el registro no rompe nada. La prueba está
pendiente y tendrá su propio RED, su verde y su CI sobre el SHA que la incorpore.

## Antecedente: la prueba anterior al reclamo

Es evidencia histórica **de ese SHA**. No es un Candidato de I-96 y su resultado no pasa a ningún otro commit (AGENTS.md, «Reutilización de evidencia»).

| Dato | Valor |
|---|---|
| Commit | `9ef64f7a8d21b22d2715b80bbae1208e45eaa2db`, rama `test/h227-paridad-de-registros`, sin publicar |
| Base | `8a95e885c1056ab2b9a8762a74a3eb1b078090dd` |
| Contenido | Un archivo nuevo: `tests/RackCad.Tests/RackKindRegistryParityTests.cs` |
| Corrida | 2026-12-30, de 03:05:41 a 03:07:39, Debug, árbol limpio antes y después |
| Selección | Solo `RackKindRegistryParityTests` |
| Resultado | 7 casos, 7 pasan, 0 fallan, 0 omitidos |
| TRX (SHA-256) | `9cea7eb93c997ef20da2c49cd0da5be85a2fa3ef4a85a1cc8ed865fd006c6b9b`, conservado fuera del repositorio |

**Lo que ese verde no demuestra:** la prueba cuenta los controladores de todo el archivo, no los de la lista de `Default`, y no comprueba las parejas de su
tabla ([Discovery](../../initiatives/I-96-discovery.md), DC-06).

El mensaje de ese commit dice que la prueba no se compiló ni ejecutó: se escribió antes de la corrida. El commit no se modifica.

**No está hecho para la prueba de ese commit:** el RED con un registro real incompleto, Core y UI Full, builds, CI y revisión independiente.

## G1: preparado, sin ejecutar (2026-12-30)

- **Prueba:** `tests/RackCad.Tests/RackKindRegistryParityTests.cs`, escrita en `1a5efd9bf`. Tiene 17 casos: seis comprobaciones, cuatro de la comparación en
  memoria y siete de la lectura de `Default`.
- **Comprobado solo como texto:** los patrones de la prueba leen los diez controladores del registro real, y cada alteración en memoria da el motivo de su fila.
  Se hizo con un guion aparte. **No es una corrida de la prueba.**
- **Roturas:** las recetas R1 a R9, C1 y C2 están escritas para una copia desechable, fuera de esta rama. R8 se ejecuta dos veces: con el total de la guarda
  en 10 y en 11.
- **Pendiente:** compilar, el verde en árbol limpio, los rojos y la CI.

## Métricas

| Métrica | Valor |
|---|---|
| Arquetipo inicial / final | EXTENSION / EXTENSION, confirmado antes del Freeze |
| Rondas de Discovery | 2; la segunda, conforme |
| Expansiones | EXP-02 y EXP-07, resueltas |
| Rondas de Architect | 3, en sesión separada: Discovery, CHANGES REQUIRED con 5 REQUIRED y AGREED; Freeze, AGREED |
| Rondas de Candidato | 0 |
| Corridas de CI | 3, todas del registro; 0 rojas |
