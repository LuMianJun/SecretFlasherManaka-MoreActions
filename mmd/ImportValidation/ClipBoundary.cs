namespace UnityEngine
{
    public sealed class AnimationClip { public float length; }
    public sealed class AssetBundle
    {
        public static AssetBundle LoadFromFile(string path)=>throw new NotSupportedException("Clip contents require Unity.");
        public string[] GetAllAssetNames()=>[];
        public T LoadAsset<T>(string path) where T:class=>null;
        public void Unload(bool all){}
    }
}
