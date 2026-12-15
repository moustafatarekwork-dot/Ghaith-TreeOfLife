using System.Collections;
using Ghaith.Core;
using Ghaith.Dialogue;
using Ghaith.Missions;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>
    /// Level 4, the Little Farmer: tired soil needs compost, then sow, water, and protect the crop
    /// from a grasshopper swarm while it grows. Beetles patrol the paths.
    /// </summary>
    public class FarmLevel : MonoBehaviour
    {
        public const string MissionId = "L4_little_farmer";

        public SidePlayer player;
        public FarmBed bed;
        public ForestPortal portal;
        public DialogueSequence intro, firstHurt, foundBed, composted, pestsArrive, harvest, ending;
        public string nextScene = "14_TreeOfLife";

        private bool _reachedBed, _toldHurt;
        private int _hoppersLeft;
        private MissionManager M => MissionManager.Instance;

        private void Start()
        {
            ForestState.Reset();
            ForestState.HelpersIdleHint = "السماد بيتحط في التربة الفقيرة قبل الزراعة.";
            ForestState.HelpersEmptyHint = "معاكش سماد. جمّع شكاير السماد اللي في المزرعة.";
            ForestState.Changed += OnResources;
            player.Damaged += () => { if (_toldHurt) return; _toldHurt = true; Say(firstHurt, null); };

            bed.OnDiagnosed += _ =>
            {
                M.Complete("scan");
                M.AddObjective("compost", $"جمّع {bed.compostNeeded} شكاير سماد وحطهم في التربة (زرار 5)");
                OnResources();
            };
            bed.OnComposted += _ =>
            {
                M.Complete("compost");
                Say(composted, () => { M.AddObjective("sow", "ازرع بذرة الطماطم (زرار 4)"); M.AddObjective("water", "املأ الرشاشة من البير واسقي البذرة"); });
            };
            bed.OnSown += _ => M.Complete("sow");
            bed.OnPestsArrive += _ =>
            {
                M.Complete("water");
                _hoppersLeft = bed.hoppers.Count;
                foreach (var h in bed.hoppers) h.Defeated += __ =>
                {
                    _hoppersLeft--;
                    if (_hoppersLeft <= 0) M.Complete("protect");
                };
                Say(pestsArrive, () => M.AddObjective("protect", "احمي الزرعة: اقفز فوق الجراد"));
            };
            bed.OnGrown += _ =>
            {
                GameProgress.AddSeed("seed_harvest");
                Say(harvest, () => { portal.Open(); M.AddObjective("gate", "ادخل البوابة"); });
            };
            portal.Entered += () =>
            {
                M.Complete("gate");
                GameProgress.CompleteMission(MissionId, 5);
                Say(ending, () => GameUI.Instance.ShowReward("بذرة الحصاد",
                    "التربة المتعبة محتاجة سماد عضوي يرجّعلها غذاها، والزرعة محتاجة حماية من الآفات من غير سموم.",
                    () => GameUI.Instance.ShowLevelComplete("خلصت المزرعة!",
                        "الطماطم طلعت وبذرة الحصاد معاك. فاضل آخر مرحلة: شجرة الحياة.", nextScene)));
            };

            M.StartMission(MissionId, "سر المزارع الصغير", new (string, string)[0]);
            StartCoroutine(Begin());
        }

        private void OnDestroy() => ForestState.Changed -= OnResources;

        private IEnumerator Begin()
        {
            yield return new WaitForSeconds(0.8f);
            Say(intro, () => M.AddObjective("go", "امشي لحد حوض الطماطم"));
        }

        private void Update()
        {
            if (player == null || _reachedBed || M.Objectives.Count == 0) return;
            if (player.transform.position.x > bed.transform.position.x - 5f)
            {
                _reachedBed = true;
                M.Complete("go");
                bed.locked = false;
                Say(foundBed, () => M.AddObjective("scan", "افحص التربة بالعدسة"));
            }
        }

        private void OnResources()
        {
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
