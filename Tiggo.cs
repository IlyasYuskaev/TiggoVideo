using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
partial class Tiggo {
 static string ff=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ffmpeg.exe");
 static string Q(string s){return "\""+s+"\"";}
 Window win;volatile bool busy,stop;Process proc;
 T G<T>(string key) where T:class{return win.FindName(key) as T;}
 TextBlock L(string k){return G<TextBlock>(k);}
 ComboBox C(string k){return G<ComboBox>(k);}
 void Options(string id,string items,int index){C(id).ItemsSource=items.Split('|');C(id).SelectedIndex=index;}
 ListBox list;ProgressBar bar;List<string> queue=new List<string>();int mode;int w,h,v,b,fps,hz;bool mp;string suffix;
 string prefs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TiggoVideo","custom.txt");
 string[] combos={"codec","fps","sound","hz","fit","audio"};
 Tiggo(){
 using(var x=Assembly.GetExecutingAssembly().GetManifestResourceStream("ui.xaml"))win=(Window)XamlReader.Load(x);
 win.MaxHeight=SystemParameters.WorkArea.Height;win.MaxWidth=SystemParameters.WorkArea.Width;
 list=G<ListBox>("files");list.SelectionChanged+=(o,e)=>{if(list.SelectedIndex>=0)ShowPoster(list.SelectedIndex);};bar=G<ProgressBar>("progress");
 Options("codec","MP4   ·   H.264 + AAC|AVI   ·   DX50 + MP3|MKV   ·   H.264 + AAC",0);
 Options("fps","24|25|30|50|60",2);Options("sound","96|128|160|192|224|256|320",3);Options("hz","44100|48000",1);
 Options("fit","Целиком, с полями|Заполнить, обрезав края",0);
 string a="Русская или первая";for(int i=1;i<=16;i++)a+="|Дорожка "+i;Options("audio",a,0);
 L("dest").Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),"Tiggo");L("dest").ToolTip=L("dest").Text;
 try{if(File.Exists(prefs)){var z=File.ReadAllLines(prefs);for(int i=0;i<4;i++){int n=int.Parse(z[i]);if(n>=0&&n<C(combos[i]).Items.Count)C(combos[i]).SelectedIndex=n;}G<TextBox>("width").Text=z[4];G<TextBox>("height").Text=z[5];G<TextBox>("rate").Text=z[6];}}catch{}
 foreach(var key in new[]{"car","pad","own"})G<RadioButton>(key).Checked+=(o,e)=>Profile(key=="car"?0:key=="pad"?1:2);
 foreach(var key in new[]{"width","height","rate"})G<TextBox>(key).TextChanged+=(o,e)=>Estimate();
 foreach(var key in combos)C(key).SelectionChanged+=(o,e)=>Estimate();
 G<Button>("folder").Click+=(o,e)=>{using(var d=new System.Windows.Forms.FolderBrowserDialog()){d.SelectedPath=L("dest").Text;if(d.ShowDialog()==System.Windows.Forms.DialogResult.OK){L("dest").Text=d.SelectedPath;L("dest").ToolTip=d.SelectedPath;}}};
 G<Button>("open").Click+=(o,e)=>{try{Directory.CreateDirectory(L("dest").Text);Process.Start("explorer.exe",Q(L("dest").Text));}catch(Exception ex){MessageBox.Show(ex.Message);}};
 G<Button>("add").Click+=(o,e)=>Pick();G<Button>("start").Click+=(o,e)=>Run();
 G<Button>("clear").Click+=(o,e)=>{queue.Clear();Refresh();};
 G<Border>("empty").MouseLeftButtonUp+=(o,e)=>{if(!busy)Pick();};G<Border>("empty").Cursor=System.Windows.Input.Cursors.Hand;
 win.PreviewDragOver+=(o,e)=>{e.Effects=!busy&&e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
 win.PreviewDrop+=(o,e)=>{e.Handled=true;if(!busy&&e.Data.GetDataPresent(DataFormats.FileDrop))Add((string[])e.Data.GetData(DataFormats.FileDrop));};
 win.Closing+=(o,e)=>{if(busy){e.Cancel=true;Cancel();}};
 G<RadioButton>("car").IsChecked=true;Refresh();
 }
 void Pick(){var d=new Microsoft.Win32.OpenFileDialog{Multiselect=true,Filter="Видео|*.mp4;*.avi;*.mkv;*.mov;*.3gp;*.m4v;*.mpg;*.mpeg;*.wmv;*.webm;*.flv;*.ts;*.mts;*.m2ts;*.vob|Все файлы|*.*"};if(d.ShowDialog()==true)Add(d.FileNames);}
 void Add(string[] paths){foreach(string f in paths)if(File.Exists(f)&&!queue.Contains(f))queue.Add(f);Refresh();}
 void ShowPoster(int index){
 string f=queue[index];L("film").Text=Path.GetFileNameWithoutExtension(f);L("phase").Text=busy?"Подготовка…":"Видео "+(index+1)+" из "+queue.Count;
 var hero=G<Border>("poster");hero.Background=win.Background;
 var img=new Image();hero.Tag=img;Thumbnail(f,img,960,hero);
 }
 void Refresh(){
 G<Grid>("queued").Visibility=queue.Count>0?Visibility.Visible:Visibility.Collapsed;G<ProgressBar>("filmbar").Visibility=Visibility.Collapsed;
 list.Items.Clear();bar.Value=0;L("count").Text="Очередь  ·  "+queue.Count;G<Border>("empty").Visibility=queue.Count==0?Visibility.Visible:Visibility.Collapsed;
 G<Button>("clear").IsEnabled=queue.Count>0;L("status").Text=queue.Count==0?"Выберите видео для конвертации":"В очереди файлов – "+queue.Count;
 foreach(string f in queue){
 var row=new DockPanel{Margin=new Thickness(4,4,3,4),ToolTip=f};var remove=new Button{Content="×",FontSize=18,Padding=new Thickness(10,2,10,3),ToolTip="Убрать из очереди",VerticalAlignment=VerticalAlignment.Center};remove.Click+=(o,e)=>{queue.Remove(f);Refresh();};DockPanel.SetDock(remove,Dock.Right);row.Children.Add(remove);
 var thumb=new Image{Width=78,Height=44,Stretch=Stretch.UniformToFill,Margin=new Thickness(0,0,12,0)};row.Children.Add(thumb);Thumbnail(f,thumb);var t=new StackPanel{Margin=new Thickness(0,0,9,0)};t.Children.Add(new TextBlock{Text=Path.GetFileName(f),TextTrimming=TextTrimming.CharacterEllipsis,FontWeight=FontWeights.SemiBold});
 t.Children.Add(new TextBlock{Text=Path.GetExtension(f).TrimStart('.').ToUpper()+"    ·    "+(new FileInfo(f).Length/1048576.0).ToString("0.##")+" МБ",Foreground=Brushes.SlateGray,FontSize=12});row.Children.Add(t);list.Items.Add(new Border{Background=new SolidColorBrush(Color.FromArgb(226,255,255,255)),CornerRadius=new CornerRadius(10),Padding=new Thickness(6,2,6,2),Child=row});}if(queue.Count>0)list.SelectedIndex=0;
 }
 int Num(string key,int min,int max){int n;if(!int.TryParse(G<TextBox>(key).Text,out n)||n<min||n>max)throw new Exception((key=="width"?"Ширина":key=="height"?"Высота":"Битрейт видео")+" – от "+min+" до "+max);return n;}
 void Params(){
 mp=mode==2&&C("codec").SelectedIndex!=1;
 w=mode==2?Num("width",64,4096):mode==1?1280:1920;h=mode==2?Num("height",64,4096):720;
 if(w%2+h%2!=0)throw new Exception("Ширина и высота должны быть чётными.");
 v=mode==2?Num("rate",150,50000):mode==0?2400:2334;
 fps=mode==2?int.Parse((string)C("fps").SelectedItem):25;
 b=mode==2?int.Parse((string)C("sound").SelectedItem):192;hz=mode==2?int.Parse((string)C("hz").SelectedItem):48000;
 suffix=mode==2&&C("codec").SelectedIndex==2?".mkv":mp?".mp4":".avi";
 }
 void Estimate(){if(busy)return;try{Params();L("estimate").Text="≈ "+((v+b)*0.000452).ToString("0.00")+" ГБ за час видео";}catch(Exception ex){L("estimate").Text=ex.Message;}}
 void Profile(int i){
 mode=i;Scene(i);var sum=G<StackPanel>("summary");sum.Children.Clear();sum.Visibility=i==2?Visibility.Collapsed:Visibility.Visible;G<StackPanel>("custom").Visibility=i==2?Visibility.Visible:Visibility.Collapsed;
 L("profile").Text=new[]{"Chery Tiggo 8 Pro Plugin Hybrid","TCL BMAX","Свои настройки"}[i];L("note").Text=new[]{"По образцу видео из машины","По образцу видео с планшета","Задайте параметры готового файла"}[i];
 if(i!=2){Params();string[] fields={"Формат","Разрешение","Частота","Видео","Звук","Стерео"};string[] vals={mode==1?"AVI  ·  H.264 (avc1)":"AVI  ·  DX50",w+" × "+h,fps+" кадров/с",v+" кбит/с",mp?"AAC  ·  192 кбит/с":"MP3  ·  192 кбит/с","48 кГц"};
 for(int j=0;j<fields.Length;j++){var row=new DockPanel{Margin=new Thickness(0,5,0,5)};row.Children.Add(new TextBlock{Text=fields[j],Foreground=new SolidColorBrush(Color.FromRgb(80,99,125))});row.Children.Add(new TextBlock{Text=vals[j],HorizontalAlignment=HorizontalAlignment.Right,FontWeight=FontWeights.SemiBold});sum.Children.Add(row);}}
 Estimate();}
 void Cancel(){stop=true;try{if(proc!=null)proc.Kill();}catch{}}
 async void Run(){
 if(busy){Cancel();return;}if(queue.Count==0){Pick();return;}
 try{Params();}catch(Exception ex){MessageBox.Show(ex.Message);return;}

 if(mode==2)try{Directory.CreateDirectory(Path.GetDirectoryName(prefs));File.WriteAllLines(prefs,new[]{C("codec").SelectedIndex.ToString(),C("fps").SelectedIndex.ToString(),C("sound").SelectedIndex.ToString(),C("hz").SelectedIndex.ToString(),w.ToString(),h.ToString(),v.ToString()});}catch{}
 busy=true;stop=false;var start=G<Button>("start");start.Content="Остановить";start.Tag="\uE71A";G<ProgressBar>("filmbar").Visibility=Visibility.Visible;foreach(var key in new[]{"settings","modes","files","folder","actions","update","install"})G<FrameworkElement>(key).IsEnabled=false;
 string dir=L("dest").Text;bool crop=C("fit").SelectedIndex==1;int audio=C("audio").SelectedIndex,done=0;var errors=new List<string>();
 try{L("status").Text="Подготовка FFmpeg…";await Engine();Directory.CreateDirectory(dir);
 for(int i=0;i<queue.Count&&!stop;i++){
 string f=queue[i];list.SelectedIndex=i;G<ProgressBar>("filmbar").Value=0;L("phase").Text="Подготовка…";list.ScrollIntoView(list.Items[i]);string prefix=(i+1)+" / "+queue.Count+"    "+Path.GetFileName(f);
 L("status").Text="Проверяю файл…";int index=i;
 try{await Task.Run(()=>Encode(f,dir,crop,audio,pct=>win.Dispatcher.Invoke((Action)(()=>{G<ProgressBar>("filmbar").Value=pct;L("phase").Text="Конвертация   ·   "+pct+"%";bar.Value=(100.0*index+pct)/queue.Count;L("status").Text=pct+"%    "+prefix;}))));done++;}
 catch(Exception ex){if(!stop)errors.Add(Path.GetFileName(f)+" – "+ex.Message);}
 }}catch(Exception ex){errors.Add(ex.Message);}
 busy=false;foreach(var key in new[]{"settings","modes","files","folder","actions","update","install"})G<FrameworkElement>(key).IsEnabled=true;
 start.Content="Начать";start.Tag="\uE768";G<ProgressBar>("filmbar").Visibility=Visibility.Collapsed;L("phase").Text=stop?"Остановлено":errors.Count==0?"Готово":"Проверьте результат";L("status").Text=(stop?"Остановлено. ":"")+"Готово файлов – "+done+" из "+queue.Count;if(errors.Count>0)MessageBox.Show(string.Join("\n",errors),"Проверка файлов");
 }
string Exec(string args,double seconds,Action<int> report){
 if(stop)throw new OperationCanceledException();
 using(var p=new Process()){proc=p;p.StartInfo=new ProcessStartInfo(ff,"-hide_banner -nostdin "+args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true,StandardErrorEncoding=System.Text.Encoding.UTF8};
 p.Start();var err=p.StandardError.ReadToEndAsync();if(stop)p.Kill();string line;int last=-1;
 while((line=p.StandardOutput.ReadLine())!=null){long n;if(line.StartsWith("out_time_us=")&&long.TryParse(line.Substring(12),out n)&&seconds>0){int v=(int)Math.Min(99,Math.Max(0,n/10000.0/seconds));if(v!=last){report(v);last=v;}}}
 p.WaitForExit();proc=null;string log=err.Result;if(stop)throw new OperationCanceledException();
 if(report!=null&&p.ExitCode!=0)throw new Exception("Ошибка FFmpeg. "+log.Substring(Math.Max(0,log.Length-400)));return log;}
 }
 static double Duration(string meta){var m=Regex.Match(meta,@"Duration: (\d+):(\d+):([\d.]+)");return m.Success?int.Parse(m.Groups[1].Value)*3600+int.Parse(m.Groups[2].Value)*60+double.Parse(m.Groups[3].Value,CultureInfo.InvariantCulture):0;}
 void Encode(string f,string dir,bool crop,int a,Action<int> report){
 dir=Path.GetFullPath(dir);string meta=Exec("-i "+Q(f),0,null);double sec=Duration(meta);
 var aud=Regex.Matches(meta,@"(?im)^\s*Stream #0:\d+[^\r\n]*?: Audio:.*$");
 if(!meta.Contains(": Video:")||sec<=0)throw new Exception("Не удалось прочитать видео или его длительность.");
 if(aud.Count==0||a>aud.Count)throw new Exception("Нет выбранной звуковой дорожки. Файл без звука не создан.");
 int ix=Math.Max(0,a-1);if(a==0)for(int j=0;j<aud.Count;j++)if(Regex.IsMatch(aud[j].Value,@"(?i)\(ru(s)?\)")){ix=j;break;}
 var drive=new DriveInfo(Path.GetPathRoot(dir));bool fat=drive.DriveFormat=="FAT32";double size=sec*(v+b)*126;
 if(fat&&size>4000000000)throw new Exception("Для длинного видео выберите NTFS или exFAT.");
 if(drive.AvailableFreeSpace<size*1.05+16000000)throw new Exception("Мало места. Нужно около "+(size*1.05/1e9+0.02).ToString("F2")+" ГБ.");
 string name=Path.Combine(dir,Path.GetFileNameWithoutExtension(f)+(mode==0?" - Tiggo":mode==1?" - Tablet":" - Custom")),tmp=Path.Combine(dir,Guid.NewGuid()+".part"+suffix);
 string vf=crop?"scale='ceil(max(1920,720*dar)/2)*2':'ceil(max(720,1920/dar)/2)*2',crop=1920:720":"scale='max(2,trunc(min(1920,720*dar)/2)*2)':'max(2,trunc(min(720,1920/dar)/2)*2)',pad=1920:720:(ow-iw)/2:(oh-ih)/2";
 vf=vf.Replace("1920","WIDTH").Replace("720",h.ToString()).Replace("WIDTH",w.ToString());
 try{
 Exec("-v error -nostats -progress pipe:1 -i "+Q(f)+" -map 0:V:0 -map 0:a:"+ix+" -vf "+Q("fps="+fps+","+vf+",setsar=1,format=yuv420p")+(mode==1?" -c:v libx264 -preset veryfast -profile:v baseline -bf 0 -vtag avc1 -c:a libmp3lame ":mp?" -c:v libx264 -preset veryfast -c:a aac ":" -c:v mpeg4 -vtag DX50 -bf 0 -g 100 -c:a libmp3lame ")+ (suffix==".mp4"?" -movflags +faststart ":"")+" -b:v "+v+"k -b:a "+b+"k -ar "+hz+" -ac 2 -af aresample=async=1:first_pts=0 -map_metadata -1 -n "+Q(tmp),sec,report);
 string test=Exec("-i "+Q(tmp),0,null);
 if(!test.Contains(mode==1?"(avc1 /":mp?"Video: h264":"DX50")||!test.Contains(w+"x"+h)||!test.Contains(hz+" Hz, stereo")||!test.Contains(mp?"Audio: aac":"Audio: mp3")||Duration(test)<sec*0.98)throw new Exception("Проверка результата не пройдена.");
 string path=name+suffix;for(int i=2;File.Exists(path);i++)path=name+" ("+i+")"+suffix;File.Move(tmp,path);report(100);
 }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 }






