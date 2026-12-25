# I-93 — Evolución futura del motor geométrico

Informativo. No forma parte del [diseño](I-93-freeze.md) del lote 1, no se congela y no obliga a nada. Salió de su apartado 11 por recomendación de MG-R1, para que pueda cambiar cuando se prepare el lote 2.

El Owner quiere que el motor geométrico llegue a ser una biblioteca independiente de AutoCAD, WPF, Windows y Excel ([decisión](../automation/decisions/I-93.md) §2). Este documento dice qué falta y qué cuida este lote para no estorbar. **No hay ninguna
decisión de esa arquitectura que sea imprescindible tomar ahora.** Las del lote 2 las toma el Owner antes de registrarlo.

## 1. Qué se puede hacer ya, y dónde

| Dónde | Qué |
|---|---|
| **Linux, hoy** | Todo el cálculo de `RackCad.Domain` y `RackCad.Application`: geometría, sistemas, BOM y la suite Core. Con este lote, también ver y medir seis piezas en una página |
| **Linux, pero solo a través de `RackCad.Application`** | El motor geométrico. Está en dos carpetas. En la general, solo un archivo conoce a RackCad; en la de secciones, ocho reciben la definición de la sección del catálogo. No se puede usar sin arrastrar todo Application |
| **Windows** | La interfaz WPF, sus pruebas y la compilación local del Plugin |
| **AutoCAD 2025** | Dibujar, los comandos y probar el paquete instalado |

## 2. Qué podría estorbar, y cómo lo evita este lote

| Riesgo | Qué se hace |
|---|---|
| Que el visor quede atado a los tipos de RackCad | Un solo archivo adaptador los conoce (INV-16 del diseño). Con una biblioteca, solo cambia ese archivo |
| Que la tabla hable el idioma del motor | Papeles y esquinas con nombre propio. La tabla sirve igual para otro motor |
| Que nazca una segunda cuenta | El visor no calcula geometría, y el comparador solo mide |
| Que las pruebas no se puedan llevar a otro proyecto | Van en su carpeta. Las del comparador y la tabla no usan tipos de RackCad |
| Que la página pida un programa instalado | Un solo archivo, sin servicios, pensado también para pantalla táctil y ancho de teléfono. Se probará en Chromium. En un teléfono real no se ha probado, y publicarla en internet no está autorizado |

## 3. Hacia dónde apuntan las dependencias

Cada flecha va de quien usa a quien es usado. El núcleo no conoce a nadie.

```text
  visor de revisión        adaptador de AutoCAD
          │                        │
          └───────────┬────────────┘
                      ▼
               representaciones
     (vistas, cámara, papeles, dibujo neutral)
                      │
                      ▼
  generadores ─► piezas resueltas ◄─ ─ cotizador, RAM Elements
  de sistemas         │                (posibles, sin diseñar)
                      ▼
               núcleo geométrico
  (puntos, contornos, marcos, transformaciones)
```

Las representaciones y los generadores también usan el núcleo directamente. Los generadores no conocen las representaciones, y ni el núcleo ni las piezas conocen AutoCAD, WPF, Windows ni Excel. Hoy todo lo que está bajo el visor y el adaptador vive junto en `RackCad.Application`.

## 4. Lote 2: las dos formas de separar el núcleo

- **A. Mismas fuentes, compiladas dos veces:** dentro de `RackCad.Application` y, aparte, en un proyecto suelto.
- **B. Biblioteca .NET independiente,** que `RackCad.Application` referencia. Es la quinta DLL.

| Criterio | A | B |
|---|---|---|
| Independencia comprobable | Sí, si el CI compila el proyecto suelto | Sí. El compilador impide que conozca a RackCad |
| Simplicidad | Nada nuevo que instalar, pero dos copias compiladas de lo mismo | Una sola copia. Una DLL más |
| Identidad de los tipos | Dos tipos `Contorno` distintos con el mismo nombre | Uno solo |
| Usar la biblioteca y RackCad a la vez | **No compila.** Lo comprobé: error CS0433 | Sí |
| Pruebas y CI en Linux | Sí. Las pruebas de la copia suelta no prueban la que se instala | Sí. Se prueba la misma DLL que se instala |
| Compatibilidad con lo guardado | Igual | Igual. Ningún documento guarda estos tipos |
| Instalación | No cambia | Cambian seis listas de archivos y hay que instalar y probar en AutoCAD. Un paquete sin esa DLL pasa hoy las verificaciones |
| Normas | ADR nuevo | ADR nuevo, revisar ADR-0003 (su paquete «de cuatro DLL»), ADR-0012 y [ARCHITECTURE](../ARCHITECTURE.md) |
| Mantenimiento | Cada cambio se compila y prueba dos veces | Un proyecto con su versión y su contrato |
| Marcha atrás | Revertir | Revertir y reinstalar el paquete de cuatro |
| Ensayado | La parte de cuatro DLL (MG-01). El proyecto suelto, no | El cálculo: 48 528 y 1 120 dibujos idénticos en Linux. En AutoCAD, no |

**Recomendación: B.** Cambia lo que decía la propuesta G01 v2, y el motivo es la dirección del Owner. A era mejor mientras nadie más usara el motor. Si lo van a usar el visor, los sistemas, el cotizador o RAM Elements, A falla
justo ahí: un programa no puede usar a la vez el motor suelto y RackCad. B cuesta más una sola vez, en la instalación.

**Qué falta demostrar antes de elegir B:** que AutoCAD 2025 carga el paquete de cinco DLL; que la verificación detecta si falta una, sacando la lista de las referencias reales; que se puede instalar el de cuatro, el de cinco y
otra vez el de cuatro; y que ninguna rama abierta queda rota. **Si la carga en AutoCAD falla,** queda A.

## 5. Reparto futuro entre sesiones

| Módulo | Contrato común | Depende de | Punto de reunión |
|---|---|---|---|
| Núcleo geométrico | Contornos, marcos, transformaciones y tolerancias | Nada | La tabla y la comparación de dibujos antes y después |
| Piezas resueltas | Identidad, sección, largo y colocación | Núcleo | Lista de piezas de un sistema de prueba |
| Cada sistema (Selectivo, Cantilever…) | Entrada del diseño → piezas | Piezas y núcleo | Sus dibujos y BOM de referencia |
| Representaciones | Piezas → curvas con papel | Piezas y núcleo | La tabla |
| Visor | Curvas → página | Representaciones | La aprobación del Owner |
| Adaptador de AutoCAD | Curvas → entidades | Representaciones | Instalación y prueba en AutoCAD |

Un responsable por módulo y por contrato. Un contrato cambia primero, en su propia entrega, y los demás lo reciben después. Así dos sesiones no escriben el mismo archivo.

## 6. Qué prueba haría falta para cada cambio

Propuesta para discutir. **Hoy no cambia nada:** cada gate y cada Candidato pasan todo lo que piden [AGENTS](../../AGENTS.md) y [WORKFLOW](../WORKFLOW.md).

| Prueba | Cuándo la pediría |
|---|---|
| Rápida del módulo | En cada cambio del módulo |
| De compatibilidad entre módulos | Al cambiar un contrato o consolidar entregas |
| Suite Core completa | Al consolidar, y en todo Candidato |
| WPF | Si cambia la interfaz o un contrato que usa, y en todo Candidato |
| Compilar el Plugin | Si cambia el adaptador o un contrato que usa, y en todo Candidato |
| AutoCAD real | Si cambia el dibujo, un comando o el paquete |

**Al consolidar varias entregas:** comparación de dibujos y BOM antes y después, la tabla en verde, suites completas sobre el SHA unido y la lista de DLL del paquete. **Qué normas habría que revisar:** AGENTS (Core completa en cada gate), WORKFLOW (cuatro
trabajos obligatorios del CI en cada push), ADR-0006, ADR-0012, ARCHITECTURE y el propio CI. Cada una, con decisión del Owner.

## 7. Cómo medir si se gana tiempo

- **Tiempo transcurrido:** de la primera publicación de una rama a su integración, y duración de cada trabajo del CI, leídos de GitHub.
- **Corridas repetidas:** cuántas veces corre una suite completa sobre un cambio que no toca su módulo, y cuántas se repiten sin cambiar código.
- **Fallos detectados:** en qué prueba apareció cada uno, y cuáles escaparon hasta AutoCAD o el Owner. Es el control: si los escapes suben, el ahorro no vale.

**Medido hoy,** en tres corridas del CI: la suite Core tarda de 335 a 394 s; la de interfaz, en dos partes, de 206 a 348 s cada una; la interfaz, de 69 a 93 s; y el Plugin, de 99 a 159 s. Corren a la vez. **No hay ninguna medida de lo que ahorraría separar módulos,** y
aquí no se estima.
