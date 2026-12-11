using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace DicomVR.Unity.Ui
{
    /// <summary>Small set of controls with the look of the application.</summary>
    public sealed class Kit
    {
        private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");

        public Kit(Theme theme)
        {
            Theme = theme;
        }

        public Theme Theme { get; }

        public static string Number(double value, int decimals = 1) =>
            value.ToString("N" + decimals, Spanish).Replace("-", "−");

        public static string Point(DicomVR.Core.Domain.Math.Vector3d p) =>
            $"({Number(p.X)}; {Number(p.Y)}; {Number(p.Z)})";

        public VisualElement Box(FlexDirection direction = FlexDirection.Column)
        {
            var e = new VisualElement();
            e.style.flexDirection = direction;
            return e;
        }

        public VisualElement Row() => Box(FlexDirection.Row);

        public VisualElement Card()
        {
            var e = Box();
            Frame(e, Theme.Field, Theme.Border);
            e.style.paddingLeft = e.style.paddingRight = 10;
            e.style.paddingTop = e.style.paddingBottom = 6;
            e.style.marginBottom = 10;
            return e;
        }

        public Label Text(string text, float size = 15, Color? color = null, bool bold = false)
        {
            var l = new Label(text);
            l.style.fontSize = size;
            l.style.color = color ?? Theme.Text;
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.marginLeft = l.style.marginRight = l.style.paddingLeft = l.style.paddingRight = 0;
            l.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
            return l;
        }

        public Label Section(string text)
        {
            var l = Text(text, 14, Theme.Muted, true);
            l.style.marginTop = 10;
            l.style.marginBottom = 6;
            return l;
        }

        /// <summary>Line with a name on the left and a value on the right.</summary>
        public VisualElement Pair(string name, string value)
        {
            var row = Row();
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.marginBottom = 3;
            row.Add(Text(name, 14, Theme.Muted));
            var v = Text(value, 14, null, true);
            v.style.unityTextAlign = TextAnchor.MiddleRight;
            v.style.flexShrink = 1;
            v.style.marginLeft = 8;
            row.Add(v);
            return row;
        }

        public Button Button(string text, Action onClick, bool primary = false)
        {
            var b = new Button(onClick) { text = text };
            b.style.fontSize = 15;
            b.style.height = 36;
            b.style.marginLeft = b.style.marginRight = 0;
            b.style.marginBottom = 8;
            b.style.flexGrow = 1;
            b.style.flexBasis = 0;
            b.style.flexShrink = 0;
            Paint(b, primary);
            b.style.unityFontStyleAndWeight = primary ? FontStyle.Bold : FontStyle.Normal;
            return b;
        }

        /// <summary>Full-width button for vertical panels.</summary>
        public Button WideButton(string text, Action onClick, bool primary = false)
        {
            var b = Button(text, onClick, primary);
            b.style.flexGrow = 0;
            b.style.flexBasis = StyleKeyword.Auto;
            return b;
        }

        public void Paint(Button b, bool selected)
        {
            Frame(b, selected ? Theme.Accent : Theme.Panel, selected ? Theme.Accent : Theme.Border);
            b.style.color = selected ? Color.white : Theme.Text;
        }

        public VisualElement Segments(string[] options, int selected, Action<int> onChange)
        {
            var row = Row();
            row.style.marginBottom = 4;
            var buttons = new Button[options.Length];
            for (var n = 0; n < options.Length; n++)
            {
                var index = n;
                buttons[n] = Button(options[n], () =>
                {
                    for (var m = 0; m < buttons.Length; m++)
                    {
                        Paint(buttons[m], m == index);
                    }

                    onChange(index);
                });
                buttons[n].style.fontSize = 14;
                buttons[n].style.marginRight = n < options.Length - 1 ? 4 : 0;
                Paint(buttons[n], n == selected);
                row.Add(buttons[n]);
            }

            return row;
        }

        public SliderRow Slider(string name, double low, double high, double value, Func<double, string> format, Action<double> onChange)
        {
            var row = new SliderRow(this, name, low, high, value, format);
            row.Slider.RegisterValueChangedCallback(e => onChange(e.newValue));
            return row;
        }

        public TextField Field(string value)
        {
            var f = new TextField { value = value };
            f.style.marginLeft = f.style.marginRight = 0;
            f.style.marginBottom = 8;
            var input = f.Q(className: "unity-base-text-field__input") ?? f;
            Frame(input, Theme.Field, Theme.Border);
            input.style.color = Theme.Text;
            input.style.fontSize = 15;
            input.style.height = 34;
            input.style.paddingLeft = 8;
            f.textSelection.cursorColor = Theme.Text;
            return f;
        }

        /// <summary>Coloured message box.</summary>
        public VisualElement Notice(string title, string text, Color color)
        {
            var e = Box();
            Frame(e, Color.Lerp(Theme.Panel, color, 0.14f), color);
            e.style.paddingLeft = e.style.paddingRight = 10;
            e.style.paddingTop = e.style.paddingBottom = 8;
            e.style.marginBottom = 10;
            if (!string.IsNullOrEmpty(title))
            {
                e.Add(Text(title, 16, color, true));
            }

            if (!string.IsNullOrEmpty(text))
            {
                e.Add(Text(text, 14));
            }

            return e;
        }

        public static void Frame(VisualElement e, Color background, Color border)
        {
            e.style.backgroundColor = background;
            e.style.borderTopColor = e.style.borderBottomColor = e.style.borderLeftColor = e.style.borderRightColor = border;
            e.style.borderTopWidth = e.style.borderBottomWidth = e.style.borderLeftWidth = e.style.borderRightWidth = 1;
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = 5;
            e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = 5;
        }
    }

    /// <summary>Slider with its name and value on top.</summary>
    public sealed class SliderRow : VisualElement
    {
        private readonly Label _value;
        private readonly Func<double, string> _format;

        public SliderRow(Kit kit, string name, double low, double high, double value, Func<double, string> format)
        {
            _format = format;
            style.marginBottom = 8;
            style.flexShrink = 0;
            var top = kit.Row();
            top.style.justifyContent = Justify.SpaceBetween;
            top.Add(kit.Text(name, 14, kit.Theme.Muted));
            _value = kit.Text(format(value), 14, null, true);
            top.Add(_value);
            Add(top);
            Slider = new Slider((float)low, (float)high) { value = (float)value };
            Slider.style.marginLeft = Slider.style.marginRight = 0;
            var track = Slider.Q("unity-tracker");
            track.style.backgroundColor = kit.Theme.Border;
            track.style.borderTopWidth = track.style.borderBottomWidth = 0;
            Slider.Q("unity-dragger").style.backgroundColor = kit.Theme.Accent;
            Slider.RegisterValueChangedCallback(e => _value.text = _format(e.newValue));
            Add(Slider);
        }

        public Slider Slider { get; }

        public void Show(double value)
        {
            Slider.SetValueWithoutNotify((float)value);
            _value.text = _format(value);
        }
    }
}
