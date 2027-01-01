using System;
using System.Collections.Generic;
using BepInEx.Logging;
using Comfort.Common;
using EFT;
using EFT.Interactive;
using GPUInstancer;
using Il2CppInterop.Runtime;
using Il2CppSystems.Effects;
using RDPrint.DadGamerMode.Patches;
using UnityEngine;

namespace RDPrint.DadGamerMode.Features
{
    internal class EnvironmentEnjoyerComponent : MonoBehaviour
    {
        public EnvironmentEnjoyerComponent(IntPtr pointer) : base(pointer)
        {
        }

        private struct ProtoDistanceState
        {
            public GPUInstancerPrototype Proto;
            public float MaxDistance;
            public float MaxDistanceOptic;
            public bool IsShadowCasting;
            public bool IsBillboardDisabled;
        }

        private static EnvironmentEnjoyerComponent _instance;
        private static ManualLogSource Logger => dadGamerPlugin.Logger;

        private readonly Dictionary<IntPtr, (Terrain Terrain, float TreeDistance)> _savedTerrainTreeDistance = new Dictionary<IntPtr, (Terrain, float)>();
        private readonly Dictionary<IntPtr, (GPUInstancerTreeManager Manager, bool Enabled)> _savedTreeManagers = new Dictionary<IntPtr, (GPUInstancerTreeManager, bool)>();
        private readonly Dictionary<IntPtr, ProtoDistanceState> _savedProtoStates = new Dictionary<IntPtr, ProtoDistanceState>();
        private readonly Dictionary<IntPtr, (Behaviour Comp, bool Enabled)> _savedBehaviours = new Dictionary<IntPtr, (Behaviour, bool)>();
        private readonly Dictionary<IntPtr, (LODGroup Comp, bool Enabled)> _savedLodGroups = new Dictionary<IntPtr, (LODGroup, bool)>();
        private readonly Dictionary<IntPtr, (Renderer Comp, bool Enabled)> _savedRenderers = new Dictionary<IntPtr, (Renderer, bool)>();
        private readonly Dictionary<IntPtr, (Collider Comp, bool Enabled)> _savedColliders = new Dictionary<IntPtr, (Collider, bool)>();

        private readonly HashSet<IntPtr> _visitedRoots = new HashSet<IntPtr>();
        private bool _applied;
        private float _rescanTimer;

        internal static void Enable(GameWorld gameWorld)
        {
            if (!dadGamerPlugin.IsRaid(gameWorld))
            {
                return;
            }

            if (gameWorld.gameObject.GetComponent<EnvironmentEnjoyerComponent>() == null)
            {
                _instance = gameWorld.gameObject.AddComponent<EnvironmentEnjoyerComponent>();
            }
        }

        internal static void ApplySettingChanged()
        {
            if (_instance == null)
            {
                return;
            }

            if (dadGamerPlugin.EnvironmentEnjoyer.Value)
            {
                _instance.ApplyHide();
                _instance._rescanTimer = 1.5f;
            }
            else
            {
                _instance._rescanTimer = 0f;
                _instance.RestoreAll();
            }
        }

        private void Start()
        {
            _instance = this;
            if (dadGamerPlugin.EnvironmentEnjoyer.Value)
            {
                ApplyHide();
                _rescanTimer = 1.5f;
            }
        }

        private void Update()
        {
            if (_rescanTimer <= 0f || !dadGamerPlugin.EnvironmentEnjoyer.Value)
            {
                return;
            }

            _rescanTimer -= Time.unscaledDeltaTime;
            if (_rescanTimer <= 0f)
            {
                ApplyHide();
            }
        }

        private void OnDestroy()
        {
            RestoreAll();
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void ApplyHide()
        {
            try
            {
                _visitedRoots.Clear();

                // 1. Unity Terrain trees (keeps grass/ground details intact)
                Terrain[] activeTerrains = Terrain.activeTerrains;
                if (activeTerrains != null)
                {
                    for (int i = 0; i < activeTerrains.Length; i++)
                    {
                        DisableTerrainTrees(activeTerrains[i]);
                    }
                }

                var foundTerrains = UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Terrain>(), true);
                if (foundTerrains != null)
                {
                    for (int i = 0; i < foundTerrains.Length; i++)
                    {
                        DisableTerrainTrees(foundTerrains[i]?.TryCast<Terrain>());
                    }
                }

                // 2. GPUInstancer tree managers & tree/bush prefab prototypes
                var activeManagers = GPUInstancerManager.activeManagerList;
                if (activeManagers != null)
                {
                    for (int i = 0; i < activeManagers.Count; i++)
                    {
                        HandleGpuInstancerManager(activeManagers[i]);
                    }
                }

                var treeManagers = UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<GPUInstancerTreeManager>(), true);
                if (treeManagers != null)
                {
                    for (int i = 0; i < treeManagers.Length; i++)
                    {
                        DisableTreeManager(treeManagers[i]?.TryCast<GPUInstancerTreeManager>());
                    }
                }

                var prefabManagers = UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<GPUInstancerPrefabManager>(), true);
                if (prefabManagers != null)
                {
                    for (int i = 0; i < prefabManagers.Length; i++)
                    {
                        DisableFoliagePrototypes(prefabManagers[i]?.TryCast<GPUInstancerPrefabManager>());
                    }
                }

                // 3. Distant 2D tree billboard LOD planes
                var planeLods = UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<TreePlaneLod>(), true);
                if (planeLods != null)
                {
                    for (int i = 0; i < planeLods.Length; i++)
                    {
                        TreePlaneLod plane = planeLods[i]?.TryCast<TreePlaneLod>();
                        if (plane == null)
                        {
                            continue;
                        }

                        SaveAndDisableBehaviour(plane);
                        Renderer r = plane.GetComponent<Renderer>();
                        if (r != null)
                        {
                            SaveAndDisableRenderer(r);
                        }
                    }
                }

                // 4. Interactive bushes/trees (TreeInteractive + parent tree/bush LOD hierarchy)
                var treeInteractives = UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<TreeInteractive>(), true);
                if (treeInteractives != null)
                {
                    for (int i = 0; i < treeInteractives.Length; i++)
                    {
                        TreeInteractive ti = treeInteractives[i]?.TryCast<TreeInteractive>();
                        if (ti == null)
                        {
                            continue;
                        }

                        SaveAndDisableBehaviour(ti);
                        DisableTreeOrBushSubtree(ResolveTreeBushRoot(ti.transform));
                    }
                }

                // 5. Non-GPUI / non-interactive placed SpeedTree & Foliage renderers (and their trunks/colliders)
                var renderers = UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Renderer>(), true);
                if (renderers != null)
                {
                    for (int i = 0; i < renderers.Length; i++)
                    {
                        Renderer renderer = renderers[i]?.TryCast<Renderer>();
                        if (renderer == null || _savedRenderers.ContainsKey(renderer.Pointer))
                        {
                            continue;
                        }

                        if (!IsTreeOrBushRenderer(renderer))
                        {
                            continue;
                        }

                        Transform root = ResolveTreeBushRoot(renderer.transform);
                        if (root != null)
                        {
                            DisableTreeOrBushSubtree(root);
                        }
                        else
                        {
                            SaveAndDisableRenderer(renderer);
                        }
                    }
                }

                // Clear active bush/obstacle state if the player is standing inside a bush when toggled on
                if (Singleton<GameWorld>.Instantiated && Singleton<GameWorld>.Instance?.MainPlayer?.MovementContext != null)
                {
                    MovementContext mc = Singleton<GameWorld>.Instance.MainPlayer.MovementContext;
                    MovementSurvivalHelpers.ClearFoliageAndHazardState(mc);
                    mc.RefreshObstacleRestrictions();
                    mc.UpdateSpeedLimit();
                }

                _applied = true;
            }
            catch (Exception e)
            {
                Logger?.LogError(e);
            }
        }

        private void RestoreAll()
        {
            if (!_applied
                && _savedTerrainTreeDistance.Count == 0
                && _savedTreeManagers.Count == 0
                && _savedProtoStates.Count == 0
                && _savedBehaviours.Count == 0
                && _savedLodGroups.Count == 0
                && _savedRenderers.Count == 0
                && _savedColliders.Count == 0)
            {
                return;
            }

            try
            {
                foreach (var kv in _savedTerrainTreeDistance)
                {
                    if (kv.Value.Terrain != null)
                    {
                        kv.Value.Terrain.treeDistance = kv.Value.TreeDistance;
                    }
                }

                foreach (var kv in _savedProtoStates)
                {
                    GPUInstancerPrototype proto = kv.Value.Proto;
                    if (proto != null)
                    {
                        proto.maxDistance = kv.Value.MaxDistance;
                        proto.maxDistanceOptic = kv.Value.MaxDistanceOptic;
                        proto.isShadowCasting = kv.Value.IsShadowCasting;
                        proto.isBillboardDisabled = kv.Value.IsBillboardDisabled;
                    }
                }

                foreach (var kv in _savedTreeManagers)
                {
                    if (kv.Value.Manager != null)
                    {
                        kv.Value.Manager.enabled = kv.Value.Enabled;
                    }
                }

                foreach (var kv in _savedLodGroups)
                {
                    if (kv.Value.Comp != null)
                    {
                        kv.Value.Comp.enabled = kv.Value.Enabled;
                    }
                }

                foreach (var kv in _savedRenderers)
                {
                    if (kv.Value.Comp != null)
                    {
                        kv.Value.Comp.enabled = kv.Value.Enabled;
                    }
                }

                foreach (var kv in _savedColliders)
                {
                    if (kv.Value.Comp != null)
                    {
                        kv.Value.Comp.enabled = kv.Value.Enabled;
                    }
                }

                foreach (var kv in _savedBehaviours)
                {
                    if (kv.Value.Comp != null)
                    {
                        kv.Value.Comp.enabled = kv.Value.Enabled;
                    }
                }
            }
            catch (Exception e)
            {
                Logger?.LogError(e);
            }
            finally
            {
                _savedTerrainTreeDistance.Clear();
                _savedTreeManagers.Clear();
                _savedProtoStates.Clear();
                _savedBehaviours.Clear();
                _savedLodGroups.Clear();
                _savedRenderers.Clear();
                _savedColliders.Clear();
                _visitedRoots.Clear();
                _applied = false;
            }
        }

        private void DisableTerrainTrees(Terrain terrain)
        {
            if (terrain == null)
            {
                return;
            }

            if (!_savedTerrainTreeDistance.ContainsKey(terrain.Pointer))
            {
                _savedTerrainTreeDistance[terrain.Pointer] = (terrain, terrain.treeDistance);
            }

            terrain.treeDistance = 0f;
        }

        private void HandleGpuInstancerManager(GPUInstancerManager manager)
        {
            if (manager == null)
            {
                return;
            }

            GPUInstancerTreeManager treeManager = manager.TryCast<GPUInstancerTreeManager>();
            if (treeManager != null)
            {
                DisableTreeManager(treeManager);
                return;
            }

            GPUInstancerPrefabManager prefabManager = manager.TryCast<GPUInstancerPrefabManager>();
            if (prefabManager != null)
            {
                DisableFoliagePrototypes(prefabManager);
            }
        }

        private void DisableTreeManager(GPUInstancerTreeManager treeManager)
        {
            if (treeManager == null)
            {
                return;
            }

            if (!_savedTreeManagers.ContainsKey(treeManager.Pointer))
            {
                _savedTreeManagers[treeManager.Pointer] = (treeManager, treeManager.enabled);
            }

            treeManager.enabled = false;
        }

        private void DisableFoliagePrototypes(GPUInstancerPrefabManager prefabManager)
        {
            if (prefabManager?.prototypeList == null)
            {
                return;
            }

            for (int i = 0; i < prefabManager.prototypeList.Count; i++)
            {
                GPUInstancerPrototype proto = prefabManager.prototypeList[i];
                if (proto == null || !IsFoliagePrefab(proto.prefabObject))
                {
                    continue;
                }

                if (!_savedProtoStates.ContainsKey(proto.Pointer))
                {
                    _savedProtoStates[proto.Pointer] = new ProtoDistanceState
                    {
                        Proto = proto,
                        MaxDistance = proto.maxDistance,
                        MaxDistanceOptic = proto.maxDistanceOptic,
                        IsShadowCasting = proto.isShadowCasting,
                        IsBillboardDisabled = proto.isBillboardDisabled
                    };
                }

                proto.maxDistance = 0f;
                proto.maxDistanceOptic = 0f;
                proto.isShadowCasting = false;
                proto.isBillboardDisabled = true;
            }
        }

        private static bool IsFoliagePrefab(GameObject prefab)
        {
            if (prefab == null)
            {
                return false;
            }

            if (prefab.GetComponentInChildren<TreeInteractive>(true) != null
                || prefab.GetComponentInChildren<TreeInteractivePart>(true) != null
                || prefab.GetComponentInChildren<TreePlaneLod>(true) != null)
            {
                return true;
            }

            var renderers = prefab.GetComponentsInChildren<Renderer>(true);
            if (renderers != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (IsTreeOrBushRenderer(renderers[i]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static Transform ResolveTreeBushRoot(Transform t)
        {
            if (t == null)
            {
                return null;
            }

            // Walk at most 2 parents upward to reach an individual tree/bush LODGroup or TreeInteractive root
            Transform best = t;
            Transform cur = t;
            for (int depth = 0; depth < 2 && cur != null; depth++)
            {
                if (IsUnsafeSubtree(cur))
                {
                    break;
                }

                if (cur.GetComponent<LODGroup>() != null
                    || cur.GetComponent<TreeInteractive>() != null
                    || cur.GetComponent<TreeInteractivePart>() != null)
                {
                    best = cur;
                }

                cur = cur.parent;
            }

            return IsUnsafeSubtree(best) ? t : best;
        }

        private static bool IsUnsafeSubtree(Transform root)
        {
            if (root == null)
            {
                return true;
            }

            if (root.GetComponentInParent<Player>() != null
                || root.GetComponentInParent<LootItem>() != null
                || root.GetComponentInParent<BarbedWire>() != null
                || root.GetComponentInParent<WorldInteractiveObject>() != null
                || root.GetComponent<Terrain>() != null
                || root.GetComponent<TerrainCollider>() != null)
            {
                return true;
            }

            var subRenderers = root.GetComponentsInChildren<Renderer>(true);
            if (subRenderers != null && subRenderers.Length > 24)
            {
                return true;
            }

            if (root.GetComponentInChildren<WorldInteractiveObject>(true) != null
                || root.GetComponentInChildren<BarbedWire>(true) != null
                || root.GetComponentInChildren<TerrainCollider>(true) != null)
            {
                return true;
            }

            return false;
        }

        private void DisableTreeOrBushSubtree(Transform root)
        {
            if (root == null || _visitedRoots.Contains(root.Pointer) || IsUnsafeSubtree(root))
            {
                return;
            }

            _visitedRoots.Add(root.Pointer);

            var lodGroups = root.GetComponentsInChildren<LODGroup>(true);
            if (lodGroups != null)
            {
                for (int i = 0; i < lodGroups.Length; i++)
                {
                    LODGroup lg = lodGroups[i];
                    if (lg != null && !_savedLodGroups.ContainsKey(lg.Pointer))
                    {
                        _savedLodGroups[lg.Pointer] = (lg, lg.enabled);
                        lg.enabled = false;
                    }
                }
            }

            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    SaveAndDisableRenderer(renderers[i]);
                }
            }

            var colliders = root.GetComponentsInChildren<Collider>(true);
            if (colliders != null)
            {
                for (int i = 0; i < colliders.Length; i++)
                {
                    Collider col = colliders[i];
                    if (col == null || col.TryCast<TerrainCollider>() != null)
                    {
                        continue;
                    }

                    ObstacleCollider oc = col.GetComponent<ObstacleCollider>();
                    if (oc != null && oc._hasSwampSpeedLimit)
                    {
                        continue;
                    }

                    if (!_savedColliders.ContainsKey(col.Pointer))
                    {
                        _savedColliders[col.Pointer] = (col, col.enabled);
                        col.enabled = false;
                    }
                }
            }

            var interactives = root.GetComponentsInChildren<TreeInteractive>(true);
            if (interactives != null)
            {
                for (int i = 0; i < interactives.Length; i++)
                {
                    SaveAndDisableBehaviour(interactives[i]);
                }
            }

            var obstacles = root.GetComponentsInChildren<ObstacleCollider>(true);
            if (obstacles != null)
            {
                for (int i = 0; i < obstacles.Length; i++)
                {
                    ObstacleCollider oc = obstacles[i];
                    if (oc != null && !oc._hasSwampSpeedLimit)
                    {
                        SaveAndDisableBehaviour(oc);
                    }
                }
            }
        }

        private void SaveAndDisableBehaviour(Behaviour comp)
        {
            if (comp == null || _savedBehaviours.ContainsKey(comp.Pointer))
            {
                return;
            }

            _savedBehaviours[comp.Pointer] = (comp, comp.enabled);
            comp.enabled = false;
        }

        private void SaveAndDisableRenderer(Renderer comp)
        {
            if (comp == null || _savedRenderers.ContainsKey(comp.Pointer))
            {
                return;
            }

            _savedRenderers[comp.Pointer] = (comp, comp.enabled);
            comp.enabled = false;
        }

        private static bool IsTreeOrBushRenderer(Renderer renderer)
        {
            if (renderer == null)
            {
                return false;
            }

            Transform t = renderer.transform;
            if (t.GetComponentInParent<Player>() != null
                || t.GetComponentInParent<LootItem>() != null
                || t.GetComponentInParent<BarbedWire>() != null
                || t.GetComponentInParent<WorldInteractiveObject>() != null)
            {
                return false;
            }

            GameObject go = renderer.gameObject;
            if (go.GetComponent<TreeInteractive>() != null
                || go.GetComponent<TreeInteractivePart>() != null
                || go.GetComponent<TreePlaneLod>() != null
                || go.GetComponent<AutumnMaterialSpeedTree8>() != null
                || go.GetComponent<SpringMaterialSpeedTree8>() != null
                || go.GetComponent<WinterMaterialSpeedTree8>() != null
                || go.GetComponent<AutumnMaterialSpeedTreeEft>() != null
                || go.GetComponent<SpringMaterialSpeedTreeEft>() != null
                || go.GetComponent<WinterMaterialSpeedTreeEft>() != null
                || go.GetComponent<AutumnMaterialFoliage>() != null
                || go.GetComponent<SpringMaterialFoliage>() != null
                || go.GetComponent<WinterMaterialFoliage>() != null)
            {
                return true;
            }

            bool onFoliageLayer = (LayersMaskController.Foliage.value & (1 << go.layer)) != 0;
            var mats = renderer.sharedMaterials;
            if (mats != null)
            {
                for (int i = 0; i < mats.Length; i++)
                {
                    Material mat = mats[i];
                    string shaderName = mat?.shader?.name;
                    if (string.IsNullOrEmpty(shaderName))
                    {
                        continue;
                    }

                    if (shaderName.IndexOf("Grass", StringComparison.OrdinalIgnoreCase) >= 0
                        || shaderName.IndexOf("Terrain", StringComparison.OrdinalIgnoreCase) >= 0
                        || shaderName.IndexOf("Decal", StringComparison.OrdinalIgnoreCase) >= 0
                        || shaderName.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        continue;
                    }

                    if (shaderName.IndexOf("SpeedTree", StringComparison.OrdinalIgnoreCase) >= 0
                        || shaderName.IndexOf("Foliage", StringComparison.OrdinalIgnoreCase) >= 0
                        || shaderName.IndexOf("Tree", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
            }

            return onFoliageLayer;
        }
    }
}
