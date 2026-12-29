using System.Text.RegularExpressions;
using System;
using System.IO;
using System.Xml.Serialization;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Speech.Synthesis;
using System.Threading;
using System.Reflection;
using Microsoft.VisualBasic.FileIO;

[assembly: AssemblyTitle("WordMargin")]
[assembly: AssemblyProduct("WordMargin")]
[assembly: AssemblyDescription("Offline desktop vocabulary cards for Windows")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: AssemblyInformationalVersion("1.0.0")]

public class Entry {
 public string Book="", Word="", Meaning="", Example="", Gloss="";
 public int Hits; public long Due; public int Level,Reviews;public int LastRating=-1; public bool Mistake; public string First="", Last="";
}
public class BookGoal { public string Book=""; public int Value=10; } 
public class Batch {
 public string Book="",Last="";
 public long Ready;
 public List<string> Queue=new List<string>();
}
public class Journal {
 public List<Batch> Batches=new List<Batch>();
 public int Version=1, Goal=10, X=-9999,Y=-9999, UiVersion=1, UiZoom=100; public bool Pinned=true, Reverse=false, AutoHide=false; public List<BookGoal> Goals=new List<BookGoal>();
 public string Selected="日常与阅读"; public List<Entry> Words=new List<Entry>();
}
static class Data {
 public static string Today { get { return DateTime.Now.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture); } }
 public static long Now { get { return DateTime.UtcNow.Ticks; } }
 public static string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WordMargin");
 public static string FilePath {get{return Path.Combine(Home,"journal.xml");}}
 public static Journal Load(){
 var ser=new XmlSerializer(typeof(Journal));
 if(File.Exists(FilePath)) {using(var f=File.OpenRead(FilePath))return (Journal)ser.Deserialize(f);}
 return new Journal();}
 public static void Save(Journal j){
 Directory.CreateDirectory(Home);string p=FilePath,temp=p+".tmp";
 using(var f=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)){new XmlSerializer(typeof(Journal)).Serialize(f,j);f.Flush(true);}
 if(File.Exists(p))File.Replace(temp,p,p+".bak",true);else File.Move(temp,p);}
 public static void Seed(Journal j){
 using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("starter"))
 using(var r=new StreamReader(s,Encoding.UTF8)){string l;while((l=r.ReadLine())!=null){var v=l.Split('\t');if(v.Length!=5 || j.Words.Any(x=>x.Book==v[0]&&x.Word==v[1]))continue;j.Words.Add(new Entry{Book=v[0],Word=v[1],Meaning=v[2],Example=v[3],Gloss=v[4]});}} }
 public static void Score(Entry e,int g,long now,string day){if(e.Reviews>0)return;e.LastRating=g;e.Hits=g==2?e.Hits+1:0;if(e.Hits<3)return;e.First=day;e.Last=day;e.Reviews=1;e.LastRating=g;e.Mistake=false;e.Due=0;}
 public static int Import(Stream stream,string ext,Journal j,out int skip){
 skip=0;int n=0; string del=ext==".csv"?",":"\t";var pending=new List<Entry>();
 var ids=new HashSet<string>(j.Words.Where(x=>x.Book=="我的词表").Select(x=>x.Word),StringComparer.OrdinalIgnoreCase);
 using(var p=new TextFieldParser(stream,new UTF8Encoding(false,true),true)){p.TextFieldType=FieldType.Delimited;p.SetDelimiters(del);p.HasFieldsEnclosedInQuotes=true;p.TrimWhiteSpace=true;
 while(!p.EndOfData){var a=p.ReadFields();if(a==null || a.Length<2 || a.Length>4 || String.IsNullOrWhiteSpace(a[0]) || String.IsNullOrWhiteSpace(a[1]) || a[0].Length>150 || a[1].Length>500){skip++;continue;}
 if((a[0].Equals("word",StringComparison.OrdinalIgnoreCase)&&a[1].Equals("meaning",StringComparison.OrdinalIgnoreCase)) || (a[0]=="单词"&&a[1]=="释义"))continue;
 if(!ids.Add(a[0])){skip++;continue;}pending.Add(new Entry{Book="我的词表",Word=a[0],Meaning=a[1],Example=a.Length>2?a[2]:"",Gloss=a.Length>3?a[3]:""});n++;if(n>25000)throw new FormatException("请把一次导入的词表分成不超过 25,000 行的小文件。");}}
 j.Words.AddRange(pending);return n;}
}
class Bar:Panel {
 public float Fraction; public Bar(){DoubleBuffered=true;Height=3;}
 protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(Color.FromArgb(226,233,226));using(var b=new SolidBrush(Color.FromArgb(35,127,104)))e.Graphics.FillRectangle(b,0,0,(int)Math.Round(Width*Math.Min(1,Fraction)),Height);}
}
class Mark:Control {
 public Mark(){SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint,true);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;using(var b=new SolidBrush(Color.FromArgb(30,98,77))){g.FillEllipse(b,1,1,Width-3,Height-3);}using(var p=new Pen(Color.FromArgb(251,245,217),1.5f)){int w=Width,h=Height;var left=new[]{new PointF(w*.24f,h*.34f),new PointF(w*.42f,h*.38f),new PointF(w*.50f,h*.45f),new PointF(w*.50f,h*.69f),new PointF(w*.40f,h*.62f),new PointF(w*.24f,h*.58f),new PointF(w*.24f,h*.34f)};g.DrawLines(p,left);g.DrawLines(p,left.Select(q=>new PointF(w-q.X,q.Y)).ToArray());}}
}


public class StudySequence {
 public string Book="",Mode=""; public List<string> Words=new List<string>();
}
public class StudyOrders {
 public int Version=1;public List<StudySequence> Books=new List<StudySequence>();
}
static class OrderStore {
 public static string PathName {get{return Path.Combine(Data.Home,"sequences.xml");}}
 public static StudyOrders Load(){if(!File.Exists(PathName))return new StudyOrders();using(var f=File.OpenRead(PathName))return (StudyOrders)new XmlSerializer(typeof(StudyOrders)).Deserialize(f);}
 public static void Save(StudyOrders orders){Directory.CreateDirectory(Data.Home);string p=PathName,t=p+".tmp";using(var f=new FileStream(t,FileMode.Create,FileAccess.Write,FileShare.None)){new XmlSerializer(typeof(StudyOrders)).Serialize(f,orders);f.Flush(true);}if(File.Exists(p))File.Replace(t,p,p+".bak",true);else File.Move(t,p);}
}

static class Catalog {
 public static string Root=AppDomain.CurrentDomain.BaseDirectory;
 public static readonly Dictionary<string,string> Files=new Dictionary<string,string>{
 {"开放通用 5000","StudyRoute\\Open_General_5000.csv"},{"AWL 学术 570","StudyRoute\\AWL_570_study.csv"},{"AWL 后续 176","StudyRoute\\AWL_after_General.csv"},{"雅思主题 1146","StudyRoute\\IELTS_topics_after_General_AWL.csv"},
 {"雅思词光 精选 1396","IELTS_WordAtlas\\WordAtlas_IELTS_selected_1396.csv"},{"雅思词光 进阶 3735","IELTS_WordAtlas\\WordAtlas_IELTS_advanced_3735.csv"},{"雅思词光 全部 7298","IELTS_WordAtlas\\WordAtlas_IELTS_7298.csv"},
 {"雅思核心 252","IELTS_Decks\\IELTS_core_252.csv"} };
 public static bool Has(string b){return Files.ContainsKey(b)&&File.Exists(Path.Combine(Root,Files[b]));}
 public static List<Entry> Load(string book,Journal j){
 var known=j.Words.Where(w=>w.Book==book).ToList();
 if(!Has(book))return known;
 var map=known.ToDictionary(w=>w.Word,StringComparer.OrdinalIgnoreCase);var tmp=new Journal();int skipped;
 using(var f=File.OpenRead(Path.Combine(Root,Files[book])))Data.Import(f,".csv",tmp,out skipped);
 if(skipped!=0)throw new FormatException("词库存在重复或格式错误："+skipped);
 var result=new List<Entry>();foreach(var c in tmp.Words){Entry prev;if(map.TryGetValue(c.Word,out prev)){result.Add(prev);map.Remove(c.Word);}else{c.Book=book;result.Add(c);}}
 result.AddRange(map.Values);return result;}
}



static class TypeStyle {
 public const string Han="Microsoft YaHei UI",Latin="Segoe UI Variable Text",Emphasis="Segoe UI Semibold";
 public static bool HasHan(string s){foreach(char c in s??""){if((c>=0x3400&&c<=0x9fff)||(c>=0xf900&&c<=0xfaff))return true;}return false;}
 public static void Center(Graphics g,string text,Font font,Rectangle rect,Color color){g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;using(var f=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})using(var b=new SolidBrush(color))g.DrawString(text??"",font,b,rect,f);}
}
class SmoothLabel:Label{
 public string Highlight="";
 public static Match FindWord(string text,string word){
 string w=Regex.Escape(word.Trim());
 string forms=w+"(?:s|es|d|ed|ing|er|est)?";
 if(w.EndsWith("y"))forms+="|"+w.Substring(0,w.Length-1)+"i(?:es|ed)";
 if(w.EndsWith("e"))forms+="|"+w.Substring(0,w.Length-1)+"ing";
 if(w.Length>2)forms+="|"+w+w[w.Length-1]+"(?:ing|ed)";
 return Regex.Match(text,@"(?<![a-z])(?:"+forms+@")(?![a-z])",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
 }
 void Emphasize(Graphics g,string t,Font font,StringFormat fmt){
 if(String.IsNullOrWhiteSpace(Highlight))return;
 var m=FindWord(t,Highlight);if(!m.Success)return;
 var rect=new RectangleF(0,0,Math.Max(1,Width-1),Height);
 fmt.SetMeasurableCharacterRanges(new[]{new CharacterRange(m.Index,m.Length)});
 using(var r=g.MeasureCharacterRanges(t,font,rect,fmt)[0]){
 var state=g.Save();g.SetClip(r,CombineMode.Intersect);
 using(var pen=new Pen(Color.Black,Math.Max(1,font.Size/10))){
 using(var matrix=new Matrix())foreach(var part in r.GetRegionScans(matrix))g.DrawLine(pen,part.Left,part.Bottom-2,part.Right,part.Bottom-2);}
 for(int i=0;i<3;i++){g.DrawString(t,font,Brushes.Black,rect,fmt);rect.X+=.45f;}
 g.Restore(state);}
 }
 public bool FitTitle,WrapText;public float RenderedPointSize;public bool FullyVisible;
 public SmoothLabel(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.SupportsTransparentBackColor,true);}
 public static StringFormat Format(bool wrap){return new StringFormat{Trimming=wrap?StringTrimming.None:StringTrimming.EllipsisCharacter,FormatFlags=wrap?StringFormatFlags.LineLimit:StringFormatFlags.NoWrap};}
 public static int NeededHeight(string text,Font font,int width,Graphics g){if(String.IsNullOrWhiteSpace(text))return 0;using(var f=Format(true)){var sz=g.MeasureString(text,font,Math.Max(1,width-2),f);return Math.Max((int)Math.Ceiling(font.GetHeight(g))+2,(int)Math.Ceiling(sz.Height)+3);}}

 static string BalanceChinese(Graphics g,string t,Font font,int width){
  if(!TypeStyle.HasHan(t)||t.IndexOf('\n')>=0||t.Length<16)return t;
  using(var f=Format(false)){f.Trimming=StringTrimming.None;float w=g.MeasureString(t,font,PointF.Empty,f).Width;if(w<=width-2||w>(width-2)*1.26f)return t;
   int desired=(int)Math.Round(t.Length*.65);var candidates=new List<int>();for(int i=1;i<t.Length-1;i++){char before=t[i-1],after=t[i];if("，、；：。？！ ".IndexOf(before)>=0||("并使来而以从因但或".IndexOf(after)>=0))candidates.Add(i);}
   int cut=candidates.Where(i=>i>=Math.Max(2,desired-5)&&i<=Math.Min(t.Length-2,desired+6)&&g.MeasureString(t.Substring(0,i),font,PointF.Empty,f).Width<=width-2&&g.MeasureString(t.Substring(i),font,PointF.Empty,f).Width<=width-2).OrderBy(i=>Math.Abs(i-desired)).FirstOrDefault();
   if(cut==0&&g.MeasureString(t.Substring(0,desired),font,PointF.Empty,f).Width<=width-2&&g.MeasureString(t.Substring(desired),font,PointF.Empty,f).Width<=width-2)cut=desired;if(cut>0)return t.Substring(0,cut)+"\n"+t.Substring(cut);}
  return t;
 }

 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;string t=Text??"";Font used=Font,owned=null;bool wrap=WrapText;
 if(FitTitle){using(var measure=Format(false)){measure.Trimming=StringTrimming.None;float n=Font.Size;while(g.MeasureString(t,used,PointF.Empty,measure).Width>Width-2&&n>12){n=Math.Max(12,n-.5f);if(owned!=null)owned.Dispose();owned=new Font(Font.Name,n,Font.Style,GraphicsUnit.Point);used=owned;}if(g.MeasureString(t,used,PointF.Empty,measure).Width>Width-2)wrap=true;}}
 RenderedPointSize=used.Size;using(var fmt=Format(wrap)){fmt.Alignment=StringAlignment.Near;fmt.LineAlignment=TextAlign==ContentAlignment.TopLeft?StringAlignment.Near:StringAlignment.Center;using(var b=new SolidBrush(ForeColor)){g.DrawString(wrap?BalanceChinese(g,t,used,Width):t,used,b,new RectangleF(0,0,Math.Max(1,Width-1),Height),fmt);}Emphasize(g,t,used,fmt);FullyVisible=wrap?NeededHeight(t,used,Width,g)<=Height+2:g.MeasureString(t,used,PointF.Empty,fmt).Width<=Width+1;}
 if(owned!=null)owned.Dispose();}
}
class ExampleViewport:Panel {
 public ExampleViewport(){AutoScroll=true;TabStop=false;DoubleBuffered=true;}
 protected override void OnPaintBackground(PaintEventArgs e){MattePaint.Fill(e.Graphics,ClientRectangle,Top,Parent==null?Height:Parent.Height);}
 public void Wheel(int delta){if(!VerticalScroll.Visible)return;int offset=-AutoScrollPosition.Y;int next=Math.Max(0,Math.Min(VerticalScroll.Maximum-VerticalScroll.LargeChange+1,offset-delta/120*32));AutoScrollPosition=new Point(0,next);}
 protected override void OnMouseWheel(MouseEventArgs e){Wheel(e.Delta);}
}

static class MattePaint {
 public static Color TopColor=Color.FromArgb(235,235,235),BottomColor=Color.FromArgb(222,222,222);static readonly Bitmap Grain=MakeGrain();static Bitmap MakeGrain(){var b=new Bitmap(37,37);var r=new Random(31);for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++){int c=r.Next(2)==0?0:255;b.SetPixel(x,y,Color.FromArgb(r.Next(1,5),c,c,c));}return b;}
 public static void Fill(Graphics g,Rectangle rect,int top,int total){
 if(rect.Width<1||rect.Height<1)return;var saved=g.Save();try{g.SmoothingMode=SmoothingMode.None;g.PixelOffsetMode=PixelOffsetMode.Default;total=Math.Max(rect.Height+Math.Max(0,top),total);using(var b=new LinearGradientBrush(new Rectangle(0,-Math.Max(0,top),Math.Max(1,rect.Width),Math.Max(1,total)),TopColor,BottomColor,LinearGradientMode.Vertical)){g.FillRectangle(b,rect);}using(var grain=new TextureBrush(Grain,WrapMode.Tile)){grain.TranslateTransform(0,-Math.Max(0,top));g.FillRectangle(grain,rect);}}finally{g.Restore(saved);}
 }
 public static GraphicsPath Rounded(RectangleF r,float d){var p=new GraphicsPath();p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
}
class MatteSurface:Panel{
 public MatteSurface(){SetStyle(ControlStyles.ResizeRedraw,true);DoubleBuffered=true;BackColor=MattePaint.TopColor;}
 protected override void OnPaintBackground(PaintEventArgs e){MattePaint.Fill(e.Graphics,ClientRectangle,0,Height);}
}
class MatteButton:Button{
 public bool Selected;public bool Gear;bool over,down;
 public MatteButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;TabStop=false;Cursor=Cursors.Hand;}
 protected override void OnMouseEnter(EventArgs e){over=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){over=false;down=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
 protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
 protected override void OnEnabledChanged(EventArgs e){Invalidate();base.OnEnabledChanged(e);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float sc=g.DpiX/96f;MattePaint.Fill(g,ClientRectangle,Top,Parent==null?Height:Parent.Height);if(Selected||over){var bg=Selected?Color.FromArgb(0,103,192):Color.FromArgb(down?210:245,down?210:245,down?210:245);using(var b=new SolidBrush(bg))using(var p=MattePaint.Rounded(new RectangleF(1,1,Width-2,Height-2),6*sc))g.FillPath(b,p);}if(Gear){var state=g.Save();g.TranslateTransform(Width/2f,Height/2f);g.ScaleTransform(sc,sc);using(var p=new Pen(Color.FromArgb(46,46,46),1.2f)){p.LineJoin=LineJoin.Round;var poly=new List<PointF>();for(int i=0;i<24;i++){double a=2*Math.PI*i/24-Math.PI/2;float r=(i%3==0||i%3==1)?7f:5.5f;poly.Add(new PointF((float)Math.Cos(a)*r,(float)Math.Sin(a)*r));}g.DrawPolygon(p,poly.ToArray());g.DrawEllipse(p,-2.4f,-2.4f,4.8f,4.8f);}g.Restore(state);}else TypeStyle.Center(g,Text,Font,ClientRectangle,!Enabled?Color.Gray:Selected?Color.White:Color.FromArgb(45,45,45));}
}

class QuickTile:Button {
 public string Symbol="book";public bool Selected{get;set;}bool hover,pressed;
 public Color PanelColor=Color.FromArgb(235,235,235);
 public QuickTile(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;TabStop=false;UseVisualStyleBackColor=false;Cursor=Cursors.Hand;Font=new Font(TypeStyle.Han,9,FontStyle.Regular);}
 static GraphicsPath Rounded(RectangleF r,float dia){var p=new GraphicsPath();p.AddArc(r.X,r.Y,dia,dia,180,90);p.AddArc(r.Right-dia,r.Y,dia,dia,270,90);p.AddArc(r.Right-dia,r.Bottom-dia,dia,dia,0,90);p.AddArc(r.X,r.Bottom-dia,dia,dia,90,90);p.CloseFigure();return p;}
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hover=false;pressed=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnMouseDown(MouseEventArgs e){pressed=true;Invalidate();base.OnMouseDown(e);}
 protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
 protected override void OnEnabledChanged(EventArgs e){Invalidate();base.OnEnabledChanged(e);}
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;MattePaint.Fill(g,ClientRectangle,Top,Parent==null?Height:Parent.Height);float sc=Width/95f;float box=Height-28*sc;
 var bg=!Enabled?Color.FromArgb(241,241,241):Selected?(pressed?Color.FromArgb(0,79,151):Color.FromArgb(0,103,192)):(pressed?Color.FromArgb(215,215,215):hover?Color.White:Color.FromArgb(248,248,248));
 var fg=!Enabled?Color.FromArgb(163,163,163):Selected?Color.White:Color.FromArgb(31,31,31);
 using(var brush=new SolidBrush(bg))using(var path=Rounded(new RectangleF(1,1,Width-2,box-1),12*sc)){g.FillPath(brush,path);}
 var state=g.Save();g.TranslateTransform(Width/2f-10*sc,box/2f-10*sc);g.ScaleTransform(sc,sc);
 using(var p=new Pen(fg,1.45f)){p.StartCap=LineCap.Round;p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
  if(Symbol=="sound"){g.DrawPolygon(p,new[]{new Point(2,7),new Point(6,7),new Point(10,3),new Point(10,17),new Point(6,13),new Point(2,13)});g.DrawArc(p,9,5,8,10,-60,120);g.DrawArc(p,9,2,13,16,-58,115);}
  else if(Symbol=="book"){g.DrawLines(p,new[]{new Point(2,4),new Point(7,4),new Point(10,7),new Point(10,17),new Point(7,14),new Point(2,14),new Point(2,4)});g.DrawLines(p,new[]{new Point(18,4),new Point(13,4),new Point(10,7),new Point(10,17),new Point(13,14),new Point(18,14),new Point(18,4)});}
  else if(Symbol=="books"){g.DrawRectangle(p,3,3,5,14);g.DrawRectangle(p,9,3,5,14);g.DrawLine(p,16,3,18,16);g.DrawLine(p,4,6,7,6);g.DrawLine(p,10,6,13,6);}
  else if(Symbol=="again"){g.DrawEllipse(p,2,2,16,16);g.DrawLine(p,7,7,13,13);g.DrawLine(p,7,13,13,7);}
  else if(Symbol=="hard"){g.DrawEllipse(p,2,2,16,16);g.DrawArc(p,7,5,6,5,180,270);g.DrawLine(p,10,10,10,12);g.DrawLine(p,10,14,10,15);}
  else if(Symbol=="next"){g.DrawLine(p,2,10,18,10);g.DrawLines(p,new[]{new Point(11,3),new Point(18,10),new Point(11,17)});}
  else if(Symbol=="good"){g.DrawEllipse(p,2,2,16,16);g.DrawLines(p,new[]{new Point(6,10),new Point(9,13),new Point(15,7)});}
 }
 g.Restore(state);
 TypeStyle.Center(g,Text,Font,new Rectangle(0,(int)box,Width,Height-(int)box),Enabled?Color.FromArgb(35,35,35):Color.FromArgb(150,150,150));
 }
}
class QuickSlider:Control {
 int val=10;public bool Sliding{get;private set;}public Action<int> Preview,Commit;
 public int Value{get{return val;}set{val=Math.Max(1,Math.Min(200,value));Invalidate();}}
 public QuickSlider(){Cursor=Cursors.Hand;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);TabStop=false;}
 int At(int x){return Math.Max(1,Math.Min(200,1+(int)Math.Round(199.0*(x-7)/Math.Max(1,Width-14))));}
 protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){Sliding=true;Capture=true;Value=At(e.X);if(Preview!=null)Preview(Value);}base.OnMouseDown(e);}
 protected override void OnMouseMove(MouseEventArgs e){if(Sliding){Value=At(e.X);if(Preview!=null)Preview(Value);}base.OnMouseMove(e);}
 protected override void OnMouseUp(MouseEventArgs e){if(Sliding){Sliding=false;Capture=false;Value=At(e.X);if(Commit!=null)Commit(Value);}base.OnMouseUp(e);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;MattePaint.Fill(g,ClientRectangle,Top,Parent==null?Height:Parent.Height);float s=g.DpiX/96f,h=Height/2f,left=7*s,right=Width-7*s,thumb=left+(right-left)*(val-1)/199f;
 using(var p=new Pen(Color.FromArgb(138,138,138),3*s)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,left,h,right,h);}
 using(var p=new Pen(Color.FromArgb(0,103,192),3*s)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,left,h,thumb,h);}
 using(var b=new SolidBrush(Color.White))g.FillEllipse(b,thumb-8*s,h-8*s,16*s,16*s);
 using(var p=new Pen(Color.FromArgb(206,206,206),1f))g.DrawEllipse(p,thumb-8*s,h-8*s,16*s,16*s);
 using(var b=new SolidBrush(Color.FromArgb(0,103,192)))g.FillEllipse(b,thumb-4.5f*s,h-4.5f*s,9*s,9*s);
 }
}


public class FamiliarData {public int Version=1;public List<string> Words=new List<string>();}
static class FamiliarStore {
 public static string PathName{get{return Path.Combine(Data.Home,"familiar.xml");}}
 public static string Key(string word){return (word??"").Trim().ToLowerInvariant();}
 public static FamiliarData Load(){if(!File.Exists(PathName))return new FamiliarData();using(var s=File.OpenRead(PathName))return (FamiliarData)new XmlSerializer(typeof(FamiliarData)).Deserialize(s);}
 public static void Save(FamiliarData f){Directory.CreateDirectory(Data.Home);string p=PathName,t=p+".tmp";using(var s=new FileStream(t,FileMode.Create,FileAccess.Write,FileShare.None)){new XmlSerializer(typeof(FamiliarData)).Serialize(s,f);s.Flush(true);}if(File.Exists(p))File.Replace(t,p,p+".bak",true);else File.Move(t,p);}
}
class PlanRowData {public Entry Word;public bool Completed,Current,Familiar;}
static class BookTransaction{
 static string Marker{get{return Path.Combine(Data.Home,"book-change.pending");}}
 static string History{get{return Path.Combine(Data.Home,"book_history");}}
 public static T Clone<T>(T value){var ser=new XmlSerializer(typeof(T));using(var m=new MemoryStream()){ser.Serialize(m,value);m.Position=0;return (T)ser.Deserialize(m);}}
 static void RestoreFile(string original,string backup){if(File.Exists(backup)){string temp=original+".restore";File.Copy(backup,temp,true);if(File.Exists(original))File.Replace(temp,original,null,true);else File.Move(temp,original);}else if(File.Exists(original))File.Delete(original);}
 public static void Recover(){if(!File.Exists(Marker))return;string id=File.ReadAllText(Marker).Trim();Guid g;if(!Guid.TryParseExact(id,"N",out g))throw new IOException("词书切换回滚标记无效，需要保留原记录。");string dir=Path.Combine(History,id);if(!Directory.Exists(dir))throw new IOException("词书切换备份缺失。原记录尚未被覆盖。");
 RestoreFile(Data.FilePath,Path.Combine(dir,"journal.xml"));RestoreFile(OrderStore.PathName,Path.Combine(dir,"sequences.xml"));File.Delete(Marker);}
 public static void Save(Journal next,StudyOrders order){Recover();Directory.CreateDirectory(History);string id=Guid.NewGuid().ToString("N"),dir=Path.Combine(History,id);Directory.CreateDirectory(dir);
 if(File.Exists(Data.FilePath))File.Copy(Data.FilePath,Path.Combine(dir,"journal.xml"));if(File.Exists(OrderStore.PathName))File.Copy(OrderStore.PathName,Path.Combine(dir,"sequences.xml"));
 string tmp=Marker+".tmp";using(var f=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)){byte[] bytes=Encoding.UTF8.GetBytes(id);f.Write(bytes,0,bytes.Length);f.Flush(true);}File.Move(tmp,Marker);
 try{Data.Save(next);OrderStore.Save(order);File.Delete(Marker);}catch{Recover();throw;}
 }
}
class BookProgress:Control{
 int learned,total;public BookProgress(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);TabStop=false;Cursor=Cursors.Default;AccessibleRole=AccessibleRole.ProgressBar;}
 public int Learned{get{return learned;}}public int Total{get{return total;}}
 public void Set(int l,int t){learned=Math.Max(0,l);total=Math.Max(0,t);AccessibleName="当前词书已学 "+learned+" / "+total;Invalidate();}
 protected override void OnPaintBackground(PaintEventArgs e){MattePaint.Fill(e.Graphics,ClientRectangle,Top,Parent==null?Height:Parent.Height);}
 protected override void OnPaint(PaintEventArgs e){if(Width<2||Height<2)return;var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;var rect=new RectangleF(0,0,Width-1,Height-1);using(var p=MattePaint.Rounded(rect,Math.Max(2,Height-1)))using(var b=new SolidBrush(Color.FromArgb(198,203,208))){g.FillPath(b,p);if(learned>0&&total>0){var saved=g.Save();g.SetClip(p);using(var fill=new SolidBrush(Color.FromArgb(0,103,192)))g.FillRectangle(fill,0,0,(float)(Width*Math.Min(1.0,(double)learned/total)),Height);g.Restore(saved);}}}
}
class VirtualPlan:Control{
 class Row{public PlanRowData D;public string Key,Mean,Ipa;public bool Open;public int Y,H,MH,IH,W;public Font Head;}
 readonly float sc;readonly Action<Entry> mark;readonly VScrollBar bar;readonly Font head,small,meaning,ipa,markFont;
 readonly StringFormat near,wrap,center;readonly Dictionary<string,Row> cache=new Dictionary<string,Row>(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,int> indexes=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);readonly List<Row> rows=new List<Row>();
 int offset,total,hover=-1;Point mouse;bool updating;int S(int n){return (int)Math.Round(n*sc);}
 int RW{get{return Math.Max(S(120),Width-SystemInformation.VerticalScrollBarWidth-S(3));}}int Limit{get{return Math.Max(0,total-Height);}}
 static string Key(Entry w){return w.Book+"\u001f"+FamiliarStore.Key(w.Word);}
 public VirtualPlan(float scale,Action<Entry> markWord){sc=scale;mark=markWord;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);TabStop=true;Cursor=Cursors.Hand;AccessibleName="今日计划列表";
 head=new Font(TypeStyle.Emphasis,12.5f);small=new Font(TypeStyle.Han,8);meaning=new Font(TypeStyle.Han,9);ipa=new Font(TypeStyle.Latin,9);markFont=new Font(TypeStyle.Han,8.5f);
 near=SmoothLabel.Format(false);near.LineAlignment=StringAlignment.Center;wrap=SmoothLabel.Format(true);wrap.LineAlignment=StringAlignment.Near;center=(StringFormat)near.Clone();center.Alignment=StringAlignment.Center;
 bar=new VScrollBar{TabStop=false,SmallChange=S(47)};Controls.Add(bar);bar.ValueChanged+=(a,e)=>{if(updating)return;offset=bar.Value;hover=-1;Invalidate();};}
 protected override void Dispose(bool disposing){if(disposing){foreach(var r in cache.Values)if(r.Head!=null&&r.Head!=head)r.Head.Dispose();head.Dispose();small.Dispose();meaning.Dispose();ipa.Dispose();markFont.Dispose();near.Dispose();wrap.Dispose();center.Dispose();}base.Dispose(disposing);}
 int Find(int y){int l=0,h=rows.Count-1;while(l<=h){int m=(l+h)>>1;var r=rows[m];if(y<r.Y)h=m-1;else if(y>=r.Y+r.H+S(6))l=m+1;else return m;}return Math.Min(l,rows.Count-1);}
 Row ScrollAnchor(){int i=Find(offset);return i>=0&&i<rows.Count?rows[i]:null;}
 void Restore(Row anchor,int delta){int i;if(anchor!=null&&indexes.TryGetValue(anchor.Key,out i))SetOffset(rows[i].Y+delta);else SetOffset(offset);}
 void SetOffset(int n){n=Math.Max(0,Math.Min(Limit,n));if(n==offset&&n==bar.Value)return;offset=n;updating=true;try{bar.Value=Math.Min(n,Math.Max(0,bar.Maximum-bar.LargeChange+1));}finally{updating=false;}hover=-1;Invalidate();}
 void Metrics(){updating=true;try{bar.SetBounds(Width-SystemInformation.VerticalScrollBarWidth,0,SystemInformation.VerticalScrollBarWidth,Height);bar.Minimum=0;bar.LargeChange=Math.Max(1,Height);bar.Maximum=Math.Max(0,total-1);bar.Visible=total>Height;offset=Math.Max(0,Math.Min(Limit,offset));bar.Value=Math.Min(offset,Math.Max(0,bar.Maximum-bar.LargeChange+1));}finally{updating=false;}}
 void Detail(Row r,Graphics g){if(r.Mean==null){r.Mean=PlanPane.FirstMeaning(r.D.Word);r.Ipa=PlanPane.Ipa(r.D.Word);}int w=RW-S(20);if(r.W!=w){r.MH=SmoothLabel.NeededHeight(r.Mean,meaning,w,g);r.IH=SmoothLabel.NeededHeight(r.Ipa,ipa,w,g);r.W=w;}}
 void LayoutRows(int from,bool resize=false){if(rows.Count==0){total=0;Metrics();return;}from=Math.Max(0,Math.Min(rows.Count-1,from));int y=from==0?0:rows[from-1].Y+rows[from-1].H+S(6);using(var g=CreateGraphics()){for(int i=from;i<rows.Count;i++){var r=rows[i];r.Y=y;r.H=S(51);if(resize&&r.Head!=null){if(r.Head!=head)r.Head.Dispose();r.Head=null;}if(r.Open){Detail(r,g);r.H+=r.MH+r.IH+S(12);}y+=r.H+S(6);}}total=y;Metrics();}
 protected override void OnResize(EventArgs e){base.OnResize(e);if(bar==null)return;var a=ScrollAnchor();int delta=a==null?0:offset-a.Y;LayoutRows(0,true);Restore(a,delta);Invalidate();}
 public void SetRows(List<PlanRowData> data){var a=ScrollAnchor();int delta=a==null?0:offset-a.Y;int old=offset;var prev=rows.ToArray();int first=Int32.MaxValue;var changed=new List<int>();rows.Clear();indexes.Clear();
 for(int i=0;i<data.Count;i++){var x=data[i];string k=Key(x.Word);Row r;if(!cache.TryGetValue(k,out r)){r=new Row{Key=k,D=x};cache.Add(k,r);}else{if(r.D.Word!=x.Word&&(r.D.Word.Meaning!=x.Word.Meaning||r.D.Word.Gloss!=x.Word.Gloss)){r.Mean=null;r.W=0;first=Math.Min(first,i);}if(r.D.Completed!=x.Completed||r.D.Current!=x.Current||r.D.Familiar!=x.Familiar)changed.Add(i);r.D=x;}rows.Add(r);indexes[k]=i;if(i>=prev.Length||prev[i]!=r)first=Math.Min(first,i);}
 if(prev.Length!=rows.Count)first=Math.Min(first,Math.Min(prev.Length,rows.Count));if(first!=Int32.MaxValue){LayoutRows(first);Restore(a,delta);int y=first<rows.Count?rows[first].Y-offset:Math.Max(0,total-offset-S(6));DirtyFrom(y);}else{Metrics();if(old!=offset)Invalidate();foreach(int i in changed)Dirty(i);}}
 void DirtyFrom(int y){y=Math.Max(0,y);if(y<Height)Invalidate(new Rectangle(0,y,RW,Height-y));}
 void Dirty(int i){if(i<0||i>=rows.Count)return;var r=rows[i];var rect=Rectangle.Intersect(ClientRectangle,new Rectangle(0,r.Y-offset,RW,r.H+S(6)));if(!rect.IsEmpty)Invalidate(rect);}
 int Current(){return rows.FindIndex(r=>r.D.Current);}
 public void FocusCurrent(){int i=Current();if(i>=0)SetOffset(Math.Max(0,rows[i].Y-S(4)));}
 public bool CurrentVisible(){int i=Current();return i>=0&&rows[i].Y>=offset&&rows[i].Y+S(51)<=offset+Height;}
 public string CurrentTop(){int i=Find(offset+S(4));return i>=0&&i<rows.Count?rows[i].D.Word.Word:null;}
 public int Offset{get{return offset;}}
 void Jump(int i){if(i>=0&&(rows[i].Y<offset||rows[i].Y+S(51)>offset+Height))SetOffset(rows[i].Y);}
 void Toggle(int i){var r=rows[i];var a=ScrollAnchor();int delta=a==null?0:offset-a.Y;int y=r.Y-offset;r.Open=!r.Open;LayoutRows(i);Restore(a,delta);DirtyFrom(y);}
 static void TextAt(Graphics g,string t,Font f,Color c,Rectangle b,StringFormat fmt){if(b.Width<=0||b.Height<=0)return;using(var brush=new SolidBrush(c))g.DrawString(t??"",f,brush,b,fmt);}
 Font Head(Row r,Graphics g,int w){if(r.Head!=null)return r.Head;using(var f=SmoothLabel.Format(false)){f.Trimming=StringTrimming.None;if(g.MeasureString(r.D.Word.Word,head,PointF.Empty,f).Width<=w)return r.Head=head;Font z=null;for(float n=12;n>=9;n-=.5f){if(z!=null)z.Dispose();z=new Font(TypeStyle.Emphasis,n);if(g.MeasureString(r.D.Word.Word,z,PointF.Empty,f).Width<=w)break;}return r.Head=z??head;}}
 protected override void OnPaintBackground(PaintEventArgs e){MattePaint.Fill(e.Graphics,ClientRectangle,Top,Parent==null?Height:Parent.Height);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;int w=RW;
 if(rows.Count==0){TextAt(g,"还没有今日任务。请先选词书与学习顺序。",meaning,Color.DimGray,new Rectangle(0,0,w,S(80)),wrap);return;}
 int first=Math.Max(0,Find(offset+Math.Max(0,e.ClipRectangle.Top))),end=offset+Math.Min(Height,e.ClipRectangle.Bottom);
 for(int i=first;i<rows.Count&&rows[i].Y<end;i++){var r=rows[i];int y=r.Y-offset,pad=S(10),nw=w-S(94);bool cur=r.D.Current,over=i==hover;
 using(var b=new SolidBrush(cur?Color.FromArgb(221,237,252):over?Color.White:Color.FromArgb(248,248,248)))using(var path=MattePaint.Rounded(new RectangleF(0,y,w,r.H),S(12)))g.FillPath(b,path);
 if(cur)using(var b=new SolidBrush(Color.FromArgb(0,103,192)))g.FillRectangle(b,S(3),y+S(9),S(3),S(33));
 TextAt(g,r.D.Word.Word,Head(r,g,nw),Color.FromArgb(35,35,35),new Rectangle(pad,y+S(3),nw,S(27)),near);
 TextAt(g,(cur?"正在背":r.D.Completed?"已学":"待学")+(r.Open?"  ·  收起":"  ·  展开"),small,cur?Color.FromArgb(0,103,192):Color.DimGray,new Rectangle(pad,y+S(29),nw,S(19)),near);
 var btn=new Rectangle(w-S(67),y+S(11),S(57),S(28));if(over&&btn.Contains(mouse))using(var b=new SolidBrush(Color.FromArgb(228,233,238)))using(var path=MattePaint.Rounded(btn,S(7)))g.FillPath(b,path);
 TextAt(g,r.D.Familiar?"撤熟":"标熟",markFont,r.D.Familiar?Color.DimGray:Color.FromArgb(0,103,192),btn,center);
 if(r.Open){TextAt(g,r.Mean,meaning,Color.FromArgb(45,45,45),new Rectangle(pad,y+S(51),w-S(20),r.MH),wrap);TextAt(g,r.Ipa,ipa,Color.DimGray,new Rectangle(pad,y+S(54)+r.MH,w-S(20),r.IH),wrap);}
 }}
 int Hit(Point p){int i=Find(offset+p.Y);return i>=0&&i<rows.Count&&p.X>=0&&p.X<RW&&p.Y+offset>=rows[i].Y&&p.Y+offset<rows[i].Y+rows[i].H?i:-1;}
 void ClickAt(Point p){int i=Hit(p);if(i<0)return;var r=rows[i];var b=new Rectangle(RW-S(67),r.Y-offset+S(11),S(57),S(28));if(b.Contains(p))mark(r.D.Word);else Toggle(i);}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();ClickAt(e.Location);}}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(mouse==e.Location)return;mouse=e.Location;int old=hover;hover=Hit(mouse);if(old!=hover)Dirty(old);Dirty(hover);}
 protected override void OnMouseLeave(EventArgs e){int old=hover;hover=-1;Dirty(old);base.OnMouseLeave(e);}
 protected override void OnMouseWheel(MouseEventArgs e){SetOffset(offset-e.Delta/120*S(66));}
 protected override bool IsInputKey(Keys k){return k==Keys.Up||k==Keys.Down||k==Keys.PageUp||k==Keys.PageDown||k==Keys.Home||k==Keys.End||base.IsInputKey(k);}
 protected override void OnKeyDown(KeyEventArgs e){switch(e.KeyCode){case Keys.Up:SetOffset(offset-S(51));break;case Keys.Down:SetOffset(offset+S(51));break;case Keys.PageUp:SetOffset(offset-Height);break;case Keys.PageDown:SetOffset(offset+Height);break;case Keys.Home:SetOffset(0);break;case Keys.End:SetOffset(Limit);break;default:base.OnKeyDown(e);return;}e.Handled=true;}
 int Index(string w){return rows.FindIndex(r=>String.Equals(FamiliarStore.Key(r.D.Word.Word),FamiliarStore.Key(w),StringComparison.OrdinalIgnoreCase));}
 public void TestClickWord(string w){int i=Index(w);if(i<0)throw new Exception("missing plan word");Jump(i);ClickAt(new Point(S(20),rows[i].Y-offset+S(15)));}
 public void TestClickMark(string w){int i=Index(w);if(i<0)throw new Exception("missing plan word");Jump(i);ClickAt(new Point(RW-S(35),rows[i].Y-offset+S(20)));}
 public bool IsExpanded(string w){int i=Index(w);return i>=0&&rows[i].Open;}
 public string MeaningShown(string w){int i=Index(w);return i>=0&&rows[i].Open?rows[i].Mean:null;}
 public string IpaShown(string w){int i=Index(w);return i>=0&&rows[i].Open?rows[i].Ipa:null;}
 public void ScrollTop(){SetOffset(0);}public bool TestScroll(){if(Limit==0)return false;SetOffset(Math.Min(S(350),Limit));return offset>0;}
}
class PlanPane:Form {
 readonly Form owner;readonly Func<List<PlanRowData>> getRows;readonly Action<Entry> mark;readonly Action close;
 readonly float sc;MatteSurface surface;Label summary;VirtualPlan scroll;Button exit;readonly Func<long> getRevision;long lastRevision=-1;
 string signature="";HashSet<string> expanded=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 Dictionary<string,Label> wordLabels=new Dictionary<string,Label>(StringComparer.OrdinalIgnoreCase);
 Dictionary<string,Button> markButtons=new Dictionary<string,Button>(StringComparer.OrdinalIgnoreCase);
 Dictionary<string,string> means=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase),ipas=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 public List<PlanRowData> Displayed=new List<PlanRowData>();bool ghost;int originalFlags;
 const int GwlExStyle=-20,Flags=0x20|0x08000000;
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern int GetWindowLong(IntPtr w,int i);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern int SetWindowLong(IntPtr w,int i,int n);
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int attr,ref int n,int size);
 int S(int x){return (int)Math.Round(x*sc);}
 Font F(float size,bool english=false,bool semi=false){return new Font(english?(semi?TypeStyle.Emphasis:TypeStyle.Latin):TypeStyle.Han,size,FontStyle.Regular);}
 public PlanPane(Form main,float scale,Func<List<PlanRowData>> list,Func<long> revision,Action<Entry> markWord,Action closePane){
 owner=main;sc=scale;getRows=list;getRevision=revision;mark=markWord;close=closePane;AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;Text="页边词卡 · 今日计划";ShowInTaskbar=false;TopMost=main.TopMost;DoubleBuffered=true;BackColor=MattePaint.TopColor;
 ClientSize=new Size(S(330),S(470));surface=new MatteSurface{Dock=DockStyle.Fill};Controls.Add(surface);
 var title=new SmoothLabel{Text="今日单词计划",Font=F(12),BackColor=Color.Transparent,ForeColor=Color.FromArgb(38,38,38),TextAlign=ContentAlignment.MiddleLeft};title.SetBounds(S(15),S(10),S(235),S(27));surface.Controls.Add(title);
 summary=new SmoothLabel{Text="",Font=F(8.5f),BackColor=Color.Transparent,ForeColor=Color.FromArgb(90,90,90),TextAlign=ContentAlignment.MiddleLeft};summary.SetBounds(S(15),S(37),S(292),S(20));surface.Controls.Add(summary);
 exit=new MatteButton{Text="×",Font=F(13)};exit.SetBounds(Width-S(40),S(9),S(30),S(30));exit.Click+=(a,e)=>close();surface.Controls.Add(exit);
 scroll=new VirtualPlan(sc,markWord);scroll.SetBounds(S(12),S(64),Width-S(24),Height-S(76));surface.Controls.Add(scroll);
 FormClosing+=(a,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;close();}};
 Resize+=(a,e)=>{exit.Left=Width-S(40);summary.Width=Width-S(28);scroll.SetBounds(S(12),S(64),Math.Max(S(120),Width-S(24)),Math.Max(S(70),Height-S(76)));Round();};Round();
 }
 protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ClassStyle|=0x00020000;return cp;}}
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);try{int round=2,border=-2,none=1;DwmSetWindowAttribute(Handle,33,ref round,4);DwmSetWindowAttribute(Handle,34,ref border,4);DwmSetWindowAttribute(Handle,38,ref none,4);}catch{}}
 void Round(){using(var p=MattePaint.Rounded(new RectangleF(0,0,Math.Max(1,Width),Math.Max(1,Height)),S(22))){var old=Region;Region=new Region(p);if(old!=null)old.Dispose();}}
 public void Reposition(){var r=Screen.FromControl(owner).WorkingArea;int gap=S(9);int avail=Math.Max(S(210),r.Width-owner.Width-gap-S(16));int width=Math.Min(S(330),avail),height=Math.Min(Math.Max(S(422),owner.Height+S(72)),Math.Min(S(550),r.Height-S(12)));
 int x=owner.Left-gap-width;if(x<r.Left+S(5)){if(owner.Right+gap+width<=r.Right-S(5))x=owner.Right+gap;else x=Math.Max(r.Left+S(5),Math.Min(owner.Left-width,r.Right-width-S(5)));}
 int y=Math.Max(r.Top+S(5),Math.Min(owner.Bottom-height,r.Bottom-height-S(5)));TopMost=owner.TopMost;if(Bounds!=new Rectangle(x,y,width,height))SetBounds(x,y,width,height);}
 public void SetGhost(bool value){if(value==ghost)return;if(value){originalFlags=GetWindowLong(Handle,GwlExStyle)&Flags;ghost=true;Opacity=0;SetWindowLong(Handle,GwlExStyle,GetWindowLong(Handle,GwlExStyle)|Flags);}else{ghost=false;SetWindowLong(Handle,GwlExStyle,(GetWindowLong(Handle,GwlExStyle)&~Flags)|originalFlags);Opacity=1;}}
 public bool IsGhost{get{return ghost;}}
 public static string FirstMeaning(Entry w){string s=w.Meaning??"";var a=System.Text.RegularExpressions.Regex.Split(s,@"；\s*(?=[A-Za-z.]{1,10}\.\s)");return a.Length>0?a[0]:s;}
 public static string Ipa(Entry w){string s=w.Gloss??"";System.Text.RegularExpressions.Match uk=System.Text.RegularExpressions.Regex.Match(s,@"英音\s+(/[^/\r\n]+/)"),us=System.Text.RegularExpressions.Regex.Match(s,@"美音\s+(/[^/\r\n]+/)");if(!uk.Success&&!us.Success)return "音标暂无资料";return (uk.Success?"英 "+uk.Groups[1].Value:"")+(uk.Success&&us.Success?"   ":"")+(us.Success?"美 "+us.Groups[1].Value:"");}
 public void RefreshRows(bool force=false){long rev=getRevision();if(!force&&rev==lastRevision)return;lastRevision=rev;Displayed=getRows();summary.Text="已学 "+Displayed.Count(x=>x.Completed)+"  ·  待学 "+Displayed.Count(x=>!x.Completed)+"  ·  点词展开";scroll.SetRows(Displayed);}
 public void FocusCurrent(){scroll.FocusCurrent();}public bool CurrentVisible(){return scroll.CurrentVisible();}public string CurrentTop(){return scroll.CurrentTop();}public int ScrollOffset{get{return scroll.Offset;}}
 public void TestClickWord(string w){scroll.TestClickWord(w);}public void TestClickMark(string w){scroll.TestClickMark(w);}public bool IsExpanded(string w){return scroll.IsExpanded(w);}public string MeaningShown(string w){return scroll.MeaningShown(w);}public string IpaShown(string w){return scroll.IpaShown(w);}
 public void ScrollTop(){scroll.ScrollTop();}public bool TestScroll(){return scroll.TestScroll();}
}
class EdgeGrip:Control{
 public readonly int Direction;
 public EdgeGrip(int d){SetStyle(ControlStyles.ResizeRedraw,true);Direction=d;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);TabStop=false;AccessibleName="调整窗口大小";Cursor=(d==1||d==2)?Cursors.SizeWE:(d==4||d==8)?Cursors.SizeNS:(d==5||d==10)?Cursors.SizeNWSE:Cursors.SizeNESW;}
 protected override void OnPaintBackground(PaintEventArgs e){MattePaint.Fill(e.Graphics,ClientRectangle,Top,Parent==null?Height:Parent.Height);}
}
class Card:Form {
 static Color paper=Color.FromArgb(235,235,235),ink=Color.FromArgb(31,31,31),subtle=Color.FromArgb(72,72,72),blue=Color.FromArgb(0,103,192),shade=Color.FromArgb(247,247,247),line=Color.FromArgb(235,235,235);
 Journal j; StudyOrders orders;FamiliarData familiar;HashSet<string> familiarKeys;PlanPane plan;long planRevision;readonly List<EdgeGrip> resizeGrips=new List<EdgeGrip>();bool zooming;Point resizeStart;Rectangle resizeBase;int resizeZoom,resizeDirection;bool planOpen=false;Button familiarButton;Random rng=new Random(); Entry current; bool reveal=false,mini=false,drag=false,modal=false,hovered=false; DateTime outside=DateTime.MinValue,lastCheck=DateTime.MinValue;Point dragStart,startPos;
 Panel header,body;Label title,meta,prompt,answer,example,exampleZh,bottom,targetLabel;ExampleViewport exampleViewport;Dictionary<Control,int> lowerY=new Dictionary<Control,int>();int fullHeightPx;Button menu,fold,hide,sound,details,show,again,hard,good,gear,miniFold,miniHide;int nativeCorner,nativeBackdrop,nativeBorder;Bar bar;BookProgress bookProgress;bool ghosted=false;int ghostFlagsBefore;DateTime restoreUntil=DateTime.MinValue;
 Icon trayIcon;bool trayLight;DateTime lastTheme=DateTime.MinValue;SpeechSynthesizer voice; ContextMenuStrip choices;NotifyIcon tray;System.Windows.Forms.Timer tick;EventWaitHandle activate;
 ToolTip tip=new ToolTip{AutoPopDelay=25000,InitialDelay=400,ReshowDelay=100}; bool test;
 string cacheName=null;List<Entry> cached; float scale=1,dpiScale=1;int S(int n){return (int)Math.Round(n*scale);}
 Font F(float size,FontStyle style){return new Font(TypeStyle.Han,size*j.UiZoom/100f,style,GraphicsUnit.Point);}
 void Rect(Control c,int x,int y,int w,int h){c.SetBounds(S(x),S(y),S(w),S(h));}
 Label LabelAt(Control box,int x,int y,int w,int h,string text,float fs,Color color,bool bold=false){
 var l=new SmoothLabel{Text=text,ForeColor=color,BackColor=Color.Transparent,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false,Font=F(fs,bold?FontStyle.Bold:FontStyle.Regular)};Rect(l,x,y,w,h);box.Controls.Add(l);return l;}
 Button ButtonAt(Control box,int x,int y,int w,int h,string text,Action act,Color bg,Color fg,float fs=9){
 var b=new Button{Text=text,BackColor=bg,ForeColor=fg,FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false,Cursor=Cursors.Hand,TabStop=false,UseCompatibleTextRendering=true,Font=F(fs,FontStyle.Regular)};b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=bg==paper?shade:Color.FromArgb(Math.Max(0,bg.R-12),Math.Max(0,bg.G-12),Math.Max(0,bg.B-12));Rect(b,x,y,w,h);box.Controls.Add(b);b.Click+=(a,e)=>act();return b;}
 public Card(Journal state,EventWaitHandle active,bool testing){
 j=state;orders=OrderStore.Load();familiar=FamiliarStore.Load();familiarKeys=new HashSet<string>(familiar.Words.Select(FamiliarStore.Key),StringComparer.OrdinalIgnoreCase);test=testing;activate=active;using(var g=Graphics.FromHwnd(IntPtr.Zero))dpiScale=Math.Min(2.5f,Math.Max(1f,g.DpiX/96));j.UiZoom=Math.Max(75,Math.Min(180,j.UiZoom));scale=dpiScale*j.UiZoom/100f;
 AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;DoubleBuffered=true;Text="页边词卡 · WordMargin";BackColor=line;KeyPreview=true;TopMost=j.Pinned;ShowInTaskbar=false;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 StartPosition=FormStartPosition.Manual;fullHeightPx=S(368);ClientSize=new Size(S(368),fullHeightPx);var area=Screen.PrimaryScreen.WorkingArea;Location=new Point(area.Right-Width-S(14),area.Bottom-Height-S(16));
 if(j.UiVersion==5 && Screen.AllScreens.Any(scr=>scr.WorkingArea.IntersectsWith(new Rectangle(j.X,j.Y,S(100),S(30)))))Location=new Point(j.X,j.Y);
 j.UiVersion=5;Header();
 body=new MatteSurface();Rect(body,0,0,368,368);Controls.Add(body);
 // No visible book-name row or title row. The word is the topmost content.
 meta=LabelAt(body,0,0,1,1,"",8,subtle);meta.Visible=false;
 prompt=LabelAt(body,24,9,214,39,"",20,ink,false);((SmoothLabel)prompt).FitTitle=true;familiarButton=SmallButton(body,242,13,47,29,"标熟",()=>ToggleFamiliar(current),8.8f);tip.SetToolTip(familiarButton,"全局熟词：今后所有词书跳过，不计入今日新词。可在设置撤销。");
 fold=SmallButton(body,294,13,26,29,"−",()=>SetMini(!mini),13);tip.SetToolTip(fold,"收起成一行");
 hide=SmallButton(body,329,13,26,29,"×",ToTray,13);tip.SetToolTip(hide,"手动隐藏到托盘");
 answer=LabelAt(body,24,49,320,24,"",9.8f,blue,false);((SmoothLabel)answer).WrapText=true;
 exampleViewport=new ExampleViewport();Rect(exampleViewport,24,76,320,40);body.Controls.Add(exampleViewport);example=LabelAt(exampleViewport,0,0,320,40,"",9.5f,ink);example.TextAlign=ContentAlignment.TopLeft;((SmoothLabel)example).WrapText=true;exampleZh=LabelAt(exampleViewport,0,20,320,20,"",9.3f,subtle);exampleZh.TextAlign=ContentAlignment.TopLeft;((SmoothLabel)exampleZh).WrapText=true;example.MouseWheel+=(a,e)=>exampleViewport.Wheel(e.Delta);exampleZh.MouseWheel+=(a,e)=>exampleViewport.Wheel(e.Delta);
 details=SmallButton(body,320,235,27,23,"⋯",ShowDetails,12);details.Visible=false;
 Divider(body,122);
 sound=TileAt(body,25,134,"发音","sound",Speak);
 show=TileAt(body,133,134,"详情","book",()=>{if(current==null&&Order()==null)ChooseOrder();else ShowDetails();});
 menu=TileAt(body,241,134,"词书","books",ShowBooks);
 again=TileAt(body,25,224,"忘了 · 1","again",()=>Grade(0));
 hard=TileAt(body,133,224,"模糊 · 2","hard",()=>Grade(1));
 good=TileAt(body,241,224,"记住 · 3","good",()=>{if(reveal)Next();else Grade(2);});
 Divider(body,306);
 targetLabel=LabelAt(body,24,310,320,22,"词书进度",8.6f,ink);
 bookProgress=new BookProgress();Rect(bookProgress,24,333,320,7);body.Controls.Add(bookProgress);
 bottom=LabelAt(body,24,340,205,25,"",8,subtle);
 
 gear=SmallButton(body,323,338,30,28,"",()=>ShowSettings(gear),14);((MatteButton)gear).Gear=true;gear.AccessibleName="设置";tip.SetToolTip(gear,"设置");
 bar=new Bar();Rect(bar,24,364,145,2);bar.Visible=false;body.Controls.Add(bar);
 foreach(Control c in body.Controls)if(c.Top>=S(122))lowerY[c]=c.Top;foreach(Control c in new Control[]{body,answer,example,exampleZh,bottom,targetLabel})BindDrag(c);BindWord(prompt);

 tray=new NotifyIcon{Icon=Icon,Text="页边词卡 · 左键收起或打开，右键菜单",Visible=!test};CheckTrayIcon(true);tray.MouseClick+=(a,e)=>{if(e.Button==MouseButtons.Left)ToggleFromTray();};
 var tm=new ContextMenuStrip();tm.Items.Add("显示词卡",null,(a,e)=>Restore());tm.Items.Add("退出词卡",null,(a,e)=>Close());tray.ContextMenuStrip=tm;
 tick=new System.Windows.Forms.Timer{Interval=65};tick.Tick+=(a,e)=>{if(activate!=null&&activate.WaitOne(0))Restore();var now=DateTime.UtcNow;if(!modal&&!drag&&(choices==null||!choices.Visible)&&Visible)ObservePointer(InsideWindows(Cursor.Position),now);
 if((now-lastCheck).TotalSeconds>=1){lastCheck=now;if((now-lastTheme).TotalSeconds>=5){lastTheme=now;CheckTrayIcon();}if(current==null&&!modal)Next();}};
 if(!test){tick.Start();Shown+=(a,e)=>BeginInvoke((Action)(()=>{if(Order()==null&&Book().Count>0)ChooseOrder();}));}
 MakeResizeGrips();Resize+=(a,e)=>{Round();PlaceResizeGrips();if(!zooming)ArrangePlan();};LocationChanged+=(a,e)=>{if(!zooming)ArrangePlan();};Round();PlaceResizeGrips();FormClosing+=(a,e)=>{RememberPos();tray.Visible=false;};FormClosed+=(a,e)=>{tick.Dispose();tray.Dispose();if(trayIcon!=null)trayIcon.Dispose();if(plan!=null&&!plan.IsDisposed)plan.Dispose();if(voice!=null)voice.Dispose();};
 Next();
 }
 QuickTile TileAt(Control box,int x,int y,string t,string icon,Action action){var b=new QuickTile{Text=t,Symbol=icon,PanelColor=paper,AccessibleName=t,Font=F(9,FontStyle.Regular)};Rect(b,x,y,95,75);box.Controls.Add(b);b.Click+=(a,e)=>action();return b;}
 void Divider(Control box,int y){var p=new Panel{BackColor=Color.FromArgb(213,213,213)};Rect(p,0,y,368,1);box.Controls.Add(p);}
 void ShowSettings(Control anchor){BuildMenu();choices.Show(anchor,new Point(0,anchor.Height));}
 Button SmallButton(Control box,int x,int y,int w,int h,string text,Action action,float fs){var b=new MatteButton{Text=text,Font=F(fs,FontStyle.Regular),AccessibleName=text};Rect(b,x,y,w,h);box.Controls.Add(b);b.Click+=(a,e)=>action();return b;}
 void BindDrag(Control c){c.MouseDown+=(a,e)=>{if(e.Button==MouseButtons.Left){drag=true;dragStart=c.PointToScreen(e.Location);startPos=Location;c.Capture=true;}};c.MouseMove+=(a,e)=>{if(drag){var p=c.PointToScreen(e.Location);Location=new Point(startPos.X+p.X-dragStart.X,startPos.Y+p.Y-dragStart.Y);}};c.MouseUp+=(a,e)=>{if(!drag)return;drag=false;c.Capture=false;RememberPos();};}

 Icon ReadTrayIcon(bool light){int px=Math.Max(16,S(16));using(var f=Assembly.GetExecutingAssembly().GetManifestResourceStream(light?"tray-light":"tray-dark"))using(var i=new Icon(f,new Size(px,px)))return (Icon)i.Clone();}
 void CheckTrayIcon(bool force=false){bool light=true;try{using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")){if(k!=null)light=Convert.ToInt32(k.GetValue("SystemUsesLightTheme",1))!=0;}}catch{}
 if(!force&&trayIcon!=null&&trayLight==light)return;try{var next=ReadTrayIcon(light);var old=trayIcon;trayIcon=next;trayLight=light;tray.Icon=next;if(old!=null)old.Dispose();}catch{}}

 void Header(){
 header=new MatteSurface();Rect(header,0,0,368,39);Controls.Add(header);title=LabelAt(header,20,0,258,38,"",10,ink,true);
 miniFold=SmallButton(header,303,4,24,29,"＋",()=>SetMini(false),13);miniHide=SmallButton(header,333,4,24,29,"×",ToTray,13);
 BindDrag(header);BindDrag(title);header.Visible=false;
 }
 protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ClassStyle|=0x00020000;return cp;}}
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int attr,ref int value,int size);
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);try{int round=2;nativeCorner=DwmSetWindowAttribute(Handle,33,ref round,4);int noBorder=unchecked((int)0xfffffffe);nativeBorder=DwmSetWindowAttribute(Handle,34,ref noBorder,4);int matte=1;nativeBackdrop=DwmSetWindowAttribute(Handle,38,ref matte,4);}catch{nativeCorner=nativeBackdrop=nativeBorder=-1;}}

 void Round(){try{using(var path=new GraphicsPath()){int n=S(22),w=ClientSize.Width,h=ClientSize.Height;path.AddArc(0,0,n,n,180,90);path.AddArc(w-n-1,0,n,n,270,90);path.AddArc(w-n-1,h-n-1,n,n,0,90);path.AddArc(0,h-n-1,n,n,90,90);path.CloseFigure();var old=Region;Region=new Region(path);if(old!=null)old.Dispose();}}catch{}}
 void RememberPos(){j.X=Left;j.Y=Top;Persist();}
 void Persist(){try{Data.Save(j);}catch(Exception e){Message("学习记录未能保存："+e.Message,"页边词卡");}}
 void Message(string text,string caption){bool was=modal;modal=true;try{MessageBox.Show(this,text,caption);}finally{modal=was;hovered=false;outside=DateTime.MinValue;}}
 const int GwlExStyle=-20,WsTransparent=0x20,WsNoActivate=0x08000000,PassFlags=WsTransparent|WsNoActivate;
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern int GetWindowLong(IntPtr window,int index);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern int SetWindowLong(IntPtr window,int index,int value);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point point);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool IsChild(IntPtr parent,IntPtr child);
 void Ghost(){if(ghosted||!Visible||mini)return;ghostFlagsBefore=GetWindowLong(Handle,GwlExStyle)&PassFlags;ghosted=true;Opacity=0;SetWindowLong(Handle,GwlExStyle,GetWindowLong(Handle,GwlExStyle)|PassFlags);if(planOpen&&plan!=null&&!plan.IsDisposed&&plan.Visible)plan.SetGhost(true);}
 void UnGhost(){if(ghosted){ghosted=false;SetWindowLong(Handle,GwlExStyle,(GetWindowLong(Handle,GwlExStyle)&~PassFlags)|ghostFlagsBefore);Opacity=1;}if(plan!=null&&!plan.IsDisposed&&plan.IsGhost)plan.SetGhost(false);}
 void ToggleGhostMode(){j.AutoHide=!j.AutoHide;outside=DateTime.MinValue;if(!j.AutoHide)UnGhost();Persist();Render();}
 void ObservePointer(bool inside,DateTime now){if(!j.AutoHide||mini){UnGhost();outside=DateTime.MinValue;return;}
 if(inside){UnGhost();outside=DateTime.MinValue;restoreUntil=DateTime.MinValue;return;}
 if(ghosted||now<restoreUntil)return;
 if(outside==DateTime.MinValue)outside=now;else if((now-outside).TotalMilliseconds>=180)Ghost();}
 void ToggleFromTray(){
  if(modal)return;
  if(!Visible||ghosted||WindowState==FormWindowState.Minimized||mini){
   if(mini)SetMini(false);
   Restore();
  }else ToTray();
 }
 void ToTray(){UnGhost();if(plan!=null&&!plan.IsDisposed)plan.Hide();Hide();outside=DateTime.MinValue;restoreUntil=DateTime.MinValue;}
 void Restore(){UnGhost();outside=DateTime.MinValue;restoreUntil=DateTime.UtcNow.AddMilliseconds(850);Show();WindowState=FormWindowState.Normal;if(planOpen)ShowPlan();Activate();}

 void SetMini(bool v){if(v&&planOpen)TogglePlan();mini=v;body.Visible=!v;header.Visible=v;int old=Height;UnGhost();ClientSize=new Size(S(368),v?S(39):fullHeightPx);if(Top>=Screen.FromControl(this).WorkingArea.Bottom-old-S(32))Top+=old-Height;miniFold.Text="＋";Render();PlaceResizeGrips();}
 // Border/corner hit zones do not add chrome or intercept mouse events outside this window.
 void MakeResizeGrips(){
  foreach(int dir in new[]{1,2,4,8,5,6,9,10}){
   var grip=new EdgeGrip(dir);resizeGrips.Add(grip);Controls.Add(grip);grip.BringToFront();
   grip.MouseDown+=(a,e)=>{if(e.Button!=MouseButtons.Left||mini)return;resizeDirection=grip.Direction;resizeStart=grip.PointToScreen(e.Location);resizeBase=Bounds;resizeZoom=j.UiZoom;drag=true;grip.Capture=true;};
   grip.MouseMove+=(a,e)=>{if(!drag||resizeDirection!=grip.Direction||!grip.Capture)return;var pt=grip.PointToScreen(e.Location);ResizeAt(pt);};
   grip.MouseUp+=(a,e)=>{if(!drag||resizeDirection!=grip.Direction)return;resizeDirection=0;drag=false;grip.Capture=false;RememberPos();};
   grip.MouseCaptureChanged+=(a,e)=>{if(resizeDirection==grip.Direction&&!grip.Capture){resizeDirection=0;drag=false;RememberPos();}};
  }
 }
 void PlaceResizeGrips(){
  if(resizeGrips.Count==0)return;int w=ClientSize.Width,h=ClientSize.Height,e=Math.Max(4,(int)Math.Round(5*dpiScale)),corner=Math.Max(e*2,(int)Math.Round(12*dpiScale));
  foreach(var grip in resizeGrips){grip.Visible=!mini;if(mini)continue;switch(grip.Direction){
   case 1:grip.SetBounds(0,corner,e,Math.Max(1,h-2*corner));break;case 2:grip.SetBounds(w-e,corner,e,Math.Max(1,h-2*corner));break;
   case 4:grip.SetBounds(corner,0,Math.Max(1,w-2*corner),e);break;case 8:grip.SetBounds(corner,h-e,Math.Max(1,w-2*corner),e);break;
   case 5:grip.SetBounds(0,0,corner,corner);break;case 6:grip.SetBounds(w-corner,0,corner,corner);break;case 9:grip.SetBounds(0,h-corner,corner,corner);break;case 10:grip.SetBounds(w-corner,h-corner,corner,corner);break;
  }grip.BringToFront();}
 }
 void ResizeAt(Point point){
  int dx=point.X-resizeStart.X,dy=point.Y-resizeStart.Y;double px=((resizeDirection&1)!=0?-dx:(resizeDirection&2)!=0?dx:0)/(368*dpiScale),py=((resizeDirection&4)!=0?-dy:(resizeDirection&8)!=0?dy:0)/(368*dpiScale);
  double delta=Math.Abs(px)>=Math.Abs(py)?px:py;int desired=(int)Math.Round(resizeZoom+delta*100);ApplyZoom(desired,resizeDirection,resizeBase,false);
 }
 void ScaleChildBounds(Control parent,float ratio){
  foreach(Control c in parent.Controls.Cast<Control>().ToArray()){if(c is EdgeGrip)continue;var r=c.Bounds;
   if(c is Label||c is Button){var old=c.Font;c.Font=new Font(old.FontFamily,Math.Max(5,old.Size*ratio),old.Style,GraphicsUnit.Point);old.Dispose();}
   c.SetBounds((int)Math.Round(r.X*ratio),(int)Math.Round(r.Y*ratio),Math.Max(1,(int)Math.Round(r.Width*ratio)),Math.Max(1,(int)Math.Round(r.Height*ratio)));
   if(c.HasChildren)ScaleChildBounds(c,ratio);
  }
 }
 void ApplyZoom(int desired,int direction,Rectangle anchor,bool persist){
  var work=Screen.FromControl(this).WorkingArea;int max=(int)Math.Floor(100*Math.Min((work.Width-22)/(368*dpiScale),(work.Height-30)/(368*dpiScale)));desired=Math.Max(75,Math.Min(Math.Min(180,Math.Max(75,max)),desired));
  if(j.UiZoom==desired){if(persist)RememberPos();return;}
  float oldScale=scale;zooming=true;SuspendLayout();body.SuspendLayout();header.SuspendLayout();try{
   j.UiZoom=desired;scale=dpiScale*desired/100f;float ratio=scale/oldScale;
   ScaleChildBounds(this,ratio);foreach(var c in lowerY.Keys.ToArray())lowerY[c]=S((int)Math.Round(lowerY[c]/oldScale));
   body.Width=S(368);header.Width=S(368);header.Height=S(39);fullHeightPx=S(368);ClientSize=new Size(S(368),mini?S(39):S(368));
   Render();
   int x=(direction&1)!=0?anchor.Right-Width:anchor.Left,y=(direction&4)!=0?anchor.Bottom-Height:anchor.Top;
   Location=new Point(Math.Max(work.Left,Math.Min(x,work.Right-Width)),Math.Max(work.Top,Math.Min(y,work.Bottom-Height)));Round();PlaceResizeGrips();
  }finally{header.ResumeLayout(false);body.ResumeLayout(false);ResumeLayout(false);zooming=false;}
  ArrangePlan();Invalidate(true);if(persist)RememberPos();
 }
 void ResetWindowSize(){ApplyZoom(100,0,Bounds,true);}
 void PositionAtBottom(){var a=Screen.FromControl(this).WorkingArea;Location=new Point(a.Right-Width-S(14),a.Bottom-Height-S(16));RememberPos();}
 void Speak(){if(current==null)return;try{if(voice==null){voice=new SpeechSynthesizer();var en=voice.GetInstalledVoices().FirstOrDefault(v=>v.Enabled&&v.VoiceInfo.Culture.TwoLetterISOLanguageName=="en");if(en==null){voice.Dispose();voice=null;throw new Exception("Windows 没有安装英语语音包。");}voice.SelectVoice(en.VoiceInfo.Name);}voice.SpeakAsyncCancelAll();voice.SpeakAsync(current.Word);}catch(Exception e){Message(e.Message,"本地英语发音");}}
 List<Entry> Book(){if(cacheName!=j.Selected||cached==null){cacheName=j.Selected;try{cached=Catalog.Load(cacheName,j);}catch(Exception e){cached=j.Words.Where(x=>x.Book==cacheName).ToList();Message(e.Message,"无法加载词书");}}return cached;}
 void SelectBook(string b,bool choose=true){if(choose){EnterBook(b);return;}j.Selected=b;cached=null;cacheName=null;Persist();Next();}
 int GoalFor(Journal state,string book){var g=state.Goals.FirstOrDefault(t=>t.Book==book);return Math.Max(1,Math.Min(200,g==null?state.Goal:g.Value));} int Goal(){return GoalFor(j,j.Selected);}
 void SetGoal(int value){var g=j.Goals.FirstOrDefault(t=>t.Book==j.Selected);if(g==null){g=new BookGoal{Book=j.Selected};j.Goals.Add(g);}g.Value=Math.Max(1,Math.Min(200,value));Persist();Next();}
 // The book tile opens a dedicated library picker, not the settings menu.
 string qaBook,qaBookAction,qaBookMode,qaBookOutput;int qaBookGoal=10;bool qaBookConfirm;
 List<string> BookNames(){return Catalog.Files.Keys.Where(Catalog.Has).Concat(j.Words.Select(w=>w.Book)).Distinct().ToList();}
 void QAView(Form f,string filename){if(qaBookOutput==null)return;Application.DoEvents();using(var bmp=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(bmp,new Rectangle(Point.Empty,bmp.Size));bmp.Save(Path.Combine(qaBookOutput,filename));}}
 void ShowBooks(){
  bool was=modal;modal=true;UnGhost();if(choices!=null)choices.Close();string picked=null;
  try {using(var f=new Form{Text="词书",StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,TopMost=j.Pinned,ClientSize=new Size(S(400),S(558)),BackColor=paper,Font=F(9,FontStyle.Regular),AutoScaleMode=AutoScaleMode.None}){
   LabelAt(f,18,10,364,29,"我的词书",14,ink);
   LabelAt(f,18,39,364,22,"选择一本词书，继续学习或重新开始",9,subtle);
   var books=BookNames();var lst=new ListBox{DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=S(49),IntegralHeight=false,BorderStyle=BorderStyle.None,BackColor=paper,Font=F(10,FontStyle.Regular),SelectionMode=SelectionMode.One};
   Rect(lst,16,68,368,427);f.Controls.Add(lst);foreach(string name in books)lst.Items.Add(name);
   lst.DrawItem+=(a,e)=>{if(e.Index<0)return;string name=(string)lst.Items[e.Index];bool selected=(e.State&DrawItemState.Selected)!=0;var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    using(var bg=new SolidBrush(paper))g.FillRectangle(bg,e.Bounds);
    var rr=new RectangleF(e.Bounds.X+1,e.Bounds.Y+2,e.Bounds.Width-4,e.Bounds.Height-4);using(var path=MattePaint.Rounded(rr,S(10)))using(var fill=new SolidBrush(selected?Color.FromArgb(221,237,252):Color.FromArgb(248,248,248)))g.FillPath(fill,path);
    int learned=j.Words.Count(w=>w.Book==name&&w.Reviews>0);var o=orders.Books.FirstOrDefault(v=>v.Book==name);
    using(var font=F(10.5f,FontStyle.Regular))using(var status=F(8,FontStyle.Regular))using(var fmt=SmoothLabel.Format(false))using(var txt=new SolidBrush(ink))using(var dim=new SolidBrush(selected?blue:subtle)){
      fmt.LineAlignment=StringAlignment.Center;g.DrawString(name,font,txt,new RectangleF(rr.X+S(11),rr.Y+S(2),rr.Width-S(22),S(24)),fmt);
      string st=(name==j.Selected?"当前词书  ·  ":"")+"已学 "+learned+"  ·  "+ModeName(o);g.DrawString(st,status,dim,new RectangleF(rr.X+S(11),rr.Y+S(26),rr.Width-S(22),S(17)),fmt);
    }
   };
   if(books.Contains(j.Selected))lst.SelectedIndex=books.IndexOf(j.Selected);
   Action choose=()=>{if(lst.SelectedItem==null)return;picked=(string)lst.SelectedItem;f.DialogResult=DialogResult.OK;};
   var enter=ButtonAt(f,225,510,159,34,"进入词书",choose,blue,Color.White,10);
   var cancel=ButtonAt(f,16,510,102,34,"取消",()=>f.DialogResult=DialogResult.Cancel,shade,ink,9);
   lst.DoubleClick+=(a,e)=>choose();f.AcceptButton=enter;f.CancelButton=cancel;
   if(test&&qaBook!=null)f.Shown+=(a,e)=>f.BeginInvoke((Action)(()=>{lst.SelectedIndex=books.IndexOf(qaBook);QAView(f,"book-picker.png");enter.PerformClick();}));
   if(f.ShowDialog(this)!=DialogResult.OK)picked=null;
  }
  if(picked!=null)EnterBook(picked);
  }finally{modal=was;outside=DateTime.MinValue;restoreUntil=DateTime.UtcNow.AddMilliseconds(650);}
 }
 bool ConfirmBookReset(string name,int learned,int today){
  using(var f=new Form{Text="确认重新开始",FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,TopMost=j.Pinned,ClientSize=new Size(S(388),S(196)),BackColor=paper,AutoScaleMode=AutoScaleMode.None}){
   LabelAt(f,16,10,356,28,"重新开始这一本词书？",12,ink);
   var msg=LabelAt(f,16,46,356,91,name+" 的已学 "+learned+" 词和今日 "+today+" 词进度会清零，重新建立词序。\n其他词书、全局熟词不受影响；会先保留本机备份。",9,subtle);((SmoothLabel)msg).WrapText=true;
   var no=ButtonAt(f,16,148,146,34,"取消，保留进度",()=>f.DialogResult=DialogResult.Cancel,shade,ink,9);
   var yes=ButtonAt(f,210,148,162,34,"确认重新开始",()=>f.DialogResult=DialogResult.OK,Color.FromArgb(150,45,45),Color.White,9);
   f.CancelButton=no;f.AcceptButton=no;
   if(test&&qaBook!=null)f.Shown+=(a,e)=>f.BeginInvoke((Action)(()=>{QAView(f,"book-reset-confirm.png");if(qaBookConfirm)yes.PerformClick();else no.PerformClick();}));
   return f.ShowDialog(this)==DialogResult.OK;
  }
 }
 void EnterBook(string name){
  bool was=modal;modal=true;UnGhost();try{
   // Reading a different book is deliberately non-mutating until accepted.
   var target=name==j.Selected?Book():Catalog.Load(name,j);
   if(target.Count==0){Message("这本词书没有单词。","词书");return;}
   var old=orders.Books.FirstOrDefault(o=>o.Book==name);int learned=target.Count(w=>w.Reviews>0),today=target.Count(w=>w.Reviews>0&&w.First==Data.Today);bool hasHistory=old!=null||learned>0;
   string action=null,mode=null;int goal=GoalFor(j,name);
   using(var f=new Form{Text="进入词书",StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,TopMost=j.Pinned,ClientSize=new Size(S(408),S(284)),BackColor=paper,Font=F(9,FontStyle.Regular),AutoScaleMode=AutoScaleMode.None}){
    LabelAt(f,18,12,372,30,name,13,ink);
    LabelAt(f,18,44,372,25,"共 "+target.Count+" 词  ·  已学 "+learned+"  ·  今日 "+today,10,subtle);
    var explain=LabelAt(f,18,72,372,40,hasHistory?"继续上次：保留进度和原词序。重新开始：只重置本书。":"首次进入这本词书，设置每日数量和学习顺序。",9,subtle);((SmoothLabel)explain).WrapText=true;
    LabelAt(f,18,119,179,29,"每日新词数量",10,ink);
    var num=new NumericUpDown{Minimum=1,Maximum=200,Value=goal,Font=F(11,FontStyle.Regular),TextAlign=HorizontalAlignment.Center};Rect(num,222,119,168,29);f.Controls.Add(num);
    LabelAt(f,18,159,190,29,old==null?"学习顺序":"重新开始时采用",10,ink);
    var cmb=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Font=F(10,FontStyle.Regular)};cmb.Items.AddRange(new object[]{"请选择","顺序","乱序"});cmb.SelectedIndex=old==null?0:old.Mode=="shuffle"?2:1;Rect(cmb,222,159,168,29);f.Controls.Add(cmb);
    Action<string> commit=(kind)=>{bool re=kind=="restart";if((re||old==null)&&cmb.SelectedIndex==0){Message("请先选择顺序或乱序。","学习顺序");return;}action=kind;goal=(int)num.Value;mode=(kind=="continue"&&old!=null)?old.Mode:(cmb.SelectedIndex==2?"shuffle":"ordered");f.DialogResult=DialogResult.OK;};
    var keep=ButtonAt(f,18,207,179,39,"继续上次进度",()=>commit("continue"),blue,Color.White,10);keep.Enabled=hasHistory;
    var reset=ButtonAt(f,211,207,179,39,hasHistory?"重新开始":"开始学习",()=>commit("restart"),hasHistory?shade:blue,hasHistory?ink:Color.White,10);
    var cancel=ButtonAt(f,304,250,86,25,"取消",()=>f.DialogResult=DialogResult.Cancel,paper,subtle,9);f.CancelButton=cancel;
    if(test&&qaBook!=null)f.Shown+=(a,e)=>f.BeginInvoke((Action)(()=>{num.Value=qaBookGoal;if(qaBookMode!=null)cmb.SelectedIndex=qaBookMode=="shuffle"?2:1;QAView(f,"book-entry.png");if(qaBookAction=="cancel")cancel.PerformClick();else if(qaBookAction=="continue")keep.PerformClick();else reset.PerformClick();}));
    if(f.ShowDialog(this)!=DialogResult.OK)return;
   }
   bool restart=action=="restart";if(restart&&hasHistory&&!ConfirmBookReset(name,learned,today))return;
   ApplyBookChoice(name,target,old,goal,mode,restart);
  }catch(Exception e){Message("无法进入词书，原进度保留。\n"+e.Message,"词书");}finally{modal=was;outside=DateTime.MinValue;restoreUntil=DateTime.UtcNow.AddMilliseconds(600);}
 }
 void ApplyBookChoice(string name,List<Entry> target,StudySequence old,int goal,string mode,bool restart){
  // Candidate copies isolate failures. Relearning clears only rating/date fields in the chosen book; it never deletes cards or familiar marks.
  var candidate=BookTransaction.Clone(j);candidate.Selected=name;var g=candidate.Goals.FirstOrDefault(x=>x.Book==name);if(g==null){g=new BookGoal{Book=name};candidate.Goals.Add(g);}g.Value=goal;
  if(restart)candidate.Batches.RemoveAll(x=>x.Book==name);if(restart)foreach(var w in candidate.Words.Where(w=>w.Book==name)){w.Hits=0;w.Due=0;w.Level=0;w.Reviews=0;w.LastRating=-1;w.Mistake=false;w.First="";w.Last="";}
  StudyOrders nextOrders=orders;
  if(restart||old==null){
   var words=target.Select(w=>w.Word).ToList();if(mode=="shuffle"){Shuffle(words);if(restart&&old!=null&&words.Count>1&&words.SequenceEqual(old.Words)){string x=words[0];words[0]=words[1];words[1]=x;}}
   nextOrders=BookTransaction.Clone(orders);nextOrders.Books.RemoveAll(o=>o.Book==name);nextOrders.Books.Add(new StudySequence{Book=name,Mode=mode,Words=words});
   BookTransaction.Save(candidate,nextOrders);
  }else Data.Save(candidate);
  j=candidate;orders=nextOrders;cached=null;cacheName=null;Next();
 }
 void GoalDialog(){modal=true;try{using(var f=new Form{Text="每日新词目标",FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,MinimizeBox=false,ClientSize=new Size(S(292),S(140)),BackColor=paper,Font=F(9,FontStyle.Regular),ShowInTaskbar=false}){
 var label=LabelAt(f,14,12,264,29,"当前词书："+j.Selected,10,ink,true);var num=new NumericUpDown{Minimum=1,Maximum=200,Value=Goal(),Font=F(12,FontStyle.Regular)};Rect(num,15,48,258,30);f.Controls.Add(num);
 var ok=ButtonAt(f,164,91,110,33,"保存目标",()=>{f.DialogResult=DialogResult.OK;},blue,Color.White);f.AcceptButton=ok;if(f.ShowDialog(this)==DialogResult.OK)SetGoal((int)num.Value);}}
 finally{modal=false;hovered=false;outside=DateTime.MinValue;}}
 void ShowDetails(){if(current==null)return;modal=true;try{using(var f=new Form{Text=current.Word+" · 完整词卡",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(S(480),S(390)),BackColor=paper,ShowInTaskbar=false,MinimizeBox=false}){
 var r=new RichTextBox{Dock=DockStyle.Fill,Font=new Font(TypeStyle.Latin,11,FontStyle.Regular),BorderStyle=BorderStyle.None,ReadOnly=true,BackColor=paper,ForeColor=ink,DetectUrls=false,Text=current.Word+"\r\n"+current.Meaning+"\r\n\r\n"+current.Example+"\r\n"+current.Gloss};foreach(System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(r.Text,@"[\u3400-\u9fff\u3000-\u303f\uff00-\uffef]+")){r.Select(m.Index,m.Length);using(var chinese=new Font(TypeStyle.Han,11,FontStyle.Regular))r.SelectionFont=chinese;}r.Select(0,0);f.Controls.Add(r);f.ShowDialog(this);}}
 finally{modal=false;hovered=false;outside=DateTime.MinValue;}}


 bool IsFamiliar(string w){string k=FamiliarStore.Key(w);return familiarKeys.Contains(k);}
 bool SaveFamiliar(FamiliarData newData){try{FamiliarStore.Save(newData);familiar=newData;familiarKeys=new HashSet<string>(newData.Words.Select(FamiliarStore.Key),StringComparer.OrdinalIgnoreCase);return true;}catch(Exception e){Message("熟词列表未能保存，原列表保留。\n"+e.Message,"页边词卡");return false;}}
 void ToggleFamiliar(Entry e){if(e==null)return;string k=FamiliarStore.Key(e.Word);if(k.Length==0)return;bool already=IsFamiliar(k);
 var f=new FamiliarData{Words=familiar.Words.Where(x=>FamiliarStore.Key(x)!=k).ToList()};if(!already)f.Words.Add(e.Word.Trim());
 if(!SaveFamiliar(f))return;Next();}
 void UndoFamiliar(IEnumerable<string> values){var keys=new HashSet<string>(values.Select(FamiliarStore.Key),StringComparer.OrdinalIgnoreCase);
 if(SaveFamiliar(new FamiliarData{Words=familiar.Words.Where(w=>!keys.Contains(FamiliarStore.Key(w))).ToList()}))Next();}
 List<PlanRowData> PlanRows(){
 var order=Order();var b=Book();var rows=new List<PlanRowData>();if(order==null)return rows;
 var dict=b.ToDictionary(x=>x.Word,StringComparer.OrdinalIgnoreCase);
 var completed=new HashSet<string>(b.Where(x=>x.Reviews>0&&x.First==Data.Today).Select(x=>x.Word),StringComparer.OrdinalIgnoreCase);
 int slots=Math.Max(0,Goal()-NewCount(b));
 var active=new HashSet<string>(batch.Queue.Take(slots),StringComparer.OrdinalIgnoreCase);slots-=active.Count;foreach(string word in order.Words){Entry e;if(!dict.TryGetValue(word,out e))continue;bool done=completed.Contains(e.Word),known=IsFamiliar(e.Word);
 if(done||e.Reviews==0&&!known&&(active.Contains(word)||slots>0)){rows.Add(new PlanRowData{Word=e,Completed=done,Familiar=known,Current=current==e});if(!done&&!active.Contains(word))slots--;}}
 return rows;
 }
 void BindWord(Control c){Point start=Point.Empty;bool moved=false;c.Cursor=Cursors.Hand;c.MouseDown+=(a,e)=>{if(e.Button!=MouseButtons.Left)return;drag=true;moved=false;start=c.PointToScreen(e.Location);startPos=Location;c.Capture=true;};
 c.MouseMove+=(a,e)=>{if(!drag)return;var p=c.PointToScreen(e.Location);int dx=p.X-start.X,dy=p.Y-start.Y;if(!moved&&Math.Abs(dx)+Math.Abs(dy)<S(5))return;moved=true;Location=new Point(startPos.X+dx,startPos.Y+dy);};
 c.MouseUp+=(a,e)=>{if(!drag)return;drag=false;c.Capture=false;if(moved)RememberPos();else TogglePlan();};}
 void TogglePlan(){if(planOpen){planOpen=false;if(plan!=null&&!plan.IsDisposed){plan.SetGhost(false);plan.Hide();}return;}planOpen=true;ShowPlan();}
 void ShowPlan(){if(!planOpen||!Visible||mini)return;if(plan==null||plan.IsDisposed)plan=new PlanPane(this,dpiScale,PlanRows,()=>planRevision,ToggleFamiliar,()=>{if(planOpen)TogglePlan();});
 plan.Reposition();plan.RefreshRows();plan.FocusCurrent();if(!plan.Visible)plan.Show(this);plan.SetGhost(ghosted);}
 void ArrangePlan(){if(planOpen&&plan!=null&&!plan.IsDisposed&&plan.Visible){plan.Reposition();plan.RefreshRows();}}
 bool InsideWindows(Point p){return RectangleToScreen(ClientRectangle).Contains(p)||(planOpen&&plan!=null&&!plan.IsDisposed&&plan.Visible&&plan.Bounds.Contains(p));}
 void ManageFamiliar(string qaWord=null){
 modal=true;UnGhost();try{using(var f=new Form{Text="全局熟词管理",FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,TopMost=j.Pinned,ClientSize=new Size(S(350),S(415)),BackColor=paper,Font=F(10,FontStyle.Regular)}){
 LabelAt(f,16,11,319,28,"全局熟词 · "+familiar.Words.Count,12,ink,true);
 var search=new TextBox{Font=F(10,FontStyle.Regular)};Rect(search,16,46,318,28);f.Controls.Add(search);
 var list=new ListBox{SelectionMode=SelectionMode.MultiExtended,Font=new Font(TypeStyle.Latin,11),IntegralHeight=false};Rect(list,16,82,318,272);f.Controls.Add(list);
 Action load=()=>{string key=FamiliarStore.Key(search.Text);list.BeginUpdate();list.Items.Clear();foreach(var w in familiar.Words.OrderBy(x=>x,StringComparer.OrdinalIgnoreCase))if(FamiliarStore.Key(w).Contains(key))list.Items.Add(w);list.EndUpdate();};
 search.TextChanged+=(a,e)=>load();load();
 var undo=ButtonAt(f,16,363,151,35,"撤销选中词标熟",()=>{var selected=list.SelectedItems.Cast<string>().ToArray();if(selected.Length==0)return;UndoFamiliar(selected);load();},blue,Color.White,9);
 ButtonAt(f,230,363,104,35,"关闭",()=>f.Close(),shade,ink,9);if(qaWord!=null)f.Shown+=(a,e)=>f.BeginInvoke((Action)(()=>{for(int i=0;i<list.Items.Count;i++)if(FamiliarStore.Key((string)list.Items[i])==FamiliarStore.Key(qaWord))list.SetSelected(i,true);undo.PerformClick();f.Close();}));f.ShowDialog(this);
 }}finally{modal=false;outside=DateTime.MinValue;restoreUntil=DateTime.UtcNow.AddMilliseconds(600);}
 }

 StudySequence Order(){return orders.Books.FirstOrDefault(o=>o.Book==j.Selected);}
 string ModeName(StudySequence o){return o==null?"未选择":o.Mode=="shuffle"?"乱序":"顺序";}
 void Shuffle(List<string> w){for(int i=w.Count-1;i>0;i--){int k=rng.Next(i+1);string s=w[i];w[i]=w[k];w[k]=s;}}
 bool SaveOrder(StudySequence candidate){var saved=new StudyOrders{Books=orders.Books.Where(x=>x.Book!=candidate.Book).Concat(new[]{candidate}).ToList()};
 try{OrderStore.Save(saved);orders=saved;return true;}catch(Exception e){Message("学习顺序未能保存。原顺序不变。\n"+e.Message,"页边词卡");return false;}}
 StudySequence SyncOrder(List<Entry> b){var old=Order();if(old==null)return null;
 var seen=new HashSet<string>(old.Words,StringComparer.OrdinalIgnoreCase);var added=b.Where(x=>!seen.Contains(x.Word)).Select(x=>x.Word).ToList();
 if(added.Count==0)return old;if(old.Mode=="shuffle")Shuffle(added);var candidate=new StudySequence{Book=j.Selected,Mode=old.Mode,Words=old.Words.Concat(added).ToList()};return SaveOrder(candidate)?candidate:old;}
 bool SetOrderMode(string mode,bool confirmed=false){if(mode!="ordered"&&mode!="shuffle")return false;var old=Order();if(old!=null&&old.Mode==mode){Next();return true;}
 var b=Book();if(b.Count==0)return false;var map=b.ToDictionary(x=>x.Word,StringComparer.OrdinalIgnoreCase);List<string> result;
 if(old==null){result=b.Select(x=>x.Word).ToList();if(mode=="shuffle")Shuffle(result);}
 else{
  if(!confirmed){modal=true;try{if(MessageBox.Show(this,"只重新排列尚未学习的单词。已学单词、今日目标和历史记录都保留，不会重新学习。\n确定切换到"+(mode=="shuffle"?"乱序":"顺序")+"吗？","切换学习顺序",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return false;}finally{modal=false;outside=DateTime.MinValue;}}
  var done=old.Words.Where(w=>map.ContainsKey(w)&&map[w].Reviews>0).ToList();
  var found=new HashSet<string>(done,StringComparer.OrdinalIgnoreCase);done.AddRange(b.Where(x=>x.Reviews>0&&!found.Contains(x.Word)).Select(x=>x.Word));
  var remaining=b.Where(x=>x.Reviews==0).Select(x=>x.Word).ToList();if(mode=="shuffle")Shuffle(remaining);result=done.Concat(remaining).ToList();
 }
 var s=new StudySequence{Book=j.Selected,Mode=mode,Words=result};
 if(!SaveOrder(s))return false;Next();return true;
 }
 void ChooseOrder(string qaMode=null,string qaOutput=null){if(Order()!=null||Book().Count==0)return;modal=true;UnGhost();
 try{using(var f=new Form{Text="选择学习顺序",FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,MinimizeBox=false,ClientSize=new Size(S(324),S(192)),BackColor=paper,Font=F(9,FontStyle.Regular),TopMost=j.Pinned,ShowInTaskbar=false}){
 LabelAt(f,16,10,292,24,"选择本书学习顺序",12,ink,true);
 LabelAt(f,16,38,292,24,j.Selected+" · "+Book().Count+" 词",9,subtle);
 LabelAt(f,16,64,292,35,"顺序按词表原序；乱序只洗牌一次。\n调整每日目标或重开不会改变顺序。",9,subtle);
 string mode=null;var a=ButtonAt(f,16,105,138,45,"顺序",()=>{mode="ordered";f.DialogResult=DialogResult.OK;},blue,Color.White,11);
 var z=ButtonAt(f,170,105,138,45,"乱序",()=>{mode="shuffle";f.DialogResult=DialogResult.OK;},shade,ink,11);
 ButtonAt(f,220,155,88,27,"稍后",()=>{f.DialogResult=DialogResult.Cancel;},paper,subtle,9);
 if(qaMode!=null)f.Shown+=(x,y)=>f.BeginInvoke((Action)(()=>{Application.DoEvents();if(qaOutput!=null)using(var bmp=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(bmp,new Rectangle(0,0,f.Width,f.Height));bmp.Save(Path.Combine(qaOutput,"order-choice.png"));}if(qaMode=="ordered")a.PerformClick();else z.PerformClick();}));
 if(f.ShowDialog(this)==DialogResult.OK&&mode!=null)SetOrderMode(mode);
 }}finally{modal=false;outside=DateTime.MinValue;restoreUntil=DateTime.UtcNow.AddMilliseconds(700);}
 }

 int NewCount(List<Entry>b){return b.Count(x=>x.First==Data.Today);}
 Batch batch;bool waiting;
 void Next(){
 var b=Book();var sequence=SyncOrder(b);current=null;waiting=false;
 batch=j.Batches.FirstOrDefault(x=>x.Book==j.Selected);
 if(batch==null){batch=new Batch{Book=j.Selected};j.Batches.Add(batch);}
 if(sequence!=null&&NewCount(b)<Goal()){
 var lookup=b.ToDictionary(w=>w.Word,StringComparer.OrdinalIgnoreCase);
 batch.Queue.RemoveAll(k=>!lookup.ContainsKey(k)||lookup[k].Reviews>0||IsFamiliar(k));
 int slots=Goal()-NewCount(b);
 if(batch.Queue.Count==0||batch.Last==""){batch.Last="";
   batch.Queue=sequence.Words.Where(k=>lookup.ContainsKey(k)&&lookup[k].Reviews==0&&!IsFamiliar(k)).Take(Math.Min(10,slots)).ToList();
 }
 if(batch.Queue.Count>0){
   if(batch.Queue[0]==batch.Last&&batch.Queue.Count>1){batch.Queue.RemoveAt(0);batch.Queue.Add(batch.Last);}
   waiting=batch.Queue[0]==batch.Last&&batch.Ready>Data.Now;
   if(!waiting)current=lookup[batch.Queue[0]];
 }
 }
 reveal=false;planRevision++;Render();}
 bool ChineseCue {get{return current!=null&&!reveal&&(current.Hits==2||(j.Reverse&&current.Hits==0));}}
 void Grade(int g){
 if(current==null||reveal||current.Reviews>0)return;
 if(!j.Words.Contains(current))j.Words.Add(current);
 Data.Score(current,g,Data.Now,Data.Today);
 batch.Queue.Remove(current.Word);
 if(current.Reviews==0)batch.Queue.Add(current.Word);
 batch.Last=current.Word;batch.Ready=Data.Now+TimeSpan.FromSeconds(10).Ticks;
 Persist();reveal=true;planRevision++;Render();
 }

 void SetFace(Control c,string family,float size,FontStyle style=FontStyle.Regular){size*=j.UiZoom/100f;if(c.Font.Name==family&&Math.Abs(c.Font.Size-size)<.01&&c.Font.Style==style)return;var old=c.Font;c.Font=new Font(family,size,style,GraphicsUnit.Point);old.Dispose();}
 void LayoutContent(){
 using(var g=Graphics.FromHwnd(Handle)){
  int width=S(320),answerBase=S(24),exampleBase=S(40);
  int extraCue=ChineseCue?Math.Max(0,SmoothLabel.NeededHeight(prompt.Text,prompt.Font,prompt.Width,g)-S(39)):0;
  prompt.Height=S(39)+extraCue;answer.Top=S(49)+extraCue;
  int ah=Math.Min(S(92),Math.Max(answerBase,SmoothLabel.NeededHeight(answer.Text,answer.Font,width,g)));
  answer.Height=ah;int extraAnswer=extraCue+ah-answerBase,space=String.IsNullOrEmpty(example.Text)||String.IsNullOrEmpty(exampleZh.Text)?0:S(4);
  int en=SmoothLabel.NeededHeight(example.Text,example.Font,width,g),zh=SmoothLabel.NeededHeight(exampleZh.Text,exampleZh.Font,width,g);
  int total=en+space+zh;var work=Screen.FromControl(this).WorkingArea;
  int maxView=Math.Max(exampleBase,Math.Min(S(232),work.Height-S(368)+exampleBase-extraAnswer-S(24)));
  bool scroll=total>maxView;int labelWidth=width;
  if(scroll){labelWidth=Math.Max(S(160),width-SystemInformation.VerticalScrollBarWidth-S(2));en=SmoothLabel.NeededHeight(example.Text,example.Font,labelWidth,g);zh=SmoothLabel.NeededHeight(exampleZh.Text,exampleZh.Font,labelWidth,g);total=en+space+zh;}
  int viewHeight=Math.Min(maxView,Math.Max(exampleBase,total));
  exampleViewport.SuspendLayout();exampleViewport.AutoScroll=false;exampleViewport.AutoScrollPosition=Point.Empty;exampleViewport.SetBounds(S(24),S(76)+extraAnswer,width,viewHeight);
  example.Visible=en>0;example.SetBounds(0,0,labelWidth,en);exampleZh.Visible=zh>0;exampleZh.SetBounds(0,en+space,labelWidth,zh);
  exampleViewport.AutoScroll=scroll;exampleViewport.AutoScrollMinSize=scroll?new Size(0,total):Size.Empty;exampleViewport.ResumeLayout(true);
  int extra=extraAnswer+viewHeight-exampleBase;fullHeightPx=S(368)+extra;
  foreach(var item in lowerY)item.Key.Top=item.Value+extra;body.Height=fullHeightPx;
  if(!mini&&Height!=fullHeightPx){int old=Height;bool anchor=Bottom>=work.Bottom-S(40);ClientSize=new Size(S(368),fullHeightPx);if(anchor)Top+=old-Height;Top=Math.Max(work.Top,Math.Min(Top,work.Bottom-Height));Left=Math.Max(work.Left,Math.Min(Left,work.Right-Width));}
 }
 }

 void Render(){
  bool redraw=IsHandleCreated&&Visible&&!mini;
  var oldBounds=Bounds;var oldView=exampleViewport.Bounds;var oldAnswer=answer.Bounds;
  body.SuspendLayout();
  try{RenderContent();}
  finally{
   body.ResumeLayout(true);
   // A moved child window can inherit pixels from the previous layout.
   if(redraw&&(oldBounds!=Bounds||oldView!=exampleViewport.Bounds||oldAnswer!=answer.Bounds)){
    Invalidate(true);
    Update();
   }
  }
 }
 void RenderContent(){
 var b=Book();var order=Order();int n=NewCount(b),learned=b.Count(x=>x.Reviews>0);bar.Fraction=(float)n/Goal();bar.Invalidate();
 title.Text=mini&&current!=null?(ChineseCue?current.Meaning:current.Word):"";tip.SetToolTip(title,"拖动可以移动词卡");
 meta.Text="";
 bottom.Text="今日 "+n+"/"+Goal()+(current==null?"":"   ·   记住 "+current.Hits+"/3");tip.SetToolTip(bottom,"词书共 "+b.Count+" 词，已学 "+learned+"，"+ModeName(order));double percent=b.Count==0?0:100.0*learned/b.Count;targetLabel.Text="已学 "+learned+" / "+b.Count+"  ·  未学 "+(b.Count-learned)+"  ·  "+percent.ToString("0.##")+"%";bookProgress.Set(learned,b.Count);string progressTip="本书学习进度 · "+learned+" 已学，"+(b.Count-learned)+" 未学（其中 "+b.Count(w=>w.Reviews==0&&IsFamiliar(w.Word))+" 已全局标熟、会跳过）";tip.SetToolTip(bookProgress,progressTip);tip.SetToolTip(targetLabel,progressTip);
 bool remaining=b.Any(w=>w.Reviews==0&&!IsFamiliar(w.Word));familiarButton.Enabled=current!=null;prompt.Text=waiting?"稍后再想一想":current==null?(order==null?"选择学习顺序":!remaining?"本书完成":"今日完成"):(ChineseCue?current.Meaning:current.Word);
 bool chineseTitle=TypeStyle.HasHan(prompt.Text);SetFace(prompt,chineseTitle?TypeStyle.Han:TypeStyle.Emphasis,ChineseCue&&prompt.Text.Length>9?12f:chineseTitle?18f:20.5f,FontStyle.Regular);
 tip.SetToolTip(prompt,prompt.Text+"\n点击查看今日计划；拖动移动。");
 answer.Text=current==null?"":reveal?current.Meaning:ChineseCue?"回想英文，直接按 1 / 2 / 3":"回想释义，直接按 1 / 2 / 3";
 SetFace(answer,TypeStyle.HasHan(answer.Text)?TypeStyle.Han:TypeStyle.Latin,9.8f,FontStyle.Regular);
 exampleZh.Text="";
 if(waiting)example.Text="本组还剩一个词，休息 "+Math.Max(1,(int)Math.Ceiling((batch.Ready-Data.Now)/1e7))+" 秒后再回忆。";else if(current==null)example.Text=order==null?"选择顺序或固定乱序，之后从原进度继续。":!remaining?"本书未学词已完成或标熟，可切换词书。":"达到每日目标，明天继续。提高目标可继续学习。";
 else if(!reveal)example.Text=current.Hits==1?current.Example:"";
 else{example.Text=current.Example;exampleZh.Text=current.Gloss.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()??"";}
 ((SmoothLabel)example).Highlight=current!=null&&(reveal||current.Hits==1)?current.Word:"";example.Invalidate();
  SetFace(example,TypeStyle.HasHan(example.Text)?TypeStyle.Han:TypeStyle.Latin,9.5f,FontStyle.Regular);SetFace(exampleZh,TypeStyle.Han,9.3f,FontStyle.Regular);
 LayoutContent();
 tip.SetToolTip(answer,answer.Text);tip.SetToolTip(example,example.Text);tip.SetToolTip(exampleZh,exampleZh.Text);sound.Enabled=current!=null&&!ChineseCue;details.Enabled=current!=null&&reveal;

 show.Enabled=current!=null||(order==null&&b.Count>0);show.Text=order==null?"选顺序":"详情";((QuickTile)show).Selected=order==null&&show.Enabled;((QuickTile)show).Invalidate();
 again.Enabled=hard.Enabled=current!=null&&!reveal;good.Enabled=current!=null;good.Text=reveal?"下一词":"记住 · 3";((QuickTile)good).Symbol=reveal?"next":"good";tip.SetToolTip(good,reveal?"空格或回车继续":"按 3 记住");((QuickTile)good).Selected=current!=null&&reveal;again.Invalidate();hard.Invalidate();good.Invalidate();if(planOpen&&plan!=null&&!plan.IsDisposed&&plan.Visible){plan.Reposition();plan.RefreshRows();}
 }

 ToolStripMenuItem Item(ToolStripItemCollection c,string t,Action fn,bool check=false){var i=new ToolStripMenuItem(t);i.Checked=check;i.Click+=(a,e)=>fn();c.Add(i);return i;}
 void BuildMenu(){if(choices!=null)choices.Dispose();choices=new ContextMenuStrip{ShowCheckMargin=true,ShowImageMargin=false,Font=F(9,FontStyle.Regular)};var items=choices.Items;
 var orderMenu=new ToolStripMenuItem("学习顺序："+ModeName(Order()));items.Add(orderMenu);Item(orderMenu.DropDownItems,"顺序",()=>SetOrderMode("ordered"),Order()!=null&&Order().Mode=="ordered");Item(orderMenu.DropDownItems,"乱序",()=>SetOrderMode("shuffle"),Order()!=null&&Order().Mode=="shuffle");
 Item(items,"导入 CSV / TXT…",DoImport);
 var od=Path.Combine(Catalog.Root,"StudyRoute");if(Directory.Exists(od)&&Directory.GetFiles(od,"Oxford*官方原版.pdf").Length>0)Item(items,"牛津官方原版资料（文件夹）",()=>System.Diagnostics.Process.Start("explorer.exe",od));
 items.Add(new ToolStripSeparator());Item(items,"每日新词目标： "+Goal()+"（当前词书）",GoalDialog);
 Item(items,"离开透明 · 移回显示",ToggleGhostMode,j.AutoHide);
 Item(items,"全局熟词管理 ("+familiar.Words.Count+")",()=>ManageFamiliar());Item(items,"第一轮也看中文",()=>{j.Reverse=!j.Reverse;Persist();Render();},j.Reverse);
 Item(items,"窗口置顶",()=>{j.Pinned=!j.Pinned;TopMost=j.Pinned;ArrangePlan();Persist();},j.Pinned);
 Item(items,"恢复默认窗口大小（100%）",ResetWindowSize);Item(items,"恢复到右下角",PositionAtBottom);Item(items,"快捷键与帮助",()=>Message("直接按 1 忘了、2 模糊或 3 记住。作答后显示答案，空格或回车进入下一词。详情不计分。每组最多 10 词，第二次看例句，第三次看中文。记住三次才完成，忘了或模糊清零该词；V英语发音；Esc隐藏。\n通过词书磁贴选择书籍，设置每日数量，并选择继续上次或重新开始。继续保留词序；明确确认重新开始将重新建立本书词序。主卡进度条不可拖动，每日目标在词书入口或设置中修改。\n每天达到目标后停止新词；提高目标可以继续。已学词不会重新排入学习队列。点单词打开今日计划，点标熟将在所有词书跳过；设置的全局熟词管理可撤销。\n离开透明：鼠标离开卡片后原位透明，移回恢复，不记录鼠标；左键单击托盘图标收起或打开词卡。\n拖动单词或空白可移动，拖动边缘或角落可等比例缩放，设置可恢复默认大小；−为折叠。","页边词卡 · 帮助"));
 Item(items,"退出词卡",Close);}

 void DoImport(){modal=true;try{using(var dlg=new OpenFileDialog{Filter="词表 (*.csv;*.txt)|*.csv;*.txt",Title="导入 UTF-8 词表"}){
 if(dlg.ShowDialog(this)!=DialogResult.OK)return;if(new FileInfo(dlg.FileName).Length>10*1024*1024)throw new Exception("单次文件请小于 10 MB。");
 int skip,n;using(var f=File.OpenRead(dlg.FileName))n=Data.Import(f,Path.GetExtension(dlg.FileName).ToLowerInvariant(),j,out skip);
 if(n>0){Persist();EnterBook("我的词表");}Message("新增 "+n+" 词；跳过重复或格式不符 "+skip+" 行。","导入完成");}}
 catch(Exception ex){Message("未导入："+ex.Message,"导入词表");}finally{modal=false;hovered=false;outside=DateTime.MinValue;}}
 protected override bool ProcessCmdKey(ref Message m,Keys k){if(ghosted)return base.ProcessCmdKey(ref m,k);if(k==Keys.Escape){ToTray();return true;}if(k==Keys.Space||k==Keys.Enter){if(mini)SetMini(false);else if(reveal)Next();return true;}if(k==Keys.V){if(sound.Enabled)Speak();return true;}
 if(!mini&&(k==Keys.D1||k==Keys.NumPad1||k==Keys.D2||k==Keys.NumPad2||k==Keys.D3||k==Keys.NumPad3)){Grade(k==Keys.D1||k==Keys.NumPad1?0:k==Keys.D2||k==Keys.NumPad2?1:2);return true;}return base.ProcessCmdKey(ref m,k);}



 void CaptureNative(string path){
 Point saved=Location;if(test){var work=Screen.FromControl(this).WorkingArea;Location=new Point(work.Left+S(48),work.Top+S(48));Application.DoEvents();}Rectangle target=RectangleToScreen(ClientRectangle);int margin=S(10);Rectangle area=Rectangle.Inflate(target,margin,margin);
 if(!Screen.FromControl(this).Bounds.Contains(area))throw new Exception("Own screenshot region outside screen");
 using(var bg=new Form{FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,Bounds=area,BackColor=Color.FromArgb(60,66,75),ShowInTaskbar=false,TopMost=true}){
 bg.Show();TopMost=true;Activate();BringToFront();Invalidate(true);Refresh();Application.DoEvents();Thread.Sleep(350);Invalidate(true);Update();Application.DoEvents();
 Point corner1=new Point(area.Left+1,area.Top+1),corner2=new Point(area.Right-2,area.Bottom-2),center=new Point(target.Left+target.Width/2,target.Top+target.Height/2);
 IntPtr hit=WindowFromPoint(center);if(WindowFromPoint(corner1)!=bg.Handle||WindowFromPoint(corner2)!=bg.Handle||!(hit==Handle||IsChild(Handle,hit)))throw new Exception("Own test surfaces not guaranteed; no screenshot taken");
 using(var bmp=new Bitmap(area.Width,area.Height))using(var g=Graphics.FromImage(bmp)){g.CopyFromScreen(area.Location,Point.Empty,area.Size,CopyPixelOperation.SourceCopy);bmp.Save(path);}
 bg.Close();Location=saved;Application.DoEvents();
 }
 }


 void CapturePair(string path,bool jumpCurrent=false){
 var saved=Location;var work=Screen.FromControl(this).WorkingArea;Location=new Point(work.Left+S(400),work.Top+S(150));ArrangePlan();plan.RefreshRows(true);if(jumpCurrent)plan.FocusCurrent();else plan.ScrollTop();
 Rectangle area=Rectangle.Inflate(Rectangle.Union(Bounds,plan.Bounds),S(8),S(8));
 if(!work.Contains(area))throw new Exception("Own two-window capture region outside work area");
 using(var bg=new Form{FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,Bounds=area,BackColor=Color.FromArgb(60,66,75),ShowInTaskbar=false,TopMost=true}){
 bg.Show();TopMost=true;Activate();BringToFront();plan.TopMost=true;plan.BringToFront();Invalidate(true);plan.Invalidate(true);Application.DoEvents();Thread.Sleep(220);Application.DoEvents();
 Point c1=new Point(Left+Width/2,Top+Height/2),c2=new Point(plan.Left+plan.Width/2,plan.Top+plan.Height/2);IntPtr h1=WindowFromPoint(c1),h2=WindowFromPoint(c2);
 if(!(h1==Handle||IsChild(Handle,h1))||!(h2==plan.Handle||IsChild(plan.Handle,h2))||WindowFromPoint(new Point(area.Left+1,area.Top+1))!=bg.Handle||WindowFromPoint(new Point(area.Right-2,area.Bottom-2))!=bg.Handle)throw new Exception("Own two-window surfaces not guaranteed; no screenshot taken");
 using(var bmp=new Bitmap(area.Width,area.Height))using(var g=Graphics.FromImage(bmp)){g.CopyFromScreen(area.Location,Point.Empty,area.Size,CopyPixelOperation.SourceCopy);bmp.Save(path);}
 bg.Close();Location=saved;ArrangePlan();Application.DoEvents();}
 }

 public void CheckPlanPerf(string output){
 var lines=new List<string>();var sw=new System.Diagnostics.Stopwatch();
 Action<string,Action> time=(name,act)=>{sw.Restart();act();Application.DoEvents();sw.Stop();lines.Add(name+"="+sw.Elapsed.TotalMilliseconds.ToString("F3",System.Globalization.CultureInfo.InvariantCulture));File.WriteAllLines(Path.Combine(output,"perf.txt"),lines,Encoding.UTF8);};
 Show();Location=new Point(Screen.PrimaryScreen.WorkingArea.Left+S(430),Screen.PrimaryScreen.WorkingArea.Top+S(100));Application.DoEvents();
 SelectBook("开放通用 5000",false);SetOrderMode("ordered");SetGoal(200);
 foreach(var w in Book().Take(35)){w.Reviews=1;w.First=Data.Today;w.Last=Data.Today;if(!j.Words.Contains(w))j.Words.Add(w);}Persist();Next();
 time("cold_open",()=>TogglePlan());
 for(int i=0;i<3;i++){TogglePlan();Application.DoEvents();time("hot_open_"+i,()=>TogglePlan());}
 string word=current.Word;for(int i=0;i<4;i++)time("toggle_"+i,()=>plan.TestClickWord(word));
 for(int i=0;i<4;i++){plan.ScrollTop();Application.DoEvents();time("scroll_"+i,()=>plan.TestScroll());}
 for(int i=0;i<3;i++){var item=plan.Displayed.First(x=>!x.Completed&&!x.Current);time("mark_"+i,()=>plan.TestClickMark(item.Word.Word));}
 lines.Add("rows="+plan.Displayed.Count);lines.Add("learned="+NewCount(Book()));File.WriteAllLines(Path.Combine(output,"perf.txt"),lines,Encoding.UTF8);Close();
 }
 public void CheckUI(string output){
 var report=new List<string>();Action<bool,string> check=(v,t)=>{if(!v)throw new Exception("FAIL "+t);report.Add("PASS "+t);};
 Show();Application.DoEvents();check(TopMost&&Visible&&current==null&&Order()==null&&show.Text=="选顺序","first book needs explicit mode; no silent selection");
 check(Width==S(368)&&Height==S(368)&&!ShowInTaskbar,"compact matte panel");check(title.Text==""&&!header.Visible&&!meta.Visible,"no title or book-name row");check(!bottom.Text.Contains("复习")&&!bottom.Text.Contains("错词"),"bottom shows only new-word progress");
 ChooseOrder("ordered",output);check(Order()!=null&&Order().Mode=="ordered"&&current.Word=="glimpse","real first-selection dialog sets CSV order");check(OrderStore.Load().Books.Single(x=>x.Book==j.Selected).Words.SequenceEqual(Book().Select(x=>x.Word)),"complete initial order persisted independently");
 var first=current;var firstSequence=Order().Words.ToArray();var before=Location;var flags=BindingFlags.Instance|BindingFlags.NonPublic;Action<string,int,int> evt=(ev,x,y)=>typeof(Control).GetMethod(ev,flags).Invoke(body,new object[]{new MouseEventArgs(MouseButtons.Left,1,x,y,0)});evt("OnMouseDown",11,13);evt("OnMouseMove",21,20);evt("OnMouseUp",11,13);check(Left==before.X+10&&Top==before.Y+7,"drag word panel moves window");Location=new Point(Screen.PrimaryScreen.WorkingArea.Left+S(440),Screen.PrimaryScreen.WorkingArea.Top+S(110));Application.DoEvents();
 using(var bmp=new Bitmap(Width,Height)){DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));bmp.Save(Path.Combine(output,"learning-front.png"));}
 check(show.Text=="详情"&&again.Enabled&&hard.Enabled&&good.Enabled,"direct rating");again.PerformClick();Application.DoEvents();check(reveal&&current==first&&good.Text=="下一词"&&!hard.Enabled&&answer.Text==first.Meaning&&example.Text==first.Example,"reveal answer");using(var bmp=new Bitmap(Width,Height)){DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));bmp.Save(Path.Combine(output,"learning-answer.png"));}
 CaptureNative(Path.Combine(output,"panel-native-answer.png"));report.Add("PASS actual own-window composited screenshot");
 Grade(2);check(first.Hits==0,"ignore repeated rating");good.PerformClick();check(first.Reviews==0&&first.Hits==0&&first.LastRating==0&&current.Word==firstSequence[1],"forgot rotates without credit");
 SetGoal(10);check(current.Word==firstSequence[1],"resume after setting goal");
 SetGoal(27);check(current.Word==firstSequence[1]&&Order().Words.SequenceEqual(firstSequence),"changing daily target does not shuffle");check(Data.Load().Goals.Any(g=>g.Book=="日常与阅读"&&g.Value==27),"custom target persists");
 hard.PerformClick();good.PerformClick();check(current.Word==firstSequence[2],"fuzzy rating advances without repetition");
 string expected=current.Word;using(var clone=new Card(Data.Load(),null,true)){check(clone.Order().Words.SequenceEqual(firstSequence)&&clone.current.Word==expected&&clone.Goal()==27,"simulated restart reads order and continues same next word");}
 SelectBook("论文与实验",false);var old=Book().First();old.Reviews=4;old.First=DateTime.Now.AddDays(-5).ToString("yyyy-MM-dd");old.Last=old.First;old.Due=Data.Now-1000;old.Mistake=true;Persist();
 check(SetOrderMode("ordered"),"initialize book with legacy records");check(current!=old&&current.Word==Book()[1].Word&&old.Reviews==4&&old.Mistake,"legacy reviewed and due/mistake records preserved but never queued");
 SelectBook("日常与阅读",false);check(current.Word==expected&&Goal()==27&&Order().Words.SequenceEqual(firstSequence),"switch back resumes same sequence and target");
 SelectBook("开放通用 5000",false);check(Book().Count==5000&&Order()==null,"open general catalog awaits explicit mode");check(SetOrderMode("ordered"),"ordered general set");
 var byLevel=Order().Words;check(byLevel.Count==5000&&byLevel[0]=="library"&&byLevel[784]=="during"&&byLevel[785]=="cloud"&&byLevel[1824]=="hut"&&byLevel[3289]=="concern"&&byLevel[4489]=="accord","actual ordered general CSV A1 to C1 boundaries preserved");
 check(current.Word=="library"&&!j.Words.Any(w=>w.Book=="开放通用 5000"),"full sequence separate; no unstudied dictionary copied into journal");

 var savedEntry=current;var savedLocation=Location;Top=Screen.FromControl(this).WorkingArea.Bottom-Height;
 current=Book().First(w=>w.Word=="either");
 for(int cycle=0;cycle<4;cycle++){
 reveal=false;Render();Application.DoEvents();Thread.Sleep(35);
 reveal=true;Render();Application.DoEvents();Thread.Sleep(50);
 }
 var region=RectangleToScreen(ClientRectangle);
 foreach(var ctl in new Control[]{show,again,hard,good,exampleZh}){
 var h=WindowFromPoint(ctl.PointToScreen(new Point(2,2)));check(h==Handle||IsChild(Handle,h),"visible "+ctl.Text);
 }
 using(var shot=new Bitmap(region.Width,region.Height))using(var g=Graphics.FromImage(shot)){
 g.CopyFromScreen(region.Location,Point.Empty,region.Size,CopyPixelOperation.SourceCopy);
  shot.Save(Path.Combine(output,"either.png"));
 foreach(var button in new Control[]{sound,show,menu,again,hard,good}){
  var origin=PointToClient(button.PointToScreen(Point.Empty));
  int dark=0;
  for(int y=0;y<button.Height;y++)if(shot.GetPixel(origin.X,origin.Y+y).GetBrightness()<0.7f)dark++;
  check(dark==0,"clean tile edge "+button.Text);
 }
 }
 current=savedEntry;reveal=false;Render();Location=savedLocation; SelectBook("雅思词光 全部 7298",false);check(Book().Count==7298&&Order()==null,"new separate full book awaits mode");ChooseOrder("shuffle");var random=Order().Words.ToArray();check(random.Length==7298&&random.Distinct(StringComparer.OrdinalIgnoreCase).Count()==7298&&!random.SequenceEqual(Book().Select(x=>x.Word)),"shuffle once stores actual full distinct permutation");

 var beforeFont=current;
 current=Book().First(w=>String.Equals(w.Word,"worm",StringComparison.OrdinalIgnoreCase));reveal=true;Render();Invalidate(true);Refresh();Application.DoEvents();
 var worm=current;string wormZh=worm.Gloss.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()??"";
 check(example.Text==worm.Example&&exampleZh.Text==wormZh&&exampleZh.Visible,"actual worm example and Chinese translation are separate, exact source strings");
 check(example.Height>0&&exampleZh.Height>0&&exampleZh.Top>=example.Bottom,"worm full bilingual lines have separate vertical space");
 check(!exampleViewport.AutoScroll&&exampleZh.Bottom<=exampleViewport.ClientSize.Height&&((SmoothLabel)example).FullyVisible&&((SmoothLabel)exampleZh).FullyVisible,"worm both sentences entirely visible in expanded main card");
 check(prompt.Font.Name==TypeStyle.Emphasis&&prompt.Font.Style==FontStyle.Regular&&answer.Font.Name==TypeStyle.Han&&example.Font.Name==TypeStyle.Latin&&exampleZh.Font.Name==TypeStyle.Han,"installed semibold / YaHei UI / Segoe Variable Text actual font families");
 CaptureNative(Path.Combine(output,"worm-native.png"));report.Add("PASS worm composited own-window screenshot, height="+Height);
 var longest=Book().OrderByDescending(w=>w.Word.Length).First();current=longest;reveal=false;Render();Refresh();Application.DoEvents();check(((SmoothLabel)prompt).FullyVisible,"longest actual headword fits via measured font size");
 var longExample=Book().OrderByDescending(w=>w.Example.Length+(w.Gloss.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()??"").Length).First();
 current=longExample;reveal=true;Render();Refresh();Application.DoEvents();check(example.Text==longExample.Example&&exampleZh.Text==(longExample.Gloss.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()??""),"longest source bilingual source content preserved");
 check(exampleViewport.AutoScroll||exampleZh.Bottom<=exampleViewport.ClientSize.Height,"long source full via fitted viewport or scroll");
 var huge=new Entry{Word="extended example",Meaning="扩展示例",Example=String.Join(" ",Enumerable.Repeat("This sentence demonstrates that the complete text wraps naturally within the reading area.",30)),Gloss=String.Join("",Enumerable.Repeat("这一句用于检验超长中文内容在同一个词卡内保持可滚动查看。",35))};
 current=huge;reveal=true;Render();Refresh();Application.DoEvents();check(exampleViewport.AutoScroll&&exampleViewport.VerticalScroll.Visible&&exampleZh.Text==huge.Gloss,"very long bilingual sentence uses native scroll without truncating content");exampleViewport.Wheel(-120*100);check(exampleViewport.AutoScrollPosition.Y<0,"scroll exposes remaining example content");
 check(Screen.FromControl(this).WorkingArea.Contains(Bounds),"expanded card stays in working area");
 current=beforeFont;reveal=false;Render();

 var randFirst=current;again.PerformClick();good.PerformClick();check(current.Word==random[1]&&randFirst.Reviews==0,"shuffle forgot resets and advances");SetGoal(50);check(current.Word==random[1]&&Order().Words.SequenceEqual(random),"random sequence remains stable after daily target change");
 SelectBook("雅思词光 进阶 3735",false);check(Book().Count==3735&&Order()==null,"advanced separate book lazy loaded");SetOrderMode("ordered");
 SelectBook("雅思词光 全部 7298",false);check(Order().Words.SequenceEqual(random)&&current.Word==random[1]&&Goal()==50,"switch back keeps exact stored shuffle and same position");
 using(var clone=new Card(Data.Load(),null,true)){check(clone.Order().Words.SequenceEqual(random)&&clone.current.Word==random[1],"restart restores saved shuffled ordering");}
 SetOrderMode("shuffle",true);check(Order().Words.SequenceEqual(random),"reselect same mode never reshuffles");
 check(SetOrderMode("ordered",true),"explicit mode switch accepted");check(Order().Words.SequenceEqual(Book().Select(x=>x.Word))&&randFirst.Reviews==0,"unlearned remain ordered");
 check(j.Words.Count(w=>w.Book=="雅思词光 全部 7298")==1,"journal stores one studied card not complete sequence");check(new FileInfo(OrderStore.PathName).Length>new FileInfo(Data.FilePath).Length,"separate sequence file is persisted");
 BuildMenu();check(choices.Items.Cast<ToolStripItem>().All(x=>!x.Text.Contains("复习")&&!x.Text.Contains("错词")),"settings no due review or mistake deck");
 SelectBook("日常与阅读",false);j.Reverse=true;Render();check(prompt.Text==current.Meaning&&!sound.Enabled,"reverse recall still works");j.Reverse=false;Next();
 SetMini(true);check(!body.Visible&&Height<=S(40),"folded strip");SetMini(false);
 Restore();check(!body.Controls.Cast<Control>().Any(c=>c.Visible&&(c.Text.Contains("离开透明")||c.Text=="透明 ✓")),"no surface transparency toggle");j.AutoHide=false;gear.PerformClick();Application.DoEvents();var opt=choices.Items.OfType<ToolStripMenuItem>().First(t=>t.Text.StartsWith("离开透明"));opt.PerformClick();choices.Close();check(j.AutoHide&&Data.Load().AutoHide,"gear toggle persists enabled");
 var now=DateTime.UtcNow.AddSeconds(2);Rectangle original=RectangleToScreen(ClientRectangle);Point inside=new Point(original.Left+original.Width/2,original.Top+original.Height/2);ObservePointer(true,now);ObservePointer(false,now.AddMilliseconds(30));ObservePointer(false,now.AddMilliseconds(240));Application.DoEvents();
 check(Visible&&ghosted&&Opacity==0&&RectangleToScreen(ClientRectangle)==original,"transparent in unchanged rectangle");check((GetWindowLong(Handle,GwlExStyle)&PassFlags)==PassFlags,"native transparent flags");
 var hit=WindowFromPoint(inside);check(hit!=Handle&&!IsChild(Handle,hit),"native hit test passes through transparent card");
 ObservePointer(true,now.AddMilliseconds(250));Application.DoEvents();check(Visible&&!ghosted&&Opacity==1&&RectangleToScreen(ClientRectangle)==original,"pointer returns: visible original rectangle");var hit2=WindowFromPoint(inside);check(hit2==Handle||IsChild(Handle,hit2),"native hit test clickable after restore");
 j.AutoHide=false;ToTray();check(!Visible,"manual tray hide");Restore();check(Visible,"manual restore");
 var eventMethod=typeof(NotifyIcon).GetMethod("OnMouseClick",BindingFlags.Instance|BindingFlags.NonPublic);
 Action<MouseButtons> trayClick=button=>eventMethod.Invoke(tray,new object[]{new MouseEventArgs(button,1,0,0,0)});
 var oldCard=current;var oldHits=current.Hits;var oldReveal=reveal;var oldBounds=Bounds;
 trayClick(MouseButtons.Right);check(Visible,"tray right click leaves card visible");
 trayClick(MouseButtons.Left);check(!Visible,"tray left click hides");
 trayClick(MouseButtons.Left);check(Visible&&Bounds==oldBounds&&current==oldCard&&current.Hits==oldHits&&reveal==oldReveal,"tray restores same card, progress, location");
 Ghost();trayClick(MouseButtons.Left);check(!ghosted&&Visible&&Opacity==1,"tray restores transparent card");
 SetMini(true);trayClick(MouseButtons.Left);check(!mini&&Visible,"tray expands folded card");
 TogglePlan();trayClick(MouseButtons.Left);check(!Visible&&planOpen&&!plan.Visible,"tray hides plan with card");
 trayClick(MouseButtons.Left);check(Visible&&plan.Visible&&planOpen,"tray restores plan with card");TogglePlan();
 int skip;using(var s=new MemoryStream(Encoding.UTF8.GetBytes("word,meaning,example\ntrial,试验,\"One, then two.\"\ntrial,重复,dup")))check(Data.Import(s,".csv",j,out skip)==1&&skip==1,"CSV import duplicate protection");
 SelectBook("我的词表",false);SetOrderMode("shuffle");var importSequence=Order().Words.ToArray();using(var s=new MemoryStream(Encoding.UTF8.GetBytes("resume\t继续\tResume tomorrow.")))check(Data.Import(s,".txt",j,out skip)==1,"TXT import");
 SelectBook("我的词表",false);check(Order().Words.Take(importSequence.Length).SequenceEqual(importSequence)&&Order().Words.Count==importSequence.Length+1,"import appended without altering existing sequence");
 try{using(var synth=new SpeechSynthesizer()){var en=synth.GetInstalledVoices().FirstOrDefault(v=>v.Enabled&&v.VoiceInfo.Culture.TwoLetterISOLanguageName=="en");if(en==null)report.Add("NOTE no English TTS installed");else{synth.SelectVoice(en.VoiceInfo.Name);using(var o=new MemoryStream()){synth.SetOutputToWaveStream(o);synth.Speak("glimpse");check(o.Length>128,"Windows English TTS wave");}}}}catch(Exception ex){report.Add("NOTE TTS "+ex.Message);}

 SelectBook("开放通用 5000",false);SetGoal(200);var basePlanOrder=Order().Words.ToArray();var mainFirst=current;int doneBefore=NewCount(Book());
 var methodFlags=BindingFlags.Instance|BindingFlags.NonPublic;typeof(Control).GetMethod("OnMouseDown",methodFlags).Invoke(prompt,new object[]{new MouseEventArgs(MouseButtons.Left,1,5,5,0)});typeof(Control).GetMethod("OnMouseUp",methodFlags).Invoke(prompt,new object[]{new MouseEventArgs(MouseButtons.Left,1,5,5,0)});
 Application.DoEvents();check(planOpen&&plan!=null&&plan.Visible&&plan.Left+plan.Width<=Left,"actual word click opens linked left plan");
 check(plan.Displayed.Count==200&&plan.Displayed[0].Word==mainFirst,"daily plan displays 200 fixed-order words and current marker");check(plan.TestScroll(),"long daily list scrolls to remaining words");plan.ScrollTop();
 plan.TestClickWord(mainFirst.Word);check(plan.IsExpanded(mainFirst.Word)&&plan.MeaningShown(mainFirst.Word)==PlanPane.FirstMeaning(mainFirst)&&!String.IsNullOrWhiteSpace(plan.IpaShown(mainFirst.Word))&&plan.IpaShown(mainFirst.Word)!="音标暂无资料","word expands first sense and source IPA");plan.TestClickWord(mainFirst.Word);check(!plan.IsExpanded(mainFirst.Word),"individual word collapses");plan.TestClickWord(mainFirst.Word);
 CapturePair(Path.Combine(output,"plan-native.png"));report.Add("PASS actual linked plan and main-window screenshot");
 var toMark=plan.Displayed[1].Word;plan.TestClickMark(toMark.Word);check(IsFamiliar(toMark.Word)&&plan.Displayed.Count==200&&!plan.Displayed.Any(x=>x.Word==toMark)&&NewCount(Book())==doneBefore&&Order().Words.SequenceEqual(basePlanOrder),"plan mark skips word and fills daily target without changing order or count");
 familiarButton.PerformClick();check(IsFamiliar(mainFirst.Word)&&current!=mainFirst&&NewCount(Book())==doneBefore&&Order().Words.SequenceEqual(basePlanOrder),"main mark button advances without counting or modifying fixed sequence");
 j.Words.AddRange(new[]{new Entry{Book="测试A",Word="Shared",Meaning="共享"},new Entry{Book="测试A",Word="variant",Meaning="变形"},new Entry{Book="测试B",Word=" shared ",Meaning="共享"},new Entry{Book="测试B",Word="shareds",Meaning="不同词形"}});
 SelectBook("测试A",false);SetOrderMode("ordered");check(current.Word=="Shared","isolated book baseline");familiarButton.PerformClick();check(IsFamiliar(" SHARED ")&&current.Word=="variant"&&NewCount(Book())==0,"global normalized mark without learning rating");
 SelectBook("测试B",false);SetOrderMode("ordered");check(current.Word=="shareds","other book skips same trimmed case-insensitive word, different form retained");check(PlanPane.Ipa(current)=="音标暂无资料","missing source IPA explicitly marked unavailable");
 using(var clone=new Card(Data.Load(),null,true)){check(clone.IsFamiliar("shared")&&clone.current.Word=="shareds","global familiar status survives loading stores on restart");}
 var bSequence=Order().Words.ToArray();ManageFamiliar("Shared");check(!IsFamiliar("shared")&&current.Word.Trim()=="shared"&&Order().Words.SequenceEqual(bSequence)&&NewCount(Book())==0,"actual familiar manager undo restores unlearned word in original fixed order");
 SelectBook("开放通用 5000",false);check(Order().Words.SequenceEqual(basePlanOrder)&&Goal()==200&&plan.Displayed.Count==200,"return book preserves order, target and plan");
 SetGoal(197);var prefix=plan.Displayed.Select(x=>x.Word.Word).ToArray();check(plan.Displayed.Count==197,"lowered goal trims only displayed plan tail");SetGoal(200);check(plan.Displayed.Count==200&&plan.Displayed.Take(197).Select(x=>x.Word.Word).SequenceEqual(prefix)&&Order().Words.SequenceEqual(basePlanOrder),"raising daily target extends stable plan prefix");
 j.AutoHide=true;var jointNow=DateTime.UtcNow.AddSeconds(3);var savedMain=Bounds;var savedPlan=plan.Bounds;Point pCenter=new Point(plan.Left+plan.Width/2,plan.Top+plan.Height/2);check(InsideWindows(pCenter),"pointer over left panel is inside joint heat zone");
 ObservePointer(true,jointNow);check(!ghosted&&!plan.IsGhost,"both windows remain visible while cursor in plan");ObservePointer(false,jointNow.AddMilliseconds(20));ObservePointer(false,jointNow.AddMilliseconds(240));Application.DoEvents();
 check(ghosted&&plan.IsGhost&&Opacity==0&&plan.Opacity==0&&Bounds==savedMain&&plan.Bounds==savedPlan,"leaving both makes both transparent at unchanged locations");IntPtr planHit=WindowFromPoint(pCenter);check(planHit!=plan.Handle&&!IsChild(plan.Handle,planHit),"left pane ghost passes native hit test through");ObservePointer(InsideWindows(pCenter),jointNow.AddMilliseconds(250));Application.DoEvents();check(!ghosted&&!plan.IsGhost&&plan.Opacity==1&&Bounds==savedMain&&plan.Bounds==savedPlan,"return to either original rectangle restores both");
 j.AutoHide=false;TogglePlan();check(!planOpen&&!plan.Visible&&Order().Words.SequenceEqual(basePlanOrder),"closing plan does not alter order");TogglePlan();check(planOpen&&plan.Displayed.Count==200,"reopening plan shows same pending words"); 
  foreach(var w in Book().Where(x=>x.Reviews==0&&!IsFamiliar(x.Word)).Take(35)){w.Reviews=1;w.First=Data.Today;w.Last=Data.Today;if(!j.Words.Contains(w))j.Words.Add(w);}Next();TogglePlan();TogglePlan();Application.DoEvents();
  check(plan.CurrentVisible()&&plan.CurrentTop()==current.Word&&plan.ScrollOffset>0,"opening precisely jumps to current word after 35 completed rows");
  string focusWord=current.Word;int anchorOffset=plan.ScrollOffset;plan.TestClickWord(focusWord);check(plan.IsExpanded(focusWord)&&plan.ScrollOffset==anchorOffset,"expanding current row preserves scroll anchor");
  TogglePlan();TogglePlan();check(plan.IsExpanded(focusWord)&&plan.CurrentVisible()&&plan.CurrentTop()==focusWord,"reopening preserves expanded row and current position");
  plan.TestClickWord(focusWord);check(!plan.IsExpanded(focusWord)&&plan.CurrentVisible(),"collapse without list reset");plan.TestClickWord(focusWord);CapturePair(Path.Combine(output,"plan-current-native.png"),true);
 foreach(string resource in new[]{"tray-light","tray-dark"}){using(var br=new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))){check(br.ReadUInt16()==0&&br.ReadUInt16()==1&&br.ReadUInt16()==6,"embedded "+resource+" contains six ICO sizes");}}
 using(var bmp=new Bitmap(168,72))using(var gg=Graphics.FromImage(bmp)){gg.Clear(Color.White);using(var dark=new SolidBrush(Color.FromArgb(42,42,42)))gg.FillRectangle(dark,84,0,84,72);using(var lightIcon=ReadTrayIcon(true))using(var darkIcon=ReadTrayIcon(false)){gg.DrawIcon(lightIcon,26,24);gg.DrawIcon(darkIcon,110,24);}foreach(bool light in new[]{true,false})using(var f=Assembly.GetExecutingAssembly().GetManifestResourceStream(light?"tray-light":"tray-dark"))using(var ic=new Icon(f,new Size(32,32)))gg.DrawIcon(ic,light?48:132,16);bmp.Save(Path.Combine(output,"tray-icon-preview.png"));}
 report.Add("PASS actual embedded light/dark transparent book icon preview rendered");
  if(planOpen)TogglePlan();
 check(bookProgress.Total==Book().Count&&bookProgress.Learned==Book().Count(w=>w.Reviews>0)&&targetLabel.Text.Contains("未学")&&!targetLabel.Text.Contains("每日")&&bookProgress.Cursor==Cursors.Default,"main shows read-only real per-book learned/unlearned progress");
 check(!body.Controls.Cast<Control>().Any(c=>c is QuickSlider),"main no adjustable daily slider");
 BuildMenu();check(!choices.Items.Cast<ToolStripItem>().Any(x=>x.Text=="选择词书")&&choices.Items.Cast<ToolStripItem>().Any(x=>x.Text.StartsWith("每日新词目标")),"settings separated from dedicated book picker and retains goal control");
 qaBookOutput=output;
 Action<string,string,string,int,bool> enterBook=(name,act,m,g,yes)=>{qaBook=name;qaBookAction=act;qaBookMode=m;qaBookGoal=g;qaBookConfirm=yes;menu.PerformClick();Application.DoEvents();qaBook=null;};
 var prior=Order().Words.ToArray();int studiedBefore=Book().Count(w=>w.Reviews>0);int todayBefore=NewCount(Book());string currentBefore=current.Word;string[] globalBefore=familiar.Words.ToArray();
 var otherSeq=orders.Books.Single(x=>x.Book=="日常与阅读").Words.ToArray();int otherLearned=j.Words.Count(x=>x.Book=="日常与阅读"&&x.Reviews>0);
 enterBook("开放通用 5000","continue",null,197,true);
 check(j.Selected=="开放通用 5000"&&Goal()==197&&current.Word==currentBefore&&Book().Count(w=>w.Reviews>0)==studiedBefore&&NewCount(Book())==todayBefore&&Order().Words.SequenceEqual(prior),"actual book tile continue preserves per-book sequence and learned/today state, updates goal");
 enterBook("开放通用 5000","restart","shuffle",120,false);
 check(Goal()==197&&Book().Count(w=>w.Reviews>0)==studiedBefore&&Order().Words.SequenceEqual(prior),"cancel reset confirmation preserves progress, order and target");
 enterBook("雅思核心 252","restart","ordered",45,true);
 check(j.Selected=="雅思核心 252"&&Goal()==45&&Order().Mode=="ordered"&&Order().Words.SequenceEqual(Book().Select(w=>w.Word))&&NewCount(Book())==0,"actual book picker starts uninitialized book with explicit mode and daily goal");
 enterBook("开放通用 5000","continue",null,198,true);
 check(j.Selected=="开放通用 5000"&&NewCount(Book())==todayBefore&&current.Word==currentBefore&&Order().Words.SequenceEqual(prior),"return via book picker continues previous position");
 enterBook("开放通用 5000","restart","shuffle",100,true);
 check(j.Selected=="开放通用 5000"&&Goal()==100&&Book().Count(w=>w.Reviews>0)==0&&NewCount(Book())==0&&Order().Mode=="shuffle"&&Order().Words.Count==5000&&!Order().Words.SequenceEqual(prior),"confirmed restart clears only selected book and makes fresh shuffled sequence");
 check(familiar.Words.SequenceEqual(globalBefore)&&orders.Books.Single(x=>x.Book=="日常与阅读").Words.SequenceEqual(otherSeq)&&j.Words.Count(x=>x.Book=="日常与阅读"&&x.Reviews>0)==otherLearned,"restart preserves global familiar and other-book sequence/progress");
 var shuffleBefore=Order().Words.ToArray();Grade(2);Next();check(NewCount(Book())==0&&batch.Queue.Count==10,"study after restarted shuffle");
 enterBook("开放通用 5000","restart","shuffle",80,true);
 check(Order().Mode=="shuffle"&&!Order().Words.SequenceEqual(shuffleBefore)&&NewCount(Book())==0&&Goal()==80,"restart when already shuffled actually makes a new permutation");
 check(!File.Exists(Path.Combine(Data.Home,"book-change.pending"))&&Directory.GetDirectories(Path.Combine(Data.Home,"book_history")).Length>=3,"restart retained local rollback backups and committed");
 using(var clone=new Card(Data.Load(),null,true)){check(clone.Order().Words.SequenceEqual(Order().Words)&&clone.Goal()==80&&NewCount(clone.Book())==0&&clone.familiar.Words.SequenceEqual(globalBefore),"restart/goal/order/familiar data persistent on reopen");}
 enterBook("我的词表","restart","ordered",20,true);check(j.Words.Count(x=>x.Book=="我的词表")==importSequence.Length+1&&Order().Mode=="ordered","restarting imported book keeps all cards");
 enterBook("开放通用 5000","continue",null,80,true);var keepOrder=Order().Words.ToArray();var initial=current;for(int i=0;i<10;i++){Grade(2);Next();}
 check(current==initial&&current.Hits==1&&example.Text==current.Example&&exampleZh.Text==""&&NewCount(Book())==0,"second pass example");
 Grade(1);Next();check(initial.Hits==0,"fuzzy resets");
 for(int i=0;i<9;i++){Grade(2);Next();}
 check(current==initial&&current.Hits==0,"reset survives rotation");
 Grade(2);Next();Grade(2);Next();Grade(2);Next();CaptureNative(Path.Combine(output,"book-progress-native.png"));
 check(bookProgress.Learned==2&&bookProgress.Total==5000&&Order().Words.SequenceEqual(keepOrder),"true incrementing book progress after restart"); 
  var resizeWord=current.Word;string[] resizeOrder=Order().Words.ToArray();var resizeGoal=Goal();var resizeLearned=NewCount(Book());int oldW=Width;var grip=resizeGrips.Single(g=>g.Direction==10);var reflection=BindingFlags.Instance|BindingFlags.NonPublic;
  typeof(Control).GetMethod("OnMouseDown",reflection).Invoke(grip,new object[]{new MouseEventArgs(MouseButtons.Left,1,3,3,0)});
  typeof(Control).GetMethod("OnMouseMove",reflection).Invoke(grip,new object[]{new MouseEventArgs(MouseButtons.Left,1,103,103,0)});
  typeof(Control).GetMethod("OnMouseUp",reflection).Invoke(grip,new object[]{new MouseEventArgs(MouseButtons.Left,1,3,3,0)});Application.DoEvents();
  check(j.UiZoom>100&&Width>oldW&&Data.Load().UiZoom==j.UiZoom,"actual corner grip enlarges card and persists size");
  check(Screen.FromControl(this).WorkingArea.Contains(Bounds)&&bookProgress.Right<=body.Width&&targetLabel.Right<=body.Width,"resized progress/card fits working area");
  current=Book().First(w=>w.Example.Length>120&&w.Gloss.Contains("\n"));reveal=true;Render();Application.DoEvents();check(exampleViewport.AutoScroll||exampleZh.Bottom<=exampleViewport.ClientSize.Height,"resized long bilingual example remains fully accessible");CaptureNative(Path.Combine(output,"resize-native.png"));Next();
  using(var clone=new Card(Data.Load(),null,true)){check(clone.j.UiZoom==j.UiZoom&&clone.Width==Width&&clone.Goal()==resizeGoal,"resized dimensions and learning settings persist on restart");}
  ApplyZoom(80,0,Bounds,true);Application.DoEvents();check(j.UiZoom==80&&Width<oldW&&bookProgress.Right<=body.Width,"smaller card stays fitted");
  BuildMenu();var resetSize=choices.Items.OfType<ToolStripMenuItem>().Single(x=>x.Text.StartsWith("恢复默认窗口大小"));resetSize.PerformClick();check(j.UiZoom==100&&Width==oldW&&Data.Load().UiZoom==100,"real settings restore default size");
  check(current.Word==resizeWord&&Order().Words.SequenceEqual(resizeOrder)&&Goal()==resizeGoal&&NewCount(Book())==resizeLearned,"resize and reset leave current word, fixed order and learning data unchanged");

 j.Words.AddRange(Enumerable.Range(1,12).Select(x=>new Entry{Book="分组验证",Word="test"+x,Example="We study test"+x+".",Meaning="测试"}));
 SelectBook("分组验证",false);SetGoal(12);SetOrderMode("ordered");
 for(int pass=0;pass<3;pass++)for(int k=1;k<=10;k++){
 if(current.Word!="test"+k||current.Hits!=pass)throw new Exception("group order");
 if(pass==1&&k==1){
 check(example.Text==current.Example&&((SmoothLabel)example).Highlight==current.Word&&SmoothLabel.FindWord("Public libraries","library").Success,"highlight and inflected form");
 using(var bmp=new Bitmap(Width,Height)){DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));bmp.Save(Path.Combine(output,"second.png"));}
 using(var clone=new Card(Data.Load(),null,true))check(clone.current.Word==current.Word&&clone.current.Hits==1,"resume with hits");
 }
 if(k==1&&pass==2){
 check(prompt.Text==current.Meaning&&!sound.Enabled&&example.Text==""&&!answer.Text.Contains(current.Word),"third cue Chinese only");
 using(var bmp=new Bitmap(Width,Height)){DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));bmp.Save(Path.Combine(output,"third.png"));}
 }
 var prev=current;var key=System.Windows.Forms.Message.Create(Handle,0x100,IntPtr.Zero,IntPtr.Zero);
 ProcessCmdKey(ref key,k==10&&pass==2?Keys.D1:Keys.D3);
 if(!reveal||current!=prev||prompt.Text!=prev.Word||answer.Text!=prev.Meaning||example.Text!=prev.Example)throw new Exception("feedback");
 ProcessCmdKey(ref key,k%2==0?Keys.Enter:Keys.Space);
 }
 check(waiting,"pause after last miss");batch.Ready=0;Next();check(current.Word=="test10"&&current.Hits==0&&NewCount(Book())==9,"forgot on third resets only one");
 for(int k=0;k<3;k++){Grade(2);Next();if(k<2){check(waiting&&current==null,"last word pause");batch.Ready=0;Next();}}
 check(current.Word=="test11"&&NewCount(Book())==10,"next group after ten");
 for(int k=0;k<6;k++){Grade(2);Next();}
 check(current==null&&!waiting&&NewCount(Book())==12,"short final batch");
 File.WriteAllLines(Path.Combine(output,"verification.txt"),report,Encoding.UTF8);Close();}
}

class Program {
 [STAThread]static int Main(string[] args){try{Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
 if(args.Length>=2&&(args[0]=="--verify"||args[0]=="--perf")){string folder=Path.GetFullPath(args[1]);Directory.CreateDirectory(folder);Data.Home=Path.Combine(folder,"test-data-"+Guid.NewGuid().ToString("N").Substring(0,6));if(args.Length==3)Catalog.Root=args[2];var j=new Journal();Data.Seed(j);using(var f=new Card(j,null,true)){if(args[0]=="--perf")f.CheckPlanPerf(folder);else f.CheckUI(folder);}return 0;}
 bool owner;using(var m=new Mutex(true,"Local\\WordMargin.Desktop.1",out owner))using(var ev=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\WordMargin.Show.1")){if(!owner){ev.Set();return 0;}BookTransaction.Recover();var j=Data.Load();Data.Seed(j);Application.Run(new Card(j,ev,false));}return 0;}
 catch(Exception ex){if(args.Length>=2&&(args[0]=="--verify"||args[0]=="--perf"))File.WriteAllText(Path.Combine(args[1],"verification-error.txt"),ex.ToString());else MessageBox.Show("未能打开词书。原有记录没有被覆盖。\n"+ex.Message,"页边词卡");return 1;}}
}






