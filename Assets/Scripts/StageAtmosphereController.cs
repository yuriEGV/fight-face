using UnityEngine;

namespace FightFace
{
    /// <summary>
    /// Embellece cada escenario con iluminación ambiental cinematográfica, viñeta superior
    /// para máximo contraste del HUD, brillo de suelo y un pool fijo de 22 partículas
    /// flotantes (cero GC en ejecución) adaptadas a la temática de cada arena.
    /// </summary>
    public class StageAtmosphereController : MonoBehaviour
    {
        public static StageAtmosphereController Instance { get; private set; }

        private const int ParticleCount = 22;

        private SpriteRenderer topVignette;
        private SpriteRenderer floorGlow;
        private SpriteRenderer ambientTint;

        private Transform[] particles;
        private SpriteRenderer[] particleRenderers;
        private Vector2[] velocities;
        private float[] phases;
        private float[] baseScales;
        private bool risingMode = true;
        private Color particleColorA = new Color(1f, 0.85f, 0.4f, 0.45f);
        private Color particleColorB = new Color(1f, 0.55f, 0.2f, 0.35f);

        private static Sprite s_DotSprite;
        private static Sprite s_GradSprite;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(this);
                return;
            }

            BuildLayers();
        }

        private void BuildLayers()
        {
            if (particles != null) return;

            EnsureSprites();

            GameObject root = new GameObject("StageAtmosphereRoot");
            root.transform.SetParent(transform, false);

            // 1) Viñeta superior oscura para contraste del HUD de barras de vida
            var tv = new GameObject("TopHudVignette");
            tv.transform.SetParent(root.transform, false);
            tv.transform.position = new Vector3(0f, 4.7f, 4.2f);
            tv.transform.localScale = new Vector3(24f, 3.6f, 1f);
            topVignette = tv.AddComponent<SpriteRenderer>();
            topVignette.sprite = s_GradSprite;
            topVignette.color = new Color(0.02f, 0.02f, 0.06f, 0.52f);
            topVignette.sortingOrder = -15;

            // 2) Luz/brillo suave sobre el piso del ring
            var fg = new GameObject("FloorGlowStrip");
            fg.transform.SetParent(root.transform, false);
            fg.transform.position = new Vector3(0f, -3.1f, 4.3f);
            fg.transform.localScale = new Vector3(22f, 2.2f, 1f);
            fg.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            floorGlow = fg.AddComponent<SpriteRenderer>();
            floorGlow.sprite = s_GradSprite;
            floorGlow.color = new Color(1f, 0.72f, 0.32f, 0.16f);
            floorGlow.sortingOrder = -14;

            // 3) Tinte ambiental muy sutil sobre el fondo para unificar el estilo
            var amb = new GameObject("AmbientWash");
            amb.transform.SetParent(root.transform, false);
            amb.transform.position = new Vector3(0f, 0.6f, 4.5f);
            amb.transform.localScale = new Vector3(24f, 13f, 1f);
            ambientTint = amb.AddComponent<SpriteRenderer>();
            ambientTint.sprite = s_DotSprite;
            ambientTint.color = new Color(0.95f, 0.75f, 0.45f, 0.04f);
            ambientTint.sortingOrder = -16;

            // 4) Pool fijo de partículas ambientales (cero allocaciones por frame)
            particles = new Transform[ParticleCount];
            particleRenderers = new SpriteRenderer[ParticleCount];
            velocities = new Vector2[ParticleCount];
            phases = new float[ParticleCount];
            baseScales = new float[ParticleCount];

            for (int i = 0; i < ParticleCount; i++)
            {
                var p = new GameObject($"AmbParticle_{i}");
                p.transform.SetParent(root.transform, false);
                p.transform.position = new Vector3(Random.Range(-9.5f, 9.5f), Random.Range(-3.2f, 5.2f), 4.0f);
                var sr = p.AddComponent<SpriteRenderer>();
                sr.sprite = s_DotSprite;
                sr.sortingOrder = -12;
                particles[i] = p.transform;
                particleRenderers[i] = sr;
                phases[i] = Random.Range(0f, Mathf.PI * 2f);
                baseScales[i] = Random.Range(0.08f, 0.22f);
                velocities[i] = new Vector2(Random.Range(-0.25f, 0.25f), Random.Range(0.35f, 0.90f));
            }
        }

        public void ApplyAtmosphereForStage(StageType stage, FighterBodyType fallbackOpponent)
        {
            if (particles == null) BuildLayers();

            StageType target = (stage == StageType.Auto) ? FaceLoader.GetHomeStageForFighter(fallbackOpponent) : stage;

            switch (target)
            {
                case StageType.ChefKitchen:
                    ambientTint.color = new Color(1.0f, 0.35f, 0.08f, 0.08f);
                    floorGlow.color = new Color(1.0f, 0.50f, 0.12f, 0.22f);
                    particleColorA = new Color(1.0f, 0.85f, 0.25f, 0.65f);
                    particleColorB = new Color(1.0f, 0.32f, 0.08f, 0.50f);
                    risingMode = true;
                    break;
                case StageType.DosCabezasScrapyard:
                case StageType.GordoMarket:
                    ambientTint.color = new Color(1.0f, 0.55f, 0.15f, 0.06f);
                    floorGlow.color = new Color(1.0f, 0.60f, 0.20f, 0.18f);
                    particleColorA = new Color(1.0f, 0.78f, 0.30f, 0.55f);
                    particleColorB = new Color(1.0f, 0.42f, 0.15f, 0.42f);
                    risingMode = true;
                    break;
                case StageType.GuerreraBamboo:
                case StageType.FlacoDojo:
                    ambientTint.color = new Color(0.28f, 0.62f, 0.46f, 0.07f);
                    floorGlow.color = new Color(0.60f, 0.95f, 0.68f, 0.14f);
                    particleColorA = new Color(0.95f, 1.0f, 0.70f, 0.52f);
                    particleColorB = new Color(1.0f, 0.72f, 0.82f, 0.45f);
                    risingMode = false;
                    break;
                case StageType.MujerRooftop:
                    ambientTint.color = new Color(0.45f, 0.12f, 0.78f, 0.09f);
                    floorGlow.color = new Color(0.18f, 0.88f, 1.0f, 0.20f);
                    particleColorA = new Color(0.15f, 0.95f, 1.0f, 0.58f);
                    particleColorB = new Color(1.0f, 0.22f, 0.78f, 0.50f);
                    risingMode = true;
                    break;
                case StageType.MusculosoBeach:
                case StageType.PlayeroPool:
                    ambientTint.color = new Color(1.0f, 0.62f, 0.28f, 0.06f);
                    floorGlow.color = new Color(1.0f, 0.82f, 0.38f, 0.18f);
                    particleColorA = new Color(1.0f, 0.94f, 0.58f, 0.50f);
                    particleColorB = new Color(0.25f, 0.92f, 1.0f, 0.38f);
                    risingMode = true;
                    break;
                case StageType.PijameroBedroom:
                    ambientTint.color = new Color(0.32f, 0.28f, 0.72f, 0.08f);
                    floorGlow.color = new Color(0.68f, 0.60f, 1.0f, 0.16f);
                    particleColorA = new Color(1.0f, 0.95f, 0.68f, 0.58f);
                    particleColorB = new Color(0.82f, 0.74f, 1.0f, 0.48f);
                    risingMode = true;
                    break;
                case StageType.OficinistaOffice:
                    ambientTint.color = new Color(0.35f, 0.45f, 0.75f, 0.07f);
                    floorGlow.color = new Color(0.62f, 0.78f, 1.0f, 0.14f);
                    particleColorA = new Color(0.95f, 0.96f, 1.0f, 0.45f);
                    particleColorB = new Color(0.65f, 0.78f, 0.98f, 0.35f);
                    risingMode = false;
                    break;
                case StageType.MGMGrand:
                default:
                    ambientTint.color = new Color(0.85f, 0.68f, 0.20f, 0.06f);
                    floorGlow.color = new Color(1.0f, 0.85f, 0.32f, 0.22f);
                    particleColorA = new Color(1.0f, 0.92f, 0.45f, 0.60f);
                    particleColorB = new Color(1.0f, 1.0f, 1.0f, 0.48f);
                    risingMode = true;
                    break;
            }

            for (int i = 0; i < ParticleCount; i++)
            {
                float spdY = risingMode ? Random.Range(0.28f, 0.78f) : -Random.Range(0.25f, 0.62f);
                velocities[i] = new Vector2(Random.Range(-0.32f, 0.32f), spdY);
                particleRenderers[i].color = (i % 2 == 0) ? particleColorA : particleColorB;
            }
        }

        private void Update()
        {
            if (particles == null) return;
            float dt = Time.deltaTime;
            float now = Time.time;

            for (int i = 0; i < ParticleCount; i++)
            {
                Transform pt = particles[i];
                if (pt == null) continue;

                Vector3 pos = pt.position;
                pos.x += (velocities[i].x + Mathf.Sin(now * 1.3f + phases[i]) * 0.22f) * dt;
                pos.y += velocities[i].y * dt;

                if (pos.y > 5.6f) { pos.y = -3.4f; pos.x = Random.Range(-9.5f, 9.5f); }
                else if (pos.y < -3.6f) { pos.y = 5.4f; pos.x = Random.Range(-9.5f, 9.5f); }
                if (pos.x > 10.2f) pos.x = -10.2f;
                else if (pos.x < -10.2f) pos.x = 10.2f;

                pt.position = pos;

                float twinkle = 0.65f + 0.35f * Mathf.Sin(now * 3.1f + phases[i]);
                float sc = baseScales[i] * twinkle;
                pt.localScale = new Vector3(sc, sc, 1f);
            }
        }

        private static void EnsureSprites()
        {
            if (s_DotSprite == null)
            {
                const int N = 32;
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                float half = N * 0.5f;
                for (int y = 0; y < N; y++)
                {
                    for (int x = 0; x < N; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                        float a = Mathf.Clamp01(1f - d);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                }
                tex.Apply();
                s_DotSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            }

            if (s_GradSprite == null)
            {
                const int H = 32;
                var tex = new Texture2D(2, H, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < H; y++)
                {
                    float a = (float)y / (H - 1);
                    Color c = new Color(1f, 1f, 1f, a * a);
                    tex.SetPixel(0, y, c);
                    tex.SetPixel(1, y, c);
                }
                tex.Apply();
                s_GradSprite = Sprite.Create(tex, new Rect(0, 0, 2, H), new Vector2(0.5f, 0.5f), 2f);
            }
        }
    }
}
