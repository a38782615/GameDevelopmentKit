using Game;
using UnityEngine;

namespace ET.Client
{
    [EntitySystemOf(typeof(UIFormLoginComponent))]
    [FriendOf(typeof(UIFormLoginComponent))]
    [FriendOf(typeof(TidalMapComponent))]
    public static partial class UIFormLoginComponentSystem
    {
        private const float BreathPeriod = 3.4f;

        [UGFUIFormSystem]
        private static void UGFUIFormOnOpen(this UIFormLoginComponent self)
        {
            self.Elapsed = 0f;
            self.Entering = false;
            self.View.HintTextMeshProUGUI.text = "点击屏幕进入";
            self.View.EnterExButton.interactable = true;
            self.View.EnterExButton.Set(self.EnterMap);
        }

        private static void EnterMap(this UIFormLoginComponent self)
        {
            if (self.Entering)
            {
                return;
            }

            self.Entering = true;
            self.View.EnterExButton.interactable = false;
            self.View.HintTextMeshProUGUI.text = "正在绘制航图";
            Scene root = self.Root();
            if (root.GetComponent<TidalMapComponent>() == null)
            {
                root.AddComponent<TidalMapComponent, int>(TidalMapComponent.DefaultSeed);
            }
        }

        [UGFUIFormSystem]
        private static void UGFUIFormOnUpdate(this UIFormLoginComponent self, float elapseSeconds, float realElapseSeconds)
        {
            self.Elapsed = (self.Elapsed + realElapseSeconds) % BreathPeriod;
            float breath = Mathf.Sin(self.Elapsed * (2f * Mathf.PI / BreathPeriod));
            var title = self.View.TitleTextMeshProUGUI;
            title.rectTransform.localScale = Vector3.one * (1f + .03f * breath);
            title.canvasRenderer.SetAlpha(.93f + .07f * breath);

            if (!self.Entering)
            {
                return;
            }

            // 首帧绘制成功后再关闭标题页，加载失败时允许原地重试。
            Scene root = self.Root();
            TidalMapView view = root.GetComponent<TidalMapComponent>()?.View;
            if (view?.Loading == true)
            {
                return;
            }

            if (view?.World != null && view.Failure == null)
            {
                root.GetComponent<UIComponent>().RemoveComponent<UIFormLoginComponent>();
                return;
            }

            root.RemoveComponent<TidalMapComponent>();
            self.Entering = false;
            self.View.EnterExButton.interactable = true;
            self.View.HintTextMeshProUGUI.text = "加载失败，点击重试";
        }

        [UGFUIFormSystem]
        private static void UGFUIFormOnClose(this UIFormLoginComponent self, bool isShutdown)
        {
            self.View.EnterExButton.onClick.RemoveListener(self.EnterMap);
            self.View.TitleTextMeshProUGUI.rectTransform.localScale = Vector3.one;
            self.View.TitleTextMeshProUGUI.canvasRenderer.SetAlpha(1f);
        }
    }
}
