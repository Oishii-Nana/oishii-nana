import {test} from 'node:test'
import assert from 'node:assert/strict'
import {once} from 'node:events'
import {create} from './server.mjs'
test('both directions: change nickname, two preset classes, wait, revoke, stale request and reconnect',async t=>{
 let now=1
 const srv=create(':memory:',()=>now).listen(0,'127.0.0.1')
 await once(srv,'listening');t.after(()=>srv.close())
 const run=async (key,args={},status=200)=>{
   const r=await fetch('http://127.0.0.1:'+srv.address().port+'/v1/pair',{method:'POST',headers:{Authorization:'Bearer '+key.repeat(64)},body:JSON.stringify({op:'sync',protocol:31,nick:'same',...args})})
   assert.equal(r.status,status);return r.json()
 }
 const a=(await run('A')).uid,b=(await run('B')).uid
 assert.notEqual(a,b)
 await run('A',{op:'invite',peer:b})
 const l=(await run('B',{op:'accept',peer:a})).friends[0].link
 for(const [owner,guest,peer] of [['A','B',a],['B','A',b]]){
   await run(owner,{nick:'renamed'})
   const f=(await run(guest)).friends[0];assert.equal(f.uid,peer);assert.equal(f.nick,'renamed')
   for(const id of ['d','b']){
     const c={id:id+'a'.repeat(32),ref:'C'.repeat(32),name:'item'}
     const ask={op:'ask',peer,...c}
     await run(owner,{shares:{}})
     assert.deepEqual((await run(guest)).friends[0].cards,[])
     await run(guest,ask,400)
     await run(owner,{shares:{[l]:[c]}})
     assert.deepEqual((await run(guest)).friends[0].cards,[c])
     await run(guest,ask)
     const q=(await run(owner,{reuse:true})).requests[0]
     now+=2000
     assert.equal((await run(owner,{reuse:true})).requests[0].ticket,q.ticket)
     assert.deepEqual((await run(owner,{shares:{}})).requests,[])
     assert.deepEqual((await run(guest)).friends[0].cards,[])
     await run(guest,ask,400)
     await run(owner,{shares:{[l]:[c]}})
     await run(guest,ask)
     now+=13000
     assert.ok((await run(owner,{reuse:true})).resend)
     assert.deepEqual((await run(owner)).requests,[])
     assert.equal((await run(guest)).friends[0].uid,peer)
   }
 }
})
