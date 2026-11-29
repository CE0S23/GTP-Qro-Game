---
title: "Hito 05 — Diseño de escenarios, objetos, policías y sonido"
fecha: 2026-11-29
responsable: Orlando Rubio Cabrera
estado: "Hecho y probado (49/49 pruebas, build release) — faltan sonidos reales, prueba manual del sigilo y actualizar entregables"
motor: Unity 6000.4.0f1 / URP 17.4.0 / Cinemachine 3.1.8 / AI Navigation 2.0.11
tags: [GTP, hito, diseno, escenarios, policias, ia, sonido, grafitis]
---

# Hito 05 — Diseño de escenarios, objetos, policías y sonido

Volver a [[Bienvenido|Memoria del Juego]] · Antes: [[Hito 04 - Pruebas y publicacion]] · Pendientes: [[Parte 2 - Orlando (pendientes)]] · Plan: [[Plan de desarrollo - Evaluacion II]]

## Estado en una línea

**Hecho:** el juego ya no se ve como greybox (calles, fachadas, objetos y grafitis reales), los policías detectan por cercanía y más rápido, y hay efectos de sonido. Todo pasa las pruebas y la compilación release funciona de principio a fin.
**Falta:** poner los sonidos reales del equipo, jugar a mano para ajustar la dificultad del sigilo y actualizar los entregables (PDF del manual, capturas, `.zip` de itch.io). Ver [[#Qué falta]].

## Qué se pidió

1. Mejorar el diseño: edificios y calles.
2. Policías con mejor lógica de captura: que no tarden tanto y que te detecten si pasas pegado a ellos (antes solo dentro de su luz).
3. Mejores objetos: audífonos, celular y grafitis "reales".
4. Sonidos de acciones (caminar, correr, etc.), **sin música**; el equipo pasará sus propios sonidos.

## 1. Policías: percepción y captura

Antes: solo veían dentro del cono y tardaban **2 s fijos** de exposición. Ahora (`PoliceVisionCone`, `ThreatDetector`):

| Situación | Antes | Ahora |
| --- | --- | --- |
| Dentro del cono, lejos (≈7 m) | 2 s | **≈1.1 s** |
| Dentro del cono, cerca | 2 s | baja hasta **0.35 s** |
| A su espalda, a menos de **2.6 m** (caminando) | no te veía | **te percibe** (0.35 s) |
| Pegado a él (< **1.4 m**), aunque vayas agachado | no te veía si era por la espalda | **casi instantáneo** (0.15 s) |
| Agachado | cono más corto | cono más corto **y** radio de cercanía de 1.56 m (puedes pasar por detrás con cuidado) |
| Corriendo | cono más largo | cono más largo **y** radio de 3.25 m |
| Foco del helicóptero | 2 s | 1.2 s |

**Comportamiento nuevo:** Patrulla → **Alerta** ("!", te encara y camina hacia ti a 3.2 m/s, más lento que tú caminando) → si te pierde, **Búsqueda** ("?", va a donde te vio, mira a los lados 3 s) → regresa a su ronda. Si te atrapa por cercanía el mensaje es "¡Pasaste pegado a un policía y te agarró!".

**Se ve en pantalla:** además del cono (ahora dibujado en el piso), cada policía tiene un **anillo de cercanía** que se hace chico cuando te agachas. Ya no flota el nombre "Policia_A" sobre ellos.

Todo el balance está en `Assets/Resources/GameConfig.asset` (campos `police…`, `detectionTime`, `suspicionDecayPerSecond`); se ajusta sin tocar código.

![[Adjuntos/Capturas/h05_barrio_sigilo.jpg]]
![[Adjuntos/Capturas/h05_rutamal_redada.jpg]]

## 2. Escenarios (calles y edificios)

Las escenas se siguen generando con **GTP > Construir escenas greybox**. La jugabilidad (posiciones, colliders, rutas, zonas, NavMesh) es la misma; cambió la escenografía:

- **Calles:** asfalto con línea central, guarniciones, banquetas, pasos de cebra, topes, coladeras, charcos, calle cerrada por obra, cables de luz y placas de calle.
- **Edificios de barrio:** fachadas de colores con zoclo, ventanas con protección (algunas iluminadas), cortinas metálicas, tiendas con letrero pintado (abarrotes, tortillería, farmacia con cruz de neón, taller, tacos…), toldos, balcones, y en la azotea tinacos, tanques de gas, antenas y tendederos.
- **Autos:** sedán, vocho, camioneta y patrullas con torreta roja/azul que parpadea en la redada.
- **Por escena:** Barrio (calle completa con la casa del protagonista al fondo), Encrucijada (plaza de cantera con edificios coloniales, fuente, faroles y torre de templo), Ruta del Bien (parque con murales, rejas, árboles y bancas), Ruta del Mal (patio industrial, malla ciclónica, callejón de ladrillo y deshuesadero), Spot (mirador sobre la ciudad iluminada con el acueducto), Cuarto (muebles, ventana al atardecer, póster, foto, librero) y Menú.

![[Adjuntos/Capturas/h05_barrio_grafiti.jpg]]
![[Adjuntos/Capturas/h05_plaza.jpg]]

## 3. Objetos

| Objeto | Antes | Ahora |
| --- | --- | --- |
| Grafitis | panel rosa con texto flotante | **pieza de aerosol pintada en la pared** (letras bubble, contorno, bloque 3D, escurridos) con lámpara que la ilumina; mismo collider y mismos textos |
| Celular (cuarto) | cubo azul | celular con **pantalla de bloqueo** (19:47, 12 %, notificaciones), brilla y **vibra** hasta revisarlo; luego lo guardas |
| Audífonos (cuarto) | cubo | audífonos de diadema modelados sobre la cama; **al tomarlos aparecen en el cuello del personaje** |
| Baterías | cubo azul | **power bank** con LEDs que flota y gira, con halo y luz cian |
| Foto del cuarto | panel | foto instantánea enmarcada del grupo en el Spot ("Ver foto") |
| Contenedores | caja verde | contenedor con tapas, costillas, ruedas y bolsas de basura |

![[Adjuntos/Capturas/h05_cuarto.jpg]]
![[Adjuntos/Capturas/h05_spot.jpg]]

## 4. Sonido (sin música)

- `GameAudio` carga los sonidos por **nombre de archivo** desde `Assets/Resources/Sonidos` (los del equipo) y, si falta alguno, usa el provisional de `Assets/Resources/SFX_Provisionales` (sintetizados con `Tools/generar_sonidos.py`).
- Suenan: pasos según el suelo (calle, pasto, madera del cuarto) y según caminar/correr/agachado, brinco y caída, esconderse/salir del contenedor, batería, grafiti, punto de control, sigilo perfecto, atrapado, alerta y radio de la policía, persecución, sirena de la redada, helicóptero en bucle, ganzúa, portón, encendedor, celular (vibra/desbloquear), tocar la cortina, audífonos, diálogos, botones, nivel completado y game over. Los pasos de los policías también se oyen (pista de sigilo).
- **Para poner los sonidos reales:** copiar el archivo (`.wav`, `.ogg` o `.mp3`) a `Assets/Resources/Sonidos` con el nombre de la clave; si hay varias versiones se numeran `paso_concreto_1`, `paso_concreto_2`… La lista completa de claves está en `Assets/Resources/Sonidos/LEEME_sonidos.md`. No hay que borrar el provisional ni tocar código. Volumen general: `GameConfig → sfxVolume`.

## Cómo se construye (para el equipo)

| Qué | Dónde |
| --- | --- |
| Texturas (asfalto, banqueta, estuco, block, ladrillo, lámina, cantera, pasto, letreros, grafitis, pantalla del celular, foto…) | `Tools/generar_texturas.py` → `Assets/Textures/Generadas` (50 PNG) |
| Sonidos provisionales | `Tools/generar_sonidos.py` → `Assets/Resources/SFX_Provisionales` (41 WAV) |
| Kit de ciudad (calles, edificios, autos, postes, rejas, árboles) | `Assets/Editor/GreyboxSceneBuilder.Kit.cs` y `.Ciudad.cs` |
| Objetos y escenografía especial (celular, audífonos, power bank, grafitis, cuarto, fuente, mirador) | `Assets/Editor/GreyboxSceneBuilder.Objetos.cs` |
| Mallas combinadas por escena (pocas piezas por edificio, comprimidas) | `Assets/_Scenes/Mallas/*.asset` (≈22 MB) |
| Capturas de revisión sin entrar a Play | **GTP > Capturas de vista previa** → `Logs/VistaPrevia` |
| Código nuevo de juego | `Scripts/Audio/` (GameAudio, Footsteps, SurfaceArea, SoundOnEnable), `World/AttentionPulse`, `World/EmergencyLights` |

Python necesita Pillow (`pip install pillow`) solo para regenerar texturas; los PNG y WAV ya están en el repositorio.

## Validación

- **49/49 pruebas automáticas** (16 EditMode + 33 PlayMode) en Unity 6000.4.0f1, modo batch. **10 nuevas** (`MejorasEditModeTests`, `MejorasPlayModeTests`): te detecta pegado a su espalda, no te ve a 4 m por la espalda, agachado puedes pasar a 2.1 m pero de pie no, pegado te atrapa en < 0.35 s y lejos no, busca donde te vio y regresa a su ronda, se cargan los sonidos y caminar suena, los audífonos pasan de la cama al cuello, balance de `GameConfig`.
- **Compilación release** sin errores: 124 MB (antes 99.9 MB, por texturas, mallas y sonidos).
- **Recorrido de capturas** (`-gtpCapturas`) completo en la compilación: las 7 escenas y los dos finales, sin excepciones.

**Lo que NO se verificó:** una partida manual completa con teclado (dificultad real del sigilo con la detección más rápida), y el rendimiento después del rediseño (hay más geometría y luces que en el [[Analisis de Optimizacion (AU 4.1)]]).

## Qué falta

- [ ] **Sonidos reales:** copiarlos a `Assets/Resources/Sonidos` con los nombres de `LEEME_sonidos.md` y probar volúmenes.
- [ ] **Jugar a mano** ambas rutas: confirmar que el tramo de patrullas del Barrio y la redada siguen siendo justos con la detección nueva; si están muy difíciles, subir `policeFarDetectionTime`/`policeNearDetectionTime` o bajar `policeProximityRadius` en `GameConfig.asset`. Aprovechar para **cronometrar** (≥ 5 min por ruta, pendiente desde el [[Hito 04 - Pruebas y publicacion]]).
- [ ] **Manual:** ya se corrigió el texto en [[Manual de Usuario (SA 1.2)]] (antes decía "2 segundos"); falta **volver a exportar el PDF** de `Entrega/` con `Tools/exportar_pdf.py`.
- [ ] **Capturas nuevas** para manual, empaque e itch.io (las actuales son de antes del rediseño): correr el recorrido `-gtpCapturas` sobre la compilación (ver [[Hito 04 - Pruebas y publicacion#Herramientas]]).
- [ ] **Rehacer el `.zip`** con la compilación nueva y publicarlo en itch.io ([[Publicacion itch.io (SA 1.5)]]).
- [ ] Opcional (AU 4.1): repetir la sonda de rendimiento `-gtpPerf` con el escenario nuevo.
- [ ] Opcional: registrar en el [[Reporte de Pruebas (SA 1.4)]] los errores que salgan de la prueba manual.
