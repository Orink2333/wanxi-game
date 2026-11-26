using System;
using System.IO;
using System.Reflection;
using System.Linq;
using Axure.Axvg;
using G=Axure.Axvg.Graphics;
using Axure.Platform;
using Axure.Platform.Win32;
using Axure.DocumentAPI;

class NativeBridge {
 static void Main(string[] args) {
  AppDomain.CurrentDomain.AssemblyResolve += (s,e) => {
   string f=Path.Combine(@"D:\",new AssemblyName(e.Name).Name+".dll");
   return File.Exists(f)?Assembly.LoadFrom(f):null;
  };
  try { Run(args); } catch(Exception ex) { Console.WriteLine(ex); Environment.ExitCode=1; }
 }
 static void Run(string[] args) {
  Directory.SetCurrentDirectory(@"D:\");
  AxPlatform.RegisterPlatformInformation(new W32PlatformInformation());
  Axure.Platform.Win32.Direct2d.Dx.Init();
  AxPlatform.RegisterPlatformServiceProvider(new WxPlatformServices());
  var files=AxPlatform.Services.ApplicationFiles;
  AxPlatform.ApplicationFiles=files;
  files.GetType().GetMethod("Initialize",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(files,new object[0]);
  var model=Assembly.LoadFrom(@"D:\Model.dll");
  var platform=Assembly.LoadFrom(@"D:\Platform.dll");
  var factory=Activator.CreateInstance(model.GetType("abd"),true);
  foreach(var m in platform.GetType("lj").GetMethods(BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)) {
   if(m.GetParameters().Length==1 && m.GetParameters()[0].ParameterType.Name=="wy") m.Invoke(null,new object[]{factory});
  }
  var doc=RPDocument.Load(@"C:\Users\Administrator\Documents\资产图.rp");
  Console.WriteLine("LOADED "+doc.PackageName);
  var node=doc.Sitemap.RootNodes.First();
  var handle=(Axure.Document.RPPackageHandle)node.NodeValue;
  var page=doc.LoadPackage(handle) as RPPage;
  if(args.Length>0 && args[0]=="probe-pages") {
   var sm=Native(doc.Sitemap);var nn=Native(node);
   var getval=sm.GetType().GetMethods().First(m=>m.ReturnType==typeof(object)&&m.GetParameters().Length==1&&m.GetParameters()[0].ParameterType.Name=="ox");
   var val=getval.Invoke(sm,new object[]{nn});Console.WriteLine("SITEMAP VALUE "+val+" "+val.GetType());
   var pn=Native(page);var serviceObj=pn.GetType().GetProperty("CacheService").GetValue(pn,null);
   var fresh=Activator.CreateInstance(pn.GetType(),new object[]{Native(doc),serviceObj});
   var wrap=(RPPage)typeof(RPPage).GetConstructors(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).First().Invoke(new object[]{fresh,doc});
   var nd=Native(doc);
   var createMeta=nd.GetType().GetMethods().First(m=>m.ReturnType.Name=="gk"&&m.GetParameters().Length==3&&m.GetParameters()[0].ParameterType==typeof(Guid)&&m.GetParameters()[1].ParameterType==typeof(string)&&m.GetParameters()[2].ParameterType==typeof(string));
   var oldmeta=Native(page.PackageInfo);var oldtype=oldmeta.GetType().GetProperty("PackageTypeName").GetValue(oldmeta,null);
   var newmeta=createMeta.Invoke(nd,new object[]{wrap.PackageHandle.Value,oldtype,"第二页测试"});
   Console.WriteLine("META "+newmeta.GetType().GetProperty("PackageName").GetValue(newmeta,null)+" type "+newmeta.GetType().GetProperty("PackageTypeName").GetValue(newmeta,null));
   var r=sm.GetType().GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).First(m=>m.ReturnType.Name=="r1"&&m.GetParameters().Length==0).Invoke(sm,null);
   var ox=model.GetType("ox");var oxCtor=ox.GetConstructors(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).First(c=>c.GetParameters().Length==3&&c.GetParameters()[2].ParameterType==typeof(int));
   var nnew=oxCtor.Invoke(new object[]{nd,r,1});
   sm.GetType().GetMethod("pg").Invoke(sm,new object[]{nnew,wrap.PackageHandle.Value});
   var serv=doc.GetType().GetFields(BindingFlags.Instance|BindingFlags.NonPublic).First(f=>f.FieldType.Name=="acg").GetValue(doc);
   var com=serv.GetType().GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).First(m=>m.ReturnType==typeof(void)&&m.GetParameters().Length==1&&m.GetParameters()[0].ParameterType.Name=="q8");
   com.Invoke(serv,new object[]{fresh});com.Invoke(serv,new object[]{nd});
   var outfile=Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),"多页测试.rp");RPDocument.Save(doc,outfile);
   var check=RPDocument.Load(outfile);Console.WriteLine("RELOADED PAGES "+check.Sitemap.RootNodes.Count());
   foreach(var sn in check.Sitemap.RootNodes){var p2=(RPPage)check.LoadPackage((Axure.Document.RPPackageHandle)sn.NodeValue);Console.WriteLine("PAGE "+p2.PackageName);}
   return;
  }
  var nativeDiagram=Native(page.Diagram);
  var collection=nativeDiagram.GetType().GetProperty("DiagramObjects").GetValue(nativeDiagram,null);
  collection.GetType().GetMethod("Clear").Invoke(collection,null);
  var meta=Native(doc.GetPackageInfo(handle));meta.GetType().GetProperty("PackageName").SetValue(meta,"原生图件测试",null);
  G.RectShape shape=new G.RectShape { Id="test",Name="可编辑中文节点",ItemType=G.SceneItemType.Shape,Type=G.ShapeType.Rect,Visible=true,Opacity=1,
   Rect=new G.Rect {Location=new G.Point(50,50),Size=new G.Size(500,180)},Corners=new double[]{12,12,12,12},
   BackgroundFills=new G.Fill[]{new G.SolidFill{Type=G.FillType.Solid,Enabled=true,Color=new G.Color{R=.95,G=.91,B=.84,A=1}}},
   Strokes=new G.Stroke[0],Effects=new G.Effect[0],TextShadows=new G.Shadow[0],TextPadding=new double[]{15,15,15,15},TextAlignment=G.VerticalAlignment.Center,
   Text=new G.AttributedString{Paragraphs=new G.Paragraph[]{new G.Paragraph{HorizontalAlignment=G.StringHorizontalAlignment.Center,Inlines=new G.Inline[]{new G.Run{Type=G.InlineType.Run,Text="晚熙 · 可编辑中文节点",Family="Microsoft YaHei",Size=28,Weight=G.FontWeight.Regular,Stretch=G.FontStretch.Normal,TextColor=new G.Color{R=.1,G=.15,B=.15,A=1}}}}}}
  };
  G.Root root=new G.Root{Scene=new G.Scene{Items=new G.SceneItem[]{shape}},Masters=new System.Collections.Generic.Dictionary<string,G.SymbolMaster>()};
  typeof(IntermediateFormat).GetMethods().First(m=>m.Name=="Convert"&&m.GetParameters()[0].ParameterType==typeof(G.Root)).Invoke(null,new object[]{root,nativeDiagram,new IntermediateFormatConverterOptions()});
  Console.WriteLine("OBJECTS AFTER IMPORT "+((System.Collections.IEnumerable)collection).Cast<object>().Count());
  var service=doc.GetType().GetFields(BindingFlags.Instance|BindingFlags.NonPublic).First(f=>f.FieldType.Name=="acg").GetValue(doc);
  var commit=service.GetType().GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).First(m=>m.ReturnType==typeof(void)&&m.GetParameters().Length==1&&m.GetParameters()[0].ParameterType.Name=="q8");
  commit.Invoke(service,new object[]{Native(page)});
  commit.Invoke(service,new object[]{Native(doc)});
  string dir=Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
  RPDocument.Save(doc,Path.Combine(dir,"原生测试.rp"));
  var proof=RPDocument.Load(Path.Combine(dir,"原生测试.rp"));
  var ph=(Axure.Document.RPPackageHandle)proof.Sitemap.RootNodes.First().NodeValue;
  var pp=(RPPage)proof.LoadPackage(ph);
  pp.Diagram.RenderScreenshot(Path.Combine(dir,"原生测试.png"),RPImageFormat.Png,false,false);
  Console.WriteLine("SAVED AND RENDERED "+pp.PackageName+" widgets "+pp.Diagram.Widgets.Count());
 }
 static void Dump(object o) {
  Console.WriteLine("OBJECT "+o.GetType().FullName);
  for(Type t=o.GetType();t!=null;t=t.BaseType) {
   foreach(var f in t.GetFields(BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly)) {
    object v=f.GetValue(o);Console.WriteLine("FIELD "+f+" = "+(v==null?"null":v.GetType().FullName));
   }
  }
  foreach(var p in o.GetType().GetProperties()) {
   Console.WriteLine("PROP "+p+" write="+p.CanWrite);
  }
 }
 static object Native(object o) {
  for(Type t=o.GetType();t!=null;t=t.BaseType)foreach(var f in t.GetFields(BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly))if(f.FieldType.Name=="kh")return f.GetValue(o);
  throw new Exception("No native model for "+o.GetType());
 }
}


