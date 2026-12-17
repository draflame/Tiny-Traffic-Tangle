using UnityEngine;
namespace TTT.Navigation
{
    public static class LevelLaunchRequest
    {
        private static int? index;
        public static void Set(int value) => index = Mathf.Max(0, value);
        public static int Consume(int fallback) { var value = index ?? fallback; index = null; return value; }
        public static void Clear() => index = null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Clear();
    }
}
