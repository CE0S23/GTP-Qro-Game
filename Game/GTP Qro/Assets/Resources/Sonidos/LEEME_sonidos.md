# Sonidos del equipo

Pon aquí los efectos de sonido reales (la música va en `Resources/Musica`). Formatos: `.wav`, `.ogg` o `.mp3`.

- El **nombre del archivo** es la clave del sonido. Si hay varias versiones, numéralas: `paso_concreto_1.wav`, `paso_concreto_2.wav`… y el juego elige una al azar sin repetir la anterior.
- Un sonido de esta carpeta **reemplaza** al provisional de la misma clave (`Resources/SFX_Provisionales`, generado con `python Tools/generar_sonidos.py`). No hace falta borrar el provisional.
- Volumen general: `Resources/GameConfig.asset` → `sfxVolume`.

| Clave | Cuándo suena |
| --- | --- |
| `paso_concreto`, `paso_pasto`, `paso_madera` | Pasos del jugador y de los NPC (según el suelo: calle, parque/Spot, cuarto) |
| `correr_concreto`, `correr_pasto`, `correr_madera` | Opcional: pasos al correr (si no existen se usan los de `paso_` más fuertes) |
| `brinco`, `aterrizaje` | Brincar y caer |
| `interactuar` | Hablar con alguien / interactuar (genérico) |
| `contenedor_entrar`, `contenedor_salir` | Esconderse en el contenedor y salir |
| `bateria` | Recoger una batería portátil |
| `grafiti` | Leer un grafiti por primera vez |
| `checkpoint` | Punto de control |
| `sigilo_perfecto` | Cruzar un tramo de sigilo sin ser detectado |
| `atrapado` | Perder un intento (te vio un policía, te alcanzaron) |
| `policia_alerta` | Un policía se da cuenta de ti (aparece el "!") |
| `policia_radio` | El policía te perdió y empieza a buscarte ("?") |
| `persecucion` | Empieza una persecución (asaltante, policía del altercado) |
| `sirena` | Empieza la redada |
| `helicoptero` | Bucle del helicóptero con el foco (se repite) |
| `ganzua_clic`, `ganzua_fallo`, `ganzua_exito`, `porton` | Minijuego de la cerradura y portón abierto |
| `encendedor` | Cada raspón del encendedor (final del mal) |
| `celular_vibra` | El celular del cuarto vibra hasta que lo revisas |
| `celular_desbloquear` | Revisar el celular |
| `tocar_puerta` | Tocar la cortina del Punto |
| `salida_bloqueada` | Intentar salir por una salida que aún está bloqueada |
| `audifonos` | Tomar los audífonos |
| `dialogo` | Avanzar una línea de diálogo |
| `ui_click` | Botones de los menús |
| `nivel_completado`, `game_over` | Al pasar de nivel / Game Over |
