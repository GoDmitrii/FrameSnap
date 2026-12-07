using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
class TrayHotkeyTest {
 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,uint msg,IntPtr wp,IntPtr lp);
 [STAThread]static int Main(){Application.EnableVisualStyles();try{
  string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-tray","hotkey.xml");Environment.SetEnvironmentVariable("SCREENRECORDER_SETTINGS_FILE",path);var a=Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"FrameSnap.exe"));a.GetType("Bootstrap").GetMethod("Initialize").Invoke(null,null);var settingsType=a.GetType("AppSettings");var initial=Activator.CreateInstance(settingsType);settingsType.GetField("ScreenshotKey").SetValue(initial,(int)Keys.F24);settingsType.GetField("ScreenshotModifiers").SetValue(initial,(int)(Keys.Control|Keys.Alt));settingsType.GetField("VideoKey").SetValue(initial,(int)Keys.F23);settingsType.GetField("VideoModifiers").SetValue(initial,(int)(Keys.Control|Keys.Alt));settingsType.GetMethod("Save").Invoke(initial,new object[]{path});var type=a.GetType("Recorder");var f=BindingFlags.Instance|BindingFlags.NonPublic;
  using(var competitor=new Form())using(var app=(Form)Activator.CreateInstance(type)){
   app.Show();Application.DoEvents();IntPtr before=app.Handle;
   if(RegisterHotKey(competitor.Handle,90,3,(uint)Keys.F24)){UnregisterHotKey(competitor.Handle,90);throw new Exception("Клавиша не зарегистрирована до скрытия");}
   app.Close();Application.DoEvents();Console.WriteLine("Form handle changed on hiding: "+(before!=app.Handle));
   if(RegisterHotKey(competitor.Handle,90,3,(uint)Keys.F24)){UnregisterHotKey(competitor.Handle,90);throw new Exception("Регистрация потеряна при скрытии в трей");}
   for(int i=0;i<3;i++){type.GetMethod("RestoreFromTray",f).Invoke(app,null);app.Close();Application.DoEvents();}
   var nativeField=type.GetField("hotkeyWindow",f);var native=nativeField==null?null:(NativeWindow)nativeField.GetValue(app);IntPtr receiver=native==null?app.Handle:native.Handle;
   bool picker=false;
   using(var detect=new System.Windows.Forms.Timer{Interval=100}){
    detect.Tick+=delegate{foreach(Form form in Application.OpenForms)if(form.GetType().Name=="ScreenshotPicker"){picker=true;form.Close();break;}};detect.Start();
    Console.WriteLine("PostMessage: "+PostMessage(receiver,0x312,new IntPtr(2),IntPtr.Zero));
    var deadline=DateTime.UtcNow.AddSeconds(5);while(DateTime.UtcNow<deadline&&!picker){Application.DoEvents();Thread.Sleep(20);}
   }
   var limit=DateTime.UtcNow;
   if(!picker)throw new Exception("Скриншот не запустился из трея: "+((Label)type.GetField("status",f).GetValue(app)).Text+", takingScreenshot="+type.GetField("takingScreenshot",f).GetValue(app));
   limit=DateTime.UtcNow.AddSeconds(3);while((bool)type.GetField("takingScreenshot",f).GetValue(app)&&DateTime.UtcNow<limit){Application.DoEvents();Thread.Sleep(20);}
   if(app.Visible)throw new Exception("Главное окно открылось при скриншоте из трея");type.GetMethod("ExitApplication",f).Invoke(app,null);
   Console.WriteLine("PASS: global hotkey survives hide/restore; selection opens while main window stays hidden");
  }return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
