using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ghaith.Plants
{
    [Serializable]
    public class DiagnosisOption
    {
        public string text;
        public bool correct;
        [TextArea(2, 4)] public string feedback; // educational explanation shown after choosing
    }

    /// <summary>
    /// One diagnosis case: what the player sees when examining the plant, the question,
    /// and the answers with their explanations. Predefined data, no biology simulation.
    /// </summary>
    [CreateAssetMenu(menuName = "Ghaith/Plant Case", fileName = "PlantCase_")]
    public class PlantCase : ScriptableObject
    {
        public string id;
        public string plantName;
        [TextArea] public string leaves;
        [TextArea] public string soil;
        [TextArea] public string roots;
        [TextArea] public string question;
        public List<DiagnosisOption> options = new List<DiagnosisOption>();
        [TextArea] public string learnedFact; // saved to the adventurer's notebook later
    }
}
