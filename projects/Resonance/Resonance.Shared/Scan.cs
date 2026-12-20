using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
namespace Resonance.Shared;
public static class Scan {
 public static string Key(string s) {
   s=s.Replace('\\','/').ToLowerInvariant();
   if(s.StartsWith("chara/action/")) return s[13..];
   int i=s.IndexOf("/animation/",StringComparison.Ordinal);
   if(i<0)return s;
   i=s.IndexOf('/',i+11);
   var key=i<0?s:s[(i+1)..];
   return key.StartsWith("bt_common/")?key[10..]:key;
 }
 public sealed record Winner(string Dir,string Name,int Priority);
 public static void Pick(Dictionary<uint,Winner> result,uint id,Winner candidate){
   if(candidate==null||string.IsNullOrWhiteSpace(candidate.Name))return;
   if(!result.TryGetValue(id,out var old)||candidate.Priority>old.Priority||
      (candidate.Priority==old.Priority&&string.CompareOrdinal(candidate.Dir,old.Dir)<0))result[id]=candidate;
 }
 public static string Stem(string key){
   key=Key(key);
   if(key.EndsWith(".pap")||key.EndsWith(".tmb"))key=key[..^4];
   if(key.StartsWith("bt_common/"))key=key[10..];
   if(key.StartsWith("bt_")&&key.Contains("/emote/"))key=key[(key.IndexOf('/')+1)..];
   if(System.Text.RegularExpressions.Regex.IsMatch(key,@"^emote/(?:[bsjl]_)?pose[0-9]+(?:_start|_loop|_end)?$"))return "@changepose";
   return key;
 }
 public static bool Facial(string name)=>name.StartsWith("表情：",StringComparison.Ordinal)||name.StartsWith("表情:",StringComparison.Ordinal);
 public sealed class Index {
   public int Count=>files.Count;
   public int SharedHits {get;internal set;}
   internal Dictionary<string,string[]> common;
   internal bool changed;
   internal string origin;
   internal readonly Dictionary<string,(long length,long stamp,long created,string id,string[] paths)> files=new(StringComparer.OrdinalIgnoreCase);
   public void Invalidate(string path)=>files.Remove(path);
   public void InvalidateAll()=>files.Clear();
 }
 // Immutable file snapshot shared between profiles. No collection, grants, identity, or active selection.
 public static (HashSet<string> Paths,int Errors) SharedRead(string root,string[] dirs,CancellationToken stop,Dictionary<string,string> ids,Index cache,string store){
   string hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Path.GetFullPath(root).ToUpperInvariant())));
   string path=Path.Combine(store,"paths38-"+hash+".json");
   cache.SharedHits=0;
   if(cache.origin!=path){
     cache.origin=path;cache.InvalidateAll();cache.common=new();
     try{
       if(File.Exists(path)&&new FileInfo(path).Length<33554432){
         using var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete);
         cache.common=JsonSerializer.Deserialize<Dictionary<string,string[]>>(input)??new();
       }
     }catch(Exception e)when(e is IOException or UnauthorizedAccessException or JsonException){}
   }
   var data=ReadCached(root,dirs,stop,ids,cache);
   if(cache.changed&&data.Errors==0&&cache.common.Count<=50000){
     try{
       stop.ThrowIfCancellationRequested();
       using var writer=new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None);
       var bytes=JsonSerializer.SerializeToUtf8Bytes(cache.common);
       if(bytes.Length<=33554432){
         var tmp=path+".tmp";File.WriteAllBytes(tmp,bytes);
         if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);
       }
       cache.changed=false;
     }catch(Exception e)when(e is IOException or UnauthorizedAccessException){}
   }
   return data;
 }
 public static (HashSet<string> Paths,int Errors) Read(string root,string[] dirs,CancellationToken stop)=>ReadWithIds(root,dirs,stop,new());
 public static (HashSet<string> Paths,int Errors) ReadWithIds(string root,string[] dirs,CancellationToken stop,Dictionary<string,string> identifiers)=>ReadCached(root,dirs,stop,identifiers,new());
 public static (HashSet<string> Paths,int Errors) ReadCached(string root,string[] dirs,CancellationToken stop,Dictionary<string,string> identifiers,Index cache){
   var paths=new HashSet<string>(); int errors=0;var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   var found=new HashSet<string>();
   void Walk(JsonElement node){
     if(node.ValueKind==JsonValueKind.Array)foreach(var e in node.EnumerateArray())Walk(e);
     if(node.ValueKind!=JsonValueKind.Object)return;
     foreach(var p in node.EnumerateObject()){
       if((p.Name=="Files"||p.Name=="FileSwaps")&&p.Value.ValueKind==JsonValueKind.Object){
         foreach(var f in p.Value.EnumerateObject()){
           var s=f.Name.Replace('\\','/').ToLowerInvariant();
           if(s.StartsWith("chara/")&&(s.EndsWith(".pap")||s.EndsWith(".tmb")))found.Add(s);
         }
       }else Walk(p.Value);
     }
   }
   foreach(var dir in dirs){
     if(dir!=Path.GetFileName(dir)||dir==".."||dir==".")continue;
     try{
       foreach(var file in Directory.EnumerateFiles(Path.Combine(root,dir),"*.json")){
         stop.ThrowIfCancellationRequested();
         var n=Path.GetFileName(file).ToLowerInvariant();
         if(n!="meta.json"&&n!="default_mod.json"&&!n.StartsWith("group_"))continue;
         try{
           seen.Add(file);var info=new FileInfo(file);
           long length=info.Length,stamp=info.LastWriteTimeUtc.Ticks;
           if(cache.files.TryGetValue(file,out var hit)&&hit.length==length&&hit.stamp==stamp&&hit.created==info.CreationTimeUtc.Ticks){
             paths.UnionWith(hit.paths);if(hit.id!=null)identifiers[dir]=hit.id;continue;
           }
           found.Clear();
           if(length>67108864){errors++;continue;}
           using var stream=File.OpenRead(file);
           string digest=null;
           if(cache.common!=null&&n!="meta.json"){
             digest=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream));
             stream.Position=0;
             if(cache.common.TryGetValue(digest,out var shared)&&shared!=null&&Array.TrueForAll(shared,x=>x!=null&&x.StartsWith("chara/",StringComparison.Ordinal)&&(x.EndsWith(".tmb",StringComparison.Ordinal)||x.EndsWith(".pap",StringComparison.Ordinal)))){
               cache.files[file]=(length,stamp,info.CreationTimeUtc.Ticks,null,shared);
               paths.UnionWith(shared);cache.SharedHits++;continue;
             }
           }
           using var doc=JsonDocument.Parse(stream,new JsonDocumentOptions{AllowTrailingCommas=true,CommentHandling=JsonCommentHandling.Skip});
           if(n=="meta.json"&&doc.RootElement.ValueKind==JsonValueKind.Object&&
              doc.RootElement.TryGetProperty("Identifier",out var field)&&field.ValueKind==JsonValueKind.String&&
              Guid.TryParse(field.GetString(),out var guid)&&guid!=Guid.Empty)identifiers[dir]=guid.ToString("D");
           Walk(doc.RootElement);paths.UnionWith(found);
           var values=new string[found.Count];found.CopyTo(values);
           if(digest!=null&&cache.common.Count<50000){cache.common[digest]=values;cache.changed=true;}
           cache.files[file]=(length,stamp,info.CreationTimeUtc.Ticks,n=="meta.json"?identifiers.GetValueOrDefault(dir):null,values);
         }catch(JsonException){errors++;}
       }
     }catch(IOException){errors++;}catch(UnauthorizedAccessException){errors++;}
   }
   if(errors==0)foreach(var file in new List<string>(cache.files.Keys))if(!seen.Contains(file))cache.files.Remove(file);
   return(paths,errors);
 }
}
