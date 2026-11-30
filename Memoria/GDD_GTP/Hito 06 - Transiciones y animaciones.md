---
title: "Hito 06 — Transiciones, animaciones de UI y carrera"
fecha: 2026-11-29
responsable: César Osvaldo Ramírez Pérez
estado: "Hecho y probado (38/38 PlayMode dos veces seguidas, 16/16 EditMode, build release y recorrido completo)"
tags: [GTP, hito, transiciones, animacion, ui, dialogos]
---

# Hito 06 — Transiciones, animaciones de UI y carrera

Volver a [[Bienvenido|Memoria del Juego]] · Antes: [[Hito 05 - Diseno, policias y sonido]]

## Qué cambió

| Qué | Antes | Ahora |
| --- | --- | --- |
| Cambio de escena | corte seco | **iris** que se cierra sobre el personaje → **tarjeta de capítulo** ("El Barrio · De noche, la calle tiene ojos") mientras carga en segundo plano → iris que se abre en la escena nueva |
| Salida del nivel | corte seco | sello **"NIVEL COMPLETADO +100 puntos"**, el personaje **sigue caminando** mientras se cierra el iris |
| Marca "SALIDA" del piso | color fijo | abierta **late**; al desbloquearse destella y avisa "¡Salida abierta!" |
| Diálogos | aparecían de golpe | la caja sube animada, el texto se **escribe letra por letra** (el primer toque lo completa), ▼ parpadea cuando ya se puede seguir, y **mantener TAB salta** toda la conversación (con barra que se llena) |
| Pensamientos / avisos | aparecían y desaparecían | entran deslizándose y se desvanecen; el objetivo nuevo destella; "¡TE ESTÁN VIENDO!" late más rápido cuanto más cerca estás de que te atrapen |
| Game Over, pausa, decisión, resumen, menú | aparecían de golpe | entrada animada (título estampado con rebote, botones escalonados, opciones desde los lados) |
| Correr | igual que caminar pero más rápido | **torso inclinado**, **codos doblados** y brazos que bombean, zancada más larga; agachado: encorvado, brazos al frente y pasos cortos |

Durante la transición nadie te puede atrapar, no se puede pausar ni mover al personaje, y los diálogos de la escena nueva esperan a que se vea la pantalla.

## Dónde está

| Qué | Archivo |
| --- | --- |
| Iris, tarjeta de capítulo y sello | `Scripts/UI/SceneTransition.cs` (textos de cada capítulo en `ChapterInfo`) |
| Animación de entrada de paneles | `Scripts/UI/UIMotion.cs` (+ curvas `Ease`) |
| Diálogo con máquina de escribir y saltar | `Scripts/UI/DialogueBox.cs` |
| Pose de carrera / agachado | `Scripts/Player/CharacterLimbs.cs` (ángulos e inclinación editables en el Inspector) |
| Caminar solo al salir | `PlayerMovement.AutoWalk` |

No hay que regenerar escenas: todo se arma por código al arrancar.

## Pruebas

- Nuevas (`TransicionesPlayModeTests`): la salida cierra el iris, el personaje camina, no te atrapan y los puntos se dan una vez; reintentar desde Game Over usa la transición; cada escena tiene tarjeta; primer toque completa la línea, segundo avanza, TAB salta todo; correr inclina el torso y dobla el codo, caminar no.
- Ajustadas: 3 pruebas que esperaban carga instantánea ahora esperan a que termine la transición.
- **Corregida una intermitencia** en las pruebas de policías (`MejorasPlayModeTests.PlaceCop`): el Rigidbody del policía interpola y, hasta el siguiente paso de física, el transform regresaba a la pose de patrulla (medido: 3 de 25 intentos "lo veía"; con la corrección 0 de 25). Era del montaje de la prueba, no del juego.
- `CaptureTour` (`-gtpCapturas`) ahora espera las transiciones y agrega capturas de la tarjeta, el sello de salida y la pose de carrera.

## Pendiente

- Jugar a mano con teclado para confirmar que el ritmo de las transiciones (≈3.2 s al completar nivel, ≈2.4 s al reintentar o volver al menú) no se siente lento; las duraciones están como constantes al inicio de `SceneTransition`.
- Las capturas del manual y el empaque se pueden regenerar con el recorrido para que salgan las pantallas nuevas.
