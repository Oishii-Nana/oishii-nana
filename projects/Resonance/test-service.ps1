$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Preview/Resonance.dll"))
if([Resonance.Shared.ServiceAddress]::Normalize('') -ne 'http://127.0.0.1:17891'){throw 'local'}
if([Resonance.Shared.ServiceAddress]::Normalize('https://EXAMPLE.org/') -cne 'https://example.org'){throw 'origin'}
foreach($u in 'http://example.org','https://example.org/v1','https://user@example.org','https://example.org/?x','https://localhost'){
 if([Resonance.Shared.ServiceAddress]::Normalize($u)){throw "invalid $u"}
}
'PASS: local default, HTTPS origin, address validation'
if(![Resonance.Shared.ServiceAddress]::IsPrivateName('https://pair.example.ts.net')){throw 'private'}
if([Resonance.Shared.ServiceAddress]::IsPrivateName('https://foo.ts.net.example.org')){throw 'suffix'}
foreach($url in 'http://192.0.2.1','https://127.0.0.1','https://192.0.2.1:0','https://pair.example.ts.net/healthz','https://pair.example.ts.net/v1/pair'){
 if([Resonance.Shared.ServiceAddress]::Normalize($url)){throw 'invalid origin'}
}
$e=[System.Net.Http.HttpRequestException]::new('not-for-display',$null,[Net.HttpStatusCode]::Forbidden)
if([Resonance.Shared.ServiceAddress]::Failure($e,'https://pair.example.ts.net') -ne '访问被拒绝，请核对准入权限'){throw '403'}
'PASS: private name, IP, paths, sanitized errors'
$t=[Resonance.Shared.ServiceAddress]
if($t::Mode($t::Local) -ne '本机测试' -or $t::Mode('https://node.example.ts.net') -ne 'Tailscale 私网' -or $t::Mode('https://example.org') -ne 'HTTPS 服务'){throw 'mode'}
foreach($invalid in '000000000000','abc','AAAAAAAAAAAZ','https://example.com'){if(!$t::UidError($invalid,'000000000000')){throw 'uid'}}
if($t::UidError('  abcdef123456  ','000000000000')){throw 'valid uid'}
'PASS: endpoint modes, malformed/self UID, normalized UID'