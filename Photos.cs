using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Threading.Tasks;
partial class Tiggo {
 void Scene(int i){
 try{
 string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),@"Web\Wallpaper");
 string path=Path.Combine(root,new[]{@"ThemeC\img28.jpg",@"ThemeC\img29.jpg",@"ThemeC\img30.jpg"}[i]);
 if(!File.Exists(path))path=Path.Combine(root,@"Windows\img0.jpg");
 var picture=new BitmapImage(new Uri(path));
 win.Background=new ImageBrush(picture){Stretch=Stretch.UniformToFill};
 }catch{win.Background=Brushes.DarkSlateGray;}
 }
 [StructLayout(LayoutKind.Sequential)] struct SizePx{public int w,h;}
 [ComImport,Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IPreview{void GetImage(SizePx size,uint flags,out IntPtr bitmap);}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=false)]
 static extern void SHCreateItemFromParsingName(string path,IntPtr context,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IPreview item);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr p);
 static async void Thumbnail(string f,Image img,int px=220,Border hero=null){
 try{var picture=await Task.Run(()=>{
 Guid id=typeof(IPreview).GUID;IPreview item;IntPtr ptr=IntPtr.Zero;
 SHCreateItemFromParsingName(Path.GetFullPath(f),IntPtr.Zero,ref id,out item);
 try{item.GetImage(new SizePx{w=px,h=px*9/16},8,out ptr);
 var src=Imaging.CreateBitmapSourceFromHBitmap(ptr,IntPtr.Zero,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());src.Freeze();return src;
 }finally{if(ptr!=IntPtr.Zero)DeleteObject(ptr);Marshal.ReleaseComObject(item);}
 });img.Dispatcher.Invoke(new Action(()=>{img.Source=picture;if(hero!=null&&hero.Tag==img)hero.Background=new ImageBrush(picture){Stretch=Stretch.UniformToFill};}));}catch{img.Dispatcher.Invoke(new Action(()=>img.Visibility=Visibility.Collapsed));}
 }
}



