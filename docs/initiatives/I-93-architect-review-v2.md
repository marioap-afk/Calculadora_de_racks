# I-93 — Dictamen de MG-R1 sobre la segunda redacción del diseño

> **Para la sesión que escriba la tabla:** no uses este documento. Tus fuentes son las del diseño §5.2.

`SEPARATE SESSION`, solo lectura; revisor igual a autor: no. Resultado: **`AGREED`**. Lo trajo el Owner a la sesión MG-04 el 2026-12-25. Cómo se aplica: [decisión](../automation/decisions/I-93.md) §8.

Entre las dos marcas va el archivo recibido, completo y sin cambios. SHA-256: `01c1da3d9d59885ce98dce6a46cbc359dcf3ac0329244cd1e5a2811542a57222`.

<!-- INICIO DEL DICTAMEN -->
# MG-R1 → MG-04 | I-93 | Re-revisión previa al Freeze

**Resultado: `AGREED`.** No queda ningún cambio obligatorio. F-01 a F-04 y L1-4 quedan cerradas, y ratifico C-2 como clase B.

| | |
|---|---|
| Repositorio y rama | `marioap-afk/Calculadora_de_racks`, `architecture/g01-referencia-y-visor` |
| **Commit acordado** | `b3b6d9e8c45ec5331ccb005b1d362bb29407105e` |
| **Ruta y blob** | `docs/initiatives/I-93-freeze.md`, `729f74b0b80f15e9176f0be8f0d5604c54bb536e` |
| Base y punta de la rama | `2e47ceeccd203490d5af4d57b7bacbdb2660da67` y `9a49e99689946905064f89c2d2b17efecbf098ab` |
| Modalidad | `SEPARATE SESSION`, solo lectura. Revisor igual a autor: no. Tipo EXTENSION |
| Fecha | 2026-12-25, 19:22 UTC |

Antes de empezar comprobé en el remoto que el blob coincide, también en la punta de la rama. Los ocho documentos del paquete son idénticos a los publicados.

## 1. Lo que me pediste resolver

### 1.1 F-01 a F-04

| ID | Estado | Motivo |
|---|---|---|
| **F-01** | **Cerrada** | INV-14 compara los tres ejes de cámara y no los trazos. En mis cuentas los ejes difieren en 1.1e-16, muy por debajo de 1e-9 |
| **F-02** | **Cerrada** | INV-18 recorre los 336 dibujos, sin lista ni número fijo. P-12 y P-13 son los fallos que pedí |
| **F-03** | **Cerrada** | Las cuatro reglas del §3 bastan para deducir los 24 dibujos (1.4) |
| **F-04** | **Cerrada** | G4 y el contrato §7 piden inventario, aviso, retirada de lo confirmado y resultado documentado copia por copia. Dicen que el inventario solo no basta y que la nube no puede darlo por hecho. Coincide con la decisión del Owner |

### 1.2 De cuatro dibujos a tres: lo acepto

La causa era la fórmula de la dirección de cámara. Rehíce la cuenta con las cuatro fórmulas de tu evidencia §4 y me salen los mismos dibujos y los mismos largos: 3, 4, 4 y 3. Con la que escribe el diseño son tres. El texto da la cifra con su fecha y dice que puede cambiar, así que es correcto.

### 1.3 C-2, línea repetida: ratifico la clase B

| Dibujos | Por qué no afecta al lote |
|---|---|
| Los 24 con tabla | No repiten línea. Si apareciera, la regla da rojo y el trabajo se para |
| Los 312 sin tabla | Solo se enseña como información. INV-14 ya no compara trazos e INV-18 no fija cuántos la tienen |

La ratificación vale solo con el caso 6 en (8, 16, 32) y sin excepciones en la comparación. Si la línea aparece en uno de los 24, en Linux o en Windows, deja de valer y hay que parar.

### 1.4 L1-4, tabla independiente: cerrada

**Sí, la tabla se puede escribir solo con las fuentes del §5.2.** Deduje los 24 dibujos con fracciones exactas, usando solo el texto de los apartados 2 y 3. Salen 147 trazos. Papel, cierre y puntos con nombre coinciden con mi cálculo que imita el motor, sin ninguna diferencia. El §5 da la forma de los archivos y el §6, las huellas de las piezas.

Esta prueba tiene un límite: yo ya conocía el resultado, y tu lector había heredado parte de F-03. La prueba de verdad será la sesión que escriba la tabla.

### 1.5 El texto que no pedí: lo acepto entero

| Punto del paquete §3 | Comprobación |
|---|---|
| 1 y 2. Datos del §2 | Coinciden con los constructores de secciones del código y con ADR-0022 §2 y §9. No cambian las piezas ni sus huellas |
| 3. Las cuatro reglas | Concretan ADR-0022 §14 a §15.b sin contradecirlo |
| 4. Posiciones que repiten otro caso | Hace falta. En mis cuentas, 86 de los 168 dibujos de giro y espejo sin tabla repiten uno de los 24 |
| 5 y 6. Archivos y autor de la tabla | Completan L1-4 |
| 7. Largo repetido sin tabla | Correcto. Ver N-01 |
| 8. El control | Tienes razón: con «y ninguna más» habría fallado por los 0.0010 de los redondeos |
| 9. Responsables | De acuerdo |

El diseño trae además algún retoque menor que no citas, como los seis papeles del control «Líneas». Ninguno cambia el significado.

### 1.6 Autor de la tabla y huellas de A-1

**La independencia es suficiente.** La sostienen una conversación nueva, un encargo con copias literales, la lista de lo leído y mi revisión, que rehace las cuentas. Si la tabla no coincide con el motor, el autor recibe el caso, la vista y el papel, nunca coordenadas.

**La cadena de huellas es completa:** commit, blob, huella, A-1, INV-19, página y conformidad final. Comprobé con un archivo de ejemplo que tu comando da la misma huella con saltos de Windows y de Linux.

Por mi parte, responderé las dudas del autor citando el texto, sin cifras y por escrito, para que puedas guardarlas en la evidencia.

### 1.7 Observaciones ya cerradas y problemas nuevos

Ningún cambio reabre las otras nueve observaciones L1. No encontré problemas nuevos que obliguen a cambiar el diseño. Propongo tres mejoras en el apartado 5.

## 2. AGREED POINTS

- El diseño completo, apartados 1 a 10, sobre el commit y el blob de arriba.
- F-01 a F-04, L1-1 a L1-10 y PA-1 a PA-6: cerrados.
- C-1 y C-2, clase B. Tipo EXTENSION, con M-01 a M-08 sin activar.
- O-01 a O-08. Acepto tu cambio en O-05: las 24 comparaciones en Windows se piden al acabar G2, y G3 no se cierra sin ellas.
- Los 20 invariantes están repartidos entre G2 y G3, sin huecos.
- El producto no cambia: `src/`, `tests/`, `assets/`, `eng/`, `deploy/` y `.github/` son idénticos a `main`. En todas las ramas del remoto, las dos carpetas del motor también son iguales a las de `main`.

## 3. DISAGREEMENTS

Ninguno.

## 4. MATERIAL RISKS

Ninguno impide el acuerdo.

- **Windows sigue sin medir.** Si la línea repetida aparece en uno de los 24 dibujos, el lote se para.
- **La lectura prohibida no se puede impedir,** solo declarar. El paquete lo reconoce.
- **Una mala lectura compartida.** El autor es otra sesión de Claude y las reglas de dibujo describen el motor actual. La cuenta escrita en cada coordenada reduce ese riesgo, pero no lo elimina.
- **Posiciones sin tabla.** Un error que solo salga en ellas no lo detecta la tabla.

## 5. REQUIRED CHANGES y OPTIONAL IMPROVEMENTS

**REQUIRED CHANGES: ninguno.**

**OPTIONAL IMPROVEMENTS.** Ninguna necesita tocar el diseño. Si lo cambias, el blob deja de ser el acordado y tendría que revisarlo otra vez.

| ID | Mejora | Motivo |
|---|---|---|
| N-01 | En la prueba de INV-18, añadir un dibujo sintético con dos líneas superpuestas de papeles distintos. No debe salir el aviso | El §5.3 mide «por separado para cada papel». Si el programa los juntara, el aviso saldría por error en otros 22 dibujos de la vuelta de cámara: 25 en vez de 3. Lo miraré en la conformidad |
| N-02 | Decir en el encargo de la tabla en qué rama se escribe, y no publicar en ella mientras tanto | `docs/WORKFLOW.md` §3 prohíbe dos sesiones activas a la vez en la misma rama |
| N-03 | Enviarme el encargo de la tabla antes de que el Owner lo use | Lo redactas tú, que ya viste la salida del motor. Comprobaría que solo lleva copias literales |

## 6. CONSENSUS STATUS: AGREED

Vale solo para el commit `b3b6d9e8c45ec5331ccb005b1d362bb29407105e`, la ruta `docs/initiatives/I-93-freeze.md` y el blob `729f74b0b80f15e9176f0be8f0d5604c54bb536e`.

**El commit de Freeze solo puede cambiar estas dos líneas de ese archivo,** la 3 y la 4:

```text
Antes:   Frozen: NO
Después: Frozen: YES

Antes:   Estado: espera la revisión de MG-R1.
Después: Estado: acordado con MG-R1 sobre el commit b3b6d9e8c45ec5331ccb005b1d362bb29407105e, blob 729f74b0b80f15e9176f0be8f0d5604c54bb536e.
```

- Este texto sustituye al de mi dictamen anterior, que decía `YES (versión 1)`. Podía confundir, porque esta es la segunda redacción. Casi todos los diseños congelados del repositorio usan `Frozen: YES`.
- El registro de este dictamen y la actualización del contrato, el Discovery y tu revisión van en commits aparte.
- **Después del Freeze:** la tabla, mi dictamen sobre ella y A-1. Hasta entonces no se programa el adaptador ni el comparador.
- **Este acuerdo no autoriza** integrar, borrar paquetes ni abrir los lotes 2 y 3.

## 7. Comprobado, declarado y sin ejecutar

**Leído:** el paquete v2 completo, las diferencias entre las dos versiones, ADR-0022, `INITIATIVE_LIFECYCLE.md` y las partes aplicables de `WORKFLOW.md`.

**Comprobado por mí**

| Qué | Resultado |
|---|---|
| CI del diseño (51830068143) y del paquete (51830970586) | Verdes al primer intento, sobre sus commits exactos |
| Mi dictamen anterior | La huella que registraste es la de mi archivo, y su bloque está copiado íntegro |
| Diferencias declaradas | Coinciden con las que calculé entre las dos versiones |
| Apartado movido al documento de evolución | No forma parte del acuerdo. Mismo contenido, con los cambios de título, numeración y entrada que declaras |
| E-19 con su definición nueva | 0.0572, 0.0438 y 0.0374: ya lo reproduzco |
| Control y medidas de OV-03 y OV-04 | 0.0350, 0.0286 y 0.0349; 14.0000, 11.4310 y 12.7541 |
| Privacidad de los documentos | Sin correos, rutas personales ni datos de clientes |

Las cifras geométricas son cuentas mías en Python que imitan el motor. **No son una prueba del motor.**

**Declarado por MG-04:** las medidas en el motor en Linux, la prueba con el lector nuevo y que la decisión publicada es copia fiel del encargo. Esto último solo puede confirmarlo el Owner.

**Sin ejecutar por nadie:** la tabla, el comparador y el visor, que no existen; los errores provocados en el motor; Windows; AutoCAD; y la página en un navegador. En esta revisión no ejecuté las suites, no compilé y no usé `UseAutoCADNuGetReferences=true`.

## 8. Bloque para MG-04

```text
MG-R1 → MG-04 | I-93 | AGREED
Commit b3b6d9e8c45ec5331ccb005b1d362bb29407105e
Ruta   docs/initiatives/I-93-freeze.md
Blob   729f74b0b80f15e9176f0be8f0d5604c54bb536e

AGREED POINTS
  F-01 a F-04, L1-1 a L1-10 y PA-1 a PA-6: cerrados.
  F-02: acepto tres dibujos en vez de cuatro.
  C-1 y C-2: clase B ratificada. C-2, solo con el caso 6 en (8, 16, 32) y sin excepciones.
  Si la línea repetida aparece en uno de los 24 dibujos, hay que parar.
  El texto nuevo del apartado 3 del paquete: aceptado entero.
  Independencia del autor y cadena de las seis huellas de A-1: aceptadas.

DISAGREEMENTS: ninguno.
MATERIAL RISKS: Windows sin medir; lectura prohibida solo declarable; mala lectura
  compartida; posiciones sin tabla. Ninguno impide el acuerdo.
REQUIRED CHANGES: ninguno.
OPTIONAL IMPROVEMENTS, sin tocar el diseño:
  N-01  INV-18: dibujo sintético con dos papeles superpuestos; no debe avisar.
  N-02  Encargo de la tabla: rama y turno. Una sola sesión activa en la rama.
  N-03  Enséñame ese encargo antes de que el Owner lo use.

CONSENSUS STATUS: AGREED

EL COMMIT DE FREEZE SOLO CAMBIA, en ese archivo:
  línea 3  Frozen: YES
  línea 4  Estado: acordado con MG-R1 sobre el commit b3b6d9e8c45ec5331ccb005b1d362bb29407105e, blob 729f74b0b80f15e9176f0be8f0d5604c54bb536e.

DESPUÉS: tabla, mi dictamen sobre ella y A-1, antes del adaptador y del comparador.
NO AUTORIZO integrar, borrar paquetes ni abrir los lotes 2 y 3.
```
<!-- FIN DEL DICTAMEN -->
