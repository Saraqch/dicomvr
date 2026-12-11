using System;
using System.Collections.Generic;
using DicomVR.Core.Domain.Imaging;
using DicomVR.Unity.App;
using UnityEngine.UIElements;

namespace DicomVR.Unity.Ui
{
    /// <summary>Base of the six screens: a panel on the left and the images on the right.</summary>
    public abstract class Screen
    {
        private readonly List<Action> _onClose = new List<Action>();

        protected AppMain App { get; private set; }

        protected AppState State => App.State;

        protected Kit Kit { get; private set; }

        /// <summary>Panel on the left.</summary>
        protected VisualElement Side { get; private set; }

        /// <summary>Area of the images.</summary>
        protected VisualElement Main { get; private set; }

        public static Screen Create(int tab)
        {
            switch (tab)
            {
                case 0: return new StudyScreen();
                case 1: return new MultiplanarScreen();
                case 2: return new VolumeScreen();
                case 3: return new SegmentationScreen();
                case 4: return new PlanningScreen();
                default: return new VirtualRealityScreen();
            }
        }

        public void Open(AppMain app, Kit kit, VisualElement body)
        {
            App = app;
            Kit = kit;
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.width = 320;
            scroll.style.flexShrink = 0;
            scroll.style.backgroundColor = kit.Theme.Panel;
            scroll.style.borderRightWidth = 1;
            scroll.style.borderRightColor = kit.Theme.Border;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            Side = scroll.contentContainer;
            Side.style.paddingLeft = Side.style.paddingRight = 14;
            Side.style.paddingTop = 6;
            Side.style.paddingBottom = 10;
            body.Add(scroll);
            Main = kit.Row();
            Main.style.flexGrow = 1;
            Main.style.flexBasis = 0;
            body.Add(Main);
            Build();
        }

        public void Close()
        {
            OnClose();
            foreach (var action in _onClose)
            {
                action();
            }
        }

        public virtual void Update()
        {
        }

        protected abstract void Build();

        protected virtual void OnClose()
        {
        }

        protected void WhenClosed(Action action) => _onClose.Add(action);

        /// <summary>View of one axis with its slider (HU-03).</summary>
        protected SlicePane AddSlice(VisualElement parent, SliceAxis axis)
        {
            var box = Kit.Box();
            box.style.flexGrow = 1;
            box.style.flexBasis = 0;
            var pane = new SlicePane(Kit, State, axis);
            box.Add(pane);
            if (State.HasStudy)
            {
                var view = new SliceView(State.Volume.Geometry, axis);
                view.Locate(State.Cursor, out _, out _, out var slice);
                var slider = new SliderInt(0, view.SliceCount - 1) { value = slice };
                slider.style.marginLeft = slider.style.marginRight = 8;
                slider.style.height = 24;
                slider.style.flexShrink = 0;
                slider.Q("unity-tracker").style.backgroundColor = Kit.Theme.Border;
                slider.Q("unity-dragger").style.backgroundColor = Kit.Theme.Accent;
                slider.RegisterValueChangedCallback(e =>
                {
                    view.Locate(State.Cursor, out var x, out var y, out _);
                    State.SetCursor(view.VoxelAt((int)x, (int)y, e.newValue));
                });
                void Follow()
                {
                    view.Locate(State.Cursor, out _, out _, out var current);
                    slider.SetValueWithoutNotify(current);
                }

                State.SlicesChanged += Follow;
                WhenClosed(() => State.SlicesChanged -= Follow);
                box.Add(slider);
            }

            parent.Add(box);
            return pane;
        }

        protected ScenePane AddScene(VisualElement parent, string title = "Volumen 3D")
        {
            var pane = new ScenePane(Kit, App.Orbit, App.Scene, title);
            parent.Add(pane);
            return pane;
        }

        protected VisualElement Column(VisualElement parent)
        {
            var c = Kit.Box();
            c.style.flexGrow = 1;
            c.style.flexBasis = 0;
            parent.Add(c);
            return c;
        }
    }
}
