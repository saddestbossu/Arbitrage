using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Web.WebView2.Core;
partial class Delo {
 public class Watch {
  public string Num,Url,Last,Error; public bool Paged;
  public List<string> Seen=new List<string>();
  public List<string> News=new List<string>();
 }
 List<Watch> watches=new List<Watch>();
 JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=16000000};
 WebView2 monitor=new WebView2();
 DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromMinutes(30)};
 System.Windows.Forms.NotifyIcon tray=new System.Windows.Forms.NotifyIcon{Icon=System.Drawing.SystemIcons.Information,Text="Арбитраж"};
 WrapPanel watchRow=new WrapPanel{Margin=new Thickness(15,0,10,0)};
 string db,baseline,notice="";
 bool checking,ending;
 Watch current(){return watches.FirstOrDefault(w=>w.Num==number);}
 void save(){
 try{var tmp=db+".tmp";File.WriteAllText(tmp,json.Serialize(watches));if(File.Exists(db))File.Replace(tmp,db,null);else File.Move(tmp,db);}
 catch(Exception e){status("Не удалось сохранить список дел. "+e.Message);}
 }
 void draw(){
 watchRow.Children.Clear();
 watchRow.Children.Add(new TextBlock{Text="Отслеживаемые",Margin=new Thickness(5,12,10,0),FontWeight=FontWeights.SemiBold});
 if(watches.Count==0)watchRow.Children.Add(new TextBlock{Text="Откройте дело и нажмите «Отслеживать».",Margin=new Thickness(4,12,0,0)});
 else button(watchRow,checking?"Проверяем…":"Проверить все",()=>checkAll());
 foreach(var entry in watches){
 var w=entry;var count=w.News.Count;
 button(watchRow,w.Num+(count>0?"  • +"+count:"")+(String.IsNullOrEmpty(w.Error)?"":"  ⚠"),()=>openWatch(w),count>0);
 var chip=(Button)watchRow.Children[watchRow.Children.Count-1];
 var menu=new ContextMenu();var remove=new MenuItem{Header="Снять с отслеживания"};
 remove.Click+=(sender,e)=>{watches.Remove(w);save();draw();sync();};
 menu.Items.Add(remove);chip.ContextMenu=menu;
 chip.ToolTip="Проверено: "+w.Last+"\n"+w.Error+"\nКаждые 30 минут, пока программа запущена. Правая кнопка — снять с отслеживания";
 }
 tray.Visible=!ending&&!test;refreshHome();if(homeReady)switchTheme();
 }
 void openWatch(Watch w){
 if(!ready||!watches.Contains(w))return;
 restore();
 box.Text=w.Num;number=w.Num;generation++;auto=false;site.CoreWebView2.Stop();snap=link="";show(site);status("Загружаем "+w.Num+"…");site.CoreWebView2.Navigate(w.Url);
 }
 string key(string t){
 using(var h=System.Security.Cryptography.SHA256.Create())return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(Regex.Replace(t,@"\s+"," ").Trim())));
 }
 void merge(Watch w,string[] rows,bool first){
 if(rows==null||rows.Length==0){w.Error="Нет доступной хронологии. Откройте карточку для проверки.";save();draw();return;}
 int added=0;var counts=new Dictionary<string,int>();
 foreach(string row in rows){
 var k=key(row);if(!counts.ContainsKey(k))counts[k]=0;k+="."+(++counts[k]);
 if(w.Seen.Contains(k))continue;
 w.Seen.Add(k);if(!first){w.News.Add(row);added++;}
 }
 w.Last=DateTime.Now.ToString("dd.MM.yyyy HH:mm");w.Error="";save();draw();
 if(added>0){
 notice=w.Num;log("NEW "+added);
 if(!test)tray.ShowBalloonTip(9000,"Арбитраж · "+w.Num,"Новых или изменённых записей: "+added+". Нажмите, чтобы открыть дело.",System.Windows.Forms.ToolTipIcon.Info);
 }
 if(current()==w)sync();
 }
 void mergePages(Watch w,string[] rows,string[] first,string[] issues){
 if(rows==null||rows.Length==0){w.Error="КАД не передала хронологию";save();draw();return;}
 if(!w.Paged){
 merge(w,first,false);merge(w,rows,true);w.Paged=issues.Length==0;
 }else merge(w,rows,false);
 if(issues.Length>0)w.Error=String.Join(" · ",issues);
 save();draw();sync();
 }
 void sync(){
 if(!ready||snap=="")return;
 var w=current();report.CoreWebView2.PostWebMessageAsJson(json.Serialize(new{active=w!=null,news=w==null?new List<string>():w.News,last=w==null?"":w.Last,error=w==null?"":w.Error}));
 }
 void toggle(){
 if(link==""||snap=="")return;var w=current();
 if(w!=null){watches.Remove(w);save();draw();sync();status("Отслеживание "+number+" отключено.");return;}
 var rows=json.Deserialize<string[]>(baseline);
 if(rows==null||rows.Length==0){status("Хронология ещё не загрузилась. Обновите карточку и повторите.");return;}
 w=new Watch{Num=number,Url=link,Paged=true};watches.Add(w);merge(w,rows,true);
 status("Дело добавлено. Проверка каждые 30 минут, пока приложение открыто или свёрнуто.");
 }
 bool sessionStarted; async Task navigateMonitor(string url){
 var done=new TaskCompletionSource<bool>();
 EventHandler<CoreWebView2NavigationCompletedEventArgs> handler=(s,e)=>done.TrySetResult(e.IsSuccess);
 monitor.NavigationCompleted+=handler;
 try{
 monitor.CoreWebView2.Navigate(url);
 await Task.WhenAny(done.Task,Task.Delay(30000));
 if(!done.Task.IsCompleted||!done.Task.Result)throw new Exception("Нет ответа КАД");
 }finally{monitor.NavigationCompleted-=handler;}
 }
 async Task scan(Watch w){
 if(!sessionStarted){
 await navigateMonitor(home+"Version/Change?mode=Full&returnUrl=%2F");
 await Task.Delay(2300);sessionStarted=true;
 }
 await navigateMonitor(w.Url);
 for(int i=0;i<20&&!ending;i++){
 await Task.Delay(600);
 if(json.Deserialize<string[]>(await monitor.ExecuteScriptAsync(numbersJS)).Contains(w.Num))break;
 }
 if(ending)return;
 if(test)log(await monitor.ExecuteScriptAsync("document.title+' '+document.body.innerText.slice(0,100)"));
 if(!json.Deserialize<string[]>(await monitor.ExecuteScriptAsync(numbersJS)).Contains(w.Num)){sessionStarted=false;throw new Exception("Откройте дело по номеру. КАД требует проверку или не вернула карточку.");}
 var count=int.Parse(await monitor.ExecuteScriptAsync("document.querySelectorAll('.js-chrono-item-header .js-collapse').length"));
 for(int k=0;k<count;k++){
 if(ending||!watches.Contains(w))return;
 await monitor.ExecuteScriptAsync("(()=>{let a=document.querySelectorAll('.js-chrono-item-header .js-collapse')["+k+"];if(a&&/ознакомиться с полной хронологией/i.test(a.title)&&!a.closest('.b-chrono-item-header-expanded'))a.click()})()");
 await Task.Delay(650);
 }
 var id=Guid.NewGuid().ToString("N");var deadline=DateTime.UtcNow.AddMinutes(6);
 if(await monitor.ExecuteScriptAsync(collector(id,false))!="true")throw new Exception("Не удалось прочитать хронологию КАД");
 while(watches.Contains(w)&&!ending){
 await Task.Delay(450);if(DateTime.UtcNow>deadline)throw new Exception("Превышено время загрузки. Повторите проверку.");if(test)log(await monitor.ExecuteScriptAsync("window.__arbTask?.progress"));
 var result=await monitor.ExecuteScriptAsync("window.__arbTask?.id==='"+id+"'?(__arbTask.tick?.(),__arbTask.done):null");
 if(result=="null")throw new Exception("КАД изменила страницу");
 if(result!="true")continue;
 var rows=json.Deserialize<string[]>(await monitor.ExecuteScriptAsync("__arbTask.data.events"));
 var first=json.Deserialize<string[]>(await monitor.ExecuteScriptAsync("__arbTask.data.first"));
 var issues=json.Deserialize<string[]>(await monitor.ExecuteScriptAsync("__arbTask.data.warnings"));
 if(watches.Contains(w)&&!ending){log("SCAN "+rows.Length);remember(w.Num,w.Url,await monitor.ExecuteScriptAsync("__arbTask.data"),false);mergePages(w,rows,first,issues);}
 if(issues.Length>0)throw new Exception(String.Join(" · ",issues));return;
 }
 }
 async void checkAll(){
 if(checking||ending||!ready||watches.Count==0)return;
 checking=true;draw();int failed=0;
 try{foreach(var w in watches.ToArray()){
 if(ending)return;if(!watches.Contains(w))continue;
 try{await scan(w);}catch(Exception x){if(ending)return;w.Error=x.Message;failed++;log(x.Message);save();}
 }}finally{checking=false;if(!ending){draw();sync();status("Проверка "+DateTime.Now.ToString("HH:mm")+" · непрочитанных записей: "+watches.Sum(w=>w.News.Count)+(failed>0?" · не удалось проверить: "+failed+". Наведите на ⚠.":""));}}
 }
 async Task startWatch(CoreWebView2Environment env,CoreWebView2ControllerOptions opts){
 db=test?Path.GetFullPath("watch-test.json"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ArbitrTyumen","watches.json");
 if(!test&&File.Exists(db))watches=json.Deserialize<List<Watch>>(File.ReadAllText(db)).Where(w=>w.Num==normalize(w.Num)&&Regex.IsMatch(w.Url,@"^https://kad\.arbitr\.ru/Card/[a-f0-9-]{36}/?$",RegexOptions.IgnoreCase)).ToList();
 await monitor.EnsureCoreWebView2Async(env,opts);
 monitor.CoreWebView2.NewWindowRequested+=(s,e)=>e.Handled=true;
 monitor.CoreWebView2.DownloadStarting+=(s,e)=>e.Cancel=true;
 monitor.CoreWebView2.NavigationStarting+=(s,e)=>{if(!e.Uri.StartsWith(home,StringComparison.OrdinalIgnoreCase))e.Cancel=true;};
 tray.BalloonTipClicked+=(s,e)=>{var w=watches.FirstOrDefault(a=>a.Num==notice);if(w!=null)openWatch(w);};
 tray.DoubleClick+=(s,e)=>restore();
 report.NavigationCompleted+=(s,e)=>{if(e.IsSuccess&&snap!=""){if(pendingData!=""){report.CoreWebView2.PostWebMessageAsJson("{\"payload\":"+pendingData+"}");pendingData="";}sync();}};
 report.CoreWebView2.WebMessageReceived+=(s,e)=>{
 if(e.Source!="about:blank"||snap=="")return;
 string cmd=e.TryGetWebMessageAsString();log("ACTION "+cmd);
 if(cmd.StartsWith("search:")&&normalize(cmd.Substring(7))!=""){box.Text=cmd.Substring(7);search();return;}
 if(offline&&new[]{"judges","acts","code","submit","electronic","login"}.Contains(cmd)){original();return;}switch(cmd){
 case "login":show(site);site.ExecuteScriptAsync("document.querySelector('a[href$=\"#login\"]')?.click()");break;
 case "judges":show(site);site.ExecuteScriptAsync("document.querySelector('.case_judges a,.case_judges')?.click()");break;
 case "acts":show(site);site.ExecuteScriptAsync("document.querySelector('.case_acts a,.case_acts')?.click()");break;
 case "electronic":show(site);site.ExecuteScriptAsync("document.querySelector('.js-case-chrono-button--ed')?.click()");break;
 case "track":toggle();break;
 case "seen":var w=current();if(w!=null){w.News.Clear();save();draw();sync();}break;
 case "check":checkAll();break;
 case "pdf":pdf();break;
 case "note":Dispatcher.BeginInvoke(new Action(()=>editNote(number)));break;case "bundle":Dispatcher.BeginInvoke(new Action(bundle));break;case "card":original();break;case "advanced":advancedSearch();break;
 case "print":Dispatcher.BeginInvoke(new Action(()=>{try{report.CoreWebView2.ShowPrintUI();log("PRINT UI OK");}catch(Exception x){status(x.Message);}}));break;
 case "code":show(site);site.ExecuteScriptAsync("document.querySelector('.js-case-secret-link,.case-secret a')?.click()");status("Введите код доступа на странице КАД. Может потребоваться вход.");break;
 case "submit":show(site);site.ExecuteScriptAsync("document.querySelector('.case-myarbitr a')?.click()");status("Подача документов через КАД. Для отправки потребуется авторизация.");break;
 }
 };
 draw();timer.Tick+=(s,e)=>checkAll();timer.Start();if(!test)checkAll();
 }
}










