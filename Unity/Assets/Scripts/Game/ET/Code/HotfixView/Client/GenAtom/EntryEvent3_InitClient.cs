using Cysharp.Threading.Tasks;
using UnityEngine;

namespace ET.Client
{
    [Event(SceneType.Main)]
    public class EntryEvent3_InitClient: AEvent<Scene, EntryEvent3>
    {
        protected override async UniTask Run(Scene root, EntryEvent3 args)
        {
            InitData();

            root.AddComponent<UGFComponent>();
            
            GlobalComponent globalComponent = root.AddComponent<GlobalComponent>();
            root.AddComponent<UIComponent>();
            root.AddComponent<PlayerComponent>();
            root.AddComponent<CurrentScenesComponent>();
            root.AddComponent<RanDrawComponent>();
            SceneType sceneType = EnumHelper.FromString<SceneType>(globalComponent.AppType.ToString());
            // 海岛生存直接从标题页进入群岛，启动时不加载旧战斗技能和测试组件。
            if (sceneType != SceneType.GenAtom)
            {
                root.AddComponent<TestComponent>();
                await SkillDataCenter.Instance.EnsureLoadedAndPreloadAsync();
            }

            root.SceneType = sceneType;

            await EventSystem.Instance.PublishAsync(root, new AppStartInitFinish());
        }
        
        private void InitData()
        {
            GameConst.DataPath = Application.persistentDataPath;
        }
    }
}
