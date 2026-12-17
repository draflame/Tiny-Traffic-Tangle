using UnityEngine;
namespace TTT.Data.Navigation
{
    [CreateAssetMenu(fileName = "SceneFlowConfig", menuName = "TTT/Navigation/Scene Flow")]
    public sealed class SceneFlowConfig : ScriptableObject
    {
        [SerializeField] private string menuScene = "Menu_Scene", gameplayScene = "Gameplay_Scene";
        [SerializeField] private LevelCatalog catalog;
        public string MenuScene => menuScene;
        public string GameplayScene => gameplayScene;
        public LevelCatalog Catalog => catalog;
    }
}
