using UnityEngine;
namespace Wanxi.Game {
 // Warm the desk textures and GPU passes during the opening, never on the settings click.
 public static class SettingsDeskCache {
  public static bool Ready=>Clean!=null&&Blurred!=null;
  public static Texture2D Home,Atlas,Cutout,Plate;
  public static RenderTexture Clean,Blurred;
  public static int Generations {get;private set;}
  public static void Prepare(){
   if(Ready)return;var previousTarget=RenderTexture.active;
   Home=Resources.Load<Texture2D>("HomeLayout/desk-layout");Atlas=Resources.Load<Texture2D>("SettingsBook/book-layers");Cutout=Resources.Load<Texture2D>("SettingsBook/desk-book-cutout");Plate=Resources.Load<Texture2D>("SettingsBook/desk-clean-plate");
   Clean=new RenderTexture(Home.width,Home.height,0,RenderTextureFormat.ARGB32);Clean.Create();Blurred=new RenderTexture(800,450,0,RenderTextureFormat.ARGB32);Blurred.Create();
   var scratch=RenderTexture.GetTemporary(800,450,0,RenderTextureFormat.ARGB32);var material=new Material(Shader.Find("Wanxi/BookBlur"));material.SetTexture("_CleanPlate",Plate);material.SetTexture("_Cutout",Cutout);Graphics.Blit(Home,Clean,material,0);Graphics.Blit(Clean,Blurred);
   for(int i=0;i<4;i++){material.SetVector("_Direction",new Vector4(2.5f,0,0,0));Graphics.Blit(Blurred,scratch,material,1);material.SetVector("_Direction",new Vector4(0,2.5f,0,0));Graphics.Blit(scratch,Blurred,material,1);}
   Graphics.Blit(Atlas,scratch);var warm=new Material(Shader.Find("Wanxi/DeskBookExtract"));warm.SetTexture("_Cutout",Cutout);warm.SetTexture("_Atlas",Atlas);Graphics.Blit(Home,scratch,warm);Object.Destroy(warm);Graphics.Blit(Atlas,scratch,StudioArt.Cut);RenderTexture.active=previousTarget;RenderTexture.ReleaseTemporary(scratch);Object.Destroy(material);Generations++;Application.quitting-=Release;Application.quitting+=Release;
  }
  static void Release(){foreach(var texture in new[]{Clean,Blurred})if(texture!=null){texture.Release();Object.Destroy(texture);}Clean=Blurred=null;Home=Atlas=Cutout=Plate=null;}
 }
}
