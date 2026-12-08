using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
class PreferencesTest {
 [STAThread]static int Main(){Application.EnableVisualStyles();try{
  string root=AppDomain.CurrentDomain.BaseDirectory,path=Path.Combine(root,"test-preferences","settings.xml");Environment.SetEnvironmentVariable("SCREENRECORDER_SETTINGS_FILE",path);var a=Assembly.LoadFrom(Path.Combine(root,"FrameSnap.exe"));a.GetType("Bootstrap").GetMethod("Initialize").Invoke(null,null);var type=a.GetType("Recorder");var flags=BindingFlags.Instance|BindingFlags.NonPublic;
  using(var app=(Form)Activator.CreateInstance(type,new object[]{false})){
   app.Show();Application.DoEvents();((ComboBox)type.GetField("quality",flags).GetValue(app)).SelectedIndex=3;((TextBox)type.GetField("folder",flags).GetValue(app)).Text=Path.Combine(root,"test-preferences","video");((CheckBox)type.GetField("cursor",flags).GetValue(app)).Checked=false;((CheckBox)type.GetField("systemAudio",flags).GetValue(app)).Checked=false;
   var screen=Screen.AllScreens[0].Bounds;type.GetField("area",flags).SetValue(app,(Rectangle?)new Rectangle(screen.X+20,screen.Y+30,320,200));type.GetMethod("SavePreferences",flags).Invoke(app,null);type.GetMethod("HideToTray").Invoke(app,null);
  }
  using(var app=(Form)Activator.CreateInstance(type,new object[]{false})){
   app.Show();Application.DoEvents();if(((ComboBox)type.GetField("quality",flags).GetValue(app)).SelectedIndex!=3||((CheckBox)type.GetField("cursor",flags).GetValue(app)).Checked||((CheckBox)type.GetField("systemAudio",flags).GetValue(app)).Checked)throw new Exception("Настройки не восстановились");if(((TextBox)type.GetField("folder",flags).GetValue(app)).Text!=Path.Combine(root,"test-preferences","video"))throw new Exception("Папка не восстановилась");if(!((Rectangle?)type.GetField("area",flags).GetValue(app)).HasValue)throw new Exception("Область не восстановилась");
  }
  var settingsType=a.GetType("AppSettings");File.WriteAllText(path,"broken");var restored=settingsType.GetMethod("Load").Invoke(null,new object[]{path});if((int)settingsType.GetField("QualityIndex").GetValue(restored)!=3)throw new Exception("Резервная копия не восстановилась");
  Console.WriteLine("PASS: restart restores quality, folder, cursor, sound and area; backup recovery");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
