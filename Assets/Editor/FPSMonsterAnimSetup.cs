#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;
using System.Linq;

namespace FPS.EditorTools
{
    public static class FPSMonsterAnimSetup
    {
        [MenuItem("Tools/FPS/Setup Monster Animators")]
        public static void SetupAnimators()
        {
            var monsters = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude);
            Debug.Log($"=== FPSMonsterAnimSetup: найдено монстров {monsters.Length} ===");

            foreach (var ai in monsters)
            {
                var go = ai.gameObject;
                string monsterName = go.name.Replace("_AllAnim", "").Replace(" (Clone)", "");

                var animator = go.GetComponent<Animator>();
                if (animator == null)
                    animator = go.AddComponent<Animator>();

                // Ищем контроллер InPlace (приоритет) или обычный
                string controllerPath = FindControllerPath(monsterName, true) ?? FindControllerPath(monsterName, false);
                if (controllerPath != null)
                {
                    var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                    if (controller != null)
                    {
                        animator.runtimeAnimatorController = controller;
                        SetupController(controller, monsterName);
                        Debug.Log($"[Anim] {go.name}: назначен {controllerPath}");
                    }
                }
                else
                {
                    Debug.LogWarning($"[Anim] {go.name}: контроллер {monsterName}_AC не найден");
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("=== FPSMonsterAnimSetup: готово ===");
        }

        private static string FindControllerPath(string monsterName, bool inPlace)
        {
            string[] guids = AssetDatabase.FindAssets("t:AnimatorController", new[] { "Assets/Stylized3DMonster" });
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = Path.GetFileNameWithoutExtension(path);
                if (inPlace)
                {
                    if (fileName.StartsWith(monsterName + "_AC") && path.Contains("InPlace"))
                        return path;
                }
                else
                {
                    if (fileName.StartsWith(monsterName + "_AC") && !path.Contains("InPlace"))
                        return path;
                }
            }
            return null;
        }

        private static void SetupController(AnimatorController controller, string monsterName)
        {
            EnsureParam(controller, "Speed", AnimatorControllerParameterType.Float);
            EnsureParam(controller, "Attack", AnimatorControllerParameterType.Trigger);
            EnsureParam(controller, "IsDead", AnimatorControllerParameterType.Bool);

            var sm = controller.layers[0].stateMachine;

            // Ищем состояния по подстроке (Monster01_Idle, Monster01_Walk_InPlace, Monster01_Attack01_...)
            AnimatorState idle = FindStateContaining(sm, "Idle") ?? FindStateContaining(sm, "Idle_v02");
            AnimatorState walk = FindStateContaining(sm, "Walk");
            AnimatorState run = FindStateContaining(sm, "Run");
            AnimatorState die = FindStateContaining(sm, "Die");
            AnimatorState attack = FindStateContaining(sm, "Attack01") ?? FindStateContaining(sm, "Attack");

            if (idle != null)
                sm.defaultState = idle;

            // Any State -> Die
            if (die != null)
            {
                var t = sm.AddAnyStateTransition(die);
                t.hasExitTime = false;
                t.duration = 0.1f;
                t.conditions = new[] { AnimatorCondition(AnimatorConditionMode.If, 0, "IsDead") };
            }

            // Any State -> Attack
            if (attack != null)
            {
                var t = sm.AddAnyStateTransition(attack);
                t.hasExitTime = false;
                t.duration = 0.1f;
                t.conditions = new[] { AnimatorCondition(AnimatorConditionMode.If, 0, "Attack") };
            }

            // Idle <-> Walk (если Walk есть)
            if (idle != null && walk != null)
            {
                var t1 = idle.AddTransition(walk);
                t1.hasExitTime = false;
                t1.duration = 0.15f;
                t1.conditions = new[] { AnimatorCondition(AnimatorConditionMode.Greater, 0.1f, "Speed") };

                var t2 = walk.AddTransition(idle);
                t2.hasExitTime = false;
                t2.duration = 0.15f;
                t2.conditions = new[] { AnimatorCondition(AnimatorConditionMode.Less, 0.1f, "Speed") };
            }
            else if (idle != null && run != null)
            {
                // Если Walk нет — используем Run как движение
                var t1 = idle.AddTransition(run);
                t1.hasExitTime = false;
                t1.duration = 0.15f;
                t1.conditions = new[] { AnimatorCondition(AnimatorConditionMode.Greater, 0.1f, "Speed") };

                var t2 = run.AddTransition(idle);
                t2.hasExitTime = false;
                t2.duration = 0.15f;
                t2.conditions = new[] { AnimatorCondition(AnimatorConditionMode.Less, 0.1f, "Speed") };
            }

            // Walk -> Run (если оба есть)
            if (walk != null && run != null)
            {
                var t = walk.AddTransition(run);
                t.hasExitTime = false;
                t.duration = 0.1f;
                t.conditions = new[] { AnimatorCondition(AnimatorConditionMode.Greater, 2f, "Speed") };
            }

            EditorUtility.SetDirty(controller);
        }

        private static void EnsureParam(AnimatorController controller, string name, AnimatorControllerParameterType type)
        {
            if (controller.parameters.Any(p => p.name == name))
                return;
            controller.AddParameter(new AnimatorControllerParameter { name = name, type = type });
        }

        private static AnimatorState FindStateContaining(AnimatorStateMachine sm, string contains)
        {
            foreach (var s in sm.states)
            {
                if (s.state.name.IndexOf(contains, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return s.state;
            }
            return null;
        }

        private static AnimatorCondition AnimatorCondition(AnimatorConditionMode mode, float threshold, string parameter)
        {
            return new AnimatorCondition { mode = mode, threshold = threshold, parameter = parameter };
        }
    }
}
#endif