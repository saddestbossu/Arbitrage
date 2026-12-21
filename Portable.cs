using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using System.Threading.Tasks;
[assembly:AssemblyTitle("Арбитраж")]
[assembly:AssemblyProduct("Арбитраж 2.0")]
[assembly:AssemblyVersion("2.0.1.0")]
class Portable {
 const string title="Арбитраж";
 const string runtime="Microsoft.WebView2.FixedVersionRuntime.159.0.4402.70.x64";
 static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ArbitrTyumen");
 static string dest=Path.Combine(root,"159.0.4402.70-v2.0.1");
 static string app=Path.Combine(dest,title+".exe");
 static void unpack(string folder,string file){
 using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream(file))
 using(var output=File.Create(Path.Combine(folder,file)))input.CopyTo(output);
 }
 static void run(string tool,string args,string cwd){
 var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,tool),args){WorkingDirectory=cwd,UseShellExecute=false,CreateNoWindow=true};
 using(var p=Process.Start(start)){p.WaitForExit();if(p.ExitCode!=0)throw new IOException(tool+" ("+p.ExitCode+")");}
 }
 static bool exists(){return File.Exists(app)&&File.Exists(Path.Combine(dest,runtime,"msedgewebview2.exe"));}
 static void prepare(){
 var folder=Path.Combine(root,Guid.NewGuid().ToString("N"));
 Directory.CreateDirectory(folder);
 foreach(string f in new[]{"runtime.cab","Microsoft.Web.WebView2.Core.dll","Microsoft.Web.WebView2.Wpf.dll","WebView2Loader.dll","LICENSE.txt","NOTICE.txt",title+".exe"})unpack(folder,f);
 run("expand.exe","runtime.cab -F:* .",folder);
 File.Delete(Path.Combine(folder,"runtime.cab"));
 if(!File.Exists(Path.Combine(folder,runtime,"msedgewebview2.exe")))throw new IOException("Не удалось распаковать браузер.");
 run("icacls.exe",runtime+" /grant *S-1-15-2-1:(OI)(CI)(RX) *S-1-15-2-2:(OI)(CI)(RX)",folder);
 try{Directory.Move(folder,dest);}catch(IOException){if(!exists())throw;}
 }
 static void launch(){var args=Environment.GetCommandLineArgs();string number=args.Length==2&&System.Text.RegularExpressions.Regex.IsMatch(args[1],@"^[АAаa][0-9]{2,3}-[0-9]{1,9}/[0-9]{4}$")?args[1]:"";Process.Start(new ProcessStartInfo(app){Arguments=number,WorkingDirectory=dest,UseShellExecute=false});}
 [STAThread]static void Main(){
 Application.EnableVisualStyles();
 try{
 if(exists()){launch();return;}
 var form=new Form{Text=title,Width=480,Height=155,StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,ControlBox=false};
 form.Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);form.Controls.Add(new Label{Text="Первый запуск. Распаковываем встроенный браузер…",AutoSize=true,Left=24,Top=24});
 form.Controls.Add(new ProgressBar{Left=24,Width=410,Top=58,Style=ProgressBarStyle.Marquee});
 form.Shown+=async(s,e)=>{try{await Task.Run((Action)prepare);launch();}catch(Exception x){MessageBox.Show("Не удалось запустить приложение. Проверьте свободное место на диске. "+x.Message,title);}finally{form.Close();}};
 Application.Run(form);
 }catch(Exception x){MessageBox.Show(x.Message,title);}
 }
}










