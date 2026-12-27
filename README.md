# AutoDraw

AutoDraw takes an image and draws it with your mouse. It works in drawing games, Paint and most other programs where you can draw by holding the left button.

This is a fork of [auto-draw/autodraw](https://github.com/auto-draw/autodraw) by AlexDalas and Siydge. It fixes bugs and adds the features listed below.

![Main window with an image ready to be drawn](screenshots/main.png)

## Download

Get the zip from the [latest release](https://github.com/Efeumut0/autodraw/releases/latest), extract it and run `Autodraw.exe`. You need 64-bit Windows, nothing else has to be installed.

The program is not signed, so Windows may show a warning the first time you start it.

Versions after v2.3.0 update themselves. AutoDraw looks for a new release when it starts and every 4 hours, downloads it and restarts. If an image is open, it waits until you close the program. You can turn this off in the settings.

## How to use

1. Open an image. You can also drag it into the window or paste it with Ctrl+V.
2. Set the size and press **Process Image**. Black parts will be drawn, white parts are skipped.
3. Press **Begin Drawing** and move the preview to where you want the picture.
4. Press Left Shift to start.

| Key | What it does |
| --- | --- |
| Left Shift | Start drawing |
| Left Alt | Stop |
| F7 | Pause or continue |
| F8 | Continue a paused or stopped drawing from the same pixel |

All keys can be changed in the settings. Hold the mouse over any option to read what it does. The button in the title bar switches between English and Turkish.

## What this fork adds

- Drawing pauses when you move the mouse or when another window comes to the front.
- A stopped drawing can be continued later.
- The target window gets the focus without a click, so there is no extra dot in the corner.
- The estimated time is shown before you start, and the time left while drawing.
- A third draw algorithm draws the outlines first and fills the shapes afterwards.
- Configs also save the filters, the algorithm, the automation list and the advanced settings.

### Editing the image

The tools are above the image: eraser, pencil, crop, rotate, mirror, undo and redo. The piece eraser removes a whole connected piece with one click, and **Erase specks** removes all small dots at once. Zoom with the mouse wheel for fine work.

![Erasing a leftover dot in a zoomed image](screenshots/editor.png)

### Drawing in colour (beta)

These settings are in the Advanced tab. The switch at the top is off every time the program starts.

1. Turn on the advanced settings and press **Pick from screen**.
2. Click each colour in the game once, then press Escape.
3. Press **Process Image** and draw as usual.

AutoDraw selects each colour by itself and draws the parts that belong to it. It can also use a thicker brush, and fill large areas with the paint bucket of the game.

![Image reduced to the colours of a palette](screenshots/colour.png)

Colour drawing was tested with a simulated canvas, not in every game. Try a small picture first. If the game window moves, pick the colours again.

Some games do not allow automated input. Check the rules before you use it online.

## New since v2.3.0

These are not in the v2.3.0 download.

- Updates install themselves.
- A mode for the drawing game Koleative, with its own settings. It can find the colours of the game on the screen.
- Extend an image on any side with an AI image service.
- Change every number box with the mouse wheel.
- A filter that bends the lines, so that the picture looks drawn by hand.
- The estimated time includes the speed of the mouse on your computer.

- Drag a box over the canvas of the game, and the image gets the right size and place.
- Type a time limit, and the image shrinks until it can be drawn in that time.
- A rehearsal shows the drawing order without moving your mouse.
- Turn typed text into an image, or paste the web address of an image.
- Turn a photo into a line drawing, or show its shades with dots.
- Type colour codes into the game, read a whole palette with two clicks, or find the main colours of the image.
- Draw parts again that the game missed (beta).
- Rotate the image by any angle, or turn it upside down.
- Paste a screenshot with Ctrl+V. Images larger than the screen are opened smaller.
- Change the size in the preview with the mouse wheel, and move it by single pixels with the arrow keys.
- Stopped drawings are kept when the program closes. The settings start with the defaults every time, so save a config to keep yours.
- The pause key is F7. In v2.3.0 it is the backslash key.

## Build

Install the .NET 8 SDK or newer and run:

```
dotnet publish Autodraw.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o out
```

To publish a release, open **Actions > Release > Run workflow**. Leave the version empty to use the next number: v2.3.0 is followed by v2.3.1, and v2.3.9 by v2.4.0. Pushing a version tag or making a release with a new tag on the Releases page works too.

## License

MIT, see [LICENSE](LICENSE). AutoDraw was made by AlexDalas and Siydge. The icons are from Icons8.
