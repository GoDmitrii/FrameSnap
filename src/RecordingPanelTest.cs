using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
class RecordingPanelTest {
 [STAThread] static int Main(){Application.EnableVisualStyles();try{
  string root=AppDomain.CurrentDomain.BaseDirectory,path=Path.Combine(root,"test-panel",DateTime.Now.ToString("yyyyMMdd-HHmmss"));Directory.CreateDirectory(path);Environment.SetEnvironmentVariable("SCREENRECORDER_SETTINGS_FILE",Path.Combine(path,"settings.xml"));
  var assembly=Assembly.LoadFrom(Path.Combine(root,"FrameSnap.exe"));assembly.GetType("Bootstrap",true).GetMethod("Initialize").Invoke(null,null);var type=assembly.GetType("Recorder");var flags=BindingFlags.Instance|BindingFlags.NonPublic;
  var work=Screen.PrimaryScreen.WorkingArea;var area=new Rectangle(work.X+50,work.Y+50,640,360);
  using(var background=new Form{FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,Bounds=area,BackColor=Color.Magenta,TopMost=true})using(var app=(Form)Activator.CreateInstance(type,new object[]{false})){
   background.Show();app.Show();Application.DoEvents();((TextBox)type.GetField("folder",flags).GetValue(app)).Text=path;((CheckBox)type.GetField("systemAudio",flags).GetValue(app)).Checked=false;type.GetField("area",flags).SetValue(app,(Rectangle?)area);((CheckBox)type.GetField("cursor",flags).GetValue(app)).Checked=false;type.GetMethod("Start",flags).Invoke(app,null);
   Application.DoEvents();var panel=(Form)type.GetField("recordingPanel",flags).GetValue(app);
   if(panel==null||!panel.Visible||!(bool)panel.GetType().GetProperty("ExcludedFromCapture").GetValue(panel,null))throw new Exception("Панель не показана с исключением захвата");
   var frame=(Form)type.GetField("recordingFrame",flags).GetValue(app);
   if(frame==null||!frame.Visible||frame.Bounds!=area||!(bool)frame.GetType().GetProperty("ExcludedFromCapture").GetValue(frame,null))throw new Exception("Рамка не показана или не исключена из захвата");
   app.WindowState=FormWindowState.Normal;Application.DoEvents();if(!frame.Visible)throw new Exception("Рамка скрылась при открытии главного окна");app.WindowState=FormWindowState.Minimized;Application.DoEvents();
   type.GetField("takingScreenshot",flags).SetValue(app,true);type.GetMethod("UpdateRecordingPanel",flags).Invoke(app,null);if(frame.Visible)throw new Exception("Рамка мешает скриншоту");type.GetField("takingScreenshot",flags).SetValue(app,false);type.GetMethod("UpdateRecordingPanel",flags).Invoke(app,null);
   File.WriteAllText(Path.Combine(path,"sample.txt"),(panel.Left-area.Left+20)+","+(panel.Top-area.Top+20));
   var end=DateTime.UtcNow.AddSeconds(4);while(DateTime.UtcNow<end){Application.DoEvents();Thread.Sleep(20);}
   foreach(Control c in panel.Controls)if(c is Button&&c.Text.Contains("Стоп")){((Button)c).PerformClick();break;}
   end=DateTime.UtcNow.AddSeconds(20);while((type.GetField("process",flags).GetValue(app)!=null||(bool)type.GetField("finalizing",flags).GetValue(app))&&DateTime.UtcNow<end){Application.DoEvents();Thread.Sleep(20);}
   if(type.GetField("recordingFrame",flags).GetValue(app)!=null||type.GetField("process",flags).GetValue(app)!=null||type.GetField("recordingPanel",flags).GetValue(app)!=null)throw new Exception("Кнопка Стоп не завершила запись");
   if(Directory.GetFiles(path,"*.mp4").Length!=1)throw new Exception("Видео не сохранено");
   Console.WriteLine("PASS: panel visible, capture exclusion set, Stop saved video");Console.WriteLine(path);app.Close();background.Close();
  }return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
