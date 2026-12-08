using UnityEngine;

namespace AstralDeep.SystemView
{
    /// <summary>
    /// Root of a body model in scaled space (star, rocky or gas planet, moon). The editor sizes its model so the surface
    /// is 1 unit across, so the builder only scales the root to the body's diameter.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlanetModel : MonoBehaviour
    {
        #region Constants
        private static readonly int RampTexId = Shader.PropertyToID("_RampTex");
        private static readonly int NoiseParamsId = Shader.PropertyToID("_NoiseParams");
        private static readonly int NoiseParams2Id = Shader.PropertyToID("_NoiseParams2");
        private static readonly int ShapeParamsId = Shader.PropertyToID("_ShapeParams");
        private static readonly int GasParamsId = Shader.PropertyToID("_GasParams");
        private static readonly int NoiseOffsetId = Shader.PropertyToID("_NoiseOffset");
        private static readonly int FeatureParamsId = Shader.PropertyToID("_FeatureParams");
        private static readonly int AtmoColorId = Shader.PropertyToID("_AtmoColor");
        private static readonly int AtmoSunsetColorId = Shader.PropertyToID("_AtmoSunsetColor");
        private static readonly int AtmoParamsId = Shader.PropertyToID("_AtmoParams");
        private static readonly int AtmoFadeId = Shader.PropertyToID("_AtmoFade");
        private static readonly int StarParamsId = Shader.PropertyToID("_StarParams");
        private static readonly int CoronaParamsId = Shader.PropertyToID("_CoronaParams");
        private static readonly int StarTintId = Shader.PropertyToID("_StarTint");
        private static readonly int GlowWidthId = Shader.PropertyToID("_GlowWidth");
        private static readonly int GlowFollowsId = Shader.PropertyToID("_GlowFollowsSurface");
        private static readonly int WidthMultiplierId = Shader.PropertyToID("_WidthMultiplier");
        private static readonly int RingParamsId = Shader.PropertyToID("_RingParams");
        private static readonly int BodyParamsId = Shader.PropertyToID("_BodyParamsWS");
        private static readonly int BodyLodId = Shader.PropertyToID("_BodyLodParams");
        private const float DefaultAmbient = 0.03f;
        private const float CloudScale = 1.014f;
        #endregion

        #region Inspector
        [SerializeField, Tooltip("The sphere, drawn with a planet or star material.")]
        private Renderer _surface;
        [SerializeField, Tooltip("Optional ring, hidden unless the planet has one.")]
        private Renderer _ring;
        [SerializeField, Tooltip("Optional atmosphere shell: a unit sphere with a PlanetAtmosphere material.")]
        private Renderer _atmosphere;
        #endregion

        #region State
        // This component is the only owner of these blocks: nothing else writes the body's renderer properties.
        private MaterialPropertyBlock _surfaceBlock;
        private MaterialPropertyBlock _ringBlock;
        private MaterialPropertyBlock _atmosphereBlock;
        private MaterialPropertyBlock _cloudBlock;
        private MeshRenderer _cloud;
        private MeshFilter _surfaceFilter;
        private MeshFilter _atmosphereFilter;
        private MeshFilter _cloudFilter;
        private int _meshTier = -1;
        private bool _isStar;
        private bool _hasRing;
        private bool _hasAtmosphere;
        private PlanetLook _look;
        private Color _rampTint;
        private float _coronaScale;
        private float _coronaEmissive;
        #endregion

        #region Properties
        public Renderer Surface => _surface;
        public bool HasRingModel => _ring != null;
        public bool HasAtmosphereModel => _atmosphere != null;
        #endregion

        #region Public API
        /// <summary>Wires the parts. Used by the editor when it makes the prefab.</summary>
        public void Initialize(Renderer surface, Renderer ring, Renderer atmosphere = null)
        {
            _surface = surface;
            _ring = ring;
            _atmosphere = atmosphere;
        }

        /// <summary>
        /// Sets a procedural look: surface ramp and noise, ring, atmosphere and cloud presence. Renderer visibility and the per-frame LOD come from
        /// <see cref="ApplyLodState"/>; call that after this.
        /// </summary>
        public void Paint(in PlanetLook look, PlanetPaletteSet set, PlanetRampCache cache, Material cloudMaterial = null)
        {
            if (_surface == null) // a stand-in with no model (tests)
                return;
            _isStar = false;
            _hasRing = look.HasRing && _ring != null;
            _hasAtmosphere = look.AtmoDensity > 0.001f && _atmosphere != null;

            Texture2D ramp = cache.GetSurface(set, look);
            _look = look;
            _rampTint = RampTint(ramp);

            _surfaceBlock ??= new MaterialPropertyBlock();
            _surfaceBlock.Clear();
            _surfaceBlock.SetTexture(RampTexId, ramp);
            _surfaceBlock.SetVector(NoiseParamsId, new Vector4(look.NoiseScale, look.WarpStrength, look.Lacunarity, look.Gain));
            _surfaceBlock.SetVector(NoiseOffsetId, look.NoiseOffset);
            _surfaceBlock.SetVector(AtmoParamsId, new Vector4(look.AtmoDensity, look.AtmoScale, look.MieStrength, look.Biome == PlanetBiome.Gas ? 2.5f : 3f));
            if (look.Biome == PlanetBiome.Gas)
            {
                _surfaceBlock.SetVector(GasParamsId, new Vector4(look.BandFrequency, 0.6f, DefaultAmbient, look.Contrast));
            }
            else
            {
                int shaderBiome = look.Biome == PlanetBiome.Moon ? 4 : (int)look.Biome; // PlanetRocky: 0 Rocky 1 Desert 2 Ice 3 Lava 4 Moon
                _surfaceBlock.SetVector(NoiseParams2Id, new Vector4(look.RidgeOffset, look.Roughness, 0f, shaderBiome));
                _surfaceBlock.SetVector(ShapeParamsId, new Vector4(look.Contrast, 0f, 0f, 0f));
                _surfaceBlock.SetVector(FeatureParamsId, new Vector4(look.LavaEmissiveThreshold, look.LavaEmissiveBoost, look.IceSpecular, DefaultAmbient));
            }

            if (_hasRing)
            {
                _ringBlock ??= new MaterialPropertyBlock();
                _ringBlock.Clear();
                _ringBlock.SetTexture(RampTexId, cache.GetRing(set, look));
                _ringBlock.SetVector(RingParamsId, new Vector4(look.RingInnerRadius, look.RingOuterRadius, look.RingOpacity, look.RingNoiseScale));
                _ringBlock.SetVector(NoiseOffsetId, look.NoiseOffset);
            }

            if (_hasAtmosphere)
            {
                _atmosphereBlock ??= new MaterialPropertyBlock();
                _atmosphereBlock.Clear();
            }
            if (look.HasWater && cloudMaterial != null)
                SetUpCloudShell(cloudMaterial);
            else if (_cloud != null)
            {
                _cloud.enabled = false;
                _cloud.sharedMaterial = null;
            }
            _surface.SetPropertyBlock(_surfaceBlock);
        }

        private void SetUpCloudShell(Material material)
        {
            if (_cloud == null)
            {
                var shell = new GameObject("CloudShell") { layer = gameObject.layer };
                shell.transform.SetParent(transform, false);
                shell.transform.localScale = Vector3.one * CloudScale;
                _cloudFilter = shell.AddComponent<MeshFilter>();
                _cloudFilter.sharedMesh = ProceduralSphereMesh.ForTier(_meshTier);
                _cloud = shell.AddComponent<MeshRenderer>();
                _cloud.enabled = false;
                _cloud.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _cloud.receiveShadows = false;
                _cloudBlock = new MaterialPropertyBlock();
            }
            _cloud.sharedMaterial = material;
        }

        // Settings that live on the atmosphere/corona material but need the CPU (colour blend, shell size). Read every frame so
        // dragging them in the Inspector shows at once. They are never written back to the material.
        private void ApplyMaterialStyle()
        {
            Material style = _atmosphere != null ? _atmosphere.sharedMaterial : null;
            if (_isStar)
            {
                if (!_hasAtmosphere || style == null)
                    return;
                float scale = 1f + (_coronaScale - 1f) * style.GetFloat(WidthMultiplierId);
                _atmosphere.transform.localScale = Vector3.one * scale;
                _atmosphereBlock.SetVector(CoronaParamsId, new Vector4(scale, 2.2f, 0.6f, _coronaEmissive * 0.25f));
                return;
            }

            bool hasStyle = style != null && style.HasProperty(GlowWidthId);
            float width = hasStyle ? style.GetFloat(GlowWidthId) : 3f;
            float follow = hasStyle ? style.GetFloat(GlowFollowsId) : 0.7f;
            // The glow takes the planet's own colour (the middle of its ramp), so a rust planet glows rust, not generic blue.
            Color glow = Color.Lerp(_look.AtmoColor, _rampTint, follow);
            Color sunset = Color.Lerp(_look.AtmoSunsetColor, glow, 0.25f);
            _surfaceBlock.SetColor(AtmoColorId, glow);
            _surfaceBlock.SetColor(AtmoSunsetColorId, sunset);
            if (!_hasAtmosphere)
                return;
            // The look's 1.03..1.08 shell is too thin to read as a glow; the width setting spreads it past the limb.
            float shell = 1f + (_look.AtmoScale - 1f) * width;
            _atmosphere.transform.localScale = Vector3.one * shell;
            _atmosphereBlock.SetColor(AtmoColorId, glow);
            _atmosphereBlock.SetColor(AtmoSunsetColorId, sunset);
            _atmosphereBlock.SetVector(AtmoParamsId, new Vector4(_look.AtmoDensity, shell, _look.MieStrength, 2.2f));
        }

        // Swaps the sphere meshes to the tier's triangle count. The tier already has hysteresis, so this does not flicker.
        private void SetMeshTier(int tier)
        {
            if (tier == _meshTier)
                return;
            _meshTier = tier;
            if (_ring != null && _ring.TryGetComponent(out MeshFilter ringFilter) && ringFilter.sharedMesh == null)
                ringFilter.sharedMesh = PlanetRingMesh.Shared;
            _surfaceFilter ??= _surface.GetComponent<MeshFilter>();
            if (_surfaceFilter != null)
                _surfaceFilter.sharedMesh = ProceduralSphereMesh.ForTier(tier);
            if (_cloudFilter != null)
                _cloudFilter.sharedMesh = ProceduralSphereMesh.ForTier(tier);
            if (_atmosphere != null)
            {
                _atmosphereFilter ??= _atmosphere.GetComponent<MeshFilter>();
                if (_atmosphereFilter != null)
                    _atmosphereFilter.sharedMesh = ProceduralSphereMesh.ForTier(Mathf.Max(tier, 1)); // the shell is soft: one level less is enough
            }
        }

        // Average of three samples across the ramp, brightened and saturated a little so it reads as light, not as ground.
        private static Color RampTint(Texture2D ramp)
        {
            Color sum = ramp.GetPixelBilinear(0.3f, 0.5f) + ramp.GetPixelBilinear(0.5f, 0.5f) + ramp.GetPixelBilinear(0.7f, 0.5f);
            Color.RGBToHSV(sum / 3f, out float h, out float sat, out float val);
            Color tint = Color.HSVToRGB(h, Mathf.Clamp01(sat * 1.2f), Mathf.Clamp(val * 1.3f, 0.5f, 1f));
            tint.a = 1f;
            return tint;
        }

        /// <summary>Sets a star look: the surface, and the corona on the atmosphere renderer (which must use the StarCorona material).</summary>
        public void PaintStar(in StarLook look, PlanetPaletteSet set, PlanetRampCache cache)
        {
            if (_surface == null)
                return;
            _isStar = true;
            _hasRing = false;
            _hasAtmosphere = _atmosphere != null;
            Texture2D ramp = cache.GetStar(set, look);

            _surfaceBlock ??= new MaterialPropertyBlock();
            _surfaceBlock.Clear();
            _surfaceBlock.SetTexture(RampTexId, ramp);
            _surfaceBlock.SetColor(StarTintId, look.Tint);
            _surfaceBlock.SetVector(NoiseParamsId, new Vector4(look.GranulationScale, look.FlowSpeed, look.SunspotStrength, look.LimbPower));
            _surfaceBlock.SetVector(StarParamsId, new Vector4(look.EmissiveBoost, 0f, 0f, 0f));
            _surfaceBlock.SetVector(NoiseOffsetId, look.NoiseOffset);
            _surface.SetPropertyBlock(_surfaceBlock);

            if (_hasAtmosphere)
            {
                _atmosphereBlock ??= new MaterialPropertyBlock();
                _atmosphereBlock.Clear();
                Color glow = RampTint(ramp) * look.Tint;
                _atmosphereBlock.SetColor(StarTintId, glow);
                _atmosphereBlock.SetVector(CoronaParamsId, new Vector4(look.CoronaScale, 2.2f, 0.6f, look.EmissiveBoost * 0.25f));
                _atmosphereBlock.SetVector(NoiseOffsetId, look.NoiseOffset);
                _coronaScale = look.CoronaScale;
                _coronaEmissive = look.EmissiveBoost;
            }
        }

        /// <summary>
        /// Applies this frame's detail tier and visibility. centre and radius are the body's world position and radius, for the
        /// shaders' proximity fade, ring shadow and atmosphere.
        /// </summary>
        public void ApplyLodState(in PlanetLodState lod, Vector3 centre, float radius)
        {
            if (_surface == null || _surfaceBlock == null)
                return;
            SetMeshTier(lod.DetailLevel);
            ApplyMaterialStyle();
            var lodParams = new Vector4(lod.DetailLevel, lod.MaxOctaves, lod.DetailBlend, lod.FocusWeight);
            var bodyParams = new Vector4(centre.x, centre.y, centre.z, radius);

            _surfaceBlock.SetVector(BodyLodId, lodParams);
            _surfaceBlock.SetVector(BodyParamsId, bodyParams);
            _surface.SetPropertyBlock(_surfaceBlock);

            if (_cloud != null)
            {
                bool showCloud = !_isStar && _look.HasWater && _cloud.sharedMaterial != null && lod.DetailLevel < 3;
                _cloud.enabled = showCloud;
                if (showCloud)
                {
                    _cloudBlock.SetVector(BodyLodId, lodParams);
                    _cloudBlock.SetVector(BodyParamsId, new Vector4(centre.x, centre.y, centre.z, radius * CloudScale));
                    _cloud.SetPropertyBlock(_cloudBlock);
                }
            }

            if (_ring != null)
            {
                bool showRing = _hasRing && lod.ShouldRenderRing;
                _ring.enabled = showRing;
                if (showRing)
                {
                    _ringBlock.SetVector(BodyLodId, lodParams);
                    _ringBlock.SetVector(BodyParamsId, bodyParams);
                    _ring.SetPropertyBlock(_ringBlock);
                }
            }

            if (_atmosphere != null)
            {
                bool showAtmosphere = _hasAtmosphere && (_isStar || lod.ShouldRenderAtmosphere); // a star's halo stays visible from far away
                _atmosphere.enabled = showAtmosphere;
                if (showAtmosphere)
                {
                    _atmosphereBlock.SetFloat(AtmoFadeId, _isStar ? 1f : lod.AtmoFade);
                    _atmosphereBlock.SetVector(BodyLodId, lodParams);
                    _atmosphereBlock.SetVector(BodyParamsId, bodyParams);
                    _atmosphere.SetPropertyBlock(_atmosphereBlock);
                }
            }
        }
        #endregion
    }
}
