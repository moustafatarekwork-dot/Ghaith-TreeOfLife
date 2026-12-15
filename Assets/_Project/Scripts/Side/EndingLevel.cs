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
    /// Level 6, the ending: a calm walk through the healed world. Each memory sign recaps one
    /// level's lesson; after all of them Ghaith celebrates at the Tree of Life and the credits roll.
    /// </summary>
    public class EndingLevel : MonoBehaviour
    {
        public const string MissionId = "L6_ending";

        public SidePlayer player;
        public MemoryStone[] memories;
        public FinalTree tree;
        public ParticleSystem[] fireworks;
        public DialogueSequence intro, allRead, finale;
        public string replayScene = "10_AncientForest";

        private int _read;
        private MissionManager M => MissionManager.Instance;

        private void Start()
        {
            ForestState.Reset();
            foreach (var m in memories) m.OnRead += OnMemory;
            tree.Celebrate += () => StartCoroutine(Finale());
            M.StartMission(MissionId, "الخاتمة: عالم غراس", new (string, string)[0]);
            StartCoroutine(Begin());
        }

        private IEnumerator Begin()
        {
            yield return new WaitForSeconds(0.8f);
            Say(intro, () => M.AddObjective("mem", "اقرا لافتات ذكريات الرحلة (4 لافتات)"));
        }

        private void OnMemory(MemoryStone s)
        {
            _read++;
            AudioCue.Play(AudioCue.Kind.Checkpoint);
            if (_read < memories.Length)
            {
                player.Hint($"ذكرى {_read} من {memories.Length}.. كمّل يمين!");
                return;
            }
            M.Complete("mem");
            tree.locked = false;
            Say(allRead, () => M.AddObjective("tree", "روح لشجرة الحياة واحتفل معاها (E)"));
        }

        private IEnumerator Finale()
        {
            M.Complete("tree");
            GameProgress.CompleteMission(MissionId, 6);
            AudioCue.PlayMusic("ending", 2f);
            player.PlayAction("celebrate", null);
            for (int round = 0; round < 2; round++)
                foreach (var f in fireworks)
                {
                    if (f) f.Play();
                    AudioCue.Play(AudioCue.Kind.PickupSeed, 0.6f);
                    yield return new WaitForSeconds(0.45f);
                }
            yield return new WaitForSeconds(0.6f);
            bool done = false;
            Say(finale, () => done = true);
            while (!done) yield return null;
            StartCoroutine(Sparkle());
            GameUI.Instance.ShowCredits("النهاية", "غيث: سر شجرة الحياة", new List<string>
            {
                "شخّصنا قبل ما نعالج.. في كل مرحلة.",
                "الغابة القديمة: نفس العَرَض، أسباب مختلفة.",
                "وادي النباتات: الدعسوقة والنحلة أصحابنا.",
                "كهف الجذور: الجذور محتاجة هوا، ودود الأرض بيساعدها.",
                "المزارع الصغير: سماد، بذرة، مياه بحساب، وحماية.",
                "شجرة الحياة: صحة النبات = توازن.",
                "مشروع تخرج — فريق غراس",
                "شكرًا إنك لعبت! ازرع شجرة حقيقية النهارده.",
            }, replayScene);
        }

        // keep the sky busy behind the credits
        private IEnumerator Sparkle()
        {
            while (true)
            {
                foreach (var f in fireworks) { if (f) f.Play(); yield return new WaitForSeconds(1.1f); }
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
