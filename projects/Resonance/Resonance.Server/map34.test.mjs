import {test} from 'node:test'
import assert from 'node:assert/strict'
import {once} from 'node:events'
import {create} from './server.mjs'
test('mutual map gate: cards, ask, map transition, queue cancellation and mute', async t=>{
 const s=create(':memory:').listen(0,'127.0.0.1')
 await once(s,'listening');t.after(()=>s.close())
 async function send(k,body={},status=200){
  const r=await fetch('http://127.0.0.1:'+s.address().port+'/v1/pair',{method:'POST',headers:{Authorization:'Bearer '+k.repeat(64)},body:JSON.stringify({op:'sync',protocol:31,...body})})
  assert.equal(r.status,status);return r.json()
 }
 const a=await send('A'),b=await send('B')
 assert.equal(a.mapGate,true)
 await send('A',{op:'invite',peer:b.uid})
 const l=(await send('B',{op:'accept',peer:a.uid})).friends[0].link
 const info=(name,map)=>({sameMap:true,audience:[l],presence:{name,home:1,map}})
 const card={name:'item',id:'12',ref:'A'.repeat(32)},ask={op:'ask',peer:a.uid,...card}
 const owner={...info('Alice',3),shares:{[l]:[card]}}
 await send('A',owner)
 assert.deepEqual((await send('B')).friends[0].cards,[])
 await send('B',{...info('Bob',2),...ask},400)
 assert.deepEqual((await send('B',info('Bob',3))).friends[0].cards,[card])
 await send('B',{...info('Bob',3),...ask})
 assert.equal((await send('A',owner)).requests.length,1)
 await send('B',{...info('Bob',5),reuse:true})
 assert.equal((await send('A',owner)).requests.length,0)
 const f=(await send('B',{...info('Bob',3),audience:[]})).friends[0]
 assert.equal(f.presence,null);assert.deepEqual(f.cards,[])
 assert.equal((await send('A',owner)).friends[0].presence,null)
})
