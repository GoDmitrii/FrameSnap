using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
class HotkeyIntegrationTest {
 [STAThread]static int Main(){Application.EnableVisualStyles();try{
  string root=AppDomain.CurrentDomain.BaseDirectory,path=Path.Combine(root,"test-editor","hotkey-integration.xml");Environment.SetEnvironmentVariable("SCREENRECORDER_SETTINGS_FILE",path);
  var assembly=Assembly.LoadFrom(Path.Combine(root,"FrameSnap.exe"));assembly.GetType("Bootstrap",true).GetMethod("Initialize").Invoke(null,null);var type=assembly.GetType("Recorder");var flags=BindingFlags.Instance|BindingFlags.NonPublic;
  using(var app=(Form)Activator.CreateInstance(type,new object[]{false})){
   app.Show();Application.DoEvents();Exception failure=null;
   using(var input=new Timer{Interval=200}){
    input.Tick+=delegate{Form dialog=null;foreach(Form f in Application.OpenForms)if(f.GetType().Name=="HotkeySettingsForm")dialog=f;if(dialog==null)return;input.Stop();try{
     int index=0;foreach(Control c in dialog.Controls)if(c is TextBox){Keys key=new[]{Keys.Control|Keys.Alt|Keys.F8,Keys.Control|Keys.Shift|Keys.F7,Keys.Control|Keys.Alt|Keys.F6,Keys.Control|Keys.Alt|Keys.C}[index++];typeof(Control).GetMethod("OnKeyDown",flags).Invoke(c,new object[]{new KeyEventArgs(key)});}
     using(var bitmap=new Bitmap(dialog.Width,dialog.Height)){dialog.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));bitmap.Save(Path.Combine(root,"test-editor","hotkeys.png"));}
     foreach(Control c in dialog.Controls)if(c is Button&&c.Text=="Сохранить"){((Button)c).PerformClick();break;}
    }catch(Exception e){failure=e;dialog.Close();}};
    input.Start();type.GetMethod("EditHotkeys",flags).Invoke(app,null);
   }
   if(failure!=null)throw failure;
   var settings=type.GetField("settings",flags).GetValue(app);
   if((int)settings.GetType().GetField("AreaVideoKey").GetValue(settings)!=(int)Keys.F6||(int)settings.GetType().GetField("ScreenshotKey").GetValue(settings)!=(int)Keys.F8)throw new Exception("Клавиша не изменилась");
   using(var bitmap=new Bitmap(app.Width,app.Height)){app.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));bitmap.Save(Path.Combine(root,"test-editor","main-interface.png"));}
   app.Close();
  }
  using(var app=(Form)Activator.CreateInstance(type,new object[]{false})){
   var settings=type.GetField("settings",flags).GetValue(app);if((int)settings.GetType().GetField("AreaVideoKey").GetValue(settings)!=(int)Keys.F6||(int)settings.GetType().GetField("ScreenshotKey").GetValue(settings)!=(int)Keys.F8||(int)settings.GetType().GetField("VideoKey").GetValue(settings)!=(int)Keys.F7)throw new Exception("Клавиши потеряны при перезапуске");
  }
  Console.WriteLine("PASS: key capture, settings save, restart persistence");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
