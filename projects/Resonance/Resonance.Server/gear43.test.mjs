import {test} from 'node:test'
import assert from 'node:assert/strict'
import {once} from 'node:events'
import {create} from './server.mjs'
test('equipment only: explicit capability, same grant, no full fallback, drop on downgrade',async t=>{
 const s=create(':memory:').listen(0,'127.0.0.1')
 await once(s,'listening');t.after(()=>s.close())
 async function send(key,body={},expected=200){
  const r=await fetch('http://127.0.0.1:'+s.address().port+'/v1/pair',{method:'POST',headers:{Authorization:'Bearer '+key.repeat(64)},body:JSON.stringify({op:'sync',protocol:31,...body})})
  assert.equal(r.status,expected);return r.json()
 }
 const a=await send('A'),b=await send('B')
 await send('A',{op:'invite',peer:b.uid})
 const link=(await send('B',{op:'accept',peer:a.uid})).friends[0].link
 const full={status:{version:'0.1.43.0',compat:38,statusFor:[link],busy:false,gear43:true},catalogId:'a'.repeat(32)}
 const d={name:'look',id:'d'+'1'.repeat(32),ref:'A'.repeat(32)}
 const c={...d,id:'b'+'2'.repeat(32)}
 const owner={...full,shares:{[link]:[d,c]}}
 const old={...owner,status:{...full.status,gear43:false}}
 const ask={...full,op:'askGear',peer:a.uid,id:d.id,ref:d.ref}
 await send('A',old);await send('B',ask,400)
 await send('A',owner)
 assert.equal((await send('B',full)).friends[0].gear43,true)
 await send('B',{...ask,id:c.id},400)
 await send('B',ask)
 const q=(await send('A',owner)).requests[0]
 assert.equal(q.gear43,true);assert.equal(q.id,d.id)
 assert.equal((await send('A',old)).requests.length,0)
 await send('A',owner);await send('B',{...ask,op:'ask'})
 assert.equal((await send('A',owner)).requests[0].gear43,undefined)
})
