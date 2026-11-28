(async()=>{
'use strict';
if(location.origin!=='https://chatgpt.com')return;
const id='sb-auto-pilot';
if(document.getElementById(id)){await chrome.runtime.sendMessage({op:'pilotDone'}).catch(()=>{});return;}
const host=document.createElement('div');host.id=id;host.style.cssText='position:fixed;right:16px;top:80px;width:min(390px,calc(100vw - 32px));z-index:2147483647';
const root=host.attachShadow({mode:'open'});
root.innerHTML='<style>:host{font:14px/1.5 system-ui,sans-serif;color:#172a29}.panel{background:white;border:1px solid #cddad8;border-radius:16px;padding:17px;box-shadow:0 12px 36px #0003}h2{font-size:17px;margin:0 0 4px}p{margin:8px 0}.muted{font-size:12px;color:#526461}.chat{background:#eef3f2;padding:10px;border-radius:9px;margin:10px 0}textarea{width:100%;height:112px;box-sizing:border-box;background:white;color:#172a29;border:1px solid #b8cac6;border-radius:8px;padding:9px;font:inherit}button{padding:8px;border:1px solid #b8cac6;border-radius:8px;background:white;color:#172a29;cursor:pointer}#status{white-space:pre-wrap;font-weight:600}.ok{color:#087558}.error{color:#b42318}</style><div class="panel"><h2>Screen Bridge · Test tự động <span id="version"></span></h2><div class="muted">KHÁCH GIẢ LẬP — không gửi Meta</div><div class="chat"><b>Khách:</b> Cho mình xin giá bảng từ tính ạ.</div><p id="status" role="status">Đang kiểm tra…</p><label for="reply">Ô nhập shop giả lập</label><textarea id="reply" readonly placeholder="App sẽ tự điền phản hồi"></textarea><p class="muted">Chỉ thử văn bản, không gửi khách thật.</p><button id="pick" hidden>Chọn ô ChatGPT</button> <button id="cancel">Dừng</button> <button id="close" hidden>Đóng</button></div>';
document.body.append(host);
const $=s=>root.querySelector(s),status=$('#status'),reply=$('#reply');
$('#version').textContent=chrome.runtime.getManifest().version;
let stopped=false,submitted=false;
const mark=(s,cls='')=>{status.textContent=s;status.className=cls;};
$('#cancel').onclick=()=>{stopped=true;mark(submitted?'Đã dừng theo dõi; yêu cầu AI có thể vẫn chạy.':'Đã dừng trước khi gửi.','error');};
$('#close').onclick=()=>{stopped=true;host.remove();};
const sleep=ms=>new Promise(r=>setTimeout(r,ms));
function check(){if(stopped||!host.isConnected||location.origin!=='https://chatgpt.com')throw Error('Đã dừng hoặc trang đổi.');}
const visible=e=>!!e&&e.isConnected&&e.getClientRects().length>0&&getComputedStyle(e).visibility!=='hidden';
const text=e=>(e?.value??e?.innerText??e?.textContent??'').replace(/\r\n/g,'\n').trim();
// Contenteditable editors can render paragraph breaks as multiple newlines or NBSP.
const canonical=s=>String(s??'').normalize('NFC').replace(/[\u200B\uFEFF]/g,'').replace(/\s+/gu,' ').trim();
const samePrompt=(actual,expected)=>canonical(actual)===canonical(expected);
function matchesComposer(e,prompt){return samePrompt(text(e),prompt)||(e.isContentEditable&&samePrompt(e.textContent,prompt));}
const nodes=role=>[...document.querySelectorAll('[data-message-author-role="'+role+'"]')];
const fresh=()=>location.pathname==='/'&&!nodes('user').length&&!nodes('assistant').length;
const selector='textarea,[contenteditable="true"],[contenteditable="plaintext-only"],[role="textbox"]';
const editable=e=>visible(e)&&!e.closest('#'+id)&&!e.disabled&&!e.readOnly&&e.getAttribute('aria-disabled')!=='true'&&(e instanceof HTMLTextAreaElement||e.isContentEditable);
function getComposer(){
 const list=[...document.querySelectorAll(selector)].filter(editable).filter(e=>!e.parentElement?.closest('[contenteditable="true"],[contenteditable="plaintext-only"]'));
 const hint=e=>[e.id,e.getAttribute('data-testid'),e.getAttribute('aria-label'),e.getAttribute('placeholder'),e.getAttribute('data-placeholder'),e.querySelector('[data-placeholder]')?.getAttribute('data-placeholder')].filter(Boolean).join(' ');
 const strong=list.filter(e=>e.id==='prompt-textarea'||e.closest('#prompt-textarea')||/prompt[-_ ]?textarea|composer|ask chatgpt|message chatgpt|hỏi chatgpt|nhắn tin cho chatgpt|nhập tin nhắn/i.test(hint(e)));
 if(strong.length===1)return strong[0];if(strong.length>1)return null;
 return list.length===1&&list[0].closest('main,form,[data-testid*="composer"],[id*="composer"]')?list[0]:null;
}
async function wait(fn,ms,err){const end=Date.now()+ms;while(Date.now()<end){check();const v=fn();if(v)return v;await sleep(150);}throw Error(err);}
async function choose(){
 for(let i=0;i<20;i++){check();const e=getComposer();if(e)return e;await sleep(150);}
 const pick=$('#pick');pick.hidden=false;mark('Không thấy ô nhập chắc chắn. Bấm Chọn ô ChatGPT rồi click ô Hỏi ChatGPT.');
 let armed=false,chosen=null;
 pick.onclick=()=>{armed=true;mark('Click đúng ô Hỏi ChatGPT.');};
 const handler=ev=>{if(!armed)return;const el=ev.composedPath().find(x=>x instanceof Element&&editable(x));if(el)chosen=el;};
 document.addEventListener('click',handler,true);
 try{return await wait(()=>chosen,60000,'Chưa chọn ô nhập.');}
 finally{document.removeEventListener('click',handler,true);pick.hidden=true;}
}
function send(){
 const c=[...document.querySelectorAll('button')].filter(e=>visible(e)&&!e.disabled&&e.getAttribute('aria-disabled')!=='true'&&!e.closest('[data-message-author-role]')&&(e.getAttribute('data-testid')==='send-button'||/^(send prompt|send message|send|gửi lời nhắc|gửi tin nhắn|gửi)$/i.test((e.getAttribute('aria-label')||e.title||'').trim())));
 return c.length===1?c[0]:null;
}
const generating=()=>[...document.querySelectorAll('button[data-testid="stop-button"],button[aria-label="Stop generating"],button[aria-label="Dừng tạo"]')].some(visible);
function fill(e,s){e.focus();if(e instanceof HTMLTextAreaElement){Object.getOwnPropertyDescriptor(HTMLTextAreaElement.prototype,'value').set.call(e,s);e.dispatchEvent(new Event('input',{bubbles:true}));}else{window.getSelection().selectAllChildren(e);if(!document.execCommand('insertText',false,s))throw Error('Không nhập được yêu cầu.');}}
try{
 if(!fresh())throw Error('Mở chat mới trống rồi thử lại.');
 const composer=await choose();if(canonical(text(composer))||canonical(composer.textContent))throw Error('Ô ChatGPT đã có bản nháp.');
 const token=crypto.randomUUID().replaceAll('-',''),start='SBTEST'+token+'BEGIN',end='SBTEST'+token+'END';
 const prompt='Đây là bài thử Screen Bridge với khách giả lập, không phải khách thật. Doikhung bán bảng từ tính, tặng 5 nam châm mỗi bảng. Khách hỏi giá. Hãy trả lời tiếng Việt ngắn gọn: chủ động gửi bảng giá tham khảo, nhắc 5 nam châm, hỏi kích thước, không bịa giá. Chỉ trả đúng 3 dòng, không markdown: dòng 1 là '+start+', dòng 2 là nội dung trả lời thực tế, dòng 3 là '+end;
 mark('1/3 · Tự nhập yêu cầu');fill(composer,prompt);
 await wait(()=>editable(composer)&&matchesComposer(composer,prompt),5000,'Nội dung ô nhập không khớp sau khi chờ trình soạn thảo. Không gửi.');
 const button=await wait(send,8000,'Không thấy nút gửi được bật.');
 check();if(!fresh()||!editable(composer)||!matchesComposer(composer,prompt)||send()!==button)throw Error('Trang hoặc bản nháp đổi.');
 button.click();submitted=true;mark('2/3 · Chờ ChatGPT');
 await wait(()=>nodes('user').some(e=>text(e).includes(start)),20000,'Không xác nhận được lượt gửi.');
 let previous='',stable=0;
 const answer=await wait(()=>{
  if(nodes('user').length!==1||!nodes('user').some(e=>text(e).includes(start)))throw Error('Hội thoại đã thay đổi.');
  const list=nodes('assistant');if(list.length!==1||generating()){previous='';return null;}
  const t=text(list[0]);if(!t.includes(start)||!t.includes(end)){previous='';return null;}
  if(t!==previous){previous=t;stable=Date.now();return null;}if(Date.now()-stable<1200)return null;
  const a=t.indexOf(start),b=t.indexOf(end,a+start.length),body=t.slice(a+start.length,b).trim();
  if(t.indexOf(start,a+start.length)!==-1||t.indexOf(end,b+end.length)!==-1||t.slice(0,a).trim()||t.slice(b+end.length).trim()||!body||body.length>600||/KHÔNG CẦN TRẢ LỜI|CẦN CHỦ SHOP|\[BANG_GIA\]|\[nội dung trả lời/i.test(body))throw Error('Phản hồi sai định dạng.');
  return body;
 },180000,'Hết thời gian chờ phản hồi đúng định dạng.');
 check();reply.value=answer;reply.dispatchEvent(new Event('input',{bubbles:true}));if(reply.value!==answer)throw Error('Không điền được ô giả lập.');
 mark('3/3 · THÀNH CÔNG: tự nhận và điền phản hồi AI.','ok');
}catch(e){if(!stopped)mark('DỪNG: '+e.message,'error');}
finally{$('#cancel').disabled=true;$('#close').hidden=false;$('#pick').hidden=true;try{await chrome.runtime.sendMessage({op:'pilotDone'});}catch{}}
})();
