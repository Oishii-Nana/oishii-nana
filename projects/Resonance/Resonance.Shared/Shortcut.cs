using System;
using System.Linq;
using System.Text.RegularExpressions;
namespace Resonance.Shared;
public sealed class EmoteLookup {
 public static string Clean(string text)=>string.Join(" ",(text??"").Split(new[]{' ','　'},StringSplitOptions.RemoveEmptyEntries));
 public static string[] Words(string text){
   if(text==null||text.Any(char.IsControl))return Array.Empty<string>();
   var words=Clean(text).Split(' ',StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
   return words.Length<=8&&words.All(ValidPrefix)?words:Array.Empty<string>();
 }
 public static string Read(string primary,string[] other,string input){
   var a=Argument(primary,input);
   if(a==null&&other!=null)foreach(var word in other)if((a=Argument(word,input))!=null)break;
   return a==null?null:Clean(a);
 }
 public static bool ValidPrefix(string key)=>!string.IsNullOrWhiteSpace(key)&&key.Length<=32&&!key.Any(c=>char.IsWhiteSpace(c)||char.IsControl(c));
 public static string Argument(string key,string input){
   if(!ValidPrefix(key)||string.IsNullOrWhiteSpace(input)||input.Length>320||input.Any(char.IsControl))return null;
   input=input.Trim();
   if(input.Length<=key.Length||!input.StartsWith(key,StringComparison.OrdinalIgnoreCase)||
      (input[key.Length]!=' '&&input[key.Length]!='　'))return null;
   var value=input.Substring(key.Length).Trim();
   return value.Length is >0 and <=256?value:null;
 }
 public record Entry(string Name,string Command);
 readonly System.Collections.Generic.Dictionary<string,Entry> items=new(StringComparer.OrdinalIgnoreCase);
 public int Count=>items.Values.Where(x=>x!=null).Distinct().Count();
 public void Add(string name,string command,params string[] aliases){
   if(string.IsNullOrWhiteSpace(name)||!command.StartsWith("/")||command.Length<2||command.Any(char.IsWhiteSpace))return;
   var entry=new Entry(name,command);
   void Put(string k){
     if(!items.TryGetValue(k,out var old))items[k]=entry;
     else if(old?.Command!=command)items[k]=null;
   }
   Put(Clean(name));
   foreach(var a in aliases.Prepend(command)){
     if(a.Length<2||!a.StartsWith("/")||a.Any(char.IsWhiteSpace))continue;
     Put(a);Put(a.Substring(1));
   }
 }
 public Entry ForPlayback(string command){
   if(string.IsNullOrEmpty(command)||command[0]!='/'||command.Any(c=>char.IsWhiteSpace(c)||char.IsControl(c)))return null;
   return Find(command);
 }
 public Entry Find(string input)=>input!=null&&items.TryGetValue(Clean(input),out var e)?e:null;
}
public sealed class Shortcut {
 public string Id="s"+Guid.NewGuid().ToString("N");
 static readonly string[] ruleTypes={"","动作","表情","互动","gla","c+","组合","其他"};
 public static string CategoryLabel(string value)=>value switch {"外观" or "预设"=>"gla","体型"=>"c+",null=>"",_=>value};
 public static string[] CategoryOptions(System.Collections.Generic.IEnumerable<Shortcut> rules,string current)
   =>ruleTypes.Concat(rules.Select(x=>x.Category)).Append(current).Select(CategoryLabel)
     .Where(x=>x!=null).Distinct(StringComparer.Ordinal).ToArray();
 public string Name="",Description="",Category="",Pattern="",Command="";
 public bool RegexMode,Enabled=true,Tell;
 public Shortcut Draft()=> (Shortcut)MemberwiseClone();
 [NonSerialized] Regex cached;
 [NonSerialized] string cachedPattern;
 Regex Compile(){
   if(cached!=null&&cachedPattern==Pattern)return cached;
   cached=new Regex(@"\A(?:"+Pattern+@")\z",RegexOptions.NonBacktracking|RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(15));
   cachedPattern=Pattern;return cached;
 }
 public string Validate(){
   if(string.IsNullOrWhiteSpace(Name)||Name.Length>48||Description.Length>128||Category.Length>24)return "请填写名称并检查长度";
   if(string.IsNullOrWhiteSpace(Pattern)||Pattern.Length>192||(!RegexMode&&Pattern.Trim('|',' ').Length==0))return "请输入触发词";
   if(!Command.StartsWith("/")||Command.Length<2||Command.Length>256||Command.Any(char.IsControl))return "只接受一行以 / 开头的本地指令";
   if(RegexMode)try{if(Compile().IsMatch(""))return "正则不能匹配空串";}catch(Exception){return "正则无效或不支持，请简化表达式";}
   return "";
 }
 public bool Matches(string input){
   if(!Enabled||string.IsNullOrWhiteSpace(input)||input.Length>256)return false;
   input=input.Trim();
   if(!RegexMode)return Pattern.Split('|',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries).Any(x=>string.Equals(EmoteLookup.Clean(x),EmoteLookup.Clean(input),StringComparison.OrdinalIgnoreCase));
   try{return Compile().IsMatch(input);}catch(Exception){return false;}
 }
 public static string Character(string name,string home){
   if(string.IsNullOrWhiteSpace(name)||string.IsNullOrWhiteSpace(home)||name.Contains('@')||home.Contains('@'))return null;
   return name.Trim()+"@"+home.Trim();
 }
 public static Shortcut Example()=>new(){Name="打招呼",Pattern="你好|挥手",Command="/wave"};
 public static Shortcut MatchTell(System.Collections.Generic.IEnumerable<Shortcut> rules,string input)
   =>rules.FirstOrDefault(r=>r.Tell&&r.Matches(input));
 public string PublicLabel()=>("转义 · "+(string.IsNullOrEmpty(Category)?"":CategoryLabel(Category)+" / ")+Name+(Description==""?"":" — "+Description));
}