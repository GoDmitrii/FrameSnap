using System;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Security.Cryptography;

sealed class UpdateInfo {
 public Version Version;public string Url,Hash;
}
static class AppUpdater {
 public const string ManifestUrl="https://raw.githubusercontent.com/GoDmitrii/FrameSnap/main/update.json";
 public static UpdateInfo Parse(string json){var data=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(json);Version version;Uri url;
  if(!Version.TryParse(data["version"],out version)||!Uri.TryCreate(data["url"],UriKind.Absolute,out url)||url.Scheme!="https"||url.Host!="raw.githubusercontent.com"||!url.AbsolutePath.StartsWith("/GoDmitrii/FrameSnap/main/dist/",StringComparison.Ordinal)||!url.AbsolutePath.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||url.Query!=""||url.Fragment!="")throw new InvalidDataException(L.T("Некорректные данные обновления"));
  string hash=data["sha256"];if(hash.Length!=64||!System.Text.RegularExpressions.Regex.IsMatch(hash,"\\A[0-9a-fA-F]{64}\\z"))throw new InvalidDataException(L.T("Некорректная контрольная сумма обновления"));
  return new UpdateInfo{Version=version,Url=url.AbsoluteUri,Hash=hash};
 }
 static void Fetch(string url,Stream destination,long limit){ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;var request=(HttpWebRequest)WebRequest.Create(url);request.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);request.Timeout=15000;request.ReadWriteTimeout=15000;request.AllowAutoRedirect=false;request.UserAgent="FrameSnap-Updater";request.Headers[HttpRequestHeader.CacheControl]="no-cache, no-store, max-age=0";request.Headers[HttpRequestHeader.Pragma]="no-cache";
  using(var response=(HttpWebResponse)request.GetResponse())using(var stream=response.GetResponseStream()){if(response.StatusCode!=HttpStatusCode.OK)throw new IOException(L.T("GitHub не вернул файл обновления"));var bytes=new byte[65536];int count;long length=0;while((count=stream.Read(bytes,0,bytes.Length))>0){length+=count;if(length>limit)throw new IOException(L.T("Файл обновления слишком большой"));destination.Write(bytes,0,count);}}
 }
 public static string CheckUrl(){return ManifestUrl+"?check="+Guid.NewGuid().ToString("N");}
 public static bool IsNewer(Version available,Version installed){return Normalize(available)>Normalize(installed);}
 static Version Normalize(Version value){return new Version(value.Major,value.Minor,Math.Max(0,value.Build),Math.Max(0,value.Revision));}
 public static UpdateInfo Check(){using(var memory=new MemoryStream()){Fetch(CheckUrl(),memory,65536);return Parse(Encoding.UTF8.GetString(memory.ToArray()));}}
 public static bool Verify(string file,string expected){using(var input=File.OpenRead(file))using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").Equals(expected,StringComparison.OrdinalIgnoreCase);}
 public static string Download(UpdateInfo update){string directory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FrameSnap","Updates");Directory.CreateDirectory(directory);string path=Path.Combine(directory,"FrameSnap-Setup-"+update.Version+"-"+Guid.NewGuid().ToString("N")+".exe");try{using(var output=File.Create(path))Fetch(update.Url,output,150L*1024*1024);if(!Verify(path,update.Hash))throw new InvalidDataException(L.T("Контрольная сумма установщика не совпадает. Запуск отменён."));return path;}catch{if(File.Exists(path))File.Delete(path);throw;}}
}
