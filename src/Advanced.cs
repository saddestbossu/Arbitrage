using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Web.WebView2.Core;
partial class Delo {
 WebView2 finder=new WebView2();
 DockPanel advanced=new DockPanel();
 UIElement previous;
 bool started=false;
 string chosen="";
 string collector(string id,bool eventsOnly){
 string script=resource("collect").Replace("@ID@",id).Replace("@NUMBERS@",numbersJS).Replace("@ONLY@",eventsOnly?"true":"false");
 foreach(string name in new[]{"meta","records","files","refs"})script=script.Replace("@"+name.ToUpperInvariant()+"@",resource(name));
 return script;
 }
 string pendingData="";
 void initAdvanced(){
 var tools=new WrapPanel{Margin=new Thickness(12,0,0,4)};
 button(tools,"← Вернуться",()=>{show(previous);status(number==""?"Поиск по номеру дела":"Дело "+number);});
 button(tools,"Новый поиск",()=>{finder.CoreWebView2.Navigate(home+"Version/Change?mode=Full&returnUrl=%2F");});
 button(tools,"Обновить страницу",()=>finder.Reload());
 tools.Children.Add(new TextBlock{Text="Фильтры КАД   ·   Нажмите на номер дела в результатах",Margin=new Thickness(12,11,0,0)});
 DockPanel.SetDock(tools,Dock.Top);advanced.Children.Add(tools);advanced.Children.Add(finder);body.Children.Add(advanced);
 }
 void advancedSearch(){
 if(!ready){status("Картотека запускается. Повторите через несколько секунд.");return;}
 if(advanced.Visibility!=Visibility.Visible)previous=body.Children.Cast<UIElement>().FirstOrDefault(v=>v.Visibility==Visibility.Visible)??site;
 show(advanced);
 status("Участник и его роль, судья, суд, номер, даты регистрации и категория. Результаты сохраняются до закрытия программы.");
 if(!started){started=true;finder.CoreWebView2.Navigate(home+"Version/Change?mode=Full&returnUrl=%2F");}
 }
 bool cardUrl(Uri u){return u!=null&&u.Scheme=="https"&&u.Host=="kad.arbitr.ru"&&Regex.IsMatch(u.AbsolutePath,@"^/Card/[0-9a-f-]{36}/?$",RegexOptions.IgnoreCase);}
 async void pick(Uri u){
 if(!cardUrl(u)||ending)return;
 try{
 var value=await finder.ExecuteScriptAsync("Array.from(document.querySelectorAll('#b-cases a[href]')).find(a=>a.pathname.toLowerCase()==='"+u.AbsolutePath.ToLowerInvariant()+"')?.innerText||''");
 if(ending||advanced.Visibility!=Visibility.Visible)return;
 chosen=u.AbsolutePath;
 number=normalize(json.Deserialize<string>(value));
 offline=false;generation++;auto=false;site.CoreWebView2.Stop();link=snap="";box.Text=number;
 show(site);status("Открываем дело из результатов КАД…");site.CoreWebView2.Navigate(home+u.AbsolutePath.Substring(1));
 }catch(Exception e){status(e.Message);}
 }
 void connectAdvanced(){
 finder.CoreWebView2.NewWindowRequested+=(s,e)=>{e.Handled=true;Uri u;if(!Uri.TryCreate(e.Uri,UriKind.Absolute,out u)||u.Scheme!="https")return;
 if(cardUrl(u))Dispatcher.BeginInvoke(new Action(()=>pick(u)));else if(allowed(u))openDoc(u,advanced);};
 finder.CoreWebView2.NavigationStarting+=(s,e)=>{Uri u;if(!Uri.TryCreate(e.Uri,UriKind.Absolute,out u)||u.Scheme!="https"||u.Host!="kad.arbitr.ru"){e.Cancel=true;return;}if(cardUrl(u)){e.Cancel=true;Dispatcher.BeginInvoke(new Action(()=>pick(u)));}};
 finder.NavigationCompleted+=(s,e)=>{if(!e.IsSuccess&&e.WebErrorStatus!=CoreWebView2WebErrorStatus.OperationCanceled&&advanced.IsVisible)status("Поиск КАД недоступен. Нажмите «Обновить страницу».");};
 }
 const string numbersJS=@"Array.from(document.querySelectorAll('.js-case-header-case_num')).map(x=>x.innerText.replace(/\s+/g,'').toUpperCase().replace('A','А'))";
}


