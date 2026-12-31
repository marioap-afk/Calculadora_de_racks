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

## G1: resultados locales sobre `21cfee5dd` (2026-12-30)

**Valen solo para `21cfee5ddedd36498c8165970de169d737bd194b`.** No pasan al commit que los registra ni a ningún otro (AGENTS.md, «Reutilización de evidencia»).
G1 sigue abierto: falta la CI de ese SHA.

| Dato | Valor |
|---|---|
| Corrida | De 17:48:41 a 18:23:43, en turno exclusivo |
| Lugar | Copia desechable, con su propio `RackCad.sln` y su propia compilación |
| Selección | Core Debug: la prueba nueva y las siete clases anteriores del Freeze §6. Sin Full ni ventanas |
| Orden de cada corrida | `dotnet build` y `dotnet test --no-build --filter` de `tests/RackCad.Tests/RackCad.Tests.csproj` |
| Al terminar | Copia limpia en el mismo SHA. PATH de usuario y archivos propios de RackCad sin cambios. Ningún proceso abierto |

### Verde, en árbol limpio

| Corrida | Prueba nueva | Siete clases anteriores | TRX (SHA-256) |
|---|---|---|---|
| Control, antes de las roturas | 17 de 17 | 166 de 166 | `9fe330d08978a449514e66d0738f8c58baffa35d827dfb67398e1dbb71e1a244` |
| **Verde final** | **17 de 17** | **166 de 166** | `fa6b4e63060edefb0dc85a5bec645837aa05e67c34280f767e648dad2c7eaea6` |

### Rojos, en árbol modificado

Solo demuestran sensibilidad. SHA base de todos: `21cfee5dd`. **Las doce corridas dieron el resultado de su fila.** R8 va dos veces: R8a con el total de la
guarda en 10 y R8b en 11. Se recompiló al romper y al restaurar.

| ID | Fallan en la nueva | Mensaje del caso exigido | Fallan en las anteriores | TRX (SHA-256, inicio) |
|---|---|---|---|---|
| R1 | 7 | «marco» falta en `KindHandlerRegistry.Default`; `SteelFrameKindHandler` falta en la lista | Guarda de Push Back: 1 | `d0168a123b163586` |
| R2 | 5 | «marco» falta en `IsKnownKind` | `TextVariableTests`: 1 | `68496e29247d2510` |
| R3 | 5 | «marco» falta en `SystemRegistry.Default`. Descriptores, verde | `SystemRegistryTests`: 4. **`I81DesignNameTests`: 4** | `ccb99d535410cdf8` |
| R4 | 5 | «prueba» falta en `IsKnownKind`, controladores y descriptores | `TextVariableTests`: 1. `I81DesignNameTests`: 1 | `f6095b16737454b9` |
| R5 | 1 | El descriptor «Prueba» no declara su sobre | `SystemRegistryTests`: 2. `PushBackRegistrationTests`: 1. `CantileverPersistenceAndViewTests`: 1 | `b47171f4a1fcb229` |
| R6 | 7 | `SteelFrameKindHandler` no toma su tipo de una constante | Ninguna | `eb6fe494671a6b59` |
| R7 | 12 | `SteelFrameKindHandler` falta en la lista y se construye fuera | Ninguna. La de `9ef64f7a8`, 7 de 7 verdes | `33362c5ef167cb4a` |
| R8a | 1 | «cama» se repite en `CamaKindHandler`, `PruebaKindHandler` | Guarda de Push Back: 1, por su total. La de `9ef64f7a8`, 7 de 7 verdes | `08ab336478069a3f` |
| R8b | 1 | El mismo | Ninguna. La de `9ef64f7a8`, 7 de 7 verdes | `92024424b9d46b68` |
| R9 | 1 | Las parejas de `Selective` y `SelectiveRack` no coinciden | Ninguna. La de `9ef64f7a8`, 7 de 7 verdes | `e78cc5049671c025` |
| C1 | 6 | «prueba» falta en `KindHandlerRegistry.Default` | Ninguna | `4d9003dc1700f23c` |
| C2 | 1 | El descriptor «Prueba» no declara su sobre | Ninguna | `208d4c705b3c99cb` |

Los parches, los TRX, las salidas completas y los mensajes se conservan fuera del repositorio.

**Efecto adicional de R3.** El Freeze §6 solo preveía rojo en `SystemRegistryTests`, y pide anotar cualquier otro. También fallaron cuatro casos de
`I81DesignNameTests`, todos con el tipo `marco`: `ANameSaidTwiceIsNotTouched`, `WhatThisVersionDoesNotKnowStaysInEveryPlaceOfTheDesign`,
`AnAbsentOrNullNameIsWrittenWhereItBelongs` y `OnlyTheTextOfTheNameChanges`. No encuentran el nombre dentro del diseño del marco. Es coherente con lo que ya
decía el Discovery: sin descriptor, el sistema se guarda como cabecera. No cambia el resultado de la fila.

**Perfil de usuario.** `21cfee5dd` no lleva el arreglo que aísla el perfil en las pruebas. La corrida lo desvió desde fuera, solo al probar, y vigiló los
archivos reales. El Architect revisó ese guion durante la corrida: conforme ([decisiones](../decisions/I-96.md) §9).

## Métricas

| Métrica | Valor |
|---|---|
| Arquetipo inicial / final | EXTENSION / EXTENSION, confirmado antes del Freeze |
| Rondas de Discovery | 2; la segunda, conforme |
| Expansiones | EXP-02 y EXP-07, resueltas |
| Rondas de Architect | 3, en sesión separada: Discovery, CHANGES REQUIRED con 5 REQUIRED y AGREED; Freeze, AGREED |
| Corridas locales de G1 | 14: control, doce roturas y verde final; ningún resultado distinto del Freeze |
| Rondas de Candidato | 0 |
| Corridas de CI | 3, todas del registro; 0 rojas |
