import {monitor} from './monitor45.mjs';
import {DatabaseSync} from 'node:sqlite';
import {randomBytes,createHash} from 'node:crypto';
import {createServer} from 'node:http';
import {pathToFileURL} from 'node:url';
import {fileURLToPath} from 'node:url';

import {gzip} from 'node:zlib';
import {performance} from 'node:perf_hooks';
const empty40=Object.freeze([]);
const digests40=new WeakMap();
function digest40(cards){
 if(!digests40.has(cards))digests40.set(cards,createHash('sha256').update(JSON.stringify(cards)).digest('hex'));
 return digests40.get(cards);
}
export function create(file,now=Date.now){
 const db=new DatabaseSync(file);
 db.exec('CREATE TABLE IF NOT EXISTS users(uid TEXT PRIMARY KEY, digest TEXT UNIQUE); CREATE TABLE IF NOT EXISTS edges(a TEXT,b TEXT,kind TEXT,PRIMARY KEY(a,b))');
 const get=(s,...args)=>db.prepare(s).get(...args);
 const run=(s,...args)=>db.prepare(s).run(...args);
 const edges=(a,k)=>db.prepare('SELECT b FROM edges WHERE a=? AND kind=?').all(a,k).map(r=>r.b);
 db.exec("CREATE TABLE IF NOT EXISTS links(a TEXT,b TEXT,id TEXT,PRIMARY KEY(a,b)); INSERT OR IGNORE INTO links SELECT a,b,hex(randomblob(16)) FROM edges WHERE kind='friend' AND a<b");
 const live=new Map(), inbox=new Map(),receipts=new Map();
 const started=performance.now();
 const totals={requests:0,errors:0,bytesIn:0,bytesOut:0,unchanged:0,delta:0,full:0,gzip:0,elapsedMs:0,peakOnline:0};
 const online=u=>live.has(u)&&now()-live.get(u).time<12000;
 // One shared snapshot per 30 seconds, outside the per-user revision.
 let refresh45=-Infinity,total45=0;
 function population45(){
   const at=now();
   if(at>=refresh45||at<refresh45-30000){
     total45=0;
     for(const session of live.values())if(at-session.time<12000)total45++;
     refresh45=at+30000;
   }
   return total45;
 }
 const link=(x,y)=>get('SELECT id FROM links WHERE a=? AND b=?',...[x,y].sort())?.id;
 const mutual=(x,y,l)=>!!(l&&x?.identity&&y?.identity&&(!x.audience||x.audience.has(l))&&(!y.audience||y.audience.has(l)));
 const compatible=(x,y,l)=>!x?.limited&&!y?.limited||mutual(x,y,l)&&x.identity.map===y.identity.map;
 const allowed=(u,v,id,ref,guest=live.get(v))=>online(u)&&compatible(live.get(u),guest,link(u,v))&&live.get(u).catalog.get(v)?.some(c=>c.id===id&&c.ref&&c.ref===ref);
 function prune(){
   for(const [k,r] of receipts)if(now()>=r.until)receipts.delete(k);
   for(const [k,q] of inbox)if((q.gear43&&live.get(q.to)?.status?.gear43!==true)||now()>=q.until||!online(q.from)||!allowed(q.to,q.from,q.id,q.ref))inbox.delete(k);
 }
 const admin=monitor(db,now,live,online,uid=>{
   live.delete(uid);
   for(const [k,q] of inbox)if(q.from===uid||q.to===uid)inbox.delete(k);
   for(const k of receipts.keys())if(k.split(':').includes(uid))receipts.delete(k);
   refresh45=-Infinity;
 },()=>server.stats40());
 const check=ok=>{if(!ok)throw Error('Invalid request')};
 function handle(token,{op,peer:b,shares,id,ref,reuse,outcome,protocol,nick,presence,sameMap,audience,status,baseCatalog,catalogId,catalogPatch}){
   check(/^[A-F0-9]{64}$/.test(token));
   // Separate operation: legacy services must reject rather than apply a full design.
   const gear43=op==='askGear';
   if(gear43)op='ask';
   const hash=createHash('sha256').update(token).digest('hex');
   let a=get('SELECT uid FROM users WHERE digest=?',hash)?.uid;
   if(!a){
     check(op==='sync');
     a=randomBytes(6).toString('hex').toUpperCase();
     run('INSERT INTO users VALUES(?,?)',a,hash);
   }
   if(admin.blocked(a))throw Error('Suspended');
   if(op==='leave'){
     live.delete(a);prune();return {offline:true};
   }
   const previous=live.get(a);
   if(status!=null){
     check(protocol===31&&typeof status.busy==='boolean'&&Number.isSafeInteger(status.compat)&&status.compat>0&&typeof status.version==='string'&&/^\d{1,5}(\.\d{1,5}){3}$/.test(status.version));
     check(Array.isArray(status.statusFor)&&status.statusFor.length<=64&&status.statusFor.every(k=>typeof k==='string'&&k.length===32));
     if(status.gameId44!=null){
       const {name,home}=status.gameId44;
       check(typeof name==='string'&&name.trim().length>0&&name.length<=64&&!/[@\x00-\x1f]/.test(name)&&Number.isInteger(home)&&home>0&&home<65535);
       check(Array.isArray(status.idsFor)&&status.idsFor.length<=64&&status.idsFor.every(k=>typeof k==='string'&&k.length===32&&status.statusFor.includes(k)));
       status={...status,gameId44:{name,home}};
     }
     if(!reuse)check(typeof catalogId==='string'&&/^[a-f0-9]{32}$/.test(catalogId));
     if((reuse||catalogPatch!=null)&&(!online(a)||!baseCatalog||previous.catalogId!==baseCatalog))return {resend:true};
   }
   if(catalogPatch!=null){
     check(status&&op==='sync'&&!reuse&&shares==null&&typeof catalogPatch==='object'&&Object.keys(catalogPatch).length<=128);
     shares={...previous.shares};
     for(const [key,{remove,put}] of Object.entries(catalogPatch)){
       check(/^[a-fA-F0-9]{32}$/.test(key)&&Array.isArray(remove)&&Array.isArray(put));
       const items=new Map((shares[key]??[]).map(c=>[c.id,c]));
       for(const id of remove)items.delete(id);
       for(const card of put)items.set(card.id,card);
       shares[key]=[...items.values()];
     }
   }
   if(reuse===true){
     check(op==='sync'&&shares===undefined);
     if(!online(a))return {resend:true};
     shares=live.get(a).shares;
   }
   prune();
   const modern=protocol===31;
   const nickname=modern&&typeof nick==='string'&&nick.length<=20&&!/[\x00-\x1f]/.test(nick)?nick:'';
   let identity=null;
   if(modern&&presence!=null){
     const {name,home,map}=presence;
     check(typeof name==='string'&&name.length>0&&name.length<=64&&!/[@\x00-\x1f]/.test(name)&&Number.isInteger(home)&&home>0&&home<=65535&&Number.isInteger(map)&&map>0&&map<=4294967295);
     identity={name,home,map};
   }
   const limited=modern&&sameMap===true;
   if(limited&&identity)check(Array.isArray(audience)&&audience.length<=64&&audience.every(k=>typeof k==='string'&&k.length===32));
   const info={status,catalogId:reuse?previous.catalogId:catalogId,identity,limited,audience:limited?new Set(identity?audience:[]):null};
   if(op==='ask'){
     if(gear43)check(modern&&status?.gear43===true&&live.get(b)?.status?.gear43===true&&typeof id==='string'&&/^d[a-f0-9]{32}$/.test(id));
     check(!live.get(b)?.status?.busy&&(!status||!live.get(b)?.status||status.compat===live.get(b).status.compat));
     check(typeof b==='string'&&link(a,b)&&allowed(b,a,id,ref,info)&&!inbox.has(a+':'+b));
   }else if(op==='dismiss'){
     check(inbox.get(b+':'+a)?.ticket===id&&typeof id==='string');
   }else if(op!=='sync'){
     check(typeof b==='string'&&a!==b&&get('SELECT 1 FROM users WHERE uid=?',b));
     const kind=(x,y)=>get('SELECT kind FROM edges WHERE a=? AND b=?',x,y)?.kind;
     const set=(x,y,k)=>run('INSERT OR REPLACE INTO edges VALUES(?,?,?)',x,y,k);
     const del=(x,y)=>run('DELETE FROM edges WHERE a=? AND b=?',x,y);
     const ab=kind(a,b),ba=kind(b,a);
     if(op==='unblock'){check(ab==='blocked');del(a,b)}
     else{
       check(ab!=='blocked'&&ba!=='blocked');
       switch(op){
         case 'invite': check(!admin.blocked(b)&&!ab&&!ba&&edges(b,'pending').length<100&&get("SELECT count(*) n FROM edges WHERE b=? AND kind='pending'",a).n<50);set(b,a,'pending');break;
         case 'reject': check(ab==='pending');del(a,b);break;
         case 'accept': check(!admin.blocked(b)&&ab==='pending'&&edges(a,'friend').length<64&&edges(b,'friend').length<64);set(a,b,'friend');set(b,a,'friend');
           run('INSERT INTO links VALUES(?,?,?)',...[a,b].sort(),randomBytes(16).toString('hex'));break;
         case 'remove':case 'block':
           check(ab==='friend'||ab==='pending');del(a,b);del(b,a);
           run('DELETE FROM links WHERE a=? AND b=?',...[a,b].sort());
           if(op==='block')set(a,b,'blocked');break;
         default:check(false);
       }
     }

   }
   const catalog=new Map();
   const friends=edges(a,'friend').map(uid=>{
     const current=link(a,uid);
     const list=op==='accept'&&uid===b?[]:shares?.[current]??[];
     check(Array.isArray(list)&&list.length<=2000);
     // Only server-owned validated arrays may bypass card parsing.
     if(previous?.shares[current]===list)catalog.set(uid,list);
     else catalog.set(uid,list.map(({id,name,ref})=>{
       check(typeof id==='string'&&/^(?:\d{1,8}|[sdbc][a-f0-9]{32})$/.test(id)&&typeof name==='string'&&name.length<=224);
       if(ref!=null)check(typeof ref==='string'&&/^[A-F0-9]{32}$/.test(ref));
       return ref?{id,name,ref}:{id,name};
     }));
     const cached=previous?.shares[current],fresh=catalog.get(uid);
     if(cached&&cached!==fresh&&cached.length===fresh.length&&cached.every((c,i)=>c.id===fresh[i].id&&c.name===fresh[i].name&&c.ref===fresh[i].ref))catalog.set(uid,cached);
     const other=live.get(uid);
     const online=!!other&&now()-other.time<12000;
     const visible=!other?.status||other.status.statusFor.includes(current);
     const show=visible&&modern&&online&&op!=='accept'&&other.status;
     const sharedId=show&&show.gameId44&&show.idsFor.includes(current)?show.gameId44:null;
     return {uid,link:current,online,...(sharedId?{gameId44:sharedId}:{}),...(show?{version:show.version,compat:show.compat,busy:show.busy,...(show.gear43===true?{gear43:true}:{})}:{}),...(modern&&online&&op!=='accept'?{nick:visible?other.nickname:"",presence:mutual(info,other,current)?other.identity:null}:{}),cards:online&&op!=='accept'&&compatible(info,other,current)?other.catalog.get(a)??empty40:empty40};
   });
   // Keep live in heartbeat order so peak tracking can expire only the oldest entries.
   live.delete(a);
   live.set(a,{time:now(),day45:previous?.day45,view:previous?.view,nickname,...info,catalog,shares:Object.fromEntries(friends.map(f=>[f.link,catalog.get(f.uid)]))});
   if(op==='ask')receipts.delete(a+':'+b);
   if(op==='ask')inbox.set(a+':'+b,{from:a,to:b,id,ref,...(gear43?{gear43:true}:{}),ticket:randomBytes(12).toString('hex'),until:now()+30000});
   else if(op==='dismiss'){
     inbox.delete(b+':'+a);
     receipts.set(b+':'+a,{value:['started','declined','failed','copied'].includes(outcome)?outcome:'handled',until:now()+15000});
   }
   else if(op!=='sync'){
     receipts.delete(a+':'+b);receipts.delete(b+':'+a);
     live.get(b)?.catalog.delete(a);
   }
   prune();
   for(const f of friends){
     f.pending=inbox.get(a+':'+f.uid)?.id;
     f.receipt=receipts.get(a+':'+f.uid)?.value;
   }
   const requests=[...inbox.values()].filter(q=>q.to===a&&(!q.gear43||status?.gear43===true)).map(q=>({...q,ms:q.until-now()}));
   return {...(modern?{protocol:31,mapGate:true,sync38:true,ids44:true}:{}),uid:a,requests,incoming:edges(a,'pending'),blocked:edges(a,'blocked'),friends};
 }
 // Hash the authorized projection only. Never retain a second copy of the peer catalogs.
 function project40(result,base,res,sync){
   const self=live.get(result.uid),old=self.view;
   const rows=result.friends.map(({cards,...meta})=>({...meta,cards:digest40(cards)}));
   const rev=createHash('sha256').update(JSON.stringify({...result,friends:rows})).digest('hex');
   if(sync&&!result.requests.length&&base===rev&&old?.rev===base){
     totals.unchanged++;res.setHeader('X-Resonance-Unchanged','1');return {unchanged:true};
   }
   const index=new Map(rows.map(row=>[row.link,{meta:JSON.stringify(row),cards:row.cards}]));
   self.view={rev,index};
   res.setHeader('X-Resonance-Revision',rev);
   if(!base||old?.rev!==base){totals.full++;return result}
   const changed=[];
   for(const f of result.friends){
     const before=old.index.get(f.link),after=index.get(f.link);
     if(before?.meta!==after.meta)changed.push(before?.cards===after.cards?{...f,cards:null}:f);
   }
   totals.delta++;
   return {...result,base40:base,order40:rows.map(f=>f.link),friends:changed};
 }
 const server=createServer(async(req,res)=>{
   res.setHeader('Cache-Control','no-store');
   if(req.method==='GET'&&req.url==='/healthz'){res.end('ok');return}
   const start=performance.now();totals.requests++;
   const end=data=>{totals.bytesOut+=Buffer.byteLength(data);totals.elapsedMs+=performance.now()-start;res.end(data)};
   try{
     check(req.method==='POST'&&req.url==='/v1/pair'&&!req.headers.origin);
     const match=/^Bearer ([A-F0-9]{64})$/.exec(req.headers.authorization??'');
     check(match);
     let size=0;const parts=[];
     for await(const chunk of req){size+=chunk.length;check(size<=262144);parts.push(chunk)}
     totals.bytesIn+=size;const body=JSON.parse(Buffer.concat(parts).toString());
     check(body&&typeof body==='object'&&typeof body.op==='string');
     if(body.peer!==undefined)check(typeof body.peer==='string');
     db.exec('BEGIN IMMEDIATE');
     let result;
     try{
       result=handle(match[1],body);
       let peak;
       if(result.uid){
         peak=admin.record(result.uid,body.op,body.outcome);
       }
       db.exec('COMMIT');admin.commit(peak)
     }
     catch(e){db.exec('ROLLBACK');throw e}
     const delta=req.headers['x-resonance-delta']==='40'&&result.sync38;
     if(result.uid&&req.headers['x-resonance-online']==='1')
       res.setHeader('X-Resonance-Online',String(population45()));
     if(delta)result=project40(result,req.headers['x-resonance-base'],res,body.op==='sync');
     else if(result.uid)live.get(result.uid).view=null;
     const json=JSON.stringify(result);
     res.setHeader('Content-Type','application/json');
     if(!delta&&body.op==='sync'&&result.requests?.length===0){
       const rev=createHash('sha256').update(json).digest('hex');
       if(body.revision===rev){res.setHeader('X-Resonance-Unchanged','1');totals.unchanged++;end('{"unchanged":true}');return}
       res.setHeader('X-Resonance-Revision',rev);
     }
     if(!delta)totals.full++;
     if(json.length>=1024&&req.headers['accept-encoding']?.split(',').some(e=>e.trim()==='gzip')){
       res.setHeader('Vary','Accept-Encoding');
       gzip(json,{level:3},(err,data)=>{
         if(res.destroyed)return;
         if(err||data.length>=Buffer.byteLength(json))return end(json);
         totals.gzip++;res.setHeader('Content-Encoding','gzip');end(data);
       });return;
     }
     end(json);
   }catch(e){
     totals.errors++;
     const suspended=e.message==='Suspended';
     admin.error(suspended?'封禁拦截':e.message==='Invalid request'||e instanceof SyntaxError?'请求被拒绝':e.code==='ERR_SQLITE_ERROR'?'数据库异常':'服务处理异常');
     res.writeHead(suspended?403:400);end('{}')
   }
 });
 server.admin45=admin.api;
 server.stats40=()=>({...totals,online:[...live.keys()].filter(online).length,uptimeSeconds:Math.floor((performance.now()-started)/1000),rss:process.memoryUsage().rss});
 let ticks=0;
 const expire=setInterval(()=>{for(const uid of live.keys())if(!online(uid))live.delete(uid);prune();totals.peakOnline=Math.max(totals.peakOnline,live.size);if(++ticks%12===0&&process.env.RESONANCE_STATS==="1")console.log(JSON.stringify(server.stats40()))},5000);
 expire.unref();
 server.requestTimeout=15000;
 server.on('close',()=>{clearInterval(expire);db.close()});
 return server;
}
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href){
 const port=Number(process.env.RESONANCE_PORT||17891);
 const app=create(process.env.RESONANCE_DB||fileURLToPath(new URL('./Resonance.db',import.meta.url)));
 app.listen(port,'127.0.0.1',()=>console.log('Resonance 127.0.0.1:'+port));
 for(const sig of ['SIGTERM','SIGINT'])process.once(sig,()=>app.close());
}