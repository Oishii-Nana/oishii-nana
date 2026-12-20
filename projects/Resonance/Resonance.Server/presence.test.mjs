import {test} from 'node:test';
import assert from 'node:assert/strict';
import {once} from 'node:events';
import {create} from './server.mjs';
test('mutual presence only, legacy fallback, expiry and no coordinates',async t=>{
 let time=0;
 const s=create(':memory:',()=>time).listen(0,'127.0.0.1');
 await once(s,'listening');t.after(()=>s.close());
 async function run(k,args={}){
   const r=await fetch('http://127.0.0.1:'+s.address().port+'/v1/pair',{method:'POST',headers:{Authorization:'Bearer '+k.repeat(64)},body:JSON.stringify({op:'sync',protocol:31,...args})});
   assert.equal(r.status,200);return r.json();
 }
 const a=await run('A'),b=await run('B');
 await run('A',{op:'invite',peer:b.uid});
 await run('B',{op:'accept',peer:a.uid});
 const p={name:'Player',home:9,map:3};
 await run('A',{nick:'演奏者',presence:{...p,coords:[4,7]}});
 assert.equal((await run('B')).friends[0].presence,null);
 assert.equal((await run('B',{protocol:undefined})).friends[0].nick,undefined);
 const peer=(await run('B',{presence:p})).friends[0];
 assert.deepEqual(peer.presence,p);assert.equal(peer.nick,'演奏者');
 time=12001;
 assert.equal((await run('B',{presence:p})).friends[0].presence,undefined);
});
