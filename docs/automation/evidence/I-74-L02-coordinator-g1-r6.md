# I-74-L02 — Revisión del Coordinator, G1 R6 sobre `fb59d858` (literal)

**Revisor.** El mismo subagente Claude de las revisiones anteriores de G1. La sesión del Implementador lo reanudó el 2026-12-10.
- **Acceso:** el worktree desacoplado `D:/l02-wd`, en `fb59d858`.
- **Permisos:** podía leer y compilar. No podía correr pruebas UI, porque la suite UI completa del gate corría con foco real.
- **Lo que hizo:** no escribió en ningún repositorio y dejó el árbol limpio. Tardó 502 s, con 29 llamadas a herramientas.
- **Independencia:** corrió en paralelo con la revisión acotada del Architect, sin conocer su resultado.

Lo que sigue es su informe final, sin cambios.

---

# I-74-L02 — COORDINATOR REVIEW — G1 R6 (fb59d858)

**Veredicto: ACCEPTED WITH CONDITIONS.** L02-OVP-01 es un defecto real dentro del Freeze. La corrección queda dentro de la allowlist de §14 y no necesita fila nueva en §11. Los textos del peralte no cambian ni en un byte. El tipo del ítem tampoco cambia.

Lo comprobé leyendo el código en D:/l02-wd. HEAD es `fb59d858` y el árbol está limpio, antes y después. Compilé `RackCad.UI.Tests` dos veces, una de ellas con `--no-incremental`. No corrí ninguna prueba.

## Hallazgos

Ninguno nuevo en el delta.

Una nota sobre mis rondas anteriores. En R1 a R5 no vi este defecto. Revisé los textos que genera el ítem (`Words`, `RefusalText`, `OutOfDomainText`), pero nunca leí los literales de su `DataTemplate`. El defecto existía desde que WP-E puso las dos holguras en el mismo `SelectiveLinkedFieldItem`. Por eso mi aceptación de R5 sobre `6f249a9c` incluía un botón «Desvincular» de holgura que decía «Desvincular el peralte del poste».

## Condiciones

1. **El candidato pasa a ser `fb59d858`.** Lo medido sobre `6f249a9c` debe quedar versionado como historia: Core Full 21429/0, UI Full 3768/0, builds sin errores y la CI exacta, run 48530595214. Ya no acredita el candidato.
2. **Medir y versionar para `fb59d858`:**
   - Builds sin errores.
   - UI Full. Lo esperado es 3771/0, es decir 3768 + 3 filas nuevas.
   - Core Full, no solo `Category!=Legacy`. La regla de R5 que daba por válido el Core Full anterior no aplica aquí porque `src` cambia, y Core tiene guardas de fuente que leen `src/RackCad.UI/VentanaRackCad`; por ejemplo, `tests/RackCad.Tests/HeaderConstructionDispatchGuardTests.cs:218`.
   - CI exacta con `head_sha` `fb59d858`.
3. **Versionar el RED y el GREEN con su salida literal.**
   - Filtro `TheButtonDesvincular` sobre `fb31d551`: 2 fallos en `Assert.Equal` del nombre de automatización (Expected «Desvincular la holgura …», Actual «Desvincular el peralte del poste») y 1 en verde (el peralte).
   - El mismo filtro sobre `e9772a3b` o `fb59d858`: 3/3.
   - Hoy ese RED solo lo midió el trabajador. Puedo medirlo yo cuando me avises que terminó la UI Full.
4. **Documentar L02-OVP-01 en decisiones y en el mapa.**
   - **Decisiones:** una entrada para L02-OVP-01 con el mismo razonamiento que D-14 (`docs/automation/decisions/I-74-L02.md:218-220`: con dos ítems de holgura, un texto que nombra el peralte en el campo de una holgura va contra L-03). Debe constar que el uso de `SelectiveEditorView.xaml` se ampara en la cláusula de §14 «solo si la plantilla del ítem lo necesita», y que no hace falta fila en §11.
   - **Mapa:** dos filas C (la Theory ×2 de `SelectiveHolguraLinkWindowTests`, bajo L-03 y §4.5) y una fila K (el pin del peralte en `SelectivePostPeralteLinkWindowTests`, bajo L-06).
5. **Ningún cambio más en `src` sin otra revisión acotada.** Es la condición 2 de R5, renovada para este candidato.

## Respuestas a los puntos pedidos

**1. ¿Es un defecto real dentro del Freeze? ¿La corrección respeta §14 y §11?** Sí, en los tres casos.

- **El defecto.** En `6f249a9c`, la línea `SelectiveEditorView.xaml:137-138` fijaba el nombre de automatización y el tooltip del peralte. Esas líneas están dentro del único `DataTemplate` de `SelectiveLinkedFieldItem` (`:117`). Es la única plantilla del ítem en todo `src`, así que la usan los tres ítems.
  - V3 §4.1 dice que las holguras son «el mismo `SelectiveLinkedFieldItem` del peralte».
  - L-03 exige que cada holgura se comporte como el peralte, y el peralte nombra su propia propiedad.
  - §4.5 dice que los nombres salen de la tabla única.
  - El tooltip se ve al pasar el ratón y el nombre lo anuncia un lector de pantalla. Las dos cosas nombraban otra propiedad.
- **La corrección.** Toca 2 líneas de esa plantilla y añade 22 en `SelectiveLinkedFieldItem.cs`, que §14 permite.
  - `.xaml.cs` no cambia.
  - Las pruebas van en `SelectiveHolguraLinkWindowTests`, que es una clase de §13 (P-L02-09), y en `SelectivePostPeralteLinkWindowTests`, que D-17 ya cuenta como clase de pines y que WP-E ya amplió.
  - Application, el Plugin, `Controls/LinkedPropertyEditor.cs` y el clásico no cambian: el diffstat sobre esas rutas sale vacío.
- **§11.** No hace falta fila nueva.
  - El peralte no cambia (L-06).
  - Los textos de las holguras son conducta nueva cubierta por §4.1 y §4.5.
  - El botón solo se muestra con vínculo (`CanUnlink => IsEditable && IsLinked`), así que L-07, que trata el caso sin vínculo, no entra en juego.

**2. L-06: los textos del peralte son idénticos byte a byte.**
- Comparé con `od` el literal del XAML en `6f249a9c` con los literales nuevos de `SelectiveLinkedFieldItem.cs:131` y `:139`.
  - Ambos archivos son UTF-8 sin BOM.
  - La «ú» es `C3 BA` en los dos.
  - No hay entidades XML ni espacios dobles.
- La rama la decide `_property`, que es `readonly` (`:43`) y se asigna solo en el constructor (`:67`).
- Antes de este delta ninguna prueba fijaba estos dos textos. El nuevo `TheButtonDesvincularOfTheLinkedPeralteKeepsItsTextsOfTheLote01` es el primer pin.

**3. El tipo del ítem no cambia (regla de I-73).** Cumple.
- No hay `DataTemplateSelector` ni cambio de `DataType`.
- El ViewModel no está en el delta, así que `Essentials` y `_linkedItems` no cambian.
- Las dos propiedades nuevas son de solo lectura y no tienen setter. No hace falta `PropertyChanged` porque dependen de un campo `readonly`.
- Ni `ToolTip` ni `AutomationProperties.Name` enlazan en TwoWay por defecto, así que el binding a una propiedad sin setter no lanza.
- Nada sustituye ítems ni opciones de un ComboBox.

**4. El RED es legítimo, según la lectura del código.**
- `git diff fb31d551 fb59d858 -- tests` sale vacío, y `git diff 6f249a9c fb31d551 -- src` también.
- Las pruebas solo usan miembros que ya existían en `6f249a9c`:
  - en `SelectiveWindowFixtures.cs`: `VarA` (`:107`), `LinkedTo` (`:147`), `Linkable` (`:153`), `ToleranceKey`/`ClearanceKey` (`:171-172`), `HolguraItem` (`:187`) y `LinkableWith` (`:253`);
  - `Descendants` e `InTheWindow` de cada clase, `CanUnlink`, `AutomationProperties.GetName` y `ToolTip`.
- No nombran `UnlinkName` ni `UnlinkToolTip`, así que el RED compila.
- Entre la base y el GREEN, en el camino de las aserciones solo cambian los dos valores de los atributos. Por eso la base cae exactamente en `Assert.Equal(name, …)`.
- El mapeo es correcto: tolerancia es `SelectivePalletTolerance` y da «la holgura horizontal»; holgura vertical es `SelectiveVerticalClearance` y da «la holgura vertical».
- Esto lo deduzco de la lectura y de la UI Full en verde que midió el trabajador. Yo no lo he medido.

**5. ¿Queda en la plantilla o en su code-behind algún texto que nombre el peralte cuando el ítem es una holgura?** No, ninguno visible. Revisé la plantilla (`:117-144`):
- `Label` y `Unit` salen de la tabla y del campo.
- El control tiene `Name=Label`. Su `HelpText=Hint` da «A los lados de cada tarima.» y «Sobre cada tarima.» (`SelectiveEditorViewModel.cs:663-668`).
- El `ToolTip` literal del control no nombra ninguna propiedad. El «lo» de «gobernarlo» se refiere al campo o al valor, así que no es hallazgo.
- `SourceText` da «Fórmula», «Literal» o «Variable de proyecto «…»». También están «En vigor: {0}» y el contenido «Desvincular».
- `Error` pasa por `RefusalText`. Su única rama de peralte (`:341`) está condicionada a la propiedad.
- En `SelectiveLinkedFieldItem.cs` no queda ningún otro literal con «peralte» fuera de `:131`, `:139` y `:341`.
- El code-behind (`SelectiveEditorView.xaml.cs:82-170`) no tiene literales: copia `editor.Label = current.Label`.
- `LinkedPropertyEditor.cs` no contiene «peralte».
- Lo único que queda son dos comentarios desactualizados que solo hablan del peralte: `SelectiveEditorView.xaml:114-116` y `.xaml.cs:82`. No se ven en pantalla y no los pongo como condición. No deben tocarse ahora (condición 5).

**6. ¿Afecta a mi aceptación de G1?**
- Mi aceptación de R5 era sobre `6f249a9c` y no pasa sola a otro candidato. Esta R6 la extiende a `fb59d858` con las condiciones de arriba.
- El delta no reabre nada de R1 a R5. Application, `Select`, `RefusalText`, la guarda de fuente, que solo mira Application, y la prueba de coste no cambian. Lo nuevo solo se evalúa a través de los bindings.
- Romper a propósito la condición 2 de R5 está justificado: el defecto es real y la corrección queda dentro de la allowlist.

## Comprobado sin hallazgo

- **Historial.** `6f249a9c..fb59d858` tiene tres commits: `fb31d551`, solo pruebas (25+20 líneas); `e9772a3b`, solo `src` (2+22 líneas); y el merge `fb59d858`, con padres `6f249a9c` y `e9772a3b`.
- **Fórmula para las holguras.** «Desvincular » + la forma con artículo, y la forma con artículo con mayúscula inicial + « queda como un número: el valor en vigor, completo.».
  - Salen de la tabla única: «la holgura horizontal» y «la holgura vertical».
  - La alternativa `?? Label` no se alcanza, porque las tres propiedades vinculables están en la tabla.
- **Recuento de pruebas.** 3768 + 3 = 3771 cuadra con lo que midió el trabajador.
- **Build de `RackCad.UI.Tests` sobre `fb59d858`.** 0 errores y 14 advertencias, ninguna en los cuatro archivos del delta.
