# HTTextBoxBindDemo

[Back to the script directory](../README.md) | [View the source](HTTextBoxBindDemo.cs)

An indicator example showing an editable text box on a chart. The box and a
script property stay connected: typing updates the property, and changing the
property in code updates the displayed text.

## What it shows

- A small text box near the upper-right of the chart, initially containing `44`.
- During real-time updates, the bar's range in ticks replaces the displayed text.
- You can type into the box. The next real-time calculation replaces what you
  typed with the bar's range again.

The example demonstrates communication between a chart control and indicator
code. It does not place orders or use the entered value to make trading decisions.

## Install and use

Requires NinjaTrader 8 Desktop. No HTech product is required.

1. Save the complete [HTTextBoxBindDemo.cs](HTTextBoxBindDemo.cs)
   source file, including its generated section.
2. Place it in `Documents\NinjaTrader 8\bin\Custom\Indicators` within the
   Documents folder used by your NinjaTrader installation. If this indicator
   is already installed, replace that file instead of adding another copy.
3. Open NinjaTrader's NinjaScript Editor, open `HTTextBoxBindDemo`, and compile
   with **F5**. Resolve any reported compile errors before adding it to a chart.
4. Open a chart's Indicators window, add `HTTextBoxBindDemo`, and apply it.
5. Click the box and type a number. With live or playback updates, watch it
   change to the bar's range when the next calculation occurs.

## Settings and limits

The standard **Calculate** setting controls updates. The default, **On bar
close**, updates the box when a bar closes in real time. **On price change**
updates it with each price change. Historical loading does not populate the
box with bar ranges.

The box's size, position and initial text are set in the code. There are no
custom settings for them, and typed text is not saved when the indicator reloads.

Ordinary digit, decimal-point and minus-key input is handled by the example.
Letters and spaces, with or without Shift, are blocked to keep them from
opening the chart's instrument selector; Ctrl and Alt shortcuts such as copy and
paste still work. This is not complete numeric validation: pasted text, other
punctuation keys and Shift-symbols are not filtered, and repeated decimal
points or minus signs can still produce an invalid number.

## About the code

`BoxText` is the string property connected to the text box. The indicator reads
or changes that property instead of accessing the chart control from
`OnBarUpdate`. The binding works in both directions.

When adapting the example, validate the string before treating it as a number,
for example with `double.TryParse`. Remove or replace the bar-range assignment
in `OnBarUpdate` if you want user-entered text to remain until the user changes it.

Comments explain the binding and keyboard handling. The complete source also
retains NinjaTrader's automatically generated section.

## Original discussion

Edge posted this example in
[When is myTextBox.Text no longer null?](https://discourse.ninjatrader.com/t/when-is-mytextbox-text-no-longer-null/7546/15).
The answer explains why a chart control may not exist when indicator code first
runs and demonstrates communicating through a bound property.
