using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
class MonitorSelectionTest {
 [STAThread] static int Main(){
  Application.EnableVisualStyles();
  try{
   var assembly=Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"FrameSnap.exe"));
   assembly.GetType("Bootstrap",true).GetMethod("Initialize").Invoke(null,null);
   var type=assembly.GetType("Recorder",true);var flags=BindingFlags.NonPublic|BindingFlags.Instance;
   using(var app=(Form)Activator.CreateInstance(type,new object[]{false})){
    app.Show();Application.DoEvents();
    var combo=(ComboBox)type.GetField("screens",flags).GetValue(app);
    var button=(Button)type.GetField("region",flags).GetValue(app);
    var reset=(Button)type.GetField("resetRegion",flags).GetValue(app);
    for(int i=0;i<Screen.AllScreens.Length;i++){
     combo.SelectedIndex=i;
     // Keep the app on the primary monitor while selecting another display.
     app.Location=new Point(Screen.PrimaryScreen.WorkingArea.X+40,Screen.PrimaryScreen.WorkingArea.Y+40);
     var target=Screen.AllScreens[i].Bounds;Exception failure=null;
     using(var click=new Timer{Interval=300}){
      click.Tick+=delegate{click.Stop();try{
       Form selector=null;foreach(Form form in Application.OpenForms)if(form.GetType().Name=="Selector")selector=form;
       if(selector==null)throw new Exception("Окно выделения не открыто");
       if(selector.Bounds!=target)throw new Exception("Окно выделения: "+selector.Bounds+", ожидается "+target);
       typeof(Control).GetMethod("OnMouseDown",flags).Invoke(selector,new object[]{new MouseEventArgs(MouseButtons.Left,1,20,30,0)});
       typeof(Control).GetMethod("OnMouseUp",flags).Invoke(selector,new object[]{new MouseEventArgs(MouseButtons.Left,1,340,230,0)});
      }catch(Exception e){failure=e;foreach(Form form in Application.OpenForms)if(form.GetType().Name=="Selector"){form.Close();break;}}};
      click.Start();button.PerformClick();
     }
     if(failure!=null)throw failure;
     var selected=(Rectangle?)type.GetField("area",flags).GetValue(app);
     var expected=new Rectangle(target.X+20,target.Y+30,320,200);
     if(selected!=expected)throw new Exception("Неверные координаты области: "+selected+", ожидается "+expected);
     reset.PerformClick();if(type.GetField("area",flags).GetValue(app)!=null)throw new Exception("Сброс не сработал");
     Console.WriteLine("PASS: "+Screen.AllScreens[i].DeviceName+" "+target+" -> "+selected);
    }
    app.Close();
   }
   return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
}
