'use strict'
const $=id=>document.getElementById(id)
let session='',selected=null,loading=false
function clearUser(){selected=null;$('result').hidden=true;$('info').textContent=''}
function lock(){
 session='';clearUser();$('uid').value='';$('key').value=''
 $('desk').hidden=$('tools').hidden=true;$('login').hidden=false
 for(const id of ['history','metrics','errors','time'])$(id).textContent=''
}
async function request(path,body={}){
 const current=session
 const r=await fetch('/'+path,{method:'POST',headers:{'Content-Type':'application/json',Authorization:'Bearer '+current},body:JSON.stringify(body),signal:AbortSignal.timeout(6000)})
 if(current!==session)throw Error('会话已切换')
 if(r.status===401){lock();throw Error(path==='login'?'口令不正确':'登录已过期，请重新登录')}
 if(!r.ok)throw Error(({404:'未找到该 UID',409:'状态已变化，请重新查询',429:'尝试过多，请一分钟后重试'})[r.status]||'操作未完成，请重新查询')
 return r.json()
}
function action(id,fn){
 $(id).onclick=async()=>{
   $(id).disabled=true;$('msg').textContent=''
   try{await fn()}catch(e){$('msg').textContent=e.message}finally{$(id).disabled=false}
 }
}
const stamp=at=>new Date(at).toLocaleString('zh-CN',{hour12:false})
async function refresh(){
 if(!session||loading)return
 loading=true
 try{
   const v=await request('overview')
   const values=[['全服在线',v.online],['历史最高在线',v.peak],['累计注册',v.users],['今日活跃',v.active],['当前配对',v.pairs],['累计有效指令',v.commands],['开始执行回执',v.executed],['已封禁',v.bans],['进程 CPU',v.cpuRate+'%'],['内存占用',(v.rss/1048576).toFixed(1)+' MB'],['本次请求 / 异常',v.requests+' / '+v.errors],['平均耗时',(v.elapsedMs/Math.max(v.requests,1)).toFixed(2)+' ms'],['运行时间',Math.floor(v.uptimeSeconds/3600)+' 时 '+Math.floor(v.uptimeSeconds/60)%60+' 分']]
   $('metrics').replaceChildren(...values.map(([name,value])=>{
     const tile=document.createElement('article'),title=document.createElement('small'),number=document.createElement('strong')
     title.textContent=name;number.textContent=value;tile.append(title,number);return tile
   }))
   $('history').textContent=v.audit.map(x=>stamp(x.at)+'  '+x.action+'  '+x.uid).join('\n')||'暂无管理操作'
   $('errors').textContent=v.recent.map(x=>stamp(x.at)+'  '+x.kind+' × '+x.count).join('\n')||'暂无异常'
   $('time').textContent=stamp(Date.now())+' 已更新'
 }catch(e){$('time').textContent='刷新失败，数据可能已过期';throw e}finally{loading=false}
}
action('enter',async()=>{
 const key=$('key').value.trim();$('key').value=''
 session=(await request('login',{key})).session
 $('login').hidden=true;$('desk').hidden=$('tools').hidden=false;await refresh()
})
action('logout',async()=>{try{await request('logout')}finally{lock()}})
action('reload',refresh)
function show(u){
 if(u.uid!==$('uid').value.trim().toUpperCase())return
 selected=u;$('result').hidden=false
 $('info').textContent=u.uid+' · '+(u.banned?'已封禁':u.online?'在线':'离线')+' · '+u.pairs+' 个配对'
 $('ban').textContent=u.banned?'解除封禁':'封禁此 UID'
}
$('uid').oninput=clearUser
action('find',async()=>{
 clearUser();const uid=$('uid').value.trim().toUpperCase()
 if(!/^[A-F0-9]{12}$/.test(uid))throw Error('请输入 12 位共鸣 UID')
 show(await request('lookup',{uid}))
})
action('ban',async()=>{
 const u=selected
 if(!u)return
 const answer=prompt((u.banned?'解封后允许重新连接。':'封禁后将立即断开配对互动，保留已有配对，不影响离线发言控制。')+'请重新输入 UID '+u.uid+' 确认：')
 if(answer===null)return
 if(answer.trim().toUpperCase()!==u.uid)throw Error('UID 不一致，未操作')
 clearUser();show(await request('moderate',{uid:u.uid,banned:!u.banned,confirm:answer.trim().toUpperCase()}));await refresh()
})
for(const [field,button] of [['key','enter'],['uid','find']])$(field).onkeydown=e=>{if(e.key==='Enter')$(button).click()}
setInterval(()=>{if(session&&!document.hidden)refresh().catch(e=>$('msg').textContent=e.message)},30000)
