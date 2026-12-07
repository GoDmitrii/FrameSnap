using System;
using System.Windows.Forms;

// Message-only window: independent of the Form handle recreated by ShowInTaskbar.
sealed class HotkeyWindow:NativeWindow,IDisposable {
 readonly Action<int> pressed;
 public HotkeyWindow(Action<int> handler){pressed=handler;CreateHandle(new CreateParams{Caption="ScreenRecorder.Hotkeys",Parent=new IntPtr(-3)});}
 protected override void WndProc(ref Message message){if(message.Msg==0x312)pressed(message.WParam.ToInt32());base.WndProc(ref message);}
 public void Dispose(){DestroyHandle();}
}
