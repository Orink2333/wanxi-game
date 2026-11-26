using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.Game {
    // A segmented paper surface bends toward the binding as the cover opens.
    public sealed class NotebookLeaf:MaskableGraphic {
        Texture image;float progress;
        public override Texture mainTexture=>image??Texture2D.whiteTexture;
        public void SetPaper(Texture texture,float value){image=texture;progress=Mathf.Clamp01(value);SetVerticesDirty();SetMaterialDirty();}
        protected override void OnPopulateMesh(VertexHelper vh){
            vh.Clear();const int columns=64;
            for(int i=0;i<=columns;i++){
                float u=i/(float)columns;
                float angle=progress*Mathf.PI*.5f;
                float bend=angle+Mathf.Sin(progress*Mathf.PI)*u*u*.28f;
                float z=1160*u*Mathf.Sin(bend)*.30f;
                float perspective=1200/(1200+z);
                float x=-1160*.5f+1160*u*Mathf.Cos(bend)*perspective;
                float curl=Mathf.Sin(u*Mathf.PI)*Mathf.Sin(progress*Mathf.PI)*28;
                float shade=1-.15f*Mathf.Sin(progress*Mathf.PI)*u;
                var tint=new Color(.96f*shade,.90f*shade,.90f*shade,1);
                for(int edge=0;edge<2;edge++){
                    float y=(edge==0?-354:354)*perspective+curl;
                    vh.AddVert(new Vector3(x,y,0),tint,new Vector2(.17f+u*.63f,edge==0?.14f:.88f));
                }
                if(i>0){int a=(i-1)*2,b=i*2;vh.AddTriangle(a,a+1,b);vh.AddTriangle(b,a+1,b+1);}
            }
        }
    }
}
