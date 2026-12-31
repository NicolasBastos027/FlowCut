using System;
using System.IO;
using NAudio.Wave;
using System.Threading;
using System.Collections.Generic;
using System.Threading.Tasks;

class Engine{
 const int Block=441,Size=Block*4;
 public readonly List<float> Levels=new List<float>();
 public bool[] Removed;
 public int Cuts;
 public long Samples,Skipped;
 public double Seconds{get{return Samples/44100.0;}}
 public double Shorter{get{return (Samples-Skipped)/44100.0;}}
 public readonly string PathIn;
 public Engine(string path){PathIn=path;}

 // Keep the Windows decoding and encoding objects on their owning worker thread.
 sealed class Input : IWaveProvider,IDisposable {
  readonly MediaFoundationReader reader;
  readonly MediaFoundationResampler converter;
  readonly WaveFormat format=new WaveFormat(44100,16,2);
  public WaveFormat WaveFormat{get{return format;}}
  public Input(string path){
   reader=new MediaFoundationReader(path,new MediaFoundationReader.MediaFoundationReaderSettings{SingleReaderObject=true});
   try{
    var f=reader.WaveFormat;
    if(f.SampleRate!=44100||f.Channels!=2||f.BitsPerSample!=16)
     converter=new MediaFoundationResampler(reader,format);
   }catch{reader.Dispose();throw;}
  }
  public int Read(byte[] buffer,int offset,int count){
   return converter==null?reader.Read(buffer,offset,count):converter.Read(buffer,offset,count);
  }
  public void Dispose(){try{if(converter!=null)converter.Dispose();}finally{reader.Dispose();}}
 }
 static int ReadFrame(IWaveProvider input,byte[] buf,CancellationToken token){
  token.ThrowIfCancellationRequested();int n=0,r;
  while(n<Size&&(r=input.Read(buf,n,Size-n))>0)n+=r;
  if(n%4!=0)throw new IOException("Áudio incompleto.");
  return n;
 }
 public void Analyze(CancellationToken token){
  using(var input=new Input(PathIn))AnalyzeSamples(input,token);
 }
 internal void AnalyzeSamples(IWaveProvider input,CancellationToken token){
  var bytes=new byte[Size];int n;
  while((n=ReadFrame(input,bytes,token))>0){
   double sum=0;
   for(int i=0;i<n;i+=2){double x=(short)(bytes[i]|(bytes[i+1]<<8));sum+=x*x;}
   Levels.Add((float)(10*Math.Log10(1e-10+sum/(n/2)/1073741824.0)));Samples+=n/4;
  }
  if(Samples==0)throw new IOException("O arquivo não contém áudio MP3 legível.");
  Removed=new bool[Levels.Count];
 }
 public void Plan(double db,int ms){
  Array.Clear(Removed,0,Removed.Length);Skipped=Cuts=0;
  for(int i=0;i<Levels.Count;){
   if(Levels[i]>db){i++;continue;}
   int start=i;
   while(i<Levels.Count&&Levels[i]<=db)i++;
   if(start==0&&i==Levels.Count)break;
   if((Math.Min(Samples,(long)i*Block)-(long)start*Block)*1000<44100L*ms)continue;
   int a=start==0?0:start+7,b=i==Levels.Count?i:i-7;
   if(a>=b)continue;
   Cuts++;Skipped+=Math.Min(Samples,(long)b*Block)-(long)a*Block;
   for(int j=a;j<b;j++)Removed[j]=true;
  }
  var active=new List<int>();
  for(int i=0;i<Removed.Length;i++)if(!Removed[i])active.Add(i);
  kept=active.ToArray();
 }
 int[] kept;
 public double MapTime(double fraction,bool toOriginal){
  fraction=Math.Max(0,Math.Min(1,fraction));
  if(kept==null||kept.Length==0)return fraction;
  if(toOriginal){
   double j=fraction*kept.Length;
   int index=Math.Min(kept.Length-1,(int)j);
   return (kept[index]+j-index)/Levels.Count;
  }
  double pos=fraction*Levels.Count;
  int item=Array.BinarySearch(kept,(int)pos);
  return item<0?(double)(~item)/kept.Length:(item+pos-(int)pos)/kept.Length;
 }
 internal sealed class CutStream:IWaveProvider{
  readonly Engine plan;
  readonly IWaveProvider source;
  readonly Action<int> report;
  readonly CancellationToken token;
  readonly byte[] data=new byte[Size];
  int index,offset,length,last=-1;
  long total;
  bool ended;
  public WaveFormat WaveFormat{get{return source.WaveFormat;}}
  public CutStream(Engine e,IWaveProvider s,Action<int> update,CancellationToken ct){
   plan=e;source=s;report=update;token=ct;
  }
  bool Next(){
   while(!ended){
    int n=ReadFrame(source,data,token);
    if(n==0){
     ended=true;
     if(total!=plan.Samples)throw new IOException("O áudio mudou. Importe o arquivo novamente.");
     return false;
    }
    total+=n/4;
    int k=index++;
    if(k>=plan.Removed.Length)throw new IOException("O arquivo mudou durante a edição.");
    int pct=(int)(k*100L/plan.Removed.Length);
    if(pct!=last){report(pct);last=pct;}
    if(plan.Removed[k])continue;
    bool fadeIn=k>0&&plan.Removed[k-1],fadeOut=k+1<plan.Removed.Length&&plan.Removed[k+1];
    if(fadeIn||fadeOut){
     for(int i=0;i<n;i+=2){
      double gain=Math.Min(1,Math.Min(fadeIn?(i/4)/220.0:1,fadeOut?(n/4-1-i/4)/220.0:1));
      short x=(short)((short)(data[i]|data[i+1]<<8)*gain);data[i]=(byte)x;data[i+1]=(byte)(x>>8);
     }
    }
    offset=0;length=n;return true;
   }
   return false;
  }
  public int Read(byte[] buffer,int start,int count){
   int copied=0;
   while(copied<count){
    if(offset==length&&!Next())break;
    int n=Math.Min(count-copied,length-offset);
    Buffer.BlockCopy(data,offset,buffer,start+copied,n);offset+=n;copied+=n;
   }
   return copied;
  }
 }
 public void Render(string path,Action<int> progress,CancellationToken token){
  if(Cuts==0||Skipped>=Samples)throw new IOException("Não há pausas para remover.");
  if(File.Exists(path))throw new IOException("Escolha um arquivo novo.");
  token.ThrowIfCancellationRequested();
  using(var input=new Input(PathIn)){
   var cut=new CutStream(this,input,progress,token);
   MediaFoundationEncoder.EncodeToMp3(cut,path,192000);
  }
  token.ThrowIfCancellationRequested();
  if(!File.Exists(path)||new FileInfo(path).Length<100)throw new IOException("Não foi possível finalizar o MP3.");
 }
}
