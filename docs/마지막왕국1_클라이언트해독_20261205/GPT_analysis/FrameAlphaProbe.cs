using System;
using System.Collections.Generic;
using System.Drawing;
using LastKingdom.Client.Assets;
using LastKingdom.Client.UI;
using LastKingdom.Assets;
class FrameAlphaProbe {
 static void Main(){using(var assets=new AssetRepository(@"D:\게임제작\client-720\assets\base.lkp"))using(var sheet=SpriteSheet.Load(assets.Source,"ui/ect")){
  foreach(int i in new[]{12,13,14,15}){var f=sheet.Frames[i];var a=new SortedDictionary<int,int>();for(int y=0;y<f.H;y++)for(int x=0;x<f.W;x++){int alpha=sheet.Pages[f.Page].GetPixel(f.X+x,f.Y+y).A;if(!a.ContainsKey(alpha))a[alpha]=0;a[alpha]++;}Console.Write("frame "+i+": ");foreach(var pair in a)Console.Write(pair.Key+"="+pair.Value+" ");Console.WriteLine();}
  using(var frame=new WorldFrame(assets.Source))using(var bitmap=new Bitmap(1366,768))using(var g=Graphics.FromImage(bitmap)){frame.Draw(g,new Size(1366,768));int partial=0;for(int y=0;y<768;y++)for(int x=0;x<1366;x++){int a=bitmap.GetPixel(x,y).A;if(a>0&&a<255)partial++;}Console.WriteLine("cached partial alpha pixels="+partial);}
 }}
}
