using System.Collections.Generic;
using UnityEngine;

namespace ET.Client
{
    [EnableClass]
    public sealed class TidalLayer
    {
        public RectTransform Root;
        public Material Material;
        public Texture Texture;
        public TidalSprite White;
        public Color32 Color;
        public float Scale;
        public float X;
        public float Y;
        public int Pages;
        public int Quads;
        public readonly List<CanvasRenderer> Renderers = new List<CanvasRenderer>();
        public readonly List<Mesh> Meshes = new List<Mesh>();
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector2> UV = new List<Vector2>();
        public readonly List<Color32> Colors = new List<Color32>();
        public readonly List<int> Indices = new List<int>();
    }
}
