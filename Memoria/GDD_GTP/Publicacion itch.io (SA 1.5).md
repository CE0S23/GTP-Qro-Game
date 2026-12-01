---
title: "Publicación en itch.io — GTP QroCITY stories (SA 1.5)"
fecha: 2026-11-26
responsable: Orlando Rubio Cabrera
estado: "Publicado en Unity Play el 2026-12-01: https://play.unity.com/en/games/3402deed-7160-4038-bf82-fa40e5e27f5e/gtp-qrocity-stories"
tags: [GTP, publicacion, itchio, SA-1.5]
---

# Publicación en itch.io (SA 1.5)

Volver a [[Bienvenido|Memoria del Juego]] · Empaque: [[Diseno de Empaque (SA 1.3)]] · Manual: [[Manual de Usuario (SA 1.2)]]

Todo lo que se sube ya está preparado. Lo único que no se puede hacer desde el repositorio es iniciar sesión en itch.io: ese paso es del equipo.

## 0. Unity Play (store indicada por el profesor) — 2026-12-01

El profesor indicó publicar en la nube de Unity: **Unity Play** (<https://play.unity.com>), que hospeda juegos **WebGL** y los deja jugar en el navegador con un enlace público. Por eso se agregó una compilación WebGL. itch.io (secciones siguientes) queda como alternativa o como segundo lugar de descarga para la versión de Windows.

| Archivo | Dónde | Cómo se genera |
| --- | --- | --- |
| `GTP_QroCITY_stories_WebGL.zip` | `Game/GTP Qro/Builds/` (no está en git) | **GTP > Compilar WebGL (Unity Play)** o `-executeMethod GTP.EditorTools.BuildTools.BuildWebGLBatch`. Comprime con Gzip y activa la *descompresión de respaldo*, para que funcione aunque el servidor no mande el encabezado `Content-Encoding`. |
| Portada | `Entrega/Empaque/Portada_itchio_630x500.png` | Sirve también como miniatura en Unity Play |

**Pasos (requieren iniciar sesión, los hace el equipo):**

1. Entrar a <https://play.unity.com> e iniciar sesión con la **Unity ID** del equipo (la misma de Unity Hub).
2. Menú de la cuenta → **Upload / Publish a game** → elegir **WebGL** y subir `GTP_QroCITY_stories_WebGL.zip` (el `.zip` debe tener `index.html` en la raíz; así lo genera el menú).
3. **Título:** `GTP QroCITY stories` · **Descripción:** el texto de la sección 3 · **Miniatura:** la portada · **Etiquetas:** Adventure, Stealth, Narrative.
4. Publicar, abrir el enlace en otra computadora (Chrome o Edge), hacer clic dentro del juego y jugar 2 minutos: menú, cuarto, salida al Barrio, sonido.
5. Copiar el enlace público en la tabla de la sección 2, en el manual (portada → *Página oficial*, sección 3 y FAQ) y en el portafolio.

> Alternativa desde el editor: el paquete **WebGL Publisher** (`com.unity.connect.share`) agrega **Window > Publish > WebGL Project**, que sube la última compilación WebGL a Unity Play con la cuenta iniciada en el editor.

## 1. Archivos

| Archivo | Dónde | Uso en itch.io |
| --- | --- | --- |
| `GTP_QroCITY_stories_Windows.zip` (~37 MB) | `Game/GTP Qro/Builds/` (no está en git; se regenera con **GTP > Compilar Windows (release)** y se comprime sin la carpeta `*_BurstDebugInformation_DoNotShip`) | *Uploads* → marcar **Windows** |
| `Portada_itchio_630x500.png` | `Entrega/Empaque/` | *Cover image* |
| Capturas `01`–`19` | `Memoria/GDD_GTP/Adjuntos/Capturas/` | *Screenshots* (sugeridas: 04, 05, 06, 09, 10, 14, 17) |
| `Manual de Usuario - GTP QroCITY stories.pdf` | `Entrega/` | Subirlo también como descarga (opcional) |

## 2. Pasos

1. Crear cuenta en <https://itch.io> (o entrar con la del equipo) → menú de la cuenta → **Upload new project**.
2. **Title:** `GTP QroCITY stories` · **Project URL:** `gtp-qrocity-stories` · **Short description:** la de la sección 3.
3. **Classification:** *Games* · **Kind of project:** *Downloadable* · **Release status:** *Prototype* (es una beta) · **Pricing:** *No payments* (gratis).
4. **Uploads:** subir el `.zip` y marcar **Windows**. Subir el manual PDF como segundo archivo si se quiere.
5. **Description:** pegar el texto de la sección 3.
6. **Genre:** *Adventure* · **Tags:** `stealth`, `narrative`, `top-down`, `multiple-endings`, `singleplayer`, `spanish`, `unity`, `short`.
7. **Content:** activar el aviso de contenido para **uso de drogas** (*Content disclosures*) — el juego lo trata aunque su mensaje sea en contra.
8. **Cover image** y **Screenshots** de la tabla anterior. Colores de la página: fondo `#07081a`, texto `#eef0ff`, enlaces `#ffc94d`.
9. **Visibility:** guardar primero como *Draft*, abrir la página, descargar el `.zip` desde ahí y **probarlo en otra PC** (Windows 10/11): extraer, ejecutar, jugar 2 minutos. Si todo está bien, cambiar a **Public** y guardar.
10. Copiar el enlace público en la tabla de abajo, en el plan (§6) y en el portafolio.

| Dato | Valor |
| --- | --- |
| Enlace público | Unity Play: <https://play.unity.com/en/games/3402deed-7160-4038-bf82-fa40e5e27f5e/gtp-qrocity-stories> |
| Fecha de publicación | 2026-12-01 (Unity Play) |
| Versión subida | Beta 1.0 · Hito 07 + WebGL con calidad PC |

## 3. Texto de la página

**Descripción corta:** Aventura de sigilo cenital en Querétaro: una noche, una decisión y dos finales. Con mensaje contra el uso de drogas.

**Descripción:**

> **Una noche. Una decisión. Dos finales.**
>
> Atardecer en Querétaro. Tu celular marca 12 %, tu novia no contesta y el Punto del barrio parece la única salida. Cruza calles vigiladas, escóndete de las patrullas, huye de un asaltante y llega a la Encrucijada, donde tendrás que decidir: **seguir buscando** o **ir con los tuyos**. Las dos rutas terminan en el Spot al amanecer… pero no de la misma manera.
>
> **Cómo se juega**
> - Sigilo con conos de visión: agáchate, cúbrete detrás de los autos y escóndete en contenedores. El foco del helicóptero no perdona.
> - La batería del celular es tu tiempo: baja mientras exploras y se recarga con baterías portátiles.
> - 3 intentos por nivel, puntos de control y puntaje con récord.
> - Minijuegos de ganzúa y encendedor.
> - Dos rutas y dos finales opuestos.
>
> **Controles:** WASD / flechas mover · Shift correr · C agacharse · E interactuar · Espacio minijuegos · 1 / 2 decidir · Esc pausa.
>
> **Duración:** una partida por ruta (ver el tiempo de partida en el resumen final).
>
> **Aviso:** el juego trata el consumo de drogas, la soledad y la violencia urbana; su mensaje es explícitamente en contra del uso de drogas. Clasificación sugerida 16+. Si necesitas ayuda en México: Línea de la Vida, 800 911 2000 (gratuita, 24 h).
>
> Beta académica del Proyecto Integrador de Creación de Videojuegos, Universidad Tecnológica de Querétaro (UTEQ). Equipo: César Osvaldo Ramírez Pérez, Orlando Rubio Cabrera y Mauricio Gabriel Vázquez. Hecho con Unity 6.
>
> **Instalación:** descarga el `.zip`, extráelo completo y abre `GTP QroCITY stories.exe`. Si Windows muestra "Windows protegió su PC", elige *Más información → Ejecutar de todas formas* (el juego no está firmado digitalmente).

## 4. Actualizar la versión publicada

Al corregir algo: compilar con **GTP > Compilar Windows (release)**, volver a comprimir y, en la página de itch.io, *Edit game → Uploads → Replace file*. (Alternativa por línea de comandos: la herramienta oficial **butler** de itch.io, `butler push <carpeta Windows> <usuario>/gtp-qrocity-stories:windows`, que pide iniciar sesión con `butler login`.)
