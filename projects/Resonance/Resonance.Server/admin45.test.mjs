import {test} from 'node:test'
import assert from 'node:assert/strict'
import {once} from 'node:events'
import {randomUUID} from 'node:crypto'
import {join} from 'node:path'
import {tmpdir} from 'node:os'
import {create} from './server.mjs'
import {administration} from './admin45.mjs'
const start=async app=>{app.listen(0,'127.0.0.1');await once(app,'listening');return 'http://127.0.0.1:'+app.address().port}
const close=app=>new Promise(resolve=>app.close(resolve))
function client(url){
 return async(k,body={},code=200,headers={})=>{
   const r=await fetch(url+'/v1/pair',{method:'POST',headers:{Authorization:'Bearer '+k.repeat(64),...headers},body:JSON.stringify({op:'sync',protocol:31,...body})})
   assert.equal(r.status,code)
   return {...await r.json(),count:r.headers.get('x-resonance-online'),revision:r.headers.get('x-resonance-revision')}
 }
}
test('45 online: includes unrelated users, UID dedup, TTL, unchanged revision and opt-in',async t=>{
 let at=0
 const app=create(':memory:',()=>at),call=client(await start(app));t.after(()=>close(app))
 const headers={'X-Resonance-Online':'1','X-Resonance-Delta':'40'}
 assert.equal((await call('B')).count,null)
 const a=await call('A',{},200,headers)
 assert.equal(a.count,'2');assert.deepEqual(a.friends,[])
 headers['X-Resonance-Base']=a.revision
 at=11000;await call('A',{},200,headers)
 at=21000;assert.equal((await call('A',{},200,headers)).count,'2')
 at=30000;const next=await call('A',{},200,headers)
 assert.equal(next.count,'1');assert.equal(next.unchanged,true)
 assert.equal((await call('A',{op:'leave'},200,headers)).count,null)
 assert.equal(app.admin45.overview().online,0)
})
test('45 actual pairing: command receipts, pending cancellation, UID ban, restart, unban and UTC+8 rollover',async t=>{
 const file=join(tmpdir(),randomUUID()+'.db')
 let at=0,app=create(file,()=>at),call=client(await start(app))
 t.after(()=>close(app))
 const a=(await call('A')).uid,b=(await call('B')).uid
 await call('A',{op:'invite',peer:b})
 const link=(await call('B',{op:'accept',peer:a})).friends[0].link
 const card={id:'3',ref:'A'.repeat(32),name:'hello'},shares={[link]:[card]}
 await call('A',{shares})
 const ask={op:'ask',peer:a,...card}
 await call('B',ask);await call('B',ask,400)
 const ticket=(await call('A',{shares})).requests[0].ticket
 await call('A',{op:'dismiss',peer:b,id:ticket,outcome:'started',shares})
 await call('B',ask)
 const m=app.admin45,v=m.overview()
 assert.deepEqual([v.online,v.peak,v.users,v.active,v.pairs,v.commands,v.executed],[2,2,2,2,1,2,1])
 assert.equal(m.lookup('X'),null);assert.equal(m.moderate(b,true).online,false)
 assert.equal((await call('A',{shares})).requests.length,0)
 await call('B',{},403);assert.ok(m.overview().recent.length)
 await close(app);at=16*3600000;app=create(file,()=>at);call=client(await start(app))
 await call('B',{},403)
 const w=app.admin45.overview()
 assert.deepEqual([w.active,w.peak,w.commands,w.bans,w.pairs],[0,2,2,1,1])
 assert.equal(app.admin45.moderate(b,false).banned,false)
 assert.equal((await call('B')).friends[0].link,link)
 assert.equal(app.admin45.overview().active,1)
 assert.equal(app.admin45.overview().audit.length,2)
})
test('45 isolated admin HTTP: login, exact lookup, confirmation, logout, session expiry and throttling',async t=>{
 let at=10
 const app=create(':memory:'),url=await start(app),uid=(await client(url)('A')).uid
 const panel=administration(app,()=>at),s=panel.start();await once(s,'listening')
 t.after(()=>close(app))
 const origin='http://127.0.0.1:'+s.address().port
 assert.equal(s.address().address,'127.0.0.1')
 assert.equal((await fetch(url+'/overview')).status,400)
 assert.match(await (await fetch(origin)).text(),/管理员登录/)
 assert.equal((await fetch(origin+'/admin45.js')).status,200)
 let token=''
 async function post(path,data={},status=200){
   const r=await fetch(origin+'/'+path,{method:'POST',headers:{origin,'Content-Type':'application/json',Authorization:'Bearer '+token},body:JSON.stringify(data)})
   assert.equal(r.status,status);return r.json()
 }
 await post('overview',{},401)
 const key=panel.key
 token=(await post('login',{key})).session
 assert.equal((await post('overview')).users,1)
 assert.deepEqual(Object.keys(await post('lookup',{uid})).sort(),['banned','online','pairs','uid'])
 await post('moderate',{uid,banned:true},400)
 assert.equal((await post('moderate',{uid,banned:true,confirm:uid})).banned,true)
 await post('moderate',{uid,banned:false,confirm:uid})
 await post('logout');await post('overview',{},401)
 token=(await post('login',{key})).session;at+=1800001;await post('overview',{},401)
 for(let i=0;i<5;i++)await post('login',{key:'wrong'},401)
 await post('login',{key},429)
})
import {simulate} from './demo45.mjs'
test('45 standalone demo uses a private in-memory pair and synthetic request',async t=>{
 const app=create(':memory:');t.after(()=>close(app))
 const users=await simulate(app)
 assert.equal(users.length,2)
 const v=app.admin45.overview()
 assert.deepEqual([v.online,v.users,v.pairs,v.commands,v.executed],[2,2,1,1,1])
})
