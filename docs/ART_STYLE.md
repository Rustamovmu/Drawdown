# Drawdown art style

**In one line:** a real, tired lake town in the last light of an autumn evening, an hour after the rain stopped.

## Rules

1. **Build it like it was really built.** Walls are boards, roofs are shingles, chimneys are bricks. If a carpenter could not explain a part, it goes.
2. **Nothing is perfectly straight.** Ridges sag, posts lean, boards slip. Small amounts, always in the direction gravity would pull.
3. **Every building tells one story.** You should be able to guess who lives there from the outside.
4. **Wear has a cause.** Dirt climbs from the ground, rust runs down from metal, paint fails where water sits. No random scratches.
5. **Silhouette first.** Each building must be recognisable as a black shape in fog.
6. **No copy-paste.** Two of the same building never stand in view together without different colours, props and damage.
7. **Few colours.** Only the palette below. Saturated colour is saved for things that matter.
8. **Light is a clue.** Amber means people. Green means Old Pell. Red and blue neon belongs to Main Street and the fair, and nowhere else. Nothing else glows.

## Real surfaces

Since 24 December 2026 the town is no longer painted. Every surface is a photo scan of the real thing.

- **Every piece knows what it is made of.** `kit.py` gives each board, shingle and brick a material (wood, bare wood, shingle, brick, rock, concrete, enamel, rust, cloth, soil or plain) and lays its grain along the longest side. The number travels in the vertex alpha, and the painted colour in the vertex colour still says what paint it wore. A new part needs `with m.made_of(BRICKS):` around it if the colour does not already say so.
- **The ground is scanned too.** `Ground.shader` mixes two scans, lays each one twice at different angles so the eye never finds the repeat, and puts puddles in the hollows and leaves along the kerbs. `Earth()` in `GreyboxStreetBuilder.cs` says which scans a kind of ground uses.
- **The sky is a photograph** of a real evening. `Sky.shader` melts it into the mist near the ground and puts it out as Low Town comes. The sun in the game stands where the sun in the photo stands, so shadows, puddles and sky agree.
- **What shines mirrors the sky that stands there.** `ArtSource/Materials/mirrored_sky.py` makes it from the same photos, with the numbers of `Sky.shader`. Turn or brighten the sky, and this has to run again. `SkyTests` notices.
- **Glass has a smoothness of 0.97, never 0.95.** Whatever shines mirrors one of several copies of the sky, and only the first is sharp. 0.95 lies exactly half way between the first two, so each machine decides for itself: clear on a Mac, misted over on a phone.
- **Pack the photos again** with `ArtSource/Materials/make_surfaces.py` and `make_ground.py`. The downloads themselves are not in the repository.
- **Keep it affordable.** Drawdown > Measure frame cost prints what a frame costs. At 1920 x 1080 on an M3 Pro the street took 7 ms before the forest. The limit is 16.

## The country

`Land.cs` is the only place that knows the shape of the ground. Ground, forest, buildings, poles and (later) cars all ask it, so they cannot disagree. To move a house, change its line in `Land.Plots` and rebuild the street.

- **Forest.** Real scanned plants from Poly Haven, made light in `ArtSource/Blender/forest.py`: up to 12,700 triangles close by, a fifth of that from 22 m, and one of eight pictures from 60 m. Nothing is stored in the scene; `Forest.cs` works out every place from the land and a few fixed numbers.
- **Eyes get used to the dark.** Two and a half seconds under trees, and there is twice as much light to see by and less mist. Nobody can aim at what they cannot see. `TwoSkies.cs`
- **Low sun, deep shade.** Trees are dark olive with orange edges. The forest floor is needles and ferns, open ground is tired yellow grass.
- **Buildings are hollow.** `country.py` has a `House` with a real wall thickness, openings and rooms. A lit window is a room with a lamp in it, not a yellow square. Doors that can be entered stand open.
- **Nothing shines through a corner.** Where a room is only one skin thick, as under the dam, every wall, floor and ceiling runs on 6 cm behind its neighbour. Two that end on the same line let the sky through as small bright dots.
- **People leave traces.** Every room gets at least one thing somebody put down a minute ago: a cup, a letter, an open till.
- **Nothing real.** No existing brand, chain or place on any sign.
- **Budget.** 16 ms a frame at 1920 x 1080 on an M3 Pro, measured with Drawdown > Measure frame cost. Main Street and deep forest are the hardest places.
- **Trees nobody sees are not drawn,** and from 17 m the shadow of a tree is thrown by its picture and not by its twigs. `ForestSpeedTests` counts the triangles.

## Sound

- **Real recordings.** Steps, wind, owls and doors are recorded, not made up. `ArtSource/Sound/country_sounds.py` cuts them: ten takes for each kind of ground, six walking and four running.
- **The music knows what is happening.** `Score.cs` runs five parts side by side and only changes how loud each is: the theme at the start, piano on a walk, bass when it is near, drums only when it hunts her. Every part is exactly 32 bars (96 s at 80 beats a minute), so they never drift apart.
- **Silence is a warning.** Crickets stop when something loud passes, and when the Lamplighter is near. The player learns this without being told.
- **Walls are heard.** Inside a room the wind is dull and low. A roof without walls is not a room.

## Palette

| Use | Colours |
|---|---|
| Painted wood | bone `#CFC4AC`, lake blue `#6E8590`, mustard `#B98A35`, sage `#7F8A6B` |
| Roofs and rust | oxide `#7A3B2A`, tar `#3A3634`, rust `#9A5630` |
| Bare materials | wet wood `#5A4636`, dry wood `#8C7558`, stone `#77736A`, mud `#4A3D32` |
| Accents | buoy red `#B5402E`, enamel white `#E4DECF` |
| Light | amber `#FFB45C`, Old Pell green `#73FFB8` |

## Who lives where

- **Wren's house:** the dam keeper's. A salvaged lake-depth gauge stands by the porch and shows how far the water has dropped.
- **Ada's house:** Ada left Old Pell last and carried away what she could: a chapel window, odd house windows, and enough front doors to build a fence.
- **The Farrows' house:** a diver's place. Wetsuits drip off the back stairs, a brass helmet minds the door, and there is a lookout on the roof.
- **Bosun:** the Farrows' dog. One good ear, a cork float on his collar in case he falls in, and the front half of a dinghy to sleep in. He barks at the road until he hears himself on tape.
- **Town archive:** Gus's family keeps the town's papers, and the papers are winning. The porch is full to the glass.
- **Empty house:** bought by the Tri-Valley Water Authority, boarded up and left to fall down.
- **Radio station:** the old ferry ticket office. The ticket windows are nailed shut, and the waiting room is Odell's studio.
- **Bait shop:** business was good when there was a lake. Buoys hang on the wall and the sign is homemade.
- **Jetty:** built for deep water. As the lake went down, somebody kept tying on another ladder. Pale rings on the posts mark each month.
- **Rowboat:** the *Patience*, tied up properly by somebody who expected the lake to be there in the morning.
- **Streetlamps:** steel lamps bolted onto old timber power poles, because the town never paid for proper ones.

## Wren

A real person among painted houses, so she is painted a little too: her textures are softened and pulled towards the palette. She wears the mustard shirt with the buoy red stripe, worn jeans and red shoes, so she can be found in fog from the far end of the street.

- **Her body and her walk** come from Microsoft Rocketbox, where the motions were recorded from real people. The crouch comes from Quaternius. `people.py` prepares both.
- **Speed follows the recording.** She walks at 1.7 m/s, runs at 5 and sneaks at 1, because those are the speeds her feet really move at. If a speed changes in `MovementSettings`, change the matching clip speed in `WrenSetup`, or her shoes will skate.
- **Steps backwards** are recorded too, from 100STYLE (CC BY 4.0). `steps.py` cuts them out, straightens them and gives them her bones. With a gun up her hips turn as far as hips do, her feet step the rest of the way, and her waist turns back to what she aims at.
- **On top of the recording** she plants each shoe on whatever is under it, holds the recorder by its handle, looks towards sounds, and blinks. Her ponytail and satchel swing. All of that is in `WrenBody.cs`.
- **The satchel** is ours: canvas, leather straps, and a rolled map that is too long for it.

### Running, fighting, being hurt

She is fifteen and nobody ever taught her to fight. She can do it, and it always costs her something.

- **What the game counts is what one sees.** `PlayerMotor` and `Fists` own the time of every jump, roll and blow, and the animator only reads how far through it she is. A fist is out in the picture in the moment it lands. If a clip in `Fighting.fbx` or `Climbing.fbx` changes, change `FistIsOut` in `WrenBody.cs` with it.
- **Fists push, they do not kill.** Two punches and a hook, and a kick that sends something back two metres. That is time to run, not a victory.
- **No bar and no numbers for her health.** Hurt once she limps a little, hurt twice she limps badly and cannot jump, and the edge of the picture turns dark red and beats. A roll of white tape binds it up, and she has to hold still for it.
- **She gets out of breath.** After a long sprint everybody near hears her panting. Hiding begins before one is exhausted.
- **Whatever takes hold of her can be kicked off,** the first two times. The third time it keeps her.
- **Never gory.** Mud and water splash where something is hit. There is no blood on anybody.
- **The keys are written on the pause screen** (`KeyList.cs`), in the same hand as everything else. A new key goes there on the day it is made.

## The people of Pell Lake

Seventeen neighbours, each with one place in the evening and two or three things to say (`FolkSetup.cs`). They are scanned people from Microsoft Rocketbox, moved by recordings of real people.

- **Everybody is doing something.** Nobody waits for the player. They talk to each other, walk the pavement, sit over a coffee. Wren walks in on it.
- **They look up.** Within seven metres a head turns towards her, never further round than a neck can go. Once per visit they say one line.
- **What they say is the map and the warning.** Every line is about the water, a place or a monster, and none explains the game. Capitals, short, in the same hand as the rest of the screen.
- **They are afraid of the right things.** A shot or worse sends them running to a door. A dog does not.
- **Nobody is ever run over or shot.** They jump out of the way of cars, and cars pass through where they stood.
- **They belong to 1987 and to Pell Lake.** In Low Town only their empty clothes are left.
- **Thin hair is covered, not cut.** `_Frays` in `Lifelike.shader` lets each strand cover part of a pixel; a hard edge turns combed-over hair into patches.

## Cars and bicycles

No real makes: the saloon, the estate, the sheriff's cruiser, the Delver pickup and Wren's bicycle are modelled in `vehicles.py` after the long, boxy American cars of the early 1980s.

- **Used, not showroom.** Mud along the sills, rain standing on the bonnet, a crack of dark round every door.
- **A car is loud.** The Lamplighter hears an engine from far away. A bicycle is slower and close to silent, and that is the choice.
- **Wren really drives.** Both hands are on the rim and turn with it, her feet are on the pedals, and the recorder rides beside her and still works.
- **Each road has its own grip.** Asphalt holds, wet grass and mud slide.
- **Everything stands on its shade.** `GroundShade.cs` puts a soft dark patch under cars and people; without it they float in the evening light.

## Weapons

Somebody in Pell Lake always owned a rifle. Now the rack is there and most of the people who would use it are afraid of the noise.

- **They lie where somebody left them.** Holt's rifle on its rack, his hatchet in the firewood, a pistol on the sheriff's desk, a shotgun behind the counter of the filling station, a bat in the diner, a fish knife on two kitchen tables, and a few on the ground where somebody was running. Boxes of rounds stand in other people's kitchens. `WeaponSetup.Leave` says where.
- **Every shot is a dinner bell.** A gun can end something, but everybody within a hundred and fifty metres hears it and comes to where it was, and the tape hears it too. There are few rounds, and none of them comes back.
- **One press is enough.** She raises the gun, shoots, and keeps it up two seconds for the next shot. If she runs, it comes down at once. Aiming first is steadier, but nobody has to, least of all with a thumb.
- **One touch is one press,** for every button, however many fingers are on the glass. A second finger on a button that is held changes nothing, a tap that is over before the next picture still counts, and nothing goes on by itself. Only whoever fights to get free is heard with every finger.
- **The knife makes no sound** and wants her close: from behind, while the thing stands still.
- **A blow finds what is closest.** With a bat, a hatchet or a knife as with her fists: whatever stands within two metres, and not more than sixty-five degrees beside where she looks.
- **The sight turns red when a shot would hit,** up to thirty metres away. Further off she has to see for herself.
- **She never points one at a person or a dog.** If somebody stands in the line she lowers it, and a pellet that would hit them goes past.
- **Her hands are really on it.** Every weapon has a grip and a support, `WeaponPose.cs` says where it is held, and her arms, her chest and her head follow. While she aims her hips turn with her steps and her waist turns back.
- **The recorder hangs from her belt** as long as both hands are full. She cannot record and shoot at once.
- **Dark steel, old wood, no gold and no numbers.** What is left in the gun is a row of drawn cartridges.
- **Something that lies about glints now and then,** a small amber light, because amber is what belongs to people.

From the first evening on Wren has a pistol (Odell lent it to her) and a knife. When she does not hold them, the pistol sits in the back of her waistband and the knife at her left hip. Everything else has to be found. It glints from 30 m.

## Under the thumbs

What people know from the shooters on their phones is right, so it is done their way: a stick that never moves, a large button to strike, few others, and big arrows to drive. Only the drawing is ours.

- **The stick stays where it is.** Whatever lands in its corner is for the stick, everywhere else looks round. Inside the ring she walks, past it she runs. Slid up to the running figure and left there for a moment, she runs on until the stick is touched again.
- **As few buttons as there can be.** On foot there are nine at most without something to use, with a gun six or seven. A button that would do nothing is not there. Before a new one is added, one that is there has to learn it.
- **One button, several things.** The large one gives a left, a right and then a kick. The one for the recorder puts it down with a tap and throws it after a long press, and shows which of the two it will be. An empty gun loads itself, and LOAD comes only when it is half empty.
- **A thumb is helped to aim.** What is less than five degrees and an arm's length beside the sight draws it there: at once when she shoots, gently while she only aims, and then it goes along with what moves. A thumb that moves away is always stronger, and SETTINGS can turn it off. Whoever plays with a mouse has no such help.
- **The help knows no more than she does.** It never goes to a person, nor through a wall, nor to anything that is not known yet for what it is: the Echo as long as it could still be somebody, the Tenant in the dark. The red of the sight keeps the same secrets.
- **Rounds and bandages are taken in passing.** A weapon she has to want.
- **How far it is stands under her goal,** not at the ring. The ring is often at the end of the road, just where the words of the others stand.
- **Pictures are buttons.** The small map opens the large one, the weapon in the corner is touched for the next weapon, the tape for the next tape.
- **Whatever she drives has the same four arrows,** left and right for the left thumb, forwards and backwards for the other. The player asked for it that way round. A thumb may slide from one to its partner. On a bicycle and in the boat pushing further up means all her strength, as it does on foot. Rowing with all her strength is loud, so it never happens by itself.
- **The camera comes round behind whatever she sits in, at once,** and stays so far back that all of it is in the picture (8.8 m for a car, 5.6 m for the boat). Seen from the front, right would be left. Whoever looks round themselves keeps their view.
- **Every button can be moved.** SETTINGS, MOVE THE BUTTONS: drag one where the thumb likes it, make it larger or smaller, make it fainter, or put everything back. The words beside a button go to the side that has room.
- **Getting out while it rolls** slows it down first. Touching an arrow means she has thought better of it.
- **Nothing narrower than nine millimetres on a phone,** and nothing on anything else, on a long phone, a wide screen and a tablet. `FingersTests` measures it.

`FingerPlan.cs` says which buttons there are and where. Keys and gamepads do what they always did; only the camera behind whatever she sits in is the same for everybody.

## Coins, machines and crates

- **Whatever falls leaves coins,** a few for a crow, a handful for a hound, a heap for the big ones. Some lie about in the open. She takes them in passing, also from a car.
- **The pistol never runs dry.** It still has to be loaded. Every other gun lives from boxes that are there again after a while, from crates, and from the machines.
- **A machine looks like 1987:** cream and brown steel, a lamp behind the front, no neon and no floating letters. It stands with its back to a wall, hums, and time stands still while she chooses.
- **On the map** a machine is a ring in a ring, a crate a small green ring. The goal and the weapons keep their colours.

## When a car hits something

- **Speed decides,** as it does in real life. Below walking pace nothing happens. From there on it is dents and noise, and at full speed into a wall the car is a wreck that still limps.
- **What gives way flies:** a bicycle, a bin, a sign, a grown person, a hound. **What is heavier stands:** a wall, a thick tree, the stag, the hill. Trees thinner than 27 cm break and lie where they fall.
- **One sees it on the car:** the sheet metal is pushed in where it was hit, steam comes from under the bonnet, later dark smoke. It pulls worse, and slower. A workshop makes it whole again for nothing.
- **Monsters are hurt by it** like by any other blow, and it is loud: everything near hears it.
- **Grown people** jump aside if they have half a second. If not they are thrown over, lie there, get up, swear and run home. Nobody dies of it. **Children and the dog are never hit:** they see every car coming, and it goes round them.

## The map

- One picture for the small map and the whole one: `Art/Map/PellLake.jpg`, 4096 px. `MapArt` draws it anew with every build of the street, from `Land` and from the real walls, so it is never wrong. Never paint on it by hand.
- A folded road map of 1987: cream paper, fold lines, orange main roads, cream side roads, brown tracks, small pencil firs, dark brown houses. The houses of Old Pell are pencilled into the lake, because Wren has drawn them in herself.
- North is always up. Names are not in the picture: they stand in `PlaceNames` and are written over it in her hand, so they stay sharp. The page looks for a free side for each name; none may lie over another or be cut off.
- Amber arrow: she herself. Mustard ring: where she wants to go. Red ring: a weapon she has heard of.
- In Low Town the same paper is green, as if it lay under water.

## What lives here

Three things besides the Lamplighter, and each has its own rule. Each of them has one weak moment, none of them is gory, and a player who listens can get past all of them without a blow. What dies stays dead when the evening is saved.

- **The Drowned stand in the mud where the lake was.** Adults from Old Pell, covered in silt and weed. They only move while something makes a sound, and stop in the middle of a step when it goes quiet. **Weak moment:** while it stands still, from behind, with the knife. Then it falls on its back and the mud takes it.
- **The stag stands at a bend of the county road.** It is half as large again as a real one and carries what the lake left in its antlers. Headlights make it lower its head, stamp and run at them. It runs round every tree except the one its goal stands in front of. **Weak moment:** when it has run into a tree or a car it sways for a few seconds, and only then a rifle or a shotgun ends it.
- **The hill behind Holt's cabin breathes.** From the cabin it is ground with ferns on it. A shot or a crash close by makes it get up, eight metres of stone and roots, and walk to where the noise was. **Weak moment:** when it has struck, its fists are stuck in the ground and its back stands open, with the green light of Old Pell inside. Three good hits there, and it is a hill for ever.
- **Their skins are the country's own:** the same scanned mud, rock, moss and leaves as the ground they stand on, so they belong to it.
- **Their feet hold the ground.** The mind of each one owns the distance it has walked, and the animation is read from that number. Change `StrideLength` only together with `LEAP` and `PACE` in `monsters.py`, and `Reaches`, `Lands` and `Stuck` only together with `FISTS`, `LANDS` and `STUCK`.
- **Everything is told by sound first:** gurgling mud, hooves, stones that slide. The music grows uneasy, and the crickets stop.

## Wren's recorder

A shoebox cassette recorder that has been dropped, repaired and named with masking tape. The record key is the red one, and its lamp is amber because a person is holding it.

The tape in the corner of the screen is the only display. It shows real things a tape would show: how much is left on each reel, what somebody wrote on the label, and a needle for loudness. Labels are drawn stroke by stroke in Wren's handwriting (`HandAlphabet.cs`), so there is no font in the game.

## Old Pell

Only the tops of things clear the mud, everything has lost most of its colour, and one lamp is on in every building. The main street's lamps lead from the shore to the chapel, where the clock stopped at eight minutes to midnight and the bell is stuck in mid-swing.

## Low Town

Old Pell on the night it flooded, stuck at eight minutes to midnight. It stands on the same road, on the same plots, under today's houses.

- **Everything stopped at once.** The wave hangs over the chapel, the rain hangs in the air, and the rings in the puddles never close. Nothing in Low Town moves except Wren, the Lamplighter, and the drops she pushes aside.
- **Nobody is there, but their clothes are.** They are still running up the hill. No faces, no bodies, no blood.
- **Teal is the night, green is the lamps.** The moon and the fog are cold blue-green. Only lamps, windows and the clock are Old Pell green, so a light still means something.
- **It is wet.** Paint, stone and cloth are shinier than their dry selves in Pell Lake.
- **It is one street.** The ground belongs to both towns, and its material knows both: asphalt in 1987, wet cobbles in 1954.

### Crossing over

- **Where the street is thin** there is a patch of the other town, about two metres wide, in the middle of the road. It should look like something spilled, never like a portal.
- **A sound from the other side opens it.** The bell comes through every few seconds and Wren can record it. Played back there, it pulls the patch in for a second and then lets it go. Bosun's bark works the same way in the other direction.
- **The edge does the work.** `TwoTowns.hlsl` decides which town every point on the screen belongs to, and `Crossing.cs` moves the edge. There is no loading and no fade to black. Green light runs along it when Low Town is coming, amber when home is.
- **New things need to know their town.** Put them under a group with a `BelongsTo` component and use `PellLakeArt.Paint` for the material. A test fails if one is forgotten.
- **To look at it without playing,** use the menu Drawdown > Look at > Low Town, and Pell Lake to go back.

## The Lamplighter

Old Pell's lamps had to be lit by somebody, and nobody told it to stop. It is three metres of what the lake left behind: dock posts for bones, boat ribs for a chest, an ox yoke for shoulders, rope where there should be joints, and a storm lantern hanging where there should be a face. It still carries the hook for turning up the gas.

- **It is blind, and the game never cheats.** It walks to where a sound was made, not to where Wren is. Nothing in `Lamplighter.cs` looks at her until it is close enough to touch.
- **It cannot tell a tape from the real thing.** That is the whole game. A loud sound beats a quiet one, so a bark thrown across the street covers a slow, crouched walk behind its back.
- **Its lamp is the danger meter.** Dim far away, bright close by, and it hums louder too. There is no other warning on the screen.
- **Slower than she runs, faster than she walks.** But running can be heard from ten metres, so running is only an answer once.
- **It cannot be killed, but its lamp can.** A shot or a hard blow at the lamp puts it out, and for twenty seconds it gropes about like everybody else in the dark. Then it lights itself again.
- **It is never gory.** When it takes her the light goes out, and she wakes on the shore with her tapes.
- **It is dark on purpose.** The timber has its own black material, so that it stays a shape and does not turn into a green toy beside its own lamp. Only the flame and the glass glow.
- **It moves like a person because a person moved.** The walk and the run are recordings of somebody hurt, from Microsoft Rocketbox. If a speed changes in `Lamplighter.cs`, the gait numbers at the top of `LamplighterBody.cs` keep its feet from skating.

## The first chapter

A title, five steps and an end, about ten minutes: Odell calls, the bell goes on tape, the bell opens the road, a notice comes home, and Ada reads it. What is said is in `Assets/_Project/Dialogue/Chapter1.yarn` and can be changed there without touching any code. `Story.cs` decides what comes next, `Chapter.cs` makes it happen, `ChapterSetup.cs` puts it into the street.

- **She follows her ears.** In Pell Lake a pencil ring shows where to go. In Low Town there is none, only the voice.
- **Nobody explains.** Ada and Odell say what they remember, never what to press. The only hints are the keys beside the tape.
- **The voice always stops at the same word,** and finishes only once, at the very end.
- **Everything on the screen is written by the same hand,** letter by letter, also the title and the menus. The one printed thing is the notice, because it was printed.
- **One voice at a time.** While somebody talks, everybody else, the music and her own goal are quiet.
- **Green climbs into Pell Lake once.** Amber means people and green means Old Pell, so when the street lamps turn green at the end, no word is needed.
- **It is kept without asking** in Pell Lake whenever something has happened, never in Low Town.
- **Two rows are enough.** `StoryTests.cs` checks that every line fits in them and can be written by hand.

## The second and the third evening

**Thursday: the lights come on.** Gus and Mina have a clue board in a garage, Mr. Crewe of the Water Authority has clean shoes in the mud, and the gate book has two people in it whom nobody counted. What is said is in `Chapter2.yarn`. Mr. Crewe always stands in a puddle. When he goes, only the puddle stays.

**Friday: the refill.** The gates are closed again and the lake is back. What is said is in `Chapter3.yarn`, the order of things in `Story.cs` and `ThirdEvening.cs`, and everything is put in its place by `RefillSetup.cs`.

- **The lake** (`Lake.cs`, `Lake.shader`) is one flat sheet; its waves are only light. It is clear at the shore, black after two metres, and ends where the ground comes up through it, never along a straight line. Wren cannot swim: over her knees it carries her back. What she throws in floats back to her.
- **The rowboat** (`Rowboat.cs`) is real work: the oars pull her hands, she looks astern, and every stroke can be heard by whoever stands on the bottom. Slow strokes are quiet ones. A held boat has to be fought free.
- **The landing stage** hangs on the dam under one lamp: rust, a red wheel, and water where the floor should be.
- **The last round:** the Lamplighter cannot be fought. It can only hear Nell, and nod. Green turns to the yellow of a real flame, and that is the only warm light Low Town ever has.
- **The end depends on the tapes.** One lantern goes up the hill for every voice Wren has found, and two for Elias and Nell. The same number of lanterns stands by the stone afterwards. Voices found later still get theirs.

## Fear

- **Four moods, one after the other: quiet, unease, attack, rest.** Quiet is the longest. The first unease is always about nothing, and about one in three later on is too. Noise shortens the quiet: every shot is a dinner bell.
- **Something is always behind her before it comes.** The crickets, the frogs, the loon and the owls stop. The radio at her belt hisses. There are steps that walk when she walks, and stop one step too late.
- **Sometimes somebody stands far off in the road.** Far enough to doubt it. When she looks away, it is gone.
- **Never the same place twice**, never in view, never close to a place it used before, and never while she talks to somebody or rests in a safe place.
- **Those who follow her go round the houses.** Nothing walks through a wall.
- No loud bang out of nowhere. What frightens is the silence before it.

### Those who stayed

- The stone by the water says that EVERYBODY CAME UP THE HILL. Sixteen did not.
- When one of them dies it speaks, but nobody can make out a word until it has been taped and played to the end. Then it has a name, the tape has a name, and somebody in town remembers.
- The voices are real people reading, never made by a machine. A name is written in chalk, by hand, letter by letter. The stone itself is cut in Old Standard.
- The piano plays when a name is learned. Killing one should be a relief and a little sad.

### The Echo

- A voice that has lost whoever it belonged to. It calls from where she cannot see it, as somebody she knows, and it listens. Any noise is an answer.
- **It only shows its back.** It walks backwards, so that from behind it could still be them. Near her the head turns round, and the body does not.
- What it wears is a cast: pale plaster, cracked, with their clothes and their hair in it, and no face. The only opening is the mouth, and inside it is black. It is hollow.
- It is never somebody's child, and never Wren.
- Its own voice, from a tape, makes it stand still in the middle of a step. Then one blow breaks it, and everybody it has ever called with comes out.
- Its name under the picture has a question mark: ODELL? She cannot be sure either.

### The player's own voice

- The question waits behind a row in the title and in the pause list. Nobody is stopped and asked. On the page "no" comes first, and nothing there makes anybody feel that they miss something.
- What the page says has to stay true: it is listened to only while the game is in front, it stays on this computer, it is never sent, never written to the disk, and gone when the game closes. `VoiceTests` watches over that.
- As long as the microphone is on, YOU and the strokes of a pencil are in the corner of the picture. That sign is never hidden.
- Everything in the story can be done without it.

### The Tenant

- Somebody who has been in the house so long that they are papered over. No eyes: the roses go on where a face would be, and there is one hole to breathe through.
- **The paper is pale, with small flowers on it.** A big dark pattern breaks up into blotches on a body, and blotches are camouflage. The dark paper is only in the tears.
- First only something that could be anything: a door she had shut stands open, a board gives. Then it is in the room.
- **It moves like something that is moved by hand,** eight pictures a second, and only where no light falls on it. In the light nothing on it moves at all, not even a breath.
- Its rule is in its looks: paper. In the light a blade tears it, and the pieces drift down. In the dark a blow goes through.

### The Pack

- Six dogs that drowned with the valley, four of them at a time: starved, wet, and with bare bone for a head. It is a real skull, scanned in a museum.
- **She hears them long before she sees them:** a howl far away, then nothing, then paws.
- Faster than she can run, so running is the wrong answer. On a car, on a wall or behind a door they can only go round and round.
- One at a time leaps, and it lowers itself first. Whoever steps aside at the last moment sees it land on its side: that is its weak moment.
- No blood and no whimpering. A dead one lies still, its eyes go out, and it is gone when she comes back.

### The Wire Birds

- Hundreds on the power lines, and as long as they murmur all is well.
- **They warn once.** All heads turn to her and it goes quiet. Whoever stops then is let pass.
- When they scream, the whole valley knows where she is. They never touch her.
- They have known cars, dogs and neighbours for years, and none of that wakes them. A horn makes them look, and a second one wakes them.

### Her flashlight

- Warm, a little uneven, never bright enough to make a room safe. It is on her shoulder and shines where she looks.
- It fails for a moment when the Tenant is near. It never runs out: hunting for batteries is not what this game is about.


## Mist and light

The air is part of the place. It shows where the sun comes from, how far away something is, and what stands behind it.

- **Mist lies where it would lie:** low over the drained lake and between the trunks, thin on Main Street, none inside houses. `AirSetup.cs` draws a small map of the land for it (how high the ground is, where the trees stand, where the lake was), so a new house or road needs nothing more than a rebuild.
- **The low sun cuts through it.** Trunks throw stripes of shade into the air. That is the picture of Pell Lake: orange behind, blue in front.
- **Every lamp has its share of air:** street lamps, headlights, her flashlight, the Lamplighter's flame, a muzzle flash. Small lights get more of it than they would in truth, or the evening sky would drown them.
- **Low Town is wetter.** The mist there is green around the lamps and hangs all the way up the street.
- **It must not hide what hunts her.** A drowned one at 40 m can still be made out as a shape.
- **Words over the picture need something dark behind them,** see `WordShade`: thick behind her goal, a little thinner behind what people say and behind her answers. It is as large as the words are, soft at its edges, and gone when they are.

### Low, Medium, High

Three pictures of the same game, made by `QualitySetup.cs` as copies of High, so they cannot drift apart. Never change `PC_Low_*` or `PC_Medium_*` by hand.

| | High | Medium | Low |
|---|---|---|---|
| Drawn at | full size | 85 % | 67 % |
| Smooth edges (MSAA) | 4 | 2 | 2 |
| Dark corners (SSAO) | yes | yes | no |
| Sun shadows | 2048, 3 steps | 2048, 3 steps | 1024, 2 steps |
| Steps through the mist | 28 | 18 | 12 |

A computer that stays below 40 pictures a second gets the next lower one by itself, unless the player has chosen one.

**A phone shows 30 pictures a second, evenly, until the player asks for 60** (FRAME RATE in the settings). A thumb feels each one that comes sooner, but so does the hand that holds the phone: a Galaxy S22 Ultra stays at 36 degrees with 30, and has 43 after six minutes with 60. With 60 the picture gives way when the phone cannot keep up, never the pace.

**A phone draws fewer lines than its glass has, and makes the picture larger.** At 30 pictures a second on Medium and High it does that with care (FSR by AMD, which is part of Unity), so that needles, grass and edges stay edges. At 60, and on Low, there is no time for it, and the picture is simply pulled larger. `Choices.Fit` decides, `PhoneInTheStreetTests` checks it.

## Water, leaves and smoke

- **The lake is a dark mirror.** It shows the dam, the jetty, the drowned roofs and the lanterns, broken up by the waves. `Mirror.cs` draws the town a second time from under the water, at half size, without shadows, without what would be tiny and without houses more than 100 m away on land. It sleeps when nobody can see water. The pools on the drained lakebed use the same picture.
- **Light nets only where a lamp or the sun reaches a shallow bottom.** 64 pictures that repeat without a seam, made by `ArtSource/Materials/make_light_nets.py`.
- **Cloth lets light through.** Curtains and awnings glow when a lamp or the sun is behind them, and a curtain in a lit window glows by itself: amber here, green in Low Town. `kit.py` writes into the vertex alpha which curtains hang before a lamp.
- **What hunts has a thin edge of light** when a lamp stands behind it, and none in the dark. People have none. A deer or a fox has a faint one, or against dark trees it would be nothing but another shadow.
- **Maples are the only strong colour in the woods.** They stand in gardens and where the firs let light in, one of them half bare. `maple.py` grows them in Blender out of scanned leaves.
- **Leaves fall where maples are,** more of them in a gust, and lie on whatever is under them. Running feet and wheels stir them up. `Breeze.cs` is the one wind for leaves, smoke and mist.
- **Smoke means somebody is home.** Empty houses have cold chimneys.
- **Fireflies are a warning.** In October they are wrong already. They blink in waves along the shore, go out after a loud sound, and round whatever hunts there is a dark hole in them that moves with it. The game never explains this.
- **Rags of mist drift on the water,** and rise with it on Friday.

## Animals

Deer, foxes and crows were here before the town and do not care about its story. That is why they are worth having: when they lift their heads, something is coming.

- **They notice before she does.** First the head comes up, then they stand and listen, then they go. Whoever creeps gets much nearer than whoever walks.
- **They run from everything that hunts,** not only from her. A herd that breaks out of the trees is a warning nobody had to write down.
- **When one runs, all run,** each a moment after the other.
- **Calm colours.** The fox is a dull red brown and not orange: the evening light does the rest.
- **They know what they stand on and what they hear.** No recording can. On a slope they stand as the slope does, they lean into a bend, their head turns to a sound before their feet do, a hit throws them aside, a wounded one limps, and one that is hit at a run falls on the way. `AnimalBody.cs` and `Slope.cs`. The pack and the stag use the same footing.
- **They can be hunted.** A deer takes one rifle shot or two from the pistol, a fox one. They fall and lie there. There is no blood and no trophy, and no points for it.
- **A shot at a deer is still a dinner bell.** The meat is free, the noise is not.
- They stay out of the yards and out of the lake, and there are none in Low Town.

## The gun club

A shed with five lanes behind the woods in the east. It belongs to the town: the sign wants dogs on a lead, the rules are nailed to the back wall, and the tins are from somebody's kitchen.

- In the story it is only a place. From the title list it is a place to practise: every weapon, rounds that never run out, and nothing is saved.
- **Tab opens a list of everything that hunts her,** and of what she can hunt. Time stands still while it is open.
- **One line says how each one ends,** short enough to remember while running. It says what to do, not what the monster is.
- What is called comes from the far end and is a little keener than in the story. Being caught costs nothing: she comes round under the roof.
- Steel rings and swings, further for a rifle than for a pistol. Tins fly, clatter, and stand on the rail again after a while. Paper shows its holes.

## Night Shift

One night, from ten until six, as often as one likes. Everything it needs has a reason in 1987: the dam's insurance wants to see that somebody walked the round, so a watchman turns keys, and every key marks a paper dial.

- **The number of the night decides everything:** where the six keys hang, what lies where, who comes and when. The same number is the same night on every computer, so two people can compare. Today has a number too.
- **A lamp burns over every key that waits, and goes out when it is turned.** That is how one sees from afar what is left. It also takes the light away from where one stands.
- **Everybody hears the lock.** The round makes the danger, not a clock that sends monsters.
- The night is dark blue and not black: the moon hangs over the lake, the wet street shows it, and lamps and windows do the rest. Towards six it gets light behind the ridge.
- The screen has one new thing, a small clock drawn in pencil with the time in words, and six numbers that go out.
- **What is left is a photograph:** the clock on a workbench, the night's stamps on its dial, a note in her hand, and the office's stamp. It goes to the player's own pictures, and nowhere else.

## Ten levels

Ten things to hunt beside the story, one after the other. The story does not need them and does not wait for them.

- **The map says where, and three short rows say which.** Nothing points at it in the world.
- **Every level leaves a gun nobody sells.** They are old and worn, never shining. The last one has barrels cast from what was left of the chapel's bell, and nothing else hurts the Lamplighter.
- **Who can be shot and who cannot is easy to see.** The only people one fights are grown, masked and in the dark uniform of the Water Authority, and they stand by a burning drum. The town's own people never look like that.

## Coins

- **Coins are for whatever comes down,** and more for what is harder. They ring once and jump into a small sign in the corner.
- The machines that sell are the town's own vending machines, with their light and their hum. What they sell stands behind the glass.
- The pistol never runs dry, so nobody is ever left with nothing.

## What a car does

- **How fast decides everything.** A scratch costs nothing, a wall at full speed nearly everything.
- Whoever is hit flies over the hood and aside, clear of the car. Grown people get up again, a bicycle does not. Children and the dog are never hit.
- Steel keeps the shape of what it ran into: the bumper bends, and the hood buckles. White steam comes first and dark smoke later, so one can tell from outside how long a car will last.
- Thin things give way: meters, mailboxes, road signs, lamp posts and young trees. Thick ones do not.

## Rooms

- **Somebody lives or works in every room,** and one can tell who before they are met. A cup stands where it was last used.
- Four wallpapers, three rugs and a sheet of posters are drawn for this town, with its own names on them and nobody else's. The furniture is free and scanned, and painted darker where it was too new.
- Nothing stands in the way from one door to the next.

## Wren and Jay

Two of the same age, and the same evening. They differ in looks, name and voice, and in nothing that decides anything. Jay wears a faded football shirt with a number on it, knee-long shorts and sandals, and carries the same recorder and the same bag.

## Main Street and the ring road

- **A working town that has nearly given up.** Red brick with stone lintels, striped awnings, a cinema whose film was held over. Half the shops are boarded up, so the lit ones count.
- **Neon is the town's own voice.** Red and blue tubes on the cinema, the arcade, the drugstore and the hotel, and on the dead fair. One letter always has a bad contact. Neon never means safety: amber still does.
- **Doors and windows are real.** They creak, slam, rattle and break, and each of these is heard. A shut door buys time, not safety.
- **Every place has one picture of its own:** the wheel that still turns, wheelchairs in a row, a scarecrow in a clearing in the corn, the pipes in the dam.

## How it is made

Models are generated by the scripts in `ArtSource/Blender`, saved as editable `.blend` files, and exported to `Assets/_Project/Art/PellLake/Models`. Colour and soft shadow are painted into the vertices and the photo scans go on top, so the town shares one material.

- `fetch_people.py` downloads the free body and motions, and `people.py` turns them into Wren (`Assets/_Project/Art/People`). She keeps her own painted textures instead of vertex colours.
- `townspeople.py` prepares the neighbours and their moves, and `vehicles.py` builds the cars and the bicycle. The vertex alpha of a car says what each piece is made of.
- `weapons.py` thins the free weapon models, turns their grips to the middle and packs metal, roughness and shade into one picture. `Lifelike.shader` reads it when `_MADE` is on.
- `monsters.py` gives the stag and the hill a new skeleton, a new skin and moves whose feet keep pace with the ground, and covers the Drowned in mud and weed. `MonsterSetup.cs` puts them in the country.
- `echo.py` makes the two casts of the Echo out of two free people: no eyes, one skin of plaster with cracks in it, and a mouth that opens. `Shards.cs` breaks them while the game runs.
- `main_street.py` and `places.py` build the bigger town: shops, cinema, arcade, hospital, houses, motel, church, farm, sawmill, camp, fair and the passages in the dam. `places_kit.py` holds what they share: doors on hinges, panes that break, rooms, neon and steps. Every opening is written into a list beside the model, and `PlacesSetup.cs` hangs a real door or a real pane in it.
- `town_props.py` thins the free furniture and machines that stand in these rooms, and `StreetSetup.cs` puts lamps, meters and hydrants on Main Street.
- `ArtSource/Sound/door_sounds.py` mixes doors, glass and the big wheel.
- `dog.py` also builds Bosun's bones and his three moves: idle, bark and listen.
- `lamplighter.py` builds the Lamplighter, puts Poly Haven's lantern on it and fits the recorded motions.
- `low_town.py` builds the houses, the chapel and the lamps of Low Town with the same tools as today's houses, and `flood.py` makes the wave.
- `coats.py` takes the clothes off five Microsoft Rocketbox people, and `belongings.py` repaints six things from Poly Haven. `LowTownSetup.cs` puts all of it in the street.
- `hud.py` draws the on-screen cassette.
- `story_props.py` prepares Odell's loudspeaker, the set on the doorstep and the stool, and `ArtSource/Materials/make_notice.py` prints the notice.
- `ArtSource/Sound/make_sounds.py` makes the barks, the tape hiss and the key clicks from nothing. To use a real recording instead, replace the `DogBark` files in `Assets/_Project/Audio/Recordings` and add a line to `LICENSES.md`.
- `ArtSource/Sound/lamplighter_sounds.py` mixes the footsteps, the Lamplighter and the thrown recorder out of free recordings.
- `ArtSource/Sound/chapter_sounds.py` puts the reader on the valley station, and mixes the walkie-talkie, the paper and the lamps of the ending.
- `ArtSource/Sound/fight_sounds.py` mixes fists, falls, cloth, breath and what the others sound like when they are hurt.
- `ArtSource/Sound/echo_sounds.py` cuts the Echo's calls out of twelve readings of one poem, turns them backwards, and mixes the plaster.
- `ArtSource/Sound/low_town_sounds.py` does the same for the bell, the crossing and the air in Low Town.
- `animals.py` builds the deer and the fox on their downloaded bones and paints their coats, and `animal_sounds.py` cuts the fox, the crows, the tins and the steel.
- `ArtSource/Materials/make_maple_leaves.py` adds the maple leaves to the forest's pictures, and `maple.py` grows the trees. Both run after `forest.py`. `AutumnSetup.cs` hangs up the smoke, the leaves, the fireflies and the mist.
- `watch.py` builds the key post, the key and its lamp, and `watch_photo.py` photographs the clock on the workbench. `make_watch_dial.py` prints its dial, and `night_sounds.py` mixes the lock, the ticking, the owls and the air. `NightSetup.cs` looks for a place at every address and hangs a post there.
- `furniture.py` thins a hundred free models for the rooms, and `ArtSource/Materials/make_insides.py` draws the wallpapers, the rugs and the posters. `Furnish` in `PlacesSetup.cs` sets them down, and they sleep when nobody is near.
- `vending.py` builds the machine that sells, and `special_sounds.py`, `money_sounds.py` and `flames.py` make the shots, the coins and the fire.
- `gun_club.py` builds the shelter, the sign, the rails, the tins, the plates and the targets. `RangeSetup.cs` puts them on the ground.
