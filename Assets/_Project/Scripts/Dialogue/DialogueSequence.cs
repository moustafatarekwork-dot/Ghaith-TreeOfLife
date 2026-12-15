using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ghaith.Dialogue
{
    [Serializable]
    public class DialogueLine
    {
        public string speaker;   // e.g. "غيث" or "أنت"
        [TextArea(2, 5)] public string text;

        public DialogueLine(string speaker, string text)
        {
            this.speaker = speaker;
            this.text = text;
        }
    }

    /// <summary>
    /// A conversation stored as data (ScriptableObject) so writers can edit dialogue
    /// in the Inspector without touching code.
    /// </summary>
    [CreateAssetMenu(menuName = "Ghaith/Dialogue Sequence", fileName = "Dialogue_")]
    public class DialogueSequence : ScriptableObject
    {
        public string id;
        public List<DialogueLine> lines = new List<DialogueLine>();
    }
}
