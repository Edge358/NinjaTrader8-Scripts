# HTNCMA

[Back to the script directory](../README.md) | [View the source](HTNCMA.cs)

A Market Analyzer column that shows each instrument's change from the prior
close, as a percent and in points, in one cell. The text color shows the
direction and the size of the move, and all six colors can be set, so the
column reads well on a dark or a light grid. It works on its own; no HTech
product or chart indicator is required.

## What the cell shows

An example cell reads `-0.42%   -31.50`: down 0.42 percent, 31.50 points below
the prior close. The point value uses the instrument's own price format.

The color depends on the direction and on the size of the percent change:

| Move | Up color (default) | Down color (default) |
| --- | --- | --- |
| Under 1% | Green | Pink |
| 1% up to 2% | Lime green | Red |
| 2% and more | Lime | Orange red |

The defaults are made for a dark grid. On a light grid, Pink, Lime green and
Lime are hard to read; choose darker colors in the settings, for example dark
red (`#8B0000`) and dark green (`#006400`).

## Install and use

1. Save the complete [HTNCMA.cs](HTNCMA.cs) file.
2. Place the file in `Documents\NinjaTrader 8\bin\Custom\MarketAnalyzerColumns`
   within the Documents folder used by your NinjaTrader installation. If
   `HTNCMA.cs` is already installed, keep a backup outside the Custom folder
   and replace the existing file instead of adding a duplicate.
3. Open NinjaTrader's NinjaScript Editor, open `HTNCMA` under Market Analyzer
   Columns, and compile with **F5**. Resolve any compile errors before use.
4. From the Control Center, open **New > Market Analyzer**. Right-click inside
   it and choose **Columns**. Add **HTNCMA** directly from the available list.
   You can rename its header, for example to "Net change".
5. Add instruments and connect to their market data. The cell updates when
   last-trade events arrive for that instrument.

This is a custom Market Analyzer column. Do not install it in Indicators or
select the generic Indicator column to load it. No template is needed or
included. NinjaTrader's [Working with Columns guide](https://ninjatrader.com/support/helpguides/nt8/working_with_columns.htm)
explains the column controls.

## Settings

Under **Colors**:

| Setting | Used when |
| --- | --- |
| Up under 1% | The price is above the prior close by less than 1%. A price exactly at the prior close also uses this color. |
| Up 1% to 2% | Up at least 1% but less than 2%. |
| Up 2% and more | Up 2% or more. |
| Down under 1% | Below the prior close by less than 1%. |
| Down 1% to 2% | Down at least 1% but less than 2%. |
| Down 2% and more | Down 2% or more. |

The 1% and 2% thresholds are fixed in the source. A saved Market Analyzer or
workspace from an earlier version without these settings opens with the
default colors.

## Limits

The prior close is the instrument's last close as your data provider reports
it. If the provider has not sent one, the cell stays empty. The column does not
calculate its own settlement or session close.

When the column starts, it fills in from the last known price. After that,
the cell refreshes on each last trade and when the prior close arrives; bid and
ask updates do not. When
trading stops, the last value stays on screen. A feed reset clears the cell
until the next trade.

Sorting by this column ranks the instruments by percent change, biggest gain
to biggest loss or the reverse.

## About the code

`OnMarketData` reads the last trade and the prior close, builds the text and
picks the color. The cell's value is the percent change, which is what the grid
sorts on; `Format` returns the text built beside it. A setup saved by an
earlier version, which stored the column as text, is switched back to a
number in `State.Configure`. The six color settings are stored as text in saved templates
and workspaces (the `...Serializable` properties), the usual NinjaScript way to
save a color. In `State.Configure` each color is copied into a frozen brush,
because the cell color is set from market data events and drawn by the grid.

The complete column source has no indicator-style NinjaScript-generated wrapper
section. Nothing has been removed from the bottom of the file.
