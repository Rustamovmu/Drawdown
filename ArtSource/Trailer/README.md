# The trailer

Everything in it is the game itself, filmed in Unity. Nothing is drawn over it but the words.

| File | What it does |
|---|---|
| `film/Film.cs.txt` | The cameraman: a test that plays a scene slowly, mixes several pictures into one for the blur, and keeps the sound |
| `film/takes_*.txt` | The scenes, one method for each. They go inside the class in `Film.cs` |
| `film/FilmMix.shader` | Adds the pictures up |
| `film/words.txt` | The words on the screen: name, size, rows |
| `sounds.py` | Run in Blender's Python: makes the game's sounds readable for `mix.py` |
| `trailer.py` | The cutting list. 80 beats a minute, so a bar is three seconds |
| `cut.py` | Puts the pictures together: `cut.py <film> <out> <lane> <lanes>` |
| `mix.py` | Music, sounds and the sound of the scenes: `mix.py <film> <sounds> <out.wav>` |
| `encode.py` | Run in Blender: makes the MP4 |
| `cover.py` | Cover, banner and pictures for the page on itch.io |

To film again, put `Film.cs` with the scenes and the shader into a copy of the project, never into the project itself.
