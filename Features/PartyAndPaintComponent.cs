using System;
using System.IO;
using System.Reflection;
using System.Text;
using Comfort.Common;
using EFT;
using UnityEngine;

namespace RDPrint.DadGamerMode.Features
{
    internal class PartyAndPaintComponent : MonoBehaviour
    {
        private const int MaxBulletSplats = 200;
        private const int MaxGrenadeSplats = 180;
        private const int BulletVariantCount = 6;
        private const int BulletDripVariantStart = 3;
        private const int BlastVariantCount = 3;
        private const int MaxConfettiPoppers = 8;
        private const float HornMaxDistance = 200f;
        private const float HornMinCooldown = 0.12f;

        private static readonly Color[] PaintPalette = new Color[]
        {
            new Color(1.00f, 0.10f, 0.56f, 0.96f),
            new Color(0.08f, 0.88f, 1.00f, 0.96f),
            new Color(0.30f, 0.98f, 0.16f, 0.96f),
            new Color(1.00f, 0.88f, 0.06f, 0.96f),
            new Color(1.00f, 0.40f, 0.05f, 0.96f),
            new Color(0.66f, 0.18f, 1.00f, 0.96f),
            new Color(0.98f, 0.12f, 0.16f, 0.96f),
            new Color(0.14f, 0.44f, 1.00f, 0.96f)
        };

        private sealed class SplatEntry
        {
            public GameObject Go;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public Mesh DynamicMesh;
            public Transform AttachedParent;
            public bool HadParent;
            public Vector3 LocalPos;
            public Quaternion LocalRot;
            public Vector3 LastTargetPos;
            public Quaternion LastTargetRot;
            public Vector3 LastTargetScale;
        }

        private static PartyAndPaintComponent _instance;
        private static AudioClip _partyHornClip;
        private static bool _audioLoadAttempted;

        public PartyAndPaintComponent(IntPtr ptr) : base(ptr)
        {
        }

        private Transform _poolRoot;
        private Shader _paintShader;
        private bool _paintInitialized;
        private bool _confettiInitialized;
        private Mesh _quadMesh;
        private Texture2D[] _bulletTextures;
        private Texture2D[] _blastTextures;
        private Texture2D _confettiTexture;
        private Texture2D _dropletTexture;
        private Material[,] _bulletMaterials;
        private Material[,] _blastMaterials;
        private Material _confettiMaterial;
        private Material _dropletMaterial;

        private SplatEntry[] _bulletSplats;
        private int _nextBulletSplatIndex;
        private SplatEntry[] _grenadeSplats;
        private int _nextGrenadeSplatIndex;

        private ParticleSystem _dropletSystem;
        private ParticleSystem[] _confettiPoppers;
        private int _nextPopperIndex;
        private float _lastHornTime = -10f;
        private AudioSource _fallbackAudioSource;

        internal static void Enable(GameWorld gameWorld)
        {
            try
            {
                if (gameWorld == null)
                {
                    return;
                }

                _instance = gameWorld.GetOrAddComponent<PartyAndPaintComponent>();
            }
            catch (Exception e)
            {
                dadGamerPlugin.Logger?.LogError($"PartyAndPaintComponent.Enable error: {e}");
            }
        }

        private void Awake()
        {
            _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }

            _paintInitialized = false;
            _confettiInitialized = false;

            DestroySplatPool(ref _bulletSplats);
            DestroySplatPool(ref _grenadeSplats);

            if (_poolRoot != null)
            {
                Destroy(_poolRoot.gameObject);
                _poolRoot = null;
            }

            if (_quadMesh != null)
            {
                Destroy(_quadMesh);
                _quadMesh = null;
            }

            DestroyTextureArray(ref _bulletTextures);
            DestroyTextureArray(ref _blastTextures);
            DestroyMaterialMatrix(ref _bulletMaterials);
            DestroyMaterialMatrix(ref _blastMaterials);

            if (_confettiTexture != null)
            {
                Destroy(_confettiTexture);
                _confettiTexture = null;
            }

            if (_dropletTexture != null)
            {
                Destroy(_dropletTexture);
                _dropletTexture = null;
            }

            if (_confettiMaterial != null)
            {
                Destroy(_confettiMaterial);
                _confettiMaterial = null;
            }

            if (_dropletMaterial != null)
            {
                Destroy(_dropletMaterial);
                _dropletMaterial = null;
            }
        }

        private static void DestroySplatPool(ref SplatEntry[] pool)
        {
            if (pool == null)
            {
                return;
            }

            for (int i = 0; i < pool.Length; i++)
            {
                if (pool[i] != null)
                {
                    if (pool[i].DynamicMesh != null)
                    {
                        Destroy(pool[i].DynamicMesh);
                        pool[i].DynamicMesh = null;
                    }

                    if (pool[i].Go != null)
                    {
                        Destroy(pool[i].Go);
                        pool[i].Go = null;
                    }
                }
            }
            pool = null;
        }

        private static void DestroyTextureArray(ref Texture2D[] arr)
        {
            if (arr == null)
            {
                return;
            }

            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] != null)
                {
                    Destroy(arr[i]);
                }
            }
            arr = null;
        }

        private static void DestroyMaterialMatrix(ref Material[,] mats)
        {
            if (mats == null)
            {
                return;
            }

            int r = mats.GetLength(0);
            int c = mats.GetLength(1);
            for (int i = 0; i < r; i++)
            {
                for (int j = 0; j < c; j++)
                {
                    if (mats[i, j] != null)
                    {
                        Destroy(mats[i, j]);
                    }
                }
            }
            mats = null;
        }

        private void LateUpdate()
        {
            if (!_paintInitialized || _bulletSplats == null || _poolRoot == null)
            {
                return;
            }

            for (int i = 0; i < _bulletSplats.Length; i++)
            {
                SplatEntry entry = _bulletSplats[i];
                if (entry == null || entry.Go == null || !entry.Go.activeSelf || !entry.HadParent)
                {
                    continue;
                }

                Transform target = entry.AttachedParent;
                if (target == null || !target.gameObject.activeInHierarchy)
                {
                    entry.HadParent = false;
                    entry.AttachedParent = null;
                    entry.Go.SetActive(false);
                    continue;
                }

                Vector3 curPos = target.position;
                Quaternion curRot = target.rotation;
                Vector3 curScale = target.lossyScale;
                if (curPos == entry.LastTargetPos && curRot == entry.LastTargetRot && curScale == entry.LastTargetScale)
                {
                    continue;
                }

                entry.LastTargetPos = curPos;
                entry.LastTargetRot = curRot;
                entry.LastTargetScale = curScale;
                entry.Go.transform.SetPositionAndRotation(target.TransformPoint(entry.LocalPos), curRot * entry.LocalRot);
            }
        }

        private void EnsurePoolRootAndShader()
        {
            if (_poolRoot == null)
            {
                GameObject rootGo = new GameObject("DadGamer_PartyPaintPool");
                _poolRoot = rootGo.transform;
                _poolRoot.SetParent(transform, false);
            }

            if (_paintShader == null)
            {
                _paintShader = Shader.Find("Sprites/Default")
                    ?? Shader.Find("Unlit/Transparent")
                    ?? Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            }
        }

        private void EnsurePaintInitialized()
        {
            if (_paintInitialized)
            {
                return;
            }

            EnsurePoolRootAndShader();

            _quadMesh = BuildQuadMesh();
            _dropletTexture = BuildDropletTexture();

            _bulletTextures = new Texture2D[BulletVariantCount];
            _bulletMaterials = new Material[BulletVariantCount, PaintPalette.Length];
            for (int v = 0; v < BulletVariantCount; v++)
            {
                bool withWallDrip = v >= BulletDripVariantStart;
                Texture2D tex = BuildBulletSplatTexture(1000 + v * 37, withWallDrip);
                _bulletTextures[v] = tex;
                for (int c = 0; c < PaintPalette.Length; c++)
                {
                    Material mat = new Material(_paintShader);
                    mat.mainTexture = tex;
                    mat.color = PaintPalette[c];
                    _bulletMaterials[v, c] = mat;
                }
            }

            _blastTextures = new Texture2D[BlastVariantCount];
            _blastMaterials = new Material[BlastVariantCount, PaintPalette.Length];
            for (int v = 0; v < BlastVariantCount; v++)
            {
                Texture2D tex = BuildBlastSplatTexture(2000 + v * 53);
                _blastTextures[v] = tex;
                for (int c = 0; c < PaintPalette.Length; c++)
                {
                    Material mat = new Material(_paintShader);
                    mat.mainTexture = tex;
                    mat.color = PaintPalette[c];
                    _blastMaterials[v, c] = mat;
                }
            }

            _dropletMaterial = new Material(_paintShader);
            _dropletMaterial.mainTexture = _dropletTexture;
            _dropletMaterial.color = Color.white;

            _bulletSplats = AllocateSplatPool(MaxBulletSplats, "PaintSplat");
            _grenadeSplats = AllocateSplatPool(MaxGrenadeSplats, "GrenadePaintSplat");

            _dropletSystem = CreateDropletParticleSystem();
            _paintInitialized = true;
        }

        private void EnsureConfettiInitialized()
        {
            if (_confettiInitialized)
            {
                return;
            }

            EnsurePoolRootAndShader();

            _confettiTexture = BuildConfettiTexture();
            _confettiMaterial = new Material(_paintShader);
            _confettiMaterial.mainTexture = _confettiTexture;
            _confettiMaterial.color = Color.white;

            _confettiPoppers = new ParticleSystem[MaxConfettiPoppers];
            for (int i = 0; i < MaxConfettiPoppers; i++)
            {
                _confettiPoppers[i] = CreateConfettiParticleSystem();
            }

            GameObject audioGo = new GameObject("PartyHornFallbackAudio");
            audioGo.transform.SetParent(_poolRoot, false);
            _fallbackAudioSource = audioGo.AddComponent<AudioSource>();
            _fallbackAudioSource.spatialBlend = 1f;
            _fallbackAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _fallbackAudioSource.minDistance = 5f;
            _fallbackAudioSource.maxDistance = HornMaxDistance;
            _fallbackAudioSource.playOnAwake = false;

            _confettiInitialized = true;
        }

        private static void AttachEntryToTarget(SplatEntry entry, Transform attachTo, Vector3 worldPos, Quaternion worldRot)
        {
            if (attachTo != null)
            {
                entry.AttachedParent = attachTo;
                entry.HadParent = true;
                entry.LocalPos = attachTo.InverseTransformPoint(worldPos);
                Quaternion targetRot = attachTo.rotation;
                entry.LocalRot = Quaternion.Inverse(targetRot) * worldRot;
                entry.LastTargetPos = attachTo.position;
                entry.LastTargetRot = targetRot;
                entry.LastTargetScale = attachTo.lossyScale;
            }
            else
            {
                entry.AttachedParent = null;
                entry.HadParent = false;
            }
        }

        private SplatEntry[] AllocateSplatPool(int count, string namePrefix)
        {
            SplatEntry[] pool = new SplatEntry[count];
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject(namePrefix);
                go.transform.SetParent(_poolRoot, false);
                go.SetActive(false);

                MeshFilter mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = _quadMesh;

                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _bulletMaterials[0, 0];
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                pool[i] = new SplatEntry
                {
                    Go = go,
                    Filter = mf,
                    Renderer = mr,
                    DynamicMesh = null,
                    AttachedParent = null,
                    HadParent = false
                };
            }

            return pool;
        }

        internal static void SpawnPaintSplat(Vector3 position, Vector3 normal, Transform attachTo, bool isEnemyBody)
        {
            if (_instance == null || !dadGamerPlugin.PaintballMode.Value)
            {
                return;
            }

            _instance.SpawnBulletSplatInternal(position, normal, attachTo, isEnemyBody);
        }

        internal static void SpawnPaintGlassSplash(Vector3 position, Vector3 normal)
        {
            if (_instance == null || !dadGamerPlugin.PaintballMode.Value)
            {
                return;
            }

            _instance.EnsurePaintInitialized();
            Vector3 safeNormal = normal.sqrMagnitude > 0.001f ? normal.normalized : Vector3.up;
            _instance.EmitPaintDroplets(position, safeNormal, 14, 5.2f);
        }

        internal static void SpawnGrenadePaintCluster(Vector3 position, Vector3 normal)
        {
            if (_instance == null || !dadGamerPlugin.PaintballMode.Value)
            {
                return;
            }

            _instance.SpawnGrenadePaintClusterInternal(position, normal);
        }

        internal static void TriggerConfettiHeadshot(Vector3 headPosition)
        {
            if (_instance == null || !dadGamerPlugin.ConfettiHeadshots.Value)
            {
                return;
            }

            _instance.TriggerConfettiHeadshotInternal(headPosition);
        }

        private void SpawnGrenadePaintClusterInternal(Vector3 position, Vector3 normal)
        {
            EnsurePaintInitialized();
            int layerMask = ~LayerMask.GetMask("Ignore Raycast", "Player", "HitCollider", "TransparentCollider");
            Vector3 groundCenter = position;
            Vector3 groundNormal = normal.sqrMagnitude > 0.001f ? normal.normalized : Vector3.up;
            bool foundGroundBelow = false;

            if (Physics.Raycast(position + Vector3.up * 0.6f, Vector3.down, out RaycastHit centerHit, 10f, layerMask, QueryTriggerInteraction.Ignore)
                && Vector3.Dot(centerHit.normal, Vector3.up) > 0.35f)
            {
                groundCenter = centerHit.point;
                groundNormal = centerHit.normal;
                foundGroundBelow = true;
            }

            int colorOffset = UnityEngine.Random.Range(0, PaintPalette.Length);

            if (foundGroundBelow)
            {
                const int layerCount = 7;
                for (int i = 0; i < layerCount; i++)
                {
                    bool isCore = i < 4;
                    float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    float jitterDist = isCore ? UnityEngine.Random.Range(0.08f, 0.62f) : UnityEngine.Random.Range(0.75f, 1.55f);
                    Vector3 offsetDir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * jitterDist;

                    Vector3 hitPos = groundCenter + offsetDir;
                    Vector3 hitNorm = groundNormal;
                    if (Physics.Raycast(groundCenter + offsetDir + Vector3.up * 0.8f, Vector3.down, out RaycastHit subHit, 2.2f, layerMask, QueryTriggerInteraction.Ignore)
                        && Vector3.Dot(subHit.normal, Vector3.up) > 0.35f)
                    {
                        hitPos = subHit.point;
                        hitNorm = subHit.normal;
                    }

                    float size = isCore ? UnityEngine.Random.Range(2.4f, 4.1f) : UnityEngine.Random.Range(1.5f, 2.7f);
                    float w = size * UnityEngine.Random.Range(0.82f, 1.18f);
                    float h = size * UnityEngine.Random.Range(0.82f, 1.18f);
                    int colorIdx = (colorOffset + i * 3 + UnityEngine.Random.Range(0, 2)) % PaintPalette.Length;

                    SpawnGrenadeBlastDecal(hitPos, hitNorm, w, h, colorIdx, true, false);
                }
            }

            const int wallRayCount = 12;
            Vector3 wallOrigin = position + Vector3.up * 0.55f;
            for (int i = 0; i < wallRayCount; i++)
            {
                float yaw = (i * Mathf.PI * 2f / wallRayCount) + UnityEngine.Random.Range(-0.28f, 0.28f);
                float pitch = UnityEngine.Random.Range(-0.05f, 0.52f);
                Vector3 dir = new Vector3(Mathf.Cos(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Sin(yaw) * Mathf.Cos(pitch)).normalized;

                if (Physics.Raycast(wallOrigin, dir, out RaycastHit wallHit, 6.5f, layerMask, QueryTriggerInteraction.Ignore))
                {
                    bool isVerticalWall = Mathf.Abs(wallHit.normal.y) < 0.6f;
                    float baseSize = UnityEngine.Random.Range(0.85f, 1.65f);
                    int c1 = (colorOffset + i) % PaintPalette.Length;
                    SpawnGrenadeBlastDecal(wallHit.point, wallHit.normal, baseSize, baseSize * UnityEngine.Random.Range(0.85f, 1.2f), c1, true, isVerticalWall);

                    if (isVerticalWall && UnityEngine.Random.value > 0.35f)
                    {
                        Vector3 wallUp = Vector3.ProjectOnPlane(Vector3.up, wallHit.normal).normalized;
                        Vector3 wallRight = Vector3.Cross(wallHit.normal, wallUp).normalized;
                        Vector3 subOffset = wallRight * UnityEngine.Random.Range(-0.45f, 0.45f) + wallUp * UnityEngine.Random.Range(-0.35f, 0.35f);
                        int c2 = (c1 + UnityEngine.Random.Range(1, PaintPalette.Length - 1)) % PaintPalette.Length;
                        SpawnGrenadeBlastDecal(wallHit.point + subOffset, wallHit.normal, baseSize * 0.65f, baseSize * 0.65f, c2, false, true);
                    }
                }
            }

            Vector3 upNormal = groundNormal.sqrMagnitude > 0.001f ? groundNormal : Vector3.up;
            EmitPaintDroplets(position + upNormal * 0.25f, upNormal, 90, 9.5f);
        }

        private void SpawnGrenadeBlastDecal(Vector3 position, Vector3 normal, float width, float height, int colorIdx, bool useBlastTexture, bool alignVerticalDrip)
        {
            if (_grenadeSplats == null || _poolRoot == null)
            {
                return;
            }

            Vector3 safeNormal = normal.sqrMagnitude > 0.001f ? normal.normalized : Vector3.up;
            SplatEntry entry = _grenadeSplats[_nextGrenadeSplatIndex];
            _nextGrenadeSplatIndex = (_nextGrenadeSplatIndex + 1) % _grenadeSplats.Length;
            if (entry == null || entry.Go == null)
            {
                return;
            }

            Material mat = useBlastTexture
                ? _blastMaterials[UnityEngine.Random.Range(0, BlastVariantCount), colorIdx]
                : _bulletMaterials[UnityEngine.Random.Range(BulletDripVariantStart, BulletVariantCount), colorIdx];

            float offset = 0.005f + (_nextGrenadeSplatIndex % 16) * 0.0011f;
            Vector3 worldPos = position + safeNormal * offset;

            Quaternion worldRot;
            if (alignVerticalDrip && !useBlastTexture)
            {
                Vector3 wallUp = Vector3.ProjectOnPlane(Vector3.up, safeNormal).normalized;
                worldRot = Quaternion.LookRotation(-safeNormal, wallUp) * Quaternion.AngleAxis(UnityEngine.Random.Range(-10f, 10f), Vector3.forward);
            }
            else
            {
                Vector3 refUp = Mathf.Abs(Vector3.Dot(safeNormal, Vector3.up)) > 0.92f ? Vector3.forward : Vector3.up;
                worldRot = Quaternion.LookRotation(-safeNormal, refUp) * Quaternion.AngleAxis(UnityEngine.Random.Range(0f, 360f), Vector3.forward);
            }

            Transform goTransform = entry.Go.transform;
            goTransform.SetParent(_poolRoot, false);
            goTransform.position = worldPos;
            goTransform.rotation = worldRot;
            goTransform.localScale = Vector3.one;

            if (!TryPopulateClippedMesh(entry, goTransform, position, safeNormal, worldRot, width, height, offset, 9, 0.24f, 0.50f, Mathf.Abs(safeNormal.y) >= 0.6f ? 0.25f : 0.06f))
            {
                entry.Go.SetActive(false);
                return;
            }

            entry.AttachedParent = null;
            entry.HadParent = false;
            entry.Renderer.sharedMaterial = mat;
            entry.Go.SetActive(true);
        }

        private void SpawnBulletSplatInternal(Vector3 position, Vector3 normal, Transform attachTo, bool isEnemyBody)
        {
            EnsurePaintInitialized();
            if (_bulletSplats == null || _poolRoot == null)
            {
                return;
            }

            Vector3 safeNormal = normal.sqrMagnitude > 0.001f ? normal.normalized : Vector3.up;
            bool isWall = !isEnemyBody && Mathf.Abs(safeNormal.y) < 0.55f;

            int variantIdx = isWall
                ? UnityEngine.Random.Range(0, BulletVariantCount)
                : UnityEngine.Random.Range(0, BulletDripVariantStart);
            int colorIdx = UnityEngine.Random.Range(0, PaintPalette.Length);

            SplatEntry entry = _bulletSplats[_nextBulletSplatIndex];
            _nextBulletSplatIndex = (_nextBulletSplatIndex + 1) % _bulletSplats.Length;
            if (entry == null || entry.Go == null)
            {
                return;
            }

            float offset = 0.004f + (_nextBulletSplatIndex % 7) * 0.0005f;
            Vector3 worldPos = position + safeNormal * offset;

            Quaternion worldRot;
            if (isWall && variantIdx >= BulletDripVariantStart)
            {
                Vector3 wallUp = Vector3.ProjectOnPlane(Vector3.up, safeNormal).normalized;
                float tilt = UnityEngine.Random.Range(-10f, 10f);
                worldRot = Quaternion.LookRotation(-safeNormal, wallUp) * Quaternion.AngleAxis(tilt, Vector3.forward);
            }
            else
            {
                Vector3 refUp = Mathf.Abs(Vector3.Dot(safeNormal, Vector3.up)) > 0.92f ? Vector3.forward : Vector3.up;
                worldRot = Quaternion.LookRotation(-safeNormal, refUp) * Quaternion.AngleAxis(UnityEngine.Random.Range(0f, 360f), Vector3.forward);
            }

            float baseSize = isEnemyBody
                ? UnityEngine.Random.Range(0.085f, 0.14f)
                : UnityEngine.Random.Range(0.16f, 0.28f);
            float aspectW = baseSize * UnityEngine.Random.Range(0.88f, 1.15f);
            float aspectH = baseSize * UnityEngine.Random.Range(0.88f, 1.15f);

            Transform goTransform = entry.Go.transform;
            if (goTransform.parent != _poolRoot)
            {
                goTransform.SetParent(_poolRoot, false);
            }

            if (isEnemyBody)
            {
                if (entry.Filter != null)
                {
                    entry.Filter.sharedMesh = _quadMesh;
                }

                goTransform.SetPositionAndRotation(worldPos, worldRot);
                goTransform.localScale = new Vector3(aspectW, aspectH, 1f);
                AttachEntryToTarget(entry, attachTo, worldPos, worldRot);
            }
            else
            {
                goTransform.localScale = Vector3.one;
                goTransform.SetPositionAndRotation(worldPos, worldRot);

                if (!TryPopulateClippedMesh(entry, goTransform, position, safeNormal, worldRot, aspectW, aspectH, offset, 5, 0.08f, 0.18f, 0.04f))
                {
                    AttachEntryToTarget(entry, null, worldPos, worldRot);
                    entry.Go.SetActive(false);
                    return;
                }

                AttachEntryToTarget(entry, attachTo, worldPos, worldRot);
            }

            entry.Renderer.sharedMaterial = _bulletMaterials[variantIdx, colorIdx];
            entry.Go.SetActive(true);

            EmitPaintDroplets(worldPos, safeNormal, isEnemyBody ? 6 : 10, isEnemyBody ? 2.4f : 3.5f, colorIdx);
        }

        private bool TryPopulateClippedMesh(
            SplatEntry entry,
            Transform goTransform,
            Vector3 surfaceOrigin,
            Vector3 safeNormal,
            Quaternion worldRot,
            float width,
            float height,
            float offset,
            int gridSize,
            float rayFront,
            float rayDepth,
            float maxPlaneDelta)
        {
            int layerMask = ~LayerMask.GetMask("Ignore Raycast", "Player", "HitCollider", "TransparentCollider");
            Vector3 right = worldRot * Vector3.right;
            Vector3 up = worldRot * Vector3.up;

            int total = gridSize * gridSize;
            bool[] hitOk = new bool[total];
            bool[] valid = new bool[total];
            Vector3[] worldPts = new Vector3[total];
            Vector2[] uvs = new Vector2[total];
            int hitCount = 0;

            for (int iy = 0; iy < gridSize; iy++)
            {
                float v = iy / (float)(gridSize - 1);
                float ly = (v - 0.5f) * height;
                for (int ix = 0; ix < gridSize; ix++)
                {
                    float u = ix / (float)(gridSize - 1);
                    float lx = (u - 0.5f) * width;
                    int idx = iy * gridSize + ix;
                    uvs[idx] = new Vector2(u, v);

                    Vector3 sample = surfaceOrigin + right * lx + up * ly;
                    if (Physics.Raycast(sample + safeNormal * rayFront, -safeNormal, out RaycastHit hit, rayDepth, layerMask, QueryTriggerInteraction.Ignore)
                        && Vector3.Dot(hit.normal, safeNormal) > 0.35f
                        && Mathf.Abs(Vector3.Dot(hit.point - surfaceOrigin, safeNormal)) <= maxPlaneDelta)
                    {
                        hitOk[idx] = true;
                        valid[idx] = true;
                        worldPts[idx] = hit.point + hit.normal * offset;
                        hitCount++;
                    }
                }
            }

            if (hitCount == 0)
            {
                return false;
            }

            for (int iy = 0; iy < gridSize; iy++)
            {
                float vOut = iy / (float)(gridSize - 1);
                for (int ix = 0; ix < gridSize; ix++)
                {
                    int idx = iy * gridSize + ix;
                    if (hitOk[idx])
                    {
                        continue;
                    }

                    float uOut = ix / (float)(gridSize - 1);
                    float tMin = 0f;
                    float tMax = 1f;
                    bool foundEdge = false;
                    RaycastHit bestHit = default;
                    float bestT = 0f;

                    for (int step = 0; step < 4; step++)
                    {
                        float tMid = (tMin + tMax) * 0.5f;
                        float uTest = Mathf.Lerp(0.5f, uOut, tMid);
                        float vTest = Mathf.Lerp(0.5f, vOut, tMid);
                        Vector3 sample = surfaceOrigin + right * ((uTest - 0.5f) * width) + up * ((vTest - 0.5f) * height);

                        if (Physics.Raycast(sample + safeNormal * rayFront, -safeNormal, out RaycastHit h, rayDepth, layerMask, QueryTriggerInteraction.Ignore)
                            && Vector3.Dot(h.normal, safeNormal) > 0.35f
                            && Mathf.Abs(Vector3.Dot(h.point - surfaceOrigin, safeNormal)) <= maxPlaneDelta)
                        {
                            foundEdge = true;
                            bestHit = h;
                            bestT = tMid;
                            tMin = tMid;
                        }
                        else
                        {
                            tMax = tMid;
                        }
                    }

                    if (foundEdge)
                    {
                        valid[idx] = true;
                        worldPts[idx] = bestHit.point + bestHit.normal * offset;
                        uvs[idx] = new Vector2(Mathf.Lerp(0.5f, uOut, bestT), Mathf.Lerp(0.5f, vOut, bestT));
                    }
                }
            }

            int maxTris = (gridSize - 1) * (gridSize - 1) * 6;
            int[] tris = new int[maxTris];
            int triLen = 0;

            for (int iy = 0; iy < gridSize - 1; iy++)
            {
                for (int ix = 0; ix < gridSize - 1; ix++)
                {
                    int bl = iy * gridSize + ix;
                    int br = bl + 1;
                    int tl = bl + gridSize;
                    int tr = tl + 1;

                    if (!(valid[bl] && valid[br] && valid[tl] && valid[tr]))
                    {
                        continue;
                    }

                    if (!(hitOk[bl] || hitOk[br] || hitOk[tl] || hitOk[tr]))
                    {
                        continue;
                    }

                    tris[triLen++] = bl;
                    tris[triLen++] = tr;
                    tris[triLen++] = br;
                    tris[triLen++] = bl;
                    tris[triLen++] = tl;
                    tris[triLen++] = tr;
                }
            }

            if (triLen == 0)
            {
                return false;
            }

            Vector3[] localVerts = new Vector3[total];
            for (int i = 0; i < total; i++)
            {
                localVerts[i] = valid[i] ? goTransform.InverseTransformPoint(worldPts[i]) : Vector3.zero;
            }

            int[] finalTris = new int[triLen];
            Array.Copy(tris, finalTris, triLen);

            if (entry.DynamicMesh == null)
            {
                entry.DynamicMesh = new Mesh();
                entry.DynamicMesh.MarkDynamic();
            }
            else
            {
                entry.DynamicMesh.Clear();
            }

            entry.DynamicMesh.vertices = localVerts;
            entry.DynamicMesh.uv = uvs;
            entry.DynamicMesh.triangles = finalTris;
            entry.DynamicMesh.RecalculateNormals();
            entry.DynamicMesh.RecalculateBounds();

            if (entry.Filter != null)
            {
                entry.Filter.sharedMesh = entry.DynamicMesh;
            }

            return true;
        }

        private void EmitPaintDroplets(Vector3 position, Vector3 normal, int count, float speed, int forcedColorIdx = -1)
        {
            if (_dropletSystem == null)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                Color c = forcedColorIdx >= 0
                    ? PaintPalette[forcedColorIdx]
                    : PaintPalette[UnityEngine.Random.Range(0, PaintPalette.Length)];

                Vector3 vel = (normal * 0.7f + UnityEngine.Random.insideUnitSphere).normalized * UnityEngine.Random.Range(speed * 0.45f, speed);
                ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams
                {
                    position = position,
                    velocity = vel,
                    startColor = c,
                    startSize = UnityEngine.Random.Range(0.014f, 0.034f),
                    startLifetime = UnityEngine.Random.Range(0.18f, 0.44f)
                };
                _dropletSystem.Emit(emit, 1);
            }
        }

        private void TriggerConfettiHeadshotInternal(Vector3 headPosition)
        {
            EnsureConfettiInitialized();
            if (_confettiPoppers != null && _confettiPoppers.Length > 0)
            {
                ParticleSystem popper = _confettiPoppers[_nextPopperIndex];
                _nextPopperIndex = (_nextPopperIndex + 1) % _confettiPoppers.Length;
                if (popper != null)
                {
                    popper.transform.position = headPosition;
                    popper.Clear(true);
                    EmitConfettiBurst(popper, headPosition, 75);
                }
            }

            PlayPartyHornSound(headPosition);
        }

        private void EmitConfettiBurst(ParticleSystem popper, Vector3 origin, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 spread = UnityEngine.Random.insideUnitCircle * 0.52f;
                Vector3 dir = new Vector3(spread.x, 1f, spread.y).normalized;
                float speed = UnityEngine.Random.Range(6.5f, 9.5f);
                Color color = PaintPalette[UnityEngine.Random.Range(0, PaintPalette.Length)];

                ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams
                {
                    position = origin + UnityEngine.Random.insideUnitSphere * 0.05f,
                    velocity = dir * speed,
                    startColor = color,
                    startSize3D = new Vector3(
                        UnityEngine.Random.Range(0.035f, 0.065f),
                        UnityEngine.Random.Range(0.02f, 0.035f),
                        UnityEngine.Random.Range(0.03f, 0.05f)),
                    rotation3D = new Vector3(
                        UnityEngine.Random.Range(0f, 360f),
                        UnityEngine.Random.Range(0f, 360f),
                        UnityEngine.Random.Range(0f, 360f)),
                    startLifetime = UnityEngine.Random.Range(2.8f, 4.2f)
                };
                popper.Emit(emit, 1);
            }
        }

        private void PlayPartyHornSound(Vector3 position)
        {
            if (Time.unscaledTime - _lastHornTime < HornMinCooldown)
            {
                return;
            }

            AudioClip clip = GetOrLoadPartyHornClip();
            if (clip == null)
            {
                return;
            }

            Vector3 listenerPos = position;
            if (Camera.main != null)
            {
                listenerPos = Camera.main.transform.position;
            }
            else if (Singleton<GameWorld>.Instantiated && Singleton<GameWorld>.Instance?.MainPlayer != null)
            {
                listenerPos = Singleton<GameWorld>.Instance.MainPlayer.Position;
            }

            float distance = Vector3.Distance(listenerPos, position);
            if (distance > HornMaxDistance)
            {
                return;
            }

            _lastHornTime = Time.unscaledTime;

            EOcclusionTest occlusion = dadGamerPlugin.PartyHornIgnoreOcclusion.Value
                ? EOcclusionTest.None
                : EOcclusionTest.Fast;

            if (Singleton<BetterAudio>.Instantiated && Singleton<BetterAudio>.Instance != null)
            {
                BetterAudio audio = Singleton<BetterAudio>.Instance;
                PlayOptions opts = PlayOptions.Default;
                opts.volume = 0.55f;
                opts.pitch = 1f;
                opts.spatialBlend = 1f;
                opts.spatialize = true;
                opts.useOcclusion = !dadGamerPlugin.PartyHornIgnoreOcclusion.Value;
                opts.occlusionTest = occlusion;
                BetterSource played = audio.PlayAtPoint(
                    position,
                    clip,
                    BetterAudio.AudioSourceGroupType.Character,
                    (int)HornMaxDistance,
                    ref opts,
                    distance * distance);
                if (played != null)
                {
                    return;
                }
            }

            if (_fallbackAudioSource != null)
            {
                _fallbackAudioSource.transform.position = position;
                _fallbackAudioSource.PlayOneShot(clip, 0.55f);
            }
        }

        private ParticleSystem CreateDropletParticleSystem()
        {
            GameObject go = new GameObject("PaintDropletParticles");
            go.transform.SetParent(_poolRoot, false);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.85f;
            main.maxParticles = 400;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _dropletMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.045f;
            renderer.lengthScale = 1.6f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        private ParticleSystem CreateConfettiParticleSystem()
        {
            GameObject go = new GameObject("ConfettiPopper");
            go.transform.SetParent(_poolRoot, false);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.16f;
            main.maxParticles = 96;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;

            ParticleSystem.LimitVelocityOverLifetimeModule limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = true;
            limitVel.limit = 1.6f;
            limitVel.dampen = 0.35f;

            ParticleSystem.RotationOverLifetimeModule rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-5f, 5f);
            rot.y = new ParticleSystem.MinMaxCurve(-5f, 5f);
            rot.z = new ParticleSystem.MinMaxCurve(-5f, 5f);

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _confettiMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        private static Mesh BuildQuadMesh()
        {
            Mesh mesh = new Mesh();
            mesh.vertices = new Vector3[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f)
            };
            mesh.uv = new Vector2[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f)
            };
            mesh.triangles = new int[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Texture2D BuildBulletSplatTexture(int seed, bool withWallDrip)
        {
            const int size = 256;
            System.Random rng = new System.Random(seed);
            float[] cov = new float[size * size];

            float ph1 = (float)(rng.NextDouble() * Math.PI * 2.0);
            float ph2 = (float)(rng.NextDouble() * Math.PI * 2.0);
            float ph3 = (float)(rng.NextDouble() * Math.PI * 2.0);
            float ph4 = (float)(rng.NextDouble() * Math.PI * 2.0);
            int spikeCount = rng.Next(7, 12);
            float spikePhase = (float)(rng.NextDouble() * Math.PI * 2.0);

            Vector2 center = withWallDrip ? new Vector2(0f, 0.08f) : Vector2.zero;

            for (int y = 0; y < size; y++)
            {
                float py = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) / size * 2f - 1f;
                    float dx = px - center.x;
                    float dy = py - center.y;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);

                    float wobble = 0.055f * Mathf.Sin(ang * 3f + ph1)
                                 + 0.045f * Mathf.Sin(ang * 5f + ph2)
                                 + 0.032f * Mathf.Sin(ang * 8f + ph3);
                    float spikes = 0.14f * Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * (spikeCount * 0.5f) + spikePhase)), 4.5f)
                                 + 0.07f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(ang * 7f + ph4)), 3.0f);

                    float maxR = 0.28f + wobble + spikes;
                    if (r < maxR)
                    {
                        float a = Mathf.Clamp01((maxR - r) / 0.035f);
                        cov[y * size + x] = a;
                    }
                }
            }

            int streakCount = rng.Next(14, 22);
            for (int i = 0; i < streakCount; i++)
            {
                float ang = (float)(rng.NextDouble() * Math.PI * 2.0);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float r0 = 0.18f + (float)rng.NextDouble() * 0.14f;
                float r1 = r0 + 0.14f + (float)rng.NextDouble() * 0.34f;
                float w0 = 0.016f + (float)rng.NextDouble() * 0.020f;
                float w1 = 0.004f + (float)rng.NextDouble() * 0.008f;
                PaintCapsule(cov, size, center + dir * r0, center + dir * r1, w0, w1);
            }

            int fleckCount = rng.Next(26, 40);
            for (int i = 0; i < fleckCount; i++)
            {
                float ang = (float)(rng.NextDouble() * Math.PI * 2.0);
                float dist = 0.32f + (float)rng.NextDouble() * 0.52f;
                Vector2 pt = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;
                float rad = 0.008f + (float)rng.NextDouble() * 0.022f;
                PaintDisc(cov, size, pt, rad);
            }

            if (withWallDrip)
            {
                int dripCount = rng.Next(2, 4);
                for (int d = 0; d < dripCount; d++)
                {
                    float startX = center.x + (float)(rng.NextDouble() * 0.38 - 0.19);
                    float startY = center.y - 0.14f;
                    float length = 0.24f + (float)rng.NextDouble() * 0.42f;
                    float thickness = 0.012f + (float)rng.NextDouble() * 0.014f;
                    Vector2 p0 = new Vector2(startX, startY);
                    Vector2 p1 = new Vector2(startX + (float)(rng.NextDouble() * 0.03 - 0.015), Mathf.Max(-0.92f, startY - length));
                    PaintCapsule(cov, size, p0, p1, thickness, thickness * 0.72f);
                    PaintDisc(cov, size, p1, thickness * 1.45f);
                }
            }

            return ShadeSplatterCoverage(cov, size, size, center);
        }

        private static Texture2D BuildBlastSplatTexture(int seed)
        {
            const int size = 384;
            System.Random rng = new System.Random(seed);
            float[] cov = new float[size * size];

            float ph1 = (float)(rng.NextDouble() * Math.PI * 2.0);
            float ph2 = (float)(rng.NextDouble() * Math.PI * 2.0);
            float ph3 = (float)(rng.NextDouble() * Math.PI * 2.0);
            float ph4 = (float)(rng.NextDouble() * Math.PI * 2.0);
            Vector2 center = new Vector2((float)(rng.NextDouble() * 0.14 - 0.07), (float)(rng.NextDouble() * 0.14 - 0.07));

            int yMin = (int)(size * 0.15f);
            int yMax = (int)(size * 0.85f);
            int xMin = (int)(size * 0.15f);
            int xMax = (int)(size * 0.85f);
            for (int y = yMin; y < yMax; y++)
            {
                float py = (y + 0.5f) / size * 2f - 1f;
                for (int x = xMin; x < xMax; x++)
                {
                    float px = (x + 0.5f) / size * 2f - 1f;
                    float dx = px - center.x;
                    float dy = py - center.y;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.52f)
                    {
                        continue;
                    }

                    float ang = Mathf.Atan2(dy, dx);
                    float lobe = 0.065f * Mathf.Sin(ang * 2f + ph1)
                               + 0.055f * Mathf.Sin(ang * 3f + ph2)
                               + 0.042f * Mathf.Sin(ang * 6f + ph3);
                    float spikes = 0.11f * Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * 4.5f + ph4)), 4.0f)
                                 + 0.06f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(ang * 11f + ph1)), 3.0f);

                    float maxR = 0.24f + lobe + spikes;
                    if (r < maxR)
                    {
                        cov[y * size + x] = Mathf.Clamp01((maxR - r) / 0.025f);
                    }
                }
            }

            int extraLobes = rng.Next(4, 7);
            for (int l = 0; l < extraLobes; l++)
            {
                float ang = (float)(rng.NextDouble() * Math.PI * 2.0);
                float dist = 0.10f + (float)rng.NextDouble() * 0.16f;
                Vector2 pt = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;
                PaintDisc(cov, size, pt, 0.06f + (float)rng.NextDouble() * 0.08f);
            }

            int rayCount = rng.Next(42, 56);
            for (int rIdx = 0; rIdx < rayCount; rIdx++)
            {
                float ang = (float)(rng.NextDouble() * Math.PI * 2.0);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float r0 = 0.14f + (float)rng.NextDouble() * 0.16f;
                bool isLongNeedle = rng.NextDouble() < 0.35;
                float len = isLongNeedle ? (0.35f + (float)rng.NextDouble() * 0.48f) : (0.12f + (float)rng.NextDouble() * 0.26f);
                float r1 = Mathf.Min(0.96f, r0 + len);
                float w0 = isLongNeedle ? (0.006f + (float)rng.NextDouble() * 0.011f) : (0.010f + (float)rng.NextDouble() * 0.018f);
                float w1 = 0.0018f + (float)rng.NextDouble() * 0.0045f;

                Vector2 tip = center + dir * r1;
                PaintCapsule(cov, size, center + dir * r0, tip, w0, w1);

                if (rng.NextDouble() < 0.55)
                {
                    float gap = 0.02f + (float)rng.NextDouble() * 0.08f;
                    float dropDist = Mathf.Min(0.97f, r1 + gap);
                    PaintDisc(cov, size, center + dir * dropDist, 0.006f + (float)rng.NextDouble() * 0.014f);
                }
            }

            int fleckCount = rng.Next(110, 150);
            for (int f = 0; f < fleckCount; f++)
            {
                float ang = (float)(rng.NextDouble() * Math.PI * 2.0);
                float dist = 0.24f + Mathf.Pow((float)rng.NextDouble(), 0.72f) * 0.70f;
                Vector2 pt = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;
                float rad = 0.004f + (float)rng.NextDouble() * 0.014f;
                PaintDisc(cov, size, pt, rad);
            }

            return ShadeSplatterCoverage(cov, size, size, center);
        }

        private static Texture2D ShadeSplatterCoverage(float[] cov, int width, int height, Vector2 highlightOrigin)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                float py = (y + 0.5f) / height * 2f - 1f;
                for (int x = 0; x < width; x++)
                {
                    float px = (x + 0.5f) / width * 2f - 1f;
                    int idx = y * width + x;
                    float a = Mathf.Clamp01(cov[idx]);
                    if (a <= 0.005f)
                    {
                        pixels[idx] = new Color(1f, 1f, 1f, 0f);
                        continue;
                    }

                    float neighborAvg = a;
                    if (x > 1 && x < width - 2 && y > 1 && y < height - 2)
                    {
                        neighborAvg = (cov[idx - 2] + cov[idx + 2] + cov[idx - width * 2] + cov[idx + width * 2]) * 0.25f;
                    }

                    float rimFactor = Mathf.Clamp01((a - neighborAvg) * 1.4f + (1f - a) * 0.35f);
                    float distFromCore = Vector2.Distance(new Vector2(px, py), highlightOrigin);
                    float highlight = Mathf.Clamp01(1f - distFromCore * 2.2f) * 0.14f;

                    float shade = Mathf.Clamp(0.95f + highlight - rimFactor * 0.26f, 0.66f, 1.08f);
                    pixels[idx] = new Color(shade, shade, shade, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static void PaintCapsule(float[] cov, int size, Vector2 a, Vector2 b, float r0, float r1)
        {
            PaintCapsule(cov, size, size, a, b, r0, r1);
        }

        private static void PaintCapsule(float[] cov, int width, int height, Vector2 a, Vector2 b, float r0, float r1)
        {
            float pad = Mathf.Max(r0, r1) + 0.04f;
            float minX = Mathf.Min(a.x, b.x) - pad;
            float maxX = Mathf.Max(a.x, b.x) + pad;
            float minY = Mathf.Min(a.y, b.y) - pad;
            float maxY = Mathf.Max(a.y, b.y) + pad;

            int x0 = Mathf.Clamp((int)((minX * 0.5f + 0.5f) * width), 0, width - 1);
            int x1 = Mathf.Clamp((int)((maxX * 0.5f + 0.5f) * width), 0, width - 1);
            int y0 = Mathf.Clamp((int)((minY * 0.5f + 0.5f) * height), 0, height - 1);
            int y1 = Mathf.Clamp((int)((maxY * 0.5f + 0.5f) * height), 0, height - 1);

            Vector2 ab = b - a;
            float abLenSq = Mathf.Max(1e-6f, ab.sqrMagnitude);

            for (int y = y0; y <= y1; y++)
            {
                float py = (y + 0.5f) / height * 2f - 1f;
                for (int x = x0; x <= x1; x++)
                {
                    float px = (x + 0.5f) / width * 2f - 1f;
                    Vector2 ap = new Vector2(px - a.x, py - a.y);
                    float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / abLenSq);
                    Vector2 closest = a + ab * t;
                    float dist = Vector2.Distance(new Vector2(px, py), closest);
                    float rad = Mathf.Lerp(r0, r1, t);
                    if (dist < rad)
                    {
                        float alpha = Mathf.Clamp01((rad - dist) / Mathf.Max(0.008f, rad * 0.3f));
                        int idx = y * width + x;
                        if (alpha > cov[idx])
                        {
                            cov[idx] = alpha;
                        }
                    }
                }
            }
        }

        private static void PaintDisc(float[] cov, int size, Vector2 center, float radius)
        {
            PaintDisc(cov, size, size, center, radius, radius);
        }

        private static void PaintDisc(float[] cov, int width, int height, Vector2 center, float rx, float ry)
        {
            float padX = rx + 0.03f;
            float padY = ry + 0.03f;
            int x0 = Mathf.Clamp((int)(((center.x - padX) * 0.5f + 0.5f) * width), 0, width - 1);
            int x1 = Mathf.Clamp((int)(((center.x + padX) * 0.5f + 0.5f) * width), 0, width - 1);
            int y0 = Mathf.Clamp((int)(((center.y - padY) * 0.5f + 0.5f) * height), 0, height - 1);
            int y1 = Mathf.Clamp((int)(((center.y + padY) * 0.5f + 0.5f) * height), 0, height - 1);

            float invRx = 1f / Mathf.Max(0.002f, rx);
            float invRy = 1f / Mathf.Max(0.002f, ry);

            for (int y = y0; y <= y1; y++)
            {
                float dy = ((y + 0.5f) / height * 2f - 1f - center.y) * invRy;
                for (int x = x0; x <= x1; x++)
                {
                    float dx = ((x + 0.5f) / width * 2f - 1f - center.x) * invRx;
                    float nd = Mathf.Sqrt(dx * dx + dy * dy);
                    if (nd < 1f)
                    {
                        float alpha = Mathf.Clamp01((1f - nd) / 0.25f);
                        int idx = y * width + x;
                        if (alpha > cov[idx])
                        {
                            cov[idx] = alpha;
                        }
                    }
                }
            }
        }

        private static Texture2D BuildConfettiTexture()
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildDropletTexture()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    if (dist >= 1f)
                    {
                        pixels[y * size + x] = new Color(1f, 1f, 1f, 0f);
                        continue;
                    }

                    float alpha = Mathf.Clamp01((1f - dist) / 0.25f);
                    float highlight = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.22f, 0.22f)) * 1.4f) * 0.12f;
                    float shade = Mathf.Clamp(0.92f + highlight - dist * 0.14f, 0.72f, 1.05f);
                    pixels[y * size + x] = new Color(shade, shade, shade, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static AudioClip GetOrLoadPartyHornClip()
        {
            if (_partyHornClip != null)
            {
                return _partyHornClip;
            }

            if (_audioLoadAttempted)
            {
                return null;
            }

            _audioLoadAttempted = true;
            try
            {
                Assembly asm = typeof(PartyAndPaintComponent).Assembly;
                string resourceName = null;
                string[] names = asm.GetManifestResourceNames();
                for (int i = 0; i < names.Length; i++)
                {
                    if (names[i].EndsWith("party_horn.wav", StringComparison.OrdinalIgnoreCase))
                    {
                        resourceName = names[i];
                        break;
                    }
                }

                if (string.IsNullOrEmpty(resourceName))
                {
                    dadGamerPlugin.Logger?.LogWarning("DadGamerMode: Embedded party_horn.wav resource not found.");
                    return null;
                }

                using (Stream stream = asm.GetManifestResourceStream(resourceName))
                {
                    if (stream == null)
                    {
                        return null;
                    }

                    byte[] wavBytes = new byte[stream.Length];
                    int read = 0;
                    while (read < wavBytes.Length)
                    {
                        int chunk = stream.Read(wavBytes, read, wavBytes.Length - read);
                        if (chunk <= 0)
                        {
                            break;
                        }
                        read += chunk;
                    }

                    _partyHornClip = ParseWavToAudioClip(wavBytes, "DadGamer_PartyHorn");
                    if (_partyHornClip != null)
                    {
                        _partyHornClip.hideFlags = HideFlags.HideAndDontSave;
                    }
                }
            }
            catch (Exception e)
            {
                dadGamerPlugin.Logger?.LogError($"DadGamerMode: Failed to load party_horn.wav: {e}");
            }

            return _partyHornClip;
        }

        private static AudioClip ParseWavToAudioClip(byte[] wav, string clipName)
        {
            if (wav == null || wav.Length < 44 || Encoding.ASCII.GetString(wav, 0, 4) != "RIFF")
            {
                return null;
            }

            int channels = 1;
            int sampleRate = 22050;
            int bitsPerSample = 16;
            int dataOffset = -1;
            int dataSize = 0;

            int pos = 12;
            while (pos + 8 <= wav.Length)
            {
                string chunkId = Encoding.ASCII.GetString(wav, pos, 4);
                int chunkSize = BitConverter.ToInt32(wav, pos + 4);
                int chunkBody = pos + 8;

                if (chunkSize < 0 || chunkBody + chunkSize > wav.Length)
                {
                    break;
                }

                if (chunkId == "fmt " && chunkSize >= 16)
                {
                    channels = BitConverter.ToInt16(wav, chunkBody + 2);
                    sampleRate = BitConverter.ToInt32(wav, chunkBody + 4);
                    bitsPerSample = BitConverter.ToInt16(wav, chunkBody + 14);
                }
                else if (chunkId == "data")
                {
                    dataOffset = chunkBody;
                    dataSize = chunkSize;
                    break;
                }

                pos = chunkBody + chunkSize + (chunkSize & 1);
            }

            if (dataOffset < 0 || dataSize <= 0 || bitsPerSample != 16 || channels <= 0)
            {
                return null;
            }

            int totalSamples = dataSize / 2;
            int frameCount = totalSamples / channels;
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                short pcm = BitConverter.ToInt16(wav, dataOffset + i * 2);
                samples[i] = pcm / 32768f;
            }

            AudioClip clip = AudioClip.Create(clipName, frameCount, channels, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
