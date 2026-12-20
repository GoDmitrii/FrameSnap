using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed class RecordingPanel:Form {
 [DllImport("user32.dll",SetLastError=true)] static extern bool SetWindowDisplayAffinity(IntPtr window,uint affinity);
 [DllImport("user32.dll")] static extern bool GetWindowDisplayAffinity(IntPtr window,out uint affinity);
 readonly Label elapsed=new Label();readonly Timer clock=new Timer();readonly DateTime started;bool dragging;Point dragOffset;
 public bool ExcludedFromCapture {get;private set;}
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x08000080;return p;}}
 public RecordingPanel(Rectangle area,DateTime since,Action stop,Action restore){
  started=since;AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;TopMost=true;
  ClientSize=new Size(350,54);BackColor=Color.FromArgb(30,38,52);Font=new Font("Segoe UI",10);
  var work=Screen.FromRectangle(area).WorkingArea;
  Location=new Point(Math.Max(work.Left,Math.Min(work.Right-Width,area.Right-Width-12)),Math.Max(work.Top,Math.Min(work.Bottom-Height,area.Top+12)));
  elapsed.ForeColor=Color.White;elapsed.SetBounds(12,16,128,26);elapsed.Text="● 00:00:00";elapsed.Cursor=Cursors.SizeAll;Controls.Add(elapsed);
  var stopButton=new Button{Text=L.T("■ Стоп"),BackColor=Color.FromArgb(225,55,65),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};stopButton.SetBounds(145,9,90,36);stopButton.Click+=delegate{Hide();stop();};Controls.Add(stopButton);
  var restoreButton=new Button{Text=L.T("Открыть"),FlatStyle=FlatStyle.Flat,ForeColor=Color.White};restoreButton.SetBounds(245,9,92,36);restoreButton.Click+=delegate{Hide();restore();};Controls.Add(restoreButton);
  MouseEventHandler down=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left){dragging=true;dragOffset=new Point(Cursor.Position.X-Left,Cursor.Position.Y-Top);((Control)sender).Capture=true;}};
  MouseEventHandler move=delegate{if(dragging)Location=new Point(Cursor.Position.X-dragOffset.X,Cursor.Position.Y-dragOffset.Y);};
  MouseEventHandler up=delegate(object sender,MouseEventArgs e){dragging=false;((Control)sender).Capture=false;};
  MouseDown+=down;MouseMove+=move;MouseUp+=up;elapsed.MouseDown+=down;elapsed.MouseMove+=move;elapsed.MouseUp+=up;
  clock.Interval=500;clock.Tick+=delegate{elapsed.Text="● "+(DateTime.Now-started).ToString(@"hh\:mm\:ss");};clock.Start();
 }
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);uint affinity;ExcludedFromCapture=SetWindowDisplayAffinity(Handle,0x11)&&GetWindowDisplayAffinity(Handle,out affinity)&&affinity==0x11;}
 public bool ShowProtected(){var window=Handle;if(!ExcludedFromCapture)return false;Show();return true;}
 protected override void Dispose(bool disposing){if(disposing)clock.Dispose();base.Dispose(disposing);}
}
