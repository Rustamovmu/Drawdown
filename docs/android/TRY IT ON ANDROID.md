# Trying the game on an Android phone

It was built on a Mac, and it has not run on a real phone yet. So the first try is a real test, and whatever goes wrong is worth knowing.

**It needs** Android 10 or newer, a 64-bit phone with Vulkan (nearly every phone since 2018), 4 GB of memory, and about 1 GB of free space for installing.

## With a cable (best, because then the game can also say how quick it is)

1. On the phone open **Settings, About phone** and tap **Build number** seven times. That turns on a page called *Developer options*.
2. In **Developer options** turn on **USB debugging**.
3. Connect the phone to the Mac with a cable that carries data, not only power. The phone asks whether this computer may reach it. Say yes.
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

1. Bring `Drawdown.apk` to the phone, for example with your own cloud folder, and open it there.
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
| Do the thumbs find everything? | Stick on the left, looking on the right, buttons at the edge |

If it stutters, open **SETTINGS** and set **PICTURE** to **LOW**. If it runs well, try **HIGH**.
