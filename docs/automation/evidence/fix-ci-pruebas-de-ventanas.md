# Evidencia — la suite de ventanas de la CI, repartida en dos máquinas

Fecha: 2026-12-19. Workflow V2, con el proceso corto (CD-L03-05). La escribe la sesión que hizo el arreglo.

- **Unidad:** `fix-ci-pruebas-de-ventanas`, un `fix/` puntual (WORKFLOW §2, caso b), sin iniciativa ni commit de reclamo. **Claim-Id:** no tiene.
- **Base:** `main` `f765cdad34fbaf0ec7f08e4075f7b7a2cc46facb`, que ya contiene el SHA efectivo de Workflow V2.
- **Orden del Owner:** «Integra las dos ramas de CI en main» (chat, 2026-12-19). La otra es `fix/ci-tiempo-de-cobertura`, que integra su propia sesión y entra antes.

## 1. Qué pasaba

El trabajo `UI Tests (WPF controls, net8.0-windows)` tardaba una mediana de 7.3 min y un máximo de 9.2 en 148 corridas.

- **Casi todas sus pruebas pasan por un solo hilo.** WPF admite una sola `Application` por proceso, y la suite comparte un hilo STA. En cuatro máquinas
  medidas, ese hilo estuvo ocupado del 98 al 99 % de la corrida, y se usaban 1.3 de los 4 núcleos.
- **Compilar pesa poco:** de 51 a 86 s antes de la primera prueba.
- **No hay una prueba lenta que arreglar.** El 70 % del trabajo del hilo es de Push Back, repartido en muchas clases. Compilar optimizado bajaba un 4 %, y
  cambiar el recolector de memoria, un 5 %.

## 2. Qué entra

- `.github/workflows/ci.yml`: la suite corre en dos máquinas a la vez (`ui-tests-partes`), con dos filtros contrarios que salen de una sola lista. Van en
  máquinas distintas porque hay pruebas que usan el foco real. El trabajo requerido `ui-tests` conserva su id y su nombre, y queda en verde solo si las dos
  partes pasan y entre las dos hicieron la suite entera.
- `eng/ci/verify-ui-test-partes.ps1`: compara las dos partes con la lista que declara el ensamblado. Falla si falta una prueba, si se repite, si sobra o si
  una parte no corrió nada.

No cambia `src/` ni ninguna prueba.

## 3. Lo medido

| Minutos | Mediana | Máximo |
| --- | --- | --- |
| Antes, 148 corridas | 7.3 | 9.2 |
| Antes, las 18 corridas revisadas a fondo | 6.5 | 8.2 |
| Después, tres corridas completas | 5.5 | 5.5 |

- Las tres del «después» tardaron 5.3, 5.5 y 5.5 min. Cinco repeticiones sueltas de cada parte dieron de 2.8 a 4.8 min, y las del Candidato, hasta 5.1,
  algo más que lo que dice el comentario de `ci.yml`. Juntarlas cuesta medio minuto.
- Sube el tiempo de máquina: de unos 6.5 a unos 9 min por corrida.
- **Mismas pruebas:** 4523 resultados antes y después, sin una diferencia de nombre ni de resultado.
- **El control falla cuando debe:** en local, con pruebas faltantes, repetidas, una parte vacía y un resultado ausente; en la CI, con una parte en rojo (`50577948812`).
- Repetir solo una parte funciona (`50575048274`, segundo intento).

## 4. El Candidato

- `FINAL_CANDIDATE_SHA`: `e43db12a02ab01ca476d436a2fb7908489ed6b4f`. Une `fix/ci-tiempo-de-cobertura` (`d668e7c53`) con un merge, sin conflictos.
- **CI de push:** ejecución `50580061579` sobre ese SHA, todos los trabajos en verde. Core: 23 342 = 22 939 correctas, 0 fallos, 403 omitidas. UI: 4523 = 4475
  correctas, 0 fallos, 48 omitidas (376 en la parte 1 y 4147 en la 2).
- **Cobertura:** ejecución `50580067334` (`workflow_dispatch`), con `measured-sha.txt` igual al Candidato y `rackcad-coverage-cobertura` presente.
- **Core Full en local**, sin filtro, sobre ese SHA con árbol limpio: 23 342 = 22 939 correctas, 0 fallos, 403 omitidas.
- **Builds Debug** de Plugin y de UI, sobre ese SHA: 0 errores.
- **UI Full en local: no se corrió** (§5).
- **Owner Validation en AutoCAD:** no aplica. No cambia `src/` ni lo que RackCad dibuja.

## 5. Desviaciones

1. **UI Full en local**, en el Candidato y en el cierre: la suite abre ventanas y quita el foco de la computadora del Owner. Cuenta la de la CI sobre el mismo SHA,
   que es además lo que este arreglo cambia.
2. **Merge en vez de rebase** al unir `fix/ci-tiempo-de-cobertura` y al tomar `main`: las dos ramas estaban publicadas y no se fuerza la subida.
3. **Lo que no lleva un arreglo puntual:** Discovery, Freeze, revisión del Architect, READY-01 a READY-09, fila en ROADMAP y tag de integración. Es lo mismo que
   hizo `fix/ci-tiempo-de-cobertura`.

## 6. Queda para el Owner

`AGENTS.md`, en «Comandos canónicos», dice que la CI corre la suite Full «sin filtro». Ahora la de ventanas corre con dos filtros contrarios que suman la suite entera, y la
CI lo comprueba en cada corrida. La frase no se tocó, porque es una norma.

**Resuelto el 2026-12-20:** el Owner ordenó corregirla. Va en la rama `docs/agents-suite-de-ventanas-en-dos-partes`, que solo toca documentos.

## 7. Después

Los commits posteriores al Candidato solo tocan `docs/`. La CI posterior al merge se lee en la corrida de `push` del merge en `main`.
