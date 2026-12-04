using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SFM.Actions;

// Fixed base-model channel layout, verified against the original Player /
// Manustia Body.001 export. Only names/indices are included, no model assets.
public static class FixedModelFace
{
    public const int ShapeCount = 473;
    public const string FacePath = "Body.001";
    public static IReadOnlyList<(int Index,string Name)> MmdMorphs { get; } = new (int,string)[]
    {
        (425, "まばたき"),
        (426, "笑い"),
        (427, "ウィンク"),
        (428, "ウィンク右"),
        (429, "ウィンク２"),
        (430, "ｳｨﾝｸ２右"),
        (431, "なごみ"),
        (432, "はぅ"),
        (433, "びっくり"),
        (434, "じと目"),
        (435, "ｷﾘｯ"),
        (436, "はちゅ目"),
        (437, "星目"),
        (438, "はぁと"),
        (439, "瞳小"),
        (440, "瞳大"),
        (441, "恐ろしい子！"),
        (442, "ハイライト消し"),
        (443, "あ"),
        (444, "い"),
        (445, "えー"),
        (446, "う"),
        (447, "え"),
        (448, "お"),
        (449, "ワ"),
        (450, "ω"),
        (451, "ω□"),
        (452, "∧"),
        (453, "▲"),
        (454, "はんっ！"),
        (455, "にやり"),
        (456, "にっこり"),
        (457, "ぺろっ"),
        (458, "てへぺろ"),
        (459, "てへぺろ２"),
        (460, "口角上げ"),
        (461, "口角下げ"),
        (462, "口横広げ"),
        (463, "真面目"),
        (464, "困る"),
        (465, "にこり"),
        (466, "怒り"),
        (467, "上"),
        (468, "下"),
        (469, "頬染め"),
        (470, "がーん"),
        (471, "青ざめ"),
        (472, "涙"),
    };
    public static IReadOnlyList<int> NativeExpressions { get; } = ActionExpressionFile.NativeChannels
        .Select(channel => channel.Index).ToArray();
    static readonly Dictionary<int,(Mesh Mesh,bool Valid)> layouts = new();

    public static SkinnedMeshRenderer Find(GameObject target)
    {
        if(target==null)return null;
        var node=target.transform.Find(FacePath);
        var face=node==null?null:node.GetComponent<SkinnedMeshRenderer>();
        return face!=null&&Validate(face.sharedMesh)?face:null;
    }
    // Validate the declared channel slots once per loaded mesh; never discover
    // channels, inspect unrelated renderers or scan the character hierarchy.
    public static bool Validate(Mesh mesh)
    {
        if(mesh==null)return false;
        int id=mesh.GetInstanceID();
        if(layouts.TryGetValue(id,out var cached)&&cached.Mesh==mesh)return cached.Valid;
        bool valid=mesh.blendShapeCount==ShapeCount;
        if(valid)valid=mesh.GetBlendShapeName(0)=="vrc.v_aa"&&mesh.GetBlendShapeName(19)=="eye_close";
        if(valid)foreach(var entry in MmdMorphs)
            if(mesh.GetBlendShapeName(entry.Index)!=entry.Name){valid=false;break;}
        if(layouts.Count>16)
        {
            var dead=new List<int>();foreach(var pair in layouts)if(pair.Value.Mesh==null)dead.Add(pair.Key);
            foreach(int key in dead)layouts.Remove(key);
        }
        layouts[id]=(mesh,valid);
        if(!valid)Plugin.LogSource?.LogWarning("FIXED_FACE_LAYOUT_MISMATCH expected=Body.001/473; face animation disabled for this mesh");
        return valid;
    }
}
