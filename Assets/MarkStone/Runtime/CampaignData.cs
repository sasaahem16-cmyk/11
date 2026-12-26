using System;
using UnityEngine;

namespace MarkStone
{
    [Serializable] public sealed class CampaignData { public MissionSpec[] missions; }
    [Serializable] public sealed class DialogueLine { public string speaker, text; }
    [Serializable] public struct PointXZ
    {
        public float x, z;
        public Vector3 At(float height = 0) => new Vector3(x, height, z);
    }
    [Serializable] public sealed class MissionSpec
    {
        public int number, guardCount; public float extent;
        public string title, biome, layout, opening, chapter, evidence, lead;
        public PointXZ spawn; public DialogueLine[] intro, outro; public ObjectiveSpec[] objectives;
    }
    [Serializable] public sealed class ObjectiveSpec
    {
        public string kind, text, item;
        public int count; public float seconds, radius, height;
        public bool hasAt; public PointXZ at;
    }
}
