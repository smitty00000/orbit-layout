using System;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Reflection;
sealed partial class Orbit {
 [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
 public static void RunHidden(){
  uint baseline=GetClipboardSequenceNumber();
  int end;var text="prefix ghbdtn";
  using(var box=new TextBox()){
   box.Text=text+" suffix";box.SelectionStart=text.Length;
   var h=box.Handle;box.SelectionStart=text.Length;
   DirectTest.Expect(NativeMatch(h,"ghbdtn",out end)==Verification.Ready && end==text.Length,"verified suffix with prefix and tail");
   DirectTest.Expect(NativeMatch(h,"wrong",out end)==Verification.Mismatch,"different text rejected");
   box.Select(2,3);DirectTest.Expect(NativeMatch(h,"ghbdtn",out end)==Verification.Mismatch,"existing selection rejected");
   box.SelectionStart=text.Length;box.SelectionLength=0;
   box.ReadOnly=true;DirectTest.Expect(NativeMatch(h,"ghbdtn",out end)==Verification.Unsupported,"read-only blocked");
   box.ReadOnly=false;box.UseSystemPasswordChar=true;DirectTest.Expect(NativeMatch(box.Handle,"ghbdtn",out end)==Verification.Protected,"protected edit blocked");
   box.UseSystemPasswordChar=false;box.Multiline=true;box.Text="первый\r\n"+text;box.SelectionStart=box.TextLength;
   DirectTest.Expect(NativeMatch(box.Handle,"ghbdtn",out end)==Verification.Ready,"multiline text");
   box.Text="привет мир";box.SelectionStart=box.TextLength;
   DirectTest.Expect(NativeMatch(box.Handle,box.Text,out end)==Verification.Ready,"Unicode");
   DirectTest.Expect(NativeMatch(box.Handle,"55555555555555555555",out end)==Verification.Mismatch,"out of bounds rejected");
   box.Text=new string('a',12000);box.SelectionStart=box.TextLength;
   DirectTest.Expect(NativeMatch(box.Handle,box.Text,out end)==Verification.Ready,"12000 characters");
  }
  DirectTest.Expect(GetClipboardSequenceNumber()==baseline,"clipboard sequence unchanged");
  bool clean=true;
  foreach(var type in typeof(Orbit).Assembly.GetTypes())foreach(var m in type.GetMethods(BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public)){
   var a=Attribute.GetCustomAttribute(m,typeof(DllImportAttribute)) as DllImportAttribute;
   if(a!=null && a.EntryPoint.Contains("Clipboard") && a.EntryPoint!="GetClipboardSequenceNumber")clean=false;
  }
  DirectTest.Expect(clean,"no clipboard data API");
 }
}
class DirectTest {
 public static void Expect(bool ok,string label){Console.WriteLine((ok?"PASS ":"FAIL ")+label);if(!ok)Environment.ExitCode=1;}
 [STAThread]static void Main(){Orbit.RunHidden();}
}

