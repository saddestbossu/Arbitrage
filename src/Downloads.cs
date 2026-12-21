using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Diagnostics;
using Microsoft.Web.WebView2.Core;
partial class Delo {
 bool busyDownload,stopDownload;
 string localPath(string uri){return Path.Combine(store,key(uri).Replace('/','_').Replace('+','-')+".pdf");}
 public class Header {public string name{get;set;}public string value{get;set;}}
 public class Req {public string url{get;set;}}
 public class Resp {public string requestId{get;set;}public int responseStatusCode{get;set;}public Header[] responseHeaders{get;set;}public Req request{get;set;}}
 public class Binary {public bool base64Encoded{get;set;}public string body{get;set;}}
 async void finishFetch(CoreWebView2 browser,string method,string arg){try{await browser.CallDevToolsProtocolMethodAsync(method,arg);}catch(Exception x){log(x.Message);}}
 async Task<byte[]> fetch(string url){
 var t=new TaskCompletionSource<byte[]>();
 var browser=down.CoreWebView2;
 var receiver=browser.GetDevToolsProtocolEventReceiver("Fetch.requestPaused");
 EventHandler<CoreWebView2DevToolsProtocolEventReceivedEventArgs> received=async(s,e)=>{
 string par=null;
 try{
 var r=json.Deserialize<Resp>(e.ParameterObjectAsJson);par=json.Serialize(new{requestId=r.requestId});
 Uri u;if(!Uri.TryCreate(r.request.url,UriKind.Absolute,out u)||!allowed(u)||r.responseStatusCode!=200||r.responseHeaders==null)return;
 var mime=r.responseHeaders.FirstOrDefault(h=>h.name.Equals("Content-Type",StringComparison.OrdinalIgnoreCase));
 if(mime==null||!Regex.IsMatch(mime.value,"application/(pdf|octet-stream)",RegexOptions.IgnoreCase))return;
 var ids=Regex.Matches(url,@"[a-fA-F0-9-]{36}").Cast<Match>().Select(m=>m.Value).ToArray();
 if(u.AbsolutePath!=new Uri(url).AbsolutePath&&(ids.Length<2||!ids.All(k=>u.AbsoluteUri.IndexOf(k,StringComparison.OrdinalIgnoreCase)>=0)))return;
 var raw=await browser.CallDevToolsProtocolMethodAsync("Fetch.getResponseBody",par);
 var file=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=Int32.MaxValue}.Deserialize<Binary>(raw);
 if(!file.base64Encoded)return;
 var b=Convert.FromBase64String(file.body);log("PDF bytes "+b.Length);
 if(b.Length>5&&System.Text.Encoding.ASCII.GetString(b,0,5)=="%PDF-"&&System.Text.Encoding.ASCII.GetString(b,Math.Max(0,b.Length-1024),Math.Min(1024,b.Length)).Contains("%%EOF"))t.TrySetResult(b);
 }catch(Exception x){log(x.Message);}
 finally{if(par!=null&&!ending)try{finishFetch(browser,"Fetch.continueRequest",par);}catch{}}
 };
 receiver.DevToolsProtocolEventReceived+=received;
 try{
 await browser.CallDevToolsProtocolMethodAsync("Fetch.enable",@"{""patterns"":[{""urlPattern"":""https://*.arbitr.ru/*"",""requestStage"":""Response""}]}");
 browser.Navigate(url);
 for(int i=0;i<140&&!t.Task.IsCompleted&&!stopDownload&&!ending;i++)await Task.Delay(250);
 return t.Task.IsCompleted?t.Task.Result:null;
 }finally{receiver.DevToolsProtocolEventReceived-=received;if(!ending){finishFetch(browser,"Fetch.disable","{}");browser.Stop();}}
 }
 async void bundle(){
 if(busyDownload){stopDownload=true;return;}
 if(currentData==null||currentData.links==null||currentData.links.Length==0){status("Нет опубликованных файлов.");return;}
 var links=currentData.links;var n=number;int count=0;string folder="";
 try{
 if(test)folder=Path.Combine(store,"downloads-"+DateTime.Now.Ticks);
 else using(var f=new System.Windows.Forms.FolderBrowserDialog{Description="Выберите папку. Документы будут сохранены в отдельной подпапке дела."}){
 if(f.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return;
 folder=Path.Combine(f.SelectedPath,n.Replace('/','-')+" "+DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss"));}
 Directory.CreateDirectory(folder);busyDownload=true;stopDownload=false;
 if(down.CoreWebView2==null){
 await down.EnsureCoreWebView2Async(site.CoreWebView2.Environment,downloadOptions);
 down.CoreWebView2.DownloadStarting+=(s,e)=>e.Cancel=true;
 down.CoreWebView2.NewWindowRequested+=(s,e)=>e.Handled=true;
 down.CoreWebView2.NavigationStarting+=(s,e)=>{Uri u;if(!Uri.TryCreate(e.Uri,UriKind.Absolute,out u)||!allowed(u))e.Cancel=true;};
 }
 for(int i=0;i<links.Length&&!stopDownload&&!ending;i++){
 var pair=links[i];Uri u;if(!Uri.TryCreate(pair[1],UriKind.Absolute,out u)||!isFile(u))continue;
 status("Документ "+(i+1)+" из "+links.Length+" · нажмите «Скачать все» повторно для остановки.");
 string path=localPath(pair[1]);
 byte[] bytes=File.Exists(path)?ProtectedDataRead(path):await fetch(pair[1]);
 if(bytes==null){log("NO FILE "+i);if(test)break;continue;}
 if(!File.Exists(path))File.WriteAllBytes(path,System.Security.Cryptography.ProtectedData.Protect(bytes,null,System.Security.Cryptography.DataProtectionScope.CurrentUser));
 var name=Regex.Replace(pair[0],@"[\\/:*?""<>|\x00-\x1f]"," ").Trim();
 using(var output=File.Open(Path.Combine(folder,(i+1).ToString("000")+" "+name.Substring(0,Math.Min(85,name.Length))+".pdf"),FileMode.CreateNew,FileAccess.Write))await output.WriteAsync(bytes,0,bytes.Length);
 count++;await Task.Delay(350);
 }
 if(!ending)status("Сохранено PDF: "+count+" из "+links.Length+" · "+folder+(count<links.Length?" · остальные проверьте во вкладке «Файлы».":""));
 }catch(Exception e){status("Сохранено: "+count+". "+e.Message);}finally{busyDownload=false;}
 }
 CoreWebView2ControllerOptions downloadOptions;
 byte[] ProtectedDataRead(string path){return System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(path),null,System.Security.Cryptography.DataProtectionScope.CurrentUser);}
 bool tryLocal(Uri u){
 if(!offline||!isFile(u))return false;
 var p=localPath(u.AbsoluteUri);
 if(!File.Exists(p)){status("Этот файл не сохранён. Подключитесь к интернету и выберите «Скачать все PDF».");return true;}
 try{
 string tmp=Path.Combine(dir,Path.GetFileName(p));if(!File.Exists(tmp))File.WriteAllBytes(tmp,ProtectedDataRead(p));
 localPdf=new Uri(tmp).AbsoluteUri;origin=report;selectedUrl=u.AbsoluteUri;show(preview);viewer.CoreWebView2.Navigate(localPdf);
 }catch(Exception e){status(e.Message);}return true;
 }
}







