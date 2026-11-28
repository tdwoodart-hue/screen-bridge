const HOST='vn.screenbridge.autopilot';
const ALARM='sb-check-updates';
let checking=false,starting=false;
function newer(a,b){
  if(!/^\d+\.\d+\.\d+$/.test(a)||!/^\d+\.\d+\.\d+$/.test(b))return false;
  const x=a.split('.').map(Number),y=b.split('.').map(Number);
  for(let i=0;i<3;i++){if(x[i]!==y[i])return x[i]>y[i];}return false;
}
async function checkUpdate(){
  if(checking||starting)return;
  checking=true;
  try{
    const {busyUntil=0}=await chrome.storage.session.get('busyUntil');
    if(busyUntil>Date.now())return;
    const result=await chrome.runtime.sendNativeMessage(HOST,{op:'check'});
    if(!result||!result.ok){await chrome.action.setBadgeText({text:'!'});return;}
    if(newer(result.version,chrome.runtime.getManifest().version)){
      await chrome.action.setBadgeText({text:'UP'});
      chrome.runtime.reload();
    }else await chrome.action.setBadgeText({text:''});
  }catch(e){console.warn('Updater:',e.message);await chrome.action.setBadgeText({text:'!'});}
  finally{checking=false;}
}
async function arm(){await chrome.alarms.create(ALARM,{periodInMinutes:5});}
chrome.runtime.onInstalled.addListener(()=>{void arm();});
chrome.runtime.onStartup.addListener(()=>{void arm();void checkUpdate();});
chrome.alarms.onAlarm.addListener(a=>{if(a.name===ALARM)void checkUpdate();});
chrome.runtime.onMessage.addListener((message,sender)=>{
  if(message?.op==='pilotDone'&&sender.tab?.url&&new URL(sender.tab.url).origin==='https://chatgpt.com'){
    void chrome.storage.session.remove('busyUntil');
  }
});
chrome.action.onClicked.addListener(async tab=>{
  if(!tab.id||!tab.url||new URL(tab.url).origin!=='https://chatgpt.com'){if(tab.id)await chrome.action.setBadgeText({tabId:tab.id,text:'AI'});return;}
  if(checking||starting){await chrome.action.setBadgeText({tabId:tab.id,text:'UP'});return;}
  starting=true;
  try{
    const {busyUntil=0}=await chrome.storage.session.get('busyUntil');
    if(busyUntil>Date.now())return;
    await chrome.storage.session.set({busyUntil:Date.now()+300000});
    await chrome.scripting.executeScript({target:{tabId:tab.id},files:['pilot.js']});
  }catch(e){await chrome.storage.session.remove('busyUntil');await chrome.action.setBadgeText({tabId:tab.id,text:'ERR'});console.error(e);}
  finally{starting=false;}
});
