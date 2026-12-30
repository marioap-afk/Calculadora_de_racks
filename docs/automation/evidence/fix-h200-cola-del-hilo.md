# Evidencia — las pruebas de la ventana de renombrar recogían errores de enlace ajenos

Fecha: 2026-12-29. Workflow V2, arreglo puntual (WORKFLOW §2, caso b), sin iniciativa ni commit de reclamo. **Solo cambia
`H200RenameWindowTests.cs`; el producto no cambia.** Se entrega en `fix/cambios-datos-dibujo-y-copias`, local.

## 1. Qué se vio

`ALineIsLookedAtAgainWhenItChangesAndTheTakenOutWithAReasonStay` falló a ratos con «Cannot find source for binding with reference
'ElementName…'»: en una corrida completa de interfaz sobre `124b43fc2`, con las pruebas Legacy incluidas, y en la CI de la rama de I-95 sobre
`c012b136d`, sin ellas. Sobre `124b43fc2` pasó en la corrida sin Legacy.

## 2. Mecanismo, reproducido

- Una ventana que se crea y no se muestra deja sus enlaces por `ElementName` pendientes en el hilo de interfaz, que comparte toda la suite.
- La clase escucha los errores de enlace de todo el proceso y vacía esa cola con un marco. Si queda algo de antes, lo cuenta como suyo.
- Correr la clase sin paralelo evita lo que pasa **a la vez**, no lo que quedó **antes**.
- Medido con los editores clásicos sin mostrar: Selectivo deja 4 errores; Dinámico, 3; Push Back, Cantilever, cama y cabecera, ninguno.
- Con 1 y 5 Selectivos creados en otro turno del hilo la prueba pasa; con 20 y 60 falla. Vaciando antes la cola, pasa siempre.

## 3. Lo que no quedó probado

**El origen exacto de los dos fallos.** Sus registros cortan los mensajes y no dicen qué elemento nombraban. En la corrida local iban justo antes
pruebas que crean y cierran esos editores, pero esa secuencia, corrida aparte 4 veces, no falló. Atribuírselo es una inferencia.

## 4. Arreglo

`Shown` vacía la cola antes de empezar a escuchar. Sigue exigiendo cero errores y ahora los muestra completos, para poder explicar el próximo.

`OnlyTheBindingErrorsOfThisWindowAreTold` comprueba las dos cosas: lo que dejó otra prueba no se cuenta, y **un enlace malo de la propia ventana se
sigue detectando**. Falla sin el cambio y pasa con él.

## 5. Validación exacta

Pendiente al escribir esto: se corre sobre el commit que contiene este documento.
