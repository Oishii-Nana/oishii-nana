import {once} from 'node:events'
import {randomBytes} from 'node:crypto'
// Invoked only by the standalone in-memory demo, never by the normal service.
export async function simulate(app){
 app.listen(0,'127.0.0.1')
 await once(app,'listening')
 const url='http://127.0.0.1:'+app.address().port+'/v1/pair'
 const keys=[0,1].map(()=>randomBytes(32).toString('hex').toUpperCase())
 async function call(i,body={}){
   const r=await fetch(url,{method:'POST',headers:{Authorization:'Bearer '+keys[i]},body:JSON.stringify({op:'sync',protocol:31,...body})})
   if(!r.ok)throw Error('demo sync failed')
   return r.json()
 }
 const a=(await call(0)).uid,b=(await call(1)).uid
 await call(0,{op:'invite',peer:b})
 const link=(await call(1,{op:'accept',peer:a})).friends[0].link
 const card={id:'3',name:'演示动作',ref:'A'.repeat(32)}
 const shares={[link]:[card]}
 await call(0,{shares})
 await call(1,{op:'ask',peer:a,...card})
 const [q]=(await call(0,{shares})).requests
 await call(0,{op:'dismiss',peer:b,id:q.ticket,outcome:'started',shares})
 const timer=setInterval(async()=>{
   for(const [i,uid] of [a,b].entries()){
     if(!app.admin45.lookup(uid)?.banned)await call(i,i===0?{shares}:{}).catch(()=>{})
   }
 },4000)
 timer.unref();app.once('close',()=>clearInterval(timer))
 return [a,b]
}
