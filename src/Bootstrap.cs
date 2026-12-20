using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;

static class Bootstrap {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern uint RegisterWindowMessage(string message);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr window,uint message,IntPtr wParam,IntPtr lParam);
 public static readonly uint UpdateExitMessage=RegisterWindowMessage("ScreenRecorder.Desktop.ExitForUpdate.01");
 public static readonly uint RestoreMessage=RegisterWindowMessage("ScreenRecorder.Desktop.Restore.01");
 [STAThread] static void Main(string[] args){
  bool first;
  using(var single=new Mutex(true,@"Local\ScreenRecorder.Desktop.SingleInstance",out first)){
  if(!first&&Array.IndexOf(args,"--language-restart")>=0){try{first=single.WaitOne(15000);}catch(AbandonedMutexException){first=true;}}
  if(!first){PostMessage(new IntPtr(0xffff),RestoreMessage,IntPtr.Zero,IntPtr.Zero);return;}
  Initialize();L.Initialize(AppSettings.Load(AppSettings.FilePath).Language);
  try{Run(Array.IndexOf(args,"--startup")>=0);}catch(Exception e){MessageBox.Show(L.T("Не удалось запустить программу.\n\n")+e.Message,"FrameSnap",MessageBoxButtons.OK,MessageBoxIcon.Error);}
  finally{single.ReleaseMutex();}
  }
 }
 public static void Initialize(){AppDomain.CurrentDomain.AssemblyResolve+=Resolve;}
 static Assembly Resolve(object sender,ResolveEventArgs args){
  if(new AssemblyName(args.Name).Name!="NAudio")return null;
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("ScreenRecorder.NAudio.dll")){
   if(stream==null)throw new FileNotFoundException(L.T("Встроенная библиотека NAudio отсутствует. Пересоберите программу."));
   using(var buffer=new MemoryStream()){stream.CopyTo(buffer);return Assembly.Load(buffer.ToArray());}
  }
 }
 // Keep JIT from resolving Recorder's audio types before the resolver is ready.
 [MethodImpl(MethodImplOptions.NoInlining)]
 static void Run(bool startup){Application.EnableVisualStyles();var app=new Recorder();if(startup){app.ShowInTaskbar=false;app.WindowState=FormWindowState.Minimized;app.Shown+=delegate{app.BeginInvoke((Action)app.HideToTray);};}Application.Run(app);}
}
