using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
class HotkeyRegressionTest {
 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
 [STAThread]static int Main(){Application.EnableVisualStyles();try{
  string root=AppDomain.CurrentDomain.BaseDirectory,path=Path.Combine(root,"test-editor","hotkey-regression.xml");Environment.SetEnvironmentVariable("SCREENRECORDER_SETTINGS_FILE",path);
  var assembly=Assembly.LoadFrom(Path.Combine(root,"FrameSnap.exe"));assembly.GetType("Bootstrap").GetMethod("Initialize").Invoke(null,null);var type=assembly.GetType("Recorder");var st=assembly.GetType("AppSettings");var flags=BindingFlags.Instance|BindingFlags.NonPublic;
  var initial=Activator.CreateInstance(st);st.GetField("ScreenshotKey").SetValue(initial,(int)Keys.F24);st.GetField("ScreenshotModifiers").SetValue(initial,(int)(Keys.Control|Keys.Alt));st.GetField("VideoKey").SetValue(initial,(int)Keys.F23);st.GetField("VideoModifiers").SetValue(initial,(int)(Keys.Control|Keys.Alt));st.GetMethod("Save").Invoke(initial,new object[]{path});
  using(var app=(Form)Activator.CreateInstance(type))using(var competitor=new Form()){
   app.Show();Application.DoEvents();var register=type.GetMethod("RegisterShortcuts",flags);var settings=type.GetField("settings",flags).GetValue(app);
   for(int i=0;i<4;i++){var result=register.Invoke(app,new object[]{settings});if(result!=null)throw new Exception("Повторная регистрация: "+result);}
   type.GetMethod("UnregisterShortcuts",flags).Invoke(app,null);
   if(!RegisterHotKey(competitor.Handle,71,3, (uint)Keys.F24))throw new Exception("Не удалось создать проверочный конфликт");
   try{
    string failure=(string)register.Invoke(app,new object[]{settings});if(failure==null||!failure.Contains("Скриншот")||failure.Contains("Видео"))throw new Exception("Конфликт указан для другой команды");
    using(var input=new Timer{Interval=100}){input.Tick+=delegate{Form dialog=null;foreach(Form f in Application.OpenForms)if(f.GetType().Name=="HotkeySettingsForm")dialog=f;if(dialog==null)return;input.Stop();int index=0;foreach(Control c in dialog.Controls)if(c is TextBox&&index++==1)typeof(Control).GetMethod("OnKeyDown",flags).Invoke(c,new object[]{new KeyEventArgs(Keys.Control|Keys.Alt|Keys.F22)});foreach(Control c in dialog.Controls)if(c is Button&&c.Text=="Сохранить"){((Button)c).PerformClick();break;}};input.Start();type.GetMethod("EditHotkeys",flags).Invoke(app,null);}
    var loaded=st.GetMethod("Load").Invoke(null,new object[]{path});if((int)st.GetField("VideoKey").GetValue(loaded)!=(int)Keys.F22)throw new Exception("Конфликт скриншота заблокировал изменение видео");
   }finally{UnregisterHotKey(competitor.Handle,71);}
   settings=type.GetField("settings",flags).GetValue(app);if(register.Invoke(app,new object[]{settings})!=null)throw new Exception("После освобождения клавиша не восстановилась");app.Close();
  }
  var start=new System.Diagnostics.ProcessStartInfo(Path.Combine(root,"FrameSnap.exe"),"--startup"){UseShellExecute=false,CreateNoWindow=true,WindowStyle=System.Diagnostics.ProcessWindowStyle.Hidden};
  using(var first=System.Diagnostics.Process.Start(start)){try{first.WaitForInputIdle(5000);using(var second=System.Diagnostics.Process.Start(start)){if(!second.WaitForExit(5000))throw new Exception("Вторая копия осталась работать");}if(first.HasExited)throw new Exception("Первая копия закрылась");Console.WriteLine("PASS: second launch activates first instance");}finally{first.CloseMainWindow();first.WaitForExit(5000);}}
  Console.WriteLine("PASS: repeated registration; accurate conflict; independent save; recovery");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
