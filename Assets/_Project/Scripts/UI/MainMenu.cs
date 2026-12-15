using Ghaith.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ghaith.UI
{
    /// <summary>Main menu: Play, Continue, Settings, Credits, Exit.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private string firstLevel = "10_AncientForest";
        [SerializeField] private Texture2D background;

        public void Configure(string level, Texture2D bg) { firstLevel = level; background = bg; }

        private VisualElement _root;
        private VisualElement _menu;
        private VisualElement _sub;

        private static readonly string[] LevelScenes =
        {
            "10_AncientForest", "11_ValleyOfPlants", "12_RootCave",
            "13_LittleFarmer", "14_TreeOfLife", "15_RestoredWorld"
        };

        private void Awake()
        {
            var doc = GetComponent<UIDocument>();
            if (doc.panelSettings == null) doc.panelSettings = UIFactory.LoadPanelSettings();
            _root = doc.rootVisualElement;
            _root.style.flexGrow = 1;
            UIFactory.ApplyArabic(_root);
            if (background != null)
            {
                _root.style.backgroundImage = new StyleBackground(background);
                _root.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop;
            }
            GameInput.UIBlocking = true;
            GameInput.SetCursorFree(true);
            Time.timeScale = 1f;
            AudioListener.volume = PlayerPrefs.GetFloat("master_volume", 1f);
            BuildMenu();
        }

        private void BuildMenu()
        {
            _menu = new VisualElement();
            _menu.style.position = Position.Absolute;
            _menu.style.right = 120;
            _menu.style.width = 560;
            _menu.style.justifyContent = Justify.Center;
            _menu.style.top = 90;
            _menu.style.bottom = 90;
            _menu.style.paddingLeft = _menu.style.paddingRight = 40;
            _menu.style.backgroundColor = new Color(0.06f, 0.14f, 0.08f, 0.62f);
            _menu.style.borderTopLeftRadius = _menu.style.borderTopRightRadius =
                _menu.style.borderBottomLeftRadius = _menu.style.borderBottomRightRadius = 28;

            var title = UIFactory.Text("غيث", 110, UIFactory.Gold, TextAnchor.MiddleRight, true);
            title.style.marginBottom = 0;
            var subtitle = UIFactory.Text("سر شجرة الحياة", 44, UIFactory.TextLight, TextAnchor.MiddleRight, true);
            subtitle.style.marginBottom = 30;
            _menu.Add(title);
            _menu.Add(subtitle);

            _menu.Add(UIFactory.Button("ابدأ مغامرة جديدة", NewGame, UIFactory.Green, UIFactory.TextLight, 30));
            var cont = UIFactory.Button("استكمال", Continue, UIFactory.GreenDark, UIFactory.TextLight, 30);
            cont.SetEnabled(GameProgress.HasSave);
            _menu.Add(cont);
            _menu.Add(UIFactory.Button("الإعدادات", ShowSettings, UIFactory.Panel, UIFactory.TextLight, 28));
            _menu.Add(UIFactory.Button("عن اللعبة", ShowCredits, UIFactory.Panel, UIFactory.TextLight, 28));
            _menu.Add(UIFactory.Button("خروج", Quit, new Color(0.35f, 0.3f, 0.25f, 0.9f), UIFactory.TextLight, 28));
            _root.Add(_menu);
        }

        private void NewGame()
        {
            GameProgress.ResetAll();
            SceneLoader.Load(firstLevel);
        }

        private void Continue()
        {
            int level = Mathf.Clamp(GameProgress.Data.highestUnlockedLevel, 1, LevelScenes.Length);
            // fall back to the furthest level that is actually built
            for (int i = level - 1; i >= 0; i--)
            {
                if (Application.CanStreamedLevelBeLoaded(LevelScenes[i])) { SceneLoader.Load(LevelScenes[i]); return; }
            }
            SceneLoader.Load(firstLevel);
        }

        private void ShowSettings()
        {
            var card = OpenSub("الإعدادات");
            card.Add(SliderRow("الصوت العام", "master_volume", 1f, v => AudioListener.volume = v));
            card.Add(SliderRow("الموسيقى", "music_volume", 0.8f, v => AudioCue.MusicVolume = v));
            card.Add(SliderRow("المؤثرات الصوتية", "sfx_volume", 0.8f, null));
            card.Add(SliderRow("حساسية الماوس", "mouse_sensitivity", 2f, null, 0.2f, 6f));

            card.Add(UIFactory.Text("جودة الرسومات", 24, UIFactory.TextDark));
            var names = QualitySettings.names;
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.RowReverse;
            row.style.flexWrap = Wrap.Wrap;
            for (int i = 0; i < names.Length; i++)
            {
                int q = i;
                var b = UIFactory.Button(names[i], () => QualitySettings.SetQualityLevel(q, true),
                    QualitySettings.GetQualityLevel() == i ? UIFactory.Green : new Color(0.8f, 0.78f, 0.7f),
                    UIFactory.TextDark, 18);
                b.style.minHeight = 40;
                b.style.marginLeft = 6;
                row.Add(b);
            }
            card.Add(row);
            card.Add(UIFactory.Text("اللغة: العربية (الإنجليزية قريبًا)", 20, new Color(0.35f, 0.35f, 0.3f)));
        }

        private VisualElement SliderRow(string label, string key, float def, System.Action<float> apply, float min = 0f, float max = 1f)
        {
            var row = new VisualElement();
            row.Add(UIFactory.Text(label, 24, UIFactory.TextDark));
            var s = new Slider(min, max) { value = PlayerPrefs.GetFloat(key, def) };
            s.RegisterValueChangedCallback(e =>
            {
                PlayerPrefs.SetFloat(key, e.newValue);
                apply?.Invoke(e.newValue);
            });
            row.Add(s);
            return row;
        }

        private void ShowCredits()
        {
            var card = OpenSub("عن اللعبة");
            card.Add(UIFactory.Text("غيث: سر شجرة الحياة — لعبة مغامرة تعليمية من مشروع غراس.", 24, UIFactory.TextDark));
            card.Add(UIFactory.Text("فريق غراس", 26, UIFactory.GreenDark, TextAnchor.MiddleRight, true));
            card.Add(UIFactory.Text("اتعلم إزاي النباتات بتعيش، وليه بتدبل، وإزاي تنقذها.", 22, UIFactory.TextDark));
        }

        private VisualElement OpenSub(string title)
        {
            _sub?.RemoveFromHierarchy();
            _sub = UIFactory.FullScreen(true);
            var card = UIFactory.Box(UIFactory.PanelLight, 24, 34);
            card.style.width = 700;
            card.Add(UIFactory.Text(title, 36, UIFactory.GreenDark, TextAnchor.MiddleRight, true));
            var body = new VisualElement();
            card.Add(body);
            var back = UIFactory.Button("رجوع", () => { _sub.RemoveFromHierarchy(); _sub = null; PlayerPrefs.Save(); },
                UIFactory.Green, UIFactory.TextLight, 24);
            card.Add(back);
            _sub.Add(card);
            _root.Add(_sub);
            // body is returned so callers add content above the back button
            return body;
        }

        private void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
