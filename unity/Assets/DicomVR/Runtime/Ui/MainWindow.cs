using DicomVR.Unity.App;
using UnityEngine;
using Screen = DicomVR.Unity.Ui.Screen;
using UnityEngine.UIElements;

namespace DicomVR.Unity.Ui
{
    /// <summary>Window of the application: tabs on top, one screen in the middle and a status bar.</summary>
    public sealed class MainWindow : MonoBehaviour
    {
        private static readonly string[] Tabs =
        {
            "Estudio", "Multiplanar", "Volumen 3D", "Segmentación", "Planificación", "Realidad virtual",
        };

        private AppMain _app;
        private UIDocument _document;
        private Theme _theme;
        private Screen _screen;
        internal Screen CurrentScreen => _screen;
        private Label _message;
        private string _text = "Abra un estudio para comenzar.";
        private bool _isError;
        private int _tab;

        public void Bind(AppMain app)
        {
            _app = app;
            _theme = Theme.Load();
            gameObject.SetActive(false);
            _document = gameObject.AddComponent<UIDocument>();
            _document.panelSettings = Resources.Load<PanelSettings>("DicomVrPanel");
            gameObject.SetActive(true);
            app.State.StudyChanged += Build;
            Build();
        }

        public void Open(int tab)
        {
            _tab = tab;
            if (!_isError)
            {
                _text = string.Empty;
            }

            Build();
        }

        public void SetLight(bool light)
        {
            if (_theme.IsLight != light)
            {
                _theme = _theme.Toggle();
                Build();
            }
        }

        public void ShowMessage(string text) => Show(text, false);

        public void ShowError(string text) => Show(text, true);

        private void Show(string text, bool error)
        {
            _text = text;
            _isError = error;
            _message.text = text;
            _message.style.color = error ? _theme.Danger : _theme.Text;
        }

        private void Build()
        {
            _screen?.Close();
            var kit = new Kit(_theme);
            var root = _document.rootVisualElement;
            root.Clear();
            root.style.flexGrow = 1;
            _app.Orbit.Background.backgroundColor = _theme.Background;

            var header = kit.Row();
            header.style.backgroundColor = _theme.Panel;
            header.style.alignItems = Align.Center;
            header.style.height = 54;
            header.style.flexShrink = 0;
            header.style.paddingLeft = header.style.paddingRight = 14;
            header.style.borderBottomWidth = 1;
            header.style.borderBottomColor = _theme.Border;
            var name = kit.Text("DicomVR", 22, null, true);
            name.style.marginRight = 22;
            header.Add(name);
            for (var n = 0; n < Tabs.Length; n++)
            {
                var index = n;
                var tab = new Button(() => Open(index)) { text = Tabs[n] };
                Kit.Frame(tab, n == _tab ? _theme.Accent : Color.clear, n == _tab ? _theme.Accent : Color.clear);
                tab.style.color = n == _tab ? Color.white : _app.State.HasStudy || n == 0 ? _theme.Text : _theme.Muted;
                tab.style.fontSize = 16;
                tab.style.height = 36;
                tab.style.paddingLeft = tab.style.paddingRight = 14;
                tab.style.marginLeft = tab.style.marginRight = 2;
                tab.style.unityFontStyleAndWeight = n == _tab ? FontStyle.Bold : FontStyle.Normal;
                tab.SetEnabled(n == 0 || _app.State.HasStudy);
                header.Add(tab);
            }

            var space = new VisualElement();
            space.style.flexGrow = 1;
            header.Add(space);
            var mode = kit.Button(_theme.IsLight ? "Modo oscuro" : "Modo claro", () => SetLight(!_theme.IsLight));
            mode.style.flexGrow = 0;
            mode.style.flexBasis = StyleKeyword.Auto;
            mode.style.marginBottom = 0;
            mode.style.paddingLeft = mode.style.paddingRight = 14;
            header.Add(mode);
            root.Add(header);

            var body = kit.Row();
            body.style.flexGrow = 1;
            body.style.flexBasis = 0;
            root.Add(body);

            var status = kit.Row();
            status.style.backgroundColor = _theme.Panel;
            status.style.alignItems = Align.Center;
            status.style.justifyContent = Justify.SpaceBetween;
            status.style.height = 34;
            status.style.flexShrink = 0;
            status.style.paddingLeft = status.style.paddingRight = 14;
            status.style.borderTopWidth = 1;
            status.style.borderTopColor = _theme.Border;
            _message = kit.Text(string.Empty, 14);
            status.Add(_message);
            status.Add(kit.Text("Herramienta de planificación, no de diagnóstico", 14, _theme.Muted));
            root.Add(status);
            Show(_text, _isError);

            _screen = Screen.Create(_app.State.HasStudy ? _tab : 0);
            _screen.Open(_app, kit, body);
        }

        private void Update() => _screen?.Update();
    }
}
