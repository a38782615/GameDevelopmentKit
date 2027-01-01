using System;
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using ET.Client;

public static class IslandTitleSetup
{
    private const string Form = "Assets/Res/UI/UIForm/GenAtom/UILogin.prefab";
    private const string Art = "Assets/Res/Texture/TidalIsles/Landing.jpg";
    private const string Font = "Assets/Res/Font/MaShanZheng-RegularSDF.asset";
    private const string Menu = "ET/GenAtom/Island Login/";

    [MenuItem(Menu+"Register Assets")]
    private static void Register()
    {
        var config = AssetDatabase.LoadAssetAtPath<UnityGameFramework.Extension.Editor.ResourceRuleEditorData>("Assets/Res/Editor/Config/ResourceRuleEditor_ET.asset");
        if (config==null||!config.IsActivate)throw new InvalidOperationException("Wrong resource config");
        void Add(string name,string path,string patterns)
        {
            if(config.Rules.Exists(r=>r.Name==name))return;
            config.Rules.Add(new UnityGameFramework.Extension.Editor.ResourceRule {Name=name, AssetsDirectoryPath=path, SearchPatterns=patterns});
        }
        Add("TidalIsles.Map","Assets/Res/Texture/TidalIsles","Atlas.json,Grain.png,Illustrations.png,Cast.json,Cast.png");
        Add("TidalIsles.Terrain","Assets/Res/Shader/Map","TidalTerrain.shader");
        Add("Font.MaShanZheng","Assets/Res/Font","MaShanZheng-RegularSDF.asset");
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssetIfDirty(config);
        Debug.Log($"[IslandTitleSetup] Rules {config.Rules.Count} {PlayerSettings.defaultScreenWidth}x{PlayerSettings.defaultScreenHeight} portrait={PlayerSettings.allowedAutorotateToPortrait}/{PlayerSettings.allowedAutorotateToPortraitUpsideDown} landscape={PlayerSettings.allowedAutorotateToLandscapeLeft}/{PlayerSettings.allowedAutorotateToLandscapeRight}");
    }
    private static ET.Scene Root()
    {
        var fiber=(ET.Fiber)typeof(ET.FiberManager).GetMethod("Get", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .Invoke(ET.FiberManager.Instance,new object[]{ET.ConstFiberId.Main});
        return fiber?.Root;
    }
    [MenuItem(Menu+"Inspect")]
    private static void Inspect()
    {
        if (!EditorApplication.isPlaying || ET.FiberManager.Instance == null) return;
        var root=Root();
        if (root == null) return;
        var form=root.GetComponent<UIComponent>()?.GetComponent<UIFormLoginComponent>();
        var map=root.GetComponent<TidalMapComponent>();
        string status=$"resolution={Screen.width}x{Screen.height} forms={form!=null} map={map!=null} loading={map?.View?.Loading} seed={map?.View?.World?.Seed} mapCanvases={Array.FindAll(Resources.FindObjectsOfTypeAll<Canvas>(), c=> c.name=="Tidal Isles" && c.gameObject.scene.IsValid()).Length}";
        if (form!=null && form.View!=null) {
            var title=form.View.TitleTextMeshProUGUI;
            var button=form.View.EnterExButton;
            status+=$" title={title.text} scale={title.rectTransform.localScale.x:F4} alpha={title.canvasRenderer.GetAlpha():F3} hint={form.View.HintTextMeshProUGUI.text} clickable={button.interactable} bg={button.targetGraphic.rectTransform.rect.size} frame={((RectTransform)button.transform).rect.size}";
        }
        Debug.Log("[IslandTitle] "+status);
        System.IO.File.AppendAllText(".aibridge/tmp/IslandTest.log",status+"\n");
    }

    [MenuItem(Menu + "Landscape")]
    private static void Landscape()
    {
        var scene=UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        if (scene.path!="Assets/Launcher.unity" || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Expected a saved Launcher");
        var screens=Resources.FindObjectsOfTypeAll<UnityGameFramework.Extension.ScreenComponent>();
        foreach (var component in screens)
        {
            if(component.gameObject.scene!=scene)continue;
            var screen=new SerializedObject(component);
            screen.FindProperty("m_DefaultStandardWidth").intValue=1920;
            screen.FindProperty("m_DefaultStandardHeight").intValue=1080;
            screen.ApplyModifiedProperties();
            var scaler=component.UIRootCanvasScaler;
            Undo.RecordObject(scaler,"Use landscape resolution");
            scaler.referenceResolution=new Vector2(1920,1080);
            scaler.matchWidthOrHeight=1f;
            EditorUtility.SetDirty(scaler);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("Save failed");
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft=true;
            PlayerSettings.allowedAutorotateToLandscapeRight=true;
            PlayerSettings.allowedAutorotateToPortrait=false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
            PlayerSettings.defaultScreenWidth=1920;
            PlayerSettings.defaultScreenHeight=1080;
            AssetDatabase.SaveAssets();
            Debug.Log($"[IslandTitleSetup] {PlayerSettings.defaultInterfaceOrientation} {scaler.referenceResolution}, " +
                $"portrait={PlayerSettings.allowedAutorotateToPortrait}/{PlayerSettings.allowedAutorotateToPortraitUpsideDown} landscape={PlayerSettings.allowedAutorotateToLandscapeLeft}/{PlayerSettings.allowedAutorotateToLandscapeRight}");
            return;
        }
        throw new InvalidOperationException("ScreenComponent missing");
    }

    [MenuItem(Menu + "Create")]
    private static void Create()
    {
        AssetDatabase.ImportAsset(Art, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(Art);
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.filterMode = FilterMode.Bilinear;
        importer.SaveAndReimport();
        var art = AssetDatabase.LoadAssetAtPath<Texture2D>(Art);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Font);
        if (art == null || font == null) throw new InvalidOperationException("Missing landing art or title font");
        const string Ink = "Assets/Res/Material/UI/IslandTitle.mat";
        var ink = AssetDatabase.LoadAssetAtPath<Material>(Ink);
        if (ink == null)
        {
            ink = new Material(font.material) {name = "IslandTitle"};
            ink.SetColor("_FaceColor",Color.white);
            ink.SetFloat("_OutlineWidth", 0);
            ink.SetFloat("_FaceDilate", .1f);
            AssetDatabase.CreateAsset(ink,Ink);
        }
        var root=PrefabUtility.LoadPrefabContents(Form);
        try
        {
            if (root.name != "UILogin" || !root.TryGetComponent<MonoUIFormLogin>(out _))
                throw new InvalidOperationException("Unexpected target prefab");
            for (int i=root.transform.childCount-1;i>=0;i--)
                UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            var frame = (RectTransform)root.transform;
            frame.anchorMin = Vector2.zero;
            frame.anchorMax = Vector2.one;
            frame.anchoredPosition=frame.sizeDelta=Vector2.zero;
            var surface = Child(root.transform, "Enter_ExButton", Vector2.zero, Vector2.one, Vector2.zero);
            var backdrop = Child(surface, "Landscape", Vector2.zero, Vector2.one, Vector2.zero);
            var image = backdrop.gameObject.AddComponent<RawImage>();
            image.texture = art;
            image.raycastTarget = true;
            var fit=backdrop.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio=(float)art.width/art.height;
            var button=surface.gameObject.AddComponent<Game.ExButton>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation {mode = Navigation.Mode.None};
            var heading=Text(surface,"Title_TextMeshProUGUI","海岛生存",.725f,146,930,210,font,new Color32(25,55,53,255));
            heading.fontSharedMaterial=ink;
            heading.characterSpacing=8;
            var hint=Text(surface,"Hint_TextMeshProUGUI","点击屏幕进入",.148f,37,760,72,font,new Color32(255,242,194,255));
            hint.fontSharedMaterial=ink;
            hint.characterSpacing=12;
            var result = PrefabUtility.SaveAsPrefabAsset(root,Form);
            if (result==null) throw new InvalidOperationException("Save failed");
            Debug.Log($"[IslandTitleSetup] saved {Form}, art={art.width}x{art.height}");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    private static RectTransform Child(Transform parent,string key,Vector2 min,Vector2 max,Vector2 size)
    {
        var t=(RectTransform)new GameObject(key,typeof(RectTransform)).transform;
        t.gameObject.layer=parent.gameObject.layer;
        t.SetParent(parent,false);
        t.anchorMin=min; t.anchorMax=max;
        t.pivot=new Vector2(.5f,.5f);
        t.anchoredPosition=Vector2.zero;
        t.sizeDelta=size;
        return t;
    }
    private static TextMeshProUGUI Text(Transform parent,string key,string content,float y,float size,float w,float h,TMP_FontAsset font, Color color)
    {
        var p = new Vector2(.5f,y);
        var t=Child(parent,key,p,p,new Vector2(w,h));
        var label=t.gameObject.AddComponent<TextMeshProUGUI>();
        label.font=font;
        label.text=content;
        label.color=color;
        label.alignment=TextAlignmentOptions.Center;
        label.fontSize=size;
        label.textWrappingMode=TextWrappingModes.NoWrap;
        label.raycastTarget=false;
        return label;
    }
}
