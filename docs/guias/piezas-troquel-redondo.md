# Agregar el poste y los largueros de troquel redondo

Hoy el catálogo tiene un solo poste omega, el de troquel gota de agua, y un solo larguero escalón de troquel redondo. Esta guía dice qué filas agregar
cuando estén los bloques del **poste omega de troquel redondo** y de los **largueros con ménsula de troquel redondo**. No hay que cambiar el programa: la
torre de picking los ofrece y los elige sola ([ADR-0082](../adr/0082-el-troquel-del-poste-elige-el-larguero-de-los-pisos-de-pasillo.md)).

Las filas no están puestas todavía a propósito: una pieza del catálogo sin su bloque se ofrece en las listas y después sale como «falta el bloque».

**Las tablas de los tres largueros están en una carpeta aparte** (Lote 12): `D:\Bloques RackCad\Largueros de troquel redondo`, con su LEEME. Son copias
de las tablas del programa con las filas del escalón con ángulo, el escalón invertido y el escalón invertido con ángulo al final, con los nombres que el Owner
dio a sus bloques. Cada punto de `connection-layout.csv` dice RELLENAR, porque solo su bloque lo sabe; el LEEME trae, para comparar, el número que se puede
calcular. El poste omega y el tubo de troquel redondo vendrán después, cuando tengan bloque. Cuando las tablas estén llenas, la sesión revisa los puntos en una
copia de la biblioteca y sube las filas al programa.

## Qué elige el programa

| Troquel del poste | Largueros que van en él | Cada cuánto |
|---|---|---|
| Gota de agua | Los de ménsula de 3 remaches | 2 in |
| Redondo | Los de ménsula de troquel redondo | 4 in |

- **Un poste** dice su troquel en la columna `perforacion` de `secciones.csv`: `REDONDO` o `GOTA DE AGUA`. Vacía, un canal CPS es redondo, un poste cuyo `id`
  dice `REDONDO` también, y cualquier otro es gota de agua.
- **Un larguero** lo dice con su `mensula`: la columna `type` de `mensulas.csv`.
- **La forma** del larguero se lee en su `id`: `ESCALON`, `ESCALON_INVERTIDO`, `ESCALON_CON_ANGULO`, `ESCALON_INVERTIDO_CON_ANGULO` o `TUBO`. Por eso conviene
  usar los nombres de abajo.

En un piso de pasillo, «Automático» pone el escalón en las orillas y el **escalón con ángulo** en los postes de en medio. Mientras no exista el de ángulo de
troquel redondo, pone el escalón, y la página lo dice. Desde el Lote 12 el piso se apoya en los entrepaños del mezzanine, que se cuelgan de los dos lados de un
larguero con ángulo: sin él, sobre los claros entre cabeceras no van entrepaños, y la página dice entre qué postes.

## Paso 1. Los bloques

Van en `blocks-library.dwg`, con estos nombres exactos, en las tres vistas. Lo más seguro es partir de una copia del bloque de hoy y cambiar el troquel o la
ménsula, para conservar el punto de inserción y los parámetros dinámicos (`LONGITUD`, `PERALTE`).

| Pieza | Nombre de sus bloques | De cuál partir |
|---|---|---|
| Poste omega | `POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_REDONDO_FRONTAL`, `_LATERAL`, `_PLANTA` | `POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_GOTA_DE_AGUA_…` |
| Escalón con ángulo | `LARGUERO_ESCALON_CON_ANGULO_TROQUEL_REDONDO_FRONTAL`, `_LATERAL`, `_PLANTA` | `LARGUERO_ESCALON_CON_ANGULO_3_REMACHES_…` |
| Escalón invertido | `LARGUERO_ESCALON_INVERTIDO_CAL14_TROQUEL_REDONDO_FRONTAL`, `_LATERAL`, `_PLANTA` | `LARGUERO_ESCALON_INVERTIDO_CAL14_3_REMACHES_…` |
| Escalón invertido con ángulo | `LARGUERO_ESCALON_INVERTIDO_CON_ANGULO_TROQUEL_REDONDO_FRONTAL`, `_LATERAL`, `_PLANTA` | `LARGUERO_ESCALON_INVERTIDO_CON_ANGULO_3_REMACHES_…` |
| Tubo 1.9" | `LARGUERO_TUBO_1_9_TROQUEL_REDONDO_FRONTAL`, `_LATERAL`, `_PLANTA` | `LARGUERO_TUBO_1_9_3_REMACHES_…` |

Se pueden agregar de uno en uno. Los que necesita un piso de pasillo son el poste y el escalón con ángulo; el escalón ya existe. Los nombres de los tres
largueros son los que el Owner dio a sus bloques; los del poste y el tubo, una propuesta.

## Paso 2. `secciones.csv`

Una fila por pieza, al final del archivo:

```text
POSTE,POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_REDONDO,Poste omega atornillable con troquel redondo,,OMEGA,,,3,,0.0747,in,14,,,,,,,,,,,,REDONDO,,
LARGUERO,LARGUERO_ESCALON_CON_ANGULO_TROQUEL_REDONDO,Larguero escalón con ángulo troquel redondo,,Larguero,3;3.5;4;4.5;5;5.5;6,MENSULA_TROQUEL_REDONDO_CAL_10,,,,,,,,,,,,,,,,,,,
LARGUERO,LARGUERO_ESCALON_INVERTIDO_CAL14_TROQUEL_REDONDO,Larguero escalón invertido calibre 14 troquel redondo,,Larguero,3;3.5;4;4.5;5;5.5;6,MENSULA_TROQUEL_REDONDO_CAL_10,,,,,,,,,,,,,,,,,,,
LARGUERO,LARGUERO_ESCALON_INVERTIDO_CON_ANGULO_TROQUEL_REDONDO,Larguero escalón invertido con ángulo troquel redondo,,Larguero,3;3.5;4;4.5;5;5.5;6,MENSULA_TROQUEL_REDONDO_CAL_10,,,,,,,,,,,,,,,,,,,
LARGUERO,LARGUERO_TUBO_1_9_TROQUEL_REDONDO,"Larguero tubo 1.9"" troquel redondo",,Larguero,1.9,MENSULA_TROQUEL_REDONDO_CAL_10,,,,,,,,,,,,,,,,,,,
```

El ancho, el espesor y el calibre del poste son los del omega de hoy: corrígelos si el nuevo es otro.

## Paso 3. `blocks.csv`

Tres filas por pieza, una por vista. Para el poste:

```text
POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_REDONDO,FRONTAL,POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_REDONDO_FRONTAL,,1,0
POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_REDONDO,LATERAL,POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_REDONDO_LATERAL,,1,0
POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_REDONDO,PLANTA,POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_REDONDO_PLANTA,,1,0
```

Y lo mismo para cada larguero, cambiando el nombre.

## Paso 4. `connection-layout.csv`

Son las medidas que el programa no puede adivinar. Se miden en el bloque, en pulgadas, desde su punto de inserción.

**El poste** lleva los mismos puntos que el de hoy. Copia sus diez filas (`TROQUEL_CELOSIA`, `FIN_POSTE`, `TROQUEL_TOPE`, `TROQUEL_SEPARADOR` y
`TROQUEL_LARGUERO`) con el `id` nuevo, y corrige los que cambien. El importante es este:

```text
POSTE_OMEGA_ATORNILLABLE_CON_TROQUEL_REDONDO,TROQUEL_LARGUERO,FRONTAL,-0.75,0.5,PERALTE,<altura del primer troquel>,0,
```

`<altura del primer troquel>` es lo que hay del pie del poste al centro de su primer troquel para larguero. En el de gota de agua es 0.6053. Desde ahí, el
programa cuenta de 4 en 4 pulgadas, igual que en los canales.

**Cada larguero** lleva dónde empieza el perfil respecto de la ménsula (`INICIO_PERFIL`) en sus tres vistas, y los dos puntos de la lateral que usan el
Dinámico y el Push Back (`INICIO_IZQUIERDO` e `INICIO_DERECHO`). Los escalones llevan además dónde se apoya el entrepaño del piso (Lote 12): `APOYO_ESCALON`, donde
termina el perfil hacia su escalón, arriba, y en los que tienen ángulo `APOYO_ANGULO`, lo mismo del lado del ángulo. Los dos van en la lateral y en planta.

Para el **escalón con ángulo**, que es el que necesita el piso de un pasillo, el cálculo da estos. Lleva la ménsula y el perfil del escalón de troquel redondo,
así que sus puntos serían los de ese escalón, y el ángulo, donde está en el de 3 remaches, recorrido igual. Son para comparar: en la tabla va lo que mide su
bloque.

| Punto | Vista | x | y |
|---|---|---|---|
| `INICIO_PERFIL` | FRONTAL | 0.997 | 6.8125 |
| `INICIO_PERFIL` | PLANTA | 0.0375 | 0.98 |
| `INICIO_PERFIL` | LATERAL | 0.803 | 6.8125 |
| `INICIO_IZQUIERDO` | LATERAL | 0.1549 | 6.8125 |
| `INICIO_DERECHO` | LATERAL | 1.447 | 6.8125 |
| `APOYO_ESCALON` | LATERAL | 1.553 | 5.1875 |
| `APOYO_ESCALON` | PLANTA | 1.5375 | 0.98 |
| `APOYO_ANGULO` | LATERAL | 0.0529 | 5.1875 |
| `APOYO_ANGULO` | PLANTA | 0.0375 | 0.98 |

Los de los dos invertidos están en el LEEME de la carpeta de las tablas, calculados igual: son los del de 3 remaches, recorridos lo mismo que el escalón de
troquel redondo está recorrido frente al de 3 remaches. Sus `INICIO_IZQUIERDO` e `INICIO_DERECHO` no se pueden calcular: solo su bloque los sabe.

**El tubo** tiene el perfil más bajo y centrado de otra manera: en los de 3 remaches, el escalón empieza a 4.9375 de alto y el tubo a 3.1897. Revisa sus puntos
en su bloque. No lleva apoyos, así que en un piso no carga entrepaños. Si en un piso eliges un escalón y un tubo, la página avisa de que la cubierta no se
apoya en los dos.

## Paso 5. Comprobar

1. Cierra y vuelve a abrir la página de la torre. No hace falta recompilar: basta con editar los CSV de la carpeta `catalogs/` junto al DLL, aunque el cambio
   que queda para todos es el de `assets/catalogs/`.
2. En una torre de cabecera **formada**, «Rack» ofrece el poste nuevo en «Poste», y debajo dice «De troquel redondo.».
3. Con ese poste, los pisos de los pasillos usan los largueros de troquel redondo. Un larguero de 3 remaches que estuviera elegido a mano vuelve a «Automático», y
   la página lo dice. Con el escalón con ángulo, el aviso de que sobre los claros no van entrepaños desaparece.
4. Inserta la torre. Si un bloque no está en la librería, RackCad lo nombra.
5. Al subir las filas a `assets/catalogs/`, la CI las revisa con las demás pruebas. Las de la torre no cambian con estas piezas: usan el catálogo sin ellas y las
   agregan aparte.

## Cuidado: lo que todavía no revisa el troquel

**Las camas de la torre.** Los pisos de los pasillos siguen el troquel del poste; las camas, no. Las arman el Dinámico y el Push Back, que en un poste formado
cuelgan sus largueros cada 2 in. Con el omega de troquel redondo, que va cada 4, un larguero de cama puede quedar entre dos troqueles. La página lo avisa mientras
la torre tenga ese poste y alguna cama: revisa esas alturas antes de fabricar.

**Los demás racks.** Un poste nuevo del catálogo se ofrece también en el Selectivo, el Dinámico, el Push Back y la cabecera, y ahí un
poste **formado** sigue trabajando como de gota de agua: largueros de 3 remaches y alturas cada 2 in. Hasta que esos editores lean el troquel del poste, no uses el
omega de troquel redondo en ellos.
