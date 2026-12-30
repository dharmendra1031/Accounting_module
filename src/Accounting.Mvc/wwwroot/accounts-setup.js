(() => {
  "use strict";
  const root = document.getElementById("acc-setup");
  if (!root) return;
  const api = root.dataset.api;
  const token = root.querySelector('input[name="__RequestVerificationToken"]')?.value || "";
  let model = null, yearId = null, editingId = null, lockedPeriod = null, busy = false, showYearForm = false, showPeriodForm = false;
  root.innerHTML = `
    <header class="acc-header">
      <div><h1 id="acc-title">Company &amp; Financial Year</h1><p class="acc-muted" id="acc-subtitle">Set your fiscal calendar and accounting preferences.</p></div>
      <div class="acc-company"><strong id="acc-company-name">—</strong><span class="acc-muted" id="acc-currency">—</span></div>
    </header>
    <nav class="acc-tabs" role="tablist" aria-label="Accounting setup">
      <button type="button" class="acc-tab" id="acc-calendar-tab" role="tab" aria-controls="acc-calendar" aria-selected="true">Financial year &amp; periods</button>
      <button type="button" class="acc-tab" id="acc-settings-tab" role="tab" aria-controls="acc-settings" aria-selected="false" tabindex="-1">Accounting settings</button>
    </nav>
    <p id="acc-message" class="acc-message" role="status"></p>
    <section id="acc-calendar" role="tabpanel" aria-labelledby="acc-calendar-tab">
      <section class="acc-panel">
        <div class="acc-section-head"><div><h2 id="acc-year-title">Financial years</h2><p class="acc-muted">Manage the start and end dates of each financial year.</p></div><button id="acc-add-year" class="acc-btn" type="button" data-manage hidden>Add financial year</button></div>
        <form id="acc-year-form" data-manage hidden>
          <div class="acc-grid">
            <label><span>Year name <em>*</em></span><input name="nameEn" maxlength="80" placeholder="e.g. FY 2027" required></label>
            <label><span>Arabic name <small>(optional)</small></span><input name="nameAr" maxlength="80" dir="auto"></label>
            <label><span>Start date <em>*</em></span><input name="startDate" type="date" required></label>
            <label><span>End date <em>*</em></span><input name="endDate" type="date" required></label>
          </div>
          <div class="acc-actions"><button id="acc-cancel-edit" class="acc-btn secondary" type="button" hidden>Cancel</button><button type="submit" class="acc-btn">Save financial year</button></div>
        </form>
        <div class="acc-table-scroll"><table aria-label="Financial years"><thead><tr><th>Financial year</th><th><span class="acc-desktop-date">Start date</span><span class="acc-mobile-date">Date range</span></th><th>End date</th><th>Periods</th><th class="acc-right">Action</th></tr></thead><tbody id="acc-years"></tbody></table></div>
      </section>
      <section class="acc-panel">
        <div class="acc-section-head">
          <div><h2>Accounting periods</h2><p class="acc-muted">Create monthly periods or define a custom date range.</p></div>
          <div class="acc-year-select"><label for="acc-year-filter">Financial year</label><select id="acc-year-filter" aria-label="Financial year"></select></div>
        </div>
        <div id="acc-period-controls" data-manage hidden>
          <div class="acc-actions acc-period-actions"><button type="button" class="acc-btn" id="acc-generate">Generate monthly periods</button><button type="button" class="acc-btn secondary" id="acc-add-period">Add custom period</button></div>
          <form id="acc-period-form" hidden>
            <div class="acc-grid">
              <label><span>Period name <em>*</em></span><input name="name" maxlength="80" placeholder="e.g. 2027-01" required></label>
              <label><span>Start date <em>*</em></span><input name="startDate" type="date" required></label>
              <label><span>End date <em>*</em></span><input name="endDate" type="date" required></label>
            </div>
            <div class="acc-actions"><button type="button" id="acc-cancel-period" class="acc-btn secondary">Cancel</button><button class="acc-btn" type="submit">Save period</button></div>
          </form>
        </div>
        <div class="acc-table-scroll"><table aria-label="Accounting periods"><thead><tr><th>Period</th><th><span class="acc-desktop-date">Start date</span><span class="acc-mobile-date">Date range</span></th><th>End date</th><th>Status</th><th class="acc-right">Action</th></tr></thead><tbody id="acc-periods"></tbody></table></div>
      </section>
    </section>
    <section id="acc-settings" role="tabpanel" aria-labelledby="acc-settings-tab" hidden>
      <section class="acc-panel">
        <div class="acc-section-head"><div><h2>Reporting preferences</h2><p class="acc-muted">Choose accounting basis and report language.</p></div></div>
        <form id="acc-settings-form">
          <div class="acc-grid acc-settings-main">
            <label><span>Reporting basis <em>*</em></span><select name="reportingBasis"><option value="Unspecified">Unspecified</option><option value="Accrual">Accrual</option><option value="Cash">Cash</option></select></label>
            <label><span>Reporting language <em>*</em></span><select name="reportingLanguage"><option value="Both">English &amp; Arabic</option><option value="EN">English</option><option value="AR">Arabic</option></select></label>
          </div>
          <div class="acc-divider"><h2>Legal details <small>(optional)</small></h2></div>
          <div class="acc-grid acc-settings-legal">
            <label><span>Legal form</span><input name="legalForm" maxlength="80"></label>
            <label><span>Registration no.</span><input name="registrationNo" maxlength="80"></label>
            <label><span>Tax identifier</span><input name="taxIdentifier" maxlength="80"></label>
          </div>
          <div class="acc-actions" data-manage><button class="acc-btn" type="submit">Save settings</button></div>
        </form>
      </section>
    </section>
    <dialog id="acc-lock-dialog" aria-labelledby="acc-lock-title">
      <h2 id="acc-lock-title"></h2><p id="acc-lock-description" class="acc-muted"></p>
      <form id="acc-lock-form"><p id="acc-dialog-message" class="acc-message error" role="alert" hidden></p><label id="acc-reason-label" hidden>Reason <em>*</em><textarea name="reason" maxlength="500" rows="3"></textarea></label>
      <div class="acc-actions"><button type="button" id="acc-lock-cancel" class="acc-btn secondary">Cancel</button><button type="submit" id="acc-lock-confirm" class="acc-btn">Confirm</button></div></form>
    </dialog>`;
  const $ = id => root.querySelector("#" + id);
  const yearForm = $("acc-year-form"), periodForm = $("acc-period-form"), settingsForm = $("acc-settings-form");
  const msg = $("acc-message"), yearFilter = $("acc-year-filter");
  const dateValue = value => value ? String(value).slice(0,10) : "";
  const formatDate = value => {
    const [y,m,d] = dateValue(value).split("-");
    return y && m && d ? d + "-" + m + "-" + y : "—";
  };
  const formData = form => Object.fromEntries(new FormData(form));
  function message(text, error=false) {
    msg.textContent=text || ""; msg.classList.toggle("error",error);
    msg.setAttribute("role",error?"alert":"status");
  }
  async function request(path, method="GET", data) {
    const result=await fetch(api+path,{method,credentials:"same-origin",headers:{Accept:"application/json",...(method==="GET"?{}:{"Content-Type":"application/json","RequestVerificationToken":token})},...(data===undefined?{}:{body:JSON.stringify(data)})});
    let body={}; try{ body=await result.json(); }catch{}
    if(!result.ok) throw new Error(body.message || (result.status===403?"Accounting access is not permitted.":"Unable to save. Please check the details and try again."));
    return body;
  }
  function cell(tr,value,cls) {
    const td=document.createElement("td");
    if(cls)td.className=cls;
    if(value instanceof Node)td.append(value);else td.textContent=String(value??"");
    tr.append(td);return td;
  }
  function dateCells(tr,item) {
    const range=document.createElement("span");
    range.textContent=formatDate(item.startDate);
    const end=document.createElement("span");
    end.className="acc-mobile-end";
    end.textContent=formatDate(item.endDate);
    range.append(end);
    cell(tr,range);
    cell(tr,formatDate(item.endDate),"acc-end-date");
  }
  function addDays(value,count) {
    const date=new Date(value+"T00:00:00Z");
    date.setUTCDate(date.getUTCDate()+count);
    return date.toISOString().slice(0,10);
  }
  function firstGap(year,periods) {
    if(!year)return null;
    let cursor=dateValue(year.startDate);
    const last=dateValue(year.endDate);
    for(const period of periods){
      const start=dateValue(period.startDate), end=dateValue(period.endDate);
      if(cursor<start)return {start:cursor,end:addDays(start,-1)};
      if(cursor<=end)cursor=addDays(end,1);
      if(cursor>last)return null;
    }
    return cursor<=last?{start:cursor,end:last}:null;
  }
  function button(label, action) {
    const el=document.createElement("button");el.type="button";el.className="acc-btn link";el.textContent=label;el.addEventListener("click",action);return el;
  }
  function empty(body, text, span) {
    const tr=document.createElement("tr");const td=cell(tr,text,"acc-empty");td.colSpan=span;body.append(tr);
  }
  function writeState(flag) {
    busy=flag;
    root.querySelectorAll("button[type=submit],#acc-generate").forEach(b=>b.disabled=flag || !model?.canManage);
    if(!flag && model) $("acc-generate").disabled=!model.canManage || !yearId || model.periods.some(p=>p.financialYearId===yearId);
  }
  async function write(path,method,data,after,focus) {
    if(busy)return;
    writeState(true);message("");
    try {
      const result=await request(path,method,data);
      if(after)after();
      try { await refresh(); message(result.message || "Saved."); }
      catch { message("Saved successfully. Refresh the page to see the latest values."); }
    }catch(error){
      message(error.message,true);
      if($("acc-lock-dialog").open){$("acc-dialog-message").hidden=false;$("acc-dialog-message").textContent=error.message;}
      if(focus)focus.focus();
    }
    finally{writeState(false);}
  }
  function setYearForm(open) {
    showYearForm=open;
    yearForm.hidden=!model?.canManage||!open;
    $("acc-add-year").hidden=!model?.canManage||open;
    $("acc-cancel-edit").hidden=!model?.years.length;
    $("acc-year-title").textContent=open?(editingId?"Edit financial year":"New financial year"):"Financial years";
  }
  function resetYear() {
    editingId=null;
    yearForm.reset();
    yearForm.elements.startDate.readOnly=false;
    yearForm.elements.endDate.readOnly=false;
    setYearForm(!model?.years.length);
  }
  function editYear(year) {
    editingId=year.id;yearForm.elements.nameEn.value=year.nameEn;
    yearForm.elements.nameAr.value=year.nameAr || "";
    yearForm.elements.startDate.value=dateValue(year.startDate);yearForm.elements.endDate.value=dateValue(year.endDate);
    const hasPeriods=model.periods.some(period=>period.financialYearId===year.id);
    yearForm.elements.startDate.readOnly=hasPeriods;
    yearForm.elements.endDate.readOnly=hasPeriods;
    setYearForm(true);yearForm.elements.nameEn.focus();
  }
  function renderPeriods() {
    const body=$("acc-periods");body.replaceChildren();
    const selected=model.periods.filter(p=>p.financialYearId===yearId).sort((a,b)=>dateValue(a.startDate).localeCompare(dateValue(b.startDate)));
    if(!selected.length)empty(body,yearId?"No periods yet. Generate monthly periods or add a custom period.":"Create a financial year first.",5);
    for(const p of selected){
      const tr=document.createElement("tr");cell(tr,p.name);dateCells(tr,p);
      const badge=document.createElement("span");badge.className="acc-pill"+(p.isLocked?" locked":"");badge.textContent=p.isLocked?"Locked":"Open";cell(tr,badge);
      cell(tr,model.canManage?button(p.isLocked?"Reopen":"Lock",()=>openLock(p)):"—","acc-right");body.append(tr);
    }
    const year=model.years.find(y=>y.id===yearId);
    const gap=firstGap(year,selected);
    $("acc-period-controls").hidden=!model.canManage || !gap;
    const start=year?new Date(dateValue(year.startDate)+"T00:00:00Z"):null;
    const end=year?new Date(dateValue(year.endDate)+"T00:00:00Z"):null;
    const months=start&&end?(end.getUTCFullYear()-start.getUTCFullYear())*12+end.getUTCMonth()-start.getUTCMonth()+1:0;
    $("acc-generate").hidden=selected.length>0||showPeriodForm||months>24;
    $("acc-generate").disabled=busy||!model.canManage||!gap||selected.length>0;
    $("acc-add-period").hidden=showPeriodForm;
    periodForm.hidden=!gap||!showPeriodForm;
    if(year){
      for(const name of ["startDate","endDate"]){periodForm.elements[name].min=dateValue(year.startDate);periodForm.elements[name].max=dateValue(year.endDate);}
    }
  }
  function render() {
    $("acc-company-name").textContent=model.company.nameEn;
    $("acc-currency").textContent=model.company.baseCurrency+" · "+model.company.precision+" decimals";
    root.querySelectorAll("[data-manage]").forEach(el=>el.hidden=!model.canManage);
    setYearForm(showYearForm||!model.years.length);
    settingsForm.querySelectorAll("input,select").forEach(el=>{el.value=model.settings[el.name]|| (el.name==="reportingBasis"?"Unspecified":el.name==="reportingLanguage"?"Both":"");el.disabled=!model.canManage;});
    const tbody=$("acc-years");tbody.replaceChildren();yearFilter.replaceChildren();
    if(!model.years.length){empty(tbody,"No financial years yet.",5);const opt=new Option("No financial year","");yearFilter.add(opt);yearFilter.disabled=true;}
    else {
      yearFilter.disabled=false;
      for(const y of model.years){
        const tr=document.createElement("tr");cell(tr,y.nameEn);dateCells(tr,y);
        cell(tr,model.periods.filter(p=>p.financialYearId===y.id).length);
        const actions=document.createElement("div");
        if(model.canManage) actions.append(button("Edit",()=>editYear(y)));cell(tr,actions,"acc-right");tbody.append(tr);
        yearFilter.add(new Option(y.nameEn,String(y.id)));
      }
      if(!model.years.some(y=>y.id===yearId)){
        const today=new Date().toISOString().slice(0,10);
        yearId=(model.years.find(y=>dateValue(y.startDate)<=today&&dateValue(y.endDate)>=today)||model.years[0]).id;
      }
      yearFilter.value=String(yearId);
    }
    renderPeriods();writeState(busy);
  }
  async function refresh(){model=await request("/setup");render();}
  function openLock(period){
    lockedPeriod=period;
    $("acc-dialog-message").hidden=true;
    $("acc-dialog-message").textContent="";
    $("acc-lock-title").textContent=period.isLocked?"Reopen accounting period":"Lock accounting period";
    $("acc-lock-description").textContent=period.isLocked?"Reopening permits authorized accounting changes. Enter the reason.":"Lock "+period.name+" to prevent normal postings for this period.";
    $("acc-reason-label").hidden=!period.isLocked;
    const reason=$("acc-lock-form").elements.reason;reason.value="";reason.required=period.isLocked;
    $("acc-lock-confirm").textContent=period.isLocked?"Reopen period":"Lock period";
    $("acc-lock-dialog").showModal();
  }
  $("acc-lock-cancel").addEventListener("click",()=> $("acc-lock-dialog").close());
  $("acc-lock-form").addEventListener("submit",e=>{
    e.preventDefault();if(!lockedPeriod)return;
    const p=lockedPeriod, reason=e.currentTarget.elements.reason.value;
    if(p.isLocked&&!reason.trim()) {e.currentTarget.elements.reason.focus();return;}
    write("/periods/"+p.id+"/lock","POST",{locked:!p.isLocked,reason},()=> $("acc-lock-dialog").close());
  });
  yearForm.addEventListener("submit",e=>{e.preventDefault();const id=editingId;write(id?"/years/"+id:"/years",id?"PUT":"POST",formData(yearForm),()=>{editingId=null;yearForm.reset();yearForm.elements.startDate.readOnly=false;yearForm.elements.endDate.readOnly=false;showYearForm=false;yearId=null;},yearForm.elements.nameEn);});
  $("acc-cancel-edit").addEventListener("click",resetYear);
  $("acc-add-year").addEventListener("click",()=>{editingId=null;yearForm.reset();yearForm.elements.startDate.readOnly=false;yearForm.elements.endDate.readOnly=false;setYearForm(true);yearForm.elements.nameEn.focus();});
  yearForm.elements.startDate.addEventListener("change",()=>{if(!yearForm.elements.nameEn.value && yearForm.elements.startDate.value)yearForm.elements.nameEn.value="FY "+yearForm.elements.startDate.value.slice(0,4);});
  yearFilter.addEventListener("change",()=>{yearId=Number(yearFilter.value)||null;periodForm.reset();showPeriodForm=false;renderPeriods();});
  periodForm.addEventListener("submit",e=>{e.preventDefault();if(yearId)write("/years/"+yearId+"/periods","POST",formData(periodForm),()=>{periodForm.reset();showPeriodForm=false;},periodForm.elements.name);});
  $("acc-generate").addEventListener("click",()=>{if(yearId)write("/years/"+yearId+"/generate","POST",{},()=>{periodForm.reset();showPeriodForm=false;});});
  $("acc-add-period").addEventListener("click",()=>{
    const year=model.years.find(y=>y.id===yearId);
    const periods=model.periods.filter(p=>p.financialYearId===yearId).sort((a,b)=>dateValue(a.startDate).localeCompare(dateValue(b.startDate)));
    const gap=firstGap(year,periods);
    if(!gap)return;
    const start=new Date(gap.start+"T00:00:00Z");
    const last=new Date(Date.UTC(start.getUTCFullYear(),start.getUTCMonth()+1,0)).toISOString().slice(0,10);
    periodForm.elements.startDate.value=gap.start;
    periodForm.elements.endDate.value=last<gap.end?last:gap.end;
    periodForm.elements.name.value=gap.start.slice(0,7);
    showPeriodForm=true;renderPeriods();periodForm.elements.name.focus();
  });
  $("acc-cancel-period").addEventListener("click",()=>{showPeriodForm=false;periodForm.reset();renderPeriods();});
  settingsForm.addEventListener("submit",e=>{e.preventDefault();write("/settings","POST",formData(settingsForm),null,settingsForm.elements.legalForm);});
  const tabs=[$("acc-calendar-tab"),$("acc-settings-tab")];
  function selectTab(i){tabs.forEach((tab,j)=>{tab.setAttribute("aria-selected",String(i===j));tab.tabIndex=i===j?0:-1;$(tab.getAttribute("aria-controls")).hidden=i!==j;});$("acc-title").textContent=i?"Accounting Settings":"Company & Financial Year";$("acc-subtitle").textContent=i?"Manage reporting preferences and legal details.":"Set your fiscal calendar and accounting preferences.";message("");}
  tabs.forEach((tab,i)=>{tab.addEventListener("click",()=>selectTab(i));tab.addEventListener("keydown",e=>{if(e.key==="ArrowLeft"||e.key==="ArrowRight"){e.preventDefault();selectTab(1-i);tabs[1-i].focus();}});});
  for(const form of [yearForm,periodForm,settingsForm])form.addEventListener("keydown",e=>{
    if(e.key!=="Enter"||e.target.tagName!=="INPUT")return;
    const items=Array.from(form.querySelectorAll("input,select")).filter(el=>!el.disabled&&!el.hidden);
    const index=items.indexOf(e.target);
    if(index>=0&&index<items.length-1){e.preventDefault();items[index+1].focus();}
  });
  writeState(true);
  refresh().then(()=>{writeState(false);message("");}).catch(e=>{message(e.message,true);writeState(true);root.querySelectorAll("input,select,button").forEach(el=>el.disabled=true);});
})();