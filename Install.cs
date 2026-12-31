using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
partial class Tiggo {
 void InstallButton(){
 string folder=Path.GetDirectoryName(prefs);
 var btn=G<Button>("install");
 string target=Path.Combine(folder,"TiggoVideo.exe");
 if(string.Equals(target,exe,StringComparison.OrdinalIgnoreCase)){btn.Visibility=Visibility.Collapsed;return;}
 btn.Click+=(o,e)=>{
 if(busy||updating)return;
 try{
 Directory.CreateDirectory(folder);
 if(File.Exists(target)&&Hash(target)!=Hash(exe))throw new Exception("Уже установлена другая версия. Откройте её и проверьте обновления.");
 if(!File.Exists(target))File.Copy(exe,target);
 string engine=Path.Combine(folder,"ffmpeg.exe");
 if(!File.Exists(engine)&&File.Exists(ff)&&Hash(ff)=="2CE797A0F88D7F067180338FB227F7B1928EA727BD9A4D7A1D022F7C52AF71A3")
 File.Copy(ff,engine);
 string shortcut=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"TiggoVideo.lnk");
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 dynamic link=shell.CreateShortcut(shortcut);
 link.TargetPath=target;link.WorkingDirectory=folder;link.Arguments="";link.IconLocation=target+",0";link.Save();
 var info=new ProcessStartInfo(target){UseShellExecute=false,WorkingDirectory=folder};
 info.EnvironmentVariables["TIGGO_RESUME"]=Save();
 Process.Start(info);win.Close();
 }catch(Exception ex){MessageBox.Show(ex.Message,"Установка TiggoVideo");}
 };
 }
}
