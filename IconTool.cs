using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
class IconTool {
 static int[] sizes={16,20,24,32,48,64,128,256};
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr LoadImage(IntPtr h,string file,uint type,int x,int y,uint flags);
 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern uint PrivateExtractIcons(string file,int index,int x,int y,IntPtr[] icons,uint[] ids,uint count,uint flags);
 static byte[] Frame(int n){
  using(var b=new Bitmap(n,n))using(var g=Graphics.FromImage(b))using(var f=new Font("Segoe UI",15,FontStyle.Bold)){
   g.Clear(Color.FromArgb(35,83,153));g.ScaleTransform(n/32f,n/32f);g.DrawString("Я",f,Brushes.White,3,2);
   using(var s=new MemoryStream())using(var w=new BinaryWriter(s)){
    int stride=(n+31)/32*4;
    foreach(var value in new[]{40,n,n*2,0x200001,0,n*n*4,0,0,0,0})w.Write(value);
    for(int y=n-1;y>=0;y--)for(int x=0;x<n;x++)w.Write(b.GetPixel(x,y).ToArgb());
    w.Write(new byte[stride*n]);return s.ToArray();
   }
  }
 }
 static void Main(string[] args){
  var ico=Path.GetFullPath(args[0]);
  if(args.Length==1){
   using(var w=new BinaryWriter(File.Create(ico))){
    w.Write((short)0);w.Write((short)1);w.Write((short)sizes.Length);
    int offset=6+16*sizes.Length;var frames=Array.ConvertAll(sizes,Frame);
    for(int i=0;i<sizes.Length;i++){
     var n=(byte)sizes[i];w.Write(new byte[]{n,n,0,0,1,0,32,0});w.Write(frames[i].Length);w.Write(offset);offset+=frames[i].Length;
    }
    foreach(var frame in frames)w.Write(frame);
   }
   return;
  }
  foreach(int n in sizes){
   var h=LoadImage(IntPtr.Zero,ico,1,n,n,16);var a=new IntPtr[1];
   if(h==IntPtr.Zero||PrivateExtractIcons(Path.GetFullPath(args[1]),0,n,n,a,new uint[1],1,0)!=1 || a[0]==IntPtr.Zero)throw new Exception("Load failed");
   try{using(var ic=Icon.FromHandle(h))using(var ex=Icon.FromHandle(a[0]))using(var b=ic.ToBitmap())using(var c=ex.ToBitmap()){
    if(b.Width!=n || b.Height!=n || b.Size!=c.Size || b.GetPixel(0,0).ToArgb()!=Color.FromArgb(35,83,153).ToArgb())throw new Exception("size/color");
    int white=0;
    for(int y=0;y<n;y++)for(int x=0;x<n;x++){var p=b.GetPixel(x,y);if(p.R>175)white++;if(p.ToArgb()!=c.GetPixel(x,y).ToArgb())throw new Exception("mismatch");}
    if(white<5)throw new Exception("empty");Console.WriteLine("PASS ICO and embedded EXE "+n);
   }} finally{DestroyIcon(h);DestroyIcon(a[0]);}
  }
 }
}
