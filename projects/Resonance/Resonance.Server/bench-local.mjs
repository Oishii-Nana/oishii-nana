// Local HTTP only. 60 logical ticks, not a real-time capacity test.
import {create} from './server.mjs'
import {once} from 'node:events'
import {randomBytes} from 'node:crypto'
for (const n of [1,2]) for (const interval of [8,25]){
 let clock=0
 const s=create(':memory:',()=>clock).listen(0,'127.0.0.1')
 await once(s,'listening')
 const clients=Array.from({length:n},()=>({key:randomBytes(32).toString('hex').toUpperCase()}))
 let bytes=0,full=0,requests=0,latencies=[]
 async function call(c,op='sync',args={}){
   const start=performance.now()
   const body=JSON.stringify({op,...args})
   const r=await fetch('http://127.0.0.1:'+s.address().port+'/v1/pair',{method:'POST',headers:{Authorization:'Bearer '+c.key},body})
   const raw=await r.text()
   if(!r.ok)throw Error('local request failed')
   c.rev=r.headers.get('x-resonance-revision')??c.rev
   bytes+=Buffer.byteLength(body)+Buffer.byteLength(raw);requests++;latencies.push(performance.now()-start)
   return JSON.parse(raw)
 }
 try{
   for(const c of clients)c.uid=(await call(c)).uid
   let link=''
   if(n===2){
     await call(clients[0],'invite',{peer:clients[1].uid})
     link=(await call(clients[1],'accept',{peer:clients[0].uid})).friends[0].link
   }
   const shares=n===2?{[link]:Array.from({length:100},(_,i)=>({id:String(i+1),name:'操作'+i,ref:'D'.repeat(32)}))}:{}
   for(const c of clients)await call(c,'sync',{shares})
   bytes=requests=0;latencies=[]
   const cpu=process.cpuUsage()
   for(let i=0;i<60;i++){
     clock+=1000
     await Promise.all(clients.map(async c=>{
       const fresh=i%interval===0;if(fresh)full++
       const r=await call(c,'sync',{revision:c.rev,...(fresh?{shares,peer:"",id:"",ref:"",outcome:""}:{reuse:true}),...(interval===25?{protocol:31}:{})})
       if(r.resend||r.friends?.some(f=>!f.online))throw Error('expired')
     }))
   }
   const used=process.cpuUsage(cpu)
   console.log({clients:n,interval,requests,full,bytes,cpuMs:(used.user+used.system)/1000,p95Ms:+latencies.sort((a,b)=>a-b)[Math.ceil(.95*requests)-1].toFixed(2)})
 }finally{await new Promise(res=>s.close(res))}
}
