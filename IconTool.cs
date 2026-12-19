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
 static string sourceIcon;
 static byte[] Frame(int n){
  // Pack the supplied square artwork into 32-bit Windows icon frames.
  using(var source=new Bitmap(Path.ChangeExtension(sourceIcon,".png")))
  using(var b=new Bitmap(n,n)){
   int side=Math.Min(source.Width,source.Height);
   var area=new Rectangle((source.Width-side)/2,(source.Height-side)/2,side,side);
   var locked=source.LockBits(area,System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
   int[] pixels=new int[side*side];
   try{for(int y=0;y<side;y++)Marshal.Copy(IntPtr.Add(locked.Scan0,y*locked.Stride),pixels,y*side,side);}
   finally{source.UnlockBits(locked);}
   // Area sampling preserves the solid background even at the outermost pixels.
   for(int y=0;y<n;y++)for(int x=0;x<n;x++){
    int left=x*side,right=left+side,top=y*side,bottom=top+side;
    long red=0,green=0,blue=0,weight=(long)side*side;
    for(int v=top/n;v*n<bottom;v++)for(int u=left/n;u*n<right;u++){
     int w=(Math.Min(right,(u+1)*n)-Math.Max(left,u*n))*(Math.Min(bottom,(v+1)*n)-Math.Max(top,v*n));
     int c=pixels[v*side+u];
     red+=w*((c>>16)&255);green+=w*((c>>8)&255);blue+=w*(c&255);
    }
    b.SetPixel(x,y,Color.FromArgb((int)((red+weight/2)/weight),(int)((green+weight/2)/weight),(int)((blue+weight/2)/weight)));
   }
   using(var s=new MemoryStream())using(var w=new BinaryWriter(s)){
    int stride=(n+31)/32*4;
    foreach(var value in new[]{40,n,n*2,0x200001,0,n*n*4,0,0,0,0})w.Write(value);
    for(int y=n-1;y>=0;y--)for(int x=0;x<n;x++)w.Write(b.GetPixel(x,y).ToArgb());
    w.Write(new byte[stride*n]);return s.ToArray();
   }
  }
 }
 static void Main(string[] args){try{Run(args);}catch(Exception ex){Console.Error.WriteLine(ex.Message);Environment.ExitCode=1;}}
 static void Run(string[] args){
  var ico=sourceIcon=Path.GetFullPath(args[0]);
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
    int white=0,blueLetter=0;
    for(int y=0;y<n;y++)for(int x=0;x<n;x++){var p=b.GetPixel(x,y);if(x<n/2 && p.R>175)white++;if(x>=n/2 && p.R>72 && p.R<125 && p.B>155)blueLetter++;if(p.ToArgb()!=c.GetPixel(x,y).ToArgb())throw new Exception("mismatch");}
    if(white<5 || blueLetter<5)throw new Exception("empty");Console.WriteLine("PASS ICO and embedded EXE "+n);
   }} finally{DestroyIcon(h);DestroyIcon(a[0]);}
  }
 }
}


