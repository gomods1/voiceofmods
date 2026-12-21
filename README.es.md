# Voice of Cards Accessibility

Mods para que una persona ciega pueda jugar en PC a los tres juegos de Voice of Cards con un lector de pantalla y el teclado o un mando:

- Voice of Cards: The Isle Dragon Roars
- Voice of Cards: The Forsaken Maiden
- Voice of Cards: The Beasts of Burden

*[In English](README.md)*

Estado: versión de prueba. Se leen todas las pantallas encontradas hasta ahora en los tres juegos, pero todavía no se ha terminado ninguno con el mod.
Lo que se sabe que falta está al final de esta página.

## Qué hace el mod

- Lee la historia, las preguntas, los menús, las opciones, las tiendas, el equipo, la colección y los resultados en el idioma que tenga el juego:
  español, inglés, francés, alemán, italiano o japonés.
- Describe las imágenes: personas, monstruos, objetos de las cartas, lo que hacen las cartas en una escena y los vídeos entre capítulos.
- Permite andar por el mapa con las flechas, carta a carta, y tiene un cursor del mapa que recorre los lugares conocidos y te lleva a ellos.
- Cuenta lo que el mapa muestra sin palabras: el tiempo, cartas que se mueven, bordes rojos donde miran los guardias, burbujas o un brillo
  sobre una carta. Donde la historia solo permite ir paso a paso, te dice el camino en vez de recorrerlo.
- Dice todo lo que ocurre en los combates y guarda listas de los dos bandos que puedes leer cuando quieras.
- Lee el juego de cartas de las ciudades. En su sala en línea el mod se calla y no usa ninguna tecla.

El mod no cambia nada de la forma de jugar. Las partidas guardadas siguen siendo las del juego y se cargan también sin el mod.

## Instalación

Necesitas la versión de Steam del juego, Windows de 64 bits y un lector de pantalla (NVDA, JAWS u otros; si no hay ninguno, habla la voz de Windows).

1. Descarga el archivo zip de tu juego desde las [versiones publicadas](https://github.com/gomods1/voiceofmods/releases).
2. En Steam, abre el menú contextual del juego, elige Administrar y luego Ver archivos locales. Se abre la carpeta del juego.
3. Extrae todo el zip en esa carpeta. `version.dll` tiene que quedar junto al programa del juego.
4. Inicia el juego desde Steam. La primera vez hace falta conexión a internet y tarda uno o dos minutos, porque el cargador se prepara.
   Durante ese tiempo no se oye nada. Las siguientes veces arranca enseguida.
5. Oirás «Voice of Cards Accessibility cargado». Pulsa F1 siempre que quieras saber las teclas.

Para quitar el mod, borra de la carpeta del juego `version.dll` y las carpetas `MelonLoader`, `Mods`, `Plugins`, `UserLibs` y `UserData`.

## Teclas

Las teclas del juego siguen funcionando. F1 siempre dice las de la pantalla en la que estás, las del juego y las del mod.

| Tecla | Qué hace |
|---|---|
| Flechas, Intro, Retroceso | Elegir, confirmar, volver. En el mapa, las flechas andan una carta |
| Control+Arriba, Control+Abajo | Leer más información sobre lo seleccionado, una línea cada vez |
| Control+Izquierda, Control+Derecha | Cambiar lo que se lee: lo seleccionado, historia, sucesos, grupo, campo de batalla |
| Tabulador, Mayúsculas+Tabulador (mapa) | Recorrer los lugares conocidos, de más cerca a más lejos. Intro va hasta allí, Inicio vuelve a donde estás, Escape cierra |
| E (mapa) | Adónde ir ahora |
| Escape (mapa) | El menú principal del juego |
| F1 | Ayuda |
| F2 | Repetir la última línea |

Mando: la palanca derecha hace lo mismo que Control con las flechas y, al pulsarla, repite la última línea. El gatillo izquierdo abre la ayuda. Los
botones superiores recorren los lugares del mapa y el botón de confirmar lleva hasta allí.

## Ajustes

Las opciones del juego tienen una sección más, «Accesibilidad»: descripciones de imágenes, movimientos y vídeos, lugares nuevos a la vista, pistas de
teclas, y si se leen también las líneas que el maestro del juego dice en voz alta en tu idioma.

## Lo que falta

- No se ha encontrado aún en una partida real y por tanto no está comprobado: los finales, la mayoría de los jefes, huir de un combate y algunas
  preguntas poco frecuentes.
- Las traducciones no las ha leído todavía nadie que tenga esos idiomas como lengua materna.
- No se han probado mandos reales, solo uno simulado.

Si encuentras un problema, abre un [aviso](https://github.com/gomods1/voiceofmods/issues) y adjunta el archivo `MelonLoader/Latest.log` de la carpeta del juego.

No tiene relación con Square Enix. El mod no contiene archivos de los juegos. Bibliotecas usadas: [THIRD_PARTY.md](THIRD_PARTY.md).
