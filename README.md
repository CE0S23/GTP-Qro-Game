# GTP QroCITY stories

Aventura narrativa y de sigilo 2.5D (cámara cenital) hecha en Unity como Proyecto Integrador de **Creación de Videojuegos — UTEQ**.
Un joven recorre la ciudad durante una noche; una decisión en la Encrucijada lleva a la Ruta del Bien o a la Ruta del Mal, con finales opuestos. El juego tiene un mensaje explícito contra el uso de drogas.

Equipo: César Osvaldo Ramírez Pérez · Orlando Rubio Cabrera · Mauricio Gabriel Vázquez

## Estado

| Parte | Responsable | Estado |
| --- | --- | --- |
| Parte 1 — Desarrollo del beta (SA 1.1) | César | ✅ Terminada (2026-11-25) |
| Hito 03 — Cinemachine, post-processing, Blend Tree, ScriptableObjects, NavMesh, Profiler (DE/AU) | César | ✅ Terminado (2026-11-25) |
| Hito 04 — Pruebas, reporte, manual, empaque, build y personajes estilizados (SA 1.2–1.5) | Orlando | 🟡 Casi terminado (2026-11-26): falta cronometrar a mano y subir a itch.io |
| Hito 05 — Escenarios (calles, edificios), objetos, grafitis, policías y sonido | Orlando | ✅ Hecho y probado (2026-11-29). Falta: sonidos reales del equipo, prueba manual del sigilo, PDF del manual, capturas y `.zip` nuevos |

**Qué llevamos y qué falta:** ver [`Hito 05 - Diseno, policias y sonido.md`](Memoria/GDD_GTP/Hito%2005%20-%20Diseno%2C%20policias%20y%20sonido.md), sección *Qué falta*.

Toda la planeación está en la memoria (bóveda de Obsidian en `Memoria/GDD_GTP`):

- [`Bienvenido.md`](Memoria/GDD_GTP/Bienvenido.md) — memoria del juego
- [`Plan de desarrollo - Evaluacion II.md`](Memoria/GDD_GTP/Plan%20de%20desarrollo%20-%20Evaluacion%20II.md) — rúbrica, división del trabajo y decisiones
- [`Hito 02 - Beta jugable.md`](Memoria/GDD_GTP/Hito%2002%20-%20Beta%20jugable.md) — qué se construyó y cómo se validó
- [`Hito 03 - Game feel, IA y optimizacion.md`](Memoria/GDD_GTP/Hito%2003%20-%20Game%20feel%2C%20IA%20y%20optimizacion.md) — DE/AU: cámaras, efectos, NavMesh, eventos SO
- [`Analisis de Optimizacion (AU 4.1).md`](Memoria/GDD_GTP/Analisis%20de%20Optimizacion%20(AU%204.1).md) — reporte del Profiler
- [`Hito 04 - Pruebas y publicacion.md`](Memoria/GDD_GTP/Hito%2004%20-%20Pruebas%20y%20publicacion.md) — Parte 2: correcciones, personajes, validación
- [`Hito 05 - Diseno, policias y sonido.md`](Memoria/GDD_GTP/Hito%2005%20-%20Diseno%2C%20policias%20y%20sonido.md) — escenarios, objetos, grafitis, policías, sonido; **estado y pendientes**
- [`Reporte de Pruebas (SA 1.4).md`](Memoria/GDD_GTP/Reporte%20de%20Pruebas%20(SA%201.4).md), [`Manual de Usuario (SA 1.2).md`](Memoria/GDD_GTP/Manual%20de%20Usuario%20(SA%201.2).md), [`Diseno de Empaque (SA 1.3).md`](Memoria/GDD_GTP/Diseno%20de%20Empaque%20(SA%201.3).md), [`Publicacion itch.io (SA 1.5).md`](Memoria/GDD_GTP/Publicacion%20itch.io%20(SA%201.5).md)
- `Entrega/` — PDFs del manual y del reporte, y el empaque listo para imprimir
- [`Parte 2 - Orlando (pendientes).md`](Memoria/GDD_GTP/Parte%202%20-%20Orlando%20(pendientes).md) — lista de tareas pendientes

## Abrir el proyecto

1. Instalar **Unity 6000.4.0f1** (Unity 6.4) en Unity Hub — *Installs → Install Editor → Archive* o `unityhub://6000.4.0f1/8cf496087c8f`.
   **Usar exactamente esta versión.** No abrir con una versión anterior (6.3) ni más nueva (6.5).
2. Unity Hub → *Add → Add project from disk* → `Game/GTP Qro`.
3. Abrir `Assets/_Scenes/Escena_Menu.unity` y pulsar **Play**.

Controles: WASD/flechas mover · Shift correr · C agacharse · E interactuar · Espacio minijuegos · Esc pausa.

La primera apertura descarga Cinemachine 3.1.8 (paquete declarado en `Packages/manifest.json`).

Pruebas automáticas: *Window → General → Test Runner* → EditMode y PlayMode → *Run All* (49 pruebas: 16 + 33).

Compilar: **GTP > Compilar Windows (release)** → `Game/GTP Qro/Builds/Windows/`.

Las escenas se generan con **GTP > Construir escenas greybox** (`Assets/Editor/GreyboxSceneBuilder*.cs`). Ese comando **sobrescribe** las escenas `Escena_*` y sus mallas (`Assets/_Scenes/Mallas`); si se editan a mano, no volver a ejecutarlo. **GTP > Capturas de vista previa** guarda capturas de cada escena en `Logs/VistaPrevia`.

Texturas (calles, fachadas, letreros, grafitis, celular) y sonidos provisionales se generan con Python (`pip install pillow`), desde `Game/GTP Qro`: `python Tools/generar_texturas.py` y `python Tools/generar_sonidos.py`.

Música: cinco beats en `Assets/Resources/Musica` (se tocan en orden de nombre; volumen en `GameConfig.asset` → `musicVolume`). Empiezan en el cuarto al tomar los audífonos y revisar el celular.

Sonidos: los provisionales están en `Assets/Resources/SFX_Provisionales`; los del equipo van en `Assets/Resources/Sonidos` con el mismo nombre y los reemplazan (lista de nombres en `Assets/Resources/Sonidos/LEEME_sonidos.md`).

## Rúbrica

`Videojuegos - Lista de Cotejo para Evaluación II.pdf`
