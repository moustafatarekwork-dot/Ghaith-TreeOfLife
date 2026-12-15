using Ghaith.Core;
using Ghaith.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ghaith.Side
{
    /// <summary>
    /// In-game HUD laid out like the Master Concept: Ghaith's portrait and life leaves (top left),
    /// seeds / water / settings (top right), touch arrows (bottom left), tool bar (bottom centre),
    /// interact and jump buttons (bottom right). Works with mouse, touch and keyboard.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class ForestHUD : MonoBehaviour
    {
        public Texture2D portrait, leafIcon, seedIcon, waterIcon, canIcon, shovelIcon, magnifierIcon, seedBagIcon, helpersIcon;
        public bool showHelpers;
        public SidePlayer player;

        private static readonly Color Wood = new Color(0.16f, 0.24f, 0.12f, 0.92f);
        private static readonly Color WoodLight = new Color(0.26f, 0.36f, 0.18f, 0.95f);

        private Label _seeds, _water, _canBadge, _bagBadge, _helpBadge;
        private VisualElement _leaves;
        private readonly VisualElement[] _slots = new VisualElement[5];
        private int SlotCount => showHelpers ? 5 : 4;

        private void Awake()
        {
            var doc = GetComponent<UIDocument>();
            if (doc.panelSettings == null) doc.panelSettings = UIFactory.LoadPanelSettings();
            var root = doc.rootVisualElement;
            root.style.flexGrow = 1;
            root.pickingMode = PickingMode.Ignore;
            UIFactory.ApplyArabic(root);
            root.languageDirection = LanguageDirection.LTR; // HUD positions are physical, like the concept

            BuildTopLeft(root);
            BuildTopRight(root);
            BuildToolbar(root);
            BuildTouch(root);
            ForestState.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy() => ForestState.Changed -= Refresh;

        // ------------------------------------------------------------ helpers

        private static VisualElement Pill(Color bg, float radius = 30)
        {
            var v = new VisualElement();
            v.style.flexDirection = FlexDirection.Row;
            v.style.alignItems = Align.Center;
            v.style.backgroundColor = bg;
            v.style.borderTopLeftRadius = v.style.borderTopRightRadius = v.style.borderBottomLeftRadius = v.style.borderBottomRightRadius = radius;
            v.style.borderTopWidth = v.style.borderBottomWidth = v.style.borderLeftWidth = v.style.borderRightWidth = 3;
            v.style.borderTopColor = v.style.borderBottomColor = v.style.borderLeftColor = v.style.borderRightColor = new Color(0.85f, 0.72f, 0.38f);
            v.style.paddingLeft = v.style.paddingRight = 14;
            v.style.paddingTop = v.style.paddingBottom = 6;
            return v;
        }

        private static VisualElement Icon(Texture2D tex, float size)
        {
            var v = new VisualElement();
            v.style.width = size; v.style.height = size;
            if (tex != null) v.style.backgroundImage = new StyleBackground(tex);
            v.style.unityBackgroundScaleMode = ScaleMode.ScaleToFit;
            v.pickingMode = PickingMode.Ignore;
            return v;
        }

        private static VisualElement RoundButton(float size)
        {
            var b = new VisualElement();
            b.style.width = size; b.style.height = size;
            b.style.backgroundColor = new Color(0.12f, 0.2f, 0.1f, 0.78f);
            b.style.borderTopLeftRadius = b.style.borderTopRightRadius = b.style.borderBottomLeftRadius = b.style.borderBottomRightRadius = size / 2;
            b.style.borderTopWidth = b.style.borderBottomWidth = b.style.borderLeftWidth = b.style.borderRightWidth = 3;
            b.style.borderTopColor = b.style.borderBottomColor = b.style.borderLeftColor = b.style.borderRightColor = new Color(0.85f, 0.85f, 0.75f, 0.8f);
            b.style.alignItems = Align.Center;
            b.style.justifyContent = Justify.Center;
            return b;
        }

        /// <summary>A chevron drawn with two borders of a rotated square (no font glyph needed).</summary>
        private static VisualElement Chevron(float angle)
        {
            var c = new VisualElement();
            c.style.width = 26; c.style.height = 26;
            c.style.borderTopWidth = 7; c.style.borderRightWidth = 7;
            c.style.borderTopColor = c.style.borderRightColor = new Color(0.95f, 0.95f, 0.88f);
            c.style.rotate = new Rotate(angle);
            c.pickingMode = PickingMode.Ignore;
            return c;
        }

        private static void Hold(VisualElement e, System.Action<bool> set)
        {
            e.RegisterCallback<PointerDownEvent>(ev => { set(true); e.CapturePointer(ev.pointerId); });
            e.RegisterCallback<PointerUpEvent>(ev => { set(false); e.ReleasePointer(ev.pointerId); });
            e.RegisterCallback<PointerCancelEvent>(_ => set(false));
        }

        // ------------------------------------------------------------ layout

        private void BuildTopLeft(VisualElement root)
        {
            var box = new VisualElement();
            box.style.position = Position.Absolute;
            box.style.left = 28; box.style.top = 22;
            box.style.flexDirection = FlexDirection.Row;
            box.style.alignItems = Align.Center;
            box.pickingMode = PickingMode.Ignore;

            var face = Icon(portrait, 104);
            face.style.borderTopLeftRadius = face.style.borderTopRightRadius = face.style.borderBottomLeftRadius = face.style.borderBottomRightRadius = 52;
            face.style.borderTopWidth = face.style.borderBottomWidth = face.style.borderLeftWidth = face.style.borderRightWidth = 4;
            face.style.borderTopColor = face.style.borderBottomColor = face.style.borderLeftColor = face.style.borderRightColor = new Color(0.85f, 0.72f, 0.38f);
            face.style.backgroundColor = new Color(0.82f, 0.9f, 0.78f);
            face.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop;

            var pill = Pill(Wood);
            pill.style.marginLeft = 10;
            pill.style.height = 58;
            _leaves = new VisualElement { pickingMode = PickingMode.Ignore };
            _leaves.style.flexDirection = FlexDirection.Row;
            pill.Add(_leaves);

            box.Add(face);
            box.Add(pill);
            root.Add(box);
        }

        private void BuildTopRight(VisualElement root)
        {
            var box = new VisualElement();
            box.style.position = Position.Absolute;
            box.style.right = 28; box.style.top = 26;
            box.style.flexDirection = FlexDirection.Row;
            box.style.alignItems = Align.Center;
            box.pickingMode = PickingMode.Ignore;

            var seeds = Pill(Wood); seeds.Add(Icon(seedIcon, 42)); _seeds = UIFactory.Text("0", 30, Color.white, TextAnchor.MiddleCenter, true); _seeds.style.marginLeft = 8; _seeds.style.minWidth = 34; seeds.Add(_seeds);
            var water = Pill(Wood); water.Add(Icon(waterIcon, 42)); _water = UIFactory.Text("0", 30, Color.white, TextAnchor.MiddleCenter, true); _water.style.marginLeft = 8; _water.style.minWidth = 34; water.Add(_water);
            water.style.marginLeft = 14;

            var gear = RoundButton(64);
            gear.style.marginLeft = 14;
            var gl = UIFactory.Text("II", 26, Color.white, TextAnchor.MiddleCenter, true);
            gl.pickingMode = PickingMode.Ignore;
            gear.Add(gl);
            gear.RegisterCallback<PointerDownEvent>(_ => GameUI.Instance?.TogglePause());

            box.Add(seeds); box.Add(water); box.Add(gear);
            root.Add(box);
        }

        private void BuildToolbar(VisualElement root)
        {
            var bar = Pill(new Color(0.1f, 0.16f, 0.08f, 0.85f), 22);
            bar.style.position = Position.Absolute;
            bar.style.bottom = 24;
            bar.style.left = new Length(50, LengthUnit.Percent);
            bar.style.translate = new Translate(new Length(-50, LengthUnit.Percent), 0);
            bar.style.paddingLeft = bar.style.paddingRight = 10;
            bar.style.paddingTop = bar.style.paddingBottom = 8;

            Texture2D[] icons = { canIcon, shovelIcon, magnifierIcon, seedBagIcon, helpersIcon };
            string[] keys = { "1", "2", "3", "4", "5" };
            for (int i = 0; i < SlotCount; i++)
            {
                int idx = i;
                var slot = new VisualElement();
                slot.style.width = 96; slot.style.height = 96;
                slot.style.marginLeft = slot.style.marginRight = 6;
                slot.style.backgroundColor = new Color(0.22f, 0.3f, 0.16f, 0.95f);
                slot.style.borderTopLeftRadius = slot.style.borderTopRightRadius = slot.style.borderBottomLeftRadius = slot.style.borderBottomRightRadius = 18;
                slot.style.borderTopWidth = slot.style.borderBottomWidth = slot.style.borderLeftWidth = slot.style.borderRightWidth = 3;
                slot.style.alignItems = Align.Center;
                slot.style.justifyContent = Justify.Center;
                var ic = Icon(icons[i], 74);
                slot.Add(ic);
                var key = UIFactory.Text(keys[i], 16, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter, true);
                key.style.position = Position.Absolute; key.style.left = 6; key.style.top = 2; key.pickingMode = PickingMode.Ignore;
                slot.Add(key);
                if (i == 0 || i == 3 || i == 4)
                {
                    var badge = UIFactory.Text("0", 18, Color.white, TextAnchor.MiddleCenter, true);
                    badge.style.position = Position.Absolute; badge.style.right = 4; badge.style.bottom = 2;
                    badge.style.backgroundColor = new Color(0.1f, 0.35f, 0.6f, 0.9f);
                    badge.style.borderTopLeftRadius = badge.style.borderTopRightRadius = badge.style.borderBottomLeftRadius = badge.style.borderBottomRightRadius = 10;
                    badge.style.paddingLeft = badge.style.paddingRight = 6;
                    badge.pickingMode = PickingMode.Ignore;
                    slot.Add(badge);
                    if (i == 0) _canBadge = badge; else if (i == 3) _bagBadge = badge; else { _helpBadge = badge; badge.style.backgroundColor = new Color(0.65f, 0.15f, 0.12f, 0.95f); }
                }
                slot.RegisterCallback<PointerDownEvent>(_ =>
                {
                    var t = (Tool)idx;
                    if (player != null) player.UseTool(t); else SideInput.PressTool(t);
                });
                _slots[i] = slot;
                bar.Add(slot);
            }
            root.Add(bar);
        }

        private void BuildTouch(VisualElement root)
        {
            var left = RoundButton(104);
            left.style.position = Position.Absolute; left.style.left = 34; left.style.bottom = 30;
            left.Add(Chevron(-135));
            Hold(left, v => SideInput.TouchLeft = v);
            var right = RoundButton(104);
            right.style.position = Position.Absolute; right.style.left = 158; right.style.bottom = 30;
            right.Add(Chevron(45));
            Hold(right, v => SideInput.TouchRight = v);

            var jump = RoundButton(118);
            jump.style.position = Position.Absolute; jump.style.right = 34; jump.style.bottom = 26;
            var up = Chevron(-45); up.style.marginTop = 10; jump.Add(up);
            Hold(jump, v => { SideInput.TouchJumpHeld = v; if (v) SideInput.PressJump(); });

            var act = RoundButton(84);
            act.style.position = Position.Absolute; act.style.right = 168; act.style.bottom = 40;
            var e = UIFactory.Text("E", 32, Color.white, TextAnchor.MiddleCenter, true); e.pickingMode = PickingMode.Ignore;
            act.Add(e);
            act.RegisterCallback<PointerDownEvent>(_ => SideInput.PressInteract());

            root.Add(left); root.Add(right); root.Add(jump); root.Add(act);
        }

        private void Refresh()
        {
            if (_seeds == null) return;
            _seeds.text = ForestState.Seeds.ToString();
            _water.text = ForestState.Water.ToString();
            _canBadge.text = ForestState.Water.ToString();
            _bagBadge.text = ForestState.Seeds.ToString();
            if (_helpBadge != null) _helpBadge.text = ForestState.Helpers.ToString();
            _leaves.Clear();
            for (int i = 0; i < 3; i++)
            {
                var l = Icon(leafIcon, 44);
                l.style.marginLeft = 2;
                l.style.opacity = i < ForestState.Leaves ? 1f : 0.25f;
                _leaves.Add(l);
            }
            for (int i = 0; i < SlotCount; i++)
            {
                bool sel = (int)ForestState.Selected == i;
                var c = sel ? new Color(1f, 0.82f, 0.3f) : new Color(0.55f, 0.48f, 0.3f);
                var s = _slots[i].style;
                s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = c;
                s.backgroundColor = sel ? new Color(0.34f, 0.44f, 0.2f, 0.98f) : new Color(0.22f, 0.3f, 0.16f, 0.95f);
            }
        }
    }
}
