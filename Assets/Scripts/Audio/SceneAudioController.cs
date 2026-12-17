using TTT.Gameplay;
using TTT.Data.Audio;
using TTT.Data.Boosters;
using TTT.Gameplay.Boosters;
using TTT.Level;
using TTT.Presentation;
using TTT.UI.Economy;
using UnityEngine;
namespace TTT.Audio
{
    public sealed class SceneAudioController : MonoBehaviour
    {
        [SerializeField] private bool gameplay;
        [SerializeField] private BoardInteractionController board;
        [SerializeField] private BoardGenerator generator;
        [SerializeField] private LevelCatalogLoader loader;
        [SerializeField] private BoosterController boosters;
        [SerializeField] private CarConsumeAnimator consume;
        [SerializeField] private CoinFlightView coins;
        private bool started;
        private int observedIndex = -1;
        private void OnEnable()
        {
            if (board != null) { board.RunStateChanged += OnState; board.CarClicked += OnCar; board.SessionReset += StopEffects; }
            if (generator != null) generator.BoardGenerated += EnterLevel;
            if (loader != null) loader.LevelLoaded += OnLevel;
            if (boosters != null) boosters.BoosterUsed += OnBooster;
            if (consume != null) consume.ConsumeStarted += OnMatch;
            if (coins != null) coins.CoinArrived += OnCoin;
        }
        private void Start()
        {
            AudioHost.Instance?.StopEffects(); AudioHost.Instance?.PlayMusic(gameplay);
            if (loader != null) observedIndex = loader.CurrentLevelIndex;
            started = true;
            if (gameplay && board != null && board.Session != null) Play(SoundCue.EnterLevel);
        }
        private void OnDisable()
        {
            if (board != null) { board.RunStateChanged -= OnState; board.CarClicked -= OnCar; board.SessionReset -= StopEffects; }
            if (generator != null) generator.BoardGenerated -= EnterLevel;
            if (loader != null) loader.LevelLoaded -= OnLevel;
            if (boosters != null) boosters.BoosterUsed -= OnBooster;
            if (consume != null) consume.ConsumeStarted -= OnMatch;
            if (coins != null) coins.CoinArrived -= OnCoin;
            StopEffects();
        }
        private static void Play(SoundCue cue) => AudioHost.Instance?.Play(cue);
        private static void StopEffects() => AudioHost.Instance?.StopEffects();
        private void EnterLevel() { if (started) Play(SoundCue.EnterLevel); }
        private void OnLevel(int index)
        {
            if (started && observedIndex >= 0 && observedIndex != index) Play(SoundCue.LevelChange);
            observedIndex = index;
        }
        private void OnCar(bool active) => Play(active ? SoundCue.ActiveCarClick : SoundCue.PassiveCarClick);
        private void OnMatch() => Play(SoundCue.CarMatch);
        private void OnCoin() => Play(SoundCue.Coin);
        private void OnBooster(BoosterType type)
        {
            switch (type)
            {
                case BoosterType.Undo: Play(SoundCue.Undo); break;
                case BoosterType.SuperUndo: Play(SoundCue.SuperUndo); break;
                case BoosterType.Shuffle: Play(SoundCue.Shuffle); break;
                case BoosterType.Magnet: Play(SoundCue.Magnet); break;
            }
        }
        private void OnState(BoardInteractionState phase)
        {
            switch (phase)
            {
                case BoardInteractionState.Won: Play(SoundCue.Win); break;
                case BoardInteractionState.Lost: Play(SoundCue.Lose); break;
            }
        }
    }
}
