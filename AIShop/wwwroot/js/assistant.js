(()=>{
 const form=document.getElementById('chat-form');if(!form)return;
 const input=document.getElementById('question'),send=document.getElementById('send'),chat=document.getElementById('chat'),error=document.getElementById('chat-error');let busy=true;
 const headers=()=>({'Content-Type':'application/json','RequestVerificationToken':form.querySelector('[name="__RequestVerificationToken"]').value});
 function text(tag,value,cls){const n=document.createElement(tag);n.textContent=value;if(cls)n.className=cls;return n;}
 function bubble(value,who){const n=text('div',value,'message '+who);n.dir='auto';chat.append(n);return n;}
 function render(data){
  bubble(data.message,'assistant-message');
  if(data.comparison){const c=data.comparison,wrap=text('div','','comparison-table-wrap'),table=text('table','','comparison-table'),head=document.createElement('thead'),top=document.createElement('tr');top.append(text('th',''));
   for(const [id,name] of [[c.leftId,c.leftName],[c.rightId,c.rightName]]){const th=document.createElement('th'),a=document.createElement('a');a.href='/Products/Details/'+encodeURIComponent(id);a.textContent=name;th.append(a);top.append(th);}head.append(top);table.append(head);
   const body=document.createElement('tbody');for(const row of c.rows){const tr=document.createElement('tr');if(row.isDifferent)tr.classList.add('comparison-different');if(row.isMissing)tr.classList.add('comparison-missing');tr.append(text('th',row.label),text('td',row.left),text('td',row.right));body.append(tr);}table.append(body);wrap.append(table);chat.append(wrap);
  }else if(data.products?.length){const list=text('div','','chat-products');for(const p of data.products){const card=text('article','','chat-product'),image=document.createElement('img');image.src=p.imageUrl;image.alt=p.name;image.loading='lazy';card.append(image);const body=document.createElement('div');body.append(text('small',p.category));const link=document.createElement('a');link.href='/Products/Details/'+encodeURIComponent(p.id);link.textContent=p.name;body.append(link,text('strong',new Intl.NumberFormat('he-IL',{style:'currency',currency:'ILS'}).format(p.price)),text('p',p.specifications),text('small',p.stock>0?'במלאי · '+p.stock+' יחידות':'אזל מהמלאי'));card.append(body);list.append(card);}chat.append(list);}
 }
 function available(){busy=false;send.disabled=form.dataset.configured!=='true';}
 async function restore(){send.disabled=true;try{const r=await fetch('/Assistant/History',{cache:'no-store'});if(!r.ok)throw Error();const data=await r.json();if(data.turns?.length){chat.replaceChildren();for(const turn of data.turns){bubble(turn.question,'user-message');render(turn.reply);}chat.append(text('small','הודעות קודמות מהשיחה. בכרטיסי המוצרים מוצגים המחיר והמלאי הנוכחיים.','chat-history-note'));chat.scrollTop=chat.scrollHeight;}}catch{error.textContent='לא ניתן לטעון כרגע את השיחה הקודמת. רעננו את הדף לפני המשך השיחה.';error.hidden=false;return;}available();}
 form.addEventListener('submit',async e=>{e.preventDefault();const q=input.value.trim();if(!q||busy||form.dataset.configured!=='true')return;busy=true;send.disabled=true;error.hidden=true;chat.querySelector('.chat-welcome')?.remove();const user=bubble(q,'user-message');input.value='';const pending=bubble('בודק את המוצרים בחנות…','assistant-message pending');chat.scrollTop=chat.scrollHeight;
  try{const r=await fetch('/Assistant/Ask',{method:'POST',headers:headers(),body:JSON.stringify({question:q,simulateFailure:document.getElementById('simulate-failure')?.checked??false})});const data=await r.json();pending.remove();if(!r.ok){user.remove();error.textContent=data.message??'לא ניתן לקבל תשובה כרגע.';error.hidden=false;input.value=q;return;}render(data);chat.scrollTop=chat.scrollHeight;}
  catch{pending.remove();user.remove();error.textContent='החיבור לשרת הופסק. רעננו כדי לבדוק אם התשובה נשמרה לפני שליחה חוזרת.';error.hidden=false;input.value=q;}
  finally{available();input.focus();}
 });
 input.addEventListener('keydown',e=>{if(e.key==='Enter'&&!e.shiftKey){e.preventDefault();form.requestSubmit();}});
 document.querySelectorAll('[data-question]').forEach(b=>b.addEventListener('click',()=>{if(input.disabled||busy)return;input.value=b.dataset.question;form.requestSubmit();}));
 document.getElementById('new-chat').addEventListener('click',async()=>{if(busy)return;busy=true;send.disabled=true;try{const r=await fetch('/Assistant/Clear',{method:'POST',headers:headers(),body:'{}'});if(!r.ok)throw Error();chat.replaceChildren(text('div','שיחה חדשה. מה תרצו למצוא?','message assistant-message'));input.value='';error.hidden=true;}catch{error.textContent='לא ניתן לפתוח שיחה חדשה כרגע.';error.hidden=false;}finally{available();}});
 restore();
})();
