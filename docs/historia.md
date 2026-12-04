# Historia de Órbita Express

Documento de referencia del equipo para que cinemáticas, textos, niveles y menús cuenten la misma historia. Lo marcado como **(propuesta)** todavía no está decidido: si alguien lo cambia, que actualice este archivo.

## Resumen en una frase

Un repartidor novato de una pizzería galáctica recibe la ruta más peligrosa del sector y tiene que entregar todos los pedidos **calientes e intactos** cruzando planetas helados, lunas de baja gravedad y campos de asteroides.

## El origen de Órbita Express

Tras la expansión de las estaciones orbitales y las colonias de investigación del sistema exterior, los trabajadores espaciales tenían un problema serio: la comida deshidratada era insoportable y ninguna empresa se atrevía a cruzar sectores inestables para llevar comida caliente.

Así nació **Órbita Express**, una pizzería galáctica famosa por su lema:

> **"Ni el cero absoluto enfría nuestro queso."**

La empresa se apoya en hornos de fusión rápida y cajas de reparto con aislamiento térmico de alta resistencia.

## El turno de la Ruta Crítica

Durante el turno de máxima demanda, una tormenta de meteoritos deja fuera de servicio a los pilotos veteranos. Te asignan la ruta más exigente del sector. Con tu moto espacial de propulsión gravitacional, tienes que demostrar que estás a la altura del puesto con una cadena de entregas sin margen de error.

Al entregar el último pedido intacto y caliente en el destino final, aseguras la reputación de la franquicia y completas tu turno con éxito.

## Personajes

| Personaje | Quién es | Dónde aparece |
|---|---|---|
| **El repartidor** (nombre que escribe el jugador) | Novato de Órbita Express. Lo llaman de urgencia en su día libre. | Todo el juego |
| **El Jefe** | Dueño de la sucursal. Gruñón, presionado por las pérdidas: ya tuvo que regalar demasiadas pizzas por entregas tardías. Habla por mensajes al celular del repartidor. | Cinemática de salida, mensajes durante el nivel **(propuesta)** |
| **Sra. Luna** | Cliente | Nivel 1 |
| **Don Cometa** | Cliente | Nivel 1 |
| **Familia Estrella** | Cliente | Nivel 1 |
| **Capitana Eclipse** | Cliente: piloto de patrulla lunar **(propuesta)** | Nivel Luna |
| **Profesor Cráter** | Cliente: geólogo de la base **(propuesta)** | Nivel Luna |
| **Doña Nova** | Cliente: la dueña de la última cúpula, la más lejana **(propuesta)** | Nivel Luna |

## Cómo se cuenta la historia en el juego

| Momento | Escena | Qué cuenta |
|---|---|---|
| 1. Intro | `CimaMontana` | El repartidor descansa en la cima de una montaña nevada. Lo llaman por la emergencia y se lanza del risco para llegar rápido al trabajo. |
| 2. Menú | `MenuPrincipal` | El jugador escribe su nombre: es su **credencial de repartidor**. |
| 3. Salida | `PruebaEntregas` (cinemática) | Llega a la pizzería. El Jefe le escribe: *"¡Apúrate, que la pizza se enfría y no podemos regalar más pizzas!"*. Recoge los pedidos, se sube a la moto y despega. |
| 4. Juego | `Nivel1` → `NivelCamino` → `NivelLuna` → `NivelEspacio` | La ruta crítica por cuatro niveles (ver *Orden de los niveles*). |
| 5. Fin de cada nivel | Pantalla de fin de nivel | Estrellas, puntos y un mensaje del Jefe según el resultado. Enter pasa al nivel siguiente, R repite y Esc vuelve al menú. |
| 6. Cierre del turno | Pantalla de fin del último nivel | Resumen con los puntos totales y las estrellas promedio de la ruta completa. |

## Orden de los niveles

| # | Escena | Nombre en pantalla | Tipo | Mundo |
|---|---|---|---|---|
| 1 | `Nivel1` | Planeta helado | Entregas (3 clientes) | Planetas helados |
| 2 | `NivelCamino` | Camino de la montaña | Recorrido con meta, tiempo y celdas de energía | Planetas helados |
| 3 | `NivelLuna` | Luna Quesito | Entregas (3 clientes) con rampas, cráteres y rocas | Lunas de baja gravedad |
| 4 | `NivelEspacio` | Campo de asteroides | Recorrido con meta, tiempo y celdas de energía | Campos de asteroides |

El orden sigue la historia (de la colonia helada hacia el vacío) y la dificultad va subiendo. Está en `Assets/Resources/ConfiguracionJuego.asset`, en la lista **Niveles**: para cambiarlo basta reordenar esa lista (y que las escenas estén en Build Profiles). Al ganar un nivel, el juego pasa al siguiente en esa lista; el último cierra el turno.

## Mundos y mecánicas

Cada mundo de la historia tiene una mecánica que lo justifica:

| Mundo | Historia | Mecánica |
|---|---|---|
| **Planetas helados** | Antiguas bases científicas cubiertas de hielo. La sucursal de Órbita Express está en una de ellas. | Poca fricción: los giros bruscos hacen derrapar la moto y golpear la caja (Physic Material con poca fricción). |
| **Lunas de baja gravedad** | Satélites rocosos llenos de cráteres y rampas. | Cada rampa lanza la moto por los aires y hay que controlar la inclinación para aterrizar sin dañar la pizza (gravedad variable). |
| **Campos de asteroides** | Tramos de vacío entre planetas. | El tiempo corre y el frío del espacio enfría el pedido más rápido si pierdes impulso esquivando rocas. |

### Nivel Luna: Luna Quesito **(propuesta)**

Escena `NivelLuna` (independiente; el orden de niveles lo define el equipo). Luna rocosa de gravedad baja (0,37 g) con rampas, cráteres y cúpulas. El Jefe avisa por mensaje: *"¡Gravedad baja! En el aire, W y S inclinan la moto. Aterriza plano o la pizza se arruina"*.

- En el aire, **W** baja el morro y **S** lo sube.
- Al aterrizar, el daño a la caja depende de la inclinación y de la velocidad de impacto; un aterrizaje plano y suave da *"¡Aterrizaje perfecto!"*.
- Clientes en orden: Capitana Eclipse, Profesor Cráter y Doña Nova.

## Reglas del mundo (para que todo sea coherente)

- **La pizza se enfría con el tiempo** (temperatura) y **se daña con los golpes** (estado de la caja). Un pedido frío o golpeado se entrega igual, pero con menos estrellas y menos propina.
- **Las entregas se hacen a pie**: el repartidor se baja de la moto para entregar.
- **La moto flota**: no tiene ruedas, usa propulsión gravitacional.

## Tono

Humor ligero, estilo caricatura. La presión es cómica (el Jefe gruñón, el queso que "no se enfría"), no dramática.

## Ideas pendientes **(propuesta)**

- Nombre del planeta helado donde está la pizzería.
- Efectos de sonido que faltan: motor de la moto, pasos, interfaz, recoger y entregar con sonido propio. Hoy suenan la música, el viento, los golpes, el aviso de mensaje y la fanfarria final, con los clips que ya estaban en el proyecto.
- Frases cortas de cada cliente al recibir el pedido.
- Mostrar el lema en el menú, debajo del título.
