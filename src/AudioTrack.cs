using System;
using System.Diagnostics;
using System.Threading;
using NAudio.CoreAudioApi;
using NAudio.Wave;

// Each input gets its own WAV so a silent output device cannot stall video.
// Pad missing WASAPI loopback packets using the recording clock.
sealed class AudioTrack : IDisposable {
 readonly WasapiCapture capture;
 readonly WaveFileWriter writer;
 readonly object gate=new object();
 readonly ManualResetEvent stopped=new ManualResetEvent(false);
 readonly Stopwatch clock=new Stopwatch();
 readonly byte[] silence=new byte[65536];
 bool disposed,started;
 double offset;
 public volatile bool Muted;
 public Exception Error;
 public readonly string Path;
 public AudioTrack(bool loopback,string deviceId,string path){
  Path=path;
  var previous=SynchronizationContext.Current;
  SynchronizationContext.SetSynchronizationContext(null);
  try{
   using(var devices=new MMDeviceEnumerator()){
    var device=deviceId==null?devices.GetDefaultAudioEndpoint(loopback?DataFlow.Render:DataFlow.Capture,Role.Multimedia):devices.GetDevice(deviceId);
    capture=loopback?(WasapiCapture)new WasapiLoopbackCapture(device):new WasapiCapture(device);
   }
   writer=new WaveFileWriter(path,capture.WaveFormat);
   capture.DataAvailable+=OnData;
   capture.RecordingStopped+=delegate(object sender,StoppedEventArgs e){if(e.Exception!=null)Error=e.Exception;stopped.Set();};
  }catch{if(capture!=null)capture.Dispose();throw;}
  finally{SynchronizationContext.SetSynchronizationContext(previous);}
 }
 public void Start(){Start(0);}
 public void Start(double startOffset){offset=startOffset;clock.Start();capture.StartRecording();started=true;}
 long BytesAt(double seconds){long bytes=(long)(Math.Max(0,seconds)*capture.WaveFormat.AverageBytesPerSecond);return bytes-bytes%capture.WaveFormat.BlockAlign;}
 void Pad(long target){while(writer.Length<target){int count=(int)Math.Min(silence.Length,target-writer.Length);writer.Write(silence,0,count);}}
 void OnData(object sender,WaveInEventArgs e){lock(gate){if(disposed)return;try{
  long packetStart=BytesAt(offset+clock.Elapsed.TotalSeconds)-e.BytesRecorded;
  if(packetStart-writer.Length>BytesAt(.15))Pad(packetStart);
  if(Muted){int remaining=e.BytesRecorded;while(remaining>0){int count=Math.Min(remaining,silence.Length);writer.Write(silence,0,count);remaining-=count;}}
  else writer.Write(e.Buffer,0,e.BytesRecorded);
 }catch(Exception ex){Error=ex;}}}
 public void Dispose(){if(disposed)return;
  if(started){capture.StopRecording();if(!stopped.WaitOne(5000))throw new TimeoutException(L.T("Звуковое устройство не завершило запись."));}
  lock(gate){Pad(BytesAt(offset+clock.Elapsed.TotalSeconds));disposed=true;writer.Dispose();}
  capture.Dispose();stopped.Dispose();
 }
}
