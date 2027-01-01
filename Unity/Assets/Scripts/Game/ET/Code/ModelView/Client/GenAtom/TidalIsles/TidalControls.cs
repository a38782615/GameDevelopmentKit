using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ET.Client
{
    [EnableClass]
    public sealed class TidalControls
    {
        public bool Paused;
        public bool Hidden;
        public bool Ecology;
        public bool ExpandLegend;
        public int Zone = -1;
        public int Filter = -1;
        public int Occurrence;
        public int Chosen = -1;
        public int Hovered = -1;
        public int HoverZone = -1;
        public int HoverButton = -1;
        public TidalAction Dialog;
        public string SeedText;
        public bool ReplaceSeed;
        public bool Dragging;
        public bool Pressed;
        public int PressButton = -1;
        public float Pinch;
        public Vector2 Pointer;
        public Vector2 Start;
        public Vector2 Last;
        public Vector3 BeforeOverview;
        public Rect MapRect;
        public Rect Portrait;
        public string Notice;
        public float NoticeUntil;
        public bool Saving;
        public readonly List<TidalHotspot> Buttons = new List<TidalHotspot>();
        public readonly List<int> Matches = new List<int>();
        public readonly List<TextMeshProUGUI> Labels = new List<TextMeshProUGUI>();
        public int LabelCount;
        public TextMeshProUGUI Tooltip;
        public int TooltipItem = -1;
        public int TooltipZone = -1;
        #if UNITY_EDITOR
        public UnityEditor.EditorWindow Maximized;
        #endif
    }
}
