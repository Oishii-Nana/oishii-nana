import {test} from 'node:test'
import assert from 'node:assert/strict'
import {once} from 'node:events'
import {create} from './server.mjs'
import {randomBytes} from 'node:crypto'
test('40: peer projection, gzip, expiry, revocation, stale base, mixed versions, local stats',async t=>{
 let at=0
 const s=create(':memory:',()=>at).listen(0,'127.0.0.1')
 await once(s,'listening');t.after(()=>s.close())
 const url='http://127.0.0.1:'+s.address().port
 const revisions={}
 async function call(k,body={},base=revisions[k],modern=true,enc='identity'){
   const headers={Authorization:'Bearer '+k.repeat(64),'Accept-Encoding':enc}
   if(modern){headers['X-Resonance-Delta']='40';if(base)headers['X-Resonance-Base']=base}
   const before=s.stats40().bytesOut
   const r=await fetch(url+'/v1/pair',{method:'POST',headers,body:JSON.stringify({op:'sync',protocol:31,...body})})
   const text=await r.text();assert.equal(r.status,200)
   const data=JSON.parse(text)
   if(!data.unchanged)revisions[k]=r.headers.get('x-resonance-revision')
   return {...data,wire:s.stats40().bytesOut-before,encoding:r.headers.get('content-encoding')}
 }
 const a=await call('A'),b=await call('B'),c=await call('C')
 for(const [k,u] of [['A',a],['C',c]]){
   await call(k,{op:'invite',peer:b.uid})
   await call('B',{op:'accept',peer:u.uid})
 }
 const baseline=await call('B',{},null)
 const l=baseline.friends.find(f=>f.uid===a.uid).link
 const m=baseline.friends.find(f=>f.uid===c.uid).link
 const cards=Array.from({length:100},(_,i)=>({name:'动作示例'+i,id:String(i+1),ref:randomBytes(16).toString('hex').toUpperCase()}))
 const status={version:'0.1.40.0',compat:38,statusFor:[l],busy:false}
 const cat='a'.repeat(32)
 await call('A',{catalogId:cat,status,shares:{[l]:cards}})
 await call('C',{shares:{[m]:cards}})
 const full=await call('B',{},null,false)
 assert.equal(full.friends.length,2);assert.equal(full.encoding,null)
 const compressed=await call('B',{},null,true,'gzip')
 assert.equal(compressed.encoding,'gzip');assert.ok(compressed.wire<full.wire)
 assert.deepEqual(compressed.friends,full.friends)
 const rev=revisions.B
 assert.equal((await call('B')).unchanged,true)
 await call('A',{reuse:true,baseCatalog:cat,status:{...status,busy:true}})
 const change=await call('B')
 assert.equal(change.base40,rev);assert.equal(change.friends.length,1);assert.equal(change.friends[0].cards,null)
 assert.equal(change.friends[0].busy,true);assert.equal(change.order40.length,2)
 console.log({full:full.wire,gzip:compressed.wire,busyDelta:change.wire})
 const recover=await call('B',{},rev)
 assert.equal(recover.base40,undefined);assert.deepEqual(recover.friends.find(f=>f.uid===a.uid).cards,cards)
 await call('A',{shares:{[l]:cards},sameMap:true})
 assert.deepEqual((await call('B')).friends[0].cards,[])
 await call('A',{shares:{[l]:cards}})
 assert.equal((await call('B')).friends[0].cards.length,100)
 await call('A',{shares:{}})
 assert.deepEqual((await call('B')).friends[0].cards,[])
 const removed=await call('B',{op:'remove',peer:a.uid})
 assert.deepEqual(removed.order40,[m])
 at=11000;await call('B');at=12500
 const expired=await call('B')
 assert.equal(expired.friends[0].online,false);assert.deepEqual(expired.friends[0].cards,[])
 assert.equal(s.stats40().online,1);assert.ok(s.stats40().unchanged>0)
 assert.ok(Object.values(s.stats40()).every(Number.isFinite))
 assert.equal((await fetch(url+'/stats')).status,400)
})
