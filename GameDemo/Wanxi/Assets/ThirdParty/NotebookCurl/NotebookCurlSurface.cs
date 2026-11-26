// Paper corner constraints adapted from Dandarawy/UnityBookPageCurl, Book.Calc_C_Position.
// Upstream: https://github.com/Dandarawy/UnityBookPageCurl
// This modified library is licensed under LGPL-3.0. See LICENSE and COPYING.
// Modifications 2026-11-24: single notebook leaf, clipped front/back polygons,
// captured live controls, frame-independent driving and a narrow curled fold.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace Wanxi.NotebookCurl {
 public sealed class NotebookCurlSurface:MaskableGraphic {
  public override Texture mainTexture=>front??Texture2D.whiteTexture;
  Texture front;Rect sourceUV;float progress;bool reverse;
  readonly List<Vector2> polygon=new List<Vector2>(8),scratch=new List<Vector2>(8);
  public int GeometryUpdates {get;private set;}
  public int VertexCount {get;private set;}
  public void SetPaper(Texture texture,Rect uv,float value,bool backwards){front=texture;sourceUV=uv;progress=Mathf.Clamp01(value);reverse=backwards;GeometryUpdates++;SetVerticesDirty();SetMaterialDirty();}
  // Radius constraints copied/adapted from the upstream two-page book to a single leaf.
  static Vector2 ConstrainCorner(Vector2 follow,float width,float height){
   var bottom=new Vector2(0,-height*.5f);var top=new Vector2(0,height*.5f);
   var d=follow-bottom;float angle=Mathf.Atan2(d.y,d.x);var radius=new Vector2(width*Mathf.Cos(angle),width*Mathf.Sin(angle))+bottom;
   var corner=Vector2.Distance(follow,bottom)<width?follow:radius;
   d=corner-top;angle=Mathf.Atan2(d.y,d.x);float diagonal=Mathf.Sqrt(width*width+height*height);
   radius=new Vector2(diagonal*Mathf.Cos(angle),diagonal*Mathf.Sin(angle))+top;
   if(Vector2.Distance(corner,top)>diagonal)corner=radius;return corner;
  }
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();var rect=rectTransform.rect;float w=rect.width,h=rect.height;
   if(progress<=.0001f){Full(vh,rect);VertexCount=vh.currentVertCount;return;}if(progress>=.9999f){VertexCount=0;return;}
   float t=progress;var original=new Vector2(w,-h*.5f);var follow=new Vector2(Mathf.Lerp(w,-w,t),-h*.5f+Mathf.Sin(t*Mathf.PI)*h*.31f);
   var corner=ConstrainCorner(follow,w,h);var mid=(corner+original)*.5f;var normal=(original-corner).normalized;
   ResetRect(w,h);Clip(mid,normal,false);Draw(vh,rect,mid,normal,false,false);
   ResetRect(w,h);Clip(mid,normal,true);Draw(vh,rect,mid,normal,true,true);
   // Subdivide the lifted side so the narrow roll shades and bends continuously.
   const int columns=40,rows=24;
   for(int row=0;row<rows;row++)for(int col=0;col<columns;col++){
    float x=col*w/columns,y=-h*.5f+row*h/rows;
    polygon.Clear();polygon.Add(new Vector2(x,y));polygon.Add(new Vector2(x+w/columns,y));polygon.Add(new Vector2(x+w/columns,y+h/rows));polygon.Add(new Vector2(x,y+h/rows));
    Clip(mid,normal,true);Draw(vh,rect,mid,normal,true,false);
   }
   VertexCount=vh.currentVertCount;
  }
  void ResetRect(float w,float h){polygon.Clear();polygon.Add(new Vector2(0,-h*.5f));polygon.Add(new Vector2(w,-h*.5f));polygon.Add(new Vector2(w,h*.5f));polygon.Add(new Vector2(0,h*.5f));}
  void Clip(Vector2 mid,Vector2 n,bool positive){scratch.Clear();for(int i=0;i<polygon.Count;i++){var a=polygon[i];var b=polygon[(i+1)%polygon.Count];float da=Vector2.Dot(a-mid,n)*(positive?1:-1),db=Vector2.Dot(b-mid,n)*(positive?1:-1);if(da>=0)scratch.Add(a);if((da>=0)!=(db>=0))scratch.Add(Vector2.Lerp(a,b,da/(da-db)));}polygon.Clear();polygon.AddRange(scratch);}
  void Draw(VertexHelper vh,Rect rect,Vector2 mid,Vector2 normal,bool folded,bool shadow){
   if(polygon.Count<3)return;int first=vh.currentVertCount;float w=rect.width,h=rect.height;
   foreach(var point in polygon){var p=point;float distance=Vector2.Dot(p-mid,normal);if(folded){p-=2*distance*normal;if(!shadow){float roll=Mathf.Sin(Mathf.Clamp01(distance/40)*Mathf.PI);p+=normal*(roll*8)+new Vector2(0,roll*2);}}
    if(reverse)p.x=w-p.x;p.x+=rect.xMin;
    var uv=point/new Vector2(w,h)+new Vector2(0,.5f);if(reverse)uv.x=1-uv.x;
    uv=sourceUV.min+uv*sourceUV.size;
    Color tint=color;
    if(shadow){p+=new Vector2(5,-5);tint=new Color(.20f,.17f,.19f,.075f*Mathf.Sin(progress*Mathf.PI));uv=Vector2.zero;}
    else if(folded){float shade=1-.08f*Mathf.Exp(-Mathf.Abs(distance)/18);tint=new Color(shade,shade,shade,1);}
    // Blank paper backs use the page's own quiet left margin, without reflected type.
    if(folded&&!shadow)uv=sourceUV.min+new Vector2(.05f+point.x/w*.08f,.14f+(point.y/h+.5f)*.08f)*sourceUV.size;
    vh.AddVert(p,tint,uv);
   }
   for(int i=1;i<polygon.Count-1;i++)vh.AddTriangle(first,first+i,first+i+1);
  }
  void Full(VertexHelper vh,Rect rect){int n=0;foreach(var p in new[]{new Vector2(rect.xMin,rect.yMin),new Vector2(rect.xMax,rect.yMin),new Vector2(rect.xMax,rect.yMax),new Vector2(rect.xMin,rect.yMax)}){var uv=(p-rect.min)/rect.size;vh.AddVert(p,color,sourceUV.min+uv*sourceUV.size);n++;}vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);}
 }
}
