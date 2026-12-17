using System;
using TMPro;
using TTT.Data.Boosters;
using UnityEngine;

namespace TTT.UI.Boosters
{
    [Serializable]
    public sealed class BoosterButtonBinding
    {
        [SerializeField] private BoosterType type;
        [SerializeField] private UnityEngine.UI.Button button;
        [SerializeField] private TMP_Text label;
        public BoosterType Type => type;
        public UnityEngine.UI.Button Button => button;
        public TMP_Text Label => label;
    }
}
