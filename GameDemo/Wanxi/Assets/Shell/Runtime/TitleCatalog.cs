using UnityEngine;
namespace Wanxi.Game {
    // Direct dependencies let the player reuse the transparent originals in ArtLibrary.
    public sealed class TitleCatalog : ScriptableObject {
        public string[] ids;
        public Texture2D[] textures;
        public Texture2D Find(string id){
            int index=System.Array.IndexOf(ids,id);
            return index<0 ? null : textures[index];
        }
    }
}
