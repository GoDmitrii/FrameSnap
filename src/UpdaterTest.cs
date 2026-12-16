using System;
using System.IO;
class UpdaterTest {
 static string Json(string url,string hash){return "{\"version\":\"1.3.0\",\"url\":\""+url+"\",\"sha256\":\""+hash+"\"}";}
 static int Main(string[] args){try{
  if(args.Length>0){var online=AppUpdater.Check();Console.WriteLine("PASS: GitHub manifest version "+online.Version);return 0;}
  if(AppUpdater.CheckUrl()==AppUpdater.CheckUrl()||!AppUpdater.CheckUrl().StartsWith(AppUpdater.ManifestUrl+"?check="))throw new Exception("Manifest requests can reuse cached URL");
  if(!AppUpdater.IsNewer(new Version("1.3.3"),new Version("1.3.2.0"))||AppUpdater.IsNewer(new Version("1.3.3"),new Version("1.3.3.0"))||AppUpdater.IsNewer(new Version("1.3.2"),new Version("1.3.3.0")))throw new Exception("Update version comparison failed");
  string good="https://raw.githubusercontent.com/GoDmitrii/FrameSnap/main/dist/FrameSnap-Setup-1.3.0.exe",hash=new string('a',64);
  if(AppUpdater.Parse(Json(good,hash)).Version!=new Version(1,3,0))throw new Exception("Version parsing failed");
  foreach(var bad in new[]{"http://raw.githubusercontent.com/GoDmitrii/FrameSnap/main/dist/setup.exe","https://example.com/setup.exe","https://raw.githubusercontent.com/other/repo/main/dist/setup.exe",good+"?redirect=1"}){bool rejected=false;try{AppUpdater.Parse(Json(bad,hash));}catch(InvalidDataException){rejected=true;}if(!rejected)throw new Exception("Untrusted URL accepted");}
  bool invalid=false;try{AppUpdater.Parse(Json(good,"bad"));}catch(InvalidDataException){invalid=true;}if(!invalid)throw new Exception("Invalid digest accepted");
  string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"hash-check.tmp");File.WriteAllText(file,"abc",new System.Text.UTF8Encoding(false));try{if(!AppUpdater.Verify(file,"ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"))throw new Exception("Valid digest rejected");File.AppendAllText(file,"changed");if(AppUpdater.Verify(file,"ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"))throw new Exception("Changed file accepted");}finally{File.Delete(file);}
  Console.WriteLine("PASS: version, trusted URLs, SHA-256, corruption rejection");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
