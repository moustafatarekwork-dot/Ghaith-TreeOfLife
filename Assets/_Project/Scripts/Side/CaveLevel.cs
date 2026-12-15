using System.Collections;
using System.Collections.Generic;
using Ghaith.Core;
using Ghaith.Dialogue;
using Ghaith.Missions;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Side
{
    /// <summary>
    /// Level 3, the Root Cave: dark, with falling rocks, pits, crumbling ledges, spiders and rot blobs.
    /// Rotten roots (beat the guards → inspect → cut and drain) → compacted soil
    /// (inspect → loosen → release 3 earthworms) → the crystal arch opens.
    /// </summary>
    public class CaveLevel : MonoBehaviour
    {
        public const string MissionId = "L3_root_cave";

        public SidePlayer player;
        public QuestTree rotRoots, hardSoil;
        public List<RotSlime> guards = new List<RotSlime>();
        public ForestPortal portal;
        public DialogueSequence intro, firstHurt, foundRoots, rootsHealed, foundSoil, soilHealed, ending;
        public string nextScene = "00_MainMenu";

        private bool _reachedRoots, _reachedSoil, _toldHurt;
        private MissionManager M => MissionManager.Instance;

        private void Start()
        {
            ForestState.Reset();
            ForestState.HelpersIdleHint = "خلّي الديدان لحد ما تلاقي تربة مضغوطة محتاجاها.";
            ForestState.HelpersEmptyHint = "البرطمان فاضي. جمّع الديدان الوردي اللي في الكهف.";
            ForestState.Changed += OnResources;

            rotRoots.guards = guards.Count;
            foreach (var g in guards)
                g.Defeated += _ =>
                {
                    rotRoots.guards = Mathf.Max(0, rotRoots.guards - 1);
                    if (_reachedRoots && rotRoots.guards == 0) { M.Complete("guards"); M.AddObjective("scan1", "افحص الجذور بالعدسة"); }
                };
            player.Damaged += () =>
            {
                if (_toldHurt) return;
                _toldHurt = true;
                Say(firstHurt, null);
            };
            rotRoots.OnDiagnosed += _ => { M.Complete("scan1"); M.AddObjective("cut", "شيل الجذور العفنة واعمل مجرى بالجاروف"); };
            rotRoots.OnHealed += _ =>
            {
                M.Complete("cut");
                hardSoil.locked = false;
                Say(rootsHealed, () => M.AddObjective("go2", "كمّل جوه الكهف"));
            };
            hardSoil.OnDiagnosed += _ =>
            {
                M.Complete("scan2");
                M.AddObjective("loosen", "فكّك التربة بالجاروف");
                M.AddObjective("worms", $"جمّع {hardSoil.helpersNeeded} ديدان وأطلقهم في التربة (زرار 5)");
            };
            hardSoil.OnLoosened += _ => M.Complete("loosen");
            hardSoil.OnHealed += _ =>
            {
                M.Complete("worms");
                GameProgress.AddSeed("seed_roots");
                Say(soilHealed, () => { portal.Open(); M.AddObjective("gate", "ادخل بوابة الكريستال"); });
            };
            portal.Entered += () =>
            {
                M.Complete("gate");
                GameProgress.CompleteMission(MissionId, 4);
                Say(ending, () => GameUI.Instance.ShowReward("بذرة الجذور",
                    "عرفت إن الجذور محتاجة هوا زي ما محتاجة مياه: المياه الكتير بتعفّنها، والتربة المضغوطة بتخنقها، والديدان بتفكّك التربة وتغذّيها.",
                    () => GameUI.Instance.ShowLevelComplete("خلصت كهف الجذور!",
                        "عدّيت الضلمة والصخور ومخلوقات العفن. بذرة الجذور معاك.", nextScene)));
            };

            M.StartMission(MissionId, "سر كهف الجذور", new (string, string)[0]);
            StartCoroutine(Begin());
        }

        private void OnDestroy() => ForestState.Changed -= OnResources;

        private IEnumerator Begin()
        {
            yield return new WaitForSeconds(0.8f);
            Say(intro, () => M.AddObjective("go1", "انزل جوه الكهف ودوّر على الجذور المريضة"));
        }

        private void Update()
        {
            if (player == null) return;
            float x = player.transform.position.x;
            if (!_reachedRoots && M.Objectives.Count > 0 && x > rotRoots.transform.position.x - 5f)
            {
                _reachedRoots = true;
                M.Complete("go1");
                rotRoots.locked = false;
                Say(foundRoots, () =>
                {
                    if (rotRoots.guards > 0) M.AddObjective("guards", "اقفز فوق مخلوقات العفن اللي حوالين الجذور");
                    else M.AddObjective("scan1", "افحص الجذور بالعدسة");
                });
            }
            if (!_reachedSoil && !hardSoil.locked && x > hardSoil.transform.position.x - 4.5f)
            {
                _reachedSoil = true;
                M.Complete("go2");
                Say(foundSoil, () => M.AddObjective("scan2", "افحص التربة بالعدسة"));
            }
        }

        private void OnResources() { }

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
