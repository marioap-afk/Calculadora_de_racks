# fix/pruebas-perfil-aislado-main · Las pruebas no tocan el perfil del usuario

**Base:** `955f12240`. **Estado:** Candidato `4f525436e` validado; cierre documental hecho. El Owner autorizó publicarlo e integrarlo en `main`.

**Unidad:** `fix-pruebas-perfil-aislado`, un `fix/` puntual (WORKFLOW §2, caso b), sin iniciativa ni commit de reclamo. **Claim-Id:** no tiene.

## Fallo

Las dos suites usaban las carpetas RackCad del perfil de quien las corría. La ventana de la cabecera guarda su disposición al cerrarse, aunque
no se haya mostrado, así que cada corrida local de ventanas escribía encima de la del usuario. Un escritorio aislado separa las ventanas, no el
perfil. Core leía además las plantillas propias del usuario, y un resultado podía depender de quién lo corría.

## Arreglo

- **`UserProfileFolders` es el único sitio que pide a Windows las dos carpetas.** De ahí salen los ajustes, las plantillas propias, la
  biblioteca, el registro diario y la disposición de la cabecera.
- **Cada suite las lleva a una carpeta temporal propia** antes de su primera prueba, y la borra al terminar.
- **En producción las rutas son las mismas:** `%APPDATA%\RackCad` y `%LOCALAPPDATA%\RackCad`. Una prueba lo comprueba, y otra vigila que nada
  más en `src/` pida esas carpetas ni las desvíe.

## Candidato: `4f525436e97cdb48a8641abea847a721cb75f92d`

Todo sobre ese SHA exacto. Lo local, del 2026-12-30, con el árbol limpio y SDK 8.0.423.

| Evidencia | Resultado |
|---|---|
| Rojo: la prueba de rutas, sin el desvío, en una copia desechable | Falla en las dos suites, como se esperaba |
| Verde: focales | Core 5/0/0; ventanas 25/0/0 |
| **Core completa en local, sin filtro** | 24 702 = 24 299/0/403 |
| **UI completa en local, sin filtro** | 4 926 = 4 878/0/48 |
| **Builds Debug** de UI y de Plugin | 0 errores y 0 advertencias; las DLL llevan el SHA |
| **CI de push** `52908437145`, rama `fix/pruebas-perfil-aislado-main` | Seis trabajos en `success`. Core 24 667 = 24 264/0/403; ventanas 255 = 254/0/1 y 4 220 = 4 187/0/33 |
| **Cobertura** `52908442403` (`workflow_dispatch`) | `success`; `measured-sha.txt` es el Candidato. 98 304 de 105 551 líneas (93.13 %) y 52 222 de 64 081 ramas (81.49 %), solo Core |
| **Revisión independiente** | Conforme, del código y de la evidencia local |

Los conteos van como pasan/fallan/omitidas. Las suites locales incluyen las `Legacy`, que la CI excluye; sin ellas, los conteos son los mismos.

- **El perfil real no cambió:** en cada etapa local, las huellas de los archivos de las dos carpetas eran iguales antes y después, y la
  vigilancia no registró ninguna escritura. Las suites corrieron además con el perfil desviado desde fuera.
- **Owner Validation en AutoCAD:** no aplica, confirmado por la coordinación. El alcance es interno y las rutas de producción no cambian.

Los mensajes de los dos commits dicen «sin compilar»: era cierto al escribirlos, y se conservan para no cambiar el SHA probado.

## Límites

- La carpeta «Documentos» no se desvía; las pruebas que exportan usan un sustituto.
- Una corrida cortada puede dejar su carpeta `rackcad-core-perfil-*` o `rackcad-ui-perfil-*` entre los temporales.
- No recupera una disposición de la cabecera ya sobrescrita.

## Lo que no lleva un arreglo puntual

Discovery, Freeze, revisión del Architect, READY-01 a READY-09, fila en ROADMAP y tag de integración, como los `fix/` puntuales anteriores.

## Después

Los commits posteriores al Candidato solo tocan `docs/`, y cada uno se acredita con su propia CI de push
([ADR-0083](../../adr/0083-el-cierre-documental-se-acredita-con-su-ci.md)). La CI posterior al merge se lee en la corrida de `push` de `main`.
