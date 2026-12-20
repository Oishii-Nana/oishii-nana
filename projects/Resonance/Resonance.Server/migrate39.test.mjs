import {join} from 'node:path'
import {tmpdir} from 'node:os'
import {mkdtempSync} from 'node:fs'
import {DatabaseSync} from 'node:sqlite'
import {createHash} from 'node:crypto'
import {test} from 'node:test'
import assert from 'node:assert/strict'
import {once} from 'node:events'
import {create} from './server.mjs'
test('old UID, edges and migrated uppercase link retain delta capability',async t=>{
 const f=join(mkdtempSync(join(tmpdir(),'resonance-39-')),'legacy.db')
 const db=new DatabaseSync(f)
 db.exec('CREATE TABLE users(uid TEXT PRIMARY KEY, digest TEXT UNIQUE); CREATE TABLE edges(a TEXT,b TEXT,kind TEXT,PRIMARY KEY(a,b))')
 for(const [x,y] of [['A','B'],['B','A']]){
 db.prepare('INSERT INTO users VALUES(?,?)').run(x.repeat(12),createHash('sha256').update(x.repeat(64)).digest('hex'))
 db.prepare("INSERT INTO edges VALUES(?,?,'friend')").run(x.repeat(12),y.repeat(12))}
 db.close()
 const s=create(f).listen(0,'127.0.0.1')
 await once(s,'listening');t.after(()=>s.close())
 async function send(k,extra={}){
 const r=await fetch('http://127.0.0.1:'+s.address().port+'/v1/pair',{method:'POST',headers:{Authorization:'Bearer '+k.repeat(64)},body:JSON.stringify({op:'sync',protocol:31,...extra})})
 assert.equal(r.status,200);return r.json()}
 const a=await send('A');assert.equal(a.uid,'A'.repeat(12))
 const link=a.friends[0].link;assert.match(link,/^[A-F0-9]{32}$/)
 const status={version:'0.1.39.0',compat:38,statusFor:[link],busy:false}
 const baseCatalog='a'.repeat(32)
 await send('A',{status,catalogId:baseCatalog,shares:{}})
 await send('A',{status,baseCatalog,catalogId:'b'.repeat(32),catalogPatch:{[link]:{remove:[],put:[{id:'1',name:'test',ref:'A'.repeat(32)}]}}})
 assert.equal((await send('B')).friends[0].cards.length,1)
})
