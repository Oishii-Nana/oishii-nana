using System;
using System.Net.Http;
namespace Resonance.Shared;
public static class ServiceAddress {
 public const string Local="http://127.0.0.1:17891";
 public static bool IsPrivateName(string url)=>Uri.TryCreate(url,UriKind.Absolute,out var u)&&u.Host.EndsWith(".ts.net",StringComparison.OrdinalIgnoreCase);
 public static string Mode(string url)=>url==Local?"本机测试":IsPrivateName(url)?"Tailscale 私网":IsIp(url)?"IP 直连":"HTTPS 服务";
 public static bool IsIp(string url)=>Uri.TryCreate(url,UriKind.Absolute,out var u)&&u.Scheme=="https"&&(u.HostNameType is UriHostNameType.IPv4 or UriHostNameType.IPv6);
 public const string Family=Local;
 public static string UidError(string raw,string self){
   string id=(raw??"").Trim().ToUpperInvariant();
   if(id.Length!=12||!System.Text.RegularExpressions.Regex.IsMatch(id,"^[A-F0-9]{12}$"))return "请输入对方的 12 位 UID，不能填写角色名或服务地址。";
   return id==self?"这是你自己的 UID，请换成好友的 UID。":"";
 }
 public static string Failure(Exception e,string url){
   if(e is OperationCanceledException)return "连接超时，稍后重试";
   if(e is HttpRequestException h){
     if(h.StatusCode is {} code)return (int)code switch{
       401 or 403=>"访问被拒绝，请核对准入权限",
       404 or 405=>"配对接口不可用，请核对代理路径",
       429=>"请求过于频繁，稍后重试",
       _=>"配对请求失败 · HTTP "+(int)code
     };
     if(h.HttpRequestError==HttpRequestError.SecureConnectionError)return "HTTPS 握手失败，请核对证书和系统时间";
     if(url==Local)return "本机服务不可达，请检查是否应使用云端地址";
     if(h.HttpRequestError==HttpRequestError.NameResolutionError)return IsPrivateName(url)?"无法解析私网地址，请检查 Tailscale":"无法解析主机名，请核对地址";
     return "无法连接，请检查网络和服务状态";
   }
   return "配对处理失败，请检查服务版本或配置";
 }
 public static string Normalize(string input){
   var text=input?.Trim()??"";
   if(text==""||text==Local)return Local;
   if(!Uri.TryCreate(text,UriKind.Absolute,out var u)||u.Scheme!="https"||
      u.UserInfo!=""||u.Query!=""||u.Fragment!=""||u.AbsolutePath!="/"||
      u.HostNameType is not (UriHostNameType.Dns or UriHostNameType.IPv4 or UriHostNameType.IPv6)||u.Port<1||u.IsLoopback||text.Contains('\\'))return null;
   if(u.HostNameType==UriHostNameType.IPv4&&!text.StartsWith("https://"+u.Host+":",StringComparison.OrdinalIgnoreCase)&&!text.TrimEnd('/').Equals("https://"+u.Host,StringComparison.OrdinalIgnoreCase))return null;
   return u.GetLeftPart(UriPartial.Authority);
 }
}
