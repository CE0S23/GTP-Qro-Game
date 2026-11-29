---
title: "Hito 04 — Pruebas, correcciones, personajes y entrega (Parte 2)"
fecha: 2026-11-26
responsable: Orlando Rubio Cabrera
estado: "Hecho — pendiente: prueba manual cronometrada y subir a itch.io con la cuenta del equipo"
motor: Unity 6000.4.0f1 / URP 17.4.0 / Cinemachine 3.1.8 / AI Navigation 2.0.11
tags: [GTP, hito, pruebas, manual, empaque, publicacion, personajes]
---

# Hito 04 — Pruebas, correcciones, personajes y entrega (Parte 2)

Volver a [[Bienvenido|Memoria del Juego]] · Plan: [[Plan de desarrollo - Evaluacion II]] · Antes: [[Hito 03 - Game feel, IA y optimizacion]] · Pendientes: [[Parte 2 - Orlando (pendientes)]]

## Resumen

| Rúbrica | Qué se hizo | Dónde |
| --- | --- | --- |
| **SA 1.1** Beta ≥ 5 min | **Tiempo de partida** en el resumen final (y en el log) para cronometrar cada ruta con evidencia en pantalla. 21 errores corregidos. | `GameSession.PlayTimeSeconds`, `EndingController` |
| **SA 1.2** Manual de usuario | Manual completo con capturas reales de todas las escenas y ambos finales. | [[Manual de Usuario (SA 1.2)]] · `Entrega/Manual de Usuario - GTP QroCITY stories.pdf` |
| **SA 1.3** Empaque | Caja de DVD (portada, lomo y contraportada) y etiqueta del disco, listas para imprimir. | [[Diseno de Empaque (SA 1.3)]] · `Entrega/Empaque/` |
| **SA 1.4** Reporte de pruebas | 23 errores con los 7 campos (2 críticos, 5 altos, 6 medios, 10 bajos); 21 corregidos. | [[Reporte de Pruebas (SA 1.4)]] · `Entrega/Reporte de Pruebas - GTP QroCITY stories.pdf` |
| **SA 1.5** Publicación | Build release, `.zip`, portada 630 × 500, capturas y texto de la página listos. | [[Publicacion itch.io (SA 1.5)]] |
| GDD §4.7 Identidad visual | Personajes estilizados según el diseño de vestimenta del GDD, con shader toon y contorno grueso. | sección "Personajes" abajo |

## Herramientas

- Se instaló **Unity 6000.4.0f1** con el CLI de Unity Hub (la PC solo tenía 6000.3.25f1).
- **Recorrido de capturas** `-gtpCapturas` (`CaptureTour.cs`): recorre las 7 escenas, la decisión, los minijuegos, el Game Over y los dos finales con el flujo real (simula teclas con el Input System) y guarda PNG. Solo existe con ese argumento, como la sonda `-gtpPerf` del Hito 03:
  `"GTP QroCITY stories.exe" -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -gtpCapturas -gtpCapturasOut C:\capturas`
- **`Tools/exportar_pdf.py`**: convierte una nota de esta memoria a PDF con Chrome/Edge (`pip install markdown`).

## Correcciones

Detalle de cada una en el [[Reporte de Pruebas (SA 1.4)]].

| Error | Cambio |
| --- | --- |
| E-01 Reintento con 0 % de batería imposible de ganar | Reintentar da al menos 5 % (`GameSession.MinRetryBattery`) |
| E-03 Los intentos se arrastraban entre niveles | 3 intentos al empezar cada nivel (`GameSession.RefillLives`) |
| E-04 El asaltante esperaba junto al contenedor | Regresa a su lugar y espera 3 s para reactivarse (`ChaserNPC`) |
| E-05 Policía encima del punto de control | Pausa de 1.75 s tras la reaparición (`ChaserNPC`) |
| E-08/E-09 Zonas rodeables por el borde norte | Zonas de 20 m de lado a lado (`FullDepth`) y escenas regeneradas |
| E-10 Orlando servía de escudo | La línea de visión ignora personas (`ThreatDetector.BlockingDistance`) |
| E-11 Empujado estando escondido | Rigidbody congelado mientras está escondido (`PlayerStealth`) |
| E-12 Compañeros dentro de obstáculos | Reaparecen en el punto del NavMesh más cercano |
| E-14 Final equivocado al probar una ruta suelta | La ruta se deduce de la escena |
| E-15 a E-21 | Resumen más opaco, pensamiento que no queda tapado, mensaje al abandonar la ganzúa, polvo solo con movimiento real, menús con teclado, controles completos en el menú, cursor oculto al explorar |

## Personajes (GDD §4.7)

Se reemplazaron las cápsulas por personajes estilizados construidos por el constructor de escenas (`GreyboxSceneBuilder.Personajes.cs`), siguiendo el documento de entrega final (tabla 4.4 y sección 4.7):

| Personaje | Diseño |
| --- | --- |
| Protagonista | *French crop*, hoodie azul marino holgada con capucha, pantalón cargo baggy negro con bolsas, tenis chunky oscuros y **audífonos de diadema al cuello**, visibles desde cualquier ángulo |
| Orlando | Chamarra verde con cierre y gorra roja (storyboard SD) |
| Novia | Sudadera morada y cabello largo |
| Amigo | Sudadera turquesa y gorra hacia atrás |
| Policía | Camisa gris clara, pantalón azul marino, cinturón, placa, radio y gorra con visera e insignia |
| Asaltante | Sudadera roja con la capucha puesta y paliacate |

- **Estilo:** inspirado en la dirección visual del GDD (cámara cenital, texturas tipo cómic y contornos gruesos, como referencia general de *GTA: Chinatown Wars*), con diseños propios del equipo. Proporciones de cabeza grande para que se lean desde la cámara cenital.
- **Shader propio `GTP/Toon`** (`Assets/Shaders/GTP_Toon.shader`): sombra en dos bandas con la luz principal y las luces de los postes (Forward+), brillo mínimo para que los personajes no se pierdan de noche y **contorno de casco invertido** de 4 cm en una segunda pasada.
- **Animación:** el Blend Tree del Hito 03 sigue moviendo el cuerpo; `CharacterLimbs` balancea brazos y piernas con la velocidad real. El modelo completo gira hacia donde camina.
- **Por qué no sprites de pixel art:** el juego es 3D (Cinemachine, NavMesh, Blend Tree, sombras). Los sprites del GDD requieren dibujar cada personaje en 4 direcciones y cada animación; los modelos estilizados cumplen la misma identidad (contorno grueso, color por personaje, silueta con audífonos) sin rehacer el motor. Si el equipo dibuja los sprites después, basta reemplazar el `Modelo` de cada personaje.
- Materiales en `Assets/Materials/Personajes/` (uno por personaje y parte, generados por el constructor).

![[Adjuntos/Capturas/09_rutamal_redada.jpg]]
![[Adjuntos/Capturas/08_rutabien_juntos.jpg]]

## Validación

- **39/39 pruebas automáticas** (14 EditMode + 25 PlayMode) en Unity 6000.4.0f1, modo batch, después de los personajes nuevos. 8 pruebas nuevas de regresión.
- **Compilación release de Windows** sin errores (99.9 MB; `.zip` de ~37 MB sin la carpeta `_BurstDebugInformation_DoNotShip`).
- **Recorrido de capturas en la compilación** completo (19 capturas, los dos finales llegan al resumen) sin excepciones en el log.

- **Rendimiento con los personajes nuevos** (sonda `-gtpPerf -gtpPerfCycles 2` sobre la compilación release, 1600×900 en ventana, laptop con i5-11400H y **GeForce GTX 1650**):

| Fase | FPS promedio | FPS mínimo (0.5 s) | Hilo principal | Total Used Memory |
| --- | --- | --- | --- | --- |
| Barrio | 297 | (carga de escena) | 4.3 ms | 122 MB |
| Redada (3 policías + foco) | 269 | 204 | 3.8 ms | 128 MB |
| Estrés (+20 policías, 23 amenazas) | 177 | 132 | 6.0 ms | 211 MB |
| Recargas Barrio ↔ Ruta del Mal | 302 | 255 | 3.6 ms | 210 MB |

**Lo que NO se verificó:** una partida manual completa con teclado (la duración real ≥ 5 min la debe cronometrar una persona; ver el reporte, §5). Las cifras de rendimiento **no son comparables** con las del [[Analisis de Optimizacion (AU 4.1)]]: otra GPU (dedicada, no la Intel UHD integrada) y compilación release, que no expone el contador de *batches*. Con solo 2 ciclos de recarga tampoco se puede afirmar que la memoria se mantenga plana (se quedó en ~210 MB tras la prueba de estrés). Para el portafolio AU conviene repetir la sonda en la laptop del Hito 03 con la compilación de desarrollo y los 6 ciclos.
