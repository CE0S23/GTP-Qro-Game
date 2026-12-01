---
title: "Reporte de Pruebas — GTP QroCITY stories (SA 1.4)"
fecha: 2026-11-26
responsable: Orlando Rubio Cabrera
version_probada: "Beta Hito 04 · Unity 6000.4.0f1 · Windows 64 bits"
estado: "Cerrado — versión final en Entrega/Reporte de Pruebas - GTP QroCITY stories.pdf (24 errores: Alta 8, Media 6, Baja 10)"
tags: [GTP, pruebas, reporte, SA-1.4]
---

# Reporte de Pruebas (SA 1.4)

> [!success] Versión final (1 de diciembre de 2026)
> Esta nota es el borrador de trabajo. **El reporte que se entrega es `Entrega/Reporte de Pruebas - GTP QroCITY stories.pdf`** (y su `.docx` editable). En esa versión:
> - las severidades son tres: Alta, Media y Baja; E-01 y E-02 pasan de "Crítica" a Alta;
> - se agregó **E-24**: la versión web en Unity Play se veía oscura y ya está corregida;
> - hay 24 errores (Alta 8, Media 6, Baja 10), 57/57 pruebas automáticas y 11 casos manuales;
> - incluye un anexo con 9 capturas.
>
> El cumplimiento está detallado en [[Reporte de Cumplimiento - Lista de Cotejo]].

Volver a [[Bienvenido|Memoria del Juego]] · Plan: [[Plan de desarrollo - Evaluacion II]] · Pendientes: [[Parte 2 - Orlando (pendientes)]] · Cambios: [[Hito 04 - Pruebas y publicacion]]

## 1. Alcance y método

| Dato | Valor |
| --- | --- |
| Juego | GTP QroCITY stories (beta), compilación Windows 64 bits *release* |
| Motor | Unity 6000.4.0f1 · URP 17.4 · Cinemachine 3.1.8 · AI Navigation 2.0.11 |
| Base del código | commit `ebfc2ed` (Hito 03) + correcciones del Hito 04 |
| Equipo de prueba | Windows 11 Home 64 bits, teclado y mouse |
| Fechas | 2026-11-25 (errores del Hito 03, César) y 2026-11-26 (Parte 2, Orlando) |

Se combinaron cuatro métodos. La columna **Detectado por** de cada error dice cuál lo encontró:

1. **Revisión del código** escena por escena (rutas de estado, física, IA y UI), buscando casos que la prueba manual difícilmente encuentra a la primera: reintentos sin batería, reapariciones, escondites, cambios de nivel.
2. **Pruebas automáticas** de Unity Test Runner: las 31 del Hito 03 más 8 nuevas de regresión (sección 4). Resultado final: **39/39 aprobadas** (14 EditMode + 25 PlayMode).
3. **Recorrido automático en la compilación** (`-gtpCapturas`): recorre las 7 escenas, los minijuegos, el Game Over y los dos finales con el flujo real y guarda capturas. Sin excepciones en el log del ejecutable.
4. **Errores encontrados por César durante el Hito 03** y ya corregidos (documentados en [[Hito 03 - Game feel, IA y optimizacion#Correcciones de errores del beta]]).

**Severidad** (definida en el plan): **Crítica** — cierra el juego, bloquea el avance o hace imposible terminar. **Alta** — falla una función principal (detección, intentos, puntaje, decisión), pero se puede seguir. **Media** — comportamiento incorrecto que no impide jugar. **Baja** — detalles visuales, textos, pulido.
**Prioridad**: Alta (corregir antes de publicar), Media (corregir en esta versión si hay tiempo), Baja (puede esperar).
**Frecuencia**: Siempre · A veces · Rara vez (en las condiciones descritas en los pasos).

## 2. Resumen

| Severidad | Registrados | Corregidos | Abiertos | Meta de la rúbrica (≥ 5) |
| --- | --- | --- | --- | --- |
| Crítica | 2 | 2 | 0 | ⚠️ faltan 3 (prueba manual, sección 5) |
| Alta | 5 | 5 | 0 | ✅ |
| Media | 6 | 6 | 0 | ✅ |
| Baja | 10 | 8 | 2 | ✅ |
| **Total** | **23** | **21** | **2** | |

> **Honestidad del reporte:** no se inventaron errores para llenar la cuota. Las severidades Alta, Media y Baja ya cumplen. Para Crítica solo hay 2 confirmados; la prueba manual completa de las dos rutas (sección 5) es la que debe encontrar los que falten. Si después de jugarla no aparecen más críticos, se documenta así ante el profesor: es evidencia de estabilidad, no un hueco del reporte.

| ID | Error | Severidad | Prioridad | Frecuencia | Estado |
| --- | --- | --- | --- | --- | --- |
| E-01 | Reintentar un nivel con la batería casi en 0 % lleva a un Game Over seguro: el juego no se puede terminar | Crítica | Alta | Siempre (si el nivel empezó con ≤ 1 %) | Corregido |
| E-02 | Excepción al cargar escenas: `InitializeNavMeshPath` en un constructor | Crítica | Alta | Siempre | Corregido (Hito 03) |
| E-03 | Los intentos perdidos se arrastran al siguiente nivel aunque la regla es "3 intentos por nivel" | Alta | Alta | Siempre | Corregido |
| E-04 | Al esconderse del asaltante, este se queda junto al contenedor y atrapa al jugador al salir | Alta | Alta | Siempre | Corregido |
| E-05 | Tras reaparecer en la casa de la novia, el policía alcanza otra vez al jugador casi sin margen | Alta | Alta | A veces | Corregido |
| E-06 | Los perseguidores van en línea recta y se atoran en autos y esquinas | Alta | Alta | A veces | Corregido (Hito 03) |
| E-07 | Una salida desbloqueada con el jugador ya dentro no completa el nivel | Alta | Alta | A veces | Corregido (Hito 03) |
| E-08 | El fin del tramo de sigilo se puede rodear por el borde norte y no se otorga el bono | Media | Media | Siempre (por esa ruta) | Corregido |
| E-09 | Los puntos de control del Barrio se pueden rodear por el borde norte | Media | Media | Siempre (por esa ruta) | Corregido |
| E-10 | Orlando (y otros personajes) tapan la línea de visión de la policía: sirven de escudo | Media | Media | A veces | Corregido |
| E-11 | Escondido en un contenedor, una patrulla que pasa al lado empuja al jugador | Media | Media | A veces | Corregido |
| E-12 | Los compañeros pueden reaparecer dentro de un auto, árbol o pared al alcanzar al jugador | Media | Baja | Rara vez | Corregido |
| E-13 | Cada cambio de color crea una copia de material que no se libera (memoria) | Media | Media | Siempre | Corregido (Hito 03) |
| E-14 | Al dar Play directo en la Ruta del Mal, el Spot muestra el final del Bien | Baja | Baja | Siempre (solo en el editor) | Corregido |
| E-15 | Los textos 3D del mundo ("EL SPOT", nombres) se leen encimados sobre el resumen final | Baja | Baja | Siempre | Corregido |
| E-16 | Un pensamiento en pantalla queda tapado (y cortado) por la caja de diálogo | Baja | Baja | A veces | Corregido |
| E-17 | Abandonar la ganzúa con Esc dice "Se resbaló la ganzúa" | Baja | Baja | Siempre | Corregido |
| E-18 | Sale polvo de "correr" aunque el jugador está detenido contra una pared | Baja | Baja | Siempre | Corregido |
| E-19 | Pausa, Game Over y el resumen final no responden al teclado la primera vez que se abren | Baja | Media | Siempre (sin usar antes el mouse) | Corregido |
| E-20 | El panel de Controles no explica cómo avanzar diálogos ni cómo elegir en la decisión | Baja | Baja | Siempre | Corregido |
| E-21 | El cursor del mouse queda visible encima del juego mientras se explora | Baja | Baja | Siempre | Corregido |
| E-22 | El juego no tiene música ni efectos de sonido | Baja | Baja | Siempre | Corregido (efectos: Hito 05; música: Hito 07) |
| E-23 | La sonda de rendimiento se detiene si la ventana pierde el foco | Baja | Baja | Siempre | Corregido (Hito 03) |

## 3. Fichas de error

Cada ficha tiene los 7 campos que pide la rúbrica (1.4.1 a 1.4.7).

### E-01 · Reintento sin batería: imposible terminar

- **Descripción:** al perder por batería (0 %) y elegir *Reintentar nivel*, el nivel se reinicia con la batería que tenía al empezar ese nivel, con un mínimo de 1 %. Si el jugador llegó al nivel con ~1 %, la batería vuelve a agotarse en menos de un minuto y cada reintento termina en otro Game Over. La única salida es volver al menú y empezar toda la partida.
- **Pasos para reproducir:** 1. Iniciar partida y explorar sin recoger baterías hasta llegar a un nivel con ~1 % (con la descarga de 1.2 %/min tarda ~9 min; para probar rápido, bajar `startBattery` a 2 en `GameConfig.asset`). 2. Esperar a que la batería llegue a 0 %. 3. Pulsar *Reintentar nivel*. 4. Observar que en ~50 s vuelve el Game Over.
- **Información adicional:** cualquier escena jugable. Causa: `GameSession.RestoreLevelStart` usaba `Math.Max(battery, 1f)`. Detectado por revisión del código.
- **Comportamiento esperado:** reintentar debe dar una oportunidad real de terminar el nivel.
- **Frecuencia:** Siempre (cuando el nivel empezó con ≤ 1 %).
- **Severidad:** Crítica. **Prioridad:** Alta.
- **Corrección:** el reintento garantiza un mínimo de **5 %** (`GameSession.MinRetryBattery`). Prueba: `RestoreLevelStart_WithAlmostEmptyBattery_GivesMinimumToRetry`.

### E-02 · Excepción al cargar escenas con NavMesh

- **Descripción:** al cargar cualquier escena con perseguidores, patrullas o compañeros aparecía la excepción *InitializeNavMeshPath is not allowed to be called from a MonoBehaviour constructor*; la navegación de esos NPC quedaba rota.
- **Pasos para reproducir:** (versión previa a la corrección) 1. Abrir `Escena_Barrio`. 2. Pulsar Play. 3. Ver la consola.
- **Información adicional:** se creaba un `NavMeshPath` en un inicializador de campo de `NavSteering`. Detectado por César con las pruebas PlayMode del Hito 03.
- **Comportamiento esperado:** cargar sin errores y que los NPC naveguen por el NavMesh.
- **Frecuencia:** Siempre. **Severidad:** Crítica. **Prioridad:** Alta.
- **Corrección (Hito 03):** el `NavMeshPath` se crea al primer uso (`NavSteering.Repath`).

### E-03 · Los intentos no se reinician al cambiar de nivel

- **Descripción:** el tutorial, el menú de Controles y la documentación dicen "3 intentos por nivel", pero los intentos perdidos se arrastraban: perder 2 en el Barrio dejaba solo 1 para la Ruta del Mal.
- **Pasos para reproducir:** 1. En el Barrio, dejarse ver por una patrulla hasta perder 2 intentos. 2. Terminar el Barrio y la Encrucijada. 3. Ver "Intentos: 1" en el celular al empezar la ruta.
- **Información adicional:** `GameManager.OnSceneLoaded` solo guardaba la "foto" del inicio de nivel. Detectado por revisión del código contra el plan (§3) y el texto del tutorial.
- **Comportamiento esperado:** cada nivel nuevo empieza con 3 intentos.
- **Frecuencia:** Siempre. **Severidad:** Alta. **Prioridad:** Alta.
- **Corrección:** `GameSession.RefillLives()` al entrar a un nivel nuevo. Pruebas: `RefillLives_RestoresMaxLives_AndNotifiesOnlyWhenChanged`, `E03_NewLevel_RefillsLives`.

### E-04 · Esconderse del asaltante no sirve

- **Descripción:** si el asaltante persigue al jugador y este se esconde en el contenedor del Barrio, el asaltante se detiene donde perdió el rastro (pegado al contenedor). Al salir, lo vuelve a ver a menos de 1 m y lo atrapa en ese mismo instante.
- **Pasos para reproducir:** 1. Barrio: acercarse al asaltante (zona del primer contenedor). 2. Cuando persiga, entrar al contenedor (E). 3. Esperar 2–3 s y salir (E). 4. Se pierde un intento al instante.
- **Información adicional:** `ChaserNPC` ponía velocidad 0 al perder el rastro, aunque el comentario decía "vuelve a casa". Detectado por revisión del código.
- **Comportamiento esperado:** al perder al jugador, el perseguidor regresa a su lugar y no se reactiva de inmediato.
- **Frecuencia:** Siempre. **Severidad:** Alta. **Prioridad:** Alta.
- **Corrección:** regresa a su punto de inicio y espera 3 s antes de poder reactivarse por cercanía. Prueba: `E04_Chaser_LosesTrackWhenPlayerHides_AndDoesNotReactivateAtOnce`.

### E-05 · Reaparición junto al policía del altercado

- **Descripción:** en la Ruta del Mal, el punto de control de la casa de la novia está a ~7 m de donde reaparece el policía que persigue. Al perder un intento, el policía vuelve a perseguir en el acto; si el jugador no corre en el primer segundo, al terminar la invulnerabilidad (2 s) lo atrapa otra vez, y en pocos segundos llega el Game Over, que obliga a repetir toda la ruta (redada y ganzúa).
- **Pasos para reproducir:** 1. Ruta del Mal: pasar la revelación en la casa de la novia. 2. Dejarse alcanzar por el policía. 3. Tras reaparecer, no moverse durante 2 s. 4. Se pierde otro intento.
- **Información adicional:** `ChaserNPC.ResetChaser` reactivaba la persecución sin pausa. Detectado por revisión del código (posiciones del constructor de escenas).
- **Comportamiento esperado:** después de reaparecer, tener margen para orientarse y correr.
- **Frecuencia:** A veces (depende de la reacción del jugador). **Severidad:** Alta. **Prioridad:** Alta.
- **Corrección:** tras la reaparición el perseguidor espera quieto la mitad de la invulnerabilidad + 0.75 s (1.75 s) antes de volver a correr.

### E-06 · Perseguidores atorados en esquinas

- **Descripción:** el asaltante y el policía iban en línea recta hacia el jugador y se quedaban atorados detrás de autos, contenedores y esquinas del callejón.
- **Pasos para reproducir:** (versión beta del Hito 02) 1. Barrio: activar al asaltante. 2. Poner un auto entre ambos. 3. El asaltante empuja contra el auto sin rodearlo.
- **Información adicional:** limitación documentada en el [[Hito 02 - Beta jugable#Limitaciones conocidas]].
- **Comportamiento esperado:** rodear obstáculos.
- **Frecuencia:** A veces. **Severidad:** Alta. **Prioridad:** Alta.
- **Corrección (Hito 03):** rutas del NavMesh (`NavSteering`). Prueba: `Chaser_UsesNavMeshWhileChasing`.

### E-07 · Salida desbloqueada con el jugador dentro

- **Descripción:** si una salida se desbloqueaba mientras el jugador ya estaba en su zona (o entró durante un diálogo), no pasaba nada: había que salir y volver a entrar, y el jugador podía creer que el juego se trabó.
- **Pasos para reproducir:** (versión beta) 1. Cuarto: pararse sobre la salida antes de revisar el celular. 2. Desbloquearla. 3. El nivel no termina.
- **Información adicional:** `LevelExit` solo reaccionaba a `OnTriggerEnter`. Limitación documentada en el Hito 02.
- **Comportamiento esperado:** completar el nivel en cuanto se desbloquea.
- **Frecuencia:** A veces. **Severidad:** Alta. **Prioridad:** Alta.
- **Corrección (Hito 03):** `LevelExit` recuerda si el jugador está dentro. Prueba: `LockedExit_UnlockedWhilePlayerInside_CompletesLevel`.

### E-08 · El fin del sigilo se puede rodear

- **Descripción:** las zonas de evento medían 17 m de fondo centradas en Z = −1.5, pero la calle va de −10 a +10. Quedaba un pasillo de 3 m junto a la barda norte por donde el jugador cruzaba sin tocar la zona *Sigilo_Fin* (Barrio, X = 96) ni *Sigilo_Inicio* (Ruta del Mal, X = 22): el bono de +200 nunca se otorgaba aunque no lo hubieran visto.
- **Pasos para reproducir:** 1. Barrio: cruzar el tramo de las patrullas sin ser detectado. 2. Pasar la zona X ≈ 96 pegado al borde norte (arriba en pantalla). 3. No aparece "¡Sigilo perfecto!".
- **Información adicional:** `GreyboxSceneBuilder` (llamadas a `Zone`). Detectado por revisión del código con las coordenadas de edificios y límites.
- **Comportamiento esperado:** las zonas cubren la calle de lado a lado.
- **Frecuencia:** Siempre (por esa ruta). **Severidad:** Media. **Prioridad:** Media.
- **Corrección:** zonas de 20 m centradas en Z = 0 (`FullDepth`) y escenas regeneradas con el constructor.

### E-09 · Los puntos de control se pueden rodear

- **Descripción:** mismo hueco de E-08 en *Checkpoint_01* (X = 58.5) y *Checkpoint_02* (X = 98) del Barrio: si el jugador los cruza por el borde norte, no se guarda el punto de control y al perder un intento reaparece mucho más atrás.
- **Pasos para reproducir:** 1. Barrio: pasar la zona segura caminando pegado al borde norte. 2. No aparece "Punto de control". 3. Dejarse ver: se reaparece al inicio del nivel.
- **Información adicional:** mismo origen que E-08.
- **Comportamiento esperado:** el punto de control se activa en cualquier carril.
- **Frecuencia:** Siempre (por esa ruta). **Severidad:** Media. **Prioridad:** Media.
- **Corrección:** igual que E-08.

### E-10 · Los personajes tapan la vista de la policía

- **Descripción:** el rayo de línea de visión se detenía en el primer collider. Si Orlando (que sigue al jugador en la Ruta del Mal) quedaba entre un policía y el jugador, el policía no lo veía: Orlando funcionaba como escudo. El cono dibujado también se recortaba en Orlando.
- **Pasos para reproducir:** 1. Ruta del Mal, redada. 2. Ponerse de modo que Orlando quede entre un policía y el jugador. 3. Quedarse en el cono más de 2 s: no se pierde intento.
- **Información adicional:** `ThreatDetector.HasLineOfSight` y `PoliceVisionCone.LateUpdate`. Detectado por revisión del código.
- **Comportamiento esperado:** solo los obstáculos (autos, paredes, contenedores) tapan la vista.
- **Frecuencia:** A veces. **Severidad:** Media. **Prioridad:** Media.
- **Corrección:** el rayo ignora personas (jugador, compañeros, policías, perseguidores). Prueba: `E10_Companion_DoesNotShieldPlayerFromPolice`.

### E-11 · Empujado estando escondido

- **Descripción:** escondido, el jugador sigue siendo un cuerpo físico dinámico. Las patrullas se mueven como cuerpos cinemáticos y, al pasar junto al contenedor (p. ej., *Policia_B* frente al *Contenedor_02* del Barrio), lo empujan; al salir aparece en otro lugar o dentro del cono.
- **Pasos para reproducir:** 1. Barrio: esconderse en el contenedor de abajo (X ≈ 79). 2. Esperar a que pase el policía B por Z = −8. 3. Salir: el jugador está desplazado.
- **Información adicional:** `PlayerStealth.EnterHiding` solo desactivaba el movimiento. Detectado por revisión del código.
- **Comportamiento esperado:** escondido, nada lo mueve.
- **Frecuencia:** A veces. **Severidad:** Media. **Prioridad:** Media.
- **Corrección:** se congela el `Rigidbody` mientras está escondido y se restauran sus restricciones al salir. Prueba: `E11_HiddenPlayer_CannotBePushed`.

### E-12 · Compañeros dentro de obstáculos

- **Descripción:** si un compañero queda a más de 14 m del jugador se teletransporta junto a él, a un punto fijo de desfase; ese punto podía caer dentro de un auto, un árbol o la barda.
- **Pasos para reproducir:** 1. Ruta del Bien: hablar con la novia. 2. Correr hasta separarse más de 14 m pegado a un árbol o la barda. 3. La novia aparece encimada en el obstáculo.
- **Información adicional:** `CompanionFollower.FixedUpdate`. Detectado por revisión del código.
- **Comportamiento esperado:** aparecer en un punto caminable.
- **Frecuencia:** Rara vez. **Severidad:** Media. **Prioridad:** Baja.
- **Corrección:** se usa el punto del NavMesh más cercano (`NavMesh.SamplePosition`); sin NavMesh, la posición del jugador.

### E-13 · Copias de material sin liberar

- **Descripción:** `RendererColor` usaba `renderer.material`, que crea una copia del material por objeto cada vez que cambia de color (salidas, puntos de control, foco). Las copias se acumulaban en memoria.
- **Pasos para reproducir:** (versión beta) 1. Recargar varias veces el Barrio. 2. Ver *Materials* en el Memory Profiler: crece.
- **Información adicional:** detectado por César en el análisis de memoria del Hito 03 ([[Analisis de Optimizacion (AU 4.1)]]).
- **Comportamiento esperado:** cambiar colores sin crear materiales.
- **Frecuencia:** Siempre. **Severidad:** Media. **Prioridad:** Media.
- **Corrección (Hito 03):** `MaterialPropertyBlock`.

### E-14 · Final equivocado al probar una ruta suelta

- **Descripción:** al dar Play directo en `Escena_RutaMal` (sin pasar por la Encrucijada) y llegar al Spot, se mostraba el **final del Bien**, porque la ruta guardada estaba vacía y el Spot usa Bien por defecto.
- **Pasos para reproducir:** 1. Abrir `Escena_RutaMal` en el editor. 2. Play y llegar a la salida. 3. En el Spot aparecen la novia y el amigo.
- **Información adicional:** solo afecta a las pruebas en el editor; en el juego normal la ruta siempre se elige en la Encrucijada.
- **Comportamiento esperado:** el final corresponde a la ruta jugada.
- **Frecuencia:** Siempre (solo en el editor). **Severidad:** Baja. **Prioridad:** Baja.
- **Corrección:** si no hay ruta guardada, se deduce de la escena de ruta cargada.

### E-15 · Textos 3D encimados sobre el resumen final

- **Descripción:** el fondo del resumen final era 82 % opaco; los textos 3D brillantes del mundo ("EL SPOT", los nombres "Novia" y "Amigo") se seguían leyendo y quedaban encimados con "FINAL DEL BIEN" y las líneas del puntaje.
- **Pasos para reproducir:** 1. Terminar cualquier ruta. 2. En el resumen, mirar el título y la línea del puntaje. 3. "EL SPOT" se lee mezclado con "FINAL DEL BIEN".
- **Información adicional:** `SummaryPanel`. Detectado en la captura `15_final_bien_resumen` del recorrido automático (`Adjuntos/Capturas`).
- **Comportamiento esperado:** el resumen se lee limpio.
- **Frecuencia:** Siempre. **Severidad:** Baja. **Prioridad:** Baja.
- **Corrección:** fondo del resumen a 94 % de opacidad.

### E-16 · Pensamiento tapado por un diálogo

- **Descripción:** si un pensamiento (texto en cursiva) está en pantalla y se abre un diálogo, la caja de diálogo lo tapa a medias y se pierde.
- **Pasos para reproducir:** 1. Cuarto: caminar a la salida antes de revisar el celular ("Primero debería revisar mi celular."). 2. Ir de inmediato al celular y pulsar E. 3. El pensamiento queda detrás de la caja.
- **Información adicional:** `DialogueBox.Play`.
- **Comportamiento esperado:** no mostrar textos encimados.
- **Frecuencia:** A veces. **Severidad:** Baja. **Prioridad:** Baja.
- **Corrección:** al abrir un diálogo se quita el pensamiento.

### E-17 · Mensaje incorrecto al abandonar la ganzúa

- **Descripción:** al salir del minijuego de la cerradura con Esc aparece "Se resbaló la ganzúa... otra vez.", como si hubiera fallado.
- **Pasos para reproducir:** 1. Ruta del Mal: llegar al portón y pulsar E. 2. Pulsar Esc. 3. Leer el pensamiento.
- **Información adicional:** `MinigameManager` no distinguía abandonar de fallar.
- **Comportamiento esperado:** un mensaje acorde a abandonar.
- **Frecuencia:** Siempre. **Severidad:** Baja. **Prioridad:** Baja.
- **Corrección:** `MinigameManager.LastWasAbandoned`; muestra "Mejor lo intento en un momento."

### E-18 · Polvo al correr contra una pared

- **Descripción:** con Shift y una dirección pulsadas contra una pared, el jugador no se mueve pero sigue saliendo el polvo de correr.
- **Pasos para reproducir:** 1. Cualquier nivel: caminar hacia una pared. 2. Mantener Shift + dirección. 3. Sale polvo.
- **Información adicional:** `FeedbackFX` usaba solo la tecla pulsada.
- **Comportamiento esperado:** polvo solo con desplazamiento real.
- **Frecuencia:** Siempre. **Severidad:** Baja. **Prioridad:** Baja.
- **Corrección:** exige rapidez real ≥ 1 m/s (`PlayerMovement.CurrentSpeed`).

### E-19 · Pausa, Game Over y resumen sin teclado

- **Descripción:** al abrirse, Pausa, Game Over y el resumen final no tienen ningún botón seleccionado: con teclado no se puede elegir "Reintentar", "Menú principal" ni "Volver al menú"; hay que usar el mouse. (Después de hacer clic una vez, el botón queda seleccionado y el teclado ya funciona, por eso solo falla mientras no se haya usado el mouse en ese panel.)
- **Pasos para reproducir:** 1. Iniciar partida sin tocar el mouse. 2. Pulsar Esc. 3. Usar flechas y Enter: no pasa nada.
- **Información adicional:** `PausePanel`, `GameOverPanel`, `SummaryPanel`.
- **Comportamiento esperado:** se puede jugar todo con teclado (requisito del manual).
- **Frecuencia:** Siempre (sin haber usado el mouse en ese panel). **Severidad:** Baja. **Prioridad:** Media.
- **Corrección:** al abrirse se selecciona el primer botón (flechas para moverse, Enter/Espacio para elegir).

### E-20 · Controles incompletos en el menú

- **Descripción:** el panel *Controles* del menú principal no dice cómo avanzar los diálogos (E, Espacio o clic) ni cómo elegir en la decisión de la Encrucijada (1 / 2 o clic). El jugador lo descubre solo por el texto pequeño de la caja de diálogo.
- **Pasos para reproducir:** 1. Menú principal → *Controles*. 2. Leer la lista. 3. No aparecen diálogos ni decisión.
- **Información adicional:** `MainMenu`.
- **Comportamiento esperado:** el panel lista todos los controles del juego (los mismos del manual).
- **Frecuencia:** Siempre. **Severidad:** Baja. **Prioridad:** Baja.
- **Corrección:** se agregaron las dos líneas al panel.

### E-21 · Cursor visible durante el juego

- **Descripción:** el cursor del mouse queda encima de la escena mientras se explora (se controla solo con teclado) y tapa el HUD o al personaje.
- **Pasos para reproducir:** 1. Iniciar partida en pantalla completa. 2. Dejar el mouse en el centro. 3. El cursor se ve sobre el juego.
- **Información adicional:** no se controlaba `Cursor.visible`.
- **Comportamiento esperado:** cursor oculto al explorar y visible en menús, diálogos, decisión, minijuegos y Game Over.
- **Frecuencia:** Siempre. **Severidad:** Baja. **Prioridad:** Baja.
- **Corrección:** `GameManager.SetState` alterna `Cursor.visible`.

### E-22 · Sin audio

- **Descripción:** el juego no tiene música ni efectos de sonido; el GDD menciona el beat del atardecer y sirenas en la redada.
- **Pasos para reproducir:** 1. Jugar cualquier nivel con el volumen alto. 2. No se escucha nada.
- **Información adicional:** limitación conocida del beta ([[Hito 02 - Beta jugable#Limitaciones conocidas]]).
- **Comportamiento esperado:** música de fondo y efectos (pasos, sirenas, detección, minijuegos).
- **Frecuencia:** Siempre. **Severidad:** Baja. **Prioridad:** Baja.
- **Estado:** **Corregido.** Efectos de sonido en [[Hito 05 - Diseno, policias y sonido]]; música de fondo en [[Hito 07 - Musica de fondo]] (2026-12-01).

### E-23 · La sonda de rendimiento se pausa sin foco

- **Descripción:** la sonda `-gtpPerf` dejaba de medir si la ventana perdía el foco, porque Unity pausa el juego en segundo plano.
- **Pasos para reproducir:** (versión previa) 1. Lanzar el ejecutable con `-gtpPerf`. 2. Cambiar a otra ventana. 3. La medición se detiene.
- **Información adicional:** detectado por César al medir para [[Analisis de Optimizacion (AU 4.1)]].
- **Comportamiento esperado:** medir aunque la ventana no tenga el foco.
- **Frecuencia:** Siempre. **Severidad:** Baja. **Prioridad:** Baja.
- **Corrección (Hito 03):** `Application.runInBackground = true` durante la sonda. (Lo mismo se aplicó al recorrido de capturas del Hito 04.)

## 4. Pruebas automáticas

**39/39 aprobadas** el 2026-11-26 en Unity 6000.4.0f1 (modo batch). Las 8 nuevas del Hito 04 cubren los errores corregidos:

| Prueba | Tipo | Error |
| --- | --- | --- |
| `RestoreLevelStart_WithAlmostEmptyBattery_GivesMinimumToRetry` | EditMode | E-01 |
| `RestoreLevelStart_WithEnoughBattery_KeepsLevelStartValue` | EditMode | E-01 (no cambia el caso normal) |
| `RefillLives_RestoresMaxLives_AndNotifiesOnlyWhenChanged` | EditMode | E-03 |
| `PlayTime_Accumulates_SurvivesRetry_AndFormatsAsMinutes` | EditMode | Tiempo de partida (SA 1.1) |
| `E03_NewLevel_RefillsLives` | PlayMode | E-03 |
| `E04_Chaser_LosesTrackWhenPlayerHides_AndDoesNotReactivateAtOnce` | PlayMode | E-04 |
| `E10_Companion_DoesNotShieldPlayerFromPolice` | PlayMode | E-10 |
| `E11_HiddenPlayer_CannotBePushed` | PlayMode | E-11 |

Para repetirlas: *Window → General → Test Runner* → EditMode y PlayMode → *Run All*. Por línea de comandos: `Unity.exe -batchmode -projectPath "Game/GTP Qro" -runTests -testPlatform PlayMode -testResults resultados.xml`.

## 5. Prueba manual pendiente (para completar Crítica)

La prueba manual con teclado es la que falta. Jugar el `.exe` de la compilación (no el editor), **ambas rutas completas**, y registrar cada error nuevo como E-24, E-25… con la misma ficha. Casos con más riesgo de error crítico (bloqueo, cierre o imposible terminar):

| # | Caso | Qué observar |
| --- | --- | --- |
| M-01 | Partida completa por la Ruta del Bien y otra por la del Mal, leyendo todo | Que termine; anotar el **Tiempo de partida** del resumen (SA 1.1 pide ≥ 5 min) |
| M-02 | Alt+Tab y minimizar durante un diálogo, un minijuego y la decisión | Que al volver se pueda seguir |
| M-03 | Esc + *Reiniciar nivel* en cada escena, y *Reintentar nivel* tras Game Over por intentos y por batería | Que el nivel quede jugable: salidas, objetivos, NPC |
| M-04 | Pulsar E muy rápido al terminar diálogos (Orlando → decisión, puerta del Punto, novia/amigo) | Que no se salte la decisión ni quede la pantalla congelada |
| M-05 | Esconderse y salir varias veces con una patrulla y con el foco del helicóptero encima | Que no quede atorado ni fuera del mapa |
| M-06 | Empujarse contra las bardas mientras pasa una patrulla, y correr contra esquinas | Que el jugador no atraviese paredes |
| M-07 | Perder los 3 intentos en la redada y reintentar 3 veces seguidas | Que la redada se vuelva a activar y el portón siga forzable |
| M-08 | Ejecutar a 1024×768 en ventana, 1920×1080 y pantalla completa | Textos legibles, botones accesibles |
| M-09 | Jugar 15 min o más (dar vueltas en el Barrio) | Sin cierres ni bajones de FPS |
| M-10 | En el final del Mal, abandonar el encendedor con Esc y no pulsar nada | Que el final continúe y llegue al resumen |

Si al terminar no aparecen errores críticos nuevos, anotarlo aquí con la fecha y los casos ejecutados.

| Ruta | Tiempo de partida (resumen) | Fecha | Notas |
| --- | --- | --- | --- |
| Bien | | | |
| Mal | | | |
