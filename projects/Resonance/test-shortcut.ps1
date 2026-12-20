$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
$r=[Resonance.Shared.Shortcut]::new()
$r.Name='招呼';$r.Command='/wave';$r.Pattern='你好|挥手'
if($r.Tell -or $r.Validate() -or !$r.Matches('你好') -or !$r.Matches('挥手') -or $r.Matches('你好呀')){throw 'literal'}
if($r.PublicLabel() -match '你好|wave'){throw 'privacy'}
$r.RegexMode=$true;$r.Pattern='挥手[12]'
if($r.Validate() -or !$r.Matches('挥手2') -or $r.Matches('挥手22')){throw 'regex'}
$r.Pattern='['
if(!$r.Validate() -or $r.Matches('挥手2')){throw 'bad pattern'}
$r.Enabled=$false;$r.Pattern='test'
if($r.Matches('test')){throw 'disabled'}
$r.Command="/wave`n/wave"
if(!$r.Validate()){throw 'multiline'}
'PASS: opt-in, exact keywords, regex, privacy, disabled, multiline'
$book=[Resonance.Shared.EmoteLookup]::new()
$book.Add('挥手','/wave',[string[]]@('/挥手','/wavetest'))
foreach($msg in '星星 挥手','星星　挥手','星星  /wave','星星 /挥手','星星 WAVE'){
  $arg=[Resonance.Shared.EmoteLookup]::Argument('星星',$msg)
  if($book.Find($arg).Command -ne '/wave'){throw 'emote match'}
}
foreach($msg in '挥手','星星挥手','星星','其他 挥手','星星 ','星星 挥手 extra',"星星 挥手`n/wave",'星星 /unknown'){
  if($book.Find([Resonance.Shared.EmoteLookup]::Argument('星星',$msg))){throw 'unexpected match'}
}
if([Resonance.Shared.EmoteLookup]::Argument('','挥手')){throw 'unset prefix'}
if($book.ForPlayback('/wave').Name -ne '挥手' -or $book.ForPlayback('/挥手').Command -ne '/wave'){throw 'canonical playback'}
foreach($value in '挥手','/unknown','/wave extra',"/wave`n/wave",'/wave;','/wave '){
 if($book.ForPlayback($value)){throw 'invalid action'}
}
'PASS: playback limited to known single emote commands'
$book.Add('挥手','/other',[string[]]@('/example'))
if($book.Find('挥手') -or $book.Find('/wave').Command -ne '/wave'){throw 'ambiguous name'}
if([Resonance.Shared.Shortcut]::Character('角色','原服') -ne '角色@原服' -or [Resonance.Shared.Shortcut]::Character('角色','')){throw 'home world'}
'PASS: required prefix, spacing, localized emotes, alias, ambiguity, home world'
$designs=[Collections.Generic.Dictionary[guid,string]]::new()
$one=[guid]::NewGuid();$two=[guid]::NewGuid()
$designs[$one]='海边 休闲'
$key=''
$arg=[Resonance.Shared.EmoteLookup]::Argument('星星','星星 预设 海边 休闲')
if(![Resonance.Shared.DesignKeys]::Parse($arg,[ref]$key) -or [Resonance.Shared.DesignKeys]::Resolve($designs,$key) -ne $one){throw 'named design'}
$designs[$two]='海边 休闲'
if([Resonance.Shared.DesignKeys]::Resolve($designs,$key) -ne [guid]::Empty){throw 'ambiguous'}
$unique=[Resonance.Shared.DesignKeys]::Key($designs,$one)
if([Resonance.Shared.DesignKeys]::Resolve($designs,$unique) -ne $one){throw 'unique key'}
[void]$designs.Remove($one)
if([Resonance.Shared.DesignKeys]::Resolve($designs,$unique) -ne [guid]::Empty){throw 'removed'}
if([Resonance.Shared.DesignKeys]::Parse('装备 123',[ref]$key) -or [Resonance.Shared.DesignKeys]::Parse('预设名',[ref]$key)){throw 'unexpected command'}
'PASS: named design, duplicate disambiguation, deleted design, local-only gear'
$body=[Resonance.Shared.EmoteLookup]::Argument('星星','星星 体型　海边 休闲')
if(![Resonance.Shared.DesignKeys]::ParseBody($body,[ref]$key) -or [Resonance.Shared.DesignKeys]::Resolve($designs,$key) -ne $two){throw 'body name'}
if([Resonance.Shared.DesignKeys]::ParseBody('预设 海边 休闲',[ref]$key) -or [Resonance.Shared.DesignKeys]::Parse($body,[ref]$key)){throw 'mixed operation'}
'PASS: body command, full-width space, separate design routing'