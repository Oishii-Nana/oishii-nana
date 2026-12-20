using System;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Collections.Generic;
namespace Resonance.Shared;
public sealed class Memo {
 public uint Action {get;set;}
 public string Mod {get;set;}="";
 public string Source {get;set;}="";
 public string Variant {get;set;}="";
 public string Options {get;set;}="";
 public string Alias {get;set;}="";
 public string Description {get;set;}="";
 public string Key()=>Archive.Digest(JsonSerializer.Serialize(new {Action,Mod,Variant}));
 public Memo WithText(string name,string info)=>new Memo{Action=Action,Mod=Mod,Source=Source,Variant=Variant,Options=Options,Alias=name.Trim(),Description=info.Trim()};
}
public static class Archive {
 public static string Digest(string s)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)));
 public static (string Id,string Summary) Variant(Dictionary<string,List<string>> settings){
   var sorted=(settings??new()).OrderBy(p=>p.Key,StringComparer.Ordinal)
     .Select(p=>new {Group=p.Key,Selection=(p.Value??new()).OrderBy(v=>v,StringComparer.Ordinal).ToArray()}).ToArray();
   var line=string.Join(" · ",sorted.Where(p=>p.Selection.Length>0).Select(p=>p.Group+"："+string.Join("、",p.Selection)));
   return (Digest(JsonSerializer.Serialize(sorted)),line.Length==0?"默认":line);
 }
 public sealed record Package(int Format,Memo[] Entries);
 static bool Safe(string s,int max)=>s!=null&&s.Length<=max&&!s.Any(char.IsControl);
 static void Validate(Memo m){
   if(m==null||m.Action==0||!Safe(m.Mod,1024)||m.Mod==""||!Safe(m.Source,4096)||!Safe(m.Variant,64)||m.Variant.Length!=64||
      !Safe(m.Options,65536)||!Safe(m.Alias,256)||!Safe(m.Description,2048)||string.IsNullOrWhiteSpace(m.Alias+m.Description))throw new InvalidDataException("资料字段无效");
 }
 public static void Export(string path,Memo[] entries){
   foreach(var m in entries)Validate(m);
   var bytes=JsonSerializer.SerializeToUtf8Bytes(new Package(1,entries),new JsonSerializerOptions{WriteIndented=true,Encoder=System.Text.Encodings.Web.JavaScriptEncoder.Create(System.Text.Unicode.UnicodeRanges.All)});
   if(bytes.Length>8388608||entries.Length>10000)throw new InvalidDataException("资料过大");
   var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
   File.WriteAllBytes(temp,bytes);
   File.Move(temp,path);
 }
 public static Dictionary<string,Memo> Import(string path,Dictionary<string,Memo> old){
   using var stream=File.OpenRead(path);
   if(stream.Length>8388608)throw new InvalidDataException("文件超过 8 MiB");
   var pack=JsonSerializer.Deserialize<Package>(stream);
   if(pack?.Format!=1||pack.Entries==null||pack.Entries.Length>10000)throw new InvalidDataException("资料版本或条目数无效");
   var merged=new Dictionary<string,Memo>(old);
   foreach(var entry in pack.Entries){Validate(entry);merged.TryAdd(entry.Key(),entry);}
   return merged;
 }
}
