# Nali-Metroidvania

> **Proyecto escolar.** Nali es un videojuego desarrollado con fines educativos como práctica académica. No tiene fines de lucro ni se distribuye comercialmente.

Videojuego de plataformas 2D con temática prehispánica, desarrollado con Unity **6000.2.8f1**. Nali recorre una cueva con un templo maya y un cenote hasta salir a su pueblo. En la pirámide de la cueva encuentra el **Bastón de los Nahuales**, una reliquia que le permite usar los poderes de animales emblemáticos de México.

## Controles

### Básicos

| Acción | Teclado | Mando |
| --- | --- | --- |
| Moverse | A / D o flechas | Stick izquierdo |
| Saltar (mantener = más alto) | Espacio | A |
| Atacar (requiere el bastón) | J o clic izquierdo | X |
| Pisotón | Caer encima de un enemigo | — |
| Pausa | Esc | Start |

### Nahuales (habilidades)

| Nahual | Habilidad | Teclado | Mando | Costo |
| --- | --- | --- | --- | --- |
| Quetzal | Doble salto | Espacio en el aire | A en el aire | — |
| Jaguar | Ataque fuerte (rompe muros agrietados) | Mantener J y soltar | Mantener X y soltar | — |
| Armadillo | Parry: bloquea el golpe y lo devuelve | K | RB | — |
| Ajolote | Curarse 30 de vida | H | LB | 50 de tonalli |
| Águila | Lanzar una pluma | L o clic derecho | Y | 25 de tonalli |

El **tonalli** es la energía de los nahuales: se muestra en el HUD bajo la vida y se recarga golpeando enemigos. El Quetzal se obtiene al tomar la reliquia en la pirámide; en esta versión alpha los demás nahuales están disponibles desde el inicio para probarlos.

## Abrir el proyecto

1. Instala Unity Editor `6000.2.8f1` desde Unity Hub.
2. En Unity Hub, selecciona **Add** y elige la carpeta raíz del repositorio.
3. Abre el proyecto. Unity restaurará los paquetes declarados en `Packages/manifest.json`.
4. Abre la escena `Assets/_Scenes/Menu.unity` y pulsa Play.

El código y los recursos están en `Assets/`; la configuración necesaria del proyecto está en `ProjectSettings/`. Las carpetas generadas por Unity, como `Library/`, `Temp/` y `Logs/`, se excluyen mediante `.gitignore` y se regeneran al abrir el proyecto.

El menú **Nali** del editor contiene herramientas para regenerar el menú principal, las mejoras del nivel 1, los animators y los colliders del jugador.

## Créditos de música

Gracias a los creadores que comparten su trabajo:

- **Mayan Themed Music Pack** — [Prime Game Sound](https://primegamesound.itch.io/mayan-themed-music-pack-20-loops-16bit) ([primegamesound.com](https://www.primegamesound.com) · [SoundCloud](https://soundcloud.com/user-584233127/sets/mayan-themed-music-asset-pack-for-video-games))
- **Great Pyramids, Face to Face, Life in Forest** — Alexandr Zhelanov, de [Forgotten music of Aztecs](https://opengameart.org/content/forgotten-music-of-aztecs) en OpenGameArt.org (CC-BY 3.0)
- **Ritual Traps** — [OpenGameArt.org](https://opengameart.org/content/ritual-traps) (CC-BY 4.0)

Los derechos de la música y de los paquetes de arte de terceros pertenecen a sus respectivos autores.
