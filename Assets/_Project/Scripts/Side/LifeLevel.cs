using System.Collections;
using Ghaith.Core;
using Ghaith.Dialogue;
using Ghaith.Missions;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>
    /// Level 5, the Tree of Life (finale): the land around the tree is poisoned by rot.
    /// Heal a thirsty sapling and a pest-covered sapling (each one brings colour back),
    /// beat the Rot Beast, inspect the Tree of Life and plant the journey's seeds to wake it.
    /// </summary>
    public class LifeLevel : MonoBehaviour
    {
        public const string MissionId = "L5_tree_of_life";

        public SidePlayer player;
        public QuestTree thirstySapling, pestSapling;
        public RotBoss boss;
        public LifeTree tree;
        public Corruption corruption;
        public DialogueSequence intro, firstHurt, foundSapling1, sapling1Healed, foundSapling2, sapling2Healed, bossAppears, bossDefeated, treeAwake, ending;
        public string nextScene = "15_RestoredWorld";

        private bool _r1, _r2, _rBoss, _toldHurt;
        private MissionManager M => MissionManager.Instance;

        private void Start()
        {
            ForestState.Reset();
            ForestState.Changed += OnResources;
            player.Damaged += () => { if (_toldHurt) return; _toldHurt = true; Say(firstHurt, null); };

            thirstySapling.OnDiagnosed += _ => { M.Complete("scan1"); M.AddObjective("water1", "املأ الرشاشة من البير واسقي الشتلة"); };
            thirstySapling.OnHealed += _ =>
            {
                M.Complete("water1");
                corruption.HealTo(0.25f);
                pestSapling.locked = false;
                Say(sapling1Healed, () => M.AddObjective("go2", "كمّل للشتلة التانية"));
            };
            pestSapling.OnDiagnosed += _ =>
            {
                M.Complete("scan2");
                M.AddObjective("bugs", $"جمّع {pestSapling.helpersNeeded} دعسوقات وأطلقهم (زرار 5)");
                OnResources();
            };
            pestSapling.OnHealed += _ =>
            {
                M.Complete("free");
                corruption.HealTo(0.5f);
                Say(sapling2Healed, () => M.AddObjective("go3", "روح لشجرة الحياة"));
            };
            boss.Hit += b => { if (b.hp > 0) player.Hint($"ضربة! فاضل {b.hp}."); };
            boss.Defeated += _ =>
            {
                M.Complete("boss");
                AudioCue.PlayMusic("life", 2f);
                corruption.HealTo(0.7f);
                tree.locked = false;
                Say(bossDefeated, () => M.AddObjective("scan3", "افحص شجرة الحياة بالعدسة"));
            };
            tree.OnDiagnosed += _ => { M.Complete("scan3"); M.AddObjective("plant", "ازرع بذور الرحلة في الشجرة (E)"); };
            tree.OnAwake += _ =>
            {
                M.Complete("plant");
                AudioCue.PlayMusic("ending", 3f);
                corruption.HealTo(1f, 3.5f);
                GameProgress.AddSeed("seed_life");
                GameProgress.CompleteMission(MissionId, 6);
                Say(treeAwake, () => Say(ending, () => GameUI.Instance.ShowReward("شجرة الحياة صحيت!",
                    "شخّصت قبل ما تعالج، واديت كل نبات اللي محتاجه بالظبط: مياه بحساب، تربة صحية، وحشرات نافعة. إنت دلوقتي حارس غراس!",
                    () => GameUI.Instance.ShowLevelComplete("أنقذت شجرة الحياة!",
                        "شجرة الحياة رجعت تنوّر، والعالم كله رجع أخضر.\nفاضل مشهد أخير: الخاتمة.", nextScene))));
            };

            M.StartMission(MissionId, "سر شجرة الحياة", new (string, string)[0]);
            StartCoroutine(Begin());
        }

        private void OnDestroy() => ForestState.Changed -= OnResources;

        private IEnumerator Begin()
        {
            yield return new WaitForSeconds(0.8f);
            Say(intro, () => M.AddObjective("go1", "امشي ناحية الشتلة الأولى"));
        }

        private void Update()
        {
            if (player == null || M.Objectives.Count == 0) return;
            float x = player.transform.position.x;
            if (!_r1 && x > thirstySapling.transform.position.x - 4.5f)
            {
                _r1 = true; M.Complete("go1"); thirstySapling.locked = false;
                Say(foundSapling1, () => M.AddObjective("scan1", "افحص الشتلة بالعدسة"));
            }
            if (!_r2 && !pestSapling.locked && x > pestSapling.transform.position.x - 4.5f)
            {
                _r2 = true; M.Complete("go2");
                Say(foundSapling2, () => M.AddObjective("scan2", "افحص الشتلة التانية"));
            }
            if (!_rBoss && pestSapling.Healed && x > boss.minX - 1f)
            {
                _rBoss = true; M.Complete("go3");
                Say(bossAppears, () => { boss.awake = true; AudioCue.PlayMusic("boss", 0.8f); M.AddObjective("boss", "اهزم وحش العفن: اقفز فوقه وهو دايخ (3 مرات)"); });
            }
        }

        private void OnResources()
        {
            if (M == null) return;
            if (pestSapling.Diagnosed && ForestState.Helpers >= pestSapling.helpersNeeded && !M.IsDone("bugs"))
            {
                M.Complete("bugs");
                M.AddObjective("free", "أطلق الدعسوقات على الشتلة");
            }
        }

        private void Say(DialogueSequence d, System.Action then)
        {
            if (d == null || d.lines.Count == 0) { then?.Invoke(); return; }
            if (GameUI.Instance.DialogueOpen) { StartCoroutine(SayLater(d, then)); return; }
            GameUI.Instance.ShowDialogue(d, then);
        }

        private IEnumerator SayLater(DialogueSequence d, System.Action then)
        {
            while (GameUI.Instance.DialogueOpen) yield return null;
            GameUI.Instance.ShowDialogue(d, then);
        }
    }
}
