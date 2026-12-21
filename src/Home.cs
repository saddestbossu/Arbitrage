using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Threading.Tasks;
using System.Security.Cryptography;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Web.WebView2.Core;
using System.Diagnostics;
partial class Delo {
 public class Item {
 public string Num,Note,Edited,Opened,Saved,Status,Court,Url;
 public int Zone;
 public List<string> Dates=new List<string>();
 }
 public class Alert {public string Num,Text,Time;}
 public class Settings {
 public bool dark=false,background=true,history=true,remind=true;
 public List<Item> items=new List<Item>();
 public List<Alert> alerts=new List<Alert>();
 public List<string> fired=new List<string>();
 }
 public class Stage {public string meeting{get;set;}public string court{get;set;}}
 public class Meta {public string status{get;set;}public Stage[] stages{get;set;}}
 public class Snapshot { public Meta meta{get;set;}public string[][] links{get;set;}public string[] events{get;set;}public string[] warnings{get;set;}}
 class Hearing {public string day,n,when,court,zone,local;public DateTimeOffset utc;}
 Settings prefs=new Settings();
 WebView2 dash=new WebView2(),down=new WebView2();
 DispatcherTimer pulse=new DispatcherTimer{Interval=TimeSpan.FromSeconds(25)};
 string store,settingsPath,copyTime="",localPdf="";
 bool homeReady,quit,offline,autoStart,canSave=true;
 Snapshot currentData;
 Panel actions;
 const string startName="ArbitrageDesktop2";
 const string runKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 string stamp(){return DateTime.Now.ToString("dd.MM.yyyy HH:mm");}
 Item item(string n){var x=prefs.items.Find(a=>a.Num==n);if(x==null){x=new Item{Num=n};prefs.items.Add(x);}return x;}
 string pathFor(string n){return Path.Combine(store,n.Replace('/','-')+".cache");}
 void writeLocal(string path,string value){
 var bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(value),null,DataProtectionScope.CurrentUser);
 var tmp=path+"."+Guid.NewGuid().ToString("N");File.WriteAllBytes(tmp,bytes);
 if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
 }
 string readLocal(string path){return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser));}
 void persist(){try{if(canSave)writeLocal(settingsPath,json.Serialize(prefs));}catch(Exception x){status("Не удалось сохранить данные: "+x.Message);}}
 int zone(Item x){
 if(x.Zone!=0)return x.Zone;
 var code=x.Num.Split('-')[0];
 if(new[]{"А32","А40","А41","А56","А53","А65"}.Contains(code))return 3;
 if(new[]{"А70","А60","А76","А75","А81","А07","А34","А50"}.Contains(code))return 5;
 return Math.Min(12,Math.Max(2,(int)DateTimeOffset.Now.Offset.TotalHours));
 }
 IEnumerable<Hearing> schedule(){
 foreach(var w in watches){
 var x=item(w.Num);
 foreach(var time in x.Dates.Distinct()){
 var m=Regex.Match(time,@"(\d{2}\.\d{2}\.\d{4})[^\d]+(\d{1,2}:\d\d)");
 DateTime dt;if(!m.Success||!DateTime.TryParseExact(m.Groups[1].Value+" "+m.Groups[2].Value,"dd.MM.yyyy H:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out dt))continue;
 int z=zone(x);var when=new DateTimeOffset(dt,TimeSpan.FromHours(z));
 if(when<DateTimeOffset.Now)continue;
 yield return new Hearing{n=x.Num,day=m.Groups[1].Value,when=time,court=x.Court,zone="UTC+"+z+(x.Zone==0?" · проверьте пояс":""),local=when.Offset==TimeZoneInfo.Local.GetUtcOffset(when.UtcDateTime)?"":"На компьютере "+when.LocalDateTime.ToString("dd.MM HH:mm"),utc=when.ToUniversalTime()};
 }
 }
 }
 void remind(DateTimeOffset now){
 if(!prefs.remind||ending)return;
 foreach(var m in schedule().ToArray()){
 var left=(m.utc-now).TotalMinutes;if(left<=0||left>1440)continue;
 int limit=left<=15?15:left<=60?60:1440;
 string token=m.n+"@"+m.utc.Ticks+"@"+limit;
 if(prefs.fired.Contains(token))continue;
 prefs.fired.Add(token);
 string msg="Заседание через "+(int)Math.Ceiling(left)+" мин. · "+m.when+" · "+m.zone;
 prefs.alerts.Insert(0,new Alert{Num=m.n,Text=msg,Time=stamp()});prefs.alerts=prefs.alerts.Take(100).ToList();
 notice=m.n;log("REMINDER "+limit);if(!test)tray.ShowBalloonTip(9000,"Арбитраж · "+m.n,msg,System.Windows.Forms.ToolTipIcon.Info);
 persist();refreshHome();
 }
 }
 void refreshHome(int page=-1){
 if(!homeReady||ending)return;
 var days=schedule().OrderBy(x=>x.utc).ToList();
 var payload=new{page,items=prefs.items,watch=watches.Select(w=>new{w.Num,w.Last,w.Error,w.News,zone=zone(item(w.Num))}).ToArray(),meet=days,alerts=prefs.alerts,auto=autoStart,background=prefs.background,dark=prefs.dark,history=prefs.history,remind=prefs.remind,checking};
 dash.CoreWebView2.PostWebMessageAsJson(json.Serialize(payload));
 }
 void dashboard(int page=0){
 if(!homeReady)return;show(dash);refreshHome(page);status("Для поиска введите номер дела и нажмите Enter. Закрытие окна и автозапуск настраиваются в «Настройках».");
 }
 void trackQuery(){
 if(!prefs.history||store==null)return;
 var x=item(number);x.Opened=stamp();prefs.items.Remove(x);prefs.items.Insert(0,x);persist();refreshHome();
 }
 void remember(string n,string url,string raw,bool foreground){
 if(!canSave)return;
 try{
 var doc=json.Deserialize<Snapshot>(raw);
 if(doc==null||doc.meta==null||doc.meta.stages==null)return;
 if(!prefs.history&&!watches.Any(w=>w.Num==n)&&!foreground)return;var x=item(n);x.Url=url;x.Status=doc.meta.status;
 x.Court=doc.meta.stages.Select(a=>a.court).FirstOrDefault(c=>!String.IsNullOrEmpty(c))??"";
 if(doc.warnings==null||doc.warnings.Length==0)x.Dates=doc.meta.stages.Select(a=>a.meeting).Where(t=>!String.IsNullOrWhiteSpace(t)).Distinct().ToList();
 if(foreground&&prefs.history){x.Opened=stamp();prefs.items.Remove(x);prefs.items.Insert(0,x);}
 if(prefs.history&&(String.IsNullOrEmpty(x.Saved)||doc.warnings==null||doc.warnings.Length==0)){
 writeLocal(pathFor(n),raw);x.Saved=stamp();
 }
 persist();refreshHome();remind(DateTimeOffset.UtcNow);
 }catch(Exception e){status("Не удалось сохранить копию. "+e.Message);}
 }
 void openSaved(string n){
 var x=item(n);if(!File.Exists(pathFor(n))){status("Копия не найдена. Откройте дело с интернетом.");return;}
 var raw=readLocal(pathFor(n));currentData=json.Deserialize<Snapshot>(raw);
 generation++;auto=false;site.CoreWebView2.Stop();number=box.Text=n;link=x.Url;baseline=json.Serialize(currentData.events);
 offline=true;copyTime=x.Saved;render(raw);status("Локальная копия от "+copyTime+" · для получения новых сведений нажмите «Обновить».");
 }
 void editNote(string n){
 if(String.IsNullOrEmpty(n))return;
 var x=item(n);var win=new Window{Owner=this,Title="Заметка · "+n,Width=510,Height=335,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,Foreground=Foreground};
 var layout=new DockPanel{Margin=new Thickness(15)};win.Content=layout;
 var panel=new WrapPanel();DockPanel.SetDock(panel,Dock.Bottom);layout.Children.Add(panel);
 var field=new TextBox{Text=x.Note??"",FontSize=16,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxLength=30000,Padding=new Thickness(10),Background=Background,Foreground=Foreground};
 layout.Children.Add(field);button(panel,"Сохранить",()=>{x.Note=field.Text.Trim();x.Edited=stamp();persist();refreshHome();win.Close();},true);button(panel,"Отмена",()=>win.Close());
 field.Focus();win.ShowDialog();
 }
 void restore(){Show();WindowState=WindowState.Normal;Activate();}
 void setStartup(){
 if(test)return;
 using(var k=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(runKey)){
 if(autoStart)k.DeleteValue(startName,false);else k.SetValue(startName,"\""+System.Reflection.Assembly.GetExecutingAssembly().Location+"\" --tray");autoStart=!autoStart;}
 }
 void switchTheme(){
 Background=color(prefs.dark?"#0E1C29":"#F2F6F9");Foreground=color(prefs.dark?"#E7F2FA":"#163047");box.Background=Background;box.Foreground=Foreground;info.Foreground=Foreground;
 foreach(var b in flatButtons(Content as Panel)){
 if((string)b.Tag=="primary")continue;
 b.Background=color(prefs.dark?"#20384C":"#FFFFFF");b.Foreground=Foreground;b.BorderBrush=color(prefs.dark?"#36566D":"#CBDBE2");
 }
 if(report.CoreWebView2!=null)report.ExecuteScriptAsync("document.documentElement.classList.toggle('dark',"+(prefs.dark?"true":"false")+")");
 }
 IEnumerable<Button> flatButtons(Panel p){
 if(p==null)yield break;foreach(UIElement child in p.Children){
 if(child is Button)yield return (Button)child;
 var panel=child as Panel;if(child is ScrollViewer)panel=((ScrollViewer)child).Content as Panel;
 if(panel!=null)foreach(var b in flatButtons(panel))yield return b;
 }
 }
 void homeCommand(string message){
 var bits=message.Split('|');var cmd=bits[0];var n=bits.Length>1?normalize(bits[1]):"";
 var w=watches.Find(x=>x.Num==n);
 switch(cmd){
 case "dark":prefs.dark=!prefs.dark;switchTheme();break;
 case "history":prefs.history=!prefs.history;break;
 case "background":prefs.background=!prefs.background;break;
 case "remind":prefs.remind=!prefs.remind;break;
 case "auto":setStartup();break;
 case "zone":int z;if(w!=null&&bits.Length==3&&int.TryParse(bits[2],out z)&&z>=2&&z<=12)item(n).Zone=z;break;
 case "clearalerts":prefs.alerts.Clear();break;
 case "clear":
 if(MessageBox.Show(this,"Удалить историю и сохранённые снимки дел? Заметки, отслеживание и скачанные файлы сохранятся.","Арбитраж",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 foreach(var a in prefs.items){if(normalize(a.Num)==a.Num&&a.Num!="")File.Delete(pathFor(a.Num));a.Saved=a.Opened=null;}
 prefs.items.RemoveAll(a=>String.IsNullOrEmpty(a.Note)&&!watches.Any(b=>b.Num==a.Num));break;
 case "exit":Dispatcher.BeginInvoke(new Action(()=>{quit=true;Close();}));return;
 case "open":if(w!=null)openWatch(w);else if(n!=""){box.Text=n;search();}return;
 case "offline":if(n!="")openSaved(n);return;
 case "note":Dispatcher.BeginInvoke(new Action(()=>editNote(n)));return;
 case "remove":if(w!=null){watches.Remove(w);save();draw();sync();}break;
 case "seen":if(w!=null){w.News.Clear();save();draw();sync();}break;
 case "check":checkAll();return;
 }
 persist();refreshHome();
 }
 async Task initHome(CoreWebView2Environment env,CoreWebView2ControllerOptions opts){
 store=test?Path.GetFullPath("test-v2"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ArbitrTyumen","v2");
 Directory.CreateDirectory(store);settingsPath=Path.Combine(store,"preferences.bin");
 try{if(File.Exists(settingsPath))prefs=json.Deserialize<Settings>(readLocal(settingsPath));}
 catch{canSave=false;status("Локальные настройки не прочитаны. Исходный файл сохранён.");}
 if(!test)using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(runKey)){autoStart=k!=null&&k.GetValue(startName)!=null;}
 await dash.EnsureCoreWebView2Async(env,opts);
 dash.CoreWebView2.NavigationStarting+=(s,e)=>{if(!e.Uri.StartsWith("data:text/html")&&e.Uri!="about:blank")e.Cancel=true;};
 dash.CoreWebView2.WebMessageReceived+=(s,e)=>{if(e.Source!="about:blank")return;try{var msg=e.TryGetWebMessageAsString();Dispatcher.BeginInvoke(new Action(()=>{try{homeCommand(msg);}catch(Exception ex){status(ex.Message);refreshHome();}}));}catch(Exception x){status(x.Message);refreshHome();}};
 dash.NavigationCompleted+=(s,e)=>{homeReady=e.IsSuccess;log("HOME "+homeReady+" "+e.WebErrorStatus);refreshHome();};
 var trayMenu=new System.Windows.Forms.ContextMenuStrip();
 trayMenu.Items.Add("Открыть Арбитраж",null,(s,e)=>restore());
 trayMenu.Items.Add("Проверить все дела",null,(s,e)=>checkAll());
 trayMenu.Items.Add("Выход",null,(s,e)=>{quit=true;Close();});
 tray.ContextMenuStrip=trayMenu;tray.Visible=!test;tray.Text="Арбитраж 2.0";
 pulse.Tick+=(s,e)=>{if(!ending)remind(DateTimeOffset.UtcNow);};pulse.Start();
 show(dash);switchTheme();dash.NavigateToString(resource("home"));
 if(!test&&args.Contains("--tray"))Hide();
 }
}



