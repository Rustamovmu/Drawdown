# Putting the page up, step by step

Everything here is free. The parts that need your account are yours to do: itch.io, YouTube, and the button that makes the page public.

## Wait until 1 January 2027

The Echo speaks two sentences of "The Listeners" by Walter de la Mare. He died in 1956, so in Europe and many other countries the poem is free from 1 January 2027. Please do not make the page or the trailer public before that day. A draft that only you can see is fine.

## Try the Windows version first

It was built on a Mac, and nobody has started it on Windows yet. Do what `TRY IT ON WINDOWS.md` says, on your own Windows computer or a friend's. Until that has worked, put only the Mac version on the page and leave the part about Windows out of the install instructions.

## Try the Android version first, too

It runs on a Galaxy S22 Ultra, but nobody has played a whole evening on a phone yet. Do that first, and if you can, let somebody with another kind of phone try it too. `TRY IT ON ANDROID.md`, in the folder `Beside the Android version`, says how to put it on a phone, with a cable or without. Until that has worked, leave Android out of the page.

## Your own key, before the Android version is public

The file is signed only for trying things out. A phone puts a new version over an old one only when both are signed with the same key. So before anybody else gets it, make your own:

1. In Unity open Edit, Project Settings, Player, the Android tab, Publishing Settings, Keystore Manager, and create a new keystore.
2. Choose the password yourself and tell nobody. Keep the key file outside the project's folder, and never put it on GitHub.
3. Keep a copy of the file and the password in a second safe place. Without them the game can never be updated.
4. Choose Drawdown, Build Android App again. That file is the one for the page.

## 1. The trailer

1. Sign in to YouTube, choose Create, Upload video, and take `Drawdown trailer.mp4`.
2. Title: `Drawdown, a free game: they drained the lake, and its lights are still on`
3. Audience: "No, it's not made for kids".
4. Visibility: Unlisted while you try things out, Public when the page is.
5. Copy the link of the video.

## 2. The page

1. Make an account on https://itch.io and choose "Upload new project".
2. Copy the parts of `PAGE.md` into the fields.
3. Upload `cover.png` as the cover image.
4. Paste the YouTube link under "Gameplay video or trailer".
5. Upload the pictures from `screenshots` in the order of their numbers.
6. Under Uploads, add `Drawdown Mac.zip` and tick macOS. When the Windows version has been tried, add `Drawdown Windows.zip` and tick Windows. Each has about 550 MB; the browser takes files up to 1 GB. When the Android version has been tried on a phone, add `Drawdown Android.apk` and tick Android.

## 3. The question about AI

itch.io asks whether the project contains the work of generative AI, and that includes text and code from a language model. The honest answer for this game is **Yes**. Tick **Code** and **Text & Dialog**. Tick **Graphics** and **Sound** too: scripts written by an AI build many of the models, paint some surfaces and make a few of the sounds, even though none of them comes out of a picture or sound generator. The page itself says the same.

## 4. The look (Edit theme)

| Field | Value |
|---|---|
| BG | `#0B1416` |
| BG2 | `#101D1F` |
| Text | `#ECE2C9` |
| Link | `#E8AC3E` |
| Buttons | `#1F6B57` |
| Banner | `banner.png` |

## 5. Before it is public

1. Save it as a draft and look at it with "View page".
2. Download each zip from your own page once, and open the game the way the page says.
3. On 1 January 2027 or later, set Visibility to Public and save. A first page can take some days until it shows up in the search.
