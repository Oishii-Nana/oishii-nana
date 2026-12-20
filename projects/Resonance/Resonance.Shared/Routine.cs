using System;
using System.Collections.Generic;
using System.Linq;
namespace Resonance.Shared;

public enum StepKind { Emote,Design,Body,Wait }
public record RoutineStep(StepKind Kind,string Value,int Seconds=0);
public sealed class Routine {
 public string Id=Guid.NewGuid().ToString("N");
 public string Name="",Steps="";
 public bool Duo,Shared;
 public string Kind=>"组合";
 public static bool Retired(string arg)=>arg.StartsWith("双人 ",StringComparison.Ordinal)||arg.StartsWith("双人　",StringComparison.Ordinal);
 public static bool ParseRequest(string arg,out string name){
   name="";
   if(arg==null||arg.Length<3||arg[2]!=' '&&arg[2]!='　')return false;
   if(!arg.StartsWith("组合",StringComparison.Ordinal))return false;
   name=arg.Substring(3).Trim();
   return true;
 }
 public static Routine Find(IEnumerable<Routine> list,string name,bool remote){
   var hits=list.Where(x=>!x.Duo&&string.Equals(EmoteLookup.Clean(x.Name),EmoteLookup.Clean(name),StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
   return hits.Length==1&&(!remote||hits[0].Shared)?hits[0]:null;
 }
 public static List<RoutineStep> Parse(string text){
   if(string.IsNullOrWhiteSpace(text)||text.Length>1024||text.Any(char.IsControl))throw new FormatException("请填写步骤，每组最多 1024 字");
   var tokens=text.Split(new[]{';','；'},StringSplitOptions.TrimEntries);
   if(tokens.Length>12)throw new FormatException("最多 12 步");
   var result=new List<RoutineStep>();
   int total=0;
   foreach(var token in tokens){
     if(token.Length==0)throw new FormatException("存在空步骤，请检查分号");
     var t=token.Replace('　',' ');
     if(t.StartsWith("等待 ",StringComparison.Ordinal)){
       if(!int.TryParse(t.Substring(3),out var n)||n<1||n>15||(total+=n)>45)
         throw new FormatException("单次等待 1～15 秒，合计最多 45 秒");
       result.Add(new(StepKind.Wait,"",n));
     }else if(DesignKeys.Parse(token,out var design)&&design!="")result.Add(new(StepKind.Design,design));
     else if(DesignKeys.ParseBody(token,out var body)&&body!="")result.Add(new(StepKind.Body,body));
     else {
       if(ParseRequest(token,out _)||Retired(token))throw new FormatException("不支持嵌套指令");
       result.Add(new(StepKind.Emote,t.StartsWith("动作 ",StringComparison.Ordinal)?token.Substring(3).Trim():token));
     }
   }
   if(result.All(s=>s.Kind==StepKind.Wait)||result.Last().Kind==StepKind.Wait)throw new FormatException("末步不能是等待");
   return result;
 }
}
