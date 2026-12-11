# NinjaTrader 8 Scripts

A collection of NinjaTrader 8 scripts, coding examples and practical guides by Edge. Each script
has its own guide explaining what it does, how to use it, and its limitations.

## Ready to use

Tools to keep on your charts or in your Market Analyzer.

| Script | Kind | Purpose | Code | Guide |
| --- | --- | --- | --- | --- |
| HTPLwBLTimer | Indicator | Show a price line, bar countdown and data-timestamp lag on a chart. | [Code](Indicators/HTPLwBLTimer.cs) | [Guide](Indicators/HTPLwBLTimer.md) |
| HTFFNews | Indicator | Filter a weekly news calendar and show event lines and labels on a chart. | [Code](Indicators/HTFFNews.cs) | [Guide](Indicators/HTFFNews.md) |
| HTOBSRecordingExample | Indicator | Resume OBS for the selected instrument across accounts; pause after all matching positions are flat. Needs HTOBSMisc. | [Code](Indicators/HTOBSRecordingExample.cs) | [Guide](Indicators/HTOBSRecordingExample.md) |
| HTOBSMisc | Add-on | Required OBS helper for HTOBSRecordingExample. | [Code](AddOns/HTOBSMisc.cs) | [Guide](AddOns/HTOBSMisc.md) |
| HTLagMA | Market Analyzer column | Show feed lag during trading, `EC` during a scheduled closure, and `NC` while waiting for a reading. | [Code](MarketAnalyzerColumns/HTLagMA.cs) | [Guide](MarketAnalyzerColumns/HTLagMA.md) |
| HTNCMA | Market Analyzer column | Show percent and point change from the prior close, with settable colors for dark or light grids. | [Code](MarketAnalyzerColumns/HTNCMA.cs) | [Guide](MarketAnalyzerColumns/HTNCMA.md) |
| HTConnectionMA | Market Analyzer column | Turn red when a connection or its price feed drops and pink when NinjaTrader's historical data server does, with a running count; yellow for a few minutes once everything is back. Needs HTConnectionWatch. | [Code](MarketAnalyzerColumns/HTConnectionMA.cs) | [Guide](MarketAnalyzerColumns/HTConnectionMA.md) |
| HTConnectionWatch | Add-on | Required helper for HTConnectionMA: remembers every connection drop from the moment NinjaTrader starts. | [Code](AddOns/HTConnectionWatch.cs) | [Guide](AddOns/HTConnectionWatch.md) |
| HTColorNamesPrototype | Add-on | Pick colors by name under each color setting in the newer NinjaTrader color palette. | [Code](AddOns/HTColorNamesPrototype.cs) | [Guide](AddOns/HTColorNamesPrototype.md) |

## Coding examples

Small scripts that show how to do one thing in NinjaScript, to read and copy
into your own code.

| Script | Kind | Purpose | Code | Guide |
| --- | --- | --- | --- | --- |
| HTPriceMarkerExample | Indicator | Draw custom price markers on the chart's right-hand price scale. | [Code](Indicators/HTPriceMarkerExample.cs) | [Guide](Indicators/HTPriceMarkerExample.md) |
| HTTextBoxBindDemo | Indicator | Connect an editable chart text box to an indicator property. | [Code](Indicators/HTTextBoxBindDemo.cs) | [Guide](Indicators/HTTextBoxBindDemo.md) |
| HTRenderTextExample | Indicator | Draw a line and compare two ways of rendering text on a chart. | [Code](Indicators/HTRenderTextExample.cs) | [Guide](Indicators/HTRenderTextExample.md) |

### For HT product users

Sample strategies that read every value an HT product exposes, so you can use
those values in your own strategies. They place no orders. Each one needs its
HT product installed; without it, the file stops every NinjaScript from
compiling, so remove the sample if you remove the product.

| Script | Kind | Purpose | Code | Guide |
| --- | --- | --- | --- | --- |
| HTPriceTimesPlusReadValues | Strategy | Read and print every level Price Times Plus exposes. | [Code](Strategies/HTProducts/HTPriceTimesPlusReadValues.cs) | [Guide](Strategies/HTProducts/HTPriceTimesPlusReadValues.md) |
| HTVPSessionsReadValues | Strategy | Read and print every level VP Sessions exposes. | [Code](Strategies/HTProducts/HTVPSessionsReadValues.cs) | [Guide](Strategies/HTProducts/HTVPSessionsReadValues.md) |
| HTVwapPlusReadValues | Strategy | Read and print every level VWAP Plus exposes. | [Code](Strategies/HTProducts/HTVwapPlusReadValues.cs) | [Guide](Strategies/HTProducts/HTVwapPlusReadValues.md) |
| HTSupplyDemandMTFReadValues | Strategy | Read and print the newest supply and demand zones Supply Demand MTF exposes. | [Code](Strategies/HTProducts/HTSupplyDemandMTFReadValues.cs) | [Guide](Strategies/HTProducts/HTSupplyDemandMTFReadValues.md) |
| HTTrendsMTFReadValues | Strategy | Read and print the swings and nearest trend lines Trends MTF exposes. | [Code](Strategies/HTProducts/HTTrendsMTFReadValues.cs) | [Guide](Strategies/HTProducts/HTTrendsMTFReadValues.md) |
| HTSwingsMTFReadValues | Strategy | Read and print the newest swing high and low Swings MTF exposes. | [Code](Strategies/HTProducts/HTSwingsMTFReadValues.cs) | [Guide](Strategies/HTProducts/HTSwingsMTFReadValues.md) |
| HTVPOrderFlowReadValues | Strategy | Read and print the POC, VWAP, value area and midpoint VP Order Flow exposes for every bar. | [Code](Strategies/HTProducts/HTVPOrderFlowReadValues.cs) | [Guide](Strategies/HTProducts/HTVPOrderFlowReadValues.md) |
| HTCumDeltaReadValues | Strategy | Read and print the delta, volume, buys, sells and running totals Cumulative Delta exposes for every bar. | [Code](Strategies/HTProducts/HTCumDeltaReadValues.cs) | [Guide](Strategies/HTProducts/HTCumDeltaReadValues.md) |

## Practical guides

| Guide | Purpose |
| --- | --- |
| [Clock synchronization](Indicators/ClockSynchronization.md) | Check Windows time settings before interpreting timestamp-lag readings. |

## Folder layout

Files are grouped by NinjaTrader category: `Indicators`, `Strategies`,
`MarketAnalyzerColumns`, and `AddOns`. Each script's guide and pictures sit
beside it and share its name, so they sort together.

Scripts that need one of the HT products from [htech.net](https://www.htech.net)
sit in an `HTProducts` folder inside their category, such as
`Strategies/HTProducts`.

## Installing a script

1. Open NinjaTrader and its NinjaScript Editor.
2. Copy the script's `.cs` file into the matching folder under
   `Documents\NinjaTrader 8\bin\Custom`, using NinjaTrader's Documents
   location:

   | Script category | Destination under Custom |
   | --- | --- |
   | Indicator | `Indicators` |
   | Strategy | `Strategies` |
   | Market Analyzer column | `MarketAnalyzerColumns` |
   | Add-on/helper | `AddOns` |

3. With the editor open, NinjaTrader compiles the new file on its own. If
   nothing happens, press **F5** in the editor.

Copy the `.cs` file only, not its guide, pictures or the collection folder.
Follow its guide for setup.

## Reading the examples

Start with a script's guide for installation, usage, and the forum post it
came from, where there is one. Code comments explain the implementation.

## Credit and terms

By Edge358 · [htech.net](https://www.htech.net) ·
[YouTube](https://www.youtube.com/@HtechNet) ·
[This collection](https://github.com/Edge358/NinjaTrader8-Scripts)

Free for personal use. Do not resell or republish without credit.
