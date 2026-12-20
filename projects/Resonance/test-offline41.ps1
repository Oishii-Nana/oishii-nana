$ErrorActionPreference='Stop'
function Part($file,$a,$b){
 $s=gc "$PSScriptRoot/Resonance.Client/$file.cs" -Raw
 $i=$s.IndexOf($a);$s.Substring($i,$s.IndexOf($b,$i+1)-$i)
}
$dll=(Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll").Path
[void][Reflection.Assembly]::LoadFrom($dll)
$rt=Get-ChildItem "$env:ProgramFiles/dotnet/shared/Microsoft.NETCore.App" -Directory -Filter '10.*'|Sort-Object Name|Select-Object -Last 1
$refs=@($dll)+@(Get-ChildItem $rt.FullName -Filter 'System.*.dll'|Where-Object Name -notlike '*.Native.dll'|ForEach-Object FullName)
$code=@"
using System;
using System.Linq;
using System.Collections.Generic;
using Resonance.Shared;
public class Offline41 {
 class C {
 public bool Paused=true;
 public string TellPrefix="测试";
 public string[] ExtraWords={};
 public List<Routine> Routines=new();
 public List<Shortcut> Shortcuts=new();
 public Access Access=new();
 public TellScope Scope=TellScope.Everyone;
 public HashSet<string> TellList=new();
 }
 C cfg=new();
 bool listen=true,open=false,conflict=false,LegacyHold=false;
 (object LocalPlayer,int other) objects=(new object(),0);
 (int kind,string name)[] channels={(1,"say")};
 bool Selected(int k)=>true;
 bool ScopeConfirmed()=>true;
 bool VisibleHere(string n,uint w)=>w==9;
 EmoteLookup emotes=new();
 long nextLook,nextBody;
 string tellStatus,lookStatus="",bodyStatus="";
 Dictionary<Guid,string> designs=new(),bodies=new();
 int RefreshDesigns()=>designs.Count;
 int RefreshBodies()=>bodies.Count;
 Guid look,shape;
 void WearDesign(Guid id)=>look=id;
 void WearBody(Guid id)=>shape=id;
 ushort[] PlayIds(string cmd)=>new ushort[]{1};
$(Part Controls ' bool Live=>' "`n")
$(Part ChannelControl ' bool ListeningActive=>' "`n")
$(Part Presence ' bool ChannelMap' ' bool PeerOK')
$(Part Shortcuts ' record Incoming' ' Incoming tell;')
$(Part Shortcuts ' Incoming ResolveTell' ' void HandledTell')
$(Part Appearance ' void SpeechDesign' ' void AppearanceTab')
$(Part Body ' void SpeechBody' ' void BodyTab')
$(Part Routines ' record Prepared' ' record Session')
$(Part Routines ' Queue<Prepared> PrepareRoutine' ' void EndRoutine')
 public void Run(){
 if(!Live||!ListeningActive||!ChannelMap("p",9)||ChannelMap("p",10))throw new Exception("offline");
 var d=Guid.NewGuid();var b=Guid.NewGuid();designs[d]="衣服";bodies[b]="体型A";
 cfg.Routines.Add(new Routine{Name="换装",Steps="预设 衣服;体型 体型A",Shared=false});
 cfg.Shortcuts.Add(new Shortcut{Pattern="打招呼",Command="/wave",Tell=false});
 emotes.Add("挥手","/wave");
 Incoming Get(string text)=>ResolveTell("p","测试 "+text,out tellStatus);
 SpeechDesign(Get("预设 衣服").Design);SpeechBody(Get("体型 体型A").Design);
 if(look!=d||shape!=b||Get("打招呼").Command!="/wave"||Get("挥手").Command!="/wave")throw new Exception("dispatch");
 var r=Get("组合 换装").Chain;
 if(PrepareRoutine(r.Steps).Count!=2||cfg.Access.PeerCatalog(designs,bodies,cfg.Routines).Any())throw new Exception("isolation");
 try{PrepareRoutine(r.Steps,true);throw new Exception("peer accepted");}catch(FormatException){}
 cfg.Shortcuts[0].Enabled=false;if(Get("打招呼")!=null)throw new Exception("disabled");
 listen=false;if(Live||ListeningActive)throw new Exception("stop");
 }
}
"@
$metadata=[Microsoft.CodeAnalysis.MetadataReference[]]($refs|%{[Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($_)})
$trees=[Microsoft.CodeAnalysis.SyntaxTree[]]@([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($code))
$opt=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary)
$c=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create('OfflineTests',$trees,$metadata,$opt)
$m=[IO.MemoryStream]::new()
$r=$c.Emit($m)
if(!$r.Success){throw ($r.Diagnostics -join ';')}
$test=[Reflection.Assembly]::Load($m.ToArray())
[Activator]::CreateInstance($test.GetType('Offline41')).Run()
$pair=gc "$PSScriptRoot/Resonance.Client/Pair.cs" -Raw
$panel=gc "$PSScriptRoot/Resonance.Client/Panel.cs" -Raw
if($pair.Contains('等待服务确认') -or $panel.Contains('等待对方') -or !$panel.Contains('指令已发送') -or !$panel.Contains('Submit("accept",uid)')){throw 'feedback'}
'PASS offline listening, visibility, direct presets, shortcut, routine, peer isolation and stop'
