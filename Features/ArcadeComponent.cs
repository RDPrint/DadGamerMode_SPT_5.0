using System;
using System.Collections.Generic;
using BepInEx.Logging;
using Comfort.Common;
using EFT;
using EFT.CameraControl;
using UnityEngine;

namespace RDPrint.DadGamerMode.Features
{
    internal class ArcadeComponent : MonoBehaviour
    {
        public ArcadeComponent(IntPtr pointer) : base(pointer)
        {
        }

        private GameWorld _gameWorld;
        private Camera _cachedCamera;
        private float _origNearClip = 0.03f;
        private bool _hasCapturedNearClip;

        private int _localPlayerInstanceId;
        private Vector3 _origLocalPlayerScale = Vector3.one;
        private SimpleCharacterController _cachedScc;
        private bool _hasCapturedDepenFlag;
        private bool _origResolveDepenBug = true;

        private struct SavedScale
        {
            public Transform Tf;
            public Vector3 OrigScale;
        }

        private readonly Dictionary<int, SavedScale> _origEnemyScales = new Dictionary<int, SavedScale>();
        private readonly Dictionary<int, SavedScale> _origHeadScales = new Dictionary<int, SavedScale>();
        private bool _hadTinyEnemiesActive;
        private bool _hadBigHeadActive;

        private static ManualLogSource Logger => dadGamerPlugin.Logger;

        internal static void Enable(GameWorld gameWorld)
        {
            if (Singleton<IBotGame>.Instantiated && gameWorld != null && gameWorld.gameObject.GetComponent<ArcadeComponent>() == null)
            {
                gameWorld.gameObject.AddComponent<ArcadeComponent>();
                Logger?.LogDebug("DadGamerMode: ArcadeComponent enabled");
            }
        }

        private void Start()
        {
            _origEnemyScales.Clear();
            _origHeadScales.Clear();
            _hadTinyEnemiesActive = false;
            _hadBigHeadActive = false;
            _localPlayerInstanceId = 0;
        }

        private void LateUpdate()
        {
            if (_gameWorld == null)
            {
                _gameWorld = GetComponent<GameWorld>() ?? Singleton<GameWorld>.Instance;
                if (_gameWorld == null)
                {
                    return;
                }
            }

            try
            {
                UpdateOddJobMode();
                UpdateEnemyVisualModes();
            }
            catch (Exception e)
            {
                Logger?.LogError(e);
            }
        }

        private void UpdateOddJobMode()
        {
            Player mainPlayer = _gameWorld.MainPlayer;
            if (mainPlayer == null)
            {
                return;
            }

            Transform tf = mainPlayer.Transform.Original;
            int instanceId = tf.GetInstanceID();
            if (_localPlayerInstanceId != instanceId)
            {
                _localPlayerInstanceId = instanceId;
                _origLocalPlayerScale = tf.localScale;
            }

            Camera cam = ResolveMainCamera();
            if (cam != null && !_hasCapturedNearClip)
            {
                _origNearClip = cam.nearClipPlane > 0f ? cam.nearClipPlane : 0.03f;
                _hasCapturedNearClip = true;
            }

            if (dadGamerPlugin.OddJobMode.Value)
            {
                float scale = Mathf.Clamp(dadGamerPlugin.OddJobHeightPercent.Value / 100f, 0.20f, 0.50f);
                Vector3 desired = _origLocalPlayerScale * scale;
                if ((tf.localScale - desired).sqrMagnitude > 0.000001f)
                {
                    tf.localScale = desired;
                }

                if (cam != null && _hasCapturedNearClip)
                {
                    float desiredNear = Mathf.Max(0.003f, _origNearClip * scale);
                    if (!Mathf.Approximately(cam.nearClipPlane, desiredNear))
                    {
                        cam.nearClipPlane = desiredNear;
                    }
                }

                SimpleCharacterController scc = mainPlayer.CharacterController?.TryCast<SimpleCharacterController>();
                if (scc != null)
                {
                    if (_cachedScc == null || _cachedScc.Pointer != scc.Pointer)
                    {
                        _cachedScc = scc;
                        _origResolveDepenBug = scc._resolveHuunityDepenetrationBug;
                        _hasCapturedDepenFlag = true;
                    }

                    // Disable EFT's unscaled downward floor-snap raycast while tiny so jumping does not judder and abort
                    scc._resolveHuunityDepenetrationBug = false;
                }
            }
            else
            {
                if ((tf.localScale - _origLocalPlayerScale).sqrMagnitude > 0.000001f)
                {
                    tf.localScale = _origLocalPlayerScale;
                }

                if (cam != null && _hasCapturedNearClip && !Mathf.Approximately(cam.nearClipPlane, _origNearClip))
                {
                    cam.nearClipPlane = _origNearClip;
                }

                if (_cachedScc != null && _hasCapturedDepenFlag)
                {
                    _cachedScc._resolveHuunityDepenetrationBug = _origResolveDepenBug;
                }
            }
        }

        private void UpdateEnemyVisualModes()
        {
            var players = _gameWorld.AllAlivePlayersList;
            if (players == null)
            {
                return;
            }

            bool tinyEnemies = dadGamerPlugin.TinyEnemies.Value;
            float enemyScaleFactor = Mathf.Clamp(dadGamerPlugin.TinyEnemiesHeightPercent.Value / 100f, 0.20f, 0.50f);

            bool bigHead = dadGamerPlugin.BigHeadMode.Value;
            float headMult = GetBigHeadMultiplier();

            if (tinyEnemies)
            {
                _hadTinyEnemiesActive = true;
            }
            else if (_hadTinyEnemiesActive)
            {
                _hadTinyEnemiesActive = false;
                RestoreSavedScales(_origEnemyScales);
            }

            if (bigHead)
            {
                _hadBigHeadActive = true;
            }
            else if (_hadBigHeadActive)
            {
                _hadBigHeadActive = false;
                RestoreSavedScales(_origHeadScales);
            }

            if (!tinyEnemies && !bigHead)
            {
                return;
            }

            for (int i = 0; i < players.Count; i++)
            {
                Player enemy = players[i];
                if (enemy == null || enemy.IsYourPlayer || (enemy.HealthController != null && !enemy.HealthController.IsAlive))
                {
                    continue;
                }

                Transform enemyTf = enemy.Transform.Original;
                int enemyId = enemyTf.GetInstanceID();
                if (!_origEnemyScales.TryGetValue(enemyId, out SavedScale bodySaved) || bodySaved.Tf == null)
                {
                    bodySaved = new SavedScale { Tf = enemyTf, OrigScale = enemyTf.localScale };
                    _origEnemyScales[enemyId] = bodySaved;
                }

                Vector3 origBodyScale = bodySaved.OrigScale;
                Vector3 targetBodyScale = tinyEnemies ? (origBodyScale * enemyScaleFactor) : origBodyScale;
                if ((enemyTf.localScale - targetBodyScale).sqrMagnitude > 0.000001f)
                {
                    enemyTf.localScale = targetBodyScale;
                }

                PlayerBones bones = enemy.PlayerBones;
                Transform headTf = bones != null && bones.Head != null ? bones.Head.Original : null;
                if (headTf != null)
                {
                    int headId = headTf.GetInstanceID();
                    if (!_origHeadScales.TryGetValue(headId, out SavedScale headSaved) || headSaved.Tf == null)
                    {
                        headSaved = new SavedScale { Tf = headTf, OrigScale = headTf.localScale };
                        _origHeadScales[headId] = headSaved;
                    }

                    Vector3 origHeadScale = headSaved.OrigScale;
                    Vector3 targetHeadScale = bigHead ? (origHeadScale * headMult) : origHeadScale;
                    if ((headTf.localScale - targetHeadScale).sqrMagnitude > 0.000001f)
                    {
                        headTf.localScale = targetHeadScale;
                    }

                    if (bones.BodyPartColliders != null)
                    {
                        for (int c = 0; c < bones.BodyPartColliders.Length; c++)
                        {
                            BodyPartCollider bpc = bones.BodyPartColliders[c];
                            if (bpc == null || bpc.BodyPartType != EBodyPart.Head)
                            {
                                continue;
                            }

                            Transform colTf = bpc.transform;
                            if (colTf == headTf || colTf.IsChildOf(headTf))
                            {
                                continue;
                            }

                            int colId = colTf.GetInstanceID();
                            if (!_origHeadScales.TryGetValue(colId, out SavedScale colSaved) || colSaved.Tf == null)
                            {
                                colSaved = new SavedScale { Tf = colTf, OrigScale = colTf.localScale };
                                _origHeadScales[colId] = colSaved;
                            }

                            Vector3 origColScale = colSaved.OrigScale;
                            Vector3 targetColScale = bigHead ? (origColScale * headMult) : origColScale;
                            if ((colTf.localScale - targetColScale).sqrMagnitude > 0.000001f)
                            {
                                colTf.localScale = targetColScale;
                            }
                        }
                    }
                }
            }
        }

        private Camera ResolveMainCamera()
        {
            if (_cachedCamera != null)
            {
                return _cachedCamera;
            }

            if (CameraManager.Exist && CameraManager.Instance != null && CameraManager.Instance.Camera != null)
            {
                _cachedCamera = CameraManager.Instance.Camera;
                return _cachedCamera;
            }

            _cachedCamera = Camera.main;
            return _cachedCamera;
        }

        private static float GetBigHeadMultiplier()
        {
            string size = dadGamerPlugin.BigHeadSize.Value;
            if (string.Equals(size, "5x", StringComparison.OrdinalIgnoreCase))
            {
                return 5f;
            }
            if (string.Equals(size, "3x", StringComparison.OrdinalIgnoreCase))
            {
                return 3f;
            }
            if (string.Equals(size, "2x", StringComparison.OrdinalIgnoreCase))
            {
                return 2f;
            }

            return 1f;
        }

        private static void RestoreSavedScales(Dictionary<int, SavedScale> map)
        {
            foreach (SavedScale item in map.Values)
            {
                if (item.Tf != null && (item.Tf.localScale - item.OrigScale).sqrMagnitude > 0.000001f)
                {
                    item.Tf.localScale = item.OrigScale;
                }
            }
        }

        private void OnDestroy()
        {
            try
            {
                if (_cachedCamera != null && _hasCapturedNearClip)
                {
                    _cachedCamera.nearClipPlane = _origNearClip;
                }

                if (_cachedScc != null && _hasCapturedDepenFlag)
                {
                    _cachedScc._resolveHuunityDepenetrationBug = _origResolveDepenBug;
                }

                if (_gameWorld != null && _gameWorld.MainPlayer != null && _localPlayerInstanceId != 0)
                {
                    _gameWorld.MainPlayer.Transform.Original.localScale = _origLocalPlayerScale;
                }

                RestoreSavedScales(_origEnemyScales);
                RestoreSavedScales(_origHeadScales);
            }
            catch
            {
                // Ignore destroyed object teardown race during raid exit.
            }

            _origEnemyScales.Clear();
            _origHeadScales.Clear();
        }
    }
}
