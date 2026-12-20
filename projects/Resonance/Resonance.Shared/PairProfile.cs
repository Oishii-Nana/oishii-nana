using System;
using System.IO;
using System.Text.Json;
namespace Resonance.Shared;
public sealed class PairProfile : IDisposable {
 readonly FileStream lease;
 public string Folder {get;}
 public bool Test {get;}
 static readonly JsonSerializerOptions Json=new(){IncludeFields=true};
 public static PairProfile OpenGame(string root,string character=null,string main=null){
   using var self=System.Diagnostics.Process.GetCurrentProcess();
   var peers=System.Diagnostics.Process.GetProcessesByName(self.ProcessName);
   var starts=new System.Collections.Generic.Dictionary<int,long>();
   try{
     foreach(var p in peers){
       try{
         if(p.SessionId==self.SessionId&&!p.HasExited)starts.Add(p.Id,p.StartTime.ToUniversalTime().Ticks);
       }catch(InvalidOperationException) when(p.HasExited){}
     }
   }finally{foreach(var p in peers)p.Dispose();}
   return new PairProfile(root,self.Id,starts,character,main);
 }
 static FileStream Gate(string p){
   for(int i=0;;i++){
     try{return File.Open(p,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
     catch(IOException e) when((e.HResult&65535)==32&&i<40){System.Threading.Thread.Sleep(20);}
   }
 }
 public PairProfile(string root,int pid,System.Collections.Generic.Dictionary<int,long> starts):this(root,pid,starts,null,null){}
 public PairProfile(string root,int pid,System.Collections.Generic.Dictionary<int,long> starts,string character,string main){
   Directory.CreateDirectory(root);
   using var gate=Gate(Path.Combine(root,"slots.lock"));
   if(!starts.TryGetValue(pid,out var born))throw new IOException("未识别当前游戏进程");
   string path=Path.Combine(root,"slots.json");
   var slots=File.Exists(path)?JsonSerializer.Deserialize<string[]>(File.ReadAllBytes(path)):new string[2];
   if(slots==null||slots.Length!=2)throw new InvalidDataException("分档记录损坏");
   string Key(int id)=>id+":"+starts[id];
   var key=Key(pid);
   var order=new System.Collections.Generic.List<int>(starts.Keys);
   order.Sort((a,b)=>starts[a]!=starts[b]?starts[a].CompareTo(starts[b]):a.CompareTo(b));
   int slot=Array.IndexOf(slots,key);
   if(slot<0){
     if(order.IndexOf(pid)>=2)throw new IOException("共鸣仅支持两个独立窗口");
     int other=order[0]==pid?(order.Count>1?order[1]:pid):order[0];
     int taken=other==pid?-1:Array.IndexOf(slots,Key(other));
     slot=taken<0?order.IndexOf(pid):1-taken;
   }
   if(!string.IsNullOrEmpty(character)){
     static string Bound(string file){
       if(!File.Exists(file))return "";
       using var doc=JsonDocument.Parse(File.ReadAllText(file),new JsonDocumentOptions{AllowTrailingCommas=true,CommentHandling=JsonCommentHandling.Skip});
       return doc.RootElement.TryGetProperty("BoundCharacter",out var v)?v.GetString()??"":"";
     }
     var binding=new[]{Bound(main),Bound(Path.Combine(root,"SecondClient","Settings.json"))};
     int requested=Array.IndexOf(binding,character);
     if(requested>=0){
       if(Array.LastIndexOf(binding,character)!=requested)throw new IOException("重复绑定");
       slot=requested;
     }else if(binding[slot]!="")throw new IOException("角色不匹配");
     if(slots[1-slot]==key)slots[1-slot]=null;
   }
   Test=slot==1;
   Folder=Test?Path.Combine(root,"SecondClient"):root;
   Directory.CreateDirectory(Folder);
   lease=File.Open(Path.Combine(Folder,"profile.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
   try{
     if(slots[slot]!=key){
       slots[slot]=key;
       string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
       File.WriteAllBytes(temp,JsonSerializer.SerializeToUtf8Bytes(slots));
       if(File.Exists(path))File.Replace(temp,path,path+".bak");else File.Move(temp,path);
     }
   }catch{lease.Dispose();throw;}
 }
 string PathForTest()=>Test?Path.Combine(Folder,"Settings.json"):throw new InvalidOperationException();
 public T Read<T>() where T:class,new(){
   var path=PathForTest();
   if(!File.Exists(path))return new T();
   return JsonSerializer.Deserialize<T>(File.ReadAllBytes(path),Json)??throw new InvalidDataException();
 }
 public void Write<T>(T config){
   var path=PathForTest();
   var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
   var bytes=JsonSerializer.SerializeToUtf8Bytes(config,Json);
   using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes);f.Flush(true);}
   if(File.Exists(path))File.Replace(temp,path,path+".bak");
   else File.Move(temp,path);
 }
 public void Dispose()=>lease.Dispose();
}
