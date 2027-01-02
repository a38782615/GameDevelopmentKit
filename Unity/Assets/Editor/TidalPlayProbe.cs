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
    static Gamepad pad;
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
                    case "nightlife":
                        var wildlife = view.Lights.Wildlife;
                        var player = view.Player;
                        Report($"plants={player.Site.FireflyPlants.Count} jellySites={player.Site.Jellies.Count} " +
                            $"activity={player.Climate.FireflyActivity():F3} flies={wildlife.Flies.Count} jellies={wildlife.Jellies.Count} " +
                            $"glowMeshes={wildlife.MeshUpdates} torches={player.Quantity(IslandSurvivor.TorchId)} " +
                            $"fuel={(player.Durability.TryGetValue(IslandSurvivor.TorchId, out float fuel) ? fuel : 0):F2} " +
                            $"stowed={player.StowedHand} fiber={player.Quantity("fiber")} stage={view.Studio.Animal} " +
                            $"frozen={view.Studio.Frozen} timeline={view.Studio.Clock:F3}");
                        if (wildlife.Flies.Count > 0) Report($"fly={wildlife.Flies[0].Position} glow={wildlife.Flies[0].Intensity:F2}");
                        if (wildlife.Jellies.Count > 0) Report($"jelly={wildlife.Jellies[0]}");
                        break;
                    case "lights":
                        var survivor = view.Player;
                        var lights = view.Lights;
                        var mask = lights.Mask;
                        Report($"sun={survivor.Climate.Daylight():F3} hand={survivor.Worn.Hand} sources={lights.Sources} black={lights.Blackout} " +
                            $"overlay={view.Lighting.Quads} mask={mask?.width}x{mask?.height} lightMeshes={lights.MeshUpdates} fires={survivor.Site.Fires.Count} " +
                            $"kits={survivor.Quantity(IslandSite.FireId)} nearFire={view.Controller.NearFire} " +
                            $"firelit={survivor.Site.Firelit(survivor.Position)} wood={survivor.Quantity("wood")} twigs={survivor.Quantity("twig")}");
                        foreach (var pair in survivor.Site.Fires)
                            Report($"cell={pair.Key} at={IslandCollision.Center(pair.Key)} lit={pair.Value.Burning} " +
                                $"radius={pair.Value.Radius():F2} fuel={pair.Value.Fuel:F2}");
                        break;
                    case "climate":
                        IslandClimate climate = view.Player.Climate;
                        Report($"day={climate.Day} year={climate.Year} season={climate.Season.Id} seasonDay={climate.SeasonDay} " +
                            $"phase={climate.Phase} clock={climate.ClockText()} seconds={climate.Seconds:F3} speed={climate.Speed} " +
                            $"temperature={climate.Temperature:F2} mode={climate.Mode} active={climate.Precipitating} snowing={climate.Snowing} " +
                            $"intensity={climate.Intensity:F3} moisture={climate.Moisture:F3} cloud={climate.Clouds:F3} snow={climate.Snow:F3} wet={climate.Wetness:F3} " +
                            $"rain={view.Atmosphere.RainCount} flakes={view.Atmosphere.SnowCount} roofs={view.Atmosphere.RoofCount} showers={climate.Showers} weatherQuads={view.Weather.Quads}");
                        break;
                    case "actor":
                        IslandSurvivor actor = view.Player;
                        IslandSite site = actor.Site;
                        IslandController controls = view.Controller;
                        int gate = site.Pieces.Find(k => site.Blocks[k].Door());
                        string entry = gate > 0 ? $"{site.Blocks[gate]}@{IslandCollision.Center(gate)}" : "none";
                        Report($"pos={actor.Position} age={actor.Age:F2} hp={actor.Health:F1} hunger={actor.Hunger:F1} sanity={actor.Sanity:F1} " +
                            $"survival={actor.Survival} pose={actor.Pose} moving={actor.Moving} clear={actor.Clear(actor.Position, actor.Position)} " +
                            $"building={controls.Building} preview={controls.Preview} invalid={controls.Plan.Invalid.Count} reason={controls.Plan.Error} " +
                            $"rooms={site.Rooms} floor={site.Floor.Count} small={site.SmallRoom} pieces={site.Pieces.Count} in={controls.Inside} " +
                            $"gate={entry} near={controls.NearDoor} bricks={actor.Quantity(IslandSite.BrickId)} doors={actor.Quantity(IslandSite.DoorId)} " +
                            $"bg={view.Motion.Quads} actor={view.Actor.Quads} fg={view.Foreground.Quads} stick={view.Joystick.Quads} " +
                            $"notice={ui.Notice} next={site.Route.Cursor}/{site.Route.Points.Count} nodes={site.Route.Nodes.Count}");
                        break;
                    case "tap":
                    case "stroke":
                        float z = view.Zoom * view.ArtScale;
                        Vector2 MapPoint(int a) => new Vector2(view.Width/2f + (int.Parse(p[a])-view.X)*z,
                            view.Height/2f + (int.Parse(p[a+1])-view.Y)*z);
                        Vector2 one = MapPoint(1);
                        Vector2 two = p[0]=="stroke" ? MapPoint(3) : one;
                        await Pointer(one,false);
                        await Pointer(one,true);
                        if(one!=two)
                            for(int n=1;n<=6;n++) await Pointer(Vector2.Lerp(one,two,n/6f), true);
                        await Pointer(two,false);
                        break;
                    case "stick":
                        Vector2 stick = ui.Buttons.Last(b=>b.Action==TidalAction.Stick).Rect.center*view.UiScale;
                        Vector2 to = stick + new Vector2(int.Parse(p[1]),int.Parse(p[2]))*view.UiScale;
                        await Pointer(stick,false);
                        await Pointer(stick,true);
                        await Pointer(to,true);
                        await UniTask.DelayFrame(int.Parse(p[3]));
                        await Pointer(to,false);
                        break;
                    case "pad":
                        if(pad==null || !pad.added) pad=InputSystem.AddDevice<Gamepad>();
                        pad.MakeCurrent();
                        var axes = new GamepadState { leftStick = new Vector2(int.Parse(p[1]),int.Parse(p[2])) };
                        if (p.Length>4) axes=axes.WithButton((GamepadButton)Enum.Parse(typeof(GamepadButton),p[4]));
                        InputSystem.QueueStateEvent(pad,axes);
                        await UniTask.DelayFrame(int.Parse(p[3]));
                        InputSystem.QueueStateEvent(pad,new GamepadState());
                        await UniTask.DelayFrame(2);
                        break;
                    case "state":
                        Report($"seed={view.World?.Seed} count={view.World?.Items.Count} loading={view.Loading} t={view.Time:F3} camera={view.X:F2},{view.Y:F2} zoom={view.Zoom:F3} paused={ui.Paused} hidden={ui.Hidden} eco={ui.Ecology} zone={ui.Zone} filter={ui.Filter} match={ui.Matches.Count} n={ui.Occurrence} selected={ui.Chosen} hovered={ui.Hovered} dialog={ui.Dialog} seedText={ui.SeedText} visible={view.Visible.Count} ground={view.Ground.Quads} motion={view.Motion.Quads} draw={view.DrawCount} rebuilds={view.RebuildCount} time={view.LastDrawMs:F3}ms pages={view.Layers.Sum(l=>l.Pages)} size={Screen.width}x{Screen.height} labels={ui.LabelCount} drawCalls={UnityStats.drawCalls}");
                        break;
                    case "key":
                        if(keyboard==null||!keyboard.added)keyboard=InputSystem.AddDevice<Keyboard>();
                        keyboard.MakeCurrent();
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState((Key)Enum.Parse(typeof(Key),p[1])));
                        await UniTask.DelayFrame(p.Length>2 ? int.Parse(p[2]) : 2);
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
                        if(pad!=null && pad.added)InputSystem.RemoveDevice(pad);
                        mouse=null; keyboard=null; pad=null; break;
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
