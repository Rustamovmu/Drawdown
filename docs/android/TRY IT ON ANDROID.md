# Trying the game on an Android phone

It was built on a Mac. So far it has run on one real phone, a Galaxy S22 Ultra with Android 16: without an error, and on Medium it could draw at least 65 pictures a second everywhere. Every other kind of phone is still a real test, and whatever goes wrong is worth knowing.

**It needs** Android 10 or newer, a 64-bit phone with Vulkan (nearly every phone since 2018), 4 GB of memory, and about 1 GB of free space for installing.

## With a cable (best, because then the game can also say how quick it is)

1. On the phone open **Settings, About phone** and tap **Build number** seven times. That turns on a page called *Developer options*.
2. In **Developer options** turn on **USB debugging**.
3. Connect the phone to the Mac with a cable that carries data, not only power. The phone asks whether this computer may reach it. Say yes.

   **If it does not ask:** pull the cable out, unlock the phone, stay on its first page, and plug it in again. On a Samsung phone also look at Settings, Security and privacy, *Auto Blocker*: while it is on, it keeps commands from a cable away. Turn it off for the test, and on again afterwards. If the phone still does not ask, tap *Revoke USB debugging authorizations* in Developer options, or restart it.

4. In Terminal, in the project's folder:

```bash
bash docs/android/try.sh Builds/Android/Drawdown.apk
```

To let the game measure itself, which takes two or three minutes:

```bash
bash docs/android/try.sh Builds/Android/Drawdown.apk checkup
```

Afterwards there is a folder `Checkup` beside the file, with a page of numbers and 21 pictures. That folder is what helps most to make the game quicker.

5. When you are done, turn **USB debugging** off again.

## Without a cable

1. Bring `Drawdown.apk` to the phone, for example with your own cloud folder, and open it there. Not on the Mac: a double click there only makes extra files.
2. The phone says that this app may not install programs. Choose **Settings**, allow it, and go back.
3. Install, and take the permission away again afterwards.

The phone may warn that it does not know who made this. That is right: this file is signed only for trying things out, not for a shop.

## What to look at

| Look at | Why |
|---|---|
| Does it start, and how long does it take? | Forest, ground and lake are made while it opens |
| Is anything black, pink or missing? | Each kind of phone draws a little differently |
| Does it stutter on Main Street and in the forest? | These two are the most work |
| Does the phone get hot after ten minutes? | Then the picture is still too much work |
| Is the writing large enough? | It can be larger: SETTINGS, WRITING |
| Do the thumbs find everything? | The stick stays at the lower left, few buttons at the right, everywhere else looks round |
| Push the stick past its ring, then slide up to the running figure and let go after a moment | She runs, and then she runs on by herself until the stick is touched |
| Touch the big button three times without a weapon | A left, a right and a kick |
| Hold the button that puts the recorder down, and let go | The sign changes and she throws it. A short tap only puts it down |
| Touch the picture of the weapon at the upper right | She takes the next one |
| Get into a car | Two arrows for each thumb. A thumb may slide from one to the other. The camera comes round behind the car at once. GET OUT works while it rolls: it brakes first |
| Ride the bicycle and push the thumb up past the arrow | She pedals with all her strength |
| Put the left thumb down at the very edge of the glass and pull it inwards | She walks. On most phones such a swipe goes back, but not while she is walking. Higher up it still does, and then the game asks whether to stay or to leave |
| Turn back or sideways while she walks | The view comes with her. A thumb that looks round is always stronger, and VIEW FOLLOWS in the settings turns it off |
| Walk through the woods with the pistol drawn and shoot at a deer | The sight is always there, and turns red when a shot would hit. AUTO SHOOT in the settings shoots by itself then; it is off at first |
| Walk with the left thumb and touch several buttons with the right one, also at once | Each does its thing once, and then it is quiet |
| Draw the pistol and touch the big button once | One touch raises it and shoots, nobody has to aim first |
| Leave the game in the middle of an evening and come back | It has stopped, and nothing is lost. Closed altogether, the title says GO ON |

If it stutters, open **SETTINGS** and set **PICTURE** to **LOW**. If it runs well, try **HIGH**. For smoother movement set **FRAME RATE** to **60**. The phone gets hot from it after a few minutes, and the battery empties faster.
