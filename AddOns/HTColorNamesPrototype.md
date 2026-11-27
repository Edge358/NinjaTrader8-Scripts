# HTColorNamesPrototype

[Back to the script directory](../README.md) | [View the source](HTColorNamesPrototype.cs)

An add-on that puts a list of familiar color names under each color setting in
a chart's property windows. Pick Gold, DodgerBlue or Crimson by name instead of
hunting for the shade in NinjaTrader's newer color palette. It works on its own;
no HTech product is required.

It is still a prototype: it has been tested, but it has not had long everyday
use yet, and it may grow.

![The Indicators window with the SMA plot color set to Goldenrod; the named list sits under the color box.](HTColorNamesPrototype.png)

*The SMA plot color in the Indicators window: NinjaTrader's color box with
`#FFDAA520`, and the added list below it reading Goldenrod.*

## Picking a color by name

1. Open a chart's **Indicators**, **Drawing Objects**, **Data Series** or
   **Properties** window and find a color setting.
2. Under the color box there is a second box showing that color's name.
3. Open it and choose a name.
4. The color box above changes to that exact color. **Apply** or **OK** saves
   it the way it always does.

## What the list shows

- 139 named colors in alphabetical order, each with its swatch, Transparent
  included. These are the standard Windows color names, the same names older
  NinjaTrader versions listed.
- The name follows the color. Pick a color in the palette instead, and the name
  box updates to match.
- **Custom color** when the color has no standard name, or has its own
  opacity. The color itself is untouched, and the color box above still shows
  and edits it.
- Aqua and Fuchsia are the same colors as Cyan and Magenta, so they appear
  once, as Cyan and Magenta.

Most shades in NinjaTrader's newer palette are not standard named colors. The
list does not guess a "nearest" name for them; it offers the exact standard
colors alongside the palette.

## Names in the palette too

Open the palette and a small label appears beside it. Move over a swatch and the
label names it before you click. A swatch with no standard name shows its color
code instead.

## Install

1. Save the complete [HTColorNamesPrototype.cs](HTColorNamesPrototype.cs) file.
2. Place the file in `Documents\NinjaTrader 8\bin\Custom\AddOns` within the
   Documents folder used by your NinjaTrader installation. If the file is
   already installed, keep a backup outside the Custom folder and replace the
   existing file instead of adding a duplicate.
3. Open NinjaTrader's NinjaScript Editor and compile with **F5**. Resolve any
   compile errors before use.
4. Open one of the four windows above. There is nothing to set up.

To remove it, delete the file from the AddOns folder and compile again. After
a few seconds, the lists stop appearing in newly opened windows; a window
opened right after the compile may still show them once. Collapsing a settings
group hides its lists along with the color fields.

## Where it works and limits

- It adds its list to every color setting in the four chart windows above. It
  works alongside NinjaTrader's palette and does not replace it.
- Each color setting takes a second line, so a window with many colors, such
  as an indicator with many plots, is a little taller than before.
- There are no settings, and it acts only while one of those windows is open.
  It writes nothing to the NinjaScript Output window.
- On a NinjaTrader version that still lists colors by name, it stays inactive
  and leaves that list alone. That version already has the names.
- Tested on NinjaTrader 8.1.7.2, where the newer palette appears. It also
  compiles on 8.0.28 and stays inactive there. Other versions, other skins and
  high display scaling have not been tested.
- Not covered: color pickers outside those four windows, such as other
  platform windows.

## About the code

The add-on watches for the four property windows to open. In each one it finds
the newer color fields and adds a dropdown under each field, as an adorner. The
native field stays in place; the add-on only adds room beneath it, and gives
that room back when it lets go. A named choice is written
through the native picker's own selected-color property, so NinjaTrader saves
it the normal way. The newer picker's type is looked up by name at run time,
which is why the same source compiles and stays inactive on versions without
it. Closing a window, or removing the add-on, takes its additions away again.
