using TMPro;
using UnityEngine;

namespace TTT.Data.UI
{
    [CreateAssetMenu(fileName = "ResultVisualConfig", menuName = "TTT/UI/Result Visual Config")]
    public sealed class ResultVisualConfig : ScriptableObject
    {
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Sprite winFrame, loseFrame;
        [SerializeField] private Sprite winRibbon, loseRibbon;
        [SerializeField] private Sprite winIllustration, loseIllustration;
        [SerializeField] private Color winBackground = new Color(1f, .96f, .84f);
        [SerializeField] private Color loseBackground = new Color(.84f, .95f, 1f);
        [SerializeField] private Color winRibbonBackground = new Color(1f, .77f, .02f);
        [SerializeField] private Color loseRibbonBackground = new Color(.57f, .025f, .85f);

        public TMP_FontAsset Font => font;
        public Sprite Frame(bool won) => won ? winFrame : loseFrame;
        public Sprite Ribbon(bool won) => won ? winRibbon : loseRibbon;
        public Sprite Illustration(bool won) => won ? winIllustration : loseIllustration;
        public Color Background(bool won) => won ? winBackground : loseBackground;
        public Color RibbonBackground(bool won) => won ? winRibbonBackground : loseRibbonBackground;
    }
}
