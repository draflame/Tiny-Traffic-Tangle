using UnityEngine;

namespace TTT.Data.UI
{
    [CreateAssetMenu(fileName = "UIPunchTweenConfig", menuName = "TTT/UI/Punch Tween Config")]
    public sealed class UIPunchTweenConfig : ScriptableObject
    {
        [SerializeField] private Vector3 strength = new Vector3(0.18f, 0.18f, 0f);
        [SerializeField, Min(0.01f)] private float duration = 0.22f;
        [SerializeField, Range(1, 20)] private int vibrato = 4;
        [SerializeField, Range(0f, 1f)] private float elasticity = 0.5f;
        public Vector3 Strength => strength;
        public float Duration => duration;
        public int Vibrato => vibrato;
        public float Elasticity => elasticity;
    }
}
