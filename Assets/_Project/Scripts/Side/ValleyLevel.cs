using System.Collections;
using Ghaith.Core;
using Ghaith.Dialogue;
using Ghaith.Missions;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>
    /// Level 2, the Valley of Plants: not every insect is an enemy.
    /// Apple tree with aphids (inspect → collect ladybugs → release them) →
    /// bee meadow (inspect → bees pollinate → fruit and seeds) →
    /// plant a flower bed that keeps helpful insects around → the ring gate opens.
    /// </summary>
    public class ValleyLevel : MonoBehaviour
    {
        public const string MissionId = "L2_valley_of_plants";

        public SidePlayer player;
        public QuestTree pestTree;
        public BeeMeadow meadow;
        public PlantingPlot plot;
        public ForestPortal portal;
        public DialogueSequence intro, foundPests, pestsHealed, foundBees, pollinated, grown, ending;
        public string nextScene = "00_MainMenu";

        private bool _reachedTree, _reachedMeadow;
        private MissionManager M => MissionManager.Instance;

        private void Start()
        {
            ForestState.Reset();
            ForestState.Changed += OnResources;
            pestTree.OnDiagnosed += _ =>
            {
                M.Complete("scan1");
                M.AddObjective("bugs", $"جمّع {pestTree.helpersNeeded} دعسوقات (الحشرة الحمرا المنقطة)");
                M.AddObjective("free", "أطلق الدعسوقات على الشجرة (زرار 5)");
                OnResources();
            };
            pestTree.OnHealed += _ =>
            {
                M.Complete("free");
                meadow.locked = false;
                Say(pestsHealed, () => M.AddObjective("go2", "كمّل لحد حقل الزهور"));
            };
            meadow.OnDiagnosed += _ => M.Complete("scan2");
            meadow.OnPollinated += _ =>
            {
                M.Complete("bees");
                Say(pollinated, () =>
                {
                    plot.locked = false;
                    M.AddObjective("fill", "املأ الرشاشة من النافورة");
                    M.AddObjective("plant", "ازرع زهور تجذب الحشرات النافعة");
                    OnResources();
                });
            };
            plot.OnGrown += _ =>
            {
                M.Complete("plant");
                GameProgress.AddSeed("seed_balance");
                Say(grown, () =>
                {
                    portal.Open();
                    M.AddObjective("gate", "ادخل البوابة الدايرية");
                });
            };
            portal.Entered += () =>
            {
                M.Complete("gate");
                GameProgress.CompleteMission(MissionId, 3);
                Say(ending, () => GameUI.Instance.ShowReward("بذرة التوازن",
                    "اتعلمت إن مش كل حشرة عدو: الدعسوقة بتاكل المن، والنحل بينقل حبوب اللقاح عشان الزهور تبقى ثمار.",
                    () => GameUI.Instance.ShowLevelComplete("خلصت وادي النباتات!",
                        "الوادي رجع متوازن: حشرات نافعة، وزهور، وثمار. بذرة التوازن معاك.", nextScene)));
            };

            M.StartMission(MissionId, "سر وادي النباتات", new (string, string)[0]);
            StartCoroutine(Begin());
        }

        private void OnDestroy() => ForestState.Changed -= OnResources;

        private IEnumerator Begin()
        {
            yield return new WaitForSeconds(0.8f);
            Say(intro, () => M.AddObjective("go1", "امشي لحد شجرة التفاح"));
        }

        private void Update()
        {
            if (player == null) return;
            float x = player.transform.position.x;
            if (!_reachedTree && M.Objectives.Count > 0 && x > pestTree.transform.position.x - 4.5f)
            {
                _reachedTree = true;
                M.Complete("go1");
                pestTree.locked = false;
                Say(foundPests, () => M.AddObjective("scan1", "افحص شجرة التفاح بالعدسة"));
            }
            if (!_reachedMeadow && !meadow.locked && x > meadow.transform.position.x - 4.5f)
            {
                _reachedMeadow = true;
                M.Complete("go2");
                Say(foundBees, () =>
                {
                    M.AddObjective("scan2", "افحص الزهور والنحل بالعدسة");
                    M.AddObjective("bees", "شوف النحل بيعمل إيه");
                });
            }
        }

        private void OnResources()
        {
            if (M == null) return;
            if (pestTree.Diagnosed && ForestState.Helpers >= pestTree.helpersNeeded) M.Complete("bugs");
            if (!plot.locked && ForestState.Water > 0) M.Complete("fill");
        }

        private void Say(DialogueSequence d, System.Action then)
        {
            if (d == null || d.lines.Count == 0) { then?.Invoke(); return; }
            GameUI.Instance.ShowDialogue(d, then);
        }
    }
}
