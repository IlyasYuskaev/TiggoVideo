using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Windows.Threading;
using System.Text.RegularExpressions;
using System.Collections.Generic;
[assembly:AssemblyVersion("2.1.0.0")]
[assembly:AssemblyFileVersion("2.1.0.0")]
partial class Tiggo {
 const string releases="https://github.com/IlyasYuskaev/TiggoVideo/releases/";
 const string wheel="https://files.pythonhosted.org/packages/2c/c6/fa760e12a2483469e2bf5058c5faff664acf66cadb4df2ad6205b016a73d/imageio_ffmpeg-0.6.0-py3-none-win_amd64.whl";
 static string Hash(string path){
 using(var alg=SHA256.Create())using(var stream=File.OpenRead(path))
 return BitConverter.ToString(alg.ComputeHash(stream)).Replace("-","");
 }
 static WebClient Client(){
 var c=new WebClient();c.Headers["User-Agent"]="TiggoVideo";c.Headers["Cache-Control"]="no-cache";return c;
 }
 async Task Engine(){
 const string digest="2CE797A0F88D7F067180338FB227F7B1928EA727BD9A4D7A1D022F7C52AF71A3";
 if(File.Exists(ff)){
 if(await Task.Run(()=>Hash(ff))!=digest)throw new Exception("Проверка ffmpeg.exe не пройдена. Переместите этот файл и повторите запуск.");
 return;}
 string zip=Path.GetTempFileName(),tmp=ff+Guid.NewGuid().ToString("N");
 try{
 using(var c=Client()){
 c.DownloadProgressChanged+=(o,e)=>{L("status").Text="Загрузка FFmpeg  ·  "+e.ProgressPercentage+"%";if(stop)c.CancelAsync();};
 await c.DownloadFileTaskAsync(new Uri(wheel),zip);}
 await Task.Run(()=>{
 if(Hash(zip)!="02FA47C83703C37DF6BFE4896AAB339013F62BF02C5EBF2DCE6DA56AF04FFC0A")throw new Exception("Ошибка проверки архива");
 using(var z=new ZipArchive(File.OpenRead(zip)))foreach(var entry in z.Entries)
 if(entry.Name=="ffmpeg-win-x86_64-v7.1.exe"){
 using(var s=entry.Open())using(var d=File.Create(tmp))s.CopyTo(d);break;}
 if(Hash(tmp)!=digest)throw new Exception("Ошибка проверки FFmpeg");
 File.Move(tmp,ff);});
 }finally{File.Delete(zip);File.Delete(tmp);}
 }
 bool checking,updating;
 string latest;
 static string exe=Assembly.GetExecutingAssembly().Location;
 static Version current=Assembly.GetExecutingAssembly().GetName().Version;
 async void Check(){
 if(checking||updating)return;
 checking=true;
 try{
 string v;
 using(var c=Client())v=(await c.DownloadStringTaskAsync(releases+"latest/download/TiggoVideo.version")).Trim();
 win.Title="TiggoVideo  "+current.ToString(3);if(!Regex.IsMatch(v,@"^\d+\.\d+\.\d+$")||new Version(v+".0")<=current)return;
 latest=v;L("news").Text="Доступна новая версия TiggoVideo  "+v;
 G<Border>("banner").Visibility=Visibility.Visible;
 }catch(Exception e){win.Title="TiggoVideo  "+current.ToString(3)+"  ·  Проверка обновлений недоступна";Debug.WriteLine(e);}
 finally{checking=false;}
 }
 static void Verify(string filename,byte[] signature,string version){
 using(var rsa=new RSACryptoServiceProvider()){
 rsa.PersistKeyInCsp=false;
 using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("public.xml")))rsa.FromXmlString(reader.ReadToEnd());
 if(!rsa.VerifyData(File.ReadAllBytes(filename),"SHA256",signature))throw new Exception("Подпись обновления неверна");
 }
 if(FileVersionInfo.GetVersionInfo(filename).FileVersion!=version+".0")throw new Exception("Версия файла не совпадает");
 }
 string Save(){
  var lines=new List<string>{mode.ToString(),L("dest").Text};
 foreach(string id in combos)lines.Add(C(id).SelectedIndex.ToString());
 foreach(string id in new[]{"width","height","rate"})lines.Add(G<TextBox>(id).Text);
 lines.AddRange(queue);return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(string.Join("\n",lines)));
 }
 void Restore(string file){
 var lines=new List<string>(System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(file)).Split('\n'));
 G<RadioButton>(new[]{"car","pad","own"}[int.Parse(lines[0])]).IsChecked=true;
 L("dest").ToolTip=L("dest").Text=lines[1];int i=2;
 foreach(string id in combos)C(id).SelectedIndex=int.Parse(lines[i++]);
 foreach(string id in new[]{"width","height","rate"})G<TextBox>(id).Text=lines[i++];
 Add(lines.GetRange(i,lines.Count-i).ToArray());
 }
 async void Update(){
 if(busy||updating||latest==null)return;
 updating=true;win.IsEnabled=false;
 string url=releases+"download/v"+latest+"/TiggoVideo.",tmp=exe+Guid.NewGuid().ToString("N")+".exe",bak=exe+"."+current+".previous";
 try{
 using(var c=Client()){
 byte[] sig=await c.DownloadDataTaskAsync(url+"sig");
 c.DownloadProgressChanged+=(o,e)=>L("news").Text="Обновление  ·  "+e.ProgressPercentage+"%";
 await c.DownloadFileTaskAsync(new Uri(url+"exe"),tmp);
 Verify(tmp,sig,latest);}
 string state=Save();
 if(File.Exists(bak))throw new Exception("Сохранена резервная копия .previous. Переместите её и повторите.");
 File.Move(exe,bak);
 bool moved=false;
 try{
 File.Move(tmp,exe);moved=true;
 var p=new ProcessStartInfo(exe){UseShellExecute=false};p.EnvironmentVariables["TIGGO_RESUME"]=state;
 Process.Start(p);
 }catch{if(moved)File.Move(exe,tmp);File.Move(bak,exe);throw;}
 updating=false;win.Close();
 }catch(Exception ex){L("news").Text="Не удалось обновить. Нажмите «Обновить», чтобы повторить.";MessageBox.Show(ex.Message,"Обновление");}
 finally{updating=false;win.IsEnabled=true;try{File.Delete(tmp);}catch{}}
 }
 [STAThread] static void Main(string[] args){
 ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
 var app=new Application();
 var t=new Tiggo();
 t.win.Title="TiggoVideo  "+current.ToString(3);
 string state=Environment.GetEnvironmentVariable("TIGGO_RESUME");
 Environment.SetEnvironmentVariable("TIGGO_RESUME",null);
 if(state!=null){
 try{t.Restore(state);}catch{}
 }
 t.Add(args);t.InstallButton();
 t.win.Closing+=(o,e)=>{if(t.updating)e.Cancel=true;};
 t.G<Button>("update").Click+=(o,e)=>t.Update();
 var timer=new DispatcherTimer{Interval=TimeSpan.FromMinutes(3)};
 timer.Tick+=(o,e)=>t.Check();
 t.win.Loaded+=(o,e)=>{timer.Start();t.Check();};
 app.Run(t.win);
 }
}



