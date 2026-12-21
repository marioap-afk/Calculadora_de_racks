---
schema: rackcad-initiative/v2
id: I-84
title: Biblioteca de variables por cliente — exportar e importar un conjunto de variables de proyecto
type: feature
status: integrated
workflow: V2
conceptual_initiative: I-84
delivery_unit: I-84 (una sola unidad; ID26 del Excel del Owner; «Exportar…» e «Importar…» en la página «Variables»)
archetype: EXTENSION
materiality: []
branch: codex/i84-variables-excel
base_branch: main
priority:
size:
depends_on: [I-74-L26]
conflicts_with: []
hot_files: [docs/ROADMAP.md]
coordination_strategy: rama precreada por Codex sobre 659ca8e61 por encargo nocturno del Owner; código nuevo en archivos nuevos; en archivos existentes, solo la página «Variables» (dos líneas en su view-model y dos bloques en su XAML); I-79 no toca esos archivos
context_packs: [ui-editors, persistence]
consumes: [Variables de proyecto (ADR-0034), su registro y su store, el borrador y el lote de la página «Variables» (I-64 A-14), número con unidades (ADR-0080)]
extends: [Página «Variables»]
introduces: ["Archivo de biblioteca de variables (formato rackcad-variables 1.0)"]
discovery_ref: docs/initiatives/I-84-biblioteca-de-variables.md §3
freeze_ref:
freeze_delta_ref:
amendment_refs: []
ov_assignment_ref: docs/initiatives/I-84-biblioteca-de-variables.md §7
decision_refs: [docs/initiatives/I-84-biblioteca-de-variables.md §5]
evidence_ref: docs/initiatives/I-84-biblioteca-de-variables.md §8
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

# I-84 — Biblioteca de variables por cliente (ID26)

Proceso corto (CD-L03-05): **este es el único documento de la unidad**, con pruebas automáticas, una revisión al final y la validación
del Owner. Abierta por encargo nocturno del Owner del 20 al 21 de diciembre de 2026 (caso (d) de [WORKFLOW](../WORKFLOW.md) §2), que pidió
dejar candidatos listos para validar, **sin integrar**.

## 1. Objetivo

Guardar los valores típicos de un cliente y reutilizarlos en otro dibujo: exportar un conjunto de variables de proyecto desde la página
«Variables» a un archivo portátil y versionado, e importarlo en el borrador de otro dibujo, con vista previa, sin reemplazar nada.

## 2. Fuera

- Plantillas de geometría, piezas, clientes reales, reglas del BOM, precios y el motor de fórmulas.
- Interoperabilidad con el Cotizador.
- Exportar el borrador sin escribir: se exporta lo que tiene el dibujo.
- Reemplazar una variable del dibujo con la del archivo: nunca, ni a petición (no se pidió; §5 D-3).
- El editor clásico (ADR-0052).

## 3. Cómo funciona

1. **«Exportar…»** (página «Variables», junto a «Nueva variable de lista»): una lista con las variables del dibujo, todas marcadas, y
   «Guardar archivo…». Una variable que usa una fórmula elegida va también, y el mensaje lo dice.
2. **El archivo** (`.json`): `{"format": "rackcad-variables", "formatVersion": "1.0", "variables": <registro>}`. El registro es el mismo
   documento que guarda el DWG, escrito por el mismo store: el número con su unidad (`1.2[m]`), el Sí/No, la condición, la opción de una
   lista por su texto, el texto y la fórmula como árbol ya ligado. Se lee con ese mismo store, así que sus reglas son las del dibujo.
3. **«Importar…»**: se elige el archivo y aparece la vista previa. Cada variable dice qué le pasa:
   - **se agrega**, si el borrador no tiene su nombre;
   - **ya está igual: se omite**, si el borrador la tiene con el mismo nombre, tipo y valor; lo que la usa usa la del dibujo;
   - **con otro valor**: se agrega como «Nombre 2» (por defecto), **o** «Usar la del dibujo», **o** «No importarla»;
   - **de otro tipo**: nunca se enlaza; se agrega como «Nombre 2» o no se importa;
   - **no se importa**, si se desmarca y nada de lo elegido la usa; si la usa, va igual y dice «La usa «X»».
4. **Nada cambia hasta «Agregar al borrador»**. Entonces las variables entran como filas **nuevas** del borrador; las referencias de sus
   fórmulas siguen a la variable donde aterrizó cada una (nueva o del dibujo). El dibujo cambia solo con «Actualizar», en su única orden
   y con un solo «U»; «Descartar» descarta todo el borrador, también estas. «Cancelar» o cerrar el diálogo no cambian nada.
5. **Se rechaza entero**, sin tocar el borrador: lo que no es JSON o no es una biblioteca, una versión del archivo o del registro más
   nueva o ilegible, un tipo o una definición desconocidos, dos variables con la misma identidad o el mismo nombre, una fórmula que usa una
   variable que no está en el archivo, fórmulas en círculo, y la decisión «No importarla» para una variable que usa otra importada.
6. Una opción de lista que no está en las listas de este dibujo se avisa en la vista previa; la fila entra con su error, que el lote
   del borrador ya dice, y «Actualizar» no escribe hasta corregirla.

## 4. Puntos que toca

- **Nuevos:** `src/RackCad.Application/ProjectVariables/ProjectVariablesLibrary.cs` (formato, lectura, exportación y plan de la
  importación, PURO); `src/RackCad.UI/VentanaRackCad/VariablesPageViewModel.Library.cs`, `VariablesPageView.Library.cs` y
  `VariablesLibraryFiles.cs` (diálogos y disco detrás de una interfaz).
- **Existentes, aditivo:** `VariablesPageViewModel.cs` (dos líneas: cerrar la vista previa al leer y avisar de sus propiedades) y
  `VariablesPageView.xaml` (los dos botones y los dos paneles).
- No toca el Plugin, el registro del DWG ni su esquema.

## 5. Decisiones de esta sesión (sin decisión del Owner pendiente que bloquee)

- **D-1 Formato.** JSON con el registro del DWG envuelto, en vez de un esquema nuevo: no hay otro estándar de intercambio de variables
  en el repo y así no hay una segunda definición de qué es legible.
- **D-2 Identidades.** El archivo conserva los GUID del dibujo de origen solo para unir sus referencias; al importar, el lote acuña ids
  nuevos, como para una variable escrita a mano. Un GUID del archivo nunca llega al dibujo de destino.
- **D-3 Conflictos.** Por defecto se agrega con otro nombre (sufijo « 2», « 3»…); nunca se reemplaza. Un nombre que termina en número
  se escribe entre llaves en una fórmula (`{Holgura 2}`), como cualquier nombre que no se lee suelto.
- **D-4 Igualdad.** «Ya está igual» exige mismo nombre (sin mayúsculas), tipo compatible (los dos números son uno desde ADR-0080) y la
  misma definición después de enlazar sus referencias; un número se compara por su valor en pulgadas (`1.2[m]` = `120[cm]`), una opción sin
  mayúsculas.
- **D-5 Exportar** escribe lo del dibujo, no el borrador (lo que «Actualizar» todavía no escribió puede tener errores).
- **D-6 Validación completa al leer.** Además del store, el archivo pasa en seco por el lote de la página sobre un dibujo vacío: un número
  negativo, un Sí/No que no es 1 ni 0, una fórmula de otro tipo o un texto que la página no acepta rechazan el archivo entero. La opción
  de una lista no se juzga ahí (depende del catálogo de destino): la vista previa avisa.
- **D-7 Límite.** Hasta 2000 variables por archivo; más se rechaza sin recorrerlo (acota la profundidad de los recorridos de fórmulas).
- **D-8 Vista previa viva.** Con la vista previa abierta, cualquier cambio del borrador la vuelve a calcular; la decisión de un conflicto
  se recuerda aunque el conflicto desaparezca y vuelva.
- **Conocido, menor:** una variable importada puede tomar el nombre de una fila que el borrador marca «Se eliminará»; si después se
  deshace esa eliminación, el lote dice «Ya hay otra variable con este nombre» y «Actualizar» no escribe.
- **Dudas para el Owner** (se conservó lo descrito arriba): (a) ¿el sufijo « 2» le sirve, o prefiere otro, como «(importada)»?; (b) ¿quiere
  poder reemplazar a propósito el valor de una variable del dibujo con el del archivo (hoy no se ofrece)?; (c) ¿el límite de 2000
  variables por archivo le basta?

## 6. Pruebas

- **Core:** `ProjectVariablesLibraryTests` — ida y vuelta de todos los tipos en un dibujo vacío y reapertura (store), selección parcial
  con dependencias, dibujo existente (igual, conflicto, tipo incompatible), usar la del dibujo, reimportar en el mismo dibujo con un
  valor cambiado (claves del archivo = claves del borrador), importar dos veces, opción desconocida y los rechazos de §3.5.
- **UI:** `VariablesLibraryPageTests` — exportar, cancelar, borrador sin escribir, vista previa sin cambios, confirmar, la orden de
  «Actualizar», «Descartar», conflicto con y sin «Usar la del dibujo», borrador sin escribir no reemplazado, selección parcial, rechazos,
  nueva lectura y registro bloqueado; la vista con nombres accesibles y sin errores de binding.
- **Sensibilidad:** cuatro reglas desactivadas una a una ponen las pruebas en rojo (§8).

## 7. Validación del Owner

Con el DLL Debug del Candidato de este worktree y la guía de §8. No la ejecuta ni la aprueba la sesión.

## 8. Resultado

Se completa al preparar el Candidato.

## Cierre conjunto del 2026-12-21

Biblioteca de variables en JSON con dependencias y vista previa de conflictos. [Validación y alcance final](../automation/evidence/I-82-I-87-conjunta.md).
