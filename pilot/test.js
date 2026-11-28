const fs=require('fs'),vm=require('vm'),assert=require('assert');
const source=fs.readFileSync(__dirname+'/background.js','utf8');
let reload=0,calls=0,busy=0,next={ok:true,version:'0.1.3'},listeners={};
const event=k=>({addListener:f=>listeners[k]=f});
const chrome={runtime:{getManifest:()=>({version:'0.1.2'}),sendNativeMessage:async()=>{calls++;return next;},reload:()=>reload++,onInstalled:event('install'),onStartup:event('startup'),onMessage:event('message')},storage:{session:{get:async()=>({busyUntil:busy}),set:async x=>busy=x.busyUntil,remove:async()=>busy=0}},alarms:{create:async()=>{},onAlarm:event('alarm')},action:{setBadgeText:async()=>{},onClicked:event('click')},scripting:{executeScript:async()=>{}}};
const ctx=vm.createContext({chrome,console,Date,URL});vm.runInContext(source,ctx);
(async()=>{await vm.runInContext('checkUpdate()',ctx);assert.equal(reload,1);next={ok:true,version:'0.1.2'};await vm.runInContext('checkUpdate()',ctx);assert.equal(reload,1);busy=Date.now()+10000;await vm.runInContext('checkUpdate()',ctx);assert.equal(calls,2);busy=0;next={ok:false};await vm.runInContext('checkUpdate()',ctx);assert.equal(reload,1);console.log('PASS: new version reload, same version no reload, busy pause, failed update no reload');})().catch(e=>{console.error(e);process.exit(1);});
