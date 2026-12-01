---
title: "Hito 07 — Música de fondo"
fecha: 2026-12-01
responsable: Orlando Rubio Cabrera
estado: "Hecho y probado en automático (41/41 PlayMode, 16/16 EditMode); falta escucharlo jugando"
tags: [GTP, hito, musica, audio]
---

# Hito 07 — Música de fondo

Volver a [[Bienvenido|Memoria del Juego]] · Antes: [[Hito 06 - Transiciones y animaciones]]

## Qué cambió

El juego ya tiene **música**: cinco beats originales de Orlando suenan de fondo, con poco volumen, desde el cuarto hasta el final.

- **Cuándo empieza:** en el cuarto, cuando el personaje **ya tomó los audífonos** de la cama **y revisó el celular** del escritorio. Si revisa el celular sin audífonos no suena nada; si toma los audífonos después del celular, la música arranca en ese momento.
- **Cómo suena:** las pistas van en orden y, al terminar la última, vuelve a la primera. Cada una dura **1:30** y empieza y termina con **desvanecido** (3 s de entrada, 5 s de salida). La música sigue al cambiar de escena.
- **Cuándo se apaga:** al volver al menú o al empezar de nuevo en el cuarto (los audífonos regresan a la cama), con un desvanecido de 1.5 s.
- La línea de los audífonos cambió a "Te pones los audífonos. Con el celular le das play a tus beats." (antes decía que el beat ya sonaba).

| # | Pista | Origen |
| --- | --- | --- |
| 1 | VEO (nostalgia) | mp3, primeros 1:30 |
| 2 | ODIÁNDOME | `ODIÁNDOME 1.0.wav` convertido a mp3, primeros 1:30 |
| 3 | IMAGINO (no estás) | mp3, desde 0:01.3 (se quitó el silencio inicial) |
| 4 | PESADILLAS 2.0 | mp3, primeros 1:30 |
| 5 | ARRITMIA 1.0 | `.wav` convertido a mp3, primeros 1:30 |

Las cinco se igualaron de volumen (loudnorm a −14 LUFS) para que ninguna salte más fuerte que otra, y se exportaron en mp3 a 192 kbps (≈2 MB cada una).

## Dónde está

| Qué | Archivo |
| --- | --- |
| Pistas | `Assets/Resources/Musica/01_…mp3` a `05_…mp3` (se tocan en orden de nombre) |
| Reproductor (orden, cambio de pista, apagado) | `Scripts/Audio/GameMusic.cs` (vive en el GameManager persistente) |
| Disparadores del cuarto | `Scripts/Audio/MusicCue.cs`, objeto `Musica_Disparador` en `Escena_Cuarto` (conectado a los eventos de los audífonos y del celular) |
| Volumen | `Resources/GameConfig.asset` → `musicVolume` (0.25; los efectos están en 0.9) |
| Importación | `Editor/MusicImportSettings.cs`: las pistas de `Musica` se importan en *streaming* y Vorbis para no cargarlas completas en memoria |

Para cambiar o agregar pistas basta con poner el archivo en `Resources/Musica` con un número al inicio del nombre. El recorte y el desvanecido van dentro del archivo, no en el código.

Se regeneró solo `Escena_Cuarto` (y sus mallas). Las demás escenas no cambian.

## Pruebas

Nuevas (`MusicaPlayModeTests`): hay 5 pistas de 1:30; el celular sin audífonos no enciende la música; audífonos + celular arranca la pista 01 con volumen bajo; la música sigue en el Barrio y se apaga en el menú.

Resultado: 41/41 PlayMode y 16/16 EditMode (2026-12-01).

## Pendiente

- Escucharlo jugando para confirmar que 0.25 es buen volumen frente a los efectos y los diálogos (se cambia en `GameConfig.asset` sin tocar código).
