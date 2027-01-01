using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Cysharp.Threading.Tasks;
using ET;
using ET.Client;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public static class TidalPlayProbe
{
    const string Output = ".aibridge/tmp/TidalResult.txt";
    const string Commands = ".aibridge/tmp/TidalCommand.txt";
    static Mouse mouse;
    static Keyboard keyboard;
    static Vector2 last;

    static TidalMapView Get()
    {
        var manager=FiberManager.Instance;
        var fiber=(Fiber)typeof(FiberManager).GetMethod("Get", BindingFlags.NonPublic|BindingFlags.Instance)
            .Invoke(manager, new object[]{ConstFiberId.Main});
        return fiber.Root.GetComponent<TidalMapComponent>().View;
    }

    static void Report(string s) => File.AppendAllText(Output,s+"\n");
    [MenuItem("ET/GenAtom/Tidal Isles/Probe")]
    public static void Run() => CommandsAsync().Forget();

    static async UniTask CommandsAsync()
    {
        try
        {
            File.WriteAllText(Output,"Start\n");
            foreach(var cmd in File.ReadAllLines(Commands))
            {
                string[] p=cmd.Split(' ');
                if(p[0]=="sizes"||p[0]=="size")
                {
                    var ty=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                    var win=Resources.FindObjectsOfTypeAll(ty)[0] as EditorWindow;
                    var sel = ty.GetProperty("selectedSizeIndex", BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);
                    Report("selected="+sel.GetValue(win));
                    if(p.Length>1){sel.SetValue(win,int.Parse(p[1]));win.Repaint();continue;}
                    var sizesTy = ty.Assembly.GetType("UnityEditor.GameViewSizes");
                    var single=typeof(ScriptableSingleton<>).MakeGenericType(sizesTy).GetProperty("instance").GetValue(null);
                    var group=sizesTy.GetProperty("currentGroup", BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(single);
                    var texts=(string[])group.GetType().GetMethod("GetDisplayTexts").Invoke(group,null);
                    for(int i=0;i<texts.Length;i++)Report(i+"="+texts[i]);
                    continue;
                }
                TidalMapView view=Get();
                TidalControls ui=view.Controls;
                switch(p[0])
                {
                    case "state":
                        Report($"seed={view.World?.Seed} count={view.World?.Items.Count} loading={view.Loading} t={view.Time:F3} camera={view.X:F2},{view.Y:F2} zoom={view.Zoom:F3} paused={ui.Paused} hidden={ui.Hidden} eco={ui.Ecology} zone={ui.Zone} filter={ui.Filter} match={ui.Matches.Count} n={ui.Occurrence} selected={ui.Chosen} hovered={ui.Hovered} dialog={ui.Dialog} seedText={ui.SeedText} visible={view.Visible.Count} ground={view.Ground.Quads} motion={view.Motion.Quads} draw={view.DrawCount} rebuilds={view.RebuildCount} time={view.LastDrawMs:F3}ms pages={view.Layers.Sum(l=>l.Pages)} size={Screen.width}x{Screen.height} labels={ui.LabelCount} drawCalls={UnityStats.drawCalls}");
                        break;
                    case "key":
                        if(keyboard==null||!keyboard.added)keyboard=InputSystem.AddDevice<Keyboard>();
                        keyboard.MakeCurrent();
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState((Key)Enum.Parse(typeof(Key),p[1])));
                        await UniTask.DelayFrame(2);
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                        await UniTask.DelayFrame(2);
                        break;
                    case "click":
                        var button=ui.Buttons.Last(b=>b.Action.ToString()==p[1]&&(p.Length==2||b.Index==int.Parse(p[2])));
                        var pos=button.Rect.center * view.UiScale;
                        await Pointer(pos,false);
                        await Pointer(pos,true);
                        await Pointer(pos,false);
                        break;
                    case "item":
                        var item=view.Visible.Select(i=>view.World.Items[i]).Where(o=>o.Kind.ToString()==p[1])
                            .OrderBy(o=>Math.Abs(o.X-view.X)+Math.Abs(o.Y-view.Y)).First();
                        float scale=view.Zoom*view.ArtScale;
                        float y=(float)item.Y - (float)item.Size * view.Config.Species[(int)item.Kind].Height*.55f;
                        float x=(float)item.X+(item.Kind==TidalKind.Palm?-42*item.Flip*(float)item.Size:0);
                        Vector2 where = new Vector2(view.Width*.5f+(x-view.X)*scale,view.Height*.5f+(y-view.Y)*scale);
                        Report($"item={item.Kind} pos={where}");
                        await Pointer(where,false);
                        await Pointer(where,true);
                        await Pointer(where,false);
                        break;
                    case "drag":
                        Vector2 start=new Vector2(view.Width*.5f,view.Height*.5f);
                        await Pointer(start,false);
                        await Pointer(start,true);
                        for(int i=1;i<=6;i++)await Pointer(start+new Vector2(int.Parse(p[1]),int.Parse(p[2]))*i/6,true);
                        await Pointer(start+new Vector2(int.Parse(p[1]),int.Parse(p[2])),false);
                        break;
                    case "wheel":
                        await Pointer(new Vector2(view.Width*.35f,view.Height*.55f),false,int.Parse(p[1]));
                        break;
                    case "move":await Pointer(new Vector2(int.Parse(p[1]),int.Parse(p[2])),false);break;
                    case "wait":await UniTask.DelayFrame(int.Parse(p[1]));break;
                    case "ready":
                        for(int i=0;i<1200 && view.Loading;i++)await UniTask.DelayFrame(1);
                        if(view.Loading||view.Failure!=null)throw new Exception("generation not ready");
                        break;
                    case "perf":
                        var vals = new List<double>();
                        int before=view.DrawCount, prior=before, rebuilds=view.RebuildCount;
                        double t=Time.realtimeSinceStartupAsDouble;
                        int count=int.Parse(p[1]);
                        for(int i=0;i<count;i++)
                        {
                            await UniTask.DelayFrame(1);
                            if(view.DrawCount!=prior){vals.Add(view.LastDrawMs);prior=view.DrawCount;}
                        }
                        vals.Sort();
                        Report($"frames={count} seconds={Time.realtimeSinceStartupAsDouble-t:F3} draws={view.DrawCount-before} rebuilds={view.RebuildCount-rebuilds} median={(vals.Count==0?0:vals[vals.Count/2]):F3}ms p95={(vals.Count==0?0:vals[(int)(vals.Count*.95)]):F3}ms");
                        break;
                    case "release":
                        if(mouse!=null && mouse.added)InputSystem.RemoveDevice(mouse);
                        if(keyboard!=null && keyboard.added)InputSystem.RemoveDevice(keyboard);
                        mouse=null; keyboard=null; break;
                }
            }
            Report("DONE");
        }
        catch(Exception e){ Report("FAIL "+e); }
    }
    static async UniTask Pointer(Vector2 screen, bool down, int wheel=0)
    {
        if(mouse==null||!mouse.added)mouse=InputSystem.AddDevice<Mouse>();
        mouse.MakeCurrent();
        Vector2 p=new Vector2(screen.x,Screen.height-screen.y);
        var state=new MouseState{position=p,delta=p-last,scroll=new Vector2(0,wheel)}.WithButton(MouseButton.Left,down);
        last=p;
        InputSystem.QueueStateEvent(mouse,state);
        await UniTask.DelayFrame(2);
    }
}
