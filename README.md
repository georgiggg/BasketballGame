# And1 Hoops

A low-poly 1v1 street basketball game made in Unity for CS 4361 (Computer Graphics), Team 16.
Play a CPU opponent on six courts, or in Multiverse mode where the match jumps between worlds. First to 11 wins.

## Courts
| Court | What's special |
|---|---|
| Midnight Blacktop | Neon-lit night street court. Press V for wet asphalt with reflections. |
| Rooftop Sunset | City skyline at dusk. |
| Sunset Beach | Oceanfront at golden hour. |
| Space Tower | A floating tower among planets and moons. Low gravity: higher jumps, floaty shots. |
| Underwater | Sea floor with kelp, fish, light rays and caustics. Slower, floaty, bubble trails. |
| Frozen Lake | Ice rink under the northern lights. Very slippery. |
| Multiverse | Warps to the next world every 2 points (normal and weird worlds take turns). First to 22. |

Every basket gets a slow-motion close-up of the net and then of the scorer, wearing a random team member's face.

## Play it (no Unity needed)
1. Go to the [Releases](https://github.com/georgiggg/BasketballGame/releases) page and download `And1Hoops-Windows.zip`.
2. Unzip it and run `And1 Hoops.exe`. Alt+Enter switches between fullscreen and windowed.

## Controls
| Key | Action |
|---|---|
| W A S D | Move |
| Shift (left or right) | Sprint |
| Space | Jump / block |
| Left mouse or J | Shoot (hold, let go when the bar is in the green) |
| Shift + shoot near the rim | Dunk |
| R | Steal |
| Q / E | Crossover left / right |
| C | Stepback |
| Esc | Pause (the controls are also listed there) |
| V | Toggle dry / wet asphalt on Midnight Blacktop |

Rules: inside the arc = 1 point, behind the arc = 2. After a make the other player gets the ball at the top of the key. After a steal or a rebound you have to take the ball back behind the arc before you can score. 12 second shot clock.

## Open the project
1. Install Git for Windows and Unity Hub.
2. In Unity Hub install editor version **6000.3.28f1** (with Windows Build Support). Use exactly this version.
3. `git clone https://github.com/georgiggg/BasketballGame.git`
4. Unity Hub > Add > Add project from disk > pick the cloned folder. The first open takes a while.
5. Open `Assets/Scenes/DemoMenu.unity`, set the Game view to 16:9 and press Play. Choose **Play**, select a court, and choose **Start match**.

## What's where
- `Assets/Scripts` - all gameplay code (one script per job: `PlayerMovement`, `PlayerShooting`, `BallController`, `Hoop`, `GameManager`, `OpponentAI`, `MenuManager`, `ScoreCamera`, `MultiverseWarp`, `CourtPresentation`, ...)
- `Assets/Shaders` - `ToonLit.shader` (cel shading, banded streetlights, rim light, outlines, light cookies), the skyboxes (`NightSkybox`, `SpaceSkybox`, `UnderwaterSkybox`, `AuroraSkybox`), `LightShaft.shader` (underwater light rays) and `WarpTunnel.shader` (the multiverse transition)
- `Assets/Scenes` - `DemoMenu` (start here), `Court` (the match itself), and one scene per court that loads `Court` and dresses it up
- `Assets/Editor` - tools: "Basketball Demo/Generate court scenes" (rebuilds Rooftop + Beach and the menu previews) and "Basketball Demo/Make court textures"
- `Assets/Prefabs` - player, ball, hoop, streetlight, neon sign, scoreboard and environment props
- `Assets/Animations` - the player animations and the Animator Controller
- `Assets/VFX` - basket confetti, shot trail, bubbles and snow
- `Assets/Audio` - sounds
- `Assets/Settings` - URP and post-processing settings

## Working on it
- `git pull` before you start.
- Make a branch for your change, push it and open a pull request.
- Only one person edits `Court.unity` at a time (scene files don't merge). Put new things in prefabs when you can.
- Always commit the `.meta` files that go with new assets.

## Credits
- Buildings and cars: [City Kit (Commercial)](https://kenney.nl/assets/city-kit-commercial) and [Car Kit](https://kenney.nl/assets/car-kit) by Kenney, CC0.
- Sounds: [Impact Sounds](https://kenney.nl/assets/impact-sounds) and [Interface Sounds](https://kenney.nl/assets/interface-sounds) by Kenney, CC0.
- Everything else (courts, court textures, players, hoop, props, planets, shaders, all other sounds) was made by the team.
