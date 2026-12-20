using System;
using System.Drawing;
static class VideoPreset {
 public static string[] Names {get{return new[]{L.T("Низкое (SD/480p, 15 fps)"),L.T("Среднее (HD/720p, 25 fps)"),L.T("Высокое (Full HD/1080p, 30 fps)"),L.T("Высокое+ (Full HD/1080p, 60 fps)"),L.T("Максимальное (4K/2160p, 30 fps)"),L.T("Исходное разрешение (30 fps)")};}}
 public static int Fps(int index){return new[]{15,25,30,60,30,30}[index];}
 public static int Crf(int index){return new[]{26,23,21,21,18,21}[index];}
 public static Size OutputSize(Size source,int index){if(index==5)return source;int height=new[]{480,720,1080,1080,2160}[index];int width=new[]{854,1280,1920,1920,3840}[index];double scale=Math.Min(1,Math.Min((double)width/source.Width,(double)height/source.Height));int w=Math.Max(2,((int)(source.Width*scale)/2)*2),h=Math.Max(2,((int)(source.Height*scale)/2)*2);return new Size(w,h);}
}
