---
title: "Manual de Usuario — GTP QroCITY stories"
fecha: 2026-11-26
version: "Beta 1.0 (Windows 64 bits)"
responsable: Orlando Rubio Cabrera
tags: [GTP, manual, SA-1.2]
---

# GTP QroCITY stories — Manual de Usuario

*Una noche. Una decisión. Dos finales.*

Versión beta 1.0 para Windows · Proyecto Integrador de Creación de Videojuegos · Universidad Tecnológica de Querétaro (UTEQ)

Desarrolladores: César Osvaldo Ramírez Pérez · Orlando Rubio Cabrera · Mauricio Gabriel Vázquez

> **Aviso:** este juego trata el consumo de drogas, la soledad y las decisiones de un joven durante una noche. Su mensaje es explícitamente **contra el uso de drogas**. Clasificación sugerida: **16+**. Si tú o alguien cercano necesita ayuda, en México está la **Línea de la Vida: 800 911 2000** (gratuita, las 24 horas).

![[Adjuntos/Capturas/01_menu.jpg]]

## 1. Requisitos del sistema

| | Mínimo |
| --- | --- |
| Sistema operativo | Windows 10 u 11 de 64 bits |
| Procesador | Doble núcleo de 2 GHz o superior |
| Memoria | 4 GB de RAM |
| Gráficos | Compatible con DirectX 11 (probado en una GPU integrada Intel UHD a más de 60 FPS) |
| Espacio en disco | 150 MB libres (el juego ocupa ~100 MB) |
| Controles | Teclado (el mouse es opcional: sirve en los menús) |
| Sonido | No requerido (la beta no tiene audio) |

## 2. Instalación e inicio

1. Descarga `GTP_QroCITY_stories_Windows.zip` desde la página del juego en itch.io (o cópialo del medio de instalación).
2. Clic derecho en el `.zip` → **Extraer todo…** → elige una carpeta (por ejemplo, `Documentos\GTP QroCITY stories`). No lo ejecutes desde dentro del `.zip`.
3. Abre la carpeta extraída y haz doble clic en **`GTP QroCITY stories.exe`**.
4. Si Windows muestra *"Windows protegió su PC"* (pasa con juegos que no están firmados digitalmente): clic en **Más información → Ejecutar de todas formas**.
5. El juego abre en pantalla completa. Para salir: menú principal → **Salir**, o Alt+F4.

**Desinstalar:** borra la carpeta del juego. El récord de puntaje se guarda en el registro de Windows del usuario (`HKEY_CURRENT_USER\Software\UTEQ - Equipo GTP\GTP QroCITY stories`).

## 3. Historia y objetivo

Atardecer en Querétaro. Un joven revisa su celular: le queda poca batería, su novia no le contesta y decide salir a buscar "algo" al **Punto** del barrio. Durante la noche cruzará calles hostiles, evitará a la policía y a un asaltante, y en la **Encrucijada** tendrá que decidir:

- **Seguir buscando** con Orlando → *Ruta del Mal*: una redada, un callejón y una verdad que duele.
- **Ir con su novia y su amigo** → *Ruta del Bien*: un parque, una banca y gente que lo espera.

Las dos rutas terminan en **el Spot**, un mirador, al amanecer. Lo que veas ahí depende de lo que elegiste. **Tu objetivo:** llegar al Spot sin quedarte sin intentos ni sin batería, sumando el mayor puntaje posible.

## 4. Personajes

| Personaje | Cómo reconocerlo | Qué hace |
| --- | --- | --- |
| **Protagonista** (tú) | Hoodie azul marino, cargo negro holgado, tenis oscuros y audífonos al cuello | Lo controlas. Tus decisiones definen la ruta y el final. |
| **Orlando** | Chamarra verde y gorra roja | Tu amigo de la Encrucijada. En la Ruta del Mal te acompaña. |
| **Novia** | Sudadera morada y cabello largo | No contesta el celular en toda la noche. |
| **Amigo** | Sudadera turquesa y gorra hacia atrás | En la Ruta del Bien te espera en el parque. |
| **Policía** | Camisa gris clara, gorra con visera y placa; cono de visión amarillo | Patrulla con linterna (cono) y un anillo de cercanía en el piso. Si te ve o pasas pegado a él (aunque sea por la espalda) te detecta, más rápido cuanto más cerca, y pierdes un intento. Si lo pierdes de vista va a buscarte donde te vio. |
| **Asaltante** | Sudadera roja con la capucha puesta y paliacate | Te persigue en el Barrio. No se pelea: corre o escóndete. |

## 5. Controles

| Tecla | Acción |
| --- | --- |
| **W A S D** o **flechas** | Moverse (cuatro direcciones) |
| **Shift** (mantener) | Correr — más rápido, pero te ven desde más lejos |
| **C** | Agacharse / levantarse — más lento, pero te ven desde más cerca |
| **E** | Interactuar: leer grafitis, hablar, revisar el celular, esconderte o salir de un contenedor, forzar una cerradura |
| **E**, **Espacio**, **Enter** o **clic** | Avanzar los diálogos (si el texto se está escribiendo, el primer toque lo completa) |
| **TAB** (mantener) | Saltar la conversación completa |
| **1** / **2** o **clic** | Elegir una opción en la decisión |
| **Espacio** | Acción en los minijuegos |
| **Esc** | Pausa (en un minijuego: abandonarlo) |
| **Flechas** + **Enter** | Moverse por los botones de los menús (también con el mouse) |

## 6. La pantalla de juego

![[Adjuntos/Capturas/05_barrio_sigilo.jpg]]

- **Celular (arriba a la izquierda):** batería con barra de color (verde, amarilla en 8 % o menos, roja en 4 % o menos), puntos, intentos que te quedan, **mapa** con una flecha que apunta a tu objetivo y la distancia en metros, y el **objetivo actual**.
- **¡TE ESTÁN VIENDO! (arriba al centro):** aparece cuando una amenaza te ve. La barra se llena mientras sigues a la vista; si se llena, pierdes un intento. Además, los bordes de la pantalla se tiñen de rojo.
- **Avisos (arriba a la derecha):** puntos ganados, batería recogida, nuevo objetivo, punto de control.
- **Acción disponible (abajo al centro):** por ejemplo, *[E] Esconderse* o *[E] Leer grafiti*.
- **Pensamientos (texto en cursiva, abajo):** lo que piensa el protagonista; muchas veces es una pista.
- **Conos amarillos:** lo que ve cada policía. Se ponen rojos cuando te están viendo. Los autos, paredes y contenedores tapan la vista.
- **Círculo de luz:** el foco del helicóptero (en la redada). No te quedes dentro.
- **"!" rojo sobre un policía:** sospecha de ti.

## 7. Reglas

- **Intentos:** empiezas **cada nivel con 3 intentos**. Pierdes uno si un policía te ve (lejos tarda alrededor de 1 segundo; de cerca casi al instante), si entras en su **anillo de cercanía** aunque estés a su espalda (agachado el anillo se hace más chico), si el foco del helicóptero te ilumina alrededor de 1 segundo, o si el asaltante o un policía te **alcanzan**. Al perder uno regresas al último **punto de control** (círculo en el piso) y tienes 2 segundos de invulnerabilidad.
- **Batería:** el celular empieza al **12 %** y baja **1.2 % por minuto** mientras exploras (no baja en diálogos, minijuegos ni en pausa). Las **baterías portátiles** (cubos azules) dan **+3 %**.
- **Game Over:** si te quedas **sin intentos** o la batería llega a **0 %**. Puedes **Reintentar nivel** (vuelves al inicio del nivel con el puntaje, la batería —mínimo 5 %— y los objetos que tenías al entrar, y 3 intentos) o ir al **Menú principal**.
- **Sigilo:** agachado te ven desde 60 % de la distancia normal; corriendo, desde 125 %. **Escondido en un contenedor** (E) eres invisible para todos; los perseguidores pierden tu rastro y regresan a su lugar.
- **Sin armas:** no se pelea. Del asaltante y del policía solo se huye (Shift).
- **Pausa (Esc):** Continuar, Reiniciar nivel (empieza el nivel de nuevo) o Menú principal.

## 8. Puntaje

| Acción | Puntos |
| --- | --- |
| Leer un grafiti por primera vez | +100 |
| Recoger una batería portátil | +50 |
| Cruzar un tramo de sigilo sin perder intentos | +200 |
| Forzar la cerradura (minijuego) | +150 |
| Completar un nivel | +100 |
| Ser detectado o alcanzado | −50 (el puntaje nunca baja de 0) |
| **Bono final:** cada 1 % de batería que te quede | +20 |
| **Bono final:** cada intento que te quede | +100 |

Al terminar se muestra el **resumen**: grafitis leídos, baterías, tramos de sigilo perfecto, veces detectado, bonos, **tiempo de partida** y puntaje final. El **récord** se guarda y aparece en el menú principal.

## 9. Recorrido por los niveles

**0 · El Cuarto (tutorial).** Revisa tu celular en el escritorio para poder salir. Puedes tomar los audífonos y ver la foto de la pared.

![[Adjuntos/Capturas/03_cuarto_celular.jpg]]

**1 · El Barrio.** Sigue la flecha del mapa hasta el Punto. Lee los grafitis y recoge baterías. En el primer tramo hay un **asaltante**: si te persigue, corre hasta la zona segura o escóndete en el contenedor. Después vienen **dos patrullas**: agáchate, cúbrete detrás de los autos y espera a que sus conos pasen. El Punto está cerrado: toca la puerta y ve a la plaza.

![[Adjuntos/Capturas/04_barrio_asalto.jpg]]

**2 · La Encrucijada.** Habla con Orlando. Al terminar aparece la **decisión**; no se puede cambiar.

![[Adjuntos/Capturas/06_encrucijada_decision.jpg]]

**3A · Ruta del Bien.** Busca a tu novia en el parque; te seguirá. Luego encuentra a tu amigo. Siéntate en la banca si quieres y lee los grafitis. Lleguen juntos a la salida. Aquí no hay policía.

![[Adjuntos/Capturas/08_rutabien_juntos.jpg]]

**3B · Ruta del Mal.** Sigue a Orlando al nuevo punto. Empieza una **redada**: tres policías y el foco de un helicóptero. Escóndete en contenedores y llega al portón del callejón. **Minijuego de la cerradura:** pulsa Espacio cuando la aguja esté sobre la zona verde; necesitas 3 aciertos y con 2 fallos hay que volver a empezar (Esc para salir). Después, en la casa de tu novia, algo cambia… y un policía te persigue: **corre al Spot**.

![[Adjuntos/Capturas/09_rutamal_redada.jpg]]
![[Adjuntos/Capturas/10_rutamal_ganzua.jpg]]

**4 · El Spot.** Llega al mirador. El final depende de tu ruta (en la del Mal hay un último minijuego: pulsa Espacio rápido). Luego verás el resumen y podrás volver al menú.

![[Adjuntos/Capturas/14_final_bien_amanecer.jpg]]

## 10. Consejos

- Si te quedas quieto, la barra de "¡TE ESTÁN VIENDO!" baja poco a poco. Sal del cono antes de que se llene.
- Correr ahorra batería (llegas antes), pero solo hazlo lejos de la policía.
- Los grafitis y las baterías no son obligatorios, pero dan puntos y batería extra para el bono final.
- Lee los pensamientos del protagonista: anuncian qué viene.

## 11. Solución de problemas

| Problema | Solución |
| --- | --- |
| "Windows protegió su PC" | Más información → Ejecutar de todas formas. |
| No abre / falta un archivo `.dll` | Extrae **todo** el `.zip`; el `.exe` necesita las carpetas `GTP QroCITY stories_Data`, `MonoBleedingEdge` y `D3D12` a su lado. |
| Va lento | Cierra otros programas. El juego está probado a más de 60 FPS en gráficos integrados. |
| Quiero jugar en ventana | Alt+Enter alterna pantalla completa y ventana. |
| Me quedé sin batería al reintentar | Reintentar siempre da al menos 5 %; recoge las baterías del nivel. |

## 12. Créditos

**GTP QroCITY stories** — Proyecto Integrador, Creación de Videojuegos, UTEQ (2026).

Equipo GTP: **César Osvaldo Ramírez Pérez** · **Orlando Rubio Cabrera** · **Mauricio Gabriel Vázquez**.

- Desarrollo del beta, cámaras, efectos, IA de navegación y optimización: César Osvaldo Ramírez Pérez.
- Pruebas, corrección de errores, manual, empaque y publicación: Orlando Rubio Cabrera.
- Documento de diseño (GDD): equipo GTP.

Hecho con Unity 6 (URP, Cinemachine, AI Navigation, Input System). Personajes estilizados con sombreado tipo cómic y contorno grueso (shader propio), basados en el diseño de vestimenta del GDD; escenarios en greybox.

*La droga no es una salida. Pedir ayuda sí lo es.*
