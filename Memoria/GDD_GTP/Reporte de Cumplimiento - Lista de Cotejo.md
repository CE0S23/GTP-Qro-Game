---
title: "Reporte de cumplimiento — Lista de cotejo, Evaluación II"
fecha: 2026-12-01
equipo: "César Osvaldo Ramírez Pérez · Orlando Rubio Cabrera · Mauricio Gabriel Vázquez"
version: "Beta 1.0 · Unity 6000.4.0f1 · commit ac35399 (Hito 07) + compilación WebGL"
tags: [GTP, rubrica, evaluacion-II, portafolio]
---

# Reporte de cumplimiento

*GTP QroCITY stories · Lista de cotejo de la Evaluación II (SA, DE y AU)*

Volver a [[Bienvenido|Memoria del Juego]] · Plan: [[Plan de desarrollo - Evaluacion II]]

Este documento recorre **cada punto de la lista de cotejo** y dice dónde está la evidencia: en el juego, en el código y en los documentos del portafolio. Equipo GTP — Universidad Tecnológica de Querétaro (UTEQ), Proyecto Integrador de Creación de Videojuegos, grupo IDGS16. Docente: Gerardo Ramírez Villareal.

## Resumen

| Criterio | Punto | Estado | Evidencia principal |
| --- | --- | --- | --- |
| SA 1.1 | Beta con eventos, comportamientos, acciones, colisiones, puntaje y vidas | Cumple | Sección 1 |
| SA 1.1 | Duración mínima de 5 minutos, no ciclado | Cumple | Partida medida: **6:08** (Ruta del Bien) y **más de 8:11** (Ruta del Mal) |
| SA 1.2 | Manual de usuario | Cumple | `Manual de Usuario - GTP QroCITY stories.pdf` / `.docx` |
| SA 1.3 | Videojuego en medio de almacenamiento con diseño de empaque | Cumple | Caja de DVD, etiqueta del disco y portada (sección 3) |
| SA 1.4 | Reporte de pruebas con los 7 campos y ≥ 5 errores por severidad | Cumple | 24 errores con los 7 campos: Alta 8, Media 6, Baja 10; 57/57 pruebas automáticas; anexo con 9 capturas |
| SA 1.5 | Publicar el videojuego en una store | Cumple | Publicado en **Unity Play**: <https://play.unity.com/en/games/3402deed-7160-4038-bf82-fa40e5e27f5e/gtp-qrocity-stories> |
| DE 2.1 | Cinemachine con follow, transiciones y camera shake | Cumple | Sección 6 |
| DE 3.1 | Post-processing y partículas | Cumple | Sección 6 |
| DE 4.1 | Blend Trees por velocidad | Cumple | Sección 6 |
| AU 2.1 | ScriptableObjects (datos y eventos fuera de la escena) | Cumple | Sección 7 |
| AU 3.1 | NavMesh para enemigos que persiguen o patrullan | Cumple | Sección 7 |
| AU 4.1 | Reporte del Profiler (FPS y memoria) | Cumple | [[Analisis de Optimizacion (AU 4.1)]] |

> **Regla de la lista:** DE se acredita solo si SA está al 100 %, y AU solo si DE está al 100 %. Con SA completo (1.1 a 1.5), DE y AU cuentan.

## 1. SA 1.1 — Videojuego en versión beta

Historia lineal en siete escenas: Menú → El Cuarto → El Barrio → La Encrucijada → Ruta del Bien **o** Ruta del Mal → El Spot → resumen final. Ninguna escena se repite y la decisión de La Encrucijada no se puede deshacer, así que el recorrido **no es ciclado**.

| Criterio | Dónde se ve en el juego | Código |
| --- | --- | --- |
| **1.1.1 Eventos** | Zonas que disparan acciones al entrar (asalto, redada, revelación, puntos de control, salidas). Al terminar un diálogo se desbloquean salidas, se abre la decisión o empieza una persecución. La música empieza cuando ya se tomaron los audífonos y se revisó el celular. Eventos de sesión: puntaje, intentos, batería y ruta. | `TriggerZone`, `NarrativeInteractable`, `NarrativeSequence`, `LockedGate.OnOpened`, `MusicCue`, eventos de `GameSession` |
| **1.1.2 Comportamientos** | Policías que patrullan, detectan por cono de visión y por cercanía, se acercan y buscan; foco del helicóptero que barre la zona; asaltante y policía que persiguen y se rinden; compañeros que siguen al jugador. | `PatrolRoute`, `PoliceVisionCone`, `SearchlightDetector`, `ChaserNPC`, `CompanionFollower` |
| **1.1.3 Acciones** | Caminar, correr (Shift), agacharse (C), interactuar (E): leer grafitis, hablar, revisar el celular, esconderse, forzar la cerradura y el encendedor (minijuegos); decidir la ruta (1 / 2); pausar (Esc). | `PlayerMovement`, `PlayerInteractor`, `HidingSpot`, `MinigameManager`, `DecisionPanel` |
| **1.1.4 Colisiones** | Física 3D: paredes, autos y edificios bloquean el paso; triggers de zonas, baterías, puntos de control y salidas; raycasts de línea de visión (los muros tapan el cono); contacto con perseguidores. | Colliders de las escenas, `OnTriggerEnter`, `ThreatDetector.HasLineOfSight` |
| **1.1.5 Puntaje** | +100 grafiti, +50 batería, +200 tramo de sigilo perfecto, +150 cerradura, +100 nivel completado, −50 por detección; bono final por batería e intentos; récord guardado. | `GameSession`, `GameConfig`, `EndingController` |
| **1.1.6 Vidas (intentos)** | 3 intentos por nivel. Ser detectado o alcanzado resta uno y regresa al último punto de control. Sin intentos, o con la batería en 0 %, aparece el Game Over con "Reintentar nivel". | `GameManager.ReportPlayerCaught`, `PlayerRespawn`, `Checkpoint`, `GameOverPanel` |

![[Adjuntos/Evidencia_Final/recorrido_05_barrio_sigilo.jpg]]
*El Barrio: HUD con batería, puntos e intentos; policía con cono de visión y anillo de cercanía; alerta "¡TE ESTÁN VIENDO!".*

![[Adjuntos/Evidencia_Final/recorrido_12_game_over.jpg]]
*Game Over con "Reintentar nivel" y "Menú principal".*

### Duración (mínimo 5 minutos)

**Cómo se midió.** El 1 de diciembre de 2026 se jugaron las dos rutas completas en la compilación de Windows **sin teletransportar al personaje y sin invulnerabilidad**. Las jugó un "jugador automático" (`AutoPlay`, se activa con `-gtpJugar`) que usa solo el teclado (WASD, Shift, C, E, Espacio, 1/2) y se comporta como alguien que juega por primera vez:

- camina por las calles siguiendo el objetivo y lee cada diálogo a ritmo de lectura;
- lee los grafitis y recoge las baterías;
- espera a que los policías se alejen y se esconde si lo ven.

Si lo atrapan, pierde intentos como cualquier jugador. El tiempo es el **reloj del propio juego** ("Tiempo de partida" del resumen): cuenta diálogos y minijuegos, pero no la pausa ni el menú.

| Ruta | Tiempo de partida | Resultado |
| --- | --- | --- |
| **Ruta del Bien** | **6:08** · puntaje 2440 | Partida completa hasta el resumen final. El ejecutable registró `Partida terminada · Ruta del Bien · tiempo 6:08 · puntaje 2440`. |
| **Ruta del Mal** | **8:11** al detener la prueba (incompleta) | Llegó al portón del callejón después de la redada, con dos veces atrapado. Faltaban el callejón, la revelación, la huida y el final. La prueba se detuvo por una falla del jugador automático (no reintentaba la ganzúa), **no del juego**. |

| Escena | Minuto de llegada (Ruta del Bien) |
| --- | --- |
| El Cuarto | 0:22 |
| El Barrio | 1:16 – 1:46 |
| La Encrucijada | 3:21 – 3:53 |
| Ruta del Bien / Ruta del Mal | 4:33 / 4:48 |
| El Spot | 5:44 |
| Resumen final | **6:08** |

Las dos rutas pasan de 5 minutos sin repetir contenido. Las bitácoras completas están en `Adjuntos/Evidencia_Final/bitacora_partida_ruta_bien.txt` y `bitacora_partida_ruta_mal.txt`, con las capturas `partida_bien_*` y `partida_mal_*`.

> Las capturas del **recorrido automático de capturas** (`recorrido_*`, `-gtpCapturas`) sí teletransportan al personaje para fotografiar cada momento. Por eso su resumen dice 0:09 o 0:16: **ese número no es la duración del juego**.

![[Adjuntos/Evidencia_Final/partida_bien_05_decision.jpg]]
*Partida medida: la decisión de La Encrucijada al minuto 4:22.*

## 2. SA 1.2 — Manual de usuario

`Entrega/Manual de Usuario - GTP QroCITY stories.pdf` (y la versión editable `.docx`). Tiene 13 secciones:

- ficha técnica con la duración medida, requisitos (Windows y navegador);
- instalación de la versión de Windows y de la versión web en Unity Play, desinstalación;
- historia y rutas, personajes, controles, HUD y transiciones;
- reglas (intentos, detección, batería, Game Over, sigilo), tabla de puntaje;
- recorrido por los 6 niveles con sus minijuegos, consejos, preguntas frecuentes y créditos.

Se revisó contra el código el 1 de diciembre: el movimiento es en ocho direcciones, la ganzúa pide 3 aciertos antes de 2 fallos y ya hay música de fondo. Las capturas son de la compilación final.

## 3. SA 1.3 — Medio de almacenamiento y diseño de empaque

| Pieza | Archivo |
| --- | --- |
| Caja de DVD: portada, lomo y contraportada | `Entrega/Empaque/Caja_DVD_portada_lomo_contraportada.png` · `Caja_DVD_impresion.pdf` |
| Etiqueta del disco | `Entrega/Empaque/Etiqueta_disco.png` · `Etiqueta_disco_impresion.pdf` |
| Portada para la store | `Entrega/Empaque/Portada_itchio_630x500.png` |

![[../../Entrega/Empaque/Caja_DVD_portada_lomo_contraportada.png]]

![[../../Entrega/Empaque/Etiqueta_disco.png]]

Detalle del diseño en [[Diseno de Empaque (SA 1.3)]].

## 4. SA 1.4 — Reporte de pruebas

`Entrega/Reporte de Pruebas - GTP QroCITY stories.pdf` (y la versión editable `.docx`) · [[Reporte de Pruebas (SA 1.4)]]. Es la versión final del equipo, completada el 1 de diciembre de 2026. Cada error tiene una ficha con los **7 campos** que pide la lista:

1. descripción del error;
2. pasos para reproducirlo;
3. información adicional;
4. comportamiento esperado;
5. frecuencia;
6. severidad;
7. prioridad.

La lista no define los niveles de severidad. El reporte usa tres (Alta, Media y Baja) y explica en su sección 1.2 qué entra en cada uno. Los errores que antes se marcaban como "Crítica" (E-01 y E-02, bloqueantes) quedan en Alta.

| Severidad | Errores | Meta (≥ 5) |
| --- | --- | --- |
| Alta | 8 (E-01 a E-07 y E-24) | Cumple |
| Media | 6 (E-08 a E-13) | Cumple |
| Baja | 10 (E-14 a E-23) | Cumple |
| **Total** | **24, todos corregidos** | |

**E-24 es un error real encontrado el 1 de diciembre.** En la primera publicación en Unity Play, la versión web se veía casi negra porque WebGL usaba el nivel de calidad "Mobile", que descarta las luces adicionales. Se cambió a "PC", se recompiló y se reemplazó el juego en el mismo enlace (sección 5).

**Pruebas automáticas** (1 de diciembre de 2026): **57/57 aprobadas** (16/16 EditMode y 41/41 PlayMode, incluidas las 3 de música del Hito 07). La compilación release sale con 0 errores. El recorrido de capturas pasa por las 7 escenas y los dos finales sin excepciones.

**Pruebas manuales y partidas completas.** El reporte registra 11 casos manuales (M-01 a M-11; el M-11 es la versión web) y los tiempos de partida por ruta. Incluye las partidas sin teletransporte de la sección 1 de este documento. En ellas **no apareció ningún error nuevo del juego**.

**Evidencias dentro del reporte.** La sección 7 es un anexo con 9 capturas: menú, Barrio, sigilo, decisión, ganzúa, Game Over, encendedor, resumen final y la versión web corregida. Cada captura indica qué error o caso de prueba demuestra.

## 5. SA 1.5 — Publicación en una store

**Store:** **Unity Play** (<https://play.unity.com>), la nube de Unity que indicó el profesor. El juego se juega en el navegador con un enlace público.

| Paso | Estado |
| --- | --- |
| Compilación WebGL (Gzip con descompresión de respaldo) | Hecha: `Game/GTP Qro/Builds/GTP_QroCITY_stories_WebGL.zip` (34 MB, 0 errores) |
| Prueba local en Chrome | Hecha: carga y muestra el menú con sus botones |
| Subirla a Unity Play con la cuenta del equipo | Hecha el 1 de diciembre de 2026 (cuenta ras3ec), visibilidad pública, con título, descripción y portada |
| Enlace público | <https://play.unity.com/en/games/3402deed-7160-4038-bf82-fa40e5e27f5e/gtp-qrocity-stories> |
| Prueba en Unity Play | El juego carga y arranca desde la página: menú, cuarto, HUD y diálogos. La primera versión se veía oscura porque WebGL usaba el nivel de calidad *Mobile*, que quitaba las luces adicionales. Se cambió a *PC* y se volvió a subir. |

![[Adjuntos/Evidencia_Final/unityplay_cuarto.jpg]]
*El juego publicado en Unity Play, ya con la iluminación corregida (1 de diciembre de 2026).*

Pasos y texto de la página en [[Publicacion itch.io (SA 1.5)]] (sección 0, Unity Play). La versión de Windows (`.zip`) queda como descarga alternativa.

## 6. DE — Game feel, pulido visual y animación

| Punto | Implementación | Código |
| --- | --- | --- |
| **2.1 Cinemachine** | Cámara `CinemachineCamera` cenital con *Follow* amortiguado. Un plano cercano entra con transición EaseInOut de 0.9 s en diálogos, decisión y minijuegos. **Impulse (camera shake)** al ser detectado o alcanzado y al forzar la cerradura. | `CameraDirector`, `FeedbackFX` |
| **3.1 Post-processing y partículas** | Volume con Bloom, Vignette, Color Adjustments, Tonemapping y Chromatic Aberration, con 5 perfiles de ánimo. Viñeta roja que late mientras te ven, destello al perder un intento y amanecer cálido o desaturado según el final. Partículas al recoger una batería, leer un grafiti, cruzar un punto de control, completar un sigilo perfecto o un minijuego, al ser detectado y al correr (polvo), además de la llama del encendedor. | `PostFXController`, `FeedbackFX`, `Assets/Settings/PostFX/` |
| **4.1 Blend Trees** | `Locomocion.controller` con Blend Tree 1D por `Velocidad`: Reposo (0) → Caminar (4) → Correr (6.4). Lo usan el jugador y todos los NPC. | `LocomotionAnimator`, `Assets/Animations/` |

![[Adjuntos/Evidencia_Final/recorrido_17_final_mal_efecto.jpg]]
*Post-processing del final del Mal (saturación y aberración cromática).*

![[Adjuntos/Evidencia_Final/recorrido_07b_rutabien_corriendo.jpg]]
*Pose de carrera (Blend Tree a velocidad de correr) en la Ruta del Bien.*

## 7. AU — Arquitectura, IA de navegación y optimización

| Punto | Implementación | Código |
| --- | --- | --- |
| **2.1 ScriptableObjects** | El balance (velocidades, intentos, batería, tiempos de detección, puntajes y volúmenes) vive en el asset `GameConfig`. Hay 7 canales de eventos `GameEventChannel` en `Assets/Resources/Eventos/`: quien emite y quien escucha solo conocen el asset, no se conocen entre sí. | `GameConfig`, `GameEventChannel`, `GameEvents` |
| **3.1 NavMesh** | NavMesh horneado en las 6 escenas jugables. Policías de patrulla, asaltante, policía del altercado y compañeros rodean autos, edificios y contenedores con rutas que se recalculan cada 0.25–0.5 s. El portón es un `NavMeshObstacle` con *carving*: al forzarlo, el NavMesh se abre en tiempo real. | `NavSteering`, `PatrolRoute`, `ChaserNPC`, `CompanionFollower` |
| **4.1 Profiler** | Medición antes y después con 23 amenazas en pantalla: de ~42 a **~90 FPS** (mínimo 75 en la redada); `Total Used Memory` **plana en ~152 MB** durante 6 recargas de escena (sin fugas); ~0.1 KB de basura por frame. | [[Analisis de Optimizacion (AU 4.1)]] |

![[Adjuntos/AU41_fps_antes_despues.png]]

![[Adjuntos/AU41_memoria.png]]

## 8. Índice de evidencias

| Evidencia | Ubicación |
| --- | --- |
| Juego para Windows | `Game/GTP Qro/Builds/Windows/` (en el paquete: `02_Juego_Windows`) |
| Juego web (Unity Play) | `Game/GTP Qro/Builds/GTP_QroCITY_stories_WebGL.zip` |
| Manual de usuario | `Entrega/Manual de Usuario - GTP QroCITY stories.pdf` / `.docx` |
| Reporte de pruebas | `Entrega/Reporte de Pruebas - GTP QroCITY stories.pdf` |
| Empaque | `Entrega/Empaque/` |
| Análisis de optimización | [[Analisis de Optimizacion (AU 4.1)]] y `Adjuntos/AU41_*.png`, `Adjuntos/datos_profiler/` |
| Capturas y bitácoras de la prueba final | `Adjuntos/Evidencia_Final/` |
| Código fuente | <https://github.com/CE0S23/GTP-Qro-Game> |
