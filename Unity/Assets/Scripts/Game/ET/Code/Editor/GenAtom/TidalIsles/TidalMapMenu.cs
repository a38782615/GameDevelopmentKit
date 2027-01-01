using UnityEditor;
using UnityEditor.SceneManagement;

namespace ET.Client
{
    [InitializeOnLoad]
    public static class TidalMapMenu
    {
        private const string Menu = "ET/GenAtom/Tidal Isles/Play";
        private const string Launcher = "Assets/Launcher.unity";

        static TidalMapMenu()
        {
            EditorApplication.playModeStateChanged += ResetRequest;
        }

        [MenuItem(Menu, true)]
        private static bool CanPlay() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

        [MenuItem(Menu)]
        public static void Play()
        {
            // 只请求本次 Play，场景切换、保存和常规启动均由现有 Launcher 负责。
            SceneAsset start = EditorSceneManager.playModeStartScene;
            string path = start != null ? AssetDatabase.GetAssetPath(start) : EditorSceneManager.GetActiveScene().path;
            if (path != Launcher)
            {
                UnityEngine.Debug.LogWarning($"请先打开 {Launcher} 并确认 Play Mode 起始场景为 Launcher。");
                return;
            }
            SessionState.SetBool(TidalMapComponent.PlayRequest, true);
            EditorApplication.EnterPlaymode();
        }

        private static void ResetRequest(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode || state == PlayModeStateChange.ExitingPlayMode)
                SessionState.EraseBool(TidalMapComponent.PlayRequest);
        }
    }
}
