import {createServer} from 'node:http'
import {randomBytes,timingSafeEqual} from 'node:crypto'
import {readFileSync} from 'node:fs'
import {pathToFileURL} from 'node:url'
import {create} from './server.mjs'

// Local operator console only. Never mount these routes on /v1/pair.
export function administration(app,now=Date.now){
 const page=readFileSync(new URL('admin45.html',import.meta.url))
 const script=readFileSync(new URL('admin45.js',import.meta.url))
 const key=randomBytes(24).toString('base64url')
 let session='',until=0,failures=0,retryAt=0
 const api=app.admin45
 const server=createServer(async(req,res)=>{
   const host='127.0.0.1:'+server.address().port
   res.setHeader('Cache-Control','no-store')
   res.setHeader('Content-Security-Policy',"default-src 'none'; connect-src 'self'; script-src 'self'; style-src 'unsafe-inline'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'")
   res.setHeader('X-Content-Type-Options','nosniff')
   res.setHeader('Referrer-Policy','no-referrer')
   function send(code,data={}){
     res.writeHead(code,{'Content-Type':'application/json'});res.end(JSON.stringify(data))
   }
   if(req.socket.remoteAddress!=='127.0.0.1'||req.headers.host!==host)return send(403)
   if(req.method==='GET'&&(req.url==='/'||req.url==='/admin45.js')){
     const js=req.url!=='/'
     res.writeHead(200,{'Content-Type':(js?'text/javascript':'text/html')+'; charset=utf-8'})
     return res.end(js?script:page)
   }
   if(req.method!=='POST'||req.headers.origin!=='http://'+host||req.headers['content-type']!=='application/json')return send(403)
   try{
     let size=0,parts=[]
     for await(const chunk of req){size+=chunk.length;if(size>1024)return send(413);parts.push(chunk)}
     const data=JSON.parse(Buffer.concat(parts).toString())
     if(req.url==='/login'){
       if(now()<retryAt)return send(429)
       const supplied=Buffer.from(typeof data.key==='string'?data.key:'')
       if(supplied.length!==key.length||!timingSafeEqual(supplied,Buffer.from(key))){
         if(++failures>=5){retryAt=now()+60000;failures=0}
         return send(401)
       }
       failures=0;session=randomBytes(32).toString('hex');until=now()+1800000
       return send(200,{session})
     }
     if(!session||now()>=until||req.headers.authorization!=='Bearer '+session)return send(401)
     if(req.url==='/logout'){session='';return send(200)}
     if(req.url==='/overview')return send(200,api.overview())
     if(req.url==='/lookup'){const user=api.lookup(data.uid);return user?send(200,user):send(404)}
     if(req.url==='/moderate'&&data.confirm===data.uid){
       const user=api.moderate(data.uid,data.banned)
       return user?send(200,user):send(409)
     }
     send(400)
   }catch{send(400)}
 })
 server.requestTimeout=5000
 app.once('close',()=>server.close())
 return {key,start:()=>server.listen(0,'127.0.0.1')}
}
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href){
 const app=create(':memory:')
 const {simulate}=await import('./demo45.mjs')
 const users=await simulate(app)
 console.log('演示用户 UID：'+users.join(' / '))
 const panel=administration(app)
 const admin=panel.start()
 admin.once('listening',()=>{
   console.log('本地演示，仅模拟数据 http://127.0.0.1:'+admin.address().port)
   console.log('本次管理员口令（勿外发）：'+panel.key)
 })
 admin.once('close',()=>app.close())
}
