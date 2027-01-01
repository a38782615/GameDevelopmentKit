using Cysharp.Threading.Tasks;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ET.Client
{
    [Event(SceneType.GenAtom)]
    public class AppStartInitFinish_CreateLoginUI : AEvent<Scene, AppStartInitFinish>
    {
        protected override async UniTask Run(Scene scene, AppStartInitFinish args)
        {
#if UNITY_EDITOR
            if (SessionState.GetBool(TidalMapComponent.PlayRequest, false))
            {
                SessionState.EraseBool(TidalMapComponent.PlayRequest);
                scene.AddComponent<TidalMapComponent, int>(TidalMapComponent.DefaultSeed);
                return;
            }
#endif
            // UIFormLoginComponent uiFormLogin = await scene.GetComponent<UIComponent>().AddUIFormComponentAsync<UIFormLoginComponent>(UGFUIFormId.UILogin);
            // await uiFormLogin.WaitAllTestWidgetsLoadedAsync();

            await EventSystem.Instance.PublishAsync(scene, new LoginFinish());
        }
    }
}
