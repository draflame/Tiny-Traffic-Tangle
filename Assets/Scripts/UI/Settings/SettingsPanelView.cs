using TMPro;
using TTT.Audio;
using TTT.Gameplay;
using TTT.Navigation;
using TTT.Settings;
using TTT.UI.Animation;
using UnityEngine;
using UnityEngine.InputSystem;
namespace TTT.UI.Settings
{
    public sealed class SettingsPanelView : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Button openButton, musicButton, soundButton, resumeButton, homeButton;
        [SerializeField] private UnityEngine.UI.Slider volumeSlider;
        [SerializeField] private UnityEngine.UI.Image musicIcon, soundIcon;
        [SerializeField] private Sprite musicOn, musicOff, soundOn, soundOff;
        [SerializeField] private TMP_Text volumeText, messageText, homeHint, resumeLabel;
        [SerializeField] private UIPanelTween popup;
        [SerializeField] private GameplayPauseController pause;
        [SerializeField] private SceneFlowController flow;
        private AudioSettingsService settings;
        private bool closing;
        public bool IsOpen => popup != null && popup.gameObject.activeSelf;
        private void OnEnable()
        {
            settings = AudioHost.Instance?.Settings;
            if (settings != null) settings.Changed += Refresh;
            openButton.onClick.AddListener(Open); resumeButton.onClick.AddListener(Close);
            musicButton.onClick.AddListener(ToggleMusic); soundButton.onClick.AddListener(ToggleSound);
            homeButton.onClick.AddListener(Home); volumeSlider.onValueChanged.AddListener(Volume);
            if (flow != null) flow.Changed += Refresh;
            if (popup != null) popup.Hidden += OnPopupHidden;
            Refresh();
        }
        private void OnDisable()
        {
            if (settings != null) settings.Changed -= Refresh;
            openButton.onClick.RemoveListener(Open); resumeButton.onClick.RemoveListener(Close);
            musicButton.onClick.RemoveListener(ToggleMusic); soundButton.onClick.RemoveListener(ToggleSound);
            homeButton.onClick.RemoveListener(Home); volumeSlider.onValueChanged.RemoveListener(Volume);
            if (flow != null) flow.Changed -= Refresh;
            if (popup != null) popup.Hidden -= OnPopupHidden;
            pause?.Resume(); closing = false;
            if (popup != null) popup.HideInstant();
        }
        private void Update()
        {
            if (openButton != null) openButton.interactable = (flow == null || !flow.IsLoading)
                && (pause == null || pause.Board.RunState != BoardInteractionState.Resolving);
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { if (IsOpen) Close(); else Open(); }
        }
        public void Open()
        {
            if (closing || IsOpen || flow != null && flow.IsLoading) return;
            if (pause != null && !pause.TryPause()) return;
            popup.Open(); Refresh();
        }
        public void Close()
        {
            if (!IsOpen || closing || flow != null && flow.IsLoading) return;
            closing = true; popup.Close();
        }
        private void OnPopupHidden() { closing = false; pause?.Resume(); }
        private void ToggleMusic() { if (settings != null) settings.SetMusicEnabled(!settings.Current.MusicEnabled); }
        private void ToggleSound() { if (settings != null) settings.SetSoundEnabled(!settings.Current.SoundEnabled); }
        private void Volume(float value) => settings?.SetMasterVolume(value);
        private void Home() { if (flow != null && flow.TryHome()) popup.HideInstant(); else Refresh(); }
        public void Refresh()
        {
            if (settings == null) return;
            var data = settings.Current;
            musicIcon.sprite = data.MusicEnabled ? musicOn : musicOff;
            soundIcon.sprite = data.SoundEnabled ? soundOn : soundOff;
            volumeSlider.SetValueWithoutNotify(data.MasterVolume);
            volumeText.text = "VOLUME  " + Mathf.RoundToInt(data.MasterVolume * 100) + "%";
            homeButton.gameObject.SetActive(pause != null); homeHint.gameObject.SetActive(pause != null);
            if (resumeLabel != null) resumeLabel.text = pause != null ? "RESUME" : "CLOSE";
            if (pause != null) homeHint.text = pause.Board.RunState == BoardInteractionState.Won
                ? "Level complete. No life lost." : "Leaving an unfinished played level costs 1 life.";
            messageText.text = flow != null ? flow.Message : "";
            var enabled = flow == null || !flow.IsLoading;
            homeButton.interactable = resumeButton.interactable = enabled;
        }
    }
}
