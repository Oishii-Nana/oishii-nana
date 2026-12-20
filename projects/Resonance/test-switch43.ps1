$ErrorActionPreference='Stop'
$s=gc "$PSScriptRoot/Resonance.Shared/BodySwitch43.cs" -Raw
$flag=(gc "$PSScriptRoot/Resonance.Client/Appearance.cs"|? {$_ -match 'static ulong DesignFlags'})
Add-Type -TypeDefinition ($s+@"

public class Test43 {
 $flag
 public static void Run(){
 if(DesignFlags(true)!=3||DesignFlags(false)!=7)throw new Exception("flags");
 var a=Guid.NewGuid();var b=Guid.NewGuid();
 var actors=new List<(string,ushort,byte,ushort)>{("other",2,1,0),("me",1,1,0)};
 if(!BodySwitch43.Matches(actors,"me",1)||BodySwitch43.Matches(actors,"me",2))throw new Exception("binding");
 var rows=new[]{new BodySwitch43.Profile(a,true,true),new BodySwitch43.Profile(b,false,true)};
 Guid? current=a;int calls=0;
 (int,Guid?) Read()=>current.HasValue?(0,current):(3,null);
 int Set(Guid key,bool on){calls++;current=on?key:null;return 0;}
 if(!BodySwitch43.Apply(b,rows,Read,Set,out var msg)||current!=b||calls!=2)throw new Exception(msg);
 current=a;
 if(!BodySwitch43.Apply(a,rows,Read,Set,out msg)||calls!=2)throw new Exception("repeat");
 if(BodySwitch43.Apply(b,rows,Read,(k,on)=>k==b?4:Set(k,on),out msg)||current!=a)throw new Exception("rollback");
 current=Guid.NewGuid();calls=0;
 if(BodySwitch43.Apply(b,rows,Read,Set,out msg)||calls!=0)throw new Exception("foreign temporary");
 current=null;
 if(!BodySwitch43.Apply(b,rows,Read,Set,out msg)||current!=b||calls!=1)throw new Exception("empty");
 }
}
"@)
[Resonance.Shared.Test43]::Run()
'PASS gear flags, multi-character binding, one-shot profile switching, rollback, foreign temporary, empty and no-op'
