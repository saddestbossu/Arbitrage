using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Diagnostics;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Web.WebView2.Core;
partial class Delo:Window {
 const string home="https://kad.arbitr.ru/";
 WebView2 site=new WebView2(), report=new WebView2();
 TextBox box=new TextBox{Width=235,FontSize=19,Padding=new Thickness(10,6,10,6)};
 TextBlock info=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(20,8,20,12)};
 Grid body=new Grid();
 string dir=Path.Combine(Path.GetTempPath(),"Delo-"+Guid.NewGuid()),number="",link="",snap="";
 int generation=0; bool ready=false,auto=false,reading=false;
 string[] args=Environment.GetCommandLineArgs();
 bool test{get{
#if CHECK
 return args.Length>2 && args[1]=="--check";
#else
 return false;
#endif
}}
 void log(string s){if(test)File.AppendAllText("check.log",DateTime.Now+" "+s+"\r\n");}
 static Brush color(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
 static string resource(string n){using(var r=new StreamReader(typeof(Delo).Assembly.GetManifestResourceStream(n)))return r.ReadToEnd();}
 static string normalize(string n){n=Regex.Replace(n,@"[‐‑‒–—−]","-");n=Regex.Replace(n.ToUpperInvariant().Replace('A','А'),@"[\s№]","");if(Regex.IsMatch(n,@"^[0-9]+/"))n="А70-"+n;return Regex.IsMatch(n,@"^(?:А[0-9]{2,3}|СИП)-[0-9]{1,9}/[12][0-9]{3}$")?n:"";}
 void status(string s){info.Text=s;log(s);}
 void button(Panel p,string label,Action a,bool main=false){var b=new Button{Tag=main?"primary":"plain",Content=label,Padding=new Thickness(14,8,14,8),Margin=new Thickness(4),Background=color(main?"#006C64":"#FFFFFF"),Foreground=color(main?"White":"#17374B"),BorderBrush=color("#CBDBE2"),Cursor=Cursors.Hand};b.Click+=(o,e)=>{try{a();}catch(Exception x){status(x.Message);}};p.Children.Add(b);}
 void show(UIElement x){if(actions!=null)actions.Visibility=x==dash?Visibility.Collapsed:Visibility.Visible;foreach(UIElement v in body.Children)v.Visibility=v==x?Visibility.Visible:Visibility.Collapsed;}
 WebView2 viewer=new WebView2();
 DockPanel preview=new DockPanel();
 UIElement origin;
 string selectedUrl="";
 async void adjacent(int step){
 if(snap==""){status("Сначала сформируйте сводку.");return;}
 int g=generation;
 try{
 string script=@"(()=>{let files=[...document.querySelectorAll('#filesList a')];let i=files.findIndex(a=>a.href==="+System.Web.HttpUtility.JavaScriptStringEncode(selectedUrl,true)+@");if(!files.length)return false;files[i<0?0:(i+files.length+"+step+@")%files.length].click();return true})()";
 string result=await report.ExecuteScriptAsync(script);
 if(g==generation&&result!="true")status("Нет других файлов в сводке.");
 }catch(Exception x){status(x.Message);}
 }
 bool allowed(Uri u){return u!=null&&u.Scheme=="https"&&(u.Host=="arbitr.ru"||u.Host.EndsWith(".arbitr.ru",StringComparison.OrdinalIgnoreCase));}
 bool isFile(Uri u){return allowed(u)&&Regex.IsMatch(u.AbsolutePath,@"pdfdocument|/document/|/download/|/attachment|/file/|\.(pdf|docx?|xlsx?|rtf|txt|jpg|jpeg|png|tiff?|zip|rar|7z|xml|mp3|wav|mp4)$",RegexOptions.IgnoreCase);}
 void openDoc(Uri u,UIElement from){
 if(!allowed(u)){status("Ссылка вне сайта арбитражных судов.");return;}
 if(from==report&&tryLocal(u))return;if(from!=preview)origin=from;
 selectedUrl=u.AbsoluteUri;show(preview);status("Загружаем сведения…");
 viewer.CoreWebView2.Navigate(u.AbsoluteUri);
 }
 void back(){show(origin??site);status("Вернулись к делу "+number);}
 void files(){
 if(snap==""){status("Сначала откройте дело и сформируйте сводку.");return;}
 show(report);report.ExecuteScriptAsync("document.querySelector('#filesBtn')?.click();document.querySelector('nav')?.scrollIntoView()");
 status("Файлы из загруженной части КАД. Для просмотра нажмите на название.");
 }
 void initViewer(){
 var bar=new WrapPanel{Margin=new Thickness(12,0,0,5)};
 button(bar,"← Назад к делу",back,true);
 button(bar,"← Назад по ссылкам",()=>{if(viewer.CanGoBack)viewer.GoBack();else back();});button(bar,"Все файлы",files);button(bar,"← Предыдущий",()=>adjacent(-1));button(bar,"Следующий →",()=>adjacent(1));
 button(bar,"Повторить загрузку",()=>viewer.Reload());
 button(bar,"Печать",()=>viewer.CoreWebView2.ShowPrintUI());
 DockPanel.SetDock(bar,Dock.Top);preview.Children.Add(bar);preview.Children.Add(viewer);body.Children.Add(preview);
 }
 void connectViewer(){
 viewer.CoreWebView2.NavigationStarting+=(o,a)=>{if(localPdf!=""&&a.Uri==localPdf)return;Uri u;if(!Uri.TryCreate(a.Uri,UriKind.Absolute,out u)||!allowed(u))a.Cancel=true;};
 viewer.CoreWebView2.NewWindowRequested+=(o,a)=>{a.Handled=true;Uri u;if(Uri.TryCreate(a.Uri,UriKind.Absolute,out u)&&allowed(u))openDoc(u,preview);};
 viewer.CoreWebView2.DownloadStarting+=(o,a)=>{if(preview.IsVisible)status("КАД передала файл для скачивания. Выберите место сохранения либо отмените загрузку.");};
 viewer.CoreWebView2.WebResourceResponseReceived+=(o,a)=>{if(test&&a.Response.Headers.Contains("Content-Type"))log(a.Response.StatusCode+" "+a.Response.Headers.GetHeader("Content-Type"));};
 viewer.NavigationCompleted+=(o,a)=>{if(preview.IsVisible)status(a.IsSuccess?"Просмотр · "+number+"   —   для возврата нажмите «Назад к делу».":"Не удалось открыть ссылку. Проверьте доступ или повторите загрузку.");};
 }
 Delo(){
 Title="Арбитраж 2.0";var mark=System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);tray.Icon=mark;Icon=System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(mark.Handle,Int32Rect.Empty,System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());Width=1190;Height=830;MinWidth=740;MinHeight=520;WindowStartupLocation=WindowStartupLocation.CenterScreen;Background=color("#F2F6F9");Foreground=color("#163047");FontFamily=new FontFamily("Segoe UI");FontSize=15;
 var root=new DockPanel();Content=root;var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);root.Children.Add(body);
 var line=new WrapPanel{Margin=new Thickness(15,12,10,0)};top.Children.Add(line);
 line.Children.Add(new Image{Source=Icon,Width=32,Height=32,Margin=new Thickness(0,4,4,0)});line.Children.Add(new TextBlock{Text="Арбитраж 2.0",FontSize=21,FontWeight=FontWeights.SemiBold,Margin=new Thickness(4,6,32,0)});button(line,"Главная",()=>dashboard());line.Children.Add(box);box.KeyDown+=(s,e)=>{if(e.Key==Key.Enter)search();};
 button(line,"Найти дело →",search,true);button(line,"Расширенный поиск",advancedSearch);button(line,"Настройки",()=>dashboard(5));button(line,"КАД ↗",()=>{var n=normalize(box.Text);if(n==""){status("Введите полный номер дела с годом.");return;}Clipboard.SetText(n);Process.Start(n==number&&link!=""?link:home);});
 var row=new WrapPanel{Margin=new Thickness(15,4,0,0)};actions=row;top.Children.Add(row);
 button(row,"Вставить ссылку КАД",()=>{
 Uri u;var n=normalize(box.Text);
 if(!ready||n==""||!Uri.TryCreate(Clipboard.GetText().Trim(),UriKind.Absolute,out u)||u.Scheme!="https"||u.Host!="kad.arbitr.ru"||!Regex.IsMatch(u.AbsolutePath,@"^/Card/[a-f0-9-]{36}/?$",RegexOptions.IgnoreCase)){status("Введите номер дела и скопируйте ссылку вида https://kad.arbitr.ru/Card/…");return;}
 generation++;auto=false;number=n;link=snap="";show(site);site.CoreWebView2.Navigate(home+u.AbsolutePath.TrimStart('/'));status("Загружаем карточку. Если КАД запросит код, введите его на странице.");});
 button(row,"Карточка КАД",()=>{if(number!="")original();else advancedSearch();});button(row,"Сводка и вкладки",()=>{if(snap!="")show(report);else read();});button(row,"Файлы",files,true);button(row,"Обновить",()=>{if(offline&&report.IsVisible){box.Text=number;search();return;}if(ready&&advanced.IsVisible){finder.Reload();return;}if(ready&&cardUrl(site.Source)){generation++;show(site);snap="";site.Reload();}else search();});button(row,"Сохранить отчёт PDF",()=>pdf());var watchScroll=new ScrollViewer{MaxHeight=104,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=watchRow};top.Children.Add(watchScroll);top.Children.Add(info);
 initAdvanced();body.Children.Add(dash);body.Children.Add(down);body.Children.Add(monitor);body.Children.Add(site);body.Children.Add(report);initViewer();
 var intro=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};body.Children.Add(intro);
 intro.Children.Add(new TextBlock{Text="Арбитражные дела по всей России",FontSize=28,FontWeight=FontWeights.SemiBold});intro.Children.Add(new TextBlock{Text="Введите полный номер, например А70-12345/2026, и нажмите Enter.\nДля Тюменской области можно указать только номер и год.",FontSize=18,Margin=new Thickness(0,14,0,70)});
 show(intro);bool initialized=false;Loaded+=async(s,e)=>{if(initialized)return;initialized=true;box.Focus();try{
 var env=await CoreWebView2Environment.CreateAsync(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Microsoft.WebView2.FixedVersionRuntime.159.0.4402.70.x64"),dir);var opts=env.CreateCoreWebView2ControllerOptions();opts.IsInPrivateModeEnabled=true;await site.EnsureCoreWebView2Async(env,opts);await report.EnsureCoreWebView2Async(env,opts);await viewer.EnsureCoreWebView2Async(env,opts);connectViewer();await finder.EnsureCoreWebView2Async(env,opts);connectAdvanced();
 site.CoreWebView2.NewWindowRequested+=(o,a)=>{a.Handled=true;Uri u;if(!Uri.TryCreate(a.Uri,UriKind.Absolute,out u)||u.Scheme!="https")return;if(isFile(u)||u.AbsolutePath.StartsWith("/SideCard/",StringComparison.OrdinalIgnoreCase)){openDoc(u,site);return;}if(u.Host=="kad.arbitr.ru"&&u.AbsolutePath.StartsWith("/Card/",StringComparison.OrdinalIgnoreCase))site.Source=u;else Process.Start(u.AbsoluteUri);};
 site.CoreWebView2.NavigationStarting+=(o,a)=>{Uri u;if(Uri.TryCreate(a.Uri,UriKind.Absolute,out u)&&isFile(u)){a.Cancel=true;Dispatcher.BeginInvoke(new Action(()=>openDoc(u,site)));return;}offline=false;link="";snap="";if(!a.Uri.StartsWith(home,StringComparison.OrdinalIgnoreCase)){a.Cancel=true;if(a.Uri.StartsWith("https://"))Process.Start(a.Uri);}};
 site.NavigationCompleted+=loaded; ready=true;status("Источник — kad.arbitr.ru   •   Для поиска нужен интернет.");
 report.CoreWebView2.NewWindowRequested+=(o,a)=>{a.Handled=true;Uri u;if(Uri.TryCreate(a.Uri,UriKind.Absolute,out u)&&allowed(u)){if(u.GetLeftPart(UriPartial.Path)==link)original();else openDoc(u,report);}};
 downloadOptions=opts;await initHome(env,opts);await startWatch(env,opts);if(!test&&args.Length==2&&normalize(args[1])!=""){box.Text=args[1];search();}
#if CHECK
 if(test){
 watches=json.Deserialize<System.Collections.Generic.List<Watch>>(File.ReadAllText("test-watches.json"));draw();checkAll();while(checking)await Task.Delay(500);log("STATE "+watches[0].Last+" "+watches[0].Error);quit=true;Close();}
#endif
 }catch(Exception x){status("Не удалось запустить WebView2. Используйте кнопку открытия КАД в браузере. "+x.Message);}};
 Closing+=(s,e)=>{if(!quit&&homeReady&&prefs.background){e.Cancel=true;Hide();if(!test)tray.ShowBalloonTip(2500,"Арбитраж 2.0","Работа продолжается в фоне. Для выхода используйте меню этого значка.",System.Windows.Forms.ToolTipIcon.Info);}};
 Closed+=(s,e)=>{ending=true;pulse.Stop();dash.Dispose();down.Dispose();timer.Stop();tray.Dispose();finder.Dispose();monitor.Dispose();site.Dispose();report.Dispose();viewer.Dispose();for(int k=0;k<12;k++){try{Directory.Delete(dir,true);break;}catch{System.Threading.Thread.Sleep(120);}}};
 }
 void original(){if(offline){box.Text=number;search();}else show(site);} void search(){
 if(!ready){status("Дождитесь запуска WebView2 или откройте КАД в браузере.");return;}
 generation++;site.CoreWebView2.Stop();number=normalize(box.Text);auto=false;snap=link="";show(null);
 if(number==""){dashboard();status("Проверьте номер. Пример — А70-12345/2026.");return;}
 box.Text=number;trackQuery();status("Открываем картотеку…");auto=true;show(site);site.CoreWebView2.Navigate(home+"Version/Change?mode=Full&returnUrl=%2F");
 }
 async void loaded(object sender,CoreWebView2NavigationCompletedEventArgs e){
 int g=generation;
 try{
 if(!e.IsSuccess){if(e.WebErrorStatus!=CoreWebView2WebErrorStatus.OperationCanceled&&number!=""&&store!=null&&File.Exists(pathFor(number))){openSaved(number);return;}if(e.WebErrorStatus!=CoreWebView2WebErrorStatus.OperationCanceled)status("КАД не загрузилась. Проверьте сеть и нажмите «Обновить». "+e.WebErrorStatus);return;}
 if(site.Source==null||site.Source.Host!="kad.arbitr.ru"||(number==""&&chosen==""))return;
 log(site.Source.ToString());
 if(site.Source.AbsolutePath.StartsWith("/Card/",StringComparison.OrdinalIgnoreCase)){auto=false;await Task.Delay(1800);if(g!=generation)return;
if(site.Source.Host!="kad.arbitr.ru")return;
var names=json.Deserialize<string[]>(await site.ExecuteScriptAsync(numbersJS));log("NUMBERS "+string.Join(",",names));
if(g!=generation)return;
if(chosen==site.Source.AbsolutePath&&number==""){number=names.Select(normalize).FirstOrDefault(x=>x!="")??"";box.Text=number;if(number==""){status("Для этого формата номера открыта исходная карточка КАД.");return;}}
chosen="";
string count=await site.ExecuteScriptAsync("document.querySelectorAll('.js-chrono-item-header .js-collapse').length");
int total;int.TryParse(count,out total);
status("Загружаем хронологию. Если требуется проверка, введите код на странице.");
for(int k=0;k<total&&g==generation;k++){
 await site.ExecuteScriptAsync("(()=>{let a=document.querySelectorAll('.js-chrono-item-header .js-collapse')["+k+"];if(a&&/ознакомиться с полной хронологией/i.test(a.title)&&!a.closest('.b-chrono-item-header-expanded'))a.click()})()");
 await Task.Delay(500);
}
await Task.Delay(1200);if(g==generation)read();return;}
 if(!auto)return;auto=false;await Task.Delay(3200);if(g!=generation)return;
 status("Поиск "+number+". Если КАД потребует код, введите его в форме ниже.");
 for(int i=0;i<60&&g==generation;i++){
 string r=await site.ExecuteScriptAsync(resource("kad").Replace("@NUM@",number).Replace("@START@",i==0?"true":"false"));
 if(g!=generation||site.Source.AbsolutePath.StartsWith("/Card/",StringComparison.OrdinalIgnoreCase))return;
 if(i==0)log(r);if(i==10&&r=="\"wait\"")status("Точного совпадения пока нет. Проверьте номер в форме КАД и нажмите «Найти» на сайте или вставьте ссылку на карточку.");
 if(r.StartsWith("\"https://kad.arbitr.ru/Card/",StringComparison.OrdinalIgnoreCase)){site.CoreWebView2.Navigate(r.Trim('"'));return;}
 if(r=="\"empty\""){status("По этому номеру КАД не нашла дело. Проверьте номер и год.");return;}
 if(r=="\"captcha\"")status("КАД запрашивает проверку. Введите код на странице ниже.");
 await Task.Delay(700);
 }
 if(g==generation&&link=="")status("Не удалось подтвердить результат. Завершите поиск в форме КАД и откройте дело вручную.");
 }catch(Exception x){log(x.Message);}
 }
 async void read(){
 if(!ready)return;if(reading){int currentGen=generation;for(int tries=0;tries<15&&reading;tries++)await Task.Delay(100);if(ending||currentGen!=generation||reading)return;}
 if(site.Source==null||site.Source.Host!="kad.arbitr.ru"||!site.Source.AbsolutePath.StartsWith("/Card/",StringComparison.OrdinalIgnoreCase)){status("Сначала откройте карточку дела в КАД.");return;}
 reading=true;int g=generation;var url=site.Source;
 try{
 var ids=json.Deserialize<string[]>(await site.ExecuteScriptAsync(numbersJS));
if(!ids.Contains(number)){status("Сверьте номер дела в КАД. После прохождения проверки нажмите «Сводка и вкладки».");return;}
string id=Guid.NewGuid().ToString("N");
string script=collector(id,false);if(await site.ExecuteScriptAsync(script)!="true"){status("Не удалось прочитать страницу КАД. Оригинал доступен в карточке.");return;}
while(true){
 await Task.Delay(400);if(ending||g!=generation||url!=site.Source)return;
 var state=await site.ExecuteScriptAsync("window.__arbTask?.id==='"+id+"'?(__arbTask.tick?.(),__arbTask.done?'done':__arbTask.progress):'lost'");
 if(state=="\"done\"")break;
 if(state=="\"lost\""||state=="null"){status("Страница изменилась. Сформируйте сводку заново.");return;}
 status("Загружаем КАД · "+json.Deserialize<string>(state));
}
string data=await site.ExecuteScriptAsync("window.__arbTask.data");
if(g!=generation||url!=site.Source)return;
var model=json.Deserialize<System.Collections.Generic.Dictionary<string,object>>(data);
if(!model.ContainsKey("meta")){status("Загрузка прервана. Проверьте карточку КАД.");return;}
link=url.GetLeftPart(UriPartial.Path);baseline=json.Serialize(model["events"]);
offline=false;currentData=json.Deserialize<Snapshot>(data);remember(number,link,data,true);render(data);var watched=current();if(watched!=null)mergePages(watched,json.Deserialize<string[]>(baseline),json.Deserialize<string[]>(json.Serialize(model["first"])),json.Deserialize<string[]>(json.Serialize(model["warnings"])));
log("PAGES "+json.Serialize(model["sources"])+" "+json.Serialize(model["warnings"]));
status("КАД · "+DateTime.Now.ToString("HH:mm")+" · событий: "+((System.Collections.IList)model["events"]).Count+" · сведения о загрузке во вкладке «Данные КАД»."); }catch(Exception x){status(x.Message);}finally{reading=false;}
 }
 void render(string data){
 string template=resource("report").Replace("@NUMBER@",number).Replace("@TIME@",offline?copyTime:stamp()).Replace("@MODE@",offline?"Копия от "+copyTime:"").Replace("@THEME@",prefs.dark?"dark":"light").Replace("@LINK@",System.Net.WebUtility.HtmlEncode(link));
 pendingData=data;
 snap=template.Replace("const d=@DATA@, lines=", "function populate(d){const lines=").Replace("</script>","}window.chrome.webview.addEventListener('message',function load(e){if(!e.data.payload)return;window.chrome.webview.removeEventListener('message',load);populate(e.data.payload)});</script>");
 report.NavigateToString(snap);show(report);
 }
 async void pdf(){
 if(snap==""){status("Сначала сформируйте сводку из открытой карточки.");return;}
 var d=new Microsoft.Win32.SaveFileDialog{FileName=number.Replace('/','-')+".pdf",Filter="PDF|*.pdf"};
 if(!test&&d.ShowDialog()!=true)return;
 try{status(await report.CoreWebView2.PrintToPdfAsync(test?Path.GetFullPath("test.pdf"):d.FileName)?"Отчёт PDF сохранён.":"Ошибка сохранения PDF.");}catch(Exception x){status(x.Message);}
 }
  [STAThread]static void Main(){
 bool first;
 using(var signal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\Arbitrage20-"+System.Security.Principal.WindowsIdentity.GetCurrent().User.Value+(Environment.GetCommandLineArgs().Contains("--check")?"-test":""),out first)){
 if(!first){signal.Set();return;}
 var app=new Application();var win=new Delo();
 var wake=System.Threading.ThreadPool.RegisterWaitForSingleObject(signal,(state,timeout)=>{if(!win.ending)win.Dispatcher.BeginInvoke(new Action(win.restore));},null,-1,false);
 app.SessionEnding+=(s,e)=>win.quit=true;
 app.Run(win);wake.Unregister(null);
 }
 }
}










































