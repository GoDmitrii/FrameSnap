using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
class SelectionResizeTest {
 static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Drag(ScreenshotEditor editor,int edges,int dx,int dy){typeof(ScreenshotEditor).GetField("dragStart",Flags).SetValue(editor,typeof(ScreenshotEditor).GetField("selection",Flags).GetValue(editor));typeof(ScreenshotEditor).GetField("dragEdges",Flags).SetValue(editor,edges);typeof(ScreenshotEditor).GetMethod("ApplyDrag",Flags).Invoke(editor,new object[]{dx,dy});}
 [STAThread]static int Main(){Application.EnableVisualStyles();try{
  var monitor=Screen.PrimaryScreen.Bounds;var source=new Rectangle(monitor.X+200,monitor.Y+200,320,200);
  using(var image=new Bitmap(320,200)){using(var g=Graphics.FromImage(image))g.Clear(Color.White);
   using(var editor=new ScreenshotEditor(image,source)){
    editor.Show();Application.DoEvents();var canvas=(DrawingCanvas)typeof(ScreenshotEditor).GetField("canvas",Flags).GetValue(editor);canvas.Tool=DrawingTool.Rectangle;canvas.Ink=Color.Red;canvas.LineWidth=4;
    typeof(Control).GetMethod("OnMouseDown",Flags).Invoke(canvas,new object[]{new MouseEventArgs(MouseButtons.Left,1,40,40,0)});typeof(Control).GetMethod("OnMouseUp",Flags).Invoke(canvas,new object[]{new MouseEventArgs(MouseButtons.Left,1,100,100,0)});
    Drag(editor,5,-20,-10);Drag(editor,0,30,40);
    var rect=(Rectangle)typeof(ScreenshotEditor).GetField("selection",Flags).GetValue(editor);if(rect!=new Rectangle(210,230,340,210))throw new Exception("Неверные границы: "+rect);
    typeof(ScreenshotEditor).GetMethod("SaveResult",Flags).Invoke(editor,null);
    using(var result=editor.Result){if(result.Size!=new Size(340,210))throw new Exception("Размер PNG не обновился");var pixel=result.GetPixel(60,70);if(pixel.R<200||pixel.G>60)throw new Exception("Рисунок потерялся или сдвинулся относительно области");}
   }
   using(var editor=new ScreenshotEditor(image,source)){Drag(editor,1,10000,0);var rect=(Rectangle)typeof(ScreenshotEditor).GetField("selection",Flags).GetValue(editor);if(rect.Width!=16)throw new Exception("Область вывернулась наизнанку");Drag(editor,0,-10000,-10000);rect=(Rectangle)typeof(ScreenshotEditor).GetField("selection",Flags).GetValue(editor);if(rect.Left!=0||rect.Top!=0)throw new Exception("Область вышла за монитор");}
  }
  Console.WriteLine("PASS: resize, move, crop size, preserved drawings, edge limits");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
