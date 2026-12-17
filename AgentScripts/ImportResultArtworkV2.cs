using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.U2D.Sprites;
public static class ImportResultArtworkV2
{
 public static object Run()
 {
  AssetDatabase.Refresh();
  var entries=new List<(string path,string name,bool frame)>{
   ("Assets/Textures/TTT_Panel_Win.png","Panel_Win",true),
   ("Assets/Textures/TTT_Panel_Lose.png","Panel_Lose",true),
   ("Assets/Textures/TTT_Panel_Base.png","Panel_Base",true),
   ("Assets/Textures/TTT_Panel_Settings.png","Panel_Settings",true),
   ("Assets/Textures/Results/TTT_Button_Next.png","Button_Next",false)
  };
  foreach(var key in new[]{"Ribbon_Win","Ribbon_Lose","Illustration_Win","Illustration_Lose"})
   if(File.Exists("Assets/Textures/Results/TTT_"+key+".png"))entries.Add(("Assets/Textures/Results/TTT_"+key+".png",key,false));
  var results=new List<object>();
  foreach(var entry in entries)
  {
   var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
   try
   {
    if(!ImageConversion.LoadImage(tex,File.ReadAllBytes(entry.path)))throw new Exception("Invalid image "+entry.path);
    int w=tex.width,h=tex.height;var pixels=tex.GetPixels32();
    if(entry.frame)
     for(var y=h*3/10;y<h*7/10;y++)for(var x=w*3/10;x<w*7/10;x++)
      if(pixels[y*w+x].a>8)throw new Exception("Frame center is not clean alpha: "+entry.path);
    var seen=new bool[pixels.Length];var queue=new Queue<int>();int best=0,left=0,right=0,bottom=0,top=0;
    for(int start=0;start<pixels.Length;start++)
    {
     if(seen[start]||pixels[start].a<128)continue;
     seen[start]=true;queue.Enqueue(start);int count=0,xmin=w,xmax=0,ymin=h,ymax=0;
     while(queue.Count>0)
     {
      var p=queue.Dequeue();int x=p%w,y=p/w;count++;
      xmin=Math.Min(xmin,x);xmax=Math.Max(xmax,x);ymin=Math.Min(ymin,y);ymax=Math.Max(ymax,y);
      foreach(var n in new[]{x>0?p-1:-1,x<w-1?p+1:-1,y>0?p-w:-1,y<h-1?p+w:-1})
       if(n>=0&&!seen[n]&&pixels[n].a>=128){seen[n]=true;queue.Enqueue(n);}
     }
     if(count>best){best=count;left=xmin;right=xmax;bottom=ymin;top=ymax;}
    }
    if(best<1000)throw new Exception("Empty artwork "+entry.path);
    // Illustrations include separate stars and puffs: keep all intentional opaque components.
    if(entry.name.StartsWith("Illustration"))
    {
     left=w;right=0;bottom=h;top=0;
     for(int p=0;p<pixels.Length;p++)if(pixels[p].a>=128){left=Math.Min(left,p%w);right=Math.Max(right,p%w);bottom=Math.Min(bottom,p/w);top=Math.Max(top,p/w);}
    }
    left=Math.Max(0,left-3);bottom=Math.Max(0,bottom-3);right=Math.Min(w,right+4);top=Math.Min(h,top+4);
    var importer=(TextureImporter)AssetImporter.GetAtPath(entry.path);
    var factory=new SpriteDataProviderFactories();factory.Init();
    var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
    var previous=provider.GetSpriteRects().FirstOrDefault(r=>r.name==entry.name);
    var id=previous!=null?previous.spriteID:GUID.Generate();
    importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
    importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;
    importer.maxTextureSize=entry.name=="Button_Next"?512:1024;importer.npotScale=TextureImporterNPOTScale.None;
    importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.spritePixelsPerUnit=100;
    var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
    provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
    var border=entry.frame?Mathf.Min(right-left,top-bottom)*.17f:0f;
    var rect=new SpriteRect{name=entry.name,spriteID=id,rect=new Rect(left,bottom,right-left,top-bottom),pivot=new Vector2(.5f,.5f),alignment=SpriteAlignment.Center,border=new Vector4(border,border,border,border)};
    provider.SetSpriteRects(new[]{rect});
    provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(new[]{new SpriteNameFileIdPair(rect.name,rect.spriteID)});
    provider.Apply();importer.SaveAndReimport();
    var sprite=AssetDatabase.LoadAllAssetsAtPath(entry.path).OfType<Sprite>().Single();
    if(sprite.name!=entry.name)throw new Exception("Sprite name changed");
    results.Add(new{entry.path,sprite=sprite.name,cleanCenter=entry.frame,centerAlpha=pixels[h/2*w+w/2].a,size=sprite.rect.size.ToString()});
   }
   finally{UnityEngine.Object.DestroyImmediate(tex);}
  }
  return results;
 }
}
