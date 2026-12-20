using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Threading;
using NAudio.CoreAudioApi;

class Recorder : Form {
 [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint key);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 ComboBox screens=new ComboBox(), quality=new ComboBox(), audio=new ComboBox();
 Button start=new Button(), stop=new Button(), region=new Button(),resetRegion=new Button(),screenshot=new Button();
 TextBox folder=new TextBox(); Label status=new Label(); CheckBox cursor=new CheckBox(),systemAudio=new CheckBox(),microphone=new CheckBox();
 readonly List<string> microphoneIds=new List<string>();
 readonly List<AudioTrack> tracks=new List<AudioTrack>();
 AudioTrack micTrack;
 Process process; Rectangle? area; string output,videoFile,workFolder; StringBuilder errors=new StringBuilder(); DateTime since; bool stopping,closing,finalizing;
 System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
 bool takingScreenshot,choosingRecordingArea,loadingPreferences=true;readonly System.Windows.Forms.Timer preferenceSave=new System.Windows.Forms.Timer();
 AppSettings settings=AppSettings.Load(AppSettings.FilePath);Label shortcutHint=new Label();Button settingsButton=new Button();
 readonly bool useGlobalHotkeys;
 RecordingPanel recordingPanel;Rectangle recordingArea;
 RecordingFrame recordingFrame;bool recordingHasArea;
 NotifyIcon tray;ContextMenuStrip trayMenu;bool exitRequested;
 bool checkingUpdate,downloadingUpdate;readonly System.Windows.Forms.Timer updateCheckTimer=new System.Windows.Forms.Timer();
 HotkeyWindow hotkeyWindow;readonly EventWaitHandle updateSignal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\FrameSnap.ExitForUpdate");readonly System.Windows.Forms.Timer updateWatch=new System.Windows.Forms.Timer();
 string FF { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tools","ffmpeg.exe"); } }
 public Recorder():this(true){}
 public Recorder(bool globalHotkeys){useGlobalHotkeys=globalHotkeys;L.Initialize(settings.Language);settings.Language=L.Language;
  Text=L.T("FrameSnap 1.4.0 • Видео и скриншоты"); ClientSize=new Size(620,600); FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false; StartPosition=FormStartPosition.CenterScreen;
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  Font=new Font("Segoe UI",10); BackColor=Color.FromArgb(245,247,251);
  var title=new Label{Text="FrameSnap",Font=new Font("Segoe UI",23,FontStyle.Bold),AutoSize=true,Location=new Point(25,20)};Controls.Add(title);
  settingsButton.Text=L.T("☰ Настройки");settingsButton.SetBounds(430,25,165,36);var menu=new ContextMenuStrip();menu.Items.Add(L.T("Проверить обновления…"),null,delegate{CheckUpdates(true);});menu.Items.Add(L.T("Горячие клавиши…"),null,delegate{EditHotkeys();});menu.Items.Add(L.T("О программе — версия 1.4.0"),null,delegate{MessageBox.Show(this,L.T("FrameSnap\nВерсия 1.4.0\nЗапись экрана и скриншоты"),L.T("О FrameSnap"),MessageBoxButtons.OK,MessageBoxIcon.Information);});settingsButton.Click+=delegate{menu.Show(settingsButton,new Point(0,settingsButton.Height));};Controls.Add(settingsButton);
  var startupItem=new ToolStripMenuItem(L.T("Запускать при старте Windows"));
  menu.Opening+=delegate{try{startupItem.Checked=WindowsStartup.IsEnabled();startupItem.Enabled=true;}catch{startupItem.Enabled=false;}};
  startupItem.Click+=delegate{try{bool enabled=!WindowsStartup.IsEnabled();WindowsStartup.SetEnabled(enabled,Application.ExecutablePath);startupItem.Checked=enabled;status.Text=enabled?L.T("Автозапуск включён — при входе в Windows программа свернётся"):L.T("Автозапуск выключен");}catch(Exception e){MessageBox.Show(this,e.Message,L.T("Не удалось изменить автозапуск"));}};
  menu.Items.Add(new ToolStripSeparator());menu.Items.Add(startupItem);menu.Items.Add(LanguageMenu());
  AddLabel(L.T("Область записи видео"),25,85); screens.SetBounds(25,110,265,30);screens.DropDownStyle=ComboBoxStyle.DropDownList;
  for(int i=0;i<Screen.AllScreens.Length;i++){var s=Screen.AllScreens[i];screens.Items.Add(L.T("Монитор ")+(i+1)+" — "+s.Bounds.Width+" × "+s.Bounds.Height);}screens.SelectedIndex=0;Controls.Add(screens);
  region.Text=L.T("Выбрать область");region.SetBounds(300,108,180,34);region.Click+=delegate{SelectRecordingArea(false);};Controls.Add(region);
  resetRegion.Text=L.T("Сбросить");resetRegion.Enabled=false;resetRegion.SetBounds(490,108,105,34);resetRegion.Click+=delegate{ResetRegion();};Controls.Add(resetRegion);
  screens.SelectedIndexChanged+=delegate{ResetRegion();};
  AddLabel(L.T("Качество видео (без увеличения исходного размера)"),25,155);
  quality.SetBounds(25,180,390,30);quality.DropDownStyle=ComboBoxStyle.DropDownList;quality.Items.AddRange(VideoPreset.Names);quality.SelectedIndex=settings.QualityIndex;Controls.Add(quality);
  cursor.Text=L.T("Записывать курсор");cursor.Checked=true;cursor.SetBounds(430,178,180,32);Controls.Add(cursor);
  systemAudio.Text=L.T("Звук компьютера");systemAudio.Checked=true;systemAudio.SetBounds(25,225,250,28);Controls.Add(systemAudio);
  microphone.Text=L.T("Микрофон");microphone.SetBounds(320,225,250,28);Controls.Add(microphone);
  microphone.CheckedChanged+=delegate{
   if(micTrack!=null)micTrack.Muted=!microphone.Checked;
   else if(microphone.Checked&&process!=null&&!stopping&&!finalizing){try{var track=new AudioTrack(false,microphoneIds[audio.SelectedIndex],Path.Combine(workFolder,"microphone.wav"));try{track.Start((DateTime.Now-since).TotalSeconds);}catch{track.Dispose();throw;}micTrack=track;tracks.Add(track);}catch(Exception e){microphone.Checked=false;MessageBox.Show(e.Message,L.T("Микрофон недоступен"));}}
  };
  AddLabel(L.T("Микрофон можно выключать и включать во время записи"),25,260);
  audio.SetBounds(25,288,570,30);audio.DropDownStyle=ComboBoxStyle.DropDownList;Controls.Add(audio);
  AddLabel(L.T("Папка для видео MP4"),25,338);folder.SetBounds(25,365,455,30);folder.Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),"FrameSnap");Controls.Add(folder);
  var browse=new Button{Text=L.T("Обзор…")};browse.SetBounds(490,362,105,34);browse.Click+=delegate{using(var d=new FolderBrowserDialog()){if(d.ShowDialog()==DialogResult.OK)folder.Text=d.SelectedPath;}};Controls.Add(browse);
  start.Text=L.T("●  Начать запись");start.SetBounds(25,418,205,45);start.BackColor=Color.FromArgb(38,99,230);start.ForeColor=Color.White;start.FlatStyle=FlatStyle.Flat;start.Click+=delegate{Start();};Controls.Add(start);
  stop.Text=L.T("■  Остановить");stop.SetBounds(245,418,165,45);stop.Enabled=false;stop.Click+=delegate{Stop();};Controls.Add(stop);
  var open=new Button{Text=L.T("Открыть папку")};open.SetBounds(425,418,170,45);open.Click+=delegate{OpenOutputFolder(false);};Controls.Add(open);
  screenshot.Text=L.T("Сделать скриншот");screenshot.SetBounds(25,478,280,40);screenshot.Click+=delegate{TakeScreenshot();};Controls.Add(screenshot);
  var openShots=new Button{Text=L.T("Открыть скриншоты")};openShots.SetBounds(320,478,275,40);openShots.Click+=delegate{OpenOutputFolder(true);};Controls.Add(openShots);
  status.SetBounds(25,536,575,30);status.Text=L.T("Готово");Controls.Add(status);
  shortcutHint.SetBounds(25,570,575,25);shortcutHint.Font=new Font("Segoe UI",9);Controls.Add(shortcutHint);UpdateHotkeyHint();
  timer.Interval=500;timer.Tick+=delegate{if(process!=null&&!stopping)status.Text=L.T("● Идёт запись  ")+(DateTime.Now-since).ToString(@"hh\:mm\:ss")+" • "+AppSettings.KeyName(settings.VideoKey,settings.VideoModifiers)+L.T(" — стоп");};
  Shown+=delegate{string failure=RegisterShortcuts(settings);if(failure!=null)status.Text=failure;LoadAudio();loadingPreferences=true;try{int mic=microphoneIds.IndexOf(settings.MicrophoneId);if(mic>=0)audio.SelectedIndex=mic;microphone.Checked=settings.RecordMicrophone&&microphoneIds.Count>0;}finally{loadingPreferences=false;}};
  FormClosing+=delegate(object sender,FormClosingEventArgs e){if(!exitRequested&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;HideToTray();return;}if(process!=null||finalizing||takingScreenshot){e.Cancel=true;closing=true;Stop();}else{UnregisterShortcuts();SavePreferences();}};
  Resize+=delegate{UpdateRecordingPanel();};FormClosed+=delegate{CloseRecordingPanel();};
  foreach(Control button in Controls)if(button is Button){while(button.Font.Size>8.5f&&TextRenderer.MeasureText(button.Text,button.Font).Width+16>button.Width)button.Font=new Font(button.Font.FontFamily,button.Font.Size-.5f,button.Font.Style);}
  RestorePreferences();preferenceSave.Interval=500;preferenceSave.Tick+=delegate{preferenceSave.Stop();SavePreferences();};
  EventHandler changed=delegate{if(!loadingPreferences){preferenceSave.Stop();preferenceSave.Start();}};
  quality.SelectedIndexChanged+=changed;screens.SelectedIndexChanged+=changed;audio.SelectedIndexChanged+=changed;folder.TextChanged+=changed;cursor.CheckedChanged+=changed;systemAudio.CheckedChanged+=changed;microphone.CheckedChanged+=changed;
  loadingPreferences=false;
  InitializeTray();if(useGlobalHotkeys){updateCheckTimer.Interval=30000;updateCheckTimer.Tick+=delegate{updateCheckTimer.Interval=4*60*60*1000;CheckUpdates(false);};updateCheckTimer.Start();}updateWatch.Interval=250;updateWatch.Tick+=delegate{if(updateSignal.WaitOne(0))ExitForUpdate();};updateWatch.Start();
 }
 void RestorePreferences(){
  int monitor=-1;for(int i=0;i<Screen.AllScreens.Length;i++)if(Screen.AllScreens[i].DeviceName==settings.MonitorName)monitor=i;
  if(monitor>=0)screens.SelectedIndex=monitor;
  cursor.Checked=settings.RecordCursor;systemAudio.Checked=settings.RecordSystemAudio;
  if(!String.IsNullOrWhiteSpace(settings.OutputFolder))folder.Text=settings.OutputFolder;
 }
 void SavePreferences(){if(loadingPreferences||IsDisposed)return;try{
  settings.QualityIndex=quality.SelectedIndex;settings.OutputFolder=folder.Text;settings.RecordCursor=cursor.Checked;settings.RecordSystemAudio=systemAudio.Checked;settings.RecordMicrophone=microphone.Checked;
  if(audio.SelectedIndex>=0&&audio.SelectedIndex<microphoneIds.Count)settings.MicrophoneId=microphoneIds[audio.SelectedIndex];
  if(screens.SelectedIndex>=0)settings.MonitorName=Screen.AllScreens[screens.SelectedIndex].DeviceName;
  settings.Save(AppSettings.FilePath);
 }catch(Exception e){status.Text=L.T("Не удалось сохранить настройки: ")+e.Message;}}
 bool UpdateBusy(){return process!=null||finalizing||takingScreenshot||choosingRecordingArea;}
 void CheckUpdates(bool manual){if(checkingUpdate||downloadingUpdate||exitRequested)return;if(UpdateBusy()){if(manual)MessageBox.Show(L.T("Завершите запись или редактирование перед обновлением."),"FrameSnap");return;}checkingUpdate=true;
  ThreadPool.QueueUserWorkItem(delegate{UpdateInfo update=null;string error=null;try{update=AppUpdater.Check();}catch(Exception e){error=e.Message;}
   if(IsDisposed||Disposing)return;try{BeginInvoke((Action)delegate{checkingUpdate=false;if(exitRequested)return;if(error!=null){if(manual)MessageBox.Show(L.T("Не удалось проверить обновления.\n")+error,"FrameSnap");return;}
    var installed=System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;if(!AppUpdater.IsNewer(update.Version,installed)){if(manual)MessageBox.Show(L.T("Установлена актуальная версия FrameSnap.\nУстановлено: ")+installed+L.T("\nНа GitHub: ")+update.Version,L.T("Обновления"));return;}
    if(UpdateBusy())return;if(!manual){tray.ShowBalloonTip(10000,L.T("Доступна FrameSnap ")+update.Version,L.T("Нажмите, чтобы скачать обновление."),ToolTipIcon.Info);return;}
    if(MessageBox.Show(L.T("Доступна версия ")+update.Version+L.T(". Скачать и запустить установщик?"),L.T("Обновление FrameSnap"),MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
    downloadingUpdate=true;status.Text=L.T("Загрузка обновления…");ThreadPool.QueueUserWorkItem(delegate{string installer=null,failure=null;try{installer=AppUpdater.Download(update);}catch(Exception e){failure=e.Message;}if(IsDisposed||Disposing)return;try{BeginInvoke((Action)delegate{downloadingUpdate=false;if(exitRequested)return;if(failure!=null){MessageBox.Show(failure,L.T("Не удалось скачать обновление"));return;}if(UpdateBusy()){MessageBox.Show(L.T("Загрузка завершена. Закончите запись и повторите проверку обновлений."),"FrameSnap");return;}try{if(!AppUpdater.Verify(installer,update.Hash))throw new IOException(L.T("Установщик изменён после загрузки"));Process.Start(new ProcessStartInfo(installer){UseShellExecute=true});status.Text=L.T("Установщик обновления запущен");}catch(Exception e){MessageBox.Show(e.Message,L.T("Не удалось запустить обновление"));}});}catch(InvalidOperationException){}});
   });}catch(InvalidOperationException){}
  });
 }
 void OpenOutputFolder(bool screenshots){try{string path=screenshots?Path.Combine(folder.Text,L.T("Скриншоты")):folder.Text;Directory.CreateDirectory(path);Process.Start("explorer.exe",Quote(path));}catch(Exception e){MessageBox.Show(e.Message,L.T("Не удалось открыть папку"));}}
 void InitializeTray(){
  trayMenu=new ContextMenuStrip();
  trayMenu.Items.Add(L.T("Открыть программу"),null,delegate{RestoreFromTray();});
  trayMenu.Items.Add(L.T("Открыть папку"),null,delegate{OpenOutputFolder(false);});
  trayMenu.Items.Add(L.T("Открыть скриншоты"),null,delegate{OpenOutputFolder(true);});
  trayMenu.Items.Add(new ToolStripSeparator());
  var monitors=new ToolStripMenuItem(L.T("Монитор для записи"));
  for(int i=0;i<screens.Items.Count;i++){
   int index=i;var item=new ToolStripMenuItem(screens.Items[i].ToString());
   item.Click+=delegate{if(process!=null||finalizing||takingScreenshot||choosingRecordingArea||!screens.Enabled)return;screens.SelectedIndex=index;foreach(ToolStripMenuItem entry in monitors.DropDownItems)entry.Checked=entry==item;};
   monitors.DropDownItems.Add(item);
  }
  Action refreshMonitors=delegate{monitors.Enabled=process==null&&!finalizing&&!takingScreenshot&&!choosingRecordingArea&&screens.Enabled;for(int i=0;i<monitors.DropDownItems.Count;i++)((ToolStripMenuItem)monitors.DropDownItems[i]).Checked=i==screens.SelectedIndex;};
  monitors.DropDownOpening+=delegate{refreshMonitors();};trayMenu.Items.Add(monitors);
  trayMenu.Items.Add(L.T("Сделать скриншот"),null,delegate{TakeScreenshot();});
  var selectArea=trayMenu.Items.Add(L.T("Выбрать область и начать запись"),null,delegate{SelectRecordingArea(true);});
  var cursorItem=new ToolStripMenuItem(L.T("Записывать курсор"));cursorItem.Click+=delegate{if(process==null&&!finalizing&&!choosingRecordingArea)cursor.Checked=!cursor.Checked;cursorItem.Checked=cursor.Checked;};trayMenu.Items.Add(cursorItem);
  var video=trayMenu.Items.Add(L.T("Начать запись"),null,delegate{if(process!=null)Stop();else Start();});
  trayMenu.Items.Add(new ToolStripSeparator());trayMenu.Items.Add(L.T("Горячие клавиши…"),null,delegate{RestoreFromTray();EditHotkeys();});
  trayMenu.Items.Add(L.T("Проверить обновления…"),null,delegate{CheckUpdates(true);});trayMenu.Items.Add(new ToolStripSeparator());trayMenu.Items.Add(LanguageMenu());trayMenu.Items.Add(L.T("Выход"),null,delegate{ExitApplication();});
  trayMenu.Opening+=delegate{cursorItem.Checked=cursor.Checked;cursorItem.Enabled=process==null&&!finalizing&&!choosingRecordingArea;video.Text=process!=null?L.T("Остановить запись"):L.T("Начать запись");video.Enabled=!finalizing&&!takingScreenshot&&!choosingRecordingArea;selectArea.Enabled=process==null&&!finalizing&&!takingScreenshot&&!choosingRecordingArea;refreshMonitors();};
  tray=new NotifyIcon{Icon=Icon,Text=L.T("FrameSnap 1.4.0 — видео и скриншоты"),ContextMenuStrip=trayMenu,Visible=true};tray.DoubleClick+=delegate{RestoreFromTray();};tray.BalloonTipClicked+=delegate{CheckUpdates(true);};
 }
 public void HideToTray(){SavePreferences();ShowInTaskbar=false;WindowState=FormWindowState.Minimized;Hide();UpdateRecordingPanel();}
 void RestoreFromTray(){ShowInTaskbar=true;Show();WindowState=FormWindowState.Normal;Activate();SetForegroundWindow(Handle);}
 ToolStripMenuItem LanguageMenu(){var menu=new ToolStripMenuItem(L.T("Язык")+" / Language");for(int i=0;i<L.Codes.Length;i++){string code=L.Codes[i];var item=new ToolStripMenuItem(L.Names[i]){Checked=L.Language==code};item.Click+=delegate{if(UpdateBusy()||downloadingUpdate)return;SavePreferences();string previous=settings.Language;try{settings.Language=code;settings.Save(AppSettings.FilePath);Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--language-restart"){UseShellExecute=true});ExitApplication();}catch(Exception e){settings.Language=previous;MessageBox.Show(this,e.Message,"FrameSnap");}};menu.DropDownItems.Add(item);}menu.DropDownOpening+=delegate{menu.Enabled=true;foreach(ToolStripItem item in menu.DropDownItems)item.Enabled=!UpdateBusy()&&!downloadingUpdate;};return menu;}
 void ExitApplication(){exitRequested=true;closing=true;Close();}
 protected override void Dispose(bool disposing){if(disposing){preferenceSave.Dispose();updateCheckTimer.Dispose();updateWatch.Dispose();updateSignal.Dispose();UnregisterShortcuts();if(hotkeyWindow!=null){hotkeyWindow.Dispose();hotkeyWindow=null;}if(tray!=null){tray.Visible=false;tray.Dispose();tray=null;}if(trayMenu!=null){trayMenu.Dispose();trayMenu=null;}CloseRecordingPanel();timer.Dispose();}base.Dispose(disposing);}
 void CloseRecordingPanel(){if(recordingPanel!=null){recordingPanel.Dispose();recordingPanel=null;}if(recordingFrame!=null){recordingFrame.Dispose();recordingFrame=null;}}
 void UpdateRecordingPanel(){
  bool showFrame=process!=null&&!stopping&&!finalizing&&!takingScreenshot&&recordingHasArea;
  if(showFrame){if(recordingFrame==null)recordingFrame=new RecordingFrame(recordingArea);recordingFrame.ShowProtected();}
  else if(recordingFrame!=null)recordingFrame.Hide();
  if(process==null||stopping||finalizing||takingScreenshot||WindowState!=FormWindowState.Minimized){if(recordingPanel!=null)recordingPanel.Hide();return;}
  if(recordingPanel==null)recordingPanel=new RecordingPanel(recordingArea,since,Stop,RestoreFromTray);
  if(!recordingPanel.ShowProtected())status.Text=L.T("Панель скрыта: Windows не разрешила исключить её из записи. Используйте горячую клавишу.");
 }
 void UpdateHotkeyHint(){shortcutHint.Text=AppSettings.KeyName(settings.ScreenshotKey,settings.ScreenshotModifiers)+L.T(" — скриншот • ")+AppSettings.KeyName(settings.VideoKey,settings.VideoModifiers)+L.T(" — запись / стоп");}
 void UnregisterShortcuts(){if(hotkeyWindow!=null){UnregisterHotKey(hotkeyWindow.Handle,1);UnregisterHotKey(hotkeyWindow.Handle,2);UnregisterHotKey(hotkeyWindow.Handle,3);}}
 void OnGlobalHotkey(int id){if(IsDisposed||exitRequested)return;if(id==1){if(process!=null)Stop();else Start();}else if(id==2)TakeScreenshot();else if(id==3)SelectRecordingArea(true);}
 string RegisterShortcuts(AppSettings value){if(!useGlobalHotkeys)return null;if(hotkeyWindow==null)hotkeyWindow=new HotkeyWindow(OnGlobalHotkey);UnregisterShortcuts();var failures=new List<string>();
  if(!RegisterHotKey(hotkeyWindow.Handle,1,AppSettings.NativeModifiers(value.VideoModifiers),(uint)value.VideoKey))failures.Add(HotkeyFailure(L.T("Видео"),value.VideoKey,value.VideoModifiers,Marshal.GetLastWin32Error()));
  if(!RegisterHotKey(hotkeyWindow.Handle,2,AppSettings.NativeModifiers(value.ScreenshotModifiers),(uint)value.ScreenshotKey))failures.Add(HotkeyFailure(L.T("Скриншот"),value.ScreenshotKey,value.ScreenshotModifiers,Marshal.GetLastWin32Error()));
  if(!RegisterHotKey(hotkeyWindow.Handle,3,AppSettings.NativeModifiers(value.AreaVideoModifiers),(uint)value.AreaVideoKey))failures.Add(HotkeyFailure(L.T("Область и запись"),value.AreaVideoKey,value.AreaVideoModifiers,Marshal.GetLastWin32Error()));
  return failures.Count==0?null:String.Join("; ",failures.ToArray());
 }
 static string HotkeyFailure(string action,int key,int modifiers,int error){return action+": "+AppSettings.KeyName(key,modifiers)+(error==1409?L.T(" занята другой программой"):L.T(" недоступна (код ")+error+")");}
 void EditHotkeys(){if(takingScreenshot||finalizing||choosingRecordingArea)return;UnregisterShortcuts();bool saved=false;try{using(var dialog=new HotkeySettingsForm(settings)){
  if(dialog.ShowDialog(this)==DialogResult.OK){try{dialog.Result.QualityIndex=quality.SelectedIndex;dialog.Result.Save(AppSettings.FilePath);settings=dialog.Result;UpdateHotkeyHint();saved=true;}catch(Exception e){MessageBox.Show(this,e.Message,L.T("Не удалось сохранить настройки"));}}
 }}finally{string failure=RegisterShortcuts(settings);status.Text=failure??(saved?L.T("Горячие клавиши сохранены"):L.T("Готово"));}}
 void SelectRecordingArea(bool startFromTray){
  if(process!=null||finalizing||takingScreenshot||choosingRecordingArea)return;
  bool restore=Visible&&WindowState!=FormWindowState.Minimized,accepted=false;choosingRecordingArea=true;
  if(startFromTray)HideToTray();else Hide();
  try{Rectangle target=Screen.AllScreens[screens.SelectedIndex].Bounds;using(var select=new Selector(target)){
   if(select.ShowDialog()==DialogResult.OK){area=select.Selection;region.Text=area.Value.Width+" × "+area.Value.Height;resetRegion.Enabled=true;SavePreferences();accepted=true;}
  }}finally{choosingRecordingArea=false;if(!startFromTray&&restore&&!IsDisposed){Show();Activate();}}
  if(accepted&&startFromTray&&!exitRequested)Start();
 }
 void ResetRegion(){area=null;region.Text=L.T("Выбрать область");resetRegion.Enabled=false;SavePreferences();}
 void TakeScreenshot(){
  if(takingScreenshot||finalizing||choosingRecordingArea)return;
  takingScreenshot=true;screenshot.Enabled=false;
  UpdateRecordingPanel();
  Rectangle? captureArea=null;
  bool restore=Visible&&WindowState!=FormWindowState.Minimized;
  if(restore)Hide();
  // Let Windows finish hiding our window before reading screen pixels.
  var delay=new System.Windows.Forms.Timer{Interval=300};
  delay.Tick+=delegate{delay.Stop();
   if(!captureArea.HasValue){
    try{using(var picker=new ScreenshotPicker()){
     if(picker.ShowDialog()!=DialogResult.OK){delay.Dispose();FinishScreenshot(restore);return;}
     captureArea=picker.Selection;
    }delay.Interval=180;delay.Start();return;}
    catch(Exception e){delay.Dispose();FinishScreenshot(restore);MessageBox.Show(e.Message,L.T("Не удалось выбрать область"));return;}
   }
   delay.Dispose();try{
   Rectangle capture=captureArea.Value;
   using(var image=new Bitmap(capture.Width,capture.Height)){
    using(var graphics=Graphics.FromImage(image))graphics.CopyFromScreen(capture.Location,Point.Empty,capture.Size,CopyPixelOperation.SourceCopy);
    using(var editor=new ScreenshotEditor(image,capture,settings)){
     if(editor.ShowDialog()!=DialogResult.OK){status.Text=L.T("Скриншот отменён");return;}
     if(editor.CopiedToClipboard){status.Text=L.T("Скриншот скопирован — вставьте его через Ctrl+V");return;}
     using(var result=editor.Result){
      string path=Path.Combine(folder.Text,L.T("Скриншоты"));Directory.CreateDirectory(path);
      string file=Path.Combine(path,L.T("Скриншот_")+DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss_fff")+".png");
      result.Save(file,System.Drawing.Imaging.ImageFormat.Png);status.Text=L.T("Скриншот сохранён: ")+Path.GetFileName(file);
     }
    }
   }
  }catch(Exception e){MessageBox.Show(e.Message,L.T("Не удалось сохранить скриншот"));}
  finally{FinishScreenshot(restore);}
  };delay.Start();
 }
 void FinishScreenshot(bool restore){SavePreferences();takingScreenshot=false;screenshot.Enabled=true;if(restore&&!IsDisposed)Show();UpdateRecordingPanel();if(closing&&process==null&&!finalizing)Close();}
 void AddLabel(string text,int x,int y){Controls.Add(new Label{Text=text,Location=new Point(x,y),AutoSize=true,ForeColor=Color.FromArgb(70,80,100)});}
 static string Quote(string s){return "\""+s.Replace("\"","")+"\"";}
 void LoadAudio(){try{using(var devices=new MMDeviceEnumerator()){
  audio.Items.Clear();microphoneIds.Clear();
  foreach(var device in devices.EnumerateAudioEndPoints(DataFlow.Capture,DeviceState.Active)){audio.Items.Add(device.FriendlyName);microphoneIds.Add(device.ID);}
  if(audio.Items.Count>0)audio.SelectedIndex=0;else{audio.Items.Add(L.T("Микрофоны не найдены"));audio.SelectedIndex=0;microphone.Enabled=false;}
 }}catch(Exception e){microphone.Enabled=false;status.Text=L.T("Микрофон недоступен: ")+e.Message;}}
 void Start(){if(process!=null||finalizing||takingScreenshot||choosingRecordingArea)return;if(!File.Exists(FF)){MessageBox.Show(L.T("Не найден tools\\ffmpeg.exe. Распакуйте папку программы целиком или запустите «Установить FFmpeg.cmd»."));return;}
  try{
   Directory.CreateDirectory(folder.Text);Rectangle r=area??Screen.AllScreens[screens.SelectedIndex].Bounds;r.Width-=r.Width%2;r.Height-=r.Height%2;if(r.Width<2||r.Height<2)throw new Exception(L.T("Выберите область большего размера."));
   CloseRecordingPanel();recordingArea=r;recordingHasArea=area.HasValue;
   output=Path.Combine(folder.Text,L.T("Запись_")+DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss_fff")+".mp4");
   workFolder=Path.Combine(folder.Text,".FrameSnap-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(workFolder);videoFile=Path.Combine(workFolder,"video.mp4");
   tracks.Clear();micTrack=null;
   if(systemAudio.Checked)tracks.Add(new AudioTrack(true,null,Path.Combine(workFolder,"computer.wav")));
   if(microphone.Checked&&microphoneIds.Count>0){micTrack=new AudioTrack(false,microphoneIds[audio.SelectedIndex],Path.Combine(workFolder,"microphone.wav"));tracks.Add(micTrack);}
   int preset=quality.SelectedIndex;Size target=VideoPreset.OutputSize(r.Size,preset);
   string args="-hide_banner -y -f gdigrab -framerate "+VideoPreset.Fps(preset)+" -draw_mouse "+(cursor.Checked?"1":"0")+" -offset_x "+r.X+" -offset_y "+r.Y+" -video_size "+r.Width+"x"+r.Height+" -i desktop ";
   if(target!=r.Size)args+="-vf scale="+target.Width+":"+target.Height+":flags=lanczos,setsar=1 ";
   args+="-r "+VideoPreset.Fps(preset)+" -c:v libx264 -preset ultrafast -crf "+VideoPreset.Crf(preset)+" -pix_fmt yuv420p -movflags +faststart "+Quote(videoFile);
   errors.Clear();stopping=false;process=new Process{StartInfo=new ProcessStartInfo(FF,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true,StandardErrorEncoding=Encoding.UTF8},EnableRaisingEvents=true};
   process.ErrorDataReceived+=delegate(object s,DataReceivedEventArgs e){if(e.Data!=null)lock(errors){errors.AppendLine(e.Data);if(errors.Length>24000)errors.Remove(0,12000);}};
   process.Exited+=delegate{if(!IsDisposed)BeginInvoke((Action)Finished);};process.Start();process.BeginErrorReadLine();foreach(var track in tracks)track.Start();since=DateTime.Now;Toggle(true);timer.Start();WindowState=FormWindowState.Minimized;UpdateRecordingPanel();
  }catch(Exception e){if(process!=null){try{if(!process.HasExited){process.StandardInput.WriteLine("q");process.WaitForExit(5000);}}catch{}process.Dispose();process=null;}foreach(var track in tracks){try{track.Dispose();}catch{}}tracks.Clear();micTrack=null;Toggle(false);MessageBox.Show(e.Message,L.T("Не удалось начать запись"));}
 }
 void Toggle(bool recording){start.Enabled=!recording;stop.Enabled=recording;foreach(Control c in new Control[]{screens,region,quality,audio,folder,cursor,systemAudio})c.Enabled=!recording;resetRegion.Enabled=!recording&&area.HasValue;microphone.Enabled=microphoneIds.Count>0;}
 void Stop(){if(process==null||stopping)return;stopping=true;CloseRecordingPanel();stop.Enabled=false;status.Text=L.T("Сохранение видео…");try{process.StandardInput.WriteLine("q");process.StandardInput.Flush();}catch(InvalidOperationException){}catch(IOException){}}
 void Finished(){if(process==null)return;CloseRecordingPanel();process.WaitForExit();int code=process.ExitCode;process.Dispose();process=null;timer.Stop();finalizing=true;stop.Enabled=false;microphone.Enabled=false;status.Text=L.T("Сохранение видео и звука…");
  ThreadPool.QueueUserWorkItem(delegate{
   string failure=null;
   try{
    foreach(var track in tracks){track.Dispose();if(track.Error!=null)throw new Exception(L.T("Ошибка звукового устройства: ")+track.Error.Message);}
    if(code!=0)throw new Exception(errors.ToString());
    if(tracks.Count==0)File.Move(videoFile,output);
    else{
     string args="-hide_banner -y -i "+Quote(videoFile);foreach(var track in tracks)args+=" -i "+Quote(track.Path);
     string filter="";for(int i=0;i<tracks.Count;i++)filter+="["+(i+1)+":a]";
     filter+="amix=inputs="+tracks.Count+":duration=longest:normalize=0,alimiter=limit=0.95,apad[mix]";
     args+=" -filter_complex "+Quote(filter)+" -map 0:v:0 -map [mix] -c:v copy -c:a aac -b:a 192k -shortest -movflags +faststart "+Quote(output);
     using(var mux=new Process{StartInfo=new ProcessStartInfo(FF,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,StandardErrorEncoding=Encoding.UTF8}}){mux.Start();string log=mux.StandardError.ReadToEnd();mux.WaitForExit();if(mux.ExitCode!=0)throw new Exception(log);}
    }
    // Delete only the private temporary directory created for this recording.
    Directory.Delete(workFolder,true);
   }catch(Exception e){failure=e.Message;try{File.WriteAllText(output+".log",failure);}catch{}}
   finally{foreach(var track in tracks){try{track.Dispose();}catch{}}}
   BeginInvoke((Action)delegate{finalizing=false;tracks.Clear();micTrack=null;Toggle(false);WindowState=FormWindowState.Normal;
    if(failure==null){status.Text=L.T("Сохранено: ")+Path.GetFileName(output);if(closing)Close();}
    else{closing=false;exitRequested=false;RestoreFromTray();status.Text=L.T("Ошибка сохранения. Исходная запись: ")+workFolder;MessageBox.Show(failure,L.T("Ошибка записи"));}
   });
  });
 }
 void ExitForUpdate(){if(exitRequested)return;var dialogs=new List<Form>();foreach(Form form in Application.OpenForms)if(form!=this&&(form is ScreenshotEditor||form is Selector||form is ScreenshotPicker||form is HotkeySettingsForm))dialogs.Add(form);foreach(var dialog in dialogs)if(!dialog.IsDisposed)dialog.Close();ExitApplication();}
 protected override void WndProc(ref Message m){if(m.Msg==(int)Bootstrap.UpdateExitMessage)BeginInvoke((Action)ExitForUpdate);if(m.Msg==(int)Bootstrap.RestoreMessage)RestoreFromTray();if(m.Msg==0x312){if(m.WParam.ToInt32()==1){if(process!=null)Stop();else Start();}else if(m.WParam.ToInt32()==2)TakeScreenshot();}base.WndProc(ref m);}
}
class ScreenshotPicker:Form{
 readonly List<Selector> overlays=new List<Selector>();bool finishing;public Rectangle Selection;
 public ScreenshotPicker(){FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;Bounds=new Rectangle(0,0,1,1);Opacity=0;ShowInTaskbar=false;}
 protected override void OnShown(EventArgs e){base.OnShown(e);
  foreach(var screen in Screen.AllScreens){
   var overlay=new Selector(screen.Bounds);overlays.Add(overlay);
   overlay.FormClosed+=delegate{if(finishing)return;finishing=true;
    if(overlay.DialogResult==DialogResult.OK){Selection=overlay.Selection;DialogResult=DialogResult.OK;}else DialogResult=DialogResult.Cancel;
    foreach(var other in overlays)if(other!=overlay&&!other.IsDisposed)other.Close();Close();
   };overlay.Show(this);
  }
 }
 protected override void Dispose(bool disposing){if(disposing){finishing=true;foreach(var overlay in overlays)overlay.Dispose();}base.Dispose(disposing);}
}
class Selector:Form{
 Point from,to;bool dragging;public Rectangle Selection;readonly Rectangle target;
 public Selector(Rectangle screenBounds){target=screenBounds;AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;FormBorderStyle=FormBorderStyle.None;Bounds=target;BackColor=Color.Black;Opacity=.35;TopMost=true;Cursor=Cursors.Cross;DoubleBuffered=true;KeyPreview=true;ShowInTaskbar=false;
 KeyDown+=delegate(object s,KeyEventArgs e){if(e.KeyCode==Keys.Escape)Close();};
 MouseDown+=delegate(object s,MouseEventArgs e){if(e.Button!=MouseButtons.Left)return;from=to=Clamp(e.Location);dragging=true;Capture=true;};MouseMove+=delegate(object s,MouseEventArgs e){if(dragging){to=Clamp(e.Location);Invalidate();}};
 MouseUp+=delegate(object s,MouseEventArgs e){if(!dragging||e.Button!=MouseButtons.Left)return;to=Clamp(e.Location);Capture=false;var r=Rect();dragging=false;if(r.Width>=16&&r.Height>=16){Selection=new Rectangle(r.X+target.X,r.Y+target.Y,r.Width,r.Height);DialogResult=DialogResult.OK;Close();}else Invalidate();};}
 protected override void OnShown(EventArgs e){base.OnShown(e);Bounds=target;Activate();}
 Point Clamp(Point p){return new Point(Math.Max(0,Math.Min(ClientSize.Width,p.X)),Math.Max(0,Math.Min(ClientSize.Height,p.Y)));}
 Rectangle Rect(){return new Rectangle(Math.Min(from.X,to.X),Math.Min(from.Y,to.Y),Math.Abs(to.X-from.X),Math.Abs(to.Y-from.Y));}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.DrawString(L.T("Выделите область мышью • Esc — отмена"),new Font("Segoe UI",20),Brushes.White,30,30);if(dragging){var r=Rect();e.Graphics.FillRectangle(Brushes.LightSkyBlue,r);e.Graphics.DrawRectangle(Pens.White,r);}}
}
