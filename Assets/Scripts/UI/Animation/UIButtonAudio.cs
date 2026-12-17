using UnityEngine;
namespace TTT.UI.Animation
{
    [DisallowMultipleComponent, RequireComponent(typeof(UnityEngine.UI.Button))]
    public sealed class UIButtonAudio : MonoBehaviour
    {
        private UnityEngine.UI.Button button;
        private void Awake() => button = GetComponent<UnityEngine.UI.Button>();
        private void OnEnable() { if (button == null) button = GetComponent<UnityEngine.UI.Button>(); button.onClick.AddListener(Play); }
        private void OnDisable() { if (button != null) button.onClick.RemoveListener(Play); }
        private void Play() => TTT.Audio.AudioHost.Instance?.PlayClick();
    }
}
