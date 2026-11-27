# HTPriceMarkerExample

[Back to the script directory](../README.md) | [View the source](HTPriceMarkerExample.cs)

A small indicator example showing how to draw custom price markers on the
right-hand price scale. It illustrates drawing and labeling, not a trading signal.

![Chart example with a gold close marker and a blue plot marker on the right-hand price scale.](HTPriceMarkerExample.png)

*Original chart picture from the linked forum post.*

## What it shows

- A gold marker at the close of the last visible bar.
- A plot line six ticks above the close, with a matching price marker. The
  default plot color is DodgerBlue.
- Markers that follow the last visible bar when you scroll back through a chart.

The example hides the data series' normal price marker and its own normal plot
marker so they do not cover the custom markers. Other indicators' price markers
are separate and can still draw over this example.

## Install and use

Requires NinjaTrader 8 Desktop. This example uses the platform's included
chart-drawing libraries and does not require an HTech product.

1. Save the complete [HTPriceMarkerExample.cs](HTPriceMarkerExample.cs)
   source file, including its generated section.
2. Place it in `Documents\NinjaTrader 8\bin\Custom\Indicators` within the
   Documents folder used by your NinjaTrader installation. If this indicator
   is already installed, replace that file instead of adding another copy.
3. Open NinjaTrader's NinjaScript Editor, open `HTPriceMarkerExample`, and compile
   with **F5**. Resolve any reported compile errors before adding it to a chart.
4. Open a chart's Indicators window, add `HTPriceMarkerExample`, and apply it.
   Use the right-hand price scale.

## Settings and limits

The example uses NinjaTrader's standard indicator and plot settings. Its `Line`
plot controls the plot color, which the custom plot marker also uses.

The six-tick offset and gold close-marker color are set in the code. There are
no custom settings for them. The marker font comes from the chart's label font
and follows a change to it.

The drawing assumes a right-hand price scale. Add it once per chart: two copies
share the one data series price marker, so removing them can leave it off. It
does not put its markers above other indicators' markers. On a historical view, the gold marker represents the
last visible bar's close, not necessarily the current market price.

## About the code

Comments explain how the example hides the normal markers, draws on the price
scale, and manages drawing resources. The script records the data series
marker's previous setting once, in two read-only settings saved with the
workspace (the **Data series price marker** group), so it can restore it when
removed, even after the workspace was saved and reopened. They are shown
rather than hidden because NinjaTrader's internal copy of an indicator leaves
out hidden properties. One limit: an indicator template or saved default
carries that record. Applied to a chart where you had the price marker off,
removing the indicator turns it on.

The complete source retains NinjaTrader's generated section. The hand-written
indicator above it contains the example's drawing behavior.

## Original discussion

This example was posted by Edge in the NinjaTrader forum discussion
[Is it possible to draw pricemarkers from OnRender that are above all other price markers?](https://discourse.ninjatrader.com/t/is-it-possible-to-draw-pricemarkers-from-onrender-that-are-above-all-other-price-markers/7678/6).
The post includes the original explanation, example code, and a chart picture.
