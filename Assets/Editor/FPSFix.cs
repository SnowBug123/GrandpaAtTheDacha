#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEngine.UI;
using System.Collections.Generic;

namespace FPS.EditorTools
{
    public static class FPSFix
    {
        [MenuItem("Tools/FPS/Fix NavMesh Bake")]
        public static void FixNavMesh()
        {
            // 1. Найти или создать NavMeshSurface
            var surface = Object.FindAnyObjectByType<NavMeshSurface>();
            if (surface == null)
            {
                var go = new GameObject("NavMeshManager");
                surface = go.AddComponent<NavMeshSurface>();
            }

            // 2. Collect Objects = All, Include Layers = всё, кроме Enemy (8), Player (9), Cover (10)
            surface.collectObjects = CollectObjects.All;
            int exclude = (1 << 8) | (1 << 9) | (1 << 10);
            surface.layerMask = ~exclude;

            // 3. Physics Colliders вместо Render Meshes
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

            // 4. Радиус и высота агента (через override, чтобы гарантированно применилось)
            surface.overrideVoxelSize = false;
            surface.overrideTileSize = false;

            // Применяем настройки агента через временный NavMeshBuildSettings
            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.35f;
            settings.agentHeight = 1.8f;

            // 5. Все NavMeshObstacle — Carve = true, но не участвуют в Bake
            var obstacles = Object.FindObjectsByType<NavMeshObstacle>(FindObjectsInactive.Exclude);
            foreach (var obs in obstacles)
            {
                obs.carveOnlyStationary = true;
                obs.gameObject.layer = 10; // Cover
            }

            // 6. Диагностика: объекты с коллайдерами, которые попадут в Bake
            var colliders = Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude);
            Debug.Log("=== FPSFix: Colliders in scene (попадут в Bake) ===");
            foreach (var c in colliders)
            {
                var go = c.gameObject;
                int layer = go.layer;
                if (layer != 8 && layer != 9 && layer != 10)
                {
                    Debug.Log($"[Bake] {go.name} (Layer {layer}, {c.GetType().Name})");
                }
            }

            // 7. Перезапечь NavMesh
            surface.BuildNavMesh();
            Debug.Log("=== FPSFix: NavMesh перезапечён ===");
            EditorUtility.SetDirty(surface);
        }

        [MenuItem("Tools/FPS/Fix Monsters")]
        public static void FixMonsters()
        {
            // Найти игрока по тегу, иначе по имени
            var player = GameObject.FindWithTag("Player");
            if (player == null)
            {
                var sc = GameObject.Find("Scavenger Variant");
                if (sc != null)
                {
                    sc.tag = "Player";
                    player = sc;
                }
            }

            var monsters = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude);
            Debug.Log($"=== FPSFix: найдено монстров с EnemyAI: {monsters.Length} ===");

            foreach (var ai in monsters)
            {
                var go = ai.gameObject;
                go.layer = 8; // Enemy

                // NavMeshAgent
                var agent = go.GetComponent<NavMeshAgent>();
                if (agent == null)
                    agent = go.AddComponent<NavMeshAgent>();

                agent.speed = 3f;
                agent.stoppingDistance = 1.4f;
                agent.areaMask = NavMesh.AllAreas;

                // CapsuleCollider
                if (go.GetComponent<CapsuleCollider>() == null)
                {
                    var cc = go.AddComponent<CapsuleCollider>();
                    cc.radius = 0.4f;
                    cc.height = 1.8f;
                    cc.center = new Vector3(0, 0.9f, 0);
                }

                Debug.Log($"[Enemy] {go.name}: слой={go.layer}, agent={agent != null}, ai={ai != null}, player={(player != null ? player.name : "НЕТ")}");
            }

            // Проверка укрытий
            var covers = Object.FindObjectsByType<NavMeshObstacle>(FindObjectsInactive.Exclude);
            Debug.Log($"=== FPSFix: объектов с NavMeshObstacle: {covers.Length} ===");
        }

        [MenuItem("Tools/FPS/Fix HUD")]
        public static void FixHUD()
        {
            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogWarning("FPSFix: Canvas не найден в сцене. Он создастся в Play через HUDController.");
                return;
            }

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null)
                scaler = canvas.gameObject.AddComponent<CanvasScaler>();

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            Debug.Log("=== FPSFix: HUD CanvasScaler исправлен ===");
            EditorUtility.SetDirty(canvas);
        }
    }
}
#endif