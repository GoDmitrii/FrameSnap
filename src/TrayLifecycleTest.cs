using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
class TrayLifecycleTest {
 [STAThread]static int Main(){Application.EnableVisualStyles();try{
  string root=AppDomain.CurrentDomain.BaseDirectory;Environment.SetEnvironmentVariable("SCREENRECORDER_SETTINGS_FILE",Path.Combine(root,"test-tray","settings.xml"));var assembly=Assembly.LoadFrom(Path.Combine(root,"FrameSnap.exe"));assembly.GetType("Bootstrap").GetMethod("Initialize").Invoke(null,null);var type=assembly.GetType("Recorder");var flags=BindingFlags.Instance|BindingFlags.NonPublic;
  foreach(bool record in new[]{false,true})using(var app=(Form)Activator.CreateInstance(type,new object[]{false})){
   string path=Path.Combine(root,"test-tray",record?"recording":"idle");((TextBox)type.GetField("folder",flags).GetValue(app)).Text=path;
   app.Show();Application.DoEvents();var tray=(NotifyIcon)type.GetField("tray",flags).GetValue(app);if(!tray.Visible)throw new Exception("Значок трея не показан");
   type.GetMethod("HideToTray").Invoke(app,null);
   if(record)((CheckBox)type.GetField("systemAudio",flags).GetValue(app)).Checked=false;
   using(var select=new System.Windows.Forms.Timer{Interval=200}){
    select.Tick+=delegate{Form overlay=null;foreach(Form form in Application.OpenForms)if(form.GetType().Name=="Selector")overlay=form;if(overlay==null)return;select.Stop();if(!record){overlay.Close();return;}typeof(Control).GetMethod("OnMouseDown",flags).Invoke(overlay,new object[]{new MouseEventArgs(MouseButtons.Left,1,20,30,0)});typeof(Control).GetMethod("OnMouseUp",flags).Invoke(overlay,new object[]{new MouseEventArgs(MouseButtons.Left,1,660,390,0)});};select.Start();
    type.GetMethod("OnGlobalHotkey",flags).Invoke(app,new object[]{3});
   }
   if(app.Visible)throw new Exception("Выбор области из трея показал главное окно");if(record&&type.GetField("process",flags).GetValue(app)==null)throw new Exception("После выделения запись не началась");if(!record&&type.GetField("process",flags).GetValue(app)!=null)throw new Exception("Отмена выделения начала запись");
   app.Close();Application.DoEvents();if(app.IsDisposed||app.Visible||app.ShowInTaskbar)throw new Exception("Крестик не скрыл окно в трей");
   if(record&&type.GetField("process",flags).GetValue(app)==null)throw new Exception("Крестик остановил запись");
   type.GetMethod("RestoreFromTray",flags).Invoke(app,null);Application.DoEvents();if(!app.Visible||!app.ShowInTaskbar)throw new Exception("Окно не восстановилось");
   var until=DateTime.UtcNow.AddSeconds(record?2:0);while(DateTime.UtcNow<until){Application.DoEvents();Thread.Sleep(20);}
   var menu=(ContextMenuStrip)type.GetField("trayMenu",flags).GetValue(app);uint updateMessage=(uint)assembly.GetType("Bootstrap").GetField("UpdateExitMessage").GetValue(null);object[] request={Message.Create(app.Handle,(int)updateMessage,IntPtr.Zero,IntPtr.Zero)};using(var signal=EventWaitHandle.OpenExisting(@"Local\FrameSnap.ExitForUpdate"))signal.Set();
   until=DateTime.UtcNow.AddSeconds(20);while(!app.IsDisposed&&DateTime.UtcNow<until){Application.DoEvents();Thread.Sleep(20);}if(!app.IsDisposed)throw new Exception("Выход не закрыл программу");if(record&&Directory.GetFiles(path,"*.mp4").Length==0)throw new Exception("Выход не сохранил видео");
   Console.WriteLine(record?"PASS: close keeps recording; tray Exit saves video and exits":"PASS: tray icon, close-to-tray, restore, explicit Exit");
  }return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
