using Telekinetic.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Telekinetic.UI
{
    /// <summary>
    /// Recolours the centre crosshair based on whether the telekinetic glove sees a
    /// grabbable asteroid in front of the player.
    /// </summary>
    [DisallowMultipleComponent]
    public class CrosshairController : MonoBehaviour
    {
        [SerializeField] private TelekineticGlove glove;
        [SerializeField] private Image crosshairImage;
        [SerializeField] private Color idleColor = new(1f, 1f, 1f, 0.55f);
        [SerializeField] private Color targetColor = new(1f, 0.6f, 0.2f, 1f);
        [SerializeField] private Vector2 idleScale = Vector2.one;
        [SerializeField] private Vector2 targetScale = new(1.35f, 1.35f);

        private RectTransform rect;

        private void Awake()
        {
            if (crosshairImage != null) rect = crosshairImage.rectTransform;
        }

        private void Update()
        {
            if (glove == null || crosshairImage == null) return;
            bool hasTarget = glove.HasTargetInSight && !glove.IsHolding;
            crosshairImage.color = hasTarget ? targetColor : idleColor;
            if (rect != null) rect.localScale = hasTarget ? (Vector3)targetScale : (Vector3)idleScale;
        }
    }
}
