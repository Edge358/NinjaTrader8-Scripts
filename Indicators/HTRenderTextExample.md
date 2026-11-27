# HTRenderTextExample

[Back to the script directory](../README.md) | [View the source](HTRenderTextExample.cs)

An indicator example showing how to draw a line and text directly on a chart
with `OnRender`. It compares two ways to display the same text: `DrawText`
and `DrawTextLayout`.

## What it shows

- A dashed red line.
- Two copies of `Test String`, one drawn with each text-rendering method.
- A configurable font and a shared style for the line and text color.

The text is drawn on the chart canvas. It is not an editable text box and does
not display a trading signal. The sample string is set in the code.

## Install and use

Requires NinjaTrader 8 Desktop. No HTech product is required.

1. Save the complete [HTRenderTextExample.cs](HTRenderTextExample.cs)
   source file, including its generated section.
2. Place it in `Documents\NinjaTrader 8\bin\Custom\Indicators` within the
   Documents folder used by your NinjaTrader installation. If this indicator
   is already installed, replace that file instead of adding another copy.
3. Open NinjaTrader's NinjaScript Editor, open `HTRenderTextExample`, and compile
   with **F5**. Resolve any reported compile errors before adding it to a chart.
4. Open a chart's Indicators window, add `HTRenderTextExample`, and apply it.

## Settings

Under **Settings**, the original example exposes:

| Setting | Purpose |
| --- | --- |
| `MyStroke` | Controls line color, width and dash style; the text uses the same color. |
| `MySimpleFont` | Controls the text font. The default is bold Arial at size 16. |

Both text examples display `Test String`. To use different text, change
`myString` in the source. Position and text-layout dimensions are also set
in the code rather than exposed as settings.

## About the code

`DrawText` draws into a specified rectangle. `DrawTextLayout` lets the example
measure the text and offset its position using those measurements.

The script creates its text format during configuration and releases it when
removed. A short-lived text layout is disposed after each draw. The stroke is
associated with the chart's render target in `OnRenderTargetChanged`.

The complete source includes NinjaTrader's generated section, using the
`HTRenderTextExample` name throughout.

## Original discussion

Edge posted the original class as `HTBlank` in
[DirectX Error on Workspace Switch](https://discourse.ninjatrader.com/t/directx-error-on-workspace-switch-d2derr-wrong-resource-domain-from-onrender-despite-sharpdx-best-practices/2964/6).

The collection uses the descriptive name `HTRenderTextExample` and the standard
Indicators namespace. The line and text drawing follows the posted example,
with two corrections: the line and text now land in the middle of the
indicator's own panel even when it is a lower panel or the chart shows a left
price scale, and the stroke setting's label reads `MyStroke` (it read
`MyStoke`; saved settings are unaffected).
