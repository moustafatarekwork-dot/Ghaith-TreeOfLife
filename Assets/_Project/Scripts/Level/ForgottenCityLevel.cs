using System.Collections;
using System.Collections.Generic;
using Ghaith.Collectibles;
using Ghaith.Core;
using Ghaith.Dialogue;
using Ghaith.Missions;
using Ghaith.Plants;
using Ghaith.UI;
using Ghaith.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ghaith.Level
{
    /// <summary>
    /// Level 1 — The Forgotten City. The player is Ghaith.
    /// Flow: intro → diagnose 3 wilted seedlings in the garden → go to the dry fountain →
    /// the fountain flows again and releases the Seed of Knowledge → the city starts turning green.
    /// </summary>
    public class ForgottenCityLevel : MonoBehaviour
    {
        public const string MissionId = "L1_forgotten_city";

        public DiagnosablePlant[] plants;
        public SeedCollectible seed;
        public SimpleInteractable fountain;
        public Transform fountainWater;
        public ParticleSystem fountainSpray;
        public ObjectiveBeacon gardenBeacon;
        public ObjectiveBeacon fountainBeacon;
        public RestorableGroup cityRestore;
        public Volume restoredVolume;
        public DialogueSequence introDialogue;
        public DialogueSequence midDialogue;
        public DialogueSequence allPlantsDialogue;
        public DialogueSequence outroDialogue;
        public string nextScene = "02_ValleyOfPlants";

        private enum Stage { Intro, Diagnose, GoToFountain, CollectSeed, Done }
        private Stage _stage = Stage.Intro;

        private void Start()
        {
            seed.gameObject.SetActive(false);
            seed.Collected += OnSeedCollected;
            foreach (var p in plants) { p.Locked = true; p.Diagnosed += OnPlantDiagnosed; }

            fountain.Prompt = "اضغط E لفحص النافورة";
            fountain.Enabled = () => _stage == Stage.GoToFountain;
            fountain.OnInteract = OnFountain;
            if (fountainWater) fountainWater.gameObject.SetActive(false);
            if (restoredVolume) restoredVolume.weight = 0f;

            MissionManager.Instance.StartMission(MissionId, "لغز المدينة المنسية", new (string, string)[0]);
            GameInput.SetCursorFree(false);
            StartCoroutine(BeginAfter(1.2f));
        }

        private IEnumerator BeginAfter(float delay)
        {
            yield return new WaitForSeconds(delay);
            GameUI.Instance.ShowDialogue(introDialogue, () =>
            {
                _stage = Stage.Diagnose;
                for (int i = 0; i < plants.Length; i++)
                {
                    plants[i].Locked = false;
                    MissionManager.Instance.AddObjective("plant_" + i, "افحص " + plants[i].Case.plantName + " في الجنينة");
                }
                if (gardenBeacon) gardenBeacon.SetOn(true);
            });
        }

        private void OnPlantDiagnosed(DiagnosablePlant plant)
        {
            int index = System.Array.IndexOf(plants, plant);
            MissionManager.Instance.Complete("plant_" + index);

            int solved = 0;
            foreach (var p in plants) if (p.Solved) solved++;

            if (solved == plants.Length)
            {
                _stage = Stage.GoToFountain;
                if (gardenBeacon) gardenBeacon.SetOn(false);
                if (fountainBeacon) fountainBeacon.SetOn(true);
                GameUI.Instance.ShowDialogue(allPlantsDialogue);
                MissionManager.Instance.AddObjective("fountain", "روح للنافورة اللي في نص المدينة");
            }
            else if (solved == 1 && midDialogue != null)
            {
                GameUI.Instance.ShowDialogue(midDialogue);
            }
        }

        private void OnFountain()
        {
            _stage = Stage.CollectSeed;
            if (fountainBeacon) fountainBeacon.SetOn(false);
            GameUI.Instance.ShowDialogue(outroDialogue, () =>
            {
                MissionManager.Instance.Complete("fountain");
                StartCoroutine(FountainFlows());
            });
        }

        private IEnumerator FountainFlows()
        {
            if (fountainWater)
            {
                fountainWater.gameObject.SetActive(true);
                Vector3 full = fountainWater.localScale;
                for (float t = 0; t < 1f; t += Time.deltaTime / 2.5f)
                {
                    fountainWater.localScale = new Vector3(full.x, Mathf.Lerp(0.01f, full.y, t), full.z);
                    yield return null;
                }
                fountainWater.localScale = full;
            }
            if (fountainSpray) fountainSpray.Play();
            AudioCue.Play(AudioCue.Kind.Correct);

            Vector3 top = fountain.transform.position + Vector3.up * 2.2f;
            seed.transform.position = top - Vector3.up * 1.2f;
            seed.gameObject.SetActive(true);
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.5f)
            {
                seed.transform.position = Vector3.Lerp(top - Vector3.up * 1.2f, top, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            seed.SetBase(top);
            MissionManager.Instance.AddObjective("seed", "خد بذرة المعرفة");
        }

        private void OnSeedCollected(SeedCollectible s)
        {
            _stage = Stage.Done;
            MissionManager.Instance.Complete("seed");
            GameProgress.CompleteMission(MissionId, 2);
            if (cityRestore) cityRestore.Restore();
            StartCoroutine(FadeVolume());
            GameUI.Instance.ShowReward("بذرة المعرفة", "اتعلمت إن التشخيص بييجي قبل العلاج، وإن مش كل نبتة دبلانة محتاجة مياه.",
                () => StartCoroutine(CompleteAfter(3.5f)));
        }

        private IEnumerator FadeVolume()
        {
            if (restoredVolume == null) yield break;
            for (float t = 0; t < 1f; t += Time.deltaTime / 4f)
            {
                restoredVolume.weight = t;
                yield return null;
            }
            restoredVolume.weight = 1f;
        }

        private IEnumerator CompleteAfter(float delay)
        {
            yield return new WaitForSeconds(delay);
            GameUI.Instance.ShowLevelComplete("خلصت المرحلة الأولى!",
                "المدينة بدأت ترجع لها الحياة. البذرة الأولى معاك، وفاضل أربعة.", nextScene);
        }
    }
}
