using System;
using System.Collections.Generic;
using Ghaith.Core;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>
    /// Ghaith in the side-scroller: walk/run, jump with coyote time and jump buffering,
    /// sprite animations, and tool actions (scan, water, dig, plant) that lock movement while they play.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class SidePlayer : MonoBehaviour
    {
        public static readonly List<Interactable2D> Interactables = new List<Interactable2D>();

        [SerializeField] private float walkSpeed = 4.2f;
        [SerializeField] private float runSpeed = 6.8f;
        [SerializeField] private float accel = 40f;
        [SerializeField] private float jumpSpeed = 10.5f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBuffer = 0.14f;
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField] private SpriteAnim anim;
        [SerializeField] private Transform visual;

        private Rigidbody2D _rb;
        private float _lastGrounded = -10f, _lastJumpPress = -10f;
        private float _airVy;
        private bool _grounded;
        private bool _facingRight = true;
        private bool _busy;
        private Interactable2D _current;

        // ---- health (life leaves), damage and checkpoints
        public static Vector3 Checkpoint;
        private float _invulnUntil, _stunUntil;
        private SpriteRenderer _sr;
        public bool Invulnerable => Time.time < _invulnUntil;
        public Vector2 Velocity => _rb.linearVelocity;
        public event Action Damaged;

        public bool Grounded => _grounded;
        public bool Busy => _busy;
        public Interactable2D Nearest => _current;
        public event Action<Interactable2D> NearestChanged;

        public void Configure(SpriteAnim a, Transform v, LayerMask ground) { anim = a; visual = v; groundMask = ground; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            Checkpoint = transform.position;
        }

        private void Start()
        {
            if (visual != null) _sr = visual.GetComponent<SpriteRenderer>();
        }

        /// <summary>Lose a life leaf and get knocked back. <paramref name="fell"/> = fell into a pit (always returns to the checkpoint).</summary>
        public void Hurt(Vector2 from, bool fell = false)
        {
            if (!fell && (Invulnerable || GameInput.UIBlocking)) return;
            ForestState.AddLeaves(-1);
            _busy = false;
            Damaged?.Invoke();
            AudioCue.Play(AudioCue.Kind.Hurt);
            if (ForestState.Leaves <= 0)
            {
                ForestState.AddLeaves(3);
                Teleport(Checkpoint);
                Hint("وقعت! رجعنا لآخر نقطة حفظ. خلي بالك المرة الجاية.");
            }
            else if (fell)
            {
                Teleport(Checkpoint);
                Hint("وقعت في الحفرة! خسرت ورقة.");
            }
            else
            {
                float dir = Mathf.Sign(transform.position.x - from.x);
                if (dir == 0) dir = _facingRight ? -1f : 1f;
                _rb.linearVelocity = new Vector2(dir * 6f, 7f);
                _stunUntil = Time.time + 0.35f;
            }
            _invulnUntil = Time.time + 1.4f;
            StopCoroutine(nameof(Flash));
            StartCoroutine(nameof(Flash));
        }

        /// <summary>Small upward bounce (after stomping an enemy).</summary>
        public void Bounce(float speed = 8f)
        {
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, speed);
            AudioCue.Play(AudioCue.Kind.Stomp);
        }

        private System.Collections.IEnumerator Flash()
        {
            while (Invulnerable)
            {
                if (_sr != null) _sr.color = Mathf.Repeat(Time.time * 10f, 1f) < 0.5f ? new Color(1f, 0.55f, 0.55f, 0.55f) : Color.white;
                yield return null;
            }
            if (_sr != null) _sr.color = Color.white;
        }

        private void Update()
        {
            CheckGround();
            if (SideInput.JumpPressed) _lastJumpPress = Time.time;

            if (!_busy)
            {
                if (Time.time - _lastJumpPress <= jumpBuffer && Time.time - _lastGrounded <= coyoteTime)
                {
                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpSpeed);
                    _lastJumpPress = -10f; _lastGrounded = -10f;
                    AudioCue.Play(AudioCue.Kind.Jump);
                }
                // variable jump height: release early for a short hop
                if (_rb.linearVelocity.y > 0f && !SideInput.JumpHeld)
                    _rb.linearVelocity += Vector2.up * Physics2D.gravity.y * 1.5f * Time.deltaTime;
            }

            UpdateNearest();
            if (!_busy && SideInput.InteractPressed && _current != null) _current.Interact(this);
            if (!_busy && SideInput.ToolPressed(out var tool)) UseTool(tool);

            Animate();
        }

        private void FixedUpdate()
        {
            if (Time.time < _stunUntil) return;
            float target = _busy ? 0f : SideInput.Horizontal * (SideInput.Run ? runSpeed : walkSpeed);
            float vx = Mathf.MoveTowards(_rb.linearVelocity.x, target, accel * Time.fixedDeltaTime);
            _rb.linearVelocity = new Vector2(vx, _rb.linearVelocity.y);
            if (Mathf.Abs(target) > 0.05f) Face(target > 0f);
        }

        private void CheckGround()
        {
            var hit = Physics2D.OverlapBox((Vector2)transform.position + Vector2.down * 0.04f, new Vector2(0.55f, 0.12f), 0f, groundMask);
            bool g = hit != null && _rb.linearVelocity.y <= 0.05f;
            if (g) _lastGrounded = Time.time;
            if (!g) _airVy = Mathf.Min(_airVy, _rb.linearVelocity.y);
            else { if (!_grounded && _airVy < -3.5f) AudioCue.Play(AudioCue.Kind.Land); _airVy = 0f; }
            _grounded = g;
        }

        private void Face(bool right)
        {
            if (right == _facingRight) return;
            _facingRight = right;
            var s = visual.localScale;
            s.x = Mathf.Abs(s.x) * (right ? 1f : -1f);
            visual.localScale = s;
        }

        public void FaceTowards(Vector3 worldPos) => Face(worldPos.x >= transform.position.x);

        private void Animate()
        {
            if (_busy || anim == null) return;
            if (!_grounded)
            {
                float vy = _rb.linearVelocity.y;
                anim.Hold("jump", vy > 3f ? 3 : vy > -2f ? 4 : 5);
                return;
            }
            float speed = Mathf.Abs(_rb.linearVelocity.x);
            if (speed > walkSpeed + 0.5f) anim.Play("run");
            else if (speed > 0.3f) anim.Play("walk");
            else anim.Play("idle");
        }

        private void UpdateNearest()
        {
            Interactable2D best = null;
            float bestD = float.MaxValue;
            foreach (var it in Interactables)
            {
                if (it == null || !it.Active) continue;
                float d = Mathf.Abs(it.transform.position.x - transform.position.x);
                float dy = Mathf.Abs(it.transform.position.y - transform.position.y);
                if (d <= it.Radius && dy < 3f && d < bestD) { bestD = d; best = it; }
            }
            if (best != _current)
            {
                _current = best;
                NearestChanged?.Invoke(_current);
            }
            if (GameUI.Instance != null && !GameInput.UIBlocking)
            {
                if (_current != null && !_busy) GameUI.Instance.ShowPrompt(_current.Prompt);
                else GameUI.Instance.HidePrompt();
            }
        }

        /// <summary>Use a tool on whatever is nearby (also called by the HUD toolbar).</summary>
        public void UseTool(Tool tool)
        {
            ForestState.Select(tool);
            if (_busy) return;
            if (_current != null && _current.UseTool(tool, this)) return;
            Hint(tool switch
            {
                Tool.Magnifier => "قرّب من نبات أو شجرة الأول عشان تفحصها بالعدسة.",
                Tool.Can => ForestState.Water > 0 ? "مفيش حاجة هنا محتاجة ري دلوقتي." : "الرشاشة فاضية. دوّر على بير مياه.",
                Tool.Shovel => "مفيش مكان هنا محتاج حفر.",
                Tool.Helpers => ForestState.Helpers > 0 ? ForestState.HelpersIdleHint : ForestState.HelpersEmptyHint,
                _ => ForestState.Seeds > 0 ? "دوّر على حتة تربة مجهزة للزراعة." : "معاكش بذور. جمّع البذور اللي في الطريق.",
            });
        }

        public void Hint(string text)
        {
            if (GameUI.Instance != null) GameUI.Instance.ShowToast(text);
        }

        /// <summary>Play a non-looping action animation, locking movement until it ends.</summary>
        public void PlayAction(string clip, Action onDone)
        {
            _busy = true;
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            switch (clip)
            {
                case "scan": AudioCue.Play(AudioCue.Kind.Scan); break;
                case "water": AudioCue.Play(AudioCue.Kind.WaterPour); break;
                case "dig": AudioCue.Play(AudioCue.Kind.Dig); break;
                case "plant": AudioCue.Play(AudioCue.Kind.Dig, 0.6f); break;
                case "collect": AudioCue.Play(AudioCue.Kind.PickupWater, 0.8f); break;
            }
            GameUI.Instance?.HidePrompt();
            anim.Play(clip, () =>
            {
                _busy = false;
                onDone?.Invoke();
            }, true);
        }

        public void Teleport(Vector3 p)
        {
            transform.position = p;
            _rb.linearVelocity = Vector2.zero;
        }
    }
}
