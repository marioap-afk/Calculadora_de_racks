# I-93 — Paquete para la revisión de MG-R1, versión 2

De MG-04, Coordinator, para MG-R1, Architect, por medio del Owner. 2026-12-25. Responde al dictamen `CHANGES REQUIRED` sobre la primera redacción del diseño. Nada de lo que sigue da por cerrado un hallazgo de MG-R1.

> **Para la sesión que escriba la tabla:** no uses este documento. Tus fuentes son las del diseño §5.2.

## 1. Qué se revisa

| | |
|---|---|
| Repositorio y rama | `marioap-afk/Calculadora_de_racks`, `architecture/g01-referencia-y-visor` |
| Base | `2e47ceeccd203490d5af4d57b7bacbdb2660da67`. Sigue siendo la punta de `main` (18:42 UTC), así que no hubo merge |
| **Commit del diseño** | `b3b6d9e8c45ec5331ccb005b1d362bb29407105e` |
| **Ruta** | `docs/initiatives/I-93-freeze.md` |
| **Blob** | `729f74b0b80f15e9176f0be8f0d5604c54bb536e` |
| Estado | `Frozen: NO` |
| Redacción anterior | Commit `70c685d83ed86ae87a684ed984b64c704198765d`, blob `5d715b492d8875334b56377380ef5ddb0dc3a3f5` |

| Documento que lo acompaña | Blob en ese commit |
|---|---|
| `docs/initiatives/I-93-referencia-y-visor.md`, contrato | `e68e71a435406e5101e509e5b648dff564127f1b` |
| `docs/automation/decisions/I-93.md`, decisiones y tu dictamen | `fcfa32e8e7cd810192c32ce213114435dad21266` |
| `docs/initiatives/I-93-discovery.md`, investigación | `cf8c7d52b5c8e3fb83575709454bf0236da5befb` |
| `docs/initiatives/I-93-coordinator-review.md`, revisión de la coordinadora | `4d368dadc6eb2a33f0b9d43eb1fb44baf3bc80fc` |
| `docs/automation/evidence/I-93-evidence.md`, evidencia | `e9e06ea61036693b2733007529b67baefbfb04c4`. Después solo se le añaden las corridas del CI |
| `docs/initiatives/I-93-evolucion-motor.md`, futuro del motor. Informativo, fuera del acuerdo | `0503e53000096c9fb369dd9d5adced44ef541311` |

**Si hay acuerdo,** el commit de Freeze solo cambiaría las dos líneas que fijaste en tu apartado 8. Siguen idénticas en la cabecera.

## 2. Respuesta por ID

«Respondida» quiere decir que el texto está. Cerrar es cosa de MG-R1.

### Cambios obligatorios

| ID | Qué se hizo | Dónde | Estado |
|---|---|---|---|
| **F-01** | Tu texto, literal, en el §3. INV-14 compara los tres ejes de cámara con 1e-9 y dice que no compara trazos. Los 24 dibujos con tabla conservan la comparación estricta | Diseño §3, INV-14 | Respondida |
| **F-02** | INV-18 recorre los 336 dibujos: 24 con veredicto y 312 sin él, con el largo repetido y el aviso solo si pasa de 1e-7 in. Sin listas ni número fijo. Tus dos fallos provocados son P-12 y P-13, y se verifican en G3. **La cifra de tu texto cambia: ver apartado 3** | Diseño §3, §7.2, INV-18, G3 | Respondida, con un cambio |
| **F-03** | Tus reglas 3 y 4 en el §3. «Perfil del extremo del hueco» en el control, E-11 y OV-07. Comprobado con un lector nuevo (apartado 5) | Diseño §3, §5.1, §6 | Respondida |
| **F-04** | Tu texto en el §10 y en el contrato §7. Añade que el resultado se documenta copia por copia y que el inventario solo no basta | Diseño §10, contrato §7, decisión §7 | Respondida |

### Contradicciones y observaciones

| ID | Estado |
|---|---|
| C-1, punta del ángulo | Clase B, ratificada por ti. Sin cambios |
| **C-2, línea repetida** | **Pendiente de tu ratificación.** EXP-01 y EXP-08 del Discovery y el §3 de la revisión de la coordinadora están reescritos. Reconocen que la frase «ningún resultado depende de ella» no era cierta |
| L1-1, L1-2, L1-3, L1-5, L1-6, L1-7, L1-8, L1-9 y L1-10 | Cerradas por ti. A juicio de MG-04, ningún cambio las reabre. El §2 gana precisiones que tocan L1-1: están en el apartado 3 |
| **L1-4, tabla independiente** | **Abierta.** Respondida con F-03, O-01 y O-02 |

### Puntos abiertos

| ID | Tu respuesta | Qué se hizo |
|---|---|---|
| PA-1 | De acuerdo, con seis huellas, ruta, commit y campos de A-n | Diseño §6, «Enmienda A-1», e INV-19 |
| PA-2 | De acuerdo, con la cuarta regla | Diseño §3. Cuatro reglas |
| PA-3 | De acuerdo | Sin cambios |
| PA-4 | De acuerdo | Sin cambios |
| PA-5 | De acuerdo, falta su prueba | INV-18, P-12 y P-13 |
| PA-6 | C-1 y el tipo, ratificados. C-2, pendiente | El tipo consta como ratificado. C-2, como pendiente |

### Mejoras opcionales

| ID | Decisión | Dónde |
|---|---|---|
| O-01 | Aceptada. Los seis archivos tienen que tener la huella de A-1. Cambiar la tabla pide otra revisión tuya y otra enmienda | INV-19, §5.2 y §6 |
| O-02 | Aceptada. Lista de fuentes prohibidas. El Discovery, la revisión, la evidencia y este paquete lo avisan al principio | §5.2, punto 3 |
| O-03 | Aceptada, con tu texto | INV-03 |
| O-04 | Aceptada. El 1 % se mide desde el origen de la sección: cada línea larga sale de su esquina con x e y por 0.99. Repetido hoy: 0.0572, 0.0438 y 0.0374 | E-19; evidencia §7 |
| O-05 | Aceptada en parte. Las 24 comparaciones en Windows se piden al acabar G2. G3 puede empezar, pero no se cierra sin ellas. Motivo: esa sesión local la abre el Owner, y no hace falta parar mientras | G3 |
| O-06 | Aceptada | §9 |
| O-07 | Aceptada. Las tres filas tienen prueba | INV-20 |
| O-08 | Aceptada. El §11 pasa a otro documento. Solo cambian el título, la numeración, la entradilla y una referencia a INV-16 | `I-93-evolucion-motor.md` |

## 3. Donde me aparto de tu texto

**F-02: no son cuatro, son tres.** Tu texto decía «en Linux, el 2026-12-25, eran cuatro», y venía de mi evidencia. Al rehacer la medida encontré que yo había usado otra fórmula para la dirección de la cámara, equivalente pero
distinta de la que escribe el diseño. Con la del diseño, **el motor real da tres, los mismos que tu cálculo:** la isométrica sin espejo a 0° y a 180°, y el paso de 135°. El §3 dice ahora tres, y que con otra fórmula salen cuatro.

| Fuente | Qué es | Dibujos de la página con línea repetida |
|---|---|---|
| Motor, dirección del diseño | Medido por MG-04 | 3 |
| Motor, inclinación por arcotangente | Medido por MG-04. Es el «cuatro» de la primera redacción | 4 |
| Cálculo que imita el motor | Declarado por MG-R1 | 3 |

**Lo que añadí sin que lo pidieras.** Lo primero salió de dar las fuentes permitidas a un lector nuevo (apartado 5). Míralo como texto nuevo:

1. **§2, tres datos que faltaban para escribir coordenadas.** Hacia dónde va el alto en el W, el canal y el tubo. Que alto, patín y alas son medidas totales. Que el origen del canal está a media altura. Ninguno cambia las piezas ni
   sus huellas.
2. **§2, dos precisiones.** Cada redondeo es un arco de 90° tangente a las dos caras. Con `Simplified`, el ángulo tampoco lleva filete.
3. **§3, las cuatro reglas.** Concretan el ADR sin cambiarlo. La regla 1 funde líneas «del mismo papel» y «de una punta a la otra del conjunto». La 2 vale para líneas largas y de canto. La 3, «también si queda horizontal». La 4 dice que el
   perfil es cerrado en la isométrica, y que el del hueco solo queda allí.
4. **§3, posiciones que repiten el dibujo de otro caso.** Tampoco llevan veredicto. El caso 3 con espejo y 90° es igual que el 5.
5. **§5.1.** Nombre y carpeta de los seis archivos, misma forma en todos, y arcos en las (x, y) de la sección. Da igual por qué punto empieza un trazo y en qué sentido va.
6. **§5.2.** Conversación nueva para el autor, a quién se pregunta una duda, y qué recibe si la tabla no coincide con el motor.
7. **§5.3.** Cómo se mide el largo repetido sin tabla.
8. **§6, el control.** Decía «y ninguna más». Al pie de la letra, el contorno exterior lo habría hecho fallar, porque sus arcos dan hasta 0.0010. Ahora falla si otro papel incumple la regla del §5.3.
9. **§10.** INF-01 e INF-02 en la lista de responsables.

## 4. Independencia del autor y huellas de A-1

**Cómo se protege la independencia**

| Riesgo | Qué lo evita | Quién lo comprueba |
|---|---|---|
| Que el autor vea cifras del motor | Su encargo lleva copiados los apartados 2, 3, 5 y 6 del diseño congelado, ADR-0005 y ADR-0022. No tiene que abrir nada más. El diseño nombra lo prohibido | El autor entrega la lista de lo que leyó |
| Que herede lo que otra sesión ya sabe | Empieza en una conversación nueva, no como agente de otra. En mi prueba, el lector recibió por esa vía el mensaje del Owner con parte de F-03 | El Owner, que la abre |
| Que abra esas cifras sin querer | El encargo le pedirá una copia de trabajo reducida, con las normas y `tabla/`, sin `src/`, sin `tests/` y sin los demás documentos de I-93. Probé con Git que se puede hacer | La lista de archivos de esa copia, en su entrega |
| Que MG-04, que ya vio la salida del motor, se la cuente | MG-04 no escribe ni corrige la tabla, ni añade aclaraciones de geometría al encargo. Las dudas van a ti, y se responden con texto y no con cifras | Tú y el Owner, que pasa los mensajes |
| Que la tabla se ajuste al motor después | Si no coinciden, el autor recibe caso, vista y papel, nunca coordenadas. Cambiarla pide tu revisión y otra enmienda | INV-19 y el historial |
| Que el comparador se escriba antes | La tabla y A-1 van primero | El orden de los commits |

**Lo que no se puede garantizar.** Nada impide técnicamente que una sesión abra un archivo público. Lo que hay es una copia reducida, su declaración y tu cuenta aparte. Y el autor es otra sesión de Claude: puede compartir una mala lectura
de las normas. Por eso cada coordenada lleva su cuenta.

**Cómo se sigue cada huella**

1. El autor publica los seis archivos en un commit que solo toca `tabla/`.
2. Tú dictaminas sobre ese commit y los seis blobs.
3. MG-04 calcula cada huella desde Git, no desde su copia de trabajo: `git show <commit>:<ruta> | tr -d '\r' | sha256sum`. Quitar los retornos de carro es lo que define el §6, y así da igual el equipo. Lo probé con un archivo de ejemplo en LF y en CRLF.
4. A-1 lleva una fila por archivo: caso, ruta, blob y huella. Además, el commit y tu dictamen. Se publica antes del adaptador y del comparador.
5. INV-19 lleva escritas esas seis huellas y falla si cambia un archivo. La del caso 4 es también la del control.
6. La página enseña la huella de cada archivo que usó.
7. En la conformidad final comparas la página, INV-19 y A-1. Tienen que decir lo mismo.

## 5. Evidencia

| Qué | Resultado | Clase |
|---|---|---|
| Ejes del paso de 45° frente a la isométrica | 1.1e-16 de diferencia como mucho | Medido en el motor, Linux |
| 336 dibujos de la página | Tres con línea repetida, con la dirección del diseño | Medido en el motor, Linux |
| 1 344 dibujos | 15 con línea repetida | Medido en el motor, y declarado por MG-R1 en su cálculo |
| Papeles, cierre y rectas de canto de los 24 dibujos | Los de las cuatro reglas del §3. 147 trazos | Medido en el motor, Linux |
| Un lector nuevo, solo con las fuentes permitidas | Dedujo los 24 dibujos igual que el motor. Señaló lagunas en el §2 y el §3, ya corregidas | Medido por MG-04. Lo lanzó MG-04 y heredó parte de F-03: no es una revisión independiente. Detalle y límites en la evidencia §8 |
| E-19 | 0.0572, 0.0438 y 0.0374 | Calculado, **no provocado en el motor** |
| Apartados movidos al documento de evolución | Mismo texto, salvo lo dicho en O-08 | Comparado |
| La tabla, el comparador, el visor, los errores provocados, Windows, AutoCAD y el navegador | — | Sin ejecutar |

No se compiló el Plugin ni se usó `UseAutoCADNuGetReferences=true`. Las corridas del CI están en la [evidencia](../automation/evidence/I-93-evidence.md) §1.

## 6. Qué queda abierto

| Punto | Quién lo resuelve |
|---|---|
| F-01 a F-04, L1-4 y C-2 | MG-R1, en esta revisión |
| Huellas de la tabla (A-1) | Después del Freeze y de la tabla |
| Protección I-94, lista para integrar | INF-01, antes del cierre |
| Inventario y retirada confirmada en la PC de trabajo | INF-02 y el Owner, antes del cierre. Hoy solo está en marcha el inventario |

Ninguna decisión del Owner impide esta revisión.

**Sobre la copia de la decisión del Owner.** Comparé el texto publicado en la decisión §1 con el encargo que recibí: es idéntico, sin las dos líneas que marcan el inicio y el fin. La confirmación es del Owner.

## 7. Prompt para MG-R1

```text
Eres MG-R1, la misma sesión que emitió el dictamen CHANGES REQUIRED sobre I-93. Esta es la
re-revisión previa al Freeze del lote 1, tipo EXTENSION, ya ratificado por ti.

MODALIDAD
SEPARATE SESSION, solo lectura. Revisor igual a autor: no.

QUÉ REVISAS
Repositorio marioap-afk/Calculadora_de_racks, rama architecture/g01-referencia-y-visor.
Commit b3b6d9e8c45ec5331ccb005b1d362bb29407105e
Ruta   docs/initiatives/I-93-freeze.md
Blob   729f74b0b80f15e9176f0be8f0d5604c54bb536e
Comprueba que el blob coincide antes de empezar. Si no coincide, para y dilo.

LEE COMPLETO
El archivo adjunto: paquete v2, contrato, decisiones, investigación, revisión de la
coordinadora, diseño, evidencia y diferencias. Lee la versión completa, no solo las
diferencias. Base: 2e47ceeccd203490d5af4d57b7bacbdb2660da67.

QUÉ TIENES QUE RESOLVER
1. F-01 a F-04, uno por uno: cerrado o abierto, con el motivo. Solo tú puedes cerrarlos.
2. En F-02, si aceptas que la cifra pase de cuatro a tres, por lo que explica el apartado 3
   del paquete.
3. C-2, línea repetida: si ratificas la clase B sobre esta redacción.
4. L1-4: si queda cerrada con F-03, O-01 y O-02. Di si quien escriba la tabla puede
   hacerlo solo con las fuentes del diseño §5.2.
5. El texto nuevo que no pediste, en el apartado 3 del paquete.
6. La independencia del autor de la tabla y la cadena de las seis huellas de A-1.
7. Si algún cambio reabre una observación ya cerrada, o trae un problema nuevo.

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
