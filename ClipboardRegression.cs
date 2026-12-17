using System;
using System.IO;
using System.Drawing;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
class ClipboardRegression
{
    [STAThread] static void Main(){var log=new StringBuilder();int failures=0;using(var window=new Form()){var owner=window.Handle;ClipboardSnapshot original=null;Action<string,bool> check=(name,ok)=>{log.AppendLine((ok?"PASS ":"FAIL ")+name);if(!ok)failures++;};
        try{original=RawClipboard.Capture(owner);
            for(int i=0;i<50;i++){using(var saved=RawClipboard.Capture(owner)){RawClipboard.SetText("temporary",owner);saved.Restore(owner,Native.GetClipboardSequenceNumber());}}check("50 capture/restore cycles of existing clipboard without OLE flush",true);
            var data=new DataObject();data.SetData(DataFormats.UnicodeText,"Привет ăîșțâ Hello");data.SetData(DataFormats.Rtf,@"{\rtf1\ansi test}");data.SetData("OrbitLayout-test-binary",new MemoryStream(new byte[]{0,1,127,255,0}));Clipboard.SetDataObject(data,true);
            using(var saved=RawClipboard.Capture(owner)){for(int i=0;i<1000;i++){RawClipboard.SetText("probe "+i,owner);saved.Restore(owner,Native.GetClipboardSequenceNumber());if(RawClipboard.GetText(owner)!="Привет ăîșțâ Hello")throw new Exception("Text mismatch at cycle "+i);}}check("1000 native restores of multi-format clipboard",true);
            check("RTF preserved",Clipboard.GetData(DataFormats.Rtf).ToString()==@"{\rtf1\ansi test}");var bytes=(MemoryStream)Clipboard.GetData("OrbitLayout-test-binary");check("Binary registered format preserved",BitConverter.ToString(bytes.ToArray())=="00-01-7F-FF-00");
            using(var bitmap=new Bitmap(24,18)){bitmap.SetPixel(5,6,Color.Red);Clipboard.SetImage(bitmap);using(var saved=RawClipboard.Capture(owner)){for(int i=0;i<100;i++){RawClipboard.SetText("probe",owner);saved.Restore(owner,Native.GetClipboardSequenceNumber());}}using(var image=Clipboard.GetImage())check("100 bitmap restore cycles preserve image",image.Width==24 && image.Height==18 && ((Bitmap)image).GetPixel(5,6).ToArgb()==Color.Red.ToArgb());}
            RawClipboard.SetText("before",owner);using(var saved=RawClipboard.Capture(owner)){RawClipboard.SetText("probe",owner);uint seq=Native.GetClipboardSequenceNumber();RawClipboard.SetText("new external clipboard",owner);saved.Restore(owner,seq);check("Newer clipboard is not overwritten",RawClipboard.GetText(owner)=="new external clipboard");}
        }catch(Exception ex){failures++;log.AppendLine(ex.ToString());}finally{if(original!=null){try{original.Restore(owner,Native.GetClipboardSequenceNumber());}finally{original.Dispose();}}log.AppendLine("Failures: "+failures);File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"clipboard-regression.txt"),log.ToString(),Encoding.UTF8);Environment.ExitCode=failures==0?0:1;}}
    }
}
