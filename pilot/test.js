const fs=require('fs'),vm=require('vm'),assert=require('assert');
const source=fs.readFileSync(__dirname+'/background.js','utf8');
let reload=0,calls=0,busy=0,next={ok:true,version:'0.1.3'},listeners={};
const event=k=>({addListener:f=>listeners[k]=f});
const chrome={runtime:{getManifest:()=>({version:'0.1.2'}),sendNativeMessage:async()=>{calls++;return next;},reload:()=>reload++,onInstalled:event('install'),onStartup:event('startup'),onMessage:event('message')},storage:{session:{get:async()=>({busyUntil:busy}),set:async x=>busy=x.busyUntil,remove:async()=>busy=0}},alarms:{create:async()=>{},onAlarm:event('alarm')},action:{setBadgeText:async()=>{},onClicked:event('click')},scripting:{executeScript:async()=>{}}};
const ctx=vm.createContext({chrome,console,Date,URL});vm.runInContext(source,ctx);
(async()=>{await vm.runInContext('checkUpdate()',ctx);assert.equal(reload,1);next={ok:true,version:'0.1.2'};await vm.runInContext('checkUpdate()',ctx);assert.equal(reload,1);busy=Date.now()+10000;await vm.runInContext('checkUpdate()',ctx);assert.equal(calls,2);busy=0;next={ok:false};await vm.runInContext('checkUpdate()',ctx);assert.equal(reload,1);console.log('PASS: new version reload, same version no reload, busy pause, failed update no reload');})().catch(e=>{console.error(e);process.exit(1);});

const pilotSource=fs.readFileSync(__dirname+'/pilot.js','utf8');
const helper=pilotSource.slice(pilotSource.indexOf('const text=e=>'),pilotSource.indexOf('const nodes=role'));
const helperContext=vm.createContext({});
vm.runInContext(helper,helperContext);
const pairs=[['a\n\nb','a b',true],['a\u00a0b','a b',true],['a\u200Bb','ab',true],['Da\u0323','Dạ',true],['a b','a c',false],['a b thêm','a b',false],['','a',false],['a b','ab',false]];
for(const [actual,expected,ok] of pairs){helperContext.actual=actual;helperContext.expected=expected;assert.equal(vm.runInContext('samePrompt(actual,expected)',helperContext),ok);}
helperContext.e={isContentEditable:true,innerText:'Dạ\n\nshop',textContent:'Dạshop'};
assert.equal(vm.runInContext("matchesComposer(e,'Dạ shop')",helperContext),true);
assert.equal(vm.runInContext("matchesComposer(e,'Dạ bạn')",helperContext),false);
helperContext.e={isContentEditable:false,value:'Dạ shop'};
assert.equal(vm.runInContext("matchesComposer(e,'Dạ shop')",helperContext),true);
console.log('PASS: 11 composer normalization and content integrity checks');
