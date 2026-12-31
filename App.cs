using System;
using System.IO;

using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
[assembly:System.Reflection.AssemblyVersion("1.1.0.0")]
[assembly:System.Reflection.AssemblyProduct("FlowCut")]
class App{
 Window w;
 T V<T>(string key){return (T)w.FindName(key);}
 Button B(string id){return V<Button>(id);}
 TextBlock T(string id){return V<TextBlock>(id);}
 Slider min,level;
 Canvas wave;
 Engine audio;
 string source,preview,dir;
 CancellationTokenSource job;
 MediaPlayer player;
 bool comparing,playing,closing;
 DispatcherTimer timer;
 System.Windows.Shapes.Line cursor;
 double position;
 void Status(string text){
  T("status").Text=text;T("status").ToolTip=text;
  var bar=V<ProgressBar>("bar");
  var m=Regex.Match(text,@"(\d+)%");
  bar.IsIndeterminate=job!=null&&!m.Success;
  bar.Value=m.Success?Math.Min(100,int.Parse(m.Groups[1].Value)):0;
 }
 void Controls(){
  bool idle=job==null,loaded=audio!=null,cut=loaded&&audio.Cuts>0;
  min.IsEnabled=level.IsEnabled=idle;
  B("original").IsEnabled=idle&&loaded;
  B("preview").IsEnabled=idle&&cut;
  B("save").IsEnabled=idle&&cut;
  B("pick").Content=!idle?"Cancelar":loaded?"Trocar MP3":"＋   Importar MP3";
  B("original").Content=playing&&!comparing?"Ⅱ   Pausar original":"▶   Original";
  B("preview").Content=playing&&comparing?"Ⅱ   Pausar prévia":"▶   Ouvir prévia";
 }
 static string Time(double t){
  return ((int)t/60).ToString("00")+":"+((int)t%60).ToString("00")+"."+((int)(t*10)%10);
 }
 void Adjust(){
  Stop();Delete(preview);preview=null;
  int ms=(int)Math.Round(min.Value)*100;
  T("minText").Text=(ms/1000.0).ToString("0.0")+" s";
  T("dbText").Text=((int)level.Value)+" dB";
  if(audio!=null){
   audio.Plan(level.Value,ms);
   T("duration").Text=Time(audio.Seconds)+"    →    ≈ "+Time(audio.Shorter);
   T("cuts").Text=audio.Cuts+" corte(s)   ·   −"+(audio.Seconds-audio.Shorter).ToString("0.00")+" s";
   Status(audio.Cuts>0?"Lilás indica os cortes. Ouça a prévia antes de salvar.":"Nenhuma pausa para cortar. Ajuste o limite ou a pausa mínima.");
  }else Status("Importe um MP3. O áudio é processado no seu computador.");
  Draw();Controls();
 }
 void Draw(){
  wave.Children.Clear();
  const int bars=98;
  var blue=new LinearGradientBrush(Color.FromRgb(182,250,255),Color.FromRgb(95,166,255),90);
  var purple=new SolidColorBrush(Color.FromRgb(202,170,255));
  var shade=new SolidColorBrush(Color.FromArgb(45,185,142,255));
  for(int i=0;i<bars;i++){
   double v=.13+.60*Math.Pow(Math.Sin(i*.217),2)*(.35+.65*Math.Abs(Math.Sin(i*1.37)));
   bool cut=false;
   if(audio!=null){
    int n=audio.Levels.Count,a=(int)(i*(long)n/bars),b=Math.Max(a+1,(int)((i+1)*(long)n/bars));
    float peak=-100;int count=0;
    for(int j=a;j<b;j++){peak=Math.Max(peak,audio.Levels[j]);if(audio.Removed[j])count++;}
    cut=count>0;v=Math.Max(.04,Math.Min(1,(peak+62)/57));
    if(cut){
     var bg=new System.Windows.Shapes.Rectangle{Fill=shade,Width=5,Height=80};
     Canvas.SetLeft(bg,i*5);Canvas.SetTop(bg,2);wave.Children.Add(bg);
    }
   }
   double half=v*37;
   var line=new System.Windows.Shapes.Line{X1=i*5+2.5,X2=i*5+2.5,Y1=42-half,Y2=42+half,StrokeThickness=3,Stroke=cut?(Brush)purple:blue,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Opacity=audio==null?.62:1};
   wave.Children.Add(line);
  }
  cursor=new System.Windows.Shapes.Line{Y1=1,Y2=83,Stroke=Brushes.White,StrokeThickness=2,Visibility=Visibility.Hidden};
  wave.Children.Add(cursor);
 }
 void Stop(){
  if(timer!=null)timer.Stop();
  if(player!=null){var p=player;player=null;p.Close();}
  if(cursor!=null)cursor.Visibility=Visibility.Hidden;
  playing=false;position=0;Controls();
 }
 void Tick(){
  if(player==null||!player.NaturalDuration.HasTimeSpan)return;
  double length=player.NaturalDuration.TimeSpan.TotalSeconds,t=player.Position.TotalSeconds;
  position=Math.Max(0,Math.Min(1,t/Math.Max(.001,length)));
  cursor.Visibility=Visibility.Visible;cursor.X1=cursor.X2=(comparing?audio.MapTime(position,true):position)*488+1;
  Status((comparing?"Prévia":"Original")+"   ·   "+Time(t)+" / "+Time(length)+"   ·   Clique na onda para avançar.");
 }
 void Play(bool edited){
  if(player!=null&&comparing==edited){
   if(playing){player.Pause();timer.Stop();}else{player.Play();timer.Start();}
   playing=!playing;Controls();return;
  }
  Stop();comparing=edited;
  var p=player=new MediaPlayer();
  p.MediaFailed+=(o,e)=>{if(p==player){Stop();Status("O Windows não conseguiu reproduzir o MP3.");}};
  p.MediaEnded+=(o,e)=>{if(p==player){Stop();Status("Reprodução concluída.");}};
  p.MediaOpened+=(o,e)=>{if(p==player){p.Play();timer.Start();}};
  p.Open(new Uri(edited?preview:audio.PathIn,UriKind.Absolute));playing=true;Controls();
 }
 void Delete(string path){try{if(path!=null&&File.Exists(path))File.Delete(path);}catch{}}
 void Begin(){
  Stop();job=new CancellationTokenSource();Controls();
 }
 void End(){
  job.Dispose();job=null;Controls();if(closing)w.Dispatcher.BeginInvoke(new Action(w.Close));
 }
 void Log(string msg){
  var current=job;
  w.Dispatcher.BeginInvoke(new Action(()=>{if(current!=null&&current==job&&!current.IsCancellationRequested)Status(msg);}));
 }
 void Error(Exception e){
  bool canceled=job.IsCancellationRequested;End();
  bool codec=e is DllNotFoundException||e is EntryPointNotFoundException||e is TypeInitializationException;
  string msg=codec?"Recursos de mídia do Windows indisponíveis. Em edições N, confira o Media Feature Pack.":e.Message+" (0x"+e.HResult.ToString("X8")+")";
  Status(canceled?"Operação cancelada.":"Falha · "+msg);
 }
 string Temp(){return Path.Combine(dir,Guid.NewGuid().ToString("N")+".mp3");}
 async void Load(string path){
  if(job!=null)return;
  if(!File.Exists(path)||!string.Equals(Path.GetExtension(path),".mp3",StringComparison.OrdinalIgnoreCase)){
   Status("Escolha um arquivo .mp3.");return;
  }
  Begin();Status("Preparando arquivo…");var token=job.Token;
  string copy=Temp();
  try{
   var next=await Task.Run(()=>{
    token.ThrowIfCancellationRequested();Log("Lendo o áudio…");
    using(var input=File.OpenRead(path))using(var output=new FileStream(copy,FileMode.CreateNew,FileAccess.Write)){
     var buf=new byte[131072];int n;while((n=input.Read(buf,0,buf.Length))>0){token.ThrowIfCancellationRequested();output.Write(buf,0,n);}
    }
    Log("Analisando as pausas…");var engine=new Engine(copy);
    engine.Analyze(token);
    return engine;
   });
   token.ThrowIfCancellationRequested();
   if(audio!=null)Delete(audio.PathIn);audio=next;source=path;T("name").Text=Path.GetFileName(path);T("name").ToolTip=path;
   End();Adjust();
  }catch(Exception e){Delete(copy);Error(e);}
 }
 async void Process(bool play){
  if(job!=null||audio==null||audio.Cuts==0)return;
  if(play&&preview!=null){Play(true);return;}
  Stop();
  string dest=null;
  if(!play){
   var dlg=new SaveFileDialog{Title="Salvar cópia sem silêncios",InitialDirectory=Path.GetDirectoryName(source),FileName=Path.GetFileNameWithoutExtension(source)+" - sem pausas.mp3",Filter="Áudio MP3|*.mp3",DefaultExt=".mp3",OverwritePrompt=false};
   if(dlg.ShowDialog(w)!=true)return;
   dest=dlg.FileName;
   if(File.Exists(dest)||!dest.EndsWith(".mp3",StringComparison.OrdinalIgnoreCase)){Status("Escolha um nome novo com extensão .mp3.");return;}
  }
  Begin();var token=job.Token;string result=preview??Temp();
  try{
   bool generate=preview==null;
   Status(generate?"Preparando a versão editada…":"Salvando a cópia…");
   await Task.Run(()=>{
    if(generate)audio.Render(result,x=>Log("Removendo pausas  ·  "+x+"%"),token);
    token.ThrowIfCancellationRequested();
    if(dest!=null){
     string tmp=Path.Combine(Path.GetDirectoryName(dest),"FlowCut-"+Guid.NewGuid().ToString("N")+".tmp");
     try{File.Copy(result,tmp,false);token.ThrowIfCancellationRequested();File.Move(tmp,dest);}finally{Delete(tmp);}
    }
   });
   preview=result;End();
   if(!closing){if(play)Play(true);else Status("MP3 salvo em "+dest);}
  }catch(Exception e){if(preview==null)Delete(result);if(job!=null)Error(e);else Status(e.Message);}
 }
 void Setup(){
  using(var s=typeof(App).Assembly.GetManifestResourceStream("Ui.xaml"))w=(Window)XamlReader.Load(s);
  using(var icon=typeof(App).Assembly.GetManifestResourceStream("FlowCut.ico")){
   var frames=new IconBitmapDecoder(icon,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames;
   w.Icon=frames[0];V<Image>("logo").Source=frames[0];
  }
  w.Width=Math.Min(w.Width,SystemParameters.WorkArea.Width);w.Height=Math.Min(w.Height,SystemParameters.WorkArea.Height);
  try{
   string path=(string)Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop","WallPaper","");
   if(!string.IsNullOrEmpty(path)&&Regex.IsMatch(path,@"^[a-zA-Z]:\\")&&File.Exists(path)){
    var bmp=new BitmapImage();bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.DecodePixelWidth=950;bmp.UriSource=new Uri(path);bmp.EndInit();V<Image>("wall").Source=bmp;
   }
  }catch{}
  var root=V<Grid>("root");var halo=V<FrameworkElement>("halo");
  root.MouseMove+=(o,e)=>{var pt=e.GetPosition(root);Canvas.SetLeft(halo,pt.X-110);Canvas.SetTop(halo,pt.Y-110);};
  root.MouseEnter+=(o,e)=>halo.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(1,TimeSpan.FromMilliseconds(135)));
  root.MouseLeave+=(o,e)=>halo.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,TimeSpan.FromMilliseconds(210)));
  V<Grid>("title").MouseLeftButtonDown+=(o,e)=>{if(e.LeftButton==MouseButtonState.Pressed)w.DragMove();};
  B("mini").Click+=(o,e)=>w.WindowState=WindowState.Minimized;B("quit").Click+=(o,e)=>w.Close();
  B("about").Click+=(o,e)=>{
   string license;
   using(var reader=new StreamReader(typeof(App).Assembly.GetManifestResourceStream("license")))license=reader.ReadToEnd();
   var text=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Background=Brushes.Transparent,Foreground=Brushes.White,BorderThickness=new Thickness(0),Margin=new Thickness(20),FontSize=14,
    Text="FlowCut 1.1  ·  @nicolasbastos027\n\nProcessamento local via Windows Media Foundation. O app não envia o áudio e não baixa componentes. O MP3 exportado usa estéreo, 44,1 kHz e taxa alvo de 192 kbps, sem capas nem etiquetas.\n\nNAudio 1.10.0 © Mark Heath 2020 e colaboradores.\nhttps://github.com/naudio/NAudio\n\n"+license};
   new Window{Owner=w,Title="Sobre o FlowCut",Content=text,Width=Math.Min(490,SystemParameters.WorkArea.Width),Height=Math.Min(480,SystemParameters.WorkArea.Height),Background=new SolidColorBrush(Color.FromRgb(22,42,70)),WindowStartupLocation=WindowStartupLocation.CenterOwner}.ShowDialog();
  };
  dir=Path.Combine(Path.GetTempPath(),"FlowCut-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
  min=V<Slider>("minimum");level=V<Slider>("level");wave=V<Canvas>("wave");
  min.ValueChanged+=(o,e)=>Adjust();level.ValueChanged+=(o,e)=>Adjust();
  timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(130)};timer.Tick+=(o,e)=>Tick();
  wave.MouseLeftButtonDown+=(o,e)=>{
   if(player!=null&&player.NaturalDuration.HasTimeSpan){
    double at=e.GetPosition(wave).X/wave.Width;player.Position=TimeSpan.FromSeconds(player.NaturalDuration.TimeSpan.TotalSeconds*(comparing?audio.MapTime(at,false):at));Tick();
   }
  };
  B("pick").Click+=(o,e)=>{
   if(job!=null){job.Cancel();Status("Cancelando…");return;}
   var dlg=new OpenFileDialog{Filter="Áudio MP3|*.mp3"};if(dlg.ShowDialog(w)==true)Load(dlg.FileName);
  };
  V<Border>("drop").Drop+=(o,e)=>{var files=e.Data.GetData(DataFormats.FileDrop) as string[];if(files!=null&&files.Length>0)Load(files[0]);};
  B("original").Click+=(o,e)=>Play(false);
  B("preview").Click+=(o,e)=>Process(true);
  B("save").Click+=(o,e)=>Process(false);
  w.Closing+=(o,e)=>{if(job!=null){closing=true;e.Cancel=true;job.Cancel();Status("Cancelando…");}};
  w.Closed+=(o,e)=>{Stop();if(audio!=null)Delete(audio.PathIn);Delete(preview);try{Directory.Delete(dir,false);}catch{}};
  Adjust();
 }
 [STAThread]static int Main(string[] args){
  try{
   var app=new Application();var ui=new App();ui.Setup();
   if(args.Length==1)ui.w.Loaded+=(o,e)=>ui.Load(args[0]);
   app.Run(ui.w);return 0;
  }catch(Exception e){MessageBox.Show(e.Message,"FlowCut");return 1;}
 }
}
