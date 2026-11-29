---
title: "Diseño de empaque — GTP QroCITY stories (SA 1.3)"
fecha: 2026-11-26
responsable: Orlando Rubio Cabrera
tags: [GTP, empaque, SA-1.3]
---

# Diseño de empaque (SA 1.3)

Volver a [[Bienvenido|Memoria del Juego]] · Manual: [[Manual de Usuario (SA 1.2)]] · Publicación: [[Publicacion itch.io (SA 1.5)]]

La rúbrica pide el videojuego "en medio de almacenamiento con diseño de empaque (solo el diseño)". **Medio elegido: DVD** en caja estándar (tipo Amaray), porque el juego ocupa ~100 MB y cabe con holgura; la portada y la etiqueta se pueden imprimir en cualquier papelería.

## Archivos

Todo está en `Entrega/Empaque/` (raíz del repositorio):

| Archivo | Qué es | Medidas |
| --- | --- | --- |
| `Caja_DVD_impresion.pdf` | Portada + lomo + contraportada en una pieza, lista para imprimir | 279 × 189 mm (273 × 183 + 3 mm de sangrado) |
| `Caja_DVD_portada_lomo_contraportada.png` | La misma pieza en imagen (para el portafolio) | 3165 × 2145 px |
| `Etiqueta_disco_impresion.pdf` | Etiqueta del disco | Ø 120 mm, orificio 15 mm, zona sin impresión 41 mm |
| `Etiqueta_disco.png` | La etiqueta en imagen | 1431 × 1431 px |
| `Portada_itchio_630x500.png` | Imagen de portada de la tienda (misma identidad) | 630 × 500 px |
| `fuentes/*.html`, `estilos.css` | Archivos editables del diseño | — |

Para editar: abrir el `.html` en Chrome o Edge; para volver a exportar, *Imprimir → Guardar como PDF* con márgenes "Ninguno" y "Gráficos de fondo" activado. Las guías punteadas de la caja marcan el corte y los dos dobleces del lomo.

## Caja de DVD

![[../../Entrega/Empaque/Caja_DVD_portada_lomo_contraportada.png]]

- **Portada (derecha):** logotipo (GTP en ámbar, QroCITY con CITY en cian, *stories* en magenta, los colores del juego), lema "Una noche. Una decisión. Dos finales.", batería al 12 % como guiño a la mecánica central, clasificación sugerida **16+**, plataforma (PC · Windows) y una captura real de la redada con las luces rojas y azules de las patrullas.
- **Lomo:** título en vertical, clasificación y "UTEQ · 2026".
- **Contraportada (izquierda):** pregunta gancho, sinopsis sin revelar los finales, 4 capturas reales (sigilo, decisión, ganzúa, amanecer), 6 rasgos del juego, requisitos mínimos, aviso de contenido con la **Línea de la Vida (800 911 2000)**, créditos y la institución.

## Etiqueta del disco

![[../../Entrega/Empaque/Etiqueta_disco.png]]

## Decisiones de diseño

- **Paleta del juego**, no inventada: azul noche del Barrio, ámbar del título del menú, magenta de los grafitis, cian de las baterías y rojo/azul de la policía.
- **Capturas reales** del recorrido automático de la compilación (`Adjuntos/Capturas`), con los personajes estilizados del Hito 04.
- **Clasificación "16+ sugerida"** con un recuadro genérico: no se usan logotipos de organismos reales de clasificación porque el juego no ha sido clasificado por ninguno.
- **Sin logotipo oficial de la UTEQ**: no está en el repositorio. Se escribió el nombre de la institución; si el profesor lo pide, se agrega el logotipo oficial en `caja_dvd.html` (bloque `.institucion`) y se vuelve a exportar.
- Tipografías del sistema (Bahnschrift y Segoe UI) para que cualquier PC con Windows 10/11 reproduzca el diseño igual.
