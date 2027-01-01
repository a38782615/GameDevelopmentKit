using Cysharp.Threading.Tasks;
using UnityEngine;

namespace ET.Client
{
    [Event(SceneType.Current)]
    public class UnitDeath_PlayDeathPresentationAndRemove : AEvent<Scene, UnitDeath>
    {
        private const string DeathAnimationName = "Death";
        // Keep a brief death presentation while removing defeated units promptly.
        private const int DefaultDeathRemoveDelayMs = 120;
        private const int MinDeathRemoveDelayMs = 120;
        private const int MaxDeathRemoveDelayMs = 3000;

        protected override async UniTask Run(Scene scene, UnitDeath args)
        {
            Unit unit = args.Unit;
            if (scene == null || scene.IsDisposed || unit == null || unit.IsDisposed)
            {
                return;
            }

            long unitId = unit.Id;
            AbilitySystemComponent asc = unit.GetComponent<SkillUnit>()?.ASC.As();
            long ascInstanceId = asc?.InstanceId ?? 0;

            unit.StopMove(false);
            unit.RemoveComponent<EntityBody>();

            AnimationManagerComponent animationManager = unit.GetOrAddComponent<AnimationManagerComponent>();
            animationManager.PlayAnimation(DeathAnimationName, false);
            int delayMs = animationManager.GetAnimationLengthMs(DeathAnimationName, string.Empty, DefaultDeathRemoveDelayMs);
            delayMs = Mathf.Clamp(delayMs, MinDeathRemoveDelayMs, MaxDeathRemoveDelayMs);
            SkillDiagFileLogger.Log($"[Animation] Play name={DeathAnimationName} asc={ascInstanceId} unit={unitId} removeDelayMs={delayMs}");

            TimerComponent timerComponent = scene.Root()?.GetComponent<TimerComponent>();
            if (timerComponent != null)
            {
                await timerComponent.WaitAsync(delayMs);
            }
            else
            {
                await UniTask.Delay(delayMs);
            }

            if (scene.IsDisposed || unit.IsDisposed)
            {
                return;
            }

            UnitComponent unitComponent = scene.GetComponent<UnitComponent>();
            if (unitComponent?.Get(unitId) != unit)
            {
                return;
            }

            SkillDiagFileLogger.Log($"[Death] RemoveUnit asc={ascInstanceId} unit={unitId}");
            unitComponent.Remove(unitId);
        }
    }
}
