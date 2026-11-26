using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using System.Xml.Linq;
using System.Globalization;
using Axure.Platform;
using Axure.Platform.Win32;
using Axure.DocumentAPI;
using Axure.Axvg;
using G=Axure.Axvg.Graphics;

class BuildAxure {
 static string Base=Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
 static Assembly Model;
 static bool Blue;
 static string OutputRoot;
 static BindingFlags All=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 static void Main(string[] args){
  AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{var p=Path.Combine(@"D:\",new AssemblyName(e.Name).Name+".dll");return File.Exists(p)?Assembly.LoadFrom(p):null;};
  try{Run(args);}catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}
 }
 static object Native(object o){for(Type t=o.GetType();t!=null;t=t.BaseType)foreach(var f in t.GetFields(All|BindingFlags.DeclaredOnly))if(f.FieldType.Name=="kh")return f.GetValue(o);throw new Exception("No native model");}
 static object Service(RPDocument d){return d.GetType().GetFields(All).First(f=>f.FieldType.Name=="acg").GetValue(d);}
 static void Commit(RPDocument d,object page){var s=Service(d);s.GetType().GetMethods(All).First(m=>m.ReturnType==typeof(void)&&m.GetParameters().Length==1&&m.GetParameters()[0].ParameterType.Name=="q8").Invoke(s,new[]{page});}
 static void Run(string[] args){
  Blue=args.Contains("blue");
  OutputRoot=Blue?Path.Combine(Base,"交付","统一蓝色版"):Path.Combine(Base,"交付");
  Directory.SetCurrentDirectory(@"D:\");
  AxPlatform.RegisterPlatformInformation(new W32PlatformInformation());Axure.Platform.Win32.Direct2d.Dx.Init();AxPlatform.RegisterPlatformServiceProvider(new WxPlatformServices());
  AxPlatform.ApplicationFiles=AxPlatform.Services.ApplicationFiles;
  AxPlatform.ApplicationFiles.GetType().GetMethod("Initialize",All).Invoke(AxPlatform.ApplicationFiles,new object[0]);
  Model=Assembly.LoadFrom(@"D:\Model.dll");var platform=Assembly.LoadFrom(@"D:\Platform.dll");
  object factory=Activator.CreateInstance(Model.GetType("abd"),true);
  platform.GetType("lj").GetMethods(BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).First(m=>m.GetParameters().Length==1&&m.GetParameters()[0].ParameterType.Name=="wy").Invoke(null,new[]{factory});
  string[] inputs={"晚熙九幕脑图.drawio","晚熙玩法流程图.drawio"};
  if(args.Length>0&&args[0]=="test")inputs=new[]{"晚熙九幕脑图.drawio"};
  foreach(var input in inputs)Build(input,args.Length>0&&args[0]=="test");
 }
 static void Build(string input,bool test){
  string source=Path.Combine(Base,"来源文件",input);
  var diagrams=XDocument.Load(source).Root.Elements("diagram").ToList();if(test)diagrams=diagrams.Take(1).ToList();
  string basename=input.Contains("脑图")?"晚熙九幕脑图":"晚熙玩法流程图";
  string output=Path.Combine(OutputRoot,basename+".rp");Directory.CreateDirectory(Path.GetDirectoryName(output));
  RPDocument doc=RPDocument.Load(@"C:\Users\Administrator\Documents\资产图.rp");
  var firstNode=doc.Sitemap.RootNodes.First();var firstPage=(RPPage)doc.LoadPackage((Axure.Document.RPPackageHandle)firstNode.NodeValue);
  var nativeDoc=Native(doc);var sm=Native(doc.Sitemap);var parent=sm.GetType().GetMethods(All).First(m=>m.ReturnType.Name=="r1"&&m.GetParameters().Length==0).Invoke(sm,null);
  var cache=Native(firstPage).GetType().GetProperty("CacheService").GetValue(Native(firstPage),null);
  var createMeta=nativeDoc.GetType().GetMethods(All).First(m=>m.ReturnType.Name=="gk"&&m.GetParameters().Length==3&&m.GetParameters()[0].ParameterType==typeof(Guid)&&m.GetParameters()[1].ParameterType==typeof(string)&&m.GetParameters()[2].ParameterType==typeof(string));
  var pageCtor=typeof(RPPage).GetConstructors(All).First();
  var nodeCtor=Model.GetType("ox").GetConstructors(All).First(c=>c.GetParameters().Length==3&&c.GetParameters()[2].ParameterType==typeof(int));
  int n=0;
  foreach(var d in diagrams){
   string id=(string)d.Attribute("id"),name=(string)d.Attribute("name");
   RPPage p;
   if(n==0){p=firstPage;var meta=Native(p.PackageInfo);meta.GetType().GetProperty("PackageName").SetValue(meta,name,null);}
   else{
    var pageModel=Activator.CreateInstance(Model.GetType("ym"),new[]{nativeDoc,cache});
    p=(RPPage)pageCtor.Invoke(new[]{pageModel,doc});
    createMeta.Invoke(nativeDoc,new object[]{p.PackageHandle.Value,"Axure:Page",name});
    var newNode=nodeCtor.Invoke(new object[]{nativeDoc,parent,n});sm.GetType().GetMethod("pg").Invoke(sm,new object[]{newNode,p.PackageHandle.Value});
   }
   object nativeDiagram=Native(p.Diagram);var collection=nativeDiagram.GetType().GetProperty("DiagramObjects").GetValue(nativeDiagram,null);collection.GetType().GetMethod("Clear").Invoke(collection,null);
   G.Root root=ReadSvg(Path.Combine(Base,"来源文件","预览图片",id+".svg"));
   typeof(IntermediateFormat).GetMethods().First(m=>m.Name=="Convert"&&m.GetParameters()[0].ParameterType==typeof(G.Root)).Invoke(null,new object[]{root,nativeDiagram,new IntermediateFormatConverterOptions()});
   nativeDiagram.GetType().GetProperty("Magnification").SetValue(nativeDiagram,.5,null);
   Commit(doc,Native(p));Console.WriteLine("BUILT "+name+" : "+root.Scene.Items.Length+" native objects");n++;
  }
  Commit(doc,nativeDoc);RPDocument.Save(doc,output);doc.Dispose();
  RPDocument proof=RPDocument.Load(output);var nodes=proof.Sitemap.RootNodes.ToList();if(nodes.Count!=diagrams.Count)throw new Exception("Page count mismatch");
  string shots=Path.Combine(OutputRoot,"Axure导出截图",basename);Directory.CreateDirectory(shots);
  List<string> report=new List<string>();
  foreach(var node in nodes){var page=(RPPage)proof.LoadPackage((Axure.Document.RPPackageHandle)node.NodeValue);string file=Path.Combine(shots,page.PackageName+".png");page.Diagram.RenderScreenshot(file,RPImageFormat.Png,false,false);int count=page.Diagram.Widgets.Count();int texts=page.Diagram.Widgets.OfType<Axure.DocumentAPI.Widgets.RPTextWidget>().Count();report.Add(page.PackageName+" | 元件 "+count+" | 文本元件 "+texts);Console.WriteLine("VERIFIED AND RENDERED "+page.PackageName+" : "+count+" objects");}
  File.WriteAllLines(Path.Combine(shots,"页面检查.txt"),report.ToArray(),System.Text.Encoding.UTF8);proof.Dispose();
 }
 static double Num(XElement e,string key,double fallback=0){double v;return double.TryParse((string)e.Attribute(key),NumberStyles.Any,CultureInfo.InvariantCulture,out v)?v:fallback;}
 static string Attr(XElement e,string key,string fallback){return (string)e.Attribute(key)??fallback;}
 static G.Color Color(string s){if(s.StartsWith("#")&&s.Length==7)return new G.Color{R=Convert.ToInt32(s.Substring(1,2),16)/255.0,G=Convert.ToInt32(s.Substring(3,2),16)/255.0,B=Convert.ToInt32(s.Substring(5,2),16)/255.0,A=1};return new G.Color{A=1};}
 static G.Fill[] Fills(string c){return c=="none"?new G.Fill[0]:new G.Fill[]{new G.SolidFill{Type=G.FillType.Solid,Enabled=true,Color=Color(c)}};}
 static void Common(G.Shape s,string name){s.Id=Guid.NewGuid().ToString("N");s.Name=name;s.ItemType=G.SceneItemType.Shape;s.Visible=true;s.Opacity=1;s.StrokePattern=new double[0];s.BackgroundFills=new G.Fill[0];s.Strokes=new G.Stroke[0];s.Effects=new G.Effect[0];s.TextShadows=new G.Shadow[0];s.TextPadding=new double[]{0,0,0,0};s.TextAlignment=G.VerticalAlignment.Top;}
 static G.Rect R(double x,double y,double w,double h){return new G.Rect{Location=new G.Point(x,y),Size=new G.Size(w,h)};}
 static G.Root ReadSvg(string file){
  var svg=XDocument.Load(file).Root;double width=Num(svg,"width"),height=Num(svg,"height");var items=new List<G.SceneItem>();int count=0;
  foreach(var e in svg.Elements()){
   string tag=e.Name.LocalName;count++;
   if(Blue){
    string originalStroke=Attr(e,"stroke","none");
    if(tag=="rect") e.SetAttributeValue("fill",originalStroke=="none"?"#FFFFFF":"#DAE8FC");
    else if(tag=="polygon"&&Attr(e,"fill","none")!="none")e.SetAttributeValue("fill",originalStroke=="none"?"#6C8EBF":"#DAE8FC");
    else if(tag=="text")e.SetAttributeValue("fill","#1F3D63");
    if(originalStroke!="none")e.SetAttributeValue("stroke","#6C8EBF");
   }
   if(tag=="rect"){
    double w=Attr(e,"width","")=="100%"?width:Num(e,"width"),h=Attr(e,"height","")=="100%"?height:Num(e,"height");
    var s=new G.RectShape();Common(s,"图框 "+count);s.Type=G.ShapeType.Rect;s.Rect=R(Num(e,"x"),Num(e,"y"),w,h);double corner=Num(e,"rx");s.Corners=new[]{corner,corner,corner,corner};s.BackgroundFills=Fills(Attr(e,"fill","none"));string stroke=Attr(e,"stroke","none");if(stroke!="none"){s.StrokeThickness=Num(e,"stroke-width",1);s.Strokes=new[]{new G.Stroke{Fill=Fills(stroke)[0],Alignment=G.StrokeAlignment.Center}};}items.Add(s);
   }else if(tag=="polyline"||tag=="polygon"){
    var pts=Attr(e,"points","").Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).Select(p=>p.Split(',')).Select(p=>new G.Point(double.Parse(p[0],CultureInfo.InvariantCulture),double.Parse(p[1],CultureInfo.InvariantCulture))).ToArray();
    double x=pts.Min(p=>p.X),y=pts.Min(p=>p.Y),w=Math.Max(.01,pts.Max(p=>p.X)-x),h=Math.Max(.01,pts.Max(p=>p.Y)-y);
    var s=new G.PathShape();Common(s,(tag=="polygon"?"判断节点或箭头 ":"连接线 ")+count);s.Type=G.ShapeType.Path;s.Rect=R(x,y,w,h);s.Paths=new[]{new G.Path{Closed=tag=="polygon",Data=pts.Select((p,i)=>(G.PathData)new G.LineData{Type=i==0?G.PathDataType.Start:G.PathDataType.Line,To=new G.Point((p.X-x)/w,(p.Y-y)/h)}).ToArray()}};
    s.BackgroundFills=Fills(Attr(e,"fill","none"));string stroke=Attr(e,"stroke","none");if(stroke!="none"){s.StrokeThickness=Num(e,"stroke-width",1);s.Strokes=new[]{new G.Stroke{Fill=Fills(stroke)[0],Alignment=G.StrokeAlignment.Center}};}if(e.Attribute("stroke-dasharray")!=null)s.StrokePattern=Attr(e,"stroke-dasharray","").Split(new[]{' ',','},StringSplitOptions.RemoveEmptyEntries).Select(p=>double.Parse(p,CultureInfo.InvariantCulture)).ToArray();items.Add(s);
   }else if(tag=="text"){
    double size=Num(e,"font-size",18),x=Num(e,"x"),y=Num(e,"y");var spans=e.Elements().Where(q=>q.Name.LocalName=="tspan").ToList();
    if(spans.Count==0)AddText(items,e.Value,x,y,size,e);else foreach(var span in spans){x=Num(span,"x",x);y+=Num(span,"dy");AddText(items,span.Value,x,y,size,e);}
   }else throw new Exception("Unsupported SVG element "+tag);
  }
  return new G.Root{Scene=new G.Scene{Items=items.ToArray()},Masters=new Dictionary<string,G.SymbolMaster>()};
 }
 static void AddText(List<G.SceneItem> items,string text,double x,double baseline,double size,XElement e){
  if(text.Length==0)return;double w=Math.Max(40,text.Sum(c=>c>255?size:size*.68)*1.2+12);string anchor=Attr(e,"text-anchor","start");if(anchor=="middle")x-=w/2;else if(anchor=="end")x-=w;
  var s=new G.RectShape();Common(s,"文字 "+text);s.Type=G.ShapeType.Rect;s.Rect=R(x,baseline-size*1.12,w,size*1.8);s.Corners=new double[]{0,0,0,0};
  s.Text=new G.AttributedString{Paragraphs=new[]{new G.Paragraph{HorizontalAlignment=anchor=="middle"?G.StringHorizontalAlignment.Center:anchor=="end"?G.StringHorizontalAlignment.Right:G.StringHorizontalAlignment.Left,Inlines=new G.Inline[]{new G.Run{Type=G.InlineType.Run,Text=text,Family="Microsoft YaHei",Size=size,Stretch=G.FontStretch.Normal,Weight=Num(e,"font-weight",400)>=600?G.FontWeight.Bold:G.FontWeight.Regular,TextColor=Color(Attr(e,"fill","#26373D"))}}}}};items.Add(s);
 }
}
