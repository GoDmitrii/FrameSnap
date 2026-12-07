using System;
using System.IO;
using Microsoft.Win32;

static class WindowsStartup {
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string EntryName="FrameSnap";
 public static string Command(string executable){return "\""+Path.GetFullPath(executable)+"\" --startup";}
 public static bool IsEnabled(){using(var key=Registry.CurrentUser.OpenSubKey(RunKey)){var command=key==null?null:(key.GetValue(EntryName)??key.GetValue("ScreenRecorder")) as string;return !String.IsNullOrWhiteSpace(command);}}
 public static void SetEnabled(bool enabled,string executable){using(var key=Registry.CurrentUser.CreateSubKey(RunKey)){if(enabled)key.SetValue(EntryName,Command(executable),RegistryValueKind.String);else key.DeleteValue(EntryName,false);key.DeleteValue("ScreenRecorder",false);}}
}
