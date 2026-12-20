using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

enum DrawingTool { Pen, Line, Arrow, Ellipse, Rectangle, Move }
sealed class DrawingShape {
 public DrawingTool Tool;public Color Color;public float Width;public readonly List<PointF> Points=new List<PointF>();
 public DrawingShape Clone(){var copy=new DrawingShape{Tool=Tool,Color=Color,Width=Width};copy.Points.AddRange(Points);return copy;}
 public RectangleF Bounds {get{float l=float.MaxValue,t=float.MaxValue,r=float.MinValue,b=float.MinValue;foreach(var p in Points){l=Math.Min(l,p.X);t=Math.Min(t,p.Y);r=Math.Max(r,p.X);b=Math.Max(b,p.Y);}return RectangleF.FromLTRB(l,t,r,b);}}
 public bool Hit(PointF point){if(Points.Count<2)return false;using(var path=new GraphicsPath()){var rect=Bounds;if(Tool==DrawingTool.Rectangle)path.AddRectangle(rect);else if(Tool==DrawingTool.Ellipse){if(rect.Width<1||rect.Height<1)return false;path.AddEllipse(rect);}else path.AddLines(Points.ToArray());using(var pen=new Pen(Color,Math.Max(Width+8,12)))return path.IsOutlineVisible(point,pen)||((Tool==DrawingTool.Rectangle||Tool==DrawingTool.Ellipse)&&path.IsVisible(point));}}
 public void Draw(Graphics g){if(Points.Count<2)return;using(var pen=new Pen(Color,Width)){
  pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
  PointF a=Points[0],b=Points[Points.Count-1];
  var rect=new RectangleF(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Abs(a.X-b.X),Math.Abs(a.Y-b.Y));
  if(Tool==DrawingTool.Pen)g.DrawLines(pen,Points.ToArray());
  else if(Tool==DrawingTool.Rectangle)g.DrawRectangle(pen,rect.X,rect.Y,rect.Width,rect.Height);
  else if(Tool==DrawingTool.Ellipse)g.DrawEllipse(pen,rect);
  else if(Tool==DrawingTool.Arrow){using(var cap=new AdjustableArrowCap(4,5,true)){pen.CustomEndCap=cap;g.DrawLine(pen,a,b);}}
  else g.DrawLine(pen,a,b);
 }}
}
sealed class DrawingCanvas:Control {
 readonly Bitmap original;readonly List<DrawingShape> shapes=new List<DrawingShape>();readonly Stack<List<DrawingShape>> history=new Stack<List<DrawingShape>>(),future=new Stack<List<DrawingShape>>();DrawingShape current,selected;bool moving,moveSnapshot;PointF lastPoint;
 public bool NativeSize;public Point Origin;public bool MoveRegionMode;public MouseEventHandler RegionDown,RegionMove,RegionUp;
 public DrawingTool Tool=DrawingTool.Move;public Color Ink=Color.FromArgb(244,67,54);public float LineWidth=4;
 public DrawingCanvas(Bitmap image){original=image;DoubleBuffered=true;BackColor=Color.FromArgb(32,38,49);Dock=DockStyle.Fill;Cursor=Cursors.Cross;}
 RectangleF ImageRect {get{if(NativeSize)return new RectangleF(-Origin.X,-Origin.Y,original.Width,original.Height);float zoom=Math.Min((ClientSize.Width-32f)/original.Width,(ClientSize.Height-32f)/original.Height);zoom=Math.Max(.01f,zoom);return new RectangleF((ClientSize.Width-original.Width*zoom)/2,(ClientSize.Height-original.Height*zoom)/2,original.Width*zoom,original.Height*zoom);}}
 PointF ImagePoint(Point p){var r=ImageRect;return new PointF(Math.Max(0,Math.Min(original.Width-1,(p.X-r.X)*original.Width/r.Width)),Math.Max(0,Math.Min(original.Height-1,(p.Y-r.Y)*original.Height/r.Height)));}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(MoveRegionMode){if(RegionDown!=null)RegionDown(this,e);return;}if(e.Button!=MouseButtons.Left||!ImageRect.Contains(e.Location))return;Focus();Capture=true;
  if(Tool==DrawingTool.Move){selected=null;var point=ImagePoint(e.Location);for(int i=shapes.Count-1;i>=0;i--)if(shapes[i].Hit(point)){selected=shapes[i];break;}if(selected!=null){moving=true;moveSnapshot=false;lastPoint=point;}Invalidate();return;}
  selected=null;current=new DrawingShape{Tool=Tool,Color=Ink,Width=LineWidth};current.Points.Add(ImagePoint(e.Location));current.Points.Add(ImagePoint(e.Location));Invalidate();}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(MoveRegionMode){if(RegionMove!=null)RegionMove(this,e);return;}PointF point=ImagePoint(e.Location);
  if(moving&&selected!=null){var b=selected.Bounds;float dx=Math.Max(-b.Left,Math.Min(original.Width-1-b.Right,point.X-lastPoint.X)),dy=Math.Max(-b.Top,Math.Min(original.Height-1-b.Bottom,point.Y-lastPoint.Y));if(dx==0&&dy==0)return;if(!moveSnapshot){SaveUndo();moveSnapshot=true;}for(int i=0;i<selected.Points.Count;i++)selected.Points[i]=new PointF(selected.Points[i].X+dx,selected.Points[i].Y+dy);lastPoint=point;Invalidate();return;}
  if(current==null)return;if(current.Tool==DrawingTool.Pen)current.Points.Add(point);else current.Points[current.Points.Count-1]=point;Invalidate();}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(MoveRegionMode){if(RegionUp!=null)RegionUp(this,e);return;}if(e.Button!=MouseButtons.Left)return;if(moving){OnMouseMove(e);moving=false;Capture=false;return;}if(current==null){Capture=false;return;}OnMouseMove(e);SaveUndo();shapes.Add(current);selected=current;current=null;Capture=false;Invalidate();}
 static List<DrawingShape> Copy(List<DrawingShape> source){var copy=new List<DrawingShape>();foreach(var shape in source)copy.Add(shape.Clone());return copy;}
 void SaveUndo(){history.Push(Copy(shapes));future.Clear();}
 public void Undo(){if(history.Count==0)return;future.Push(Copy(shapes));shapes.Clear();shapes.AddRange(history.Pop());selected=null;Invalidate();}
 public void Redo(){if(future.Count==0)return;history.Push(Copy(shapes));shapes.Clear();shapes.AddRange(future.Pop());selected=null;Invalidate();}
 public void DeleteSelected(){if(selected==null)return;SaveUndo();shapes.Remove(selected);selected=null;Invalidate();}
 public void SetInk(Color color){Ink=color;if(selected!=null){SaveUndo();selected.Color=color;Invalidate();}}
 public void SetLineWidth(float width){LineWidth=width;if(selected!=null){SaveUndo();selected.Width=width;Invalidate();}}
 public void ClearDrawing(){if(shapes.Count==0)return;SaveUndo();shapes.Clear();selected=null;current=null;Invalidate();}
 public void TranslateAnnotations(int dx,int dy){foreach(var shape in shapes)Shift(shape,dx,dy);foreach(var snapshot in history)foreach(var shape in snapshot)Shift(shape,dx,dy);foreach(var snapshot in future)foreach(var shape in snapshot)Shift(shape,dx,dy);Invalidate();}
 static void Shift(DrawingShape shape,int dx,int dy){for(int i=0;i<shape.Points.Count;i++)shape.Points[i]=new PointF(shape.Points[i].X+dx,shape.Points[i].Y+dy);}
 public Bitmap Export(){var result=(Bitmap)original.Clone();using(var g=Graphics.FromImage(result)){g.SmoothingMode=SmoothingMode.AntiAlias;foreach(var shape in shapes)shape.Draw(g);}return result;}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;var r=ImageRect;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(original,r);var state=g.Save();g.SetClip(r);g.TranslateTransform(r.X,r.Y);g.ScaleTransform(r.Width/original.Width,r.Height/original.Height);g.SmoothingMode=SmoothingMode.AntiAlias;foreach(var shape in shapes)shape.Draw(g);if(current!=null)current.Draw(g);if(selected!=null){var b=selected.Bounds;b.Inflate(selected.Width+5,selected.Width+5);using(var pen=new Pen(Color.DodgerBlue,1.5f*original.Width/r.Width)){pen.DashStyle=DashStyle.Dash;g.DrawRectangle(pen,b.X,b.Y,b.Width,b.Height);}}g.Restore(state);}
}
sealed class ScreenshotEditor:Form {
 readonly DrawingCanvas canvas;readonly Bitmap desktop;Rectangle selection;readonly Rectangle monitor;readonly ToolTip tips=new ToolTip();readonly List<Control> frame=new List<Control>();FlowLayoutPanel toolbar,actions;Label areaGrip;Rectangle dragStart;Point mouseStart;int dragEdges;bool adjusting;readonly Keys copyShortcut;readonly string copyShortcutName;public Bitmap Result;public bool CopiedToClipboard;
 public ScreenshotEditor(Bitmap image,Rectangle source,AppSettings bindings=null){
  bindings=bindings??new AppSettings();copyShortcut=(Keys)bindings.CopyKey|(Keys)bindings.CopyModifiers;copyShortcutName=AppSettings.KeyName(bindings.CopyKey,bindings.CopyModifiers);
  Text=L.T("FrameSnap — Редактирование области скриншота");AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;TopMost=true;KeyPreview=true;DoubleBuffered=true;
  Font=new Font("Segoe UI",9);monitor=Screen.FromRectangle(source).Bounds;Bounds=monitor;
  selection=new Rectangle(source.X-monitor.X,source.Y-monitor.Y,image.Width,image.Height);
  desktop=new Bitmap(monitor.Width,monitor.Height);using(var g=Graphics.FromImage(desktop))g.CopyFromScreen(monitor.Location,Point.Empty,monitor.Size,CopyPixelOperation.SourceCopy);
  using(var g=Graphics.FromImage(desktop))g.DrawImageUnscaled(image,selection.Location);
  canvas=new DrawingCanvas(desktop){NativeSize=true,Origin=selection.Location,Dock=DockStyle.None,Bounds=selection};Controls.Add(canvas);
  canvas.Ink=Color.FromArgb(bindings.DrawingColor);canvas.LineWidth=Math.Max(1,Math.Min(30,bindings.DrawingWidth));FormClosed+=delegate{Color ink=canvas.Ink;bindings.DrawingColor=ink.ToArgb();bindings.DrawingWidth=(int)canvas.LineWidth;};
  canvas.RegionDown=delegate(object sender,MouseEventArgs e){BeginAdjust((Control)sender,e,0);};canvas.RegionMove=AdjustMove;canvas.RegionUp=EndAdjust;
  toolbar=new FlowLayoutPanel{Size=new Size(Math.Min(550,monitor.Width-12),44),Padding=new Padding(5),BackColor=Color.FromArgb(25,39,58),WrapContents=false};
  int x=Math.Max(6,Math.Min(monitor.Width-toolbar.Width-6,selection.Left));
  int y=selection.Bottom+8;if(y+toolbar.Height>monitor.Height-6)y=selection.Top-toolbar.Height-8;if(y<6)y=monitor.Height-toolbar.Height-6;
  toolbar.Location=new Point(x,y);Controls.Add(toolbar);toolbar.BringToFront();
  string[] names={L.T("Карандаш"),L.T("Линия"),L.T("Стрелка"),L.T("Круг"),L.T("Прямоугольник"),L.T("Выбрать / двигать")};
  string[] icons={"✎","╱","↗","○","□","↔"};var buttons=new List<Button>();
  for(int i=0;i<names.Length;i++){int index=i;var button=ToolButton(icons[i],names[i]);buttons.Add(button);if(i==(int)DrawingTool.Move)button.BackColor=Color.FromArgb(42,112,190);button.Click+=delegate{canvas.MoveRegionMode=false;canvas.Cursor=Cursors.Cross;canvas.Tool=(DrawingTool)index;foreach(var b in buttons)b.BackColor=Color.FromArgb(25,39,58);button.BackColor=Color.FromArgb(42,112,190);};toolbar.Controls.Add(button);}
  var moveArea=ToolButton("▣",L.T("Передвинуть всю область (рисунки перемещаются вместе с ней)"));moveArea.Click+=delegate{canvas.MoveRegionMode=true;canvas.Cursor=Cursors.SizeAll;foreach(var b in buttons)b.BackColor=Color.FromArgb(25,39,58);};toolbar.Controls.Add(moveArea);
  var color=ToolButton("●",L.T("Цвет рисунка"));color.ForeColor=canvas.Ink;color.Click+=delegate{using(var dialog=new ColorDialog{Color=canvas.Ink,FullOpen=true})if(dialog.ShowDialog(this)==DialogResult.OK){canvas.SetInk(dialog.Color);color.ForeColor=dialog.Color;}};toolbar.Controls.Add(color);
  var width=new NumericUpDown{Minimum=1,Maximum=30,Value=(decimal)canvas.LineWidth,Width=48,Margin=new Padding(5,5,5,0)};tips.SetToolTip(width,L.T("Толщина линии в пикселях"));width.ValueChanged+=delegate{canvas.SetLineWidth((float)width.Value);};toolbar.Controls.Add(width);
  var undo=ToolButton("↶",L.T("Отменить — Ctrl+Z"));undo.Click+=delegate{canvas.Undo();};toolbar.Controls.Add(undo);
  var redo=ToolButton("↷",L.T("Повторить — Ctrl+Y"));redo.Click+=delegate{canvas.Redo();};toolbar.Controls.Add(redo);
  var delete=ToolButton("×",L.T("Удалить выбранный рисунок — Delete"));delete.Click+=delegate{canvas.DeleteSelected();};toolbar.Controls.Add(delete);
  var clear=ToolButton("⌫",L.T("Убрать все рисунки"));clear.Click+=delegate{canvas.ClearDrawing();};toolbar.Controls.Add(clear);
  actions=new FlowLayoutPanel{Size=new Size(106,120),Padding=new Padding(4),BackColor=Color.FromArgb(25,39,58),FlowDirection=FlowDirection.TopDown,WrapContents=false};
  int ax=selection.Right+8;if(ax+actions.Width>monitor.Width-6)ax=selection.Left-actions.Width-8;if(ax<6)ax=monitor.Width-actions.Width-6;
  actions.Location=new Point(ax,Math.Max(6,Math.Min(monitor.Height-actions.Height-6,selection.Bottom-actions.Height)));Controls.Add(actions);actions.BringToFront();
  var copy=new Button{Text=L.T("Копировать"),Size=new Size(96,32),Margin=new Padding(0,0,0,4),FlatStyle=FlatStyle.Flat,ForeColor=Color.White};tips.SetToolTip(copy,L.T("Скопировать область с рисунками в буфер — ")+copyShortcutName);copy.Click+=delegate{CopyResult();};actions.Controls.Add(copy);
  var save=new Button{Text=L.T("Сохранить"),Size=new Size(96,32),Margin=new Padding(0,0,0,4),BackColor=Color.FromArgb(38,99,230),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};tips.SetToolTip(save,L.T("Сохранить скриншот с рисунками — Enter"));save.Click+=delegate{SaveResult();};actions.Controls.Add(save);
  var cancel=new Button{Text=L.T("Отмена"),Size=new Size(96,32),Margin=Padding.Empty,FlatStyle=FlatStyle.Flat,ForeColor=Color.White};cancel.Click+=delegate{DialogResult=DialogResult.Cancel;Close();};actions.Controls.Add(cancel);
  Shown+=delegate{SizeActionButtons();LayoutSelection();};
  int[] edges={1,2,4,8,5,6,9,10};
  foreach(int edge in edges){int hit=edge;var handle=new Panel{BackColor=Color.White,Cursor=edge==1||edge==2?Cursors.SizeWE:edge==4||edge==8?Cursors.SizeNS:edge==5||edge==10?Cursors.SizeNWSE:Cursors.SizeNESW};handle.MouseDown+=delegate(object sender,MouseEventArgs e){BeginAdjust((Control)sender,e,hit);};handle.MouseMove+=AdjustMove;handle.MouseUp+=EndAdjust;frame.Add(handle);Controls.Add(handle);}
  areaGrip=new Label{AutoSize=false,Size=new Size(180,23),BackColor=Color.FromArgb(25,39,58),ForeColor=Color.White,Cursor=Cursors.SizeAll,TextAlign=ContentAlignment.MiddleCenter};tips.SetToolTip(areaGrip,L.T("Перетащите для перемещения выделенной области"));areaGrip.MouseDown+=delegate(object sender,MouseEventArgs e){BeginAdjust((Control)sender,e,0);};areaGrip.MouseMove+=AdjustMove;areaGrip.MouseUp+=EndAdjust;Controls.Add(areaGrip);LayoutSelection();
  KeyDown+=delegate(object sender,KeyEventArgs e){if(e.Control&&e.KeyCode==Keys.Z){canvas.Undo();e.SuppressKeyPress=true;}else if(e.Control&&e.KeyCode==Keys.Y){canvas.Redo();e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Delete){canvas.DeleteSelected();e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Enter){SaveResult();e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Escape){DialogResult=DialogResult.Cancel;Close();e.SuppressKeyPress=true;}};
 }
 void SizeActionButtons(){
  actions.SuspendLayout();int width=96,height=32;
  foreach(Control button in actions.Controls){var preferred=button.GetPreferredSize(Size.Empty);width=Math.Max(width,preferred.Width+24);height=Math.Max(height,preferred.Height+8);}
  foreach(Control button in actions.Controls){var text=TextRenderer.MeasureText(button.Text,button.Font);width=Math.Max(width,text.Width+32);height=Math.Max(height,text.Height+16);}
  actions.Size=new Size(width+actions.Padding.Horizontal+8,height*actions.Controls.Count+actions.Padding.Vertical+16);
  foreach(Control button in actions.Controls){button.MinimumSize=new Size(width,height);button.Size=button.MinimumSize;}actions.ResumeLayout(true);
 }
 void BeginAdjust(Control control,MouseEventArgs e,int edges){if(e.Button!=MouseButtons.Left)return;adjusting=true;dragEdges=edges;dragStart=selection;mouseStart=System.Windows.Forms.Cursor.Position;control.Capture=true;}
 void AdjustMove(object sender,MouseEventArgs e){if(!adjusting)return;Point now=System.Windows.Forms.Cursor.Position;ApplyDrag(now.X-mouseStart.X,now.Y-mouseStart.Y);}
 void EndAdjust(object sender,MouseEventArgs e){if(!adjusting)return;AdjustMove(sender,e);adjusting=false;((Control)sender).Capture=false;}
 void ApplyDrag(int dx,int dy){Rectangle next=dragStart;
  if(dragEdges==0){next.X=Math.Max(0,Math.Min(monitor.Width-next.Width,next.X+dx));next.Y=Math.Max(0,Math.Min(monitor.Height-next.Height,next.Y+dy));}
  else{int l=next.Left,r=next.Right,t=next.Top,b=next.Bottom;
   if((dragEdges&1)!=0)l=Math.Max(0,Math.Min(r-16,l+dx));if((dragEdges&2)!=0)r=Math.Min(monitor.Width,Math.Max(l+16,r+dx));
   if((dragEdges&4)!=0)t=Math.Max(0,Math.Min(b-16,t+dy));if((dragEdges&8)!=0)b=Math.Min(monitor.Height,Math.Max(t+16,b+dy));next=Rectangle.FromLTRB(l,t,r,b);
  }
  if(next==selection)return;if(dragEdges==0)canvas.TranslateAnnotations(next.X-selection.X,next.Y-selection.Y);selection=next;LayoutSelection();
 }
 void LayoutSelection(){canvas.Origin=selection.Location;canvas.Bounds=selection;canvas.Invalidate();
  int x=Math.Max(6,Math.Min(monitor.Width-toolbar.Width-6,selection.Left)),y=selection.Bottom+10;if(y+toolbar.Height>monitor.Height-6)y=selection.Top-toolbar.Height-10;if(y<6)y=monitor.Height-toolbar.Height-6;toolbar.Location=new Point(x,y);
  int ax=selection.Right+10;if(ax+actions.Width>monitor.Width-6)ax=selection.Left-actions.Width-10;if(ax<6)ax=monitor.Width-actions.Width-6;actions.Location=new Point(ax,Math.Max(6,Math.Min(monitor.Height-actions.Height-6,selection.Bottom-actions.Height)));
  frame[0].Bounds=new Rectangle(Math.Max(0,selection.Left-3),selection.Top,6,selection.Height);frame[1].Bounds=new Rectangle(Math.Min(monitor.Width-6,selection.Right-3),selection.Top,6,selection.Height);
  frame[2].Bounds=new Rectangle(selection.Left,Math.Max(0,selection.Top-3),selection.Width,6);frame[3].Bounds=new Rectangle(selection.Left,Math.Min(monitor.Height-6,selection.Bottom-3),selection.Width,6);
  Point[] corners={new Point(selection.Left,selection.Top),new Point(selection.Right,selection.Top),new Point(selection.Left,selection.Bottom),new Point(selection.Right,selection.Bottom)};
  for(int i=0;i<4;i++){frame[i+4].Bounds=new Rectangle(Math.Max(0,Math.Min(monitor.Width-10,corners[i].X-5)),Math.Max(0,Math.Min(monitor.Height-10,corners[i].Y-5)),10,10);}
  foreach(var control in frame)control.BringToFront();areaGrip.Text="↔ "+selection.Width+" × "+selection.Height;areaGrip.Location=new Point(Math.Max(0,Math.Min(monitor.Width-areaGrip.Width,selection.Left)),selection.Top>=28?selection.Top-27:selection.Top+8);areaGrip.BringToFront();toolbar.BringToFront();actions.BringToFront();Invalidate();
 }
 Button ToolButton(string icon,string hint){var button=new Button{Text=icon,Size=new Size(34,32),Margin=new Padding(1,0,1,0),FlatStyle=FlatStyle.Flat,ForeColor=Color.White,BackColor=Color.FromArgb(25,39,58),Font=new Font("Segoe UI Symbol",15)};button.FlatAppearance.BorderSize=0;tips.SetToolTip(button,hint);return button;}
 protected override void OnShown(EventArgs e){base.OnShown(e);Bounds=monitor;Activate();canvas.Focus();}
 protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.DrawImageUnscaled(desktop,0,0);using(var shade=new SolidBrush(Color.FromArgb(125,0,0,0)))e.Graphics.FillRectangle(shade,ClientRectangle);}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var border=selection;border.Inflate(1,1);using(var pen=new Pen(Color.White,1)){pen.DashStyle=DashStyle.Dot;e.Graphics.DrawRectangle(pen,border);}foreach(var p in new[]{new Point(border.Left,border.Top),new Point(border.Right,border.Top),new Point(border.Left,border.Bottom),new Point(border.Right,border.Bottom)})e.Graphics.FillRectangle(Brushes.White,p.X-2,p.Y-2,5,5);}
 protected override void Dispose(bool disposing){if(disposing){tips.Dispose();desktop.Dispose();}base.Dispose(disposing);}
 Bitmap ExportSelection(){using(var full=canvas.Export())return full.Clone(selection,System.Drawing.Imaging.PixelFormat.Format32bppArgb);}
 void CopyResult(){try{using(var image=ExportSelection())Clipboard.SetDataObject(new DataObject(DataFormats.Bitmap,image),true,5,100);CopiedToClipboard=true;DialogResult=DialogResult.OK;Close();}catch(System.Runtime.InteropServices.ExternalException){MessageBox.Show(this,L.T("Буфер обмена сейчас занят. Повторите ")+copyShortcutName+L.T(" через секунду."),L.T("Не удалось скопировать"));}}
 protected override bool ProcessCmdKey(ref Message msg,Keys keyData){if(keyData==copyShortcut){CopyResult();return true;}return base.ProcessCmdKey(ref msg,keyData);}
 void SaveResult(){Result=ExportSelection();DialogResult=DialogResult.OK;Close();}
}
