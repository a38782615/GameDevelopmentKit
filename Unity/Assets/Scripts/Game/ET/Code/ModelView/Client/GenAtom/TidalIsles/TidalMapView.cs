using System.Collections.Generic;
using System.Threading;
using TMPro;
using UnityEngine;

namespace ET.Client
{
    [EnableClass]
    public sealed class TidalMapView
    {
        public TidalConfig Config;
        public TidalWorld World;
        public CancellationToken Token;
        public bool Loading;
        public int PendingSeed = -1;
        public string Failure;
        public int Width;
        public int Height;
        public float UiScale;
        public float ArtScale;
        public float X;
        public float Y;
        public float Zoom;
        public float HalfWidth;
        public float HalfHeight;
        public float Time;
        public float Elapsed;
        public bool CameraDirty;
        public bool HudDirty;
        public bool MotionDirty;
        public readonly TidalControls Controls = new TidalControls();
        public readonly List<int> Visible = new List<int>(512);
        public readonly List<int> Waves = new List<int>(128);
        public readonly List<int> Swells = new List<int>(128);
        public readonly List<int> Glints = new List<int>(512);
        public readonly List<UnityEngine.Object> Assets = new List<UnityEngine.Object>();
        public readonly Dictionary<string, TidalSprite[]> Sprites = new Dictionary<string, TidalSprite[]>();
        public TidalSprite[][] Items;
        public RectTransform Root;
        public TMP_FontAsset Font;
        public Material TerrainMaterial;
        public Texture2D Atlas;
        public Texture2D GroundTexture;
        public Texture2D ChartTexture;
        public TidalLayer Background;
        public TidalLayer Terrain;
        public TidalLayer Ground;
        public TidalLayer Motion;
        public TidalLayer Actor;
        public TidalLayer Foreground;
        public TidalLayer Lighting;
        public readonly IslandLightMap Lights = new IslandLightMap();
        public TidalLayer Weather;
        public readonly IslandAtmosphere Atmosphere = new IslandAtmosphere();
        public TidalLayer Blueprint;
        public TidalLayer Joystick;
        public readonly IslandController Controller = new IslandController();
        public TidalLayer Props;
        public TidalLayer Stage;
        public TidalLayer Chart;
        public IslandSurvivor Player;
        public readonly IslandStudio Studio = new IslandStudio();
        public bool ActorDirty;
        public float PreviewElapsed;
        public TidalLayer Hud;
        public TidalLayer Portrait;
        public readonly List<TidalLayer> Layers = new List<TidalLayer>();
        public int DrawCount;
        public int RebuildCount;
        public double LastDrawMs;
        public double UploadMs;
    }
}
