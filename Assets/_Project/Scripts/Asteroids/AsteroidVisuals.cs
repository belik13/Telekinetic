using UnityEngine;

namespace Telekinetic.Asteroids
{
    /// <summary>
    /// Per-instance visual variation for pooled asteroids. Uses
    /// <see cref="MaterialPropertyBlock"/> (GPU Instancing friendly — no material
    /// clones) plus random non-uniform scale and rotation so spawned asteroids
    /// don't look like a row of identical grey spheres.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    [DisallowMultipleComponent]
    public class AsteroidVisuals : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private float minScaleMul = 0.85f;
        [SerializeField] private float maxScaleMul = 1.20f;
        [SerializeField] private Color baseTint = new(0.72f, 0.65f, 0.58f);
        [SerializeField, Range(0f, 0.5f)] private float brightnessJitter = 0.25f;
        [SerializeField, Range(0f, 0.1f)] private float hueJitter = 0.04f;

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock block;
        private Vector3 baseScale;
        private bool initialised;

        private void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            block = new MaterialPropertyBlock();
            baseScale = transform.localScale;
            initialised = true;
        }

        private void OnEnable()
        {
            if (!initialised) Awake();
            Randomise();
        }

        private void Randomise()
        {
            // Slight HSV jitter around the configured tint.
            Color.RGBToHSV(baseTint, out float h, out float s, out float v);
            h = Mathf.Repeat(h + Random.Range(-hueJitter, hueJitter), 1f);
            v = Mathf.Clamp01(v + Random.Range(-brightnessJitter, brightnessJitter));
            var c = Color.HSVToRGB(h, s, v);

            block.Clear();
            block.SetColor(BaseColorId, c);
            meshRenderer.SetPropertyBlock(block);

            // Non-uniform scale around the baseline keeps the shape from looking
            // like a perfect sphere from every angle.
            float sx = Random.Range(minScaleMul, maxScaleMul);
            float sy = Random.Range(minScaleMul, maxScaleMul);
            float sz = Random.Range(minScaleMul, maxScaleMul);
            transform.localScale = new Vector3(baseScale.x * sx, baseScale.y * sy, baseScale.z * sz);

            transform.localRotation = Random.rotation;
        }
    }
}
