using System;
using System.IO;
using System.Xml.Serialization;
using System.Windows.Forms;
using System.Drawing;

public class AppSettings {
 public int ScreenshotKey=(int)Keys.PrintScreen;public int ScreenshotModifiers=0;
 public int VideoKey=(int)Keys.F9;public int VideoModifiers=(int)(Keys.Control|Keys.Shift);
 public int CopyKey=(int)Keys.C;public int CopyModifiers=(int)Keys.Control;
 public int AreaVideoKey=(int)Keys.F8;public int AreaVideoModifiers=(int)(Keys.Control|Keys.Shift);
 public int QualityIndex=2;
 public string MonitorName="",MicrophoneId="",OutputFolder="";
 public bool RecordCursor=true,RecordSystemAudio=true,RecordMicrophone=false,HasRecordingArea=false;
 public int AreaX,AreaY,AreaWidth,AreaHeight;
 public int DrawingColor=Color.FromArgb(244,67,54).ToArgb(),DrawingWidth=4;

 public static string FilePath {get{return Environment.GetEnvironmentVariable("SCREENRECORDER_SETTINGS_FILE")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ScreenRecorder","settings.xml");}}
 public static AppSettings Load(string path){foreach(string candidate in new[]{path,path+".bak"})try{using(var file=File.OpenRead(candidate)){var value=(AppSettings)new XmlSerializer(typeof(AppSettings)).Deserialize(file);value.Validate();return value;}}catch{}return new AppSettings();}
 public void Validate(){
  if(QualityIndex<0||QualityIndex>5)QualityIndex=2;
  int mask=(int)(Keys.Control|Keys.Shift|Keys.Alt);ScreenshotModifiers&=mask;VideoModifiers&=mask;AreaVideoModifiers&=mask;CopyModifiers&=mask;
  int[] keys={ScreenshotKey,VideoKey,AreaVideoKey,CopyKey},mods={ScreenshotModifiers,VideoModifiers,AreaVideoModifiers,CopyModifiers};
  for(int i=0;i<keys.Length;i++){if(!ValidKey(keys[i]))throw new InvalidDataException("Некорректная горячая клавиша");for(int j=0;j<i;j++)if(keys[i]==keys[j]&&mods[i]==mods[j])throw new InvalidDataException("Горячие клавиши должны отличаться");}
  Keys copy=(Keys)CopyKey|(Keys)CopyModifiers;if(copy==Keys.Enter||copy==Keys.Escape||copy==Keys.Delete||copy==(Keys.Control|Keys.Z)||copy==(Keys.Control|Keys.Y))throw new InvalidDataException("Это сочетание уже используется в редакторе");
 }
 public static bool ValidKey(int value){return value>0&&value<256&&value!=(int)Keys.ControlKey&&value!=(int)Keys.ShiftKey&&value!=(int)Keys.Menu&&value!=(int)Keys.LWin&&value!=(int)Keys.RWin;}
 public void Save(string path){Validate();Directory.CreateDirectory(Path.GetDirectoryName(path));string temp=path+".tmp";using(var file=File.Create(temp))new XmlSerializer(typeof(AppSettings)).Serialize(file,this);if(File.Exists(path))File.Replace(temp,path,path+".bak");else File.Move(temp,path);}
 public AppSettings Copy(){return (AppSettings)MemberwiseClone();}
 public static uint NativeModifiers(int modifiers){var m=(Keys)modifiers;return (uint)(((m&Keys.Alt)!=0?1:0)|((m&Keys.Control)!=0?2:0)|((m&Keys.Shift)!=0?4:0)|0x4000);}
 public static string KeyName(int key,int modifiers){return (((Keys)modifiers&Keys.Control)!=0?"Ctrl+":"")+(((Keys)modifiers&Keys.Alt)!=0?"Alt+":"")+(((Keys)modifiers&Keys.Shift)!=0?"Shift+":"")+(key==(int)Keys.PrintScreen?"PrtScr":(key>=(int)Keys.D0&&key<=(int)Keys.D9?(key-(int)Keys.D0).ToString():((Keys)key).ToString()));}
}
sealed class HotkeySettingsForm:Form {
 public AppSettings Result;
 public HotkeySettingsForm(AppSettings settings){
  Result=settings.Copy();Text="FrameSnap — Настройки горячих клавиш";Font=new Font("Segoe UI",10);ClientSize=new Size(570,395);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;StartPosition=FormStartPosition.CenterParent;
  Controls.Add(new Label{Text="Горячие клавиши",Font=new Font("Segoe UI",17,FontStyle.Bold),AutoSize=true,Location=new Point(20,18)});
  Controls.Add(new Label{Text="Нажмите поле и нужную клавишу или сочетание с Ctrl, Alt, Shift.",AutoSize=true,Location=new Point(20,62)});
  Controls.Add(new Label{Text="Скриншот области экрана",AutoSize=true,Location=new Point(20,108)});
  Controls.Add(new Label{Text="Запись / Стоп видео",AutoSize=true,Location=new Point(20,158)});
  var shot=KeyField(300,103,Result.ScreenshotKey,Result.ScreenshotModifiers,delegate(int key,int mod){Result.ScreenshotKey=key;Result.ScreenshotModifiers=mod;});
  var video=KeyField(300,153,Result.VideoKey,Result.VideoModifiers,delegate(int key,int mod){Result.VideoKey=key;Result.VideoModifiers=mod;});
  Controls.Add(new Label{Text="Выбрать область и начать запись",AutoSize=true,Location=new Point(20,208)});
  var areaVideo=KeyField(300,203,Result.AreaVideoKey,Result.AreaVideoModifiers,delegate(int key,int mod){Result.AreaVideoKey=key;Result.AreaVideoModifiers=mod;});
  Controls.Add(new Label{Text="Копировать скриншот в буфер",AutoSize=true,Location=new Point(20,258)});
  var copy=KeyField(300,253,Result.CopyKey,Result.CopyModifiers,delegate(int key,int mod){Result.CopyKey=key;Result.CopyModifiers=mod;});
  Controls.Add(new Label{Text="Копирование работает после выделения, в режиме редактирования.",AutoSize=true,Location=new Point(20,300)});
  var defaults=new Button{Text="По умолчанию",Location=new Point(20,340),Size=new Size(145,36)};defaults.Click+=delegate{var d=new AppSettings();Result.ScreenshotKey=d.ScreenshotKey;Result.ScreenshotModifiers=d.ScreenshotModifiers;Result.VideoKey=d.VideoKey;Result.VideoModifiers=d.VideoModifiers;Result.AreaVideoKey=d.AreaVideoKey;Result.AreaVideoModifiers=d.AreaVideoModifiers;areaVideo.Text=AppSettings.KeyName(d.AreaVideoKey,d.AreaVideoModifiers);Result.CopyKey=d.CopyKey;Result.CopyModifiers=d.CopyModifiers;copy.Text=AppSettings.KeyName(d.CopyKey,d.CopyModifiers);shot.Text=AppSettings.KeyName(d.ScreenshotKey,d.ScreenshotModifiers);video.Text=AppSettings.KeyName(d.VideoKey,d.VideoModifiers);};Controls.Add(defaults);
  var save=new Button{Text="Сохранить",Location=new Point(300,340),Size=new Size(120,36)};save.Click+=delegate{try{Result.Validate();DialogResult=DialogResult.OK;Close();}catch(Exception e){MessageBox.Show(this,e.Message,"Проверьте сочетания");}};Controls.Add(save);
  var cancel=new Button{Text="Отмена",Location=new Point(430,340),Size=new Size(115,36),DialogResult=DialogResult.Cancel};Controls.Add(cancel);
 }
 TextBox KeyField(int x,int y,int key,int mod,Action<int,int> changed){var field=new TextBox{Location=new Point(x,y),Width=245,ReadOnly=true,Text=AppSettings.KeyName(key,mod),BackColor=Color.White};
  KeyEventHandler capture=delegate(object sender,KeyEventArgs e){e.SuppressKeyPress=true;if(!AppSettings.ValidKey((int)e.KeyCode))return;int modifiers=(int)e.Modifiers;changed((int)e.KeyCode,modifiers);field.Text=AppSettings.KeyName((int)e.KeyCode,modifiers);};
  field.KeyDown+=capture;field.KeyUp+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.PrintScreen)capture(sender,e);};Controls.Add(field);return field;
 }
}
