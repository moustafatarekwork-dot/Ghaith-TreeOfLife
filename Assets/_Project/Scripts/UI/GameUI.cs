using System;
using System.Collections.Generic;
using Ghaith.Core;
using Ghaith.Dialogue;
using Ghaith.Missions;
using Ghaith.Plants;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Ghaith.UI
{
    /// <summary>
    /// In-game interface: mission HUD, seed counter, interaction prompt, Ghaith dialogue,
    /// plant inspection + diagnosis, reward popup, pause menu and level-complete screen.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class GameUI : MonoBehaviour
    {
        public static GameUI Instance { get; private set; }

        [SerializeField] private string mainMenuScene = "00_MainMenu";
        [SerializeField] private bool showSeedCounter = true;
        [SerializeField] private float missionTop = 24f;
        [SerializeField] private float promptBottom = 60f;

        public void ConfigureLayout(bool seedCounter, float mission, float prompt)
        {
            showSeedCounter = seedCounter; missionTop = mission; promptBottom = prompt;
        }

        private Label _toast;
        private float _toastUntil;

        private VisualElement _root;
        private Label _missionTitle;
        private VisualElement _objectiveList;
        private VisualElement _missionBox;
        private Label _seedCounter;
        private VisualElement _prompt;
        private Label _promptLabel;

        private VisualElement _dialogue;
        private Label _dlgSpeaker;
        private Label _dlgText;
        private List<DialogueLine> _dlgLines;
        private int _dlgIndex;
        private Action _dlgDone;
        private int _dlgOpenedFrame;

        private VisualElement _overlay; // inspection / reward / pause / complete live here
        private int _modalCount;
        private bool _paused;

        private void Awake()
        {
            Instance = this;
            var doc = GetComponent<UIDocument>();
            if (doc.panelSettings == null) doc.panelSettings = UIFactory.LoadPanelSettings();
            _root = doc.rootVisualElement;
            _root.style.flexGrow = 1;
            _root.pickingMode = PickingMode.Ignore;
            UIFactory.ApplyArabic(_root);
            BuildHud();
            BuildDialogue();
            _overlay = UIFactory.FullScreen(false);
            _overlay.pickingMode = PickingMode.Ignore;
            _root.Add(_overlay);
            GameProgress.Changed += RefreshSeeds;
            RefreshSeeds();
        }

        private void Start() => UpdateBlocking();

        private void OnDestroy()
        {
            GameProgress.Changed -= RefreshSeeds;
            if (Instance == this) Instance = null;
            GameInput.UIBlocking = false;
        }

        // ---------------------------------------------------------------- HUD

        private void BuildHud()
        {
            // Mission panel — top right (natural reading start for Arabic, RTL)
            _missionBox = UIFactory.Box(UIFactory.Panel, 16, 18);
            _missionBox.style.position = Position.Absolute;
            _missionBox.style.top = missionTop;
            _missionBox.style.right = 24;
            _missionBox.style.width = 470;
            _missionBox.style.display = DisplayStyle.None;
            _missionTitle = UIFactory.Text("", 28, UIFactory.Gold, TextAnchor.MiddleRight, true);
            _objectiveList = new VisualElement();
            _missionBox.Add(_missionTitle);
            _missionBox.Add(_objectiveList);
            _root.Add(_missionBox);

            // Seed counter — top left
            var seeds = UIFactory.Box(UIFactory.Panel, 16, 14);
            seeds.style.position = Position.Absolute;
            seeds.style.top = 24;
            seeds.style.left = 24;
            _seedCounter = UIFactory.Text("", 26, UIFactory.TextLight, TextAnchor.MiddleCenter, true);
            seeds.Add(_seedCounter);
            var hint = UIFactory.Text("Esc إيقاف مؤقت", 16, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter);
            seeds.Add(hint);
            if (showSeedCounter) _root.Add(seeds);

            // short hint bubble (top centre) used for Ghaith's quick tips
            _toast = UIFactory.Text("", 26, UIFactory.TextDark, TextAnchor.MiddleCenter, true);
            _toast.style.position = Position.Absolute;
            _toast.style.top = 130;
            _toast.style.alignSelf = Align.Center;
            _toast.style.left = 460; _toast.style.right = 460;
            _toast.style.backgroundColor = UIFactory.PanelLight;
            _toast.style.paddingLeft = _toast.style.paddingRight = 24;
            _toast.style.paddingTop = _toast.style.paddingBottom = 12;
            _toast.style.borderTopLeftRadius = _toast.style.borderTopRightRadius =
                _toast.style.borderBottomLeftRadius = _toast.style.borderBottomRightRadius = 22;
            _toast.style.borderTopWidth = _toast.style.borderBottomWidth = _toast.style.borderLeftWidth = _toast.style.borderRightWidth = 3;
            _toast.style.borderTopColor = _toast.style.borderBottomColor = _toast.style.borderLeftColor = _toast.style.borderRightColor = UIFactory.Gold;
            _toast.style.display = DisplayStyle.None;
            _toast.pickingMode = PickingMode.Ignore;
            _root.Add(_toast);

            // Interaction prompt — bottom centre
            _prompt = new VisualElement();
            _prompt.style.position = Position.Absolute;
            _prompt.style.bottom = promptBottom;
            _prompt.style.left = 0;
            _prompt.style.right = 0;
            _prompt.style.alignItems = Align.Center;
            _prompt.pickingMode = PickingMode.Ignore;
            var pbox = UIFactory.Box(UIFactory.Panel, 30, 22);
            _promptLabel = UIFactory.Text("", 28, UIFactory.TextLight, TextAnchor.MiddleCenter, true);
            pbox.Add(_promptLabel);
            _prompt.Add(pbox);
            _prompt.style.display = DisplayStyle.None;
            _root.Add(_prompt);
        }

        private void RefreshSeeds()
        {
            if (_seedCounter != null)
                _seedCounter.text = "البذور: " + GameProgress.Data.collectedSeeds.Count + " / 5";
        }

        public void ShowMission(string title, IReadOnlyList<MissionObjective> objectives)
        {
            _missionBox.style.display = string.IsNullOrEmpty(title) ? DisplayStyle.None : DisplayStyle.Flex;
            _missionTitle.text = title;
            _objectiveList.Clear();
            // keep the box short like the concept: the last finished step plus what is still open
            int lastDone = -1;
            for (int i = 0; i < objectives.Count; i++) if (objectives[i].done) lastDone = i;
            for (int i = 0; i < objectives.Count; i++)
            {
                var o = objectives[i];
                if (o.done && i != lastDone) continue;
                var l = UIFactory.Text((o.done ? "✔ " : "◯ ") + o.text, 22,
                    o.done ? new Color(0.6f, 0.9f, 0.6f) : UIFactory.TextLight);
                _objectiveList.Add(l);
            }
        }

        public void ShowPrompt(string text)
        {
            _promptLabel.text = text;
            _prompt.style.display = DisplayStyle.Flex;
        }

        public void HidePrompt() => _prompt.style.display = DisplayStyle.None;

        /// <summary>Show a short tip near the top of the screen for a few seconds.</summary>
        public void ShowToast(string text, float seconds = 3.2f)
        {
            _toast.text = text;
            _toast.style.display = DisplayStyle.Flex;
            _toastUntil = Time.unscaledTime + seconds;
        }

        // ---------------------------------------------------------------- Dialogue

        private void BuildDialogue()
        {
            _dialogue = new VisualElement();
            _dialogue.style.position = Position.Absolute;
            _dialogue.style.left = 160;
            _dialogue.style.right = 160;
            _dialogue.style.bottom = 40;
            _dialogue.style.flexDirection = FlexDirection.RowReverse; // portrait on the right (RTL)

            var portrait = new VisualElement();
            portrait.style.width = 150;
            portrait.style.height = 150;
            portrait.style.backgroundColor = UIFactory.Green;
            portrait.style.borderTopLeftRadius = portrait.style.borderTopRightRadius =
                portrait.style.borderBottomLeftRadius = portrait.style.borderBottomRightRadius = 75;
            portrait.style.borderTopWidth = portrait.style.borderBottomWidth =
                portrait.style.borderLeftWidth = portrait.style.borderRightWidth = 6;
            portrait.style.borderTopColor = portrait.style.borderBottomColor =
                portrait.style.borderLeftColor = portrait.style.borderRightColor = UIFactory.Gold;
            portrait.style.alignItems = Align.Center;
            portrait.style.justifyContent = Justify.Center;
            portrait.style.marginLeft = 16;
            var face = Resources.Load<Texture2D>("UI/GhaithPortrait");
            if (face != null)
            {
                portrait.style.backgroundImage = new StyleBackground(face);
                portrait.style.backgroundColor = new Color(0.82f, 0.9f, 0.78f);
            }
            else portrait.Add(UIFactory.Text("غيث", 34, UIFactory.TextLight, TextAnchor.MiddleCenter, true));

            var box = UIFactory.Box(UIFactory.PanelLight, 20, 26);
            box.style.flexGrow = 1;
            _dlgSpeaker = UIFactory.Text("", 26, UIFactory.GreenDark, TextAnchor.MiddleRight, true);
            _dlgText = UIFactory.Text("", 28, UIFactory.TextDark, TextAnchor.UpperRight);
            _dlgText.style.minHeight = 80;
            var next = UIFactory.Button("التالي ←", NextLine, UIFactory.Green, UIFactory.TextLight, 22);
            next.style.alignSelf = Align.FlexStart;
            next.style.minHeight = 46;
            var tip = UIFactory.Text("اضغط مسافة أو E للمتابعة", 16, new Color(0.3f, 0.3f, 0.3f), TextAnchor.MiddleRight);
            box.Add(_dlgSpeaker);
            box.Add(_dlgText);
            box.Add(next);
            box.Add(tip);

            _dialogue.Add(portrait);
            _dialogue.Add(box);
            _dialogue.style.display = DisplayStyle.None;
            _root.Add(_dialogue);
        }

        public bool DialogueOpen => _dialogue.style.display == DisplayStyle.Flex;

        public void ShowDialogue(DialogueSequence seq, Action onDone = null) =>
            ShowDialogue(seq != null ? seq.lines : new List<DialogueLine>(), onDone);

        public void ShowDialogue(List<DialogueLine> lines, Action onDone = null)
        {
            if (lines == null || lines.Count == 0) { onDone?.Invoke(); return; }
            _dlgLines = lines;
            _dlgIndex = 0;
            _dlgDone = onDone;
            _dlgOpenedFrame = Time.frameCount;
            _dialogue.style.display = DisplayStyle.Flex;
            PushModal();
            AudioCue.Play(AudioCue.Kind.Dialogue);
            RenderLine();
        }

        private void RenderLine()
        {
            var line = _dlgLines[_dlgIndex];
            _dlgSpeaker.text = line.speaker;
            _dlgText.text = line.text;
        }

        private void NextLine()
        {
            if (!DialogueOpen) return;
            _dlgIndex++;
            if (_dlgIndex < _dlgLines.Count) { AudioCue.Play(AudioCue.Kind.Dialogue); RenderLine(); return; }
            _dialogue.style.display = DisplayStyle.None;
            PopModal();
            var done = _dlgDone;
            _dlgDone = null;
            done?.Invoke();
        }

        // ---------------------------------------------------------------- Inspection

        public void ShowInspection(PlantCase c, Action<bool> onAnswer)
        {
            var dim = UIFactory.FullScreen(true);
            var card = UIFactory.Box(UIFactory.PanelLight, 24, 30);
            card.style.width = 900;

            card.Add(UIFactory.Text("فحص: " + c.plantName, 34, UIFactory.GreenDark, TextAnchor.MiddleRight, true));
            card.Add(ClueRow("الأوراق", c.leaves));
            card.Add(ClueRow("التربة", c.soil));
            if (!string.IsNullOrEmpty(c.roots)) card.Add(ClueRow("الجذور", c.roots));

            var q = UIFactory.Text(c.question, 28, UIFactory.TextDark, TextAnchor.MiddleRight, true);
            q.style.marginTop = 14;
            card.Add(q);

            var feedback = UIFactory.Text("", 24, UIFactory.TextDark);
            feedback.style.display = DisplayStyle.None;
            var answers = new VisualElement();
            var cont = UIFactory.Button("تمام، كمّل", null, UIFactory.GreenDark, UIFactory.TextLight, 24);
            cont.style.display = DisplayStyle.None;

            bool solved = false;
            foreach (var opt in c.options)
            {
                var o = opt;
                Button btn = null;
                btn = UIFactory.Button(o.text, () =>
                {
                    if (solved) return;
                    feedback.style.display = DisplayStyle.Flex;
                    feedback.text = o.feedback;
                    if (o.correct)
                    {
                        solved = true;
                        feedback.style.color = UIFactory.GreenDark;
                        btn.style.backgroundColor = UIFactory.Green;
                        cont.style.display = DisplayStyle.Flex;
                        AudioCue.Play(AudioCue.Kind.Correct);
                    }
                    else
                    {
                        feedback.style.color = UIFactory.Wrong;
                        btn.SetEnabled(false);
                        AudioCue.Play(AudioCue.Kind.Wrong);
                    }
                }, new Color(0.88f, 0.86f, 0.78f), UIFactory.TextDark, 24);
                answers.Add(btn);
            }
            card.Add(answers);
            card.Add(feedback);

            var close = UIFactory.Button("رجوع", null, new Color(0.6f, 0.6f, 0.55f), UIFactory.TextLight, 20);
            close.style.minHeight = 42;
            close.style.alignSelf = Align.FlexStart;

            cont.clicked += () => { CloseOverlay(dim); onAnswer?.Invoke(true); };
            close.clicked += () => { CloseOverlay(dim); if (solved) onAnswer?.Invoke(true); };

            card.Add(cont);
            card.Add(close);
            dim.Add(card);
            OpenOverlay(dim);
        }

        private static VisualElement ClueRow(string label, string value)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.RowReverse;
            row.style.marginTop = 6;
            var l = UIFactory.Text(label + ":", 24, UIFactory.GreenDark, TextAnchor.UpperRight, true);
            l.style.width = 130;
            l.style.flexShrink = 0;
            var v = UIFactory.Text(value, 24, UIFactory.TextDark, TextAnchor.UpperRight);
            v.style.flexGrow = 1;
            v.style.flexShrink = 1;
            row.Add(l);
            row.Add(v);
            return row;
        }

        // ---------------------------------------------------------------- Rewards & level end

        public void ShowReward(string title, string body, Action onClose = null)
        {
            var dim = UIFactory.FullScreen(true);
            var card = UIFactory.Box(UIFactory.PanelLight, 24, 34);
            card.style.width = 720;
            card.style.alignItems = Align.Center;
            var seed = new VisualElement();
            seed.style.width = seed.style.height = 110;
            seed.style.backgroundColor = UIFactory.Gold;
            seed.style.borderTopLeftRadius = seed.style.borderTopRightRadius =
                seed.style.borderBottomLeftRadius = seed.style.borderBottomRightRadius = 55;
            seed.style.marginBottom = 12;
            card.Add(seed);
            card.Add(UIFactory.Text(title, 36, UIFactory.GreenDark, TextAnchor.MiddleCenter, true));
            card.Add(UIFactory.Text(body, 26, UIFactory.TextDark, TextAnchor.MiddleCenter));
            var ok = UIFactory.Button("رائع!", () => { CloseOverlay(dim); onClose?.Invoke(); }, UIFactory.Green, UIFactory.TextLight);
            ok.style.width = 260;
            card.Add(ok);
            dim.Add(card);
            OpenOverlay(dim);
            AudioCue.Play(AudioCue.Kind.Reward);
        }

        public void ShowLevelComplete(string title, string body, string nextSceneOrNull)
        {
            AudioCue.Play(AudioCue.Kind.LevelComplete);
            var dim = UIFactory.FullScreen(true);
            var card = UIFactory.Box(UIFactory.PanelLight, 24, 34);
            card.style.width = 760;
            card.Add(UIFactory.Text(title, 40, UIFactory.GreenDark, TextAnchor.MiddleCenter, true));
            card.Add(UIFactory.Text(body, 26, UIFactory.TextDark, TextAnchor.MiddleCenter));
            if (!string.IsNullOrEmpty(nextSceneOrNull) && Application.CanStreamedLevelBeLoaded(nextSceneOrNull))
                card.Add(UIFactory.Button("المرحلة التالية", () => SceneLoader.Load(nextSceneOrNull), UIFactory.Green, UIFactory.TextLight));
            card.Add(UIFactory.Button("العب المرحلة تاني", () => SceneLoader.Load(SceneManager.GetActiveScene().name), UIFactory.GreenDark, UIFactory.TextLight));
            card.Add(UIFactory.Button("القائمة الرئيسية", () => SceneLoader.Load(mainMenuScene), new Color(0.5f, 0.5f, 0.45f), UIFactory.TextLight));
            dim.Add(card);
            OpenOverlay(dim);
        }

        /// <summary>End-of-game screen: a big title, lines that fade in one by one, then menu / replay buttons.</summary>
        public void ShowCredits(string title, string subtitle, IList<string> lines, string replayScene)
        {
            var dim = UIFactory.FullScreen(true);
            dim.style.backgroundColor = new Color(0.02f, 0.06f, 0.03f, 0.88f);
            var col = new VisualElement();
            col.style.alignItems = Align.Center;
            col.style.width = 980;
            var big = UIFactory.Text(title, 96, UIFactory.Gold, TextAnchor.MiddleCenter, true);
            col.Add(big);
            col.Add(UIFactory.Text(subtitle, 32, UIFactory.TextLight, TextAnchor.MiddleCenter, true));
            var list = new VisualElement();
            list.style.marginTop = 26; list.style.marginBottom = 22;
            var labels = new List<Label>();
            foreach (var line in lines)
            {
                var l = UIFactory.Text(line, 26, UIFactory.TextLight, TextAnchor.MiddleCenter);
                l.style.marginTop = 6;
                l.style.opacity = 0f;
                l.style.transitionProperty = new List<StylePropertyName> { new StylePropertyName("opacity") };
                l.style.transitionDuration = new List<TimeValue> { new TimeValue(0.9f, TimeUnit.Second) };
                list.Add(l); labels.Add(l);
            }
            col.Add(list);
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = Justify.Center;
            row.style.display = DisplayStyle.None;
            var menu = UIFactory.Button("القائمة الرئيسية", () => SceneLoader.Load(mainMenuScene), UIFactory.Green, UIFactory.TextLight);
            var again = UIFactory.Button("العب من الأول", () => SceneLoader.Load(replayScene), UIFactory.GreenDark, UIFactory.TextLight);
            menu.style.width = again.style.width = 300;
            menu.style.marginLeft = menu.style.marginRight = again.style.marginLeft = again.style.marginRight = 10;
            row.Add(again); row.Add(menu);
            col.Add(row);
            dim.Add(col);
            OpenOverlay(dim);
            AudioCue.Play(AudioCue.Kind.LevelComplete);
            int shown = 0;
            col.schedule.Execute(() =>
            {
                if (shown < labels.Count) { labels[shown].style.opacity = 1f; shown++; }
                else row.style.display = DisplayStyle.Flex;
            }).Every(1100).Until(() => row.style.display == DisplayStyle.Flex);
        }

        // ---------------------------------------------------------------- Pause

        private VisualElement _pauseMenu;

        public void TogglePause()
        {
            if (_paused) { ClosePause(); return; }
            if (_modalCount > 0) return;
            _paused = true;
            Time.timeScale = 0f;
            _pauseMenu = UIFactory.FullScreen(true);
            var card = UIFactory.Box(UIFactory.PanelLight, 24, 34);
            card.style.width = 560;
            card.Add(UIFactory.Text("إيقاف مؤقت", 38, UIFactory.GreenDark, TextAnchor.MiddleCenter, true));
            card.Add(UIFactory.Button("استكمال", ClosePause, UIFactory.Green, UIFactory.TextLight));
            card.Add(UIFactory.Button("إعادة المرحلة", () => { ClosePause(); SceneLoader.Load(SceneManager.GetActiveScene().name); }, UIFactory.GreenDark, UIFactory.TextLight));

            card.Add(VolumeRow("الموسيقى", AudioCue.MusicVolume, v => AudioCue.MusicVolume = v));
            card.Add(VolumeRow("المؤثرات الصوتية", AudioCue.SfxVolume, v => AudioCue.SfxVolume = v));

            card.Add(UIFactory.Button("القائمة الرئيسية", () => { ClosePause(); SceneLoader.Load(mainMenuScene); }, new Color(0.5f, 0.5f, 0.45f), UIFactory.TextLight));
            _pauseMenu.Add(card);
            _root.Add(_pauseMenu);
            PushModal();
        }

        private static VisualElement VolumeRow(string label, float value, Action<float> set)
        {
            var row = new VisualElement();
            row.style.marginTop = 8;
            row.Add(UIFactory.Text(label, 22, UIFactory.TextDark));
            var slider = new Slider(0f, 1f) { value = value };
            slider.RegisterValueChangedCallback(e => set(e.newValue));
            row.Add(slider);
            return row;
        }

        private void ClosePause()
        {
            if (!_paused) return;
            _paused = false;
            Time.timeScale = 1f;
            _pauseMenu?.RemoveFromHierarchy();
            PopModal();
        }

        // ---------------------------------------------------------------- Modal plumbing

        private void OpenOverlay(VisualElement panel)
        {
            _overlay.Add(panel);
            PushModal();
        }

        private void CloseOverlay(VisualElement panel)
        {
            panel.RemoveFromHierarchy();
            PopModal();
        }

        private void PushModal() { _modalCount++; UpdateBlocking(); }
        private void PopModal() { _modalCount = Mathf.Max(0, _modalCount - 1); UpdateBlocking(); }

        private void UpdateBlocking()
        {
            bool blocking = _modalCount > 0;
            if (GameInput.UIBlocking && !blocking) GameInput.UnblockedFrame = Time.frameCount;
            GameInput.UIBlocking = blocking;
            GameInput.SetCursorFree(blocking);
            if (blocking) HidePrompt();
        }

        private void Update()
        {
            if (_toast != null && _toast.style.display == DisplayStyle.Flex && Time.unscaledTime > _toastUntil)
                _toast.style.display = DisplayStyle.None;
            if (GameInput.PausePressed) TogglePause();

            if (DialogueOpen && !_paused && Time.frameCount > _dlgOpenedFrame)
            {
                var kb = Keyboard.current;
                bool advance = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
                if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame) advance = true;
                if (advance) NextLine();
            }
        }
    }
}
