using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
partial class Tiggo {
 const string raw="https://raw.githubusercontent.com/IlyasYuskaev/TiggoVideo/";
 const string repo="https://github.com/IlyasYuskaev/TiggoVideo.git";
 static string Git(string arguments){
 string binary=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Git","cmd","git.exe");
 var info=new ProcessStartInfo(binary,"-c credential.interactive=false "+arguments){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,WorkingDirectory=Path.GetTempPath()};
 info.EnvironmentVariables["GIT_TERMINAL_PROMPT"]="0";
 using(var p=Process.Start(info)){
 var result=p.StandardOutput.ReadToEndAsync();
 if(!p.WaitForExit(45000)){p.Kill();throw new TimeoutException();}
 if(p.ExitCode!=0)throw new IOException("Нет связи с GitHub");
 return result.Result;
 }
 }
 static async Task<string> Latest(){
 using(var c=Client()){
 try{return (await c.DownloadStringTaskAsync(releases+"latest/download/TiggoVideo.version")).Trim();}catch(WebException){}
 try{return (await c.DownloadStringTaskAsync(raw+"main/dist/TiggoVideo.version")).Trim();}catch(WebException){}
 }
 return await Task.Run(()=>{
 Version max=new Version(0,0,0);
 foreach(Match m in Regex.Matches(Git("ls-remote --tags --refs "+repo),@"(?m)refs/tags/v(\d+\.\d+\.\d+)\r?$")){
 var v=new Version(m.Groups[1].Value);if(v>max)max=v;
 }
 return max.ToString();
 });
 }
 static async Task<byte[]> Fetch(WebClient c,string url,string version,string tmp){
 foreach(string prefix in new[]{url,raw+"v"+version+"/dist/TiggoVideo."}){
 try{
 byte[] sig=await c.DownloadDataTaskAsync(prefix+"sig");
 await c.DownloadFileTaskAsync(new Uri(prefix+"exe"),tmp);return sig;
 }catch(WebException){File.Delete(tmp);}
 }
 return await Task.Run(()=>{
 string dir=Path.Combine(Path.GetTempPath(),"Tiggo-"+Guid.NewGuid().ToString("N"));
 try{
 Git("clone --quiet --depth 1 --branch v"+version+" --single-branch "+repo+" "+Q(dir));
 string d=Path.Combine(dir,"dist");
 File.Copy(Path.Combine(d,"TiggoVideo.exe"),tmp);
 return File.ReadAllBytes(Path.Combine(d,"TiggoVideo.sig"));
 }finally{try{if(Directory.Exists(dir)){foreach(string f in Directory.GetFiles(dir,"*",SearchOption.AllDirectories))File.SetAttributes(f,FileAttributes.Normal);Directory.Delete(dir,true);}}catch{}}
 });
 }
}
