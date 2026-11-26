using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
    public sealed class StoryAtmosphere:MonoBehaviour {
        RectTransform[] stars;RawImage[] images;Vector2[] origins;
        public void Build(Transform parent){stars=new RectTransform[12];images=new RawImage[12];origins=new Vector2[12];for(int i=0;i<stars.Length;i++){var p=new Vector2(-650+(i*127)%1320,-335+(i*193)%700);float size=16+i%3*8;images[i]=StoryArt.Image("ui-sparkle",parent,p,new Vector2(size,size));stars[i]=images[i].rectTransform;origins[i]=p;}}
        void Update(){if(stars==null)return;float t=Time.unscaledTime;for(int i=0;i<stars.Length;i++){bool reduced=GameSettings.Data!=null&&GameSettings.Data.reduceMotion;stars[i].anchoredPosition=origins[i]+new Vector2(Mathf.Sin(t*.24f+i)*8,reduced?0:Mathf.Sin(t*.45f+i)*16);float a=reduced?.15f:.13f+Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*.8f+i*1.9f)),4)*.6f;images[i].color=new Color(1,1,1,a);}}
    }
}
