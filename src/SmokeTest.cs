using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
class SmokeTest {
 [STAThread] static int Main(string[] args){
  string root=AppDomain.CurrentDomain.BaseDirectory;
  var assembly=Assembly.LoadFrom(Path.Combine(root,args.Length>0?args[0]:"FrameSnap.exe"));
  assembly.GetType("Bootstrap",true).GetMethod("Initialize").Invoke(null,null);
  var type=assembly.GetType("Recorder",true);
  var flags=BindingFlags.Instance|BindingFlags.NonPublic;
  var app=(Form)Activator.CreateInstance(type,new object[]{false});
  if(args.Length>2)((ComboBox)type.GetField("quality",flags).GetValue(app)).SelectedIndex=int.Parse(args[2]);
  var displays=(ComboBox)type.GetField("screens",flags).GetValue(app);
  foreach(var item in displays.Items)Console.WriteLine("DISPLAY: "+item);
  var folder=(TextBox)type.GetField("folder",flags).GetValue(app);
  folder.Text=Path.Combine(root,"test-output");
  var screen=Screen.PrimaryScreen.Bounds;
  if(args.Length<2||args[1]!="full")type.GetField("area",flags).SetValue(app,(Rectangle?)new Rectangle(screen.X,screen.Y,640,360));
  app.Show();Application.DoEvents();
  string mode=args.Length>1?args[1]:"system";
  var systemAudio=(CheckBox)type.GetField("systemAudio",flags).GetValue(app);
  var microphone=(CheckBox)type.GetField("microphone",flags).GetValue(app);
  systemAudio.Checked=mode!="silent"&&mode!="mic";
  microphone.Checked=mode=="mic"||mode=="both";
  System.Media.SoundPlayer tone=null;
  if(mode=="tone"||mode=="toggle"){
   string tonePath=Path.Combine(root,"test-output","tone.wav");Directory.CreateDirectory(Path.GetDirectoryName(tonePath));
   using(var w=new BinaryWriter(File.Create(tonePath))){int count=44100;w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+count*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(44100);w.Write(88200);w.Write((short)2);w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(count*2);for(int i=0;i<count;i++)w.Write((short)(Math.Sin(i*2*Math.PI*440/44100)*4000));}
   tone=new System.Media.SoundPlayer(tonePath);tone.Load();
  }
  type.GetMethod("Start",flags).Invoke(app,null);
  var began=DateTime.UtcNow;var end=began.AddSeconds(4);int stage=0;
  while(DateTime.UtcNow<end){Application.DoEvents();Thread.Sleep(20);double elapsed=(DateTime.UtcNow-began).TotalSeconds;
   if(elapsed>1&&stage==0){if(tone!=null)tone.PlayLooping();if(mode=="toggle")microphone.Checked=true;stage=1;}
   if(elapsed>2.5&&stage==1){if(tone!=null)tone.Stop();if(mode=="toggle")microphone.Checked=false;stage=2;}
  }
  type.GetMethod("Stop",flags).Invoke(app,null);
  end=DateTime.UtcNow.AddSeconds(30);
  while((type.GetField("process",flags).GetValue(app)!=null||(bool)type.GetField("finalizing",flags).GetValue(app))&&DateTime.UtcNow<end){Application.DoEvents();Thread.Sleep(20);}
  var status=(Label)type.GetField("status",flags).GetValue(app);
  Console.WriteLine(status.Text);
  if(tone!=null)tone.Dispose();
  bool ok=status.Text.StartsWith("Сохранено:");
  if(type.GetField("process",flags).GetValue(app)==null)app.Close();
  return ok?0:1;
 }
}
