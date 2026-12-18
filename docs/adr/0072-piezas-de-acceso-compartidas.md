# ADR-0072: Las piezas de acceso y orilla son compartidas y nacen en `Systems/Shared/Access`

- **Estado:** aceptado por delegación (decisión 14 de las «Quince decisiones»; orden del Owner del 2026-12-17, citada en las
  [decisiones de I-78 Lote 2](../automation/decisions/I-78-L02.md) §1). El Owner puede corregirlo.
- **Fecha:** 2026-12-18
- **Decisores:** Owner (pidió el módulo de mezzanine y el de picking, y que no se dupliquen piezas); sesión de I-78 (redactó)
- **Iniciativa relacionada:** I-78 (Mezzanines), Lote 2, rama `feature/i78-l02-mezzanine`; la reutiliza I-79 (Torres de picking)

## Contexto

Un mezzanine y una torre de picking tienen las mismas orillas y accesos: piso elevado por paneles, barandal (poste, pasamanos, intermedio y
rodapié), escalera de huella con descansos, escala marina con jaula y puerta de tarima. RackCad no tenía ninguna de esas piezas, y las dos
iniciativas iban a necesitarlas en paralelo. Si cada una hace las suyas, las reglas de la norma quedan dos veces y pueden diferir.

## Decisión

1. **Una sola pieza de cada una**, en `src/RackCad.Application/Systems/Shared/Access/` (namespace `RackCad.Application.Systems.Shared.Access`):
   `GuardrailLayout`, `StairDesign`, `FixedLadderDesign`, `DeckPanelDesign`, con sus reglas (`AccessIssue`). Son cálculo puro, sin AutoCAD y sin
   persistencia: medidas, piezas para la lista y dónde va cada cosa.
2. **Los valores de la norma, en un solo lugar** (`AccessStandards`), con la fuente de cada uno (OSHA 1910.23, .25, .28 y .29;
   NOM-001-STPS-2008 §7.5, §7.7 y §7.8; IBC §1011 y §1014). Para los escalones se toma el más estricto (IBC: peralte 7", huella 11"); lo que
   pasa de OSHA es error y lo que solo pasa del IBC es aviso. No es un cálculo estructural (diferido por el Owner).
3. **El dibujo de los accesos es un esquema** (`AccessSketch`): polilíneas, textos y bloques que la página previsualiza y AutoCAD inserta,
   el mismo objeto.
4. **Bloques con el nombre del catálogo y geometría provisional** (`AccessBlocks`): `BARANDAL_POSTE_PLANTA`, `PUERTA_TARIMA_PLANTA`,
   `ESCALA_MARINA_PLANTA` (convención `pieza_VISTA`). Si el dibujo ya tiene un bloque con ese nombre, se usa el suyo; la geometría provisional
   solo lo define cuando falta. Así el Owner dibuja el bloque una vez y no se toca código. La lista está en
   [I-78-bloques-provisionales](../automation/evidence/I-78-bloques-provisionales.md).
5. **Quién las usa:** el mezzanine de I-78 primero; la torre de I-79 las toma con `merge --no-ff` del commit ya subido que las crea, sin
   copiarlas.

## Alternativas consideradas

- **Cada iniciativa con sus piezas** — duplica las reglas de la norma y diverge.
- **Ponerlas en el Domain** — son reglas y cálculos, no datos guardados; el Domain solo recibe lo que se guarde cuando un sistema las guarde.
- **Agregar las piezas al catálogo CSV ya** — tocaría el validador de catálogos y sus censos sin que exista todavía un BOM que las lea; se
  hace cuando el mezzanine sea un sistema guardado.

## Consecuencias

- Positivas: una sola regla por pieza; la torre y el mezzanine dicen lo mismo; el Owner reemplaza los bloques sin programar.
- Negativas / costos aceptados: los números de las páginas (`AccessNumbers`) repiten los de la página de la torre (`PickTowerNumbers`, I-79
  Lote 1, no integrada); al integrar las dos se unifican. Los valores por defecto son de la sesión y se pueden corregir en un solo lugar.

## Referencias

- [Contrato de I-78 Lote 2](../initiatives/I-78-L02-mezzanine-piso-y-accesos.md), [decisiones](../automation/decisions/I-78-L02.md).
- Contrato de I-79 §2 y §7.1 (lo que la torre y el mezzanine comparten), en su rama.
