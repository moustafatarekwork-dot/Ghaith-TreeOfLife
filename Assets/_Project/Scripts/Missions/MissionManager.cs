using System;
using System.Collections.Generic;
using Ghaith.UI;
using UnityEngine;

namespace Ghaith.Missions
{
    [Serializable]
    public class MissionObjective
    {
        public string id;
        public string text;      // Arabic objective shown in the HUD
        public bool done;
    }

    /// <summary>
    /// Tracks the active mission and its objectives, and keeps the HUD in sync.
    /// Levels start missions and tick objectives; the manager knows nothing about plants or NPCs.
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        public static MissionManager Instance { get; private set; }

        public string MissionId { get; private set; }
        public string MissionTitle { get; private set; }
        public IReadOnlyList<MissionObjective> Objectives => _objectives;

        public event Action<string> ObjectiveCompleted;
        public event Action AllObjectivesCompleted;

        private readonly List<MissionObjective> _objectives = new List<MissionObjective>();

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        public void StartMission(string id, string title, IEnumerable<(string id, string text)> objectives)
        {
            MissionId = id;
            MissionTitle = title;
            _objectives.Clear();
            foreach (var (oid, text) in objectives)
                _objectives.Add(new MissionObjective { id = oid, text = text, done = false });
            Refresh();
        }

        public void AddObjective(string id, string text)
        {
            _objectives.Add(new MissionObjective { id = id, text = text });
            Refresh();
        }

        public bool IsDone(string objectiveId)
        {
            var o = _objectives.Find(x => x.id == objectiveId);
            return o != null && o.done;
        }

        public void Complete(string objectiveId)
        {
            var o = _objectives.Find(x => x.id == objectiveId);
            if (o == null || o.done) return;
            o.done = true;
            Refresh();
            ObjectiveCompleted?.Invoke(objectiveId);
            if (_objectives.TrueForAll(x => x.done)) AllObjectivesCompleted?.Invoke();
        }

        private void Refresh()
        {
            if (GameUI.Instance != null) GameUI.Instance.ShowMission(MissionTitle, _objectives);
        }
    }
}
