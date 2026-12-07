using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
class EditorTests {
 static void Check(bool result,string message){if(!result)throw new Exception(message);}
 static Point Client(DrawingCanvas canvas,int x,int y){var r=(RectangleF)typeof(DrawingCanvas).GetProperty("ImageRect",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(canvas,null);return new Point((int)Math.Round(r.X+x*r.Width/320),(int)Math.Round(r.Y+y*r.Height/200));}
 static void Mouse(DrawingCanvas canvas,string name,Point p){typeof(Control).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(canvas,new object[]{new MouseEventArgs(MouseButtons.Left,1,p.X,p.Y,0)});}
 static void Drag(DrawingCanvas c,int x,int y,int xx,int yy){Mouse(c,"OnMouseDown",Client(c,x,y));Mouse(c,"OnMouseMove",Client(c,xx,yy));Mouse(c,"OnMouseUp",Client(c,xx,yy));}
 static bool Mark(Bitmap bitmap,int x,int y){var c=bitmap.GetPixel(x,y);return c.R<240||c.G<240||c.B<240;}
 [STAThread] static int Main(){Application.EnableVisualStyles();try{
  string root=AppDomain.CurrentDomain.BaseDirectory;Directory.CreateDirectory(Path.Combine(root,"test-editor"));
  using(var original=new Bitmap(320,200)){
   using(var g=Graphics.FromImage(original))g.Clear(Color.White);
   foreach(DrawingTool tool in new[]{DrawingTool.Pen,DrawingTool.Line,DrawingTool.Arrow,DrawingTool.Ellipse,DrawingTool.Rectangle}){
    using(var form=new Form{ClientSize=new Size(800,500)})using(var canvas=new DrawingCanvas(original)){
     form.Controls.Add(canvas);form.Show();Application.DoEvents();canvas.Tool=tool;canvas.Ink=Color.Red;canvas.LineWidth=6;Drag(canvas,40,40,150,130);
     using(var output=canvas.Export()){
      Check(output.Size==original.Size,"Размер изменился");
      Check(Mark(output,tool==DrawingTool.Ellipse?95:40,40),"Нет фигуры "+tool);
      output.Save(Path.Combine(root,"test-editor",tool+".png"));
     }
     canvas.Undo();using(var output=canvas.Export())Check(!Mark(output,40,40),"Undo не убрал фигуру");canvas.Redo();
     form.Close();
    }
   }
   using(var form=new Form{ClientSize=new Size(800,500)})using(var canvas=new DrawingCanvas(original)){
    form.Controls.Add(canvas);form.Show();Application.DoEvents();canvas.Tool=DrawingTool.Rectangle;canvas.Ink=Color.Blue;canvas.LineWidth=6;Drag(canvas,40,40,150,130);
    canvas.Tool=DrawingTool.Move;Drag(canvas,60,60,90,80);
    using(var result=canvas.Export()){Check(!Mark(result,40,80),"Фигура осталась на старом месте");Check(Mark(result,70,100),"Перемещение не сработало");}
    canvas.DeleteSelected();using(var result=canvas.Export())Check(!Mark(result,70,100),"Удаление не сработало");
    canvas.Undo();using(var result=canvas.Export())Check(Mark(result,70,100),"Undo удаления не сработал");
    canvas.Undo();using(var result=canvas.Export())Check(Mark(result,40,80),"Undo перемещения не сработал");
    canvas.Redo();using(var result=canvas.Export())Check(Mark(result,70,100),"Redo перемещения не сработал");
    canvas.Tool=DrawingTool.Move;Drag(canvas,90,90,90,90);canvas.SetInk(Color.Red);canvas.SetLineWidth(10);
    using(var result=canvas.Export())Check(result.GetPixel(70,100).R>200&&result.GetPixel(70,100).B<30,"Цвет выбранной фигуры не изменился");
    canvas.ClearDrawing();using(var result=canvas.Export())Check(!Mark(result,70,100),"Очистка не сработала");canvas.Undo();using(var result=canvas.Export())Check(Mark(result,70,100),"Undo очистки не сработал");
    form.Close();
   }
   using(var editor=new ScreenshotEditor(original,Screen.PrimaryScreen.Bounds)){
    editor.Show();Application.DoEvents();using(var ui=new Bitmap(editor.Width,editor.Height)){editor.DrawToBitmap(ui,new Rectangle(Point.Empty,ui.Size));ui.Save(Path.Combine(root,"test-editor","interface.png"));}editor.Close();Check(editor.Result==null,"Закрытие редактора создало снимок");
   }
  }
  string settingsFile=Path.Combine(root,"test-editor","settings.xml");var settings=new AppSettings{ScreenshotKey=(int)Keys.F8,ScreenshotModifiers=(int)Keys.Alt,QualityIndex=4};settings.Save(settingsFile);var loaded=AppSettings.Load(settingsFile);Check(loaded.ScreenshotKey==(int)Keys.F8&&loaded.ScreenshotModifiers==(int)Keys.Alt&&loaded.QualityIndex==4,"Настройки не сохранились");
  Check(new AppSettings().ScreenshotKey==(int)Keys.PrintScreen,"Неверная клавиша по умолчанию");
  loaded.VideoKey=loaded.ScreenshotKey;loaded.VideoModifiers=loaded.ScreenshotModifiers;bool rejected=false;try{loaded.Validate();}catch(InvalidDataException){rejected=true;}Check(rejected,"Дубликат клавиш принят");
  for(int i=0;i<VideoPreset.Names.Length;i++){Size size=VideoPreset.OutputSize(new Size(2560,1440),i);Console.WriteLine(VideoPreset.Names[i]+" -> "+size+", "+VideoPreset.Fps(i)+" fps");}
  Check(VideoPreset.OutputSize(new Size(2560,1440),0)==new Size(852,480),"480p preset");Check(VideoPreset.OutputSize(new Size(2560,1440),2)==new Size(1920,1080),"1080p preset");Check(VideoPreset.OutputSize(new Size(320,200),4)==new Size(320,200),"Область увеличена искусственно");
  Console.WriteLine("PASS: drawing, move, delete, undo/redo, cancel, settings, presets");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
