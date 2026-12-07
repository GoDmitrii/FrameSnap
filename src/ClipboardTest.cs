using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
class ClipboardTest {
 [STAThread]static int Main(){Application.EnableVisualStyles();try{
  var screen=Screen.PrimaryScreen.Bounds;var flags=BindingFlags.Instance|BindingFlags.NonPublic;
  var bindings=new AppSettings{CopyKey=(int)Keys.F8,CopyModifiers=(int)Keys.Alt};
  string settingsPath=System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-editor","copy-settings.xml");bindings.Save(settingsPath);bindings=AppSettings.Load(settingsPath);if(bindings.CopyKey!=(int)Keys.F8||bindings.CopyModifiers!=(int)Keys.Alt)throw new Exception("Настройка копирования не сохранилась");
  using(var image=new Bitmap(320,200)){using(var g=Graphics.FromImage(image))g.Clear(Color.White);
   using(var editor=new ScreenshotEditor(image,new Rectangle(screen.X+100,screen.Y+100,320,200),bindings)){editor.Show();Application.DoEvents();var canvas=(DrawingCanvas)typeof(ScreenshotEditor).GetField("canvas",flags).GetValue(editor);canvas.Tool=DrawingTool.Rectangle;canvas.Ink=Color.Red;canvas.LineWidth=4;
    typeof(Control).GetMethod("OnMouseDown",flags).Invoke(canvas,new object[]{new MouseEventArgs(MouseButtons.Left,1,20,20,0)});typeof(Control).GetMethod("OnMouseUp",flags).Invoke(canvas,new object[]{new MouseEventArgs(MouseButtons.Left,1,80,60,0)});
    object[] previous={new Message(),Keys.Control|Keys.C};typeof(ScreenshotEditor).GetMethod("ProcessCmdKey",flags).Invoke(editor,previous);if(editor.IsDisposed)throw new Exception("Старое сочетание осталось активным");
    object[] args={new Message(),Keys.Alt|Keys.F8};var handled=(bool)typeof(ScreenshotEditor).GetMethod("ProcessCmdKey",flags).Invoke(editor,args);if(!handled||!editor.CopiedToClipboard||!editor.IsDisposed||editor.Result!=null)throw new Exception("Ctrl+C не завершил копирование");
   }
  }
  using(var pasted=Clipboard.GetImage()){if(pasted==null||pasted.Size!=new Size(320,200))throw new Exception("Неверное изображение в буфере");using(var bitmap=new Bitmap(pasted)){var pixel=bitmap.GetPixel(20,40);if(pixel.R<200||pixel.G>60)throw new Exception("В буфере нет рисунка");if(bitmap.GetPixel(150,100).ToArgb()!=Color.White.ToArgb())throw new Exception("В изображение попали элементы редактора");}}
  Console.WriteLine("PASS: Ctrl+C closes overlay; clipboard contains cropped image with drawings, without controls");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
