using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed class RecordingFrame:Form {
 [DllImport("user32.dll")]static extern bool SetWindowDisplayAffinity(IntPtr window,uint affinity);
 [DllImport("user32.dll")]static extern bool GetWindowDisplayAffinity(IntPtr window,out uint affinity);
 public bool ExcludedFromCapture{get;private set;}
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x080000A0;return p;}}
 public RecordingFrame(Rectangle area){
  AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;TopMost=true;BackColor=Color.FromArgb(255,60,65);Opacity=.99;Bounds=area;
  var border=new Region(new Rectangle(Point.Empty,area.Size));border.Exclude(new Rectangle(3,3,area.Width-6,area.Height-6));Region=border;
 }
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);uint affinity;ExcludedFromCapture=SetWindowDisplayAffinity(Handle,0x11)&&GetWindowDisplayAffinity(Handle,out affinity)&&affinity==0x11;}
 public bool ShowProtected(){var window=Handle;if(!ExcludedFromCapture)return false;Show();return true;}
 protected override void WndProc(ref Message m){if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}base.WndProc(ref m);}
}
