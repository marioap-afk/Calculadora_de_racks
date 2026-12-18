---
schema: rackcad-initiative/v2
id: I-79
title: Torres de picking — propuesta y Lote 1, el corte de la torre
type: feature
status: claimed
workflow: V2
conceptual_initiative: I-79
delivery_unit: I-79-L01 (Lote 1; una página «Torre de picking» en la ventana RackCad que describe el corte de la torre, cuenta las posiciones por nivel e inserta la vista lateral como esquema suelto)
archetype: EXTENSION
materiality: []
branch: feature/i79-torres-de-picking
base_branch: main
priority:
size:
depends_on: [I-64, I-36]
conflicts_with: []
hot_files: [docs/ROADMAP.md, src/RackCad.UI/VentanaRackCad/RackCadWindowViewModel.cs, src/RackCad.UI/VentanaRackCad/RackCadWindowView.xaml]
coordination_strategy: rama propia desde main (bc4b0e80); código nuevo en carpetas PickTower; en la ventana solo se añade (una página, una tarjeta de «Nuevo», una puerta); el editor clásico no gana funciones (ADR-0052)
context_packs: [ui-editors, autocad-plugin]
consumes: [la ventana RackCad y sus puertas (I-64, ADR-0052), el patrón de la página «Perfil estructural» (I-64, séptima tanda)]
extends: []
introduces: ["Torre de picking (corte): diseño, reglas, cuenta de posiciones y esquema lateral", "Página «Nuevo › Torre de picking»", "RACKTORRE y RACKTORREINSERTAR"]
discovery_ref: docs/initiatives/I-79-torres-de-picking.md §2
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-79-torres-de-picking.md §11
decision_refs: [docs/automation/decisions/I-79.md, docs/automation/decisions/I-74-L15.md]
evidence_ref: docs/initiatives/I-79-torres-de-picking.md §12
automation_state_path:
requires_ci: true
requires_plugin_build: true
requires_autocad: true
requires_owner_decision: false
requires_owner_validation: true
automation:
  enabled: false
  auto_merge: false
  max_attempts: 3
---

# I-79 — Torres de picking

Proceso corto (CD-L03-05): **este es el único documento de la iniciativa y de su Lote 1**, con pruebas automáticas, una sola revisión al final y la
validación del Owner. Decisiones: [decisiones](../automation/decisions/I-79.md).

Las §1 a §7 son la **propuesta** (qué es una torre, qué se reutiliza, qué falta, modelo, vistas y lotes). Las §8 a §12 son el **contrato del Lote 1**.
Sin nombres de clientes ni precios: lo citado de cada proyecto está en notas locales, fuera del repositorio.

## 1. Objetivo

Que RackCad dibuje y cuente las **torres de pickeo** de los proyectos del Owner, que hoy se dibujan a mano con bloques. Es el sistema del que RackCad
tiene menos contexto, así que la iniciativa empieza por una propuesta y un primer lote pequeño que ya sirve solo.

## 2. Qué es una torre de pickeo (lo revisado)

Se revisaron, en copias y solo para leer, los planos de varios proyectos de torre, un plano genérico de referencia y tres solicitudes de cotización
(RFP), y se buscó en la web cómo se diseñan los *pick tunnels* y *pick modules*.

**El corte (vista lateral, en el sentido del flujo).** Un **bloque de carriles a cada lado** y en medio un **túnel de picking** a nivel de piso:

- el túnel mide de 5 a 8.5 m de ancho y unos 2.20 m libres de alto; la gente pickea a mano dentro de él;
- encima del túnel hay una **viga** (perfil I de 12" a 18", o una viga aligerada, o un marco rígido de dos columnas y viga W), y sobre la viga se paran
  **cabeceras sobre viga** (42" de fondo, de 60" a 140" de alto);
- los bloques de los lados son **cabeceras para pickeo** de 50" de fondo y unos 240" de alto, con el poste reforzado hasta 120": es la cabecera
  estructural de I-72 (poste de canal CPS 4", placas M, celosía de ángulo, placa base soldada); entre cabecera y cabecera van separadores
  (47", 39", 36 5/16", 19"), como en el Dinámico;
- en la orilla del túnel va un **poste todo reforzado**.

**Los niveles.** Cada nivel lleva carriles de un tipo, a uno o a los dos lados:

| Nivel | Lo habitual | Fondo | Se carga | Se descarga |
|---|---|---|---|---|
| 1 (piso) | Dinámico «fácil limpieza» con terminación a piso, o **célula de picking** (cama de push back sin pendiente) | 3 a 5 | montacargas, por la cara de afuera | a mano, dentro del túnel |
| 2 y 3 | **Push Back** («reverse flow»), desde las dos caras; o Dinámico | 3 a 9 (Push Back), 8 a 14 (Dinámico) | por la cara de afuera | por la misma cara (Push Back) |
| Último | **Dinámico pasante** de lado a lado, a veces con Push Back en los frentes de orilla | 8 a 18 | por la vista posterior (carga) | por la vista frontal (descarga) |

En las caras del túnel suele ir **carton flow** (repisas inclinadas para cajas).

**A lo largo de la torre (vista frontal).** Frentes de unos 45"; cada tanto un frente más ancho con **escalera marina** (pasillo de célula) y
**aberturas** de unos 5 m (túnel transversal) con viga encima. Arriba puede haber un **paso de gato**: extensión de cabecera, ángulo de soporte, piso
de lámina y barandal.

**La seguridad.** Defensas de montacargas, botas, protectores laterales, desviadores de entrada, red sobre el túnel.

**Cómo se dibuja y se cotiza hoy.** Una vista lateral por cada configuración de frente («frente inicial y final», «frente subsecuente») con las
cabeceras numeradas por tipo; vista frontal (descarga) y posterior (carga); una planta por nivel con «N POSICIONES»; planos de instalación con los
frentes numerados a la izquierda y a la derecha. Se cotiza **por posición**, nivel por nivel (tabla Nivel / Lado / Tarima / Tipo / Frentes / Fondo /
Total), más la lista de piezas por torre. El proyecto más reciente ya usa piezas de RackCad (la cabecera estructural de I-72, laterales de Push Back,
perfiles AISC de I-36), pero compuestas a mano.

**Lo que dice la web y la norma** (para los lotes de accesos y seguridad, no para el Lote 1):

- *Pick tunnel* y *pick module*: páginas de producto de fabricantes de racks (Frazier, Interlake Mecalux): túnel a nivel de piso dentro de racks
  densos, reserva arriba en dinámico (FIFO) o Push Back (LIFO), red sobre el túnel; pisos de rejilla, lámina o tablón; escaleras y puertas de tarima.
- Barandal: OSHA 1910.29 (42" ± 3", pasamanos intermedio, rodapié ≥ 3.5"), <https://www.osha.gov/laws-regs/regulations/standardnumber/1910/1910.29>;
  NOM-001-STPS-2008 §7.8.1 (≥ 90 ± 10 cm; altura libre ≥ 2.00 m).
- Escaleras y escalas: OSHA 1910.23 y 1910.25 (30° a 50°, peralte ≤ 9.5"); NOM-001-STPS-2008 §7.5 y §7.7.1 (ancho ≥ 56 cm; escala ≥ 40 cm, jaula
  desde 2.00 m).
- Trabajo en altura: NOM-009-STPS-2011 (más de 1.80 m). Protecciones y malla trasera arriba de 1.8 m: NOM-006-STPS-2023.
- Cargas de piso: IBC 1607.1 (plataformas 60 psf; pasarelas 40 psf más 300 lb). EN 15512 excluye el dinámico y el Push Back.

## 3. Qué se reutiliza de RackCad

| Pieza de la torre | Lo que ya existe | Cómo se usa |
|---|---|---|
| Cabecera para pickeo, cabecera sobre viga, poste | Cabecera estructural y plantillas de cabecera (I-72, I-76) | Una plantilla por tipo de cabecera de la torre; la sobre viga, con base sobre la viga |
| Viga del túnel, marco rígido | Perfiles estructurales AISC (I-36) | Perfil W/IPR elegido del catálogo |
| Nivel de Dinámico, célula de picking | Dinámico (diseño, cama de rodillos, separadores, frenos N-1) | Cada carril de Dinámico es un tramo del Dinámico; la célula, una cama sin pendiente |
| Nivel de Push Back | Push Back (I-42: hueco, sentido) | Cada carril de Push Back es un tramo del Push Back |
| Cuentas y BOM | Variables (I-74) y BOM calculado (I-77) | Posiciones por nivel y piezas de la torre como métricas y partidas |
| Barandal, poste de barandal, piso | Entrepiso selectivo y barandal (I-75) | Base para los accesos, junto con el mezzanine de I-78 |
| Vistas | Proyección de vistas (I-55), plantillas de dibujo (I-76) | Lateral, frontal y planta |

## 4. Qué falta

1. **La torre como sistema**: niveles de tipos distintos sobre una misma estructura, con un túnel en medio.
2. **El túnel**: la viga y las cabeceras sobre viga.
3. **La célula de picking** y el **carton flow** en las caras del túnel.
4. **A lo largo**: frentes, aberturas (túnel transversal) y pasillos con escalera; frentes con distinta configuración en un mismo nivel.
5. **Accesos**: escalera marina, paso de gato, barandal con intermedio y rodapié.
6. **Seguridad** propia de la torre: red sobre el túnel, malla trasera.
7. **La tabla de posiciones** por nivel, como la de las RFP (sin precios).

## 5. Modelo propuesto

- **El corte** (Lote 1): bloque izquierdo, túnel (ancho, alto libre, peralte de la viga), bloque derecho y los niveles; cada nivel con su elevación,
  su fondo por posición y un carril por lado (tipo, posiciones de fondo y lado por el que se carga). Un carril que pasa el túnel solo puede ir arriba
  de la viga.
- **La torre** (Lote 2 en adelante): el corte, los frentes y las aberturas a lo largo, y para cada carril un diseño del sistema que ya existe
  (Dinámico o Push Back), de modo que las camas, los frenos y su BOM no se repiten. La estructura sale de plantillas de cabecera (I-76) y de perfiles
  (I-36).
- **Persistencia**: un `RackSystemKind` nuevo al final del enum, con su DTO versionado y su prueba de ida y vuelta, cuando la torre se guarde como
  rack (Lote 2). Ahí va el ADR «qué es una torre en RackCad».

## 6. Vistas

Lateral (el corte, una por configuración de frente), frontal de descarga y posterior de carga, planta por nivel con sus posiciones, y la tabla de
posiciones por nivel. La lateral esquemática es el Lote 1; las demás llegan con la estructura real.

## 7. Lotes y orden

| Lote | Qué | Por qué en ese orden |
|---|---|---|
| **L01 — El corte** (este) | Página «Torre de picking»: el corte, la cuenta de posiciones por nivel y total, y la vista lateral esquemática como bloque suelto | Fija qué es una torre sin tocar nada guardado; ya sirve para cotizar por posición |
| L02 — A lo largo | Frontal de cada cara, planta de cada nivel y tabla de posiciones, como bloques sueltos ([contrato](I-79-L02-vistas-a-lo-largo.md)) | Son los planos con los que se cotiza; salen del corte y no se guardan |
| L03 — La estructura | En la lateral: cabeceras para pickeo, separadores, poste de orilla, viga del túnel y cabeceras sobre la viga, con bloques provisionales; tabla de piezas ([contrato](I-79-L03-la-estructura.md)). La viga como perfil (I-36) pasa al L04 (D-19) | Sobre las vistas del L02, sin guardar |
| L04 — La torre guardada | `RackSystemKind`, su envoltura en cada vista y su documento; el nombre automático, la lista de la ventana, el BOM y la copia; ADR-0073 ([contrato](I-79-L04-la-torre-guardada.md)) | Cuando el contenido de la torre esté asentado (D-10); se partió en dos (D-24) |
| L05 — La torre en la ventana | Reabrir la torre en la página y actualizarla en su lugar | Necesita la torre guardada |
| L06 — Los niveles con sus camas | Cada carril con las piezas del Dinámico o del Push Back; célula de picking; su BOM | Reutiliza lo que ya existe, sobre la torre guardada |
| L07 — Aberturas y frentes distintos | Aberturas, pasillos con escalera, frentes distintos en un nivel | Necesita la torre guardada |
| L08 — Seguridad | Defensas, botas, protectores, desviadores, red sobre el túnel, malla trasera | Sobre la estructura completa |
| L09 — Accesos | Escalera marina, paso de gato, barandal; **compartido con el mezzanine de I-78** | Ver §7.1 |
| L10 — Cotización | Variables (I-74) y partidas (I-77) de la torre; la viga del túnel como perfil del catálogo, con su peso (D-30) | Al final, con todo lo que se cuenta |

La tabla se revisó el 2026-12-18 por la orden nocturna del Owner ([decisiones](../automation/decisions/I-79.md) D-10): lo que no se guarda va antes
que la torre como sistema guardado. La tabla de posiciones, antes en el último lote, pasó al L02. Con el Lote 4, la torre como rack se partió
en dos (D-24) y los lotes siguientes se recorrieron uno.

### 7.1. Lo que la torre y el mezzanine (I-78) deben compartir

Los dos tienen **piso elevado, escalera o escala, barandal (pasamanos, intermedio, rodapié y poste) y pasarela**. La propuesta es una sola pieza
para cada uno, en `Systems/Shared`, con los valores por defecto de la norma (§2), que consuma el primero que llegue y la otra iniciativa reutilice. La
rama de I-78 solo tiene su reclamo (larguero de un solo lado en el Selectivo); no hay ideas suyas que duplicar todavía. El barandal y su poste por
poste de I-75 son el punto de partida.

**Actualización (2026-12-18, Lote 3).** La rama de mezzanines (`feature/i78-l02-mezzanine`) ya publicó esas piezas en
`Systems/Shared/Access/`, con su ADR-0072: barandal, escalera, escala marina, piso y puerta de tarima. El L09 (antes L08) las tomará de esa rama con un
`merge --no-ff` de `b154fa494` (o de la punta que la sesión de mezzanines indique entonces), sin copiarlas.

## 8. Lote 1 — Qué hace

1. **«Nuevo › Torre de picking»** en la ventana RackCad abre una página nueva; también la abre la orden **RACKTORRE**.
2. En la página se describe **el corte**: nombre, frentes, alto de la carga, fondo de los bloques izquierdo y derecho, y el túnel (ancho, alto libre y
   peralte de la viga).
3. Una **tabla de niveles**: elevación, fondo por posición y, a cada lado, el tipo de carril (vacío, Dinámico, Push Back o Célula de picking) y sus
   posiciones de fondo. «Agregar nivel» y «Quitar».
4. La página **cuenta las posiciones**: por nivel (izquierda + derecha, por frente y por los frentes) y el total de la torre; y dice qué no cabe.
5. Una **vista previa** de la lateral esquemática: postes, viga del túnel, tarimas por nivel, el sentido del flujo y textos con cada nivel y sus
   posiciones.
6. **«Insertar en el dibujo…»** (orden RACKTORREINSERTAR) pide el punto en AutoCAD y dibuja ese mismo esquema como un **bloque suelto, sin datos de
   rack**, igual que «Perfil estructural»: no sale en la lista de racks, no se reabre y un «U» lo deshace.

**Reglas** (cada una con su mensaje):

- las elevaciones suben de nivel en nivel;
- un carril de un nivel que queda bajo la viga del túnel no puede entrar al túnel: su largo (posiciones × fondo por posición) cabe en su bloque;
- arriba de la viga, el largo de los dos carriles juntos cabe en el fondo total de la torre;
- números positivos donde hace falta; un carril vacío no lleva posiciones.

## 9. Lote 1 — Fuera

- Nada se guarda: ni rack, ni registro, ni `RackSystemKind`. El esquema es un bloque suelto.
- La estructura real (cabeceras, viga, separadores), las camas, el BOM, las vistas frontal y de planta, los frentes distintos dentro de un mismo
  nivel, la seguridad y los accesos: lotes 2 a 7.
- El editor clásico (ADR-0052).

## 10. Lote 1 — Puntos que toca

| Proyecto | Archivos |
|---|---|
| Domain | Nuevos: `Systems/PickTower/` (el diseño del corte, valores puros) |
| Application | Nuevos: `Systems/PickTower/` (reglas, cuenta y esquema), `VentanaRackCad/PickTowerDoor.cs` (la puerta). Se añade: `PickTower` al final de `RackCadClassicAction`, `PickTower` al final de `RackCadShortcutTarget`, RACKTORRE en `RackCadHelpCommands` |
| UI | Nuevos: `VentanaRackCad/PickTowerPage*`, `RackCadWindowViewModel.PickTower.cs`. Se añade: la página, la tarjeta y la marca de la petición en `RackCadWindowViewModel.cs`, el hueco de la página en `RackCadWindowView.xaml(.cs)`, el atajo, la ayuda |
| Plugin | Nuevos: `RackTorreCommands.cs` (RACKTORRE, RACKTORREINSERTAR), `VentanaRackCad/RackCadRackDoorPort.PickTower.cs`, `Drawing/PickTower/` (el bloque) |
| Pruebas | Nuevas: reglas, cuenta y esquema (Core); la puerta (Core); la página (UI). Se añade: el cubo `PickTower` a `NamespaceFolderGuardTests` (el sistema nuevo tiene su fila aquí, como pide `docs/guias/agregar-un-sistema.md` §0.bis) y las órdenes nuevas a los censos |

**Coordinación.** I-74-L24 toca la página de plantillas y I-78 el larguero del Selectivo: ninguno de esos archivos. Los archivos de la ventana
(`RackCadWindowViewModel.cs`, `RackCadWindowView.xaml`, los censos) solo reciben renglones nuevos; si otra rama también añade, el choque es de texto.

## 11. Lote 1 — Pruebas y validación

- **Core**: reglas (cada mensaje), cuenta de posiciones, esquema (postes, viga, tarimas y textos en su lugar), la puerta y sus textos; suite Core
  completa en local.
- **UI**: la página (campos, tabla, cuenta, botón y respuestas), la tarjeta, RACKTORRE y la ayuda; suite UI completa en el CI.
- **Owner Validation**: con el DLL Debug del Candidato y una guía corta. No la ejecuta ni la aprueba la sesión.

## 12. Resultado

**READY FOR OWNER VALIDATION** (2026-12-18).

- **Candidato:** `0e382412dd4b2096e0b452637ad9a697f7f3525f`.
- **DLL Debug:** `D:\i79-ov\src\RackCad.Plugin\bin\Debug\net8.0-windows\RackCad.Plugin.dll`, compilado en una copia aparte del repositorio
  en ese commit. SHA-256 `580A2175D8706F10C27886BEADB12A46F44C5E9B44E1FD13573E92C843F868B7`.
- **Guía:** [I-79-L01-ov-guide.md](../automation/evidence/I-79-L01-ov-guide.md), siete casos.
- **Pruebas:**

  | Comprobación sobre el Candidato | Resultado |
  |---|---|
  | Núcleo completo (sin Legacy), en local | 22902 correctas, 0 fallos, 403 omitidas |
  | Página y censos de la ventana, en local | 21 de la página y los censos de la ayuda y de «Nuevo», correctas |
  | CI del Candidato (incluye la ventana completa) | ejecución 50244115118, correcta en los 4 trabajos |

- **Revisión independiente:** sin bloqueantes. Lo que encontró se corrigió o se aceptó con su motivo ([decisiones](../automation/decisions/I-79.md) §5).
- **Sin smoke en AutoCAD:** el Owner tenía su AutoCAD abierto. La Owner Validation es la primera vez que el esquema se dibuja en AutoCAD.

La Owner Validation y la integración en `main` son del Owner.
