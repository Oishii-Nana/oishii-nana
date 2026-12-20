import {test} from 'node:test'
import assert from 'node:assert/strict'
import {once} from 'node:events'
import {create} from './server.mjs'
test('44: identity and mod name scoped by pairing; compatible old client; withdrawal',async t=>{
 const server=create(':memory:').listen(0,'127.0.0.1')
 await once(server,'listening');t.after(()=>server.close())
 async function send(k,body={}){
  const r=await fetch('http://127.0.0.1:'+server.address().port+'/v1/pair',{method:'POST',headers:{Authorization:'Bearer '+k.repeat(64)},body:JSON.stringify({op:'sync',protocol:31,...body})})
  assert.equal(r.status,200);return r.json()
 }
 const a=await send('A');assert.equal(a.ids44,true)
 async function pair(k){
   const user=await send(k)
   await send('A',{op:'invite',peer:user.uid})
   return (await send(k,{op:'accept',peer:a.uid})).friends[0].link
 }
 const b=await pair('B'),c=await pair('C')
 const gameId44={name:'Test Player',home:23}
 const status={version:'0.1.44.0',compat:38,statusFor:[b,c],busy:false,gameId44:{...gameId44,map:44,x:1},idsFor:[b]}
 const card={id:'12',name:'挥手',ref:'A'.repeat(32)}
 const catalogId='b'.repeat(32)
 await send('A',{status,catalogId,shares:{[b]:[{...card,name:'Example · 挥手'}],[c]:[card]}})
 const older={catalogId,status:{version:'0.1.38.0',compat:38,busy:false,statusFor:[b]}}
 const friend=(await send('B',older)).friends[0]
 assert.deepEqual(friend.gameId44,gameId44);assert.equal(friend.presence,null)
 assert.equal(friend.cards[0].name,'Example · 挥手')
 const hidden=(await send('C')).friends[0]
 assert.equal(hidden.gameId44,undefined);assert.equal(hidden.cards[0].name,'挥手')
 await send('B',{...older,op:'ask',peer:a.uid,id:card.id,ref:card.ref})
 const updated=await send('A',{status:{...status,idsFor:[]},catalogId,shares:{[b]:[card],[c]:[card]}})
 assert.equal(updated.requests[0].id,card.id)
 const revoked=(await send('B',older)).friends[0]
 assert.equal(revoked.gameId44,undefined);assert.equal(revoked.cards[0].name,'挥手')
 await send('A',{status:{...status,statusFor:[],idsFor:[],gameId44:null},catalogId,shares:{}})
 assert.equal((await send('B',older)).friends[0].cards.length,0)
})
