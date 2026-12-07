using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
class ScreenshotWorkflowTest {
 [STAThread] static int Main(){Application.EnableVisualStyles();try{
  string root=AppDomain.CurrentDomain.BaseDirectory;
  var assembly=Assembly.LoadFrom(Path.Combine(root,"FrameSnap.exe"));assembly.GetType("Bootstrap",true).GetMethod("Initialize").Invoke(null,null);
  var type=assembly.GetType("Recorder",true);var flags=BindingFlags.Instance|BindingFlags.NonPublic;
  using(var app=(Form)Activator.CreateInstance(type,new object[]{false})){
   string path=Path.Combine(root,"test-shots",Guid.NewGuid().ToString("N"));((TextBox)type.GetField("folder",flags).GetValue(app)).Text=path;
   var videoArea=new Rectangle(Screen.PrimaryScreen.Bounds.X,Screen.PrimaryScreen.Bounds.Y,640,360);type.GetField("area",flags).SetValue(app,(Rectangle?)videoArea);
   app.Show();Application.DoEvents();type.GetMethod("Start",flags).Invoke(app,null);
   int count=0;
   for(int i=0;i<=Screen.AllScreens.Length+1;i++){
    bool cancel=i>=Screen.AllScreens.Length,cancelPicker=i==Screen.AllScreens.Length;Rectangle target=Screen.AllScreens[cancel?0:i].Bounds;Exception failure=null;bool picked=false;
    using(var input=new System.Windows.Forms.Timer{Interval=100}){
     input.Tick+=delegate{
      if(picked){Form editor=null;foreach(Form form in Application.OpenForms)if(form.GetType().Name=="ScreenshotEditor")editor=form;if(editor==null)return;input.Stop();try{
       string shotsPath=Path.Combine(path,"Скриншоты");if(Directory.Exists(shotsPath)&&Directory.GetFiles(shotsPath,"*.png").Length!=count)throw new Exception("PNG сохранён до подтверждения");
       if(cancel){editor.Close();return;}
       var canvas=(Control)editor.GetType().GetField("canvas",flags).GetValue(editor);
       if(editor.FormBorderStyle!=FormBorderStyle.None||editor.ShowInTaskbar||editor.Bounds!=target)throw new Exception("Редактор не находится поверх выбранного монитора");
       if(canvas.RectangleToScreen(canvas.ClientRectangle)!=new Rectangle(target.X+20,target.Y+30,321,199))throw new Exception("Область сдвинута или масштабирована при редактировании");
       var rect=(RectangleF)canvas.GetType().GetProperty("ImageRect",flags).GetValue(canvas,null);
       var a=new Point((int)(canvas.Width*.15),(int)(canvas.Height*.2));var b=new Point((int)(canvas.Width*.7),(int)(canvas.Height*.7));
       typeof(Control).GetMethod("OnMouseDown",flags).Invoke(canvas,new object[]{new MouseEventArgs(MouseButtons.Left,1,a.X,a.Y,0)});
       typeof(Control).GetMethod("OnMouseUp",flags).Invoke(canvas,new object[]{new MouseEventArgs(MouseButtons.Left,1,b.X,b.Y,0)});
       editor.GetType().GetMethod("SaveResult",flags).Invoke(editor,null);
      }catch(Exception e){failure=e;editor.Close();}return;}
      Form selected=null;int overlays=0;foreach(Form form in Application.OpenForms)if(form.GetType().Name=="Selector"){overlays++;if(form.Bounds==target)selected=form;}
      if(overlays!=Screen.AllScreens.Length||selected==null)return;try{
       if(cancelPicker){input.Stop();selected.Close();}else{picked=true;
        typeof(Control).GetMethod("OnMouseDown",flags).Invoke(selected,new object[]{new MouseEventArgs(MouseButtons.Left,1,20,30,0)});
        typeof(Control).GetMethod("OnMouseUp",flags).Invoke(selected,new object[]{new MouseEventArgs(MouseButtons.Left,1,341,229,0)});
       }
      }catch(Exception e){failure=e;selected.Close();}
     };
     input.Start();type.GetMethod("TakeScreenshot",flags).Invoke(app,null);
     var deadline=DateTime.UtcNow.AddSeconds(10);while((bool)type.GetField("takingScreenshot",flags).GetValue(app)&&DateTime.UtcNow<deadline){Application.DoEvents();Thread.Sleep(20);}
    }
    if(failure!=null)throw failure;
    if((bool)type.GetField("takingScreenshot",flags).GetValue(app))throw new Exception("Скриншот не завершился");
    string[] files=Directory.GetFiles(Path.Combine(path,"Скриншоты"),"*.png");
    if(!cancel)count++;if(files.Length!=count)throw new Exception("Неверное число скриншотов");
    if(!cancel){Array.Sort(files);using(var image=Image.FromFile(files[files.Length-1]))if(image.Size!=new Size(321,199))throw new Exception("Неверный размер PNG");}
    if((Rectangle?)type.GetField("area",flags).GetValue(app)!=videoArea)throw new Exception("Скриншот изменил область видео");
    if(type.GetField("process",flags).GetValue(app)==null)throw new Exception("Запись видео остановилась");
    Console.WriteLine(cancel?"PASS: cancel without PNG":"PASS: edited screenshot on "+Screen.AllScreens[i].DeviceName);
   }
   type.GetMethod("Stop",flags).Invoke(app,null);var end=DateTime.UtcNow.AddSeconds(30);
   while((type.GetField("process",flags).GetValue(app)!=null||(bool)type.GetField("finalizing",flags).GetValue(app))&&DateTime.UtcNow<end){Application.DoEvents();Thread.Sleep(20);}
   if(!((Label)type.GetField("status",flags).GetValue(app)).Text.StartsWith("Сохранено:"))throw new Exception("Видео не сохранено");
   Console.WriteLine("PASS: video kept recording; region preserved");app.Close();
  }return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
