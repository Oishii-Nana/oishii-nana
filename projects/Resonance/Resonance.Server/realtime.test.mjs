import {test} from 'node:test';
import assert from 'node:assert/strict';
import {randomBytes} from 'node:crypto';
import {mkdtempSync,rmSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {join} from 'node:path';
import {once} from 'node:events';
import {create} from './server.mjs';

test('two independent clients: pairing, delta, request, revocation, leave and persistent restart',async t=>{
 const dir=mkdtempSync(join(tmpdir(),'resonance-test-'));
 let server,url;
 async function start(){
   server=create(join(dir,'pair.db')).listen(0,'127.0.0.1');
   await once(server,'listening');url='http://127.0.0.1:'+server.address().port;
   assert.equal(await (await fetch(url+'/healthz')).text(),'ok');
 }
 const close=()=>new Promise(resolve=>server.close(resolve));
 t.after(async()=>{if(server.listening)await close();rmSync(dir,{recursive:true,force:true})});
 await start();
 function client(){
   const token=randomBytes(32).toString('hex').toUpperCase();
   return async (args={})=>{
     const r=await fetch(url+'/v1/pair',{method:'POST',headers:{Authorization:'Bearer '+token},body:JSON.stringify({op:'sync',...args})});
     assert.equal(r.status,200);
     return {...await r.json(),rev:r.headers.get('x-resonance-revision')};
   };
 }
 const A=client(),B=client();
 const a=await A(),b=await B();
 assert.notEqual(a.uid,b.uid);
 assert.ok((await B({reuse:true,revision:b.rev})).unchanged);
 await A({op:'invite',peer:b.uid});
 assert.deepEqual((await B({reuse:true,revision:b.rev})).incoming,[a.uid]);
 const link=(await B({op:'accept',peer:a.uid})).friends[0].link;
 const card={id:'16',name:'挥手',ref:'E'.repeat(32)};
 const shared=await A({shares:{[link]:[card]}});
 const seen=await B({reuse:true});
 assert.deepEqual(seen.friends[0].cards,[card]);
 assert.ok((await A({reuse:true,revision:shared.rev})).unchanged);
 await B({op:'ask',peer:a.uid,...card});
 assert.equal((await A({reuse:true,revision:shared.rev})).requests.length,1);
 assert.deepEqual((await A({shares:{}})).requests,[]);
 assert.deepEqual((await B({reuse:true,revision:seen.rev})).friends[0].cards,[]);
 await A({op:'leave'});
 assert.equal((await B()).friends[0].online,false);
 await close();await start();
 assert.ok((await A({reuse:true})).resend);
 const again=await A();assert.equal(again.uid,a.uid);assert.equal(again.friends[0].link,link);
 assert.deepEqual((await B()).friends[0].cards,[]);
});
test('50 identities: concurrent sync and unchanged heartbeat',async t=>{
 const s=create(':memory:').listen(0,'127.0.0.1');
 await once(s,'listening');t.after(()=>s.close());
 const url='http://127.0.0.1:'+s.address().port+'/v1/pair';
 const ids=await Promise.all(Array.from({length:50},async()=>{
   const headers={Authorization:'Bearer '+randomBytes(32).toString('hex').toUpperCase()};
   const post=body=>fetch(url,{method:'POST',headers,body:JSON.stringify(body)});
   const first=await post({op:'sync'});
   const revision=first.headers.get('x-resonance-revision');
   const {uid}=await first.json();
   assert.ok(uid&&revision);
   const next=await post({op:'sync',reuse:true,revision});
   assert.equal((await next.json()).unchanged,true);
   return uid;
 }));
 assert.equal(new Set(ids).size,50);
});