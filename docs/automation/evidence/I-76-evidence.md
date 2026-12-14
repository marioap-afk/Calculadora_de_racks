# I-75 + I-76 — Owner Validation e integración

Rama `feature/plantillas-cabecera` (I-76, «Plantillas de dibujo»), apilada sobre `feature/selectivo-mezzanine` (I-75, `a2a450cd`).
Las dos son ramas rápidas, sin contrato ni Architect: ver sus filas en el [ROADMAP](../../ROADMAP.md). Este archivo
registra la validación del Owner (§§1–4) y la integración a `main` (§5). I-75 no tiene registro aparte: esta rama la contiene
entera.

Horas en UTC-6. Las citas del Owner están copiadas de su chat.

## 1. Qué validó

El 2026-12-14 el Owner pidió: «Dame el DLL con todas las validaciones y una guía de lo que está pendiente de validar». La sesión
de I-74 armó una copia combinada **solo local, nunca subida**, con el commit `50e9b753`. Junta:

- I-74, Lotes 02 a 07 (punta `870bf658`);
- I-75 e I-76 hasta `a0c0cae0`, que está contenido en `50e9b753`;
- el arreglo del Push Back de 2 de fondo (`a3fd6fe1`);
- los ajustes que hicieron falta al juntarlas (abajo, §3).

| Dato | Valor |
|---|---|
| DLL | `RackCad.Plugin.dll` Debug de la copia combinada |
| SHA-256 | `8870A450ED6E1D63E280857AC9D977A5E509C669E735E87EAF56E27E4F913B94` |
| Entregado al Owner | 2026-12-14 08:50, por la sesión de I-74 |
| Guía | `Validacion-pendiente.md`, fuera del repositorio. Su §3, con los casos M-01 a M-11, la escribió la sesión de I-75 e I-76 (Anexo) |

## 2. El veredicto

- **09:27, el Owner:** «Todo pass, solo dos cosas que tal vez decidí en su momento pero no es correcto, el dinámico debe de seguir
  la misma receta que el pushback en el 2 de fondo, otra cosa que también estaba mal desde antes, el separador que va en un poste
  derivado, tanto el de la izquierda como el de la derecha, no tienen la longitud correcta para terminar en los troqueles como
  debería de ser, en dos de fondo es muy evidente, en estructural funciona correctamente».
  - Las dos observaciones son del Dinámico y del Push Back de 2 de fondo, no de I-75 ni de I-76.
  - Se atienden en `fix/push-back-dos-de-fondo`.
- **11:08, el Owner:** «No hice la revisión de las variables». El «Todo pass» no cubre los Lotes 02 a 07 de I-74.
- **12:02, el Owner:** «Registra el Todo pass en la rama».

**Resultado para I-75 e I-76: PASS.**

| Caso | Qué es | Resultado |
|---|---|---|
| M-01 | Un Selectivo para empezar | PASS |
| M-02 | Larguero trasero por celda (I-75) | PASS |
| M-03 | Poste de barandal (I-75) | PASS |
| M-04 | Plantilla de cabecera en Selectivo | PASS |
| M-05 | La misma plantilla en Dinámico y Push Back (todo el rack) | PASS |
| M-06 | Cambiar la plantilla, «Actualizar 3 racks» y una sola «U» | PASS |
| M-07 | Plantilla de frente | PASS |
| M-08 | Plantilla de nivel | PASS |
| M-09 | Parrilla y tope dentro de las plantillas | PASS |
| M-10 | Abrir y cerrar otro dibujo | PASS |
| M-11 | (opcional) La «cabecera tipo» de I-75 en un plano viejo | sin dato: el Owner no dijo si lo hizo |

## 3. Lo que este PASS no cubre

- **No es el SHA de esta rama.** El DLL validado es el de la copia combinada, no el de `a0c0cae0` solo. El Owner pidió un solo
  DLL con todo y, con este resultado, ordenó registrarlo aquí. I-74 Lote 01 también se validó con un DLL combinado. Entre `a0c0cae0` y este registro, la rama solo cambió
  documentos (`dfdbab10`, ROADMAP, y este archivo).
- **Ajustes que están solo en la copia combinada.** Al juntar las ramas, el Lote 07 y las plantillas chocaron en el editor del
  Selectivo:
  - el larguero de una celda, que puede venir de una variable de lista, de una plantilla o ser un trasero distinto;
  - las plantillas, que deben abrir cada Selectivo con sus vínculos;
  - el aviso a la página «Plantillas de dibujo» al cambiar una variable.

  Esos ajustes no están en esta rama. Habrá que repetirlos al integrar, en la rama que entre a `main` en segundo lugar.
- **Una celda con las tres cosas a la vez** (larguero de variable, plantilla y trasero distinto): nadie la probó a mano. Su caso
  necesita las variables, que el Owner no revisó.

## 4. Antes de esta validación

- **CI de `a0c0cae0`:** run 49300608798, verde, 4 de 4.
- **Smoke técnico:** la sesión lo hizo en su propio AutoCAD, sobre copias de dibujos de prueba, para cada parte (las cabeceras en
  Dinámico y Push Back, las plantillas de frente y de nivel, la parrilla y el tope). Resultado: PASS.

La integración a `main` solo se hace con orden del Owner.

## 5. Integración (2026-12-14)

- **Orden del Owner, 14:39:** «Integra I-75 e I-76 a main».
- **Una sola integración para las dos ramas.** `feature/plantillas-cabecera` contiene entera a `feature/selectivo-mezzanine`: su
  última punta, `dd363ada` (la guía de entrepiso), entró por el merge `e25a61c7`.
  - Las dos ramas salen de `50bac487`, que sigue siendo la punta de `main`: no hubo rebase ni merge de `main`.
  - Hay un merge y dos tags, `integration/I-75` e `integration/I-76`.
- **Candidato:** `a0c0cae02ee4d75cffe19cc7a0c98e897add1373`, el último commit de producto. Después de él la rama solo cambia
  documentos: `git diff --name-only a0c0cae0..<cierre>` no lista nada fuera de `docs/`.

| Evidencia del Candidato | Resultado |
|---|---|
| CI de push en `refs/heads/feature/plantillas-cabecera` | run 49300608798, 4 de 4 en verde |
| Build Debug local de la solución y del Plugin | 0 errores; 0 advertencias en el Plugin y en la UI (las 101 de la solución son de los proyectos de prueba) |
| Core Full local, árbol limpio | 21 452 = 21 049 correctas, 0 con error, 403 omitidas (9 min 42 s) |
| UI Full local, árbol limpio | 3 684 = 3 636 correctas, 0 con error, 48 omitidas (12 min 42 s) |

Las pruebas locales corrieron en el worktree desacoplado `D:\i76-cand`, en Windows, con el SDK 8.0.423.

- **CI de `da076ba9`** (la guía, solo documentos): el intento 1 del run 49372628283 falló en la prueba de foco AR-36. El intento 2
  quedó 4 de 4 en verde. Ver [ideas-futuras](../../ideas-futuras.md), «I-75 e I-76 — después del cierre».
- **ADR:** [ADR-0061](../../adr/0061-plantillas-de-dibujo-copia-por-rack-y-enlace-por-id.md), `propuesto`, registra cómo quedan
  guardadas las plantillas en el DWG. Se redactó al integrar, porque las ramas rápidas no tuvieron contrato ni Architect.
- **Desviación:** la Owner Validation se hizo con el DLL combinado, no con el del Candidato (§3). El Owner lo sabía cuando ordenó
  integrar.
- **Smoke de la sesión con el DLL exacto del Candidato, después de la validación.** El AutoCAD de la sesión cargó
  `RackCad.Plugin.dll`, `RackCad.Application.dll` y `RackCad.UI.dll` con la versión `1.0.0+a0c0cae02ee4d75cffe19cc7a0c98e897add1373`.
  Sobre una copia de un plano real de entrepiso (46 racks, 184 vistas) se aplicaron 8 plantillas, 1 de cabecera y 7 de frente:
  - actualizar una plantilla de frente en los 46 racks tardó unos 30 s y cambió solo las piezas esperadas;
  - volver atrás dejó las 184 vistas iguales a las del plano original;
  - cada «U» deshizo una actualización entera.

  Cómo se hizo: guía [entrepiso-selectivo.md](../../guias/entrepiso-selectivo.md) §6. El plano y sus datos no están en el
  repositorio.

## Anexo: los casos M-01 a M-11, tal como se entregaron

Copia del §3 de la guía. El único cambio es un nombre de ejemplo en M-11, sustituido por uno genérico.

Estos casos los escribió la sesión que programó el mezzanine y las plantillas, con los textos de pantalla comprobados contra su código
(`a0c0cae0`). Van en un **dibujo nuevo**, en este orden; cada uno usa lo que dejó el anterior. En un rack nuevo N1 va sobre el piso, sin
larguero: por eso usan N2 o más.

**Este DLL lleva además los Lotes 02 a 07.** Debajo de algunos campos verás el campo de su variable (por ejemplo «Variable de lista»
debajo de «Larguero»). En estos casos no lo uses.

### M-01. Un Selectivo para empezar
1. «Nuevo» › «Selectivo en esta ventana».
2. En «Rack», deja «Tipo de cabecera» en «Formada», con al menos 3 frentes y 4 niveles.
3. «Insertar en el dibujo…» y coloca el rack. Lo llamamos A.

Debe verse: el rack dibujado.

### M-02. Larguero trasero por celda (I-75)
1. «Matriz» › celda F1 N3. En el inspector, abre «Larguero trasero».
   Debe verse: primero «Igual que el delantero» y después el catálogo; la ayuda dice «El de los postes de atrás; mismo troquel, largo y
   peralte.»
2. Elige uno que admita el peralte del delantero y pulsa «Actualizar».
   Debe verse: en la lateral, el larguero de atrás de F1 N3 es el elegido y el de adelante no cambia.
3. Elige uno que no admita ese peralte.
   Debe verse: el rechazo «El larguero trasero «…» no admite un peralte de … in en el catálogo.», y nada cambia.

Está mal si: los dos largueros salen iguales, o cambia el de adelante.

### M-03. Poste de barandal (I-75)
1. «Avanzado» › tabla de postes: escribe 30 en «Barandal adelante (in)» de P1 y pulsa «Actualizar».
   Debe verse: en la lateral, el poste delantero de P1 sube 30 in sobre la cabecera; ningún otro sube.
2. Escribe 30 en «Barandal atrás (in)».
   Debe verse: sube el poste trasero del último fondo.

Solo funciona con cabecera «Formada».

### M-04. Plantilla de cabecera en Selectivo (I-76)
1. «Avanzado» › grupo «Cabecera de cada poste» › «Hacer plantilla…» en P1. Escribe «Cab A» y pulsa «Crear plantilla».
2. En «Marcar», «Todos». En «y poner», «Cab A» y «Aplicar a N». «Actualizar».

Debe verse: cada poste dice «Cab A» y tiene «Ver plantilla». En «Plantillas de dibujo», «Cab A» aparece con A en «Dónde se usa». Cada
poste puede estar en «Calculada», en una plantilla o en «Propia, solo aquí».

### M-05. La misma plantilla en Dinámico y Push Back (todo el rack)
1. «Plantillas de dibujo» › «Cab A». En «Alto de los postes», «El que calcula cada poste». «Actualizar 1 rack…» y confirma.
2. «Nuevo» › «Dinámico en esta ventana», cabecera «Formada». En «Rack», abre «Plantilla de cabecera» y elige «Cab A».
   Debe verse: las opciones son «Calculadas» y «Cab A». El tipo y el poste quedan bloqueados con «Lo da la plantilla «Cab A»: elige
   «Calculadas» en «Plantilla de cabecera» para cambiarlo.»
3. «Insertar en el dibujo…». Repite los pasos 2 y 3 con «Push Back en esta ventana».

Debe verse: las cabeceras de los dos racks usan Cab A, cada una a su altura.
Está mal si: elegir una plantilla de otro tipo de cabecera no da el rechazo «… Un rack usa un solo tipo de cabecera.»

### M-06. Cambiar la plantilla, «Actualizar 3 racks» y una sola «U»
1. «Plantillas de dibujo» › «Cab A» › «Modificar cabecera…». Pon un panel en «Celosía en K».
   Debe verse: el botón dice «Actualizar 3 racks…».
2. Púlsalo: sale «Actualizar los racks que usan «Cab A»». Confirma con «Actualizar 3 racks».
   Debe verse: los tres racks redibujados con la K (dos diagonales desde los extremos de un poste hasta media altura del otro), y el aviso
   «Se actualizan todos o ninguno, con un solo Deshacer.»
3. Escribe «U» una vez en AutoCAD.
   Debe verse: los tres racks vuelven a como estaban.
4. Si la página avisa que el dibujo cambió, «Volver a leer del dibujo». Repite el cambio y actualiza, para seguir.

Está mal si: hace falta más de una «U», o un rack queda a medias.

### M-07. Plantilla de frente (I-76)
1. En «Matriz» de A, cambia el «Larguero» de F1 N3 para que F1 se distinga de F2.
2. Pulsa el frente F1 › en «Plantilla», «Hacer plantilla con este frente…» › «Frente A» › «Crear plantilla».
3. Pulsa F2 y elige «Frente A» en «Plantilla del frente». «Actualizar».

Debe verse: F2 toma los niveles de F1 (tarimas, larguero delantero y trasero, también el de M-02); la matriz marca F1 y F2 con «F»; el
fondo, el poste, las cabeceras y las holguras no cambian. Para soltarla: «Propio, de este rack».

### M-08. Plantilla de nivel (I-76)
1. Cambia el larguero de F3 N2. Pulsa esa celda › «Hacer plantilla con esta celda…» › «Nivel A» › «Crear plantilla».
2. Pulsa F3 N4 y elige «Nivel A» en «Plantilla de nivel». «Actualizar».
   Debe verse: F3 N4 toma el larguero y la tarima de F3 N2, con la marca «N».
3. Pulsa una celda de F2.
   Debe verse: «Plantilla de nivel» dice «La plantilla del frente da estos niveles.»

### M-09. Parrilla y tope dentro de las plantillas
1. «Extremos y seguridad»: elige una pieza de parrilla y una de tope; en las dos, «En todas las celdas» y «Actualizar».
2. «Matriz» › F1 › «Ver plantilla».
   Debe verse: una fila por nivel con «Parrilla» y «Tope» («Cada rack», «Con», «Sin»); N1 dice «Sin larguero» y no se cambia; los demás
   dicen «Cada rack».
3. Pon «Parrilla de N3» en «Sin».
   Debe verse: «Cambios» incluye «N3: parrilla cada rack → sin».
4. «Actualizar 1 rack…» y confirma.
   Debe verse: F1 y F2 pierden la parrilla de N3, en todos los fondos; F3 la conserva.
5. «Matriz» › F2 N3 › marca «Parrilla» en «Seguridad de la celda».
   Debe verse: «No se escribió nada. La parrilla de F2 N3 la da la plantilla «Frente A»: se cambia en la plantilla.»
6. Lo mismo en F3 N3.
   Debe verse: ahí sí cambia.

### M-10. Abrir y cerrar otro dibujo
Con la ventana RACKCAD abierta, abre otro dibujo (uno nuevo sirve) y ciérralo.

Debe verse: AutoCAD sigue abierto y la ventana vuelve al dibujo de A.
Está mal si: AutoCAD se cierra (con el DLL viejo `D:\i76-ov` sí pasaba).

### M-11 (opcional, necesita un plano viejo). La «cabecera tipo» de I-75
La «cabecera tipo» y RACKCABECERATIPO ya no existen; solo queda leer planos viejos. Abre una **copia** de un plano guardado con el DLL de
I-75 que tenga una cabecera tipo (por ejemplo «Cabecera 340»).

Debe verse: en «Plantillas de dibujo» aparece una plantilla con ese nombre; en «Avanzado», los postes que seguían el tipo la usan y los
que tenían cabecera propia la conservan.

**Lo cubren las pruebas, no hace falta recorrerlo:** «Dejarlo como está, con una cabecera propia» cuando una plantilla de alto fijo ya no
llega; «Duplicar…», «Renombrar…» y «Eliminar…»; la rapidez con muchos racks (46 racks de 418 s a unos 22 s); que una plantilla de frente
toma la parrilla y el tope de cada larguero; un rack sin pieza de parrilla no la recibe y se le avisa; dos plantillas que se contradicen
en un larguero se rechazan; «En todas las celdas» respeta la plantilla; las plantillas de antes se leen como «Cada rack»; el barandal se
recorta por fondo y el larguero trasero se rechaza si no tiene la ménsula del delantero.

**Supuestos que puedes corregir** (los decidió esa sesión):
1. Cada nivel de una plantilla de frente o de nivel dice si su larguero lleva parrilla y tope («Con», «Sin», «Cada rack»); la pieza es la
   que eligió cada rack, y un rack sin pieza no recibe nada y se le avisa.
2. Lo que da la plantilla no se cambia desde la matriz: se cambia en la plantilla.
3. Hacer una plantilla con un frente o una celda toma la parrilla y el tope que llevan en ese momento; N1 sin larguero queda en «Cada
   rack».
4. La parrilla y el tope van con el larguero en todos los fondos: dos plantillas que se contradicen en un larguero se rechazan.
5. Una plantilla de cabecera hecha desde un poste nace con el alto de ese poste; «El que calcula cada poste» se elige en la página.
6. La «cabecera tipo» de un plano viejo de I-75 se convierte sola en una plantilla con el mismo nombre.

**Límites conocidos:** el editor clásico todavía puede cambiar la parrilla y el tope de un rack con plantilla (el editor nuevo vuelve a
aplicarla al abrirlo); la altura del barandal no lleva cotas y RACKMIRROR no intercambia el barandal de adelante con el de atrás; un DLL
anterior que reescriba un rack pierde el larguero trasero y muestra «Calculada» en los postes con plantilla, así que **un dibujo guardado
con este DLL no se debe abrir con uno anterior**.
