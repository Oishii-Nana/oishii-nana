import {performance} from 'node:perf_hooks'

// No second database connection; the caller owns the pair transaction.
export function monitor(db,now,live,online,evict,stats){
 db.exec(`
 CREATE TABLE IF NOT EXISTS admin45(uid TEXT PRIMARY KEY,banned INTEGER NOT NULL DEFAULT 0,day INTEGER);
 CREATE INDEX IF NOT EXISTS admin45day ON admin45(day);
 CREATE TABLE IF NOT EXISTS metric45(id INTEGER PRIMARY KEY,peak INTEGER DEFAULT 0,commands INTEGER DEFAULT 0,executed INTEGER DEFAULT 0);
 INSERT OR IGNORE INTO metric45(id) VALUES(1);
 CREATE TABLE IF NOT EXISTS audit45(id INTEGER PRIMARY KEY,at INTEGER,uid TEXT,action TEXT);`)
 const stmt=sql=>db.prepare(sql)
 const active=stmt('INSERT INTO admin45(uid,day) VALUES(?,?) ON CONFLICT(uid) DO UPDATE SET day=excluded.day')
 const command=stmt('UPDATE metric45 SET commands=commands+1 WHERE id=1')
 const executed=stmt('UPDATE metric45 SET executed=executed+1 WHERE id=1')
 const peak=stmt('UPDATE metric45 SET peak=max(peak,?) WHERE id=1')
 const day=()=>Math.floor((now()+28800000)/86400000)
 const banned=new Set(stmt('SELECT uid FROM admin45 WHERE banned=1').all().map(x=>x.uid))
 const errors=[]
 let highest=stmt('SELECT peak FROM metric45 WHERE id=1').get().peak
 let cpu=process.cpuUsage(),wall=performance.now(),cpuRate=0
 function error(kind){
   const at=now(),last=errors[0]
   if(last?.kind===kind&&at-last.at<60000){last.count++;last.at=at;return}
   errors.unshift({at,kind,count:1});if(errors.length>60)errors.pop()
 }
 function record(uid,op,outcome){
   const current=live.get(uid),today=day()
   if(current.day45!==today)active.run(uid,today)
   current.day45=today
   if(op==='ask'||op==='askGear')command.run()
   if(op==='dismiss'&&outcome==='started')executed.run()
   if(live.size>highest){
     for(const key of live.keys()){
       if(online(key))break
       live.delete(key)
     }
     if(live.size>highest){peak.run(live.size);return live.size}
   }
 }
 function lookup(uid){
   if(typeof uid!=='string'||!/^[A-F0-9]{12}$/.test(uid)||!stmt('SELECT 1 FROM users WHERE uid=?').get(uid))return null
   return {uid,online:online(uid),banned:banned.has(uid),pairs:stmt("SELECT count(*) n FROM edges WHERE a=? AND kind='friend'").get(uid).n}
 }
 function moderate(uid,value){
   const user=lookup(uid)
   if(!user||typeof value!=='boolean'||user.banned===value)return null
   db.exec('BEGIN IMMEDIATE')
   try{
     stmt('INSERT INTO admin45(uid,banned) VALUES(?,?) ON CONFLICT(uid) DO UPDATE SET banned=excluded.banned').run(uid,Number(value))
     stmt('INSERT INTO audit45(at,uid,action) VALUES(?,?,?)').run(now(),uid,value?'封禁':'解封')
     db.exec('COMMIT')
   }catch(e){db.exec('ROLLBACK');throw e}
   if(value){banned.add(uid);evict(uid)}else banned.delete(uid)
   return lookup(uid)
 }
 function overview(){
   const elapsed=performance.now()-wall
   if(elapsed>=1000){
     const next=process.cpuUsage()
     cpuRate=Math.round((next.user+next.system-cpu.user-cpu.system)/elapsed/100)/10
     cpu=next;wall=performance.now()
   }
   return {...stats(),cpuRate,...stmt('SELECT peak,commands,executed FROM metric45 WHERE id=1').get(),
     users:stmt('SELECT count(*) n FROM users').get().n,
     active:stmt('SELECT count(*) n FROM admin45 WHERE day=?').get(day()).n,
     pairs:stmt('SELECT count(*) n FROM links').get().n,bans:banned.size,
     audit:stmt('SELECT at,uid,action FROM audit45 ORDER BY id DESC LIMIT 30').all(),recent:errors}
 }
 return {record,error,commit:n=>{if(n)highest=n},blocked:uid=>banned.has(uid),api:{overview,lookup,moderate}}
}
