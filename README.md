# Pet Cursor

A cute pet that is your mouse pointer, for Windows.

![Eight of the pets walking in a row](docs/pets.png)

Pick one of 15 pets and it takes the place of your arrow everywhere: on the desktop, in every app and on every screen. It walks when you move, taps when you click, rolls when you scroll, calls out when you change the volume, gets dizzy when you shake it and falls asleep when you rest.

## Install

1. Download **[PetCursorSetup.exe](https://github.com/Priyoraj/pet-cursor/releases/latest/download/PetCursorSetup.exe)**.
2. Open it, pick your first pet and press **Install**. It installs just for you, so it never asks for an administrator.

Your pet then lives next to the clock. Click its face there to open the window, or right-click it for a quick menu. If you don't see it, look behind the **^** arrow.

Prefer not to install anything? [PetCursor.exe](https://github.com/Priyoraj/pet-cursor/releases/latest/download/PetCursor.exe) is the same app in a single file.

> **Windows may warn you about the download.** The app isn't signed with a paid certificate, so Windows can show "Windows protected your PC". If you trust this project, choose **More info**, then **Run anyway**. If you'd rather not, [build it yourself](#build-it-yourself). PCs with Smart App Control turned on may block it completely.

It was tested on Windows 11. It should also run on Windows 10 from version 1903, because the only thing it needs, .NET Framework 4.8, is part of Windows.

To remove it, go to **Settings > Apps** in Windows.

## The pets

Each one has its own body, personality, home, favourite toy and trick.

| Name | Pet | Personality | Toy | Trick |
|---|---|---|---|---|
| Midnight | Black cat | Cool, sleek and always watching | Ball of yarn | Pounce |
| Marmalade | Chubby orange cat | Greedy, lazy and full of love | Toy fish | Belly rub |
| Latte | Siamese cat | An elegant diva who knows it | Feather wand | Diva pose |
| Biscuit | Golden puppy | So happy to see you. Every time | Tennis ball | Play bow |
| Waffle | Corgi puppy | Tiny legs, huge authority | Bone | Bum wiggle |
| Domino | Dalmatian | Runs first, thinks later | Frisbee | Tail chase |
| Koda | Husky | Everything is a dramatic saga | Snowball | Howl |
| Mochi | White bunny | Shy, jumpy and very soft | Carrot | Binky |
| Cocoa | Lop bunny | Sleepy, floppy and clumsy | Lucky clover | Flop |
| Bao | Panda | Very round. Mostly eating | Bamboo tree | Somersault |
| Teddy | Teddy bear | Stuffed with fluff and kindness | Honey pot | Big hug |
| Gumdrop | Koala | Sleeps 20 hours. Hugs trees for the rest | Gum leaves | Tree climb |
| Maple | Fox | Sly, quick and up to something | Stolen strawberry | Nose dive |
| Peanut | Hamster | Busy, busy, busy | Sunflower seed | Stuff cheeks |
| Truffle | Piglet | Cheerful, curious, slightly muddy | Rubber duck | Mud bath |

![The window with the panda at home in the bamboo](docs/window.png)

## What else it does

- **A friend:** a second pet walks along beside your pointer and brings back the toys you throw.
- **Toys:** drag them, throw them across the desktop, or right-click one to swap it.
- **Outfits:** a crown, a party hat, sunglasses and more.
- **Focus timer and reminders:** your pet keeps quiet while you work, then tells you to take a break, drink, stretch or rest your eyes.
- **Little habits:** it types along on a tiny laptop, dances to music, leaves paw prints, or shows your mouse clicks for videos.
- **Three ways to live with it:** it is the pointer, it sits next to your arrow, or it walks after you by itself.
- **Playground, Sprite sheet and Mechanism:** try every reaction, look at every frame, save animations as pictures, or see the bones move.

| Playground | Extras |
|---|---|
| ![A rooftop at night with a ball of yarn and a row of reactions to try](docs/playground.png) | ![Friends, toys, the focus timer and reminders](docs/extras.png) |

## Shortcuts

| Keys | |
|---|---|
| Ctrl + Alt + P | Pet on or off |
| Ctrl + Alt + N | Next pet |
| Ctrl + Alt + T | Toy on or off |

You can switch them off in Settings.

## Good to know

- Your normal arrow comes back when you switch the pet off or quit, and even if the app crashes.
- Over text and window edges, the pet steps aside so you can see the exact spot.
- It hides in full-screen films, games and presentations. You can change that in Settings.
- While a program that runs as administrator is in use, the pet still follows you but may miss clicks and scrolling.

## Privacy

Pet Cursor has no internet code at all. It never records what you type, what is on your screen or where you click. All it keeps is a small text file with your settings, in `%APPDATA%\PetCursor`.

## Build it yourself

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

This uses the C# compiler that is part of Windows, so there is nothing to download. It makes `PetCursor.exe` and `PetCursorSetup.exe`.

## How it works

- Every pet is a small 3D skeleton with its own proportions, drawn as shapes. There are no image files for the pets. See [Skeleton.cs](src/Skeleton.cs), [Moves.cs](src/Moves.cs) and [Painter.cs](src/Painter.cs).
- [Brain.cs](src/Brain.cs) decides what the pet does with your clicks, scrolling and shaking.
- [Live.cs](src/Live.cs) puts it on the desktop in see-through windows that let every click pass. The real pointer is hidden with the Windows Magnification API, so Windows brings it back by itself if the program ends unexpectedly.
- [Setup.cs](installer/Setup.cs) is the installer. It carries the whole app inside itself.

## Credits

The idea comes from a demo of a cat that plays the mouse pointer on a Mac. The pets, toys, scenes and code here were made from scratch.

## Licence

[MIT](LICENSE). You may use, change and share Pet Cursor, as long as the copyright notice and the licence text stay with it.
