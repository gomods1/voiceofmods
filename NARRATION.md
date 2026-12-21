# Scene descriptions

Asked for by the user on 2026-12-20: all of them, in all three games.

Rules: present tense, only what the picture shows, people described until the game names them, printed text spoken word
for word in the player's language. A description goes before the printed text it belongs to. Nothing is written without
having looked at the picture.

## What there is to describe

| Kind | State | Where the words are | Trigger |
|---|---|---|---|
| Scenario videos, 7 per game | written, heard in all three | tables below, `src/Game/movies/*.txt` | `MovieManager` name, plus playback time |
| Ground, places and things on the map | every shipped picture has words | `terrain.txt`, `terrain.*` | picture name of the card |
| People and other pictures on story cards | every one has words; heard in all three | same | `EventCmd3DImage`, the command that lays a card |
| Answers that are only a picture (isle 17, maiden 52, beasts 156) | words or the person's name; heard in all three | same | `ChoiceReader` |
| Monsters, about 85 different ones | every shipped picture has words; heard in battle in isle and maiden | same, `mon_*` | first time in battle, enemy details, collection |
| Movements of cards: shake, bounce, jump, lunge, fall, spin; the table shakes; somebody leaves | written; heard in maiden and beasts | `motion.*` | `EventCmd3DImageAnim`, `EventCmdCameraShake` |
| Effects, 105 different ones | written from photographs; "a blow" heard in maiden and beasts | `effects.txt`, `effect.*` | `EventCmdEffectPlay` |
| Changes of the map | new places are named after each stop | `map.sight` | `MapCursor.LookAround` |

What scenes contain is counted from the games' own event data: test command `events` (at the title), then `tools/scenes.py`
(`missing` lists pictures without words, `show game map event` one scene). `tools/check_terrain.py` checks map and people,
`tools/extract_monsters.py` shows monsters without words, `tools/playtest/effects.py` photographs effects.

Left out on purpose: cards sliding in and out, small tilts, growing and shrinking, the screen fading. Three effects could not be seen
on a card and stay silent (`none` in `effects.txt`).
Not described yet: weather and light over the whole map (`MapEffect`), the piece changing its shape (`ChangePawn`, `CharacterIconChange`).

## Facts about the videos

- 1280 x 720, MPEG-1 inside `.usm`. ffmpeg reads them directly.
- The story is told by text printed on cards inside the picture. It is in no game table, so it has to be copied from the
  video of each language: Japanese, English, French, German, Italian, Spanish.
- Sound: the sound track of each of the 21 videos is identical in all six languages (compared 2026-12-21), so no voice reads the printed
  text. The mod reads it in every language, whatever the setting for voiced lines says.
- Playback time, the same in all three games: `video.criVideo.player.frameInfo`, `time / tunit` in seconds.
- `tools/make_movies.py` turns the tables below into `src/Game/movies/en.txt` (and the printed Spanish into `es.txt`); `MovieWatcher` speaks
  the file of the game's text language. Checked on 2026-12-20 with the three
  games at once: 21 videos, 214 moments, every line 0.03 to 0.10 s after its written time.
- Pictures described and printed text copied in all six languages (2026-12-21): 197 of the 214 moments have printed text. `tools/printed_text.py`
  cuts the cards out of the videos of a language, to copy from. All languages have the same pictures at the same second.

## Isle Dragon Roars

Source: `re/isle/movie/*-es.png`, one frame every 2.5 s. Times are therefore accurate to about 2.5 s and must be refined.
The Spanish text was read from reduced frames: check it against full-size frames before it ships.

### Video 1, chapter 1
| Time | Picture | Printed text (es) |
|---|---|---|
| 2.5 | Cards lie in rows on a dark wooden table: a brick path, with townspeople among the bricks. | En una época remota, cuando la gente vivía en paz y armonía... |
| 10 | A card shows the black silhouette of a dragon with raised wings. | Apareció de repente un dragón que sumió en el terror a los habitantes del mundo entero. |
| 15 | Two cards of armored knights leaning on their swords face the dragon. The top of the dragon's card flares with light. | El reino puso todo su empeño en luchar contra el dragón y consiguió contener su ataque. |
| 20 | The dragon's card pulls away from the knights. | Gravemente herido, el dragón huyó volando a alguna parte y, luego, desapareció. |
| 27.5 | One text card lies alone on the table. Its surface wrinkles and cracks. | Pasaron muchos años desde entonces. |
| 32.5 | A town laid out in cards: brick paths beside the sea, a young villager, shops. | Y el pueblo recuperó la paz y una vida alegre. |
| 37.5 | A white castle with orange roofs. Knights' cards land beside it. | Pero, cierto día, noticias del dragón llegaron a palacio... |
| 42.5 | A tiled hall with red carpet. Three cards framed in gold light up: a dark-skinned warrior with white hair, a woman in white with long violet hair, a bearded man in a white cloak. | Por ello, la reina convocó a valientes aventureros a fin de exterminarlo. |
| 52.5 | A black card with gold ornaments. | Capítulo 1. La búsqueda |

### Video 2, chapter 2
| Time | Picture | Printed text (es) |
|---|---|---|
| 2.5 | An old man with a long beard and a tall hat sits on a high-backed throne. | Este extraño trío ha salido en una cruzada para exterminar al dragón... |
| 10 | A young man with tousled hair, dressed in blue, holds a sword. | Un joven temerario con pretensiones de aventurero que solo busca la recompensa. |
| 15 | Beside him, a round grey monster with a cap and a scaly tail. | Un monstruo tranquilón que acompaña a este joven en su viaje. |
| 20 | A woman with long black hair, dressed in black, with a spot of turquoise at her raised hand. | Una bruja orgullosa de orígenes desconocidos, pero que alberga un profundo odio hacia el dragón. |
| 25 | Meadow cards on one side, cave cards on the other. | Si bien motivados por razones diversas, viajan por el mundo juntos en busca de ese dragón. |
| 32.5 | In a cave, a slash of light cuts across two monster cards lying above a red treasure chest. | |
| 35 | The warrior, the woman with violet hair and the man in the white cloak appear together. | Aun con el constante incordio de esa tropa de impresentables de la Orden Blanca... |
| 40 | Forest cards pile up until they cover the table. | Se dirigen al enorme mar de árboles llamado Bosque Extraviado, a fin de recabar alguna información del dragón. |
| 45 | A face-down card turns over on the trees: a girl with pale hair. | En las profundidades de ese bosque, el héroe creído y sus colegas topan con una chica muy extravagante... |
| 52.5 | A black card with gold ornaments. | Capítulo 2. Bosque extraviado |

### Video 3, chapter 3
| Time | Picture | Printed text (es) |
|---|---|---|
| 5 | Tall grass on every side. | El héroe creído y sus compañeros resuelven el misterio de Bosque extraviado y llegan a sus entrañas. |
| 10 | The girl with pale hair appears in front of a standing stone. | Allí conocen a una jovencita que dice ser una lugareña de Bosque extraviado. |
| 15 | Forest gives way to a brick path and a house. | Ella les guía a su hogar en lo más profundo del bosque. |
| 20 | A cottage under a blue sky. Flames swallow its card. | Pero una adversidad inesperada convierte la casa de la chica en pasto de las llamas... |
| 25 | The girl's card, alone on the table. | De modo que ahora debe hacerse cargo de una cuantiosa deuda. |
| 30 | The young man, the monster and the witch gather around her. | Así, ella también emprende un viaje a la caza de ese dragón de la mano del héroe creído y sus colegas. |
| 35 | Sandy ground and meadows slide past. | Tras acoger a la nueva compañera, la pandilla deja atrás el bosque y llega a... |
| 42.5 | A smiling green slime. More cards land around it: villagers and small monsters side by side. | una extraña aldea donde monstruos y humanos conviven en armonía. |
| 52.5 | A black card with gold ornaments. | Capítulo 3. Aldea de la simbiosis |

### Video 4, chapter 4
| Time | Picture | Printed text (es) |
|---|---|---|
| 5 | A village street of brick cards, with a woman and the green slime. | Los héroes se ven envueltos en cierto caso sucedido en la aldea donde viven monstruos y humanos. |
| 10 | The witch, and opposite her a black silhouette. It lights up: a person in black with short dark hair and one eye covered. | La orgullosa bruja de negro encuentra a un tipo tuerto a quien conoció en el pasado. |
| 15 | A blade of light flashes between that card and the three of the White Order. | Mientras el trío de la Orden Blanca y ese tipo tuerto cruzan sus espadas... |
| 22.5 | The four companions surround the card of the green slime. | El héroe creído y sus colegas aprovechan para recuperar a un monstruo que había desaparecido. |
| 27.5 | A platter of roast meat, and a broad man with curly grey hair and a fur collar, smiling. | Y descubren la verdad oculta tras la armoniosa Aldea simbiosis. |
| 32.5 | The round monster's card. Dark violet blotches spread until they cover it. | El monstruo tranquilón cae herido por la daga del alcalde al intentar cubrir al héroe creído. |
| 37.5 | The young man, the girl and the witch remain. | Este, con el propósito de salvar a su amigo del alma, pone rumbo a la siguiente urbe. |
| 45 | Two black silhouettes of large men. They light up: one with a fox around his shoulders, one with long dark hair and a great sword. | Allí encuentran un puñado de hombres musculosos que se ganan la vida como nutricionistas. |
| 52.5 | A black card with gold ornaments. | Capítulo 4. Urbe costera |

### Video 5, chapter 5
| Time | Picture | Printed text (es) |
|---|---|---|
| 5 | The same two silhouettes, one on each side. | En Urbe costera viven padre e hijo, ambos robustos nutricionistas. |
| 10 | The first lights up: a muscular man with a beard, a fox around his shoulders and a red flask in his hand. | El padre no deja de insistirle al hijo que el conocimiento es poder. |
| 15 | The second lights up: a muscular young man with long dark hair and a great sword. | Pero el hijo se resiste e insiste en que el verdadero poder es la fuerza bruta. |
| 20 | A band of white light sweeps the violet blotches off the round monster's card. | Gracias a la ayuda de padre e hijo, el postrado compañero de viaje recupera el aliento. |
| 25 | The father's card again. | El padre ofrece una información de crucial importancia a la pandilla. |
| 30 | The view travels over beach, sea, a town and meadows to a white tower. | Para hallar la identidad del monstruo cuyos rugidos hacen temblar la tierra... |
| 42.5 | Five companions gather, the young swordsman among them. | los héroes se aventuran a subir la alta torre que, según los rumores, hay en la costa. |
| 47.5 | The black silhouette of the dragon. | Pero qué encontraran en... |
| 52.5 | A black card with gold ornaments. | Capítulo 5. La torre del dragón |

### Video 6, chapter 6
| Time | Picture | Printed text (es) |
|---|---|---|
| 5 | A ring of white light bursts around the companions and a black dragon, now seen in full. | En lo alto de la torre, el héroe creído y sus amigos por fin se enfrentan al dragón. |
| 10 | The person in black stands beside the dragon. Both cards leave the table. | Pero el hombre tuerto se inmiscuye en el combate y huye junto al dragón. |
| 20 | The witch's card, changed: a broad, powerfully muscled figure in the same black clothes. | Se queda sola la bruja de negro con unos músculos espectaculares. |
| 22.5 | A wooden sailing boat surrounded by sea cards. | Los héroes surcan el océano a bordo de un barco en busca del dragón. |
| 30 | The sea cards lie crooked around the boat. | Un rugido reverbera en el cielo al alba y la brisa marina sacude el casco. |
| 35 | The companions crowd together beside the text. | El héroe creído y sus compañeros salen a la cubierta y clavan su mirada en el barlovento. |
| 42.5 | An island of meadow, forest and wood cards in a violet haze. | A lo lejos, divisan la silueta de una isla siniestra de la que emana una sensación maléfica. |
| 50 | A village of brick paths. Its people are only black silhouettes. | En ella encuentran un poblado que exhala un aire extraño. |
| 57.5 | A black card with gold ornaments. | Capítulo 6. La isla infausta |

### Video 7, chapter 7
| Time | Picture | Printed text (es) |
|---|---|---|
| 5 | Villagers with strained smiles, and a knight with short pale hair in white armor. | En esa aldea, donde todos son adictos a las medicinas, un caballero blanco se lamenta del estado de la isla. |
| 10 | A text card, alone. | La tropa del héroe creído vuelve a verse las caras con el dragón en la cima de un humeante volcán. |
| 15 | An arc of light sweeps from the dragon toward the companions. | Allí el dragón y el hombre tuerto revelan la verdad sobre el mundo, maquillado de una falsa paz. |
| 25 | The dragon lies on a heap of item cards: flasks, feathers, jewels. | Las medicinas a las que todo el mundo está enganchado provienen sin excepción del dragón. |
| 30 | The colors drain from the items. The dragon's card disappears. | Cuando la vida del dragón se agota, la tierra tiembla y el volcán escupe fuego despiadadamente. |
| 35 | Everything turns red. Rock and lava cards fill the table and the companions rush across them. | El equipo del héroe creído logra escapar del volcán, del que manan ríos de lava. |
| 45 | The red fades over the three of the White Order. | ¿Cuál es el objetivo de la Orden Blanca? ¿Y qué secreto esconde esta isla? |
| 50 | The knight in white beside an open case lined in red, with a small ornate flask inside. | ¿Quién es ese caballero blanco que ha desaparecido? ¿Qué poder ocultan las lágrimas del dragón? |
| 57.5 | A black card with gold ornaments. | Capítulo 7. Lágrima de dragón |

## Forsaken Maiden

Videos: source `re/maiden/movie/*-es.png`, one frame every 2.5 s; same caution about times and text as for Isle.

### Video 1
| Time | Picture | Printed text (es) |
|---|---|---|
| 5 | Cards of turquoise sea, with dark rocks among them. | Un archipiélago rodeado de un bello mar donde habitan los espíritus. |
| 12.5 | Meadows and forest around a round temple with columns. At its sides, the black silhouettes of a woman with pinned-up hair and a man. | Unas sacerdotisas que, protegidas por sus sirvientes, realizan un ritual. |
| 17.5 | Between them appears a third silhouette: a small figure with horns and a crown. | Durante muchísimo tiempo, las islas han estado a salvo gracias al poder de los espíritus. |
| 22.5 | The small silhouette is gone, then the woman's; the man's crumbles away. A village remains among the meadows. | Pero cierta isla del archipiélago, en ausencia de una sacerdotisa, espera su destrucción. |
| 30 | The color drains from the land until everything is grey. | |
| 32.5 | A young man with short black hair and a dark jacket, a sword on his back. | Un joven navegante que zarpa en busca de una sacerdotisa para salvar su isla. |
| 35 | Beside him, a girl with turquoise hair and a white coat with puffed sleeves. | Una chica rodeada de misterios que perdió su voz y su poder a pesar de su dignidad sacerdotal. |
| 40 | A grey plush creature with red horns, a red mouth and a crown. Cards with weapons slide in around it. | Un supuesto espíritu de peluche que les encarga salir de viaje en busca de unas reliquias sacerdotales. |
| 45 | Meadow gives way to a pale beach and a wooden jetty, then to the sea. A ship rides on the back of a blue sea creature. | Así comienza un viaje alrededor de las islas legendarias. |
| 52.5 | A black card with gold ornaments. | Historia del viaje |
| 55 | The card again, with another word. | Fin |

### Video 2
| Time | Picture | Printed text (es) |
|---|---|---|
| 5 | A girl with long black hair, in a short blue dress with loose white sleeves, lifts a great sword. | Una bella y juguetona sacerdotisa azul. |
| 10 | Beside her, a young man with grey hair, a black vest and white sleeves, a sword at his side. | Su firme y serio sirviente azul. |
| 17.5 | The two cards lie close together. | La pareja de enamorados atraviesa su momento más importante. |
| 22.5 | The view travels along a cave. | Los días cruciales de su aventura |
| 27.5 | The cave opens onto a pale beach and a dark sea with clusters of crystal. | cambiarán la determinación de la sacerdotisa, que desafiará su cruel destino. |
| 35 | In front of the two, a glowing card: a pair of earrings with turquoise drops. | |
| 40 | Dark sea. Then a stone altar, surrounded by blue paving and water. | La sonrisa de la sacerdotisa que desaparece entre la espuma en un altar en alta mar. |
| 47.5 | White light tears across her card. It dissolves into bubbles, and her place is empty. | |
| 52.5 | The young man alone. Black feathers fall from his card. | El odio oculto que revela el sirviente por su señora. |
| 57.5 | The young sailor with black hair, over the sea. | Un grito desesperado nacido de lo hondo del alma de ambos y que aún resuena cargado de emoción hasta hoy. |
| 62.5 | A black card with gold ornaments. | La leyenda de la sacerdotisa azul |
| 67.5 | The card again, with another word. | Fin |

### Video 3
| Time | Picture | Printed text (es) |
|---|---|---|
| 2.5 | A ring of fire and a slash of light burst over the table. | |
| 5 | A young man with short fair hair, in black and red, faces the card of a skeleton with a sword. | Un joven de rojo que busca el poder ardorosamente. |
| 10 | A knight in full red armor, with sword and shield, strikes the skeleton's card away. | Un veterano y robusto caballero rojo. |
| 17.5 | The young man and the knight, side by side. | El joven pule su técnica bajo las instrucciones del caballero. |
| 22.5 | A town of brick paths, with a red shop and a blue smithy. | En un país dominado por la fuerza, donde se reúnen los más diversos luchadores, |
| 27.5 | Among the bricks, the young man beside a man in a long black and red cloak. | el joven está a merced de un destino que le impide convertirse en la sacerdotisa roja. |
| 35 | Above the town stands a round red arena. | Un torneo donde los participantes deben mostrar su poder. |
| 40 | On sandy ground, the young man and the red knight close in on a dark monster from both sides; it vanishes. The sailor and the girl with turquoise hair watch. | |
| 45 | The young man is left alone. His card is replaced by another: a figure in a black veil and a red and black dress. | Gracias a su habilidad en el combate, el joven es reconocido como la sacerdotisa roja. |
| 55 | The girl with turquoise hair, alone on the table. | En su pecho tiene grabada la determinación de ser sacerdotisa. |
| 62.5 | A black card with gold ornaments. | La leyenda de la sacerdotisa roja |
| 65 | The card again, with another word. | Fin |

### Video 4
| Time | Picture | Printed text (es) |
|---|---|---|
| 2.5 | A black silhouette in a long cape lights up: a girl with long white hair and a black bow, dressed in white. | Una noble y altiva sacerdotisa blanca. |
| 10 | Beside her, a dark-skinned figure with short black hair, in the same white uniform. | Una noble, pero chapucera, sirvienta blanca. |
| 15 | White paving, trees and a water channel. The two stand on either side of it. | Entre continuas peleas, sirven con orgullo a su ciudad. |
| 22.5 | Dark forest and meadows. | Cumplen a rajatabla el mandato recibido de su pueblo. |
| 30 | Next to the white-haired girl, a black silhouette in a wide robe. | Sin embargo, bajo la blancura de esa ciudad se esconde una oscura trama. |
| 35 | The silhouette lights up: a woman in white robes, with the same pale hair. | |
| 40 | A dark hall lined with ornate pillars that bear a skull. | Con todo, su amistad logró sobreponerse a esa verdad maldita. |
| 45 | The two in white, facing the girl with turquoise hair and the sailor. | |
| 47.5 | The two white cards lie fallen across each other. Their clothes have turned red and the edges of the cards are burning. Cards of people in white surround them. | Pero sus atuendos blancos se tiñen del rojo de sus sangres. |
| 55 | The sailor and the girl with turquoise hair. | ¿Muestra este sacrificio el cruel destino que carga una sacerdotisa? |
| 62.5 | A black card with gold ornaments. | La leyenda de la sacerdotisa blanca |
| 65 | The card again, with another word. | Fin |

### Video 5
| Time | Picture | Printed text (es) |
|---|---|---|
| 2.5 | A silhouette with a raised hand lights up: a person with dark, swept-back hair, in a long black coat. | Un sirviente negro que, por más brusco que parezca, siempre piensa en la sacerdotisa. |
| 7.5 | Beside them, a girl with grey hair, also in a black coat. | Una sacerdotisa negra desafortunada, pero llena de amor. |
| 12.5 | Tall dry grass, and in the middle a blue and violet flower. The girl's card lies next to it. | La pareja oculta un secreto con el poder de una flor misteriosa. |
| 22.5 | The grass cards scatter; the girl is left alone. | A su vez, acarrean angustiados la misión de proteger tanto la isla como la vida que crece en el interior de ella. |
| 27.5 | In the grass, three monsters in a row face the servant, the sailor and the girl with turquoise hair. | |
| 30 | The three monsters are gone. A slash of light cuts down a huge dark serpent. | La sacerdotisa, a punto de dar a luz, se juega la vida para proteger a su pueblo expectante. |
| 37.5 | Villagers in black around the couple. A golden card falls among them: a baby wrapped in white cloth. | |
| 40 | The girl's card turns into a black card with a coffin. | Pero justo al poner nombre a su bebé recién nacida, la sacerdotisa da su último aliento... |
| 45 | The land falls away card by card and the sea takes its place. The ship on the back of the sea creature sails on. | Y reza por la felicidad del sirviente y todos los demás tras el hundimiento de la isla. |
| 55 | The sailor and the girl with turquoise hair. | El amor y el deber. El corazón se ve sacudido por ese absurdo equilibrio. |
| 62.5 | A black card with gold ornaments. | La leyenda de la sacerdotisa negra |
| 65 | The card again, with another word. | Fin |

### Video 6
| Time | Picture | Printed text (es) |
|---|---|---|
| 5 | At sea, a monster with long tentacles rises before the sailor and the girl with turquoise hair. | Un monstruo aciago que ataca la aldea natal. |
| 12.5 | A sailing ship arrives, and with it several villagers and a man in dark clothes carrying a large sack. | Unos refuerzos inesperados llevan a los dos guardianes hacia la victoria. |
| 20 | A text card, alone. The table turns grey around it. | Se desvela por fin la verdad que los aldeanos escondieron todo este tiempo. |
| 27.5 | The girl, in color, between four villagers without color who look at her. | Las afrentas de los aldeanos que tiranizaron a la joven. |
| 32.5 | Beside her, also without color, the man with the sack. | Las miradas de desprecio de su padre. |
| 42.5 | The same girl as a small child, in a white hood. Color returns to the table. | Todas estas actitudes iban dirigidas a proteger a la joven sacerdotisa... |
| 50 | Among flowers, under falling petals, father and daughter together, both in color. | No fueron más que mentiras piadosas de unos torpes aldeanos. |
| 55 | They stay side by side. | La joven llora en el pecho de su padre. Una voz cristalina que resuena por toda la aldea despeja el final... |
| 62.5 | A black card with gold ornaments. | La historia de la Aldea del fin |
| 65 | The card again, with another word. | Fin |

### Video 7
| Time | Picture | Printed text (es) |
|---|---|---|
| 2.5 | A world without color: black ground, a grey temple. | Un extenso mundo del alma teñido de negro. |
| 10 | The ground breaks up into blocks. White handwriting flickers on it in many languages: Fear, Asco, Ho paura. | Un mundo que soporta graves heridas debido a las muchas preocupaciones que alberga el corazón de una joven. |
| 15 | The girl as a child, in color, between her father and a woman in a cape, both grey. | La angustia de no poder cumplir su misión de sacerdotisa para la que nació. |
| 20 | The girl with turquoise hair, alone. | La pérdida sufrida por la opresión de sus queridos. |
| 25 | The sailor beside her, and their ship behind them in grey. | El deseo nacido en su corazón herido al culminar su viaje con un joven. |
| 32.5 | Around the two the handwriting returns: Be with me. | Cuanto cumplió fue un amor continuamente reprimido. |
| 37.5 | Light floods the dark tiles. A glowing blue butterfly flies past the two, and towns and forests turn bright. | El mundo del corazón, despejadas sus oscuras nubes, recupera su bella apariencia. |
| 47.5 | The plush creature with red horns, its eyes now lit red, held by a figure with long white hair. | Pero su mundo del alma vuelve a caer de nuevo en la oscuridad debido a los propósitos de su espíritu amigo. |
| 57.5 | The black silhouette of a tower of crooked buildings piled on each other, with windmills. | |

### Pictures split over the map

Two pictures are split over many map cards; each gets one description when its
map appears, and a short label on every card. Sources: `re/maiden/land/mosaic_ex.png`, `mosaic_last.png`.

- `ca-02_img_card_ex-01` (36 cards, 6 by 6): A pale monster rises from a dark sea. Its long, smooth head has eight red
  eyes in two rows and a feathered black and red spike on top; a violet tongue hangs from its mouth. Scaled tentacles with
  red tips coil around it on every side. At its left side is a second head, like a bird of prey with red eyes. Its feet end
  in long black and red claws.
- `ca-02_img_card_last-01` (49 cards, 7 by 7): Against a starry sky towers a huge grey figure with burning horns, white
  flowers over its eyes, and blue lips around rows of pointed teeth. A skull with three golden eyes sits on its chest, and
  its body rests on thick tentacles. Smaller creatures hang in front of it: a pale long-haired woman in white holding a
  sword, a blue octopus with a golden eye, a skeleton in red and black rags with several arms, and a black feathered beast
  with a green tongue.

## Beasts of Burden

Videos: source `re/beasts/movie/*-es.png`, one frame every 2.5 s; same caution about times and text as for Isle.

### Video 1
| Time | Picture | Printed text (es) |
|---|---|---|
| 2.5 | White light fades into a desert: dunes, a cactus, quicksand with bones in it. | Presented by SQUARE ENIX. Developed by Alim |
| 10 | A stairway leads down into the dark. In a cave village stands a girl with wild pale hair and a great sword, villagers around her. | La guardiana habitaba en una aldea en los confines de las tierras. |
| 20 | Cards of villagers and monsters fall on top of each other, a green slime among them. A slash of light crosses them. | Los monstruos acabaron con la tranquilidad de sus días. |
| 25 | A young man with short white hair, dressed in black. | En medio del caos, aparece un misterioso joven. |
| 30 | The girl, surrounded by her villagers. One after another their cards turn into black cards with a coffin. | La chica se hallaba sumida en la desesperación tras quedarse sin aquello que debía proteger. |
| 35 | The young man's card comes to her side. Together they leave the cave. | El chico toma su mano y la conduce hacia la superficie. |
| 47.5 | Desert again, card after card of dunes. | ¿Qué encontrará al avanzar, la luz de la esperanza o la oscuridad de la desesperación? |
| 52.5 | The girl and the young man, side by side. | Aquí comienza su aventura tras escapar de las tinieblas. |
| 60 | A black card with gold ornaments. | Próximo episodio: "El mundo exterior" |

### Video 2
| Time | Picture | Printed text (es) |
|---|---|---|
| 2.5 | Rows of face-down cards. They turn over: a desert, and in it the mouth of a cave. |  |
| 10 | The girl comes out, the young man behind her. | La primera vez que vio la luz de la superficie |
| 15 | The dunes turn into reddish scrubland. | llegó hasta una ciudad corroída por la venganza. |
| 22.5 | A town of brick paths, with chimneys. | El acero y los ancianos dominaban la ciudad. |
| 27.5 | A hall with red carpet, figures in black robes along its sides. The girl's card spins. | Los ancianos le proporcionaron un arma a la chica. |
| 30 | By candlelight, the card of a wolflike beast. Other cards gather around it: the same beasts, now as pictures on battle cards. | Podía usar su poder a discreción contra esos despreciables monstruos. |
| 37.5 | In a cave the girl, now in a white coat, cuts the card of a dark figure in two. | Con este poder, la chica consiguió derrotar a los monstruos, |
| 42.5 | The red hall. An arc of light sweeps from the young man to a robed elder, whose card burns away. | y el chico cumplió su venganza contra los ancianos. |
| 47.5 | At the edge of the town waits a small ship with a black sail. The two come to it. | Y así, los dos jóvenes sin rumbo... |
| 52.5 | Desert and rocks rush past. | prometieron encontrar un cielo en donde brillaran las estrellas. |
| 60 | A black card with gold ornaments. | Próximo episodio: "Comienza el viaje" |

### Video 3
| Time | Picture | Printed text (es) |
|---|---|---|
| 2.5 | Dunes. The young man, the girl in the white coat and their ship with the black sail. | Un chico y una chica desamparados en el desierto. |
| 12.5 | A young man in a grey hooded cloak and a scholar's cap with leaves on it joins them. His card topples over. | Este joven resulta ser todo un estudioso de los monstruos. |
| 17.5 | A camp on red scrubland, with tents. A man in a top hat carries a sack; beside him a girl with two horns, dressed in black. | En el desierto se encuentran a una compañía circense. |
| 25 | The horned girl and the girl in the white coat, next to each other. | Al intentar ayudar a esta compañía, |
| 32.5 | Between dark brick walls a giant serpent faces the young man and the girl. Two slashes of light cross over it. | nace una curiosa deuda de solidaridad entre ambos. |
| 40 | The man in the top hat and the horned girl. Her card leaves his side. | La domadora pide unirse a ellos en su viaje, |
| 47.5 | The scholar beside a black silhouette in a long robe. The silhouette goes up in flames. | y el joven le responde que buscará su pasado. |
| 55 | Over the dunes the four gather, one after another. | Así, todos ellos terminan viajando juntos. |
| 65 | A black card with gold ornaments. | Próximo episodio: "La ciudad en llamas" |

### Video 4
| Time | Picture | Printed text (es) |
|---|---|---|
| 2.5 | The four travelers where the dunes end and the ground glows red. | Al grupo de viajeros les esperaba... |
| 10 | A town of brick paths behind wooden fences, fire on one side. | una ciudad construida en torno a un lago en llamas. |
| 15 | A tall man with white hair in a dark buttoned coat, and a woman with a small child. | El niño hambriento y el noble enfermado a causa del veneno. |
| 20 | The four among boulders. | Había que liberarlos de su opresor, |
| 27.5 | A beast with blood-red scales. A white magic circle closes around its card and leaves a crowned crest on it. | una bestia que controlaba el fuego. |
| 32.5 | Violet haze covers the town. The cards of the villagers tilt and fall. | Sin embargo, resulta imposible eliminar el veneno de la aldea. |
| 37.5 | An old villager's card, and then nothing but the burning lake. | La verdadera causa yacía en el agua en llamas que se utilizaba en la ciudad. |
| 47.5 | Brick paths, with patches of the red water between them. | Aún hoy en día se seguía utilizando... |
| 52.5 | The man in the dark coat and the woman with the child. Violet blotches spread over their cards. | a sabiendas de que era venenosa. |
| 57.5 | Forest under snow. | En su sombrío estado de ánimo, soñaban con Nuevatierra. |
| 65 | A black card with gold ornaments. | Próximo episodio: "Doctrina de la luz" |

### Video 5
| Time | Picture | Printed text (es) |
|---|---|---|
| 2.5 | The four, the horned girl in front. Violet blotches eat through her card. | La domadora cayó enferma a causa del veneno. |
| 10 | A village of brick and sand, with pale statues and someone in white under a hood with long ears. | Huyeron a Aldea de luz. |
| 15 | More villagers in pious robes. | Sus habitantes detestaban a los monstruos con toda su alma. |
| 22.5 | The horned girl alone in the middle, the villagers all around her. | Sus particulares creencias hacían que la chica mestiza de humana y bestia fuera discriminada. |
| 30 | A marble hall with one face-down card. | Quien resultó salvar a la chica y sus camaradas fue... |
| 35 | It turns over: a young woman in white robes, her hands at her chest. | la joven fundadora de una secta religiosa. |
| 40 | In a white hall with statues the four face a ragged black figure. It is gone, and a card shows a stone slab with writing. | Guiados por las palabras de la gurú, consiguieron la litografía. |
| 47.5 | The four between carved stone walls. | Al regresar los viajeros a la aldea, allí les esperaban... |
| 55 | A card with a dark figure whirls through the village. The streets lie empty. | ...los aldeanos, que, paradójicamente, yacían sin vida. |
| 60 | A white church, alone among dark walls. |  |
| 62.5 | A black card with gold ornaments. | Próximo episodio: "El lejano barranco" |

### Video 6
| Time | Picture | Printed text (es) |
|---|---|---|
| 2.5 | Snow on every side. The girl in the white coat, and then the other three. |  |
| 7.5 | A lone house below dark mountains. An old woman in a dark fur hood. | La anciana se sentía muy sola. |
| 15 | A snow-covered path that leads away between walls. | Ansiaba el regreso de su hijo. |
| 20 | The four in the snow, mountains ahead of them. | Los habitantes de la aldea soñaban con un lejano paraíso. |
| 25 | Cliffs of ice. | Su hijo se enfrentó al barranco con ese mismo objetivo. |
| 32.5 | A wall of ice and a face-down card. It turns over: a creature made of ice shards. | No obstante, el muro era alto y frío. |
| 37.5 | Rows of graves in the snow, each a mound with a wooden marker. | Los humanos no eran capaces de superarlo. |
| 45 | The old woman's card. Blue flames climb up and consume it. | Así, este muro volvió a robarle la vida a la anciana. |
| 52.5 | Frozen cliffs. The young man, the scholar and the girl in the white coat. | El pasado de sus esperanzas, el futuro de su desesperación. |
| 57.5 | Their ship rises past the ice, hanging from a striped balloon. |  |
| 60 | A black card with gold ornaments. | Próximo episodio: "Nuevatierra" |

### Video 7
| Time | Picture | Printed text (es) |
|---|---|---|
| 2.5 | The places of the journey rush past: the cave, the burning lake, the ice. |  |
| 10 | The four arrive at a forest under snow. | Finalmente, los viajeros llegaron a Nuevatierra. |
| 15 | Mountains and white plains. | Allí les esperaban unas extensas tierras... |
| 22.5 | A village. A fat monster sits behind a counter; in front, people in servants' clothes. | y una aldea en donde los monstruos tenían a humanos como ganado. |
| 27.5 | A green slime keeps a shop. A handwritten note lies before it. | Perplejos a causa de tan singular situación, |
| 35 | The girl in the white coat among the monsters. A blade sweeps past, and the captives come to her side. | se lanzaron a ayudar a los cautivos. |
| 42.5 | A huge scaled monster faces the four. A slash of light cuts it down. |  |
| 47.5 | In its place lie black cards with glowing words: Tú y yo somos iguales. | Sin embargo, las últimas palabras del monstruo... |
| 52.5 | The glowing words pile up around the girl until all color is gone from her card. | crearon un efecto devastador en el corazón de la chica. |
| 57.5 | A black card with gold ornaments. | Próximo episodio: "Hacia el final del viaje, y..." |
