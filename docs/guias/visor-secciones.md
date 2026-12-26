# Visor de secciones de prueba

Una página HTML que enseña seis secciones inventadas tal como las dibuja RackCad y las compara con una tabla de coordenadas
escrita aparte. Sirve para mirar la geometría sin AutoCAD: se abre con un navegador, sin instalar nada y sin conexión.

Nace en **I-93**. Lo que tiene que cumplir está en su [diseño congelado](../initiatives/I-93-freeze.md) y en la
[enmienda A-1](../initiatives/I-93-A-1.md). Cómo dibuja RackCad las secciones está en
[geometria-secciones-estructurales.md](geometria-secciones-estructurales.md).

**Lo que no es.** No forma parte del producto. No enseña secciones del catálogo ni datos de clientes. Que una vista diga
«Coincide» quiere decir que RackCad dibuja lo que dice la tabla. No aprueba ninguna pieza: eso lo hace una persona.

---

## 1. Abrir la página

Doble clic en el archivo `.html`. Lleva dentro los dibujos, las medidas y el código, y no pide nada a internet.

Antes de fiarse de una página, dos comprobaciones:

1. **Es la que te han dado.** Compara su huella SHA-256 con la que acompañaba al archivo. En Windows, en PowerShell:

   ```powershell
   Get-FileHash .\visor-secciones.html -Algorithm SHA256
   ```

2. **Sale de un código conocido.** Al final, en **Procedencia**, el commit tiene que ser el esperado y los cambios sin confirmar,
   «Ninguno». Si había cambios, o no se pudo comprobar, la portada también lo dice, y esa página no se puede aprobar. El commit
   solo está en Procedencia: compararlo con el esperado es cosa de quien la abre.

## 2. Generarla

Hace falta el SDK de .NET 8, dentro del repositorio. No hace falta AutoCAD.

```bash
dotnet run --project tools/RackCad.StructuralSections.Visor
```

Escribe `artifacts/visor-secciones.html`, que Git ignora: **la página no se guarda en el repositorio**. Para escribirla en otro
sitio, se añade `-- ruta/archivo.html`. Al terminar dice dónde está, su huella, el commit y cuántas comparaciones coinciden.

No añadas `--no-build` ni abras el programa ya compilado. La página dice que el código es el de su commit porque se compila en
ese momento. Un programa compilado antes, con cambios que luego se quitaron, lo diría igual, y no sería verdad.

| Termina con | Quiere decir |
|---|---|
| 0 | Hay página, las 24 comparaciones coinciden y el control da las diferencias previstas |
| 1 | Hay página, y dice qué no coincide o que el control no da lo previsto |
| 2 | No hay página. Dice por qué: por ejemplo, qué pieza rechaza el motor. La página anterior queda como estaba |
| 3 | Los argumentos no son válidos. No ha hecho nada |

La página no lleva fecha ni hora: el mismo commit, en el mismo equipo, da el mismo archivo. En otro equipo cambian como poco el
sistema y la versión de .NET, y con ellos la huella.

## 3. Qué hay en ella

- **Portada.** El resultado de las 24 comparaciones (seis piezas por cuatro vistas) y el del control. Cada casilla lleva a su
  dibujo.
- **Pieza, giro, espejo y cámara.** El giro y el espejo mueven la pieza. La cámara no: solo cambia desde dónde se mira. Tiene las
  cuatro vistas y una vuelta de 24 pasos de 15°, que existe en la posición propia de cada pieza.
- **Líneas.** Se apagan y se encienden por papel: contorno, hueco, perfil del extremo y líneas largas.
- **Tabla.** Se superpone en naranja, con la diferencia de cada papel. Solo está en los 24 dibujos comparados y en el control.
- **Medir.** Entre dos esquinas: la distancia real, en 3D, y la que hay en el dibujo. En una isométrica casi nunca son iguales. La
  del dibujo solo se da en las cuatro vistas de la posición propia de la pieza.
- **Ficha de la pieza.** El largo geométrico, la colocación, el nivel de detalle y lo que avisa el motor.
- **Procedencia.** El commit, si había cambios sin confirmar, el sistema, la versión de .NET, las tolerancias y las huellas de
  las piezas y de la tabla.

Todo son pulgadas.

## 4. Cómo leer el resultado

**«Coincide» o «No coincide».** Sale de la regla del diseño, no de una impresión. Las esquinas y las líneas rectas admiten
0.000000001 in. Los redondeos admiten 0.001 in, porque RackCad dibuja cada arco con tramos rectos: por eso un contorno con
redondeos puede dar hasta 0.0010 y coincidir.

**«Sin tabla, solo inspección».** Son los otros 312 dibujos: las posiciones que no son la propia de la pieza y la vuelta de
cámara. Están para mirarlos. Nadie los ha comparado con nada.

**«Control: tiene que dar diferencias».** Un tubo con la pared de 0.465 in comparado a propósito con la tabla del de 0.5. Si la
comparación no viera esa diferencia, no serviría. No cuenta como comparación aprobada.

**«Defecto conocido del motor de RackCad».** En algunas direcciones el motor entrega dos veces la misma línea, una encima de
otra. El aviso sale de medir el largo repetido de cada dibujo. En una de las 24 comparaciones, una línea repetida es
«No coincide».

**Los ángulos.** Aquí se dibujan con esquinas vivas (`Simplified`). RackCad los abre con curvas (`Tabulated`). Los radios de los
ángulos no se prueban en esta página.

## 5. Recorrido propuesto

Es el del §9 del diseño. Cada punto se puede comprobar mirando.

| Qué hacer | Qué se tiene que ver |
|---|---|
| Caso 3, Sección | Las alas se juntan abajo a la izquierda y la larga sube |
| Caso 5, Sección | Se juntan arriba a la derecha y la larga va hacia la izquierda |
| Caso 3, Isométrica. Medir de E2 en z = 0 a E6 en z = 12 | 14.0000 in reales y 11.4310 en el dibujo |
| Lo mismo en los casos 5 y 6 | 14.0000 in reales y 12.7541 en el dibujo |
| Caso 4. Apagar y encender los tres papeles del hueco | Desaparecen y vuelven solo sus líneas |
| Superponer la tabla en las 24 casillas de la portada | «Coincide» en todas. Diferencia 0.0000, o 0.0010 como mucho donde hay redondeos |
| El control, con la tabla encendida | Su rótulo. 0.0350 en Sección y en las longitudinales; en la isométrica, 0.0286 y 0.0349 |
| Cualquier otra posición, o un paso de la vuelta | «Sin tabla, solo inspección» y el largo repetido |
| Procedencia y ficha de cada pieza | Commit, huellas, nivel de detalle y avisos |

La medida del caso 3 se puede hacer a mano: de (3, −2, 0) a (−1, 4, 12) hay −4, 6 y 12, y √(16 + 36 + 144) = 14.

## 6. Si hay que tocarlo

- La página no calcula geometría. Las curvas, las proyecciones y las distancias llegan hechas del motor. El código de
  `pagina/visor.js` solo muestra, oculta y encuadra.
- `RackCadAdapter.cs` es el único archivo que habla con el motor.
- La tabla de `tabla/` no se genera ni se ajusta para que algo coincida. La escribió otra sesión sin ver el motor. Si el motor y
  la tabla no coinciden, el trabajo se para y se investiga.
- Las pruebas están en `tests/RackCad.Tests/StructuralSectionsVisor/`:

  ```bash
  dotnet test tests/RackCad.Tests --filter "FullyQualifiedName~RackCad.Tests.Visor"
  ```
