import {test} from 'node:test'
import assert from 'node:assert/strict'
import {once} from 'node:events'
import {create} from './server.mjs'
test('38 status, nickname, version, delta and recovery', async t=>{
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

 const status={version:'0.1.38.0',compat:38,statusFor:[l],busy:false}
 const card={name:'first',id:'12',ref:'A'.repeat(32)}
 const next={...card,id:'13'}
 const baseCatalog='a'.repeat(32),catalogId='b'.repeat(32)
 assert.equal(a.sync38,true)
 await send('A',{status,nick:'猫',catalogId:baseCatalog,shares:{[l]:[card,next]}})
 const friend=async()=> (await send('B')).friends[0]
 const f=await friend()
 assert.equal(f.nick,'猫');assert.equal(f.busy,false);assert.equal(f.version,status.version)
 const put=[{...next,name:'second'},{...card,id:'14'}]
 const patch={status:{...status,busy:true},catalogId,baseCatalog,catalogPatch:{[l]:{remove:['12'],put}}}
 await send('A',patch)
 assert.deepEqual((await friend()).cards,put)
 assert.equal((await friend()).busy,true)
 const ask={op:'ask',peer:a.uid,id:next.id,ref:next.ref}
 await send('B',ask,400)
 assert.equal((await send('A',patch)).resend,true)
 await send('A',{status,reuse:true,baseCatalog:catalogId})
 await send('B',{...ask,status:{...status,compat:39},catalogId},400)
 await send('B',ask)
 await send('A',{status:{...status,statusFor:[]},nick:'猫',catalogId,shares:{}})
 const muted=await friend()
 assert.equal(muted.busy,undefined);assert.equal(muted.nick,'');assert.deepEqual(muted.cards,[])
 await send('A',{op:'leave'})
 assert.equal((await send('A',patch)).resend,true)
})
