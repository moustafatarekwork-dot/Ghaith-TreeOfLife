using System.Collections;
using Ghaith.Core;
using Ghaith.Dialogue;
using Ghaith.Missions;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>
    /// The Ancient Forest vertical slice:
    /// thirsty tree (inspect → fill the can at the well → water) →
    /// overwatered tree (inspect → dig a drainage channel) →
    /// plant a new tree in order (dig → seed → water) → the ancient gate opens.
    /// </summary>
    public class ForestLevel : MonoBehaviour
    {
        public const string MissionId = "L1_ancient_forest";

        public SidePlayer player;
        public QuestTree thirstyTree, wetTree;
        public PlantingPlot plot;
        public ForestPortal portal;
        public DialogueSequence intro, foundTree, thirstyHealed, foundWetTree, wetHealed, grown, ending;
        public string nextScene = "11_ValleyOfPlants";

        private bool _reachedFirst, _reachedSecond, _reachedPlot;

        private MissionManager M => MissionManager.Instance;

        private void Start()
        {
            ForestState.Reset();
            ForestState.Changed += OnResources;
            thirstyTree.OnDiagnosed += _ =>
            {
                M.Complete("scan1");
                M.AddObjective("fill", "املأ الرشاشة من البير");
                M.AddObjective("water1", "اسقي الشجرة العطشانة");
                OnResources();
            };
            thirstyTree.OnHealed += _ =>
            {
                M.Complete("water1");
                Say(thirstyHealed, () => M.AddObjective("go2", "كمّل الطريق ودوّر على الشجرة التانية"));
                wetTree.locked = false;
            };
            wetTree.OnDiagnosed += _ =>
            {
                M.Complete("scan2");
                M.AddObjective("dig", "احفر مجرى يصرّف المياه الزيادة");
            };
            wetTree.OnHealed += _ =>
            {
                M.Complete("dig");
                Say(wetHealed, () =>
                {
                    M.AddObjective("seed", "جمّع بذرة واحدة على الأقل");
                    M.AddObjective("plant", "ازرع شجرة جديدة في الأرض المجهزة");
                    plot.locked = false;
                    OnResources();
                });
            };
            plot.OnGrown += _ =>
            {
                M.Complete("plant");
                GameProgress.AddSeed("seed_growth");
                Say(grown, () =>
                {
                    portal.Open();
                    M.AddObjective("gate", "ادخل البوابة القديمة");
                });
            };
            portal.Entered += () =>
            {
                M.Complete("gate");
                GameProgress.CompleteMission(MissionId, 2);
                Say(ending, () => GameUI.Instance.ShowReward("بذرة النمو",
                    "عالجت شجرتين وزرعت شجرة جديدة. اتعلمت إن كل نبات محتاج تشخيص قبل العلاج، وإن الزراعة ليها ترتيب.",
                    () => GameUI.Instance.ShowLevelComplete("خلصت الغابة القديمة!",
                        "الغابة رجعت تتنفس. بذرة النمو معاك، والرحلة لشجرة الحياة لسه مكمّلة.", nextScene)));
            };

            M.StartMission(MissionId, "سر الغابة القديمة", new (string, string)[0]);
            StartCoroutine(Begin());
        }

        private void OnDestroy() => ForestState.Changed -= OnResources;

        private IEnumerator Begin()
        {
            yield return new WaitForSeconds(0.8f);
            Say(intro, () => M.AddObjective("go1", "امشي يمين لحد الشجرة الدبلانة"));
        }

        private void Update()
        {
            if (player == null) return;
            float x = player.transform.position.x;
            if (!_reachedFirst && x > thirstyTree.transform.position.x - 4.5f && M.Objectives.Count > 0)
            {
                _reachedFirst = true;
                M.Complete("go1");
                thirstyTree.locked = false;
                Say(foundTree, () => M.AddObjective("scan1", "افحص الشجرة بالعدسة"));
            }
            if (!_reachedSecond && !wetTree.locked && x > wetTree.transform.position.x - 4.5f)
            {
                _reachedSecond = true;
                M.Complete("go2");
                Say(foundWetTree, () => M.AddObjective("scan2", "افحص الشجرة التانية بالعدسة"));
            }
        }

        private void OnResources()
        {
            if (M == null) return;
            if (thirstyTree.Diagnosed && ForestState.Water > 0) M.Complete("fill");
            if (!plot.locked && ForestState.Seeds > 0) M.Complete("seed");
        }

        private void Say(DialogueSequence d, System.Action then)
        {
            if (d == null || d.lines.Count == 0) { then?.Invoke(); return; }
            GameUI.Instance.ShowDialogue(d, then);
        }
    }
}
