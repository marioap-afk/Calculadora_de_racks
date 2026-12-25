# I-93 — Paquete para la revisión de MG-R1, versión 1

De MG-04, Coordinator, para MG-R1, Architect, por medio del Owner. 2026-12-25. Es la revisión previa al Freeze del lote 1 de G01. Nada de lo que sigue da por aprobado.

## 1. Qué se revisa

| | |
|---|---|
| Repositorio y rama | `marioap-afk/Calculadora_de_racks`, `architecture/g01-referencia-y-visor` |
| Base | `2e47ceeccd203490d5af4d57b7bacbdb2660da67`, igual a la punta de `main` a las 17:33 UTC |
| **Commit del diseño** | `70c685d83ed86ae87a684ed984b64c704198765d` |
| **Ruta** | `docs/initiatives/I-93-freeze.md` |
| **Blob** | `5d715b492d8875334b56377380ef5ddb0dc3a3f5` |
| Estado | `Frozen: NO` |

| Documento que lo acompaña | Blob en ese commit |
|---|---|
| `docs/initiatives/I-93-referencia-y-visor.md`, contrato | `4a8543cab560b199a8cf962aaee201b1816a28cc` |
| `docs/automation/decisions/I-93.md`, decisión del Owner y las diez condiciones | `814a80b5856a1f6415e037e19d4418a40b360031` |
| `docs/initiatives/I-93-discovery.md`, investigación | `6f4c5cdeed4314c0742c3e5bcad0377e640bd3a1` |
| `docs/initiatives/I-93-coordinator-review.md`, revisión de la coordinadora | `95e873b4bfa91956f94b21ef97accad69394ca2c` |
| `docs/automation/evidence/I-93-evidence.md`, evidencia | `7b9507172b56f376e1b59ff59b160ebb41977531`. Después solo se le añadieron las corridas del CI |

**Si hay acuerdo,** el commit de Freeze solo cambiaría dos líneas de la cabecera del diseño:

- `Frozen: NO` pasa a `Frozen: YES (versión 1)`.
- `Estado: espera la revisión de MG-R1.` pasa a `Estado: acordado con MG-R1 sobre el commit <SHA>, blob <blob>.`

## 2. Matriz L1-1 a L1-10

«Respondida» quiere decir que el texto pedido está. Solo MG-R1 puede cerrar una observación suya.

| ID | Cómo quedó en la segunda revisión | Qué se hizo | Dónde | Propuesta |
|---|---|---|---|---|
| L1-1 Piezas | Resuelta, con cifras por corregir | Seis piezas copiadas. Caso 6 en (8, 16, 32), reproducido en el motor. Cifras del centroide, del filete y del tubo corregidas | Diseño §2 y §7; evidencia §3 | Respondida |
| L1-2 Verbos | Resuelta, falta precisar la vuelta | Controles definidos. Vuelta de 15° alrededor del Z del mundo, a 35.2644° de inclinación | Diseño §3 y §4 | Respondida |
| L1-3 Origen de los puntos | Abierta en parte | La prueba 3 compara coordenadas, papel, cierre y número de curvas | Diseño §8, INV-05; §7.2, P-01 a P-04 | Respondida |
| L1-4 Tabla independiente | Abierta en parte | La regla de MG-R1 sin excepciones, arcos definidos en la isométrica y lista cerrada de 38 errores del motor y 11 de la página. Incluye los quince de MG-03 | Diseño §5 y §7 | Respondida |
| L1-5 Punta del ángulo | Esperaba a la coordinadora | Clase B confirmada por escrito, con evidencia. La página dice que RackCad abre los ángulos con curvas | Revisión §3; Discovery, EXP-01; diseño §4 | Respondida. Falta que MG-R1 ratifique su confirmación sobre este Discovery |
| L1-6 Permiso del visor | Dependía del Owner | Permiso escrito y guardado íntegro | Decisión §1 | Respondida |
| L1-7 Desde dónde se mira | Resuelta | Sin cambios. Los comentarios contradictorios del motor quedan anotados | Diseño §3; ideas futuras | Respondida |
| L1-8 Procedencia y privacidad | Abierta en parte | Una sola excepción de huellas, la del control, con rechazo por la vía normal. Nivel de detalle en cada página | Diseño §4 y §6; INV-08 a INV-11 | Respondida, con el punto PA-1 |
| L1-9 Ciclo, merge y cierre | Dependía del Owner | Autorización guardada. Merge en lugar de rebase, sin código antes del Freeze y cierre en Windows | Decisión §1; diseño §10 | Respondida |
| L1-10 Solución, pruebas y guarda | Resuelta | Lista cerrada de archivos y guarda | Diseño §10; INV-15 | Respondida |

## 3. Cambios respecto de G01 v2

**Correcciones pedidas por MG-R1**

1. **Caso 6 en (8, 16, 32).** El origen anterior queda en ideas futuras como caso para reproducir el defecto.
2. **Dos nombres:** trazo de la tabla y trazo entregado. Ahora son 147 y 147.
3. **Regla de comparación** por papel, en los dos sentidos, con cobertura, recuento, cierre y largo repetido. Ya no se cuentan «rectas distintas».
4. **Control del tubo** con una sola excepción de huellas y tres cifras: 0.0350, 0.0286 y 0.0349.
5. **Cifras corregidas:** centroide calculado, hasta 0.0795; filete, desde 0.311 en el W y 0.207 en el canal, que también lo detecta.
6. **La prueba de la página** compara también papel y cierre.
7. **Nivel de detalle** en cada página, y el aviso de los ángulos con curvas.
8. **Lista de errores** cerrada y numerada. La frase «catorce de los quince» desaparece: la lista de MG-03 se leyó entera y el que faltaba era «Longitudinal Y un 1 % más alta».

**Lo que añade la coordinadora**

9. **Los nombres de las esquinas salen de una regla,** y no del orden que entrega el motor.
10. **Tres reglas de dibujo que ADR-0022 no detalla** quedan escritas para quien haga la tabla (PA-2).
11. **La vuelta de 15° se da solo en la posición propia de cada caso.**
12. **Un solo archivo conoce los tipos de RackCad,** y los papeles tienen nombre propio. Facilita la biblioteca futura.
13. **Qué pasa cuando algo falla,** 17 invariantes con su prueba, 9 puntos de validación del Owner y 4 pasos.
14. **Quinta DLL.** La v2 recomendaba compilar las mismas fuentes dentro de Application. Con la dirección nueva del Owner, la recomendación pasa a ser una biblioteca independiente. Es para el lote 2 y no se congela aquí.
15. `docs/initiatives/README.md` sale de la lista de archivos: no hace falta tocarlo.

## 4. Evidencia

| Qué | Resultado | Clase |
|---|---|---|
| Seis casos por cuatro vistas, con el motor de la base sin modificar, en Linux | 24 de 24 pasan la regla; 147 trazos de 147; 7.6e-15 in de diferencia máxima en rectas | Medido por MG-04 |
| Caso 6 con el origen anterior | La isométrica falla: 9.3897 in repetidas | Medido por MG-04 |
| Origen (8, 16, 32), propuesta y cuentas | 147 trazos y los mismos casos detectan cada error | Declarado por MG-R1 |
| Control | Las tres cifras previstas | Medido por MG-04 |
| 38 errores | Todos dan rojo | Calculado, **no provocado en el motor** |
| 336 dibujos de la página | 4 con línea repetida, todos del caso 6 y sin tabla | Medido por MG-04 |
| Windows, interfaz, Plugin local, AutoCAD y navegador | — | Sin ejecutar |

Las corridas del CI están en la [evidencia](../automation/evidence/I-93-evidence.md) §1.

## 5. Puntos abiertos para MG-R1

| ID | Punto | Qué propone el diseño |
|---|---|---|
| PA-1 | La regla del control pide sus dos huellas exactas en el contrato. La de la tabla del caso 4 no existe hasta que se escriba | Fijar ahora la de la pieza y anotar la de la tabla en una enmienda A-1, con tu conformidad sobre la tabla y antes de programar el comparador |
| PA-2 | ADR-0022 no dice qué líneas largas son «las necesarias», ni qué papel queda si una línea del hueco cae sobre una exterior | Fijar tres reglas en el §3. Describen lo que hoy hace el motor, así que en ese punto la tabla no es independiente de él |
| PA-3 | Arcos en la isométrica | Deshacer la proyección en el plano de cada extremo, con fórmulas escritas en el §5.3 |
| PA-4 | La diferencia que se enseña no es 0 en un contorno correcto con redondeos | Enseñar la cifra, hasta 0.0010, y explicarla. El veredicto sale de la regla |
| PA-5 | La página enseña la línea repetida en cuatro dibujos sin tabla | Mostrarla con su largo y decir que es un defecto conocido. Sin veredicto |
| PA-6 | Clase B de las dos contradicciones y tipo EXTENSION | Ratificarlos sobre el Discovery, o decir qué falta |

**Para el Owner no queda ninguna decisión que impida esta revisión.** Las del lote 2 están en el diseño §11 y no entran en el acuerdo.

## 6. Prompt para MG-R1

```text
Eres MG-R1, la misma sesión que emitió los dos dictámenes anteriores sobre G01. Esta es
la revisión previa al Freeze del lote 1, iniciativa I-93, tipo EXTENSION propuesto.

MODALIDAD
SEPARATE SESSION, solo lectura. Revisor igual a autor: no.

QUÉ REVISAS
Repositorio marioap-afk/Calculadora_de_racks, rama architecture/g01-referencia-y-visor.
Commit 70c685d83ed86ae87a684ed984b64c704198765d
Ruta   docs/initiatives/I-93-freeze.md
Blob   5d715b492d8875334b56377380ef5ddb0dc3a3f5
Comprueba que el blob coincide antes de empezar. Si no coincide, para y dilo.

LEE COMPLETO
El archivo adjunto: paquete, contrato, decisión del Owner, investigación, revisión de la
coordinadora, diseño y evidencia. Contrasta con los ADR, el código y las pruebas en la
base 2e47ceeccd203490d5af4d57b7bacbdb2660da67.

QUÉ TIENES QUE RESOLVER
1. Las diez observaciones L1-1 a L1-10, una por una: cerrada, abierta o rebajada, con el
   motivo. Solo tú puedes rebajar las tuyas.
2. Los puntos abiertos PA-1 a PA-6 del paquete.
3. Si las dos contradicciones, punta del ángulo y línea repetida, son de clase B sobre
   esta investigación.
4. Materialidad M-01 a M-08 y si el tipo EXTENSION es correcto.
5. Invariantes, pruebas con su fallo esperado, lista de errores, matriz de validación del
   Owner y pasos. Di qué error se escaparía.
6. Si quien escriba la tabla puede hacerlo solo con los apartados 2, 3, 5 y 6 del diseño y
   los ADR, sin mirar el motor.
7. Si el apartado 11, sobre el futuro, compromete algo del lote 1. No forma parte del
   acuerdo.

QUÉ NO HACES
No escribas código, la tabla ni correcciones de los documentos. No publiques, no integres
y no congeles. Fuera del trabajo «Build Plugin without AutoCAD» del CI está prohibido usar
UseAutoCADNuGetReferences=true, también en la nube. Separa lo que compruebes, lo que otros
declaran y lo que no se ejecutó.

QUÉ DEVUELVES, en español
AGREED POINTS, DISAGREEMENTS, MATERIAL RISKS, REQUIRED CHANGES, OPTIONAL IMPROVEMENTS y
CONSENSUS STATUS: AGREED o CHANGES REQUIRED, ligado al commit, la ruta y el blob de arriba.
Si es AGREED, enumera las líneas de la cabecera que puede cambiar el commit de Freeze.
Si no, cada cambio obligatorio lleva identificador, motivo y qué texto lo cerraría.
```
