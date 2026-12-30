(() => {
  "use strict";
  const root = document.getElementById("acc-setup");
  if (!root) return;
  const api = root.dataset.api;
  const language = root.dataset.language || "en";
  const t = window.AccountingUi.translator(language);
  const token = root.querySelector('input[name="__RequestVerificationToken"]')?.value || "";
  let model = null, yearId = null, editingId = null, editingVersion = null, periodEditing = null, lockedPeriod = null, periodAction = 'lock', busy = false, showYearForm = false, showPeriodForm = false;
  root.innerHTML = `
    <header class="acc-header">
      <div><h1 id="acc-title">${t("Company & Financial Year")}</h1><p class="acc-muted" id="acc-subtitle">${t("Set your fiscal calendar and accounting preferences.")}</p></div>
      <div class="acc-company"><strong id="acc-company-name">—</strong><span class="acc-muted" id="acc-branch-name" hidden></span><span class="acc-muted" id="acc-currency">—</span></div>
    </header>
    <details id="acc-profile" class="acc-profile" hidden><summary>${t("Company details")}</summary><dl id="acc-profile-fields"></dl></details>
    <nav class="acc-tabs" role="tablist" aria-label="${t("Accounting setup")}">
      <button type="button" class="acc-tab" id="acc-calendar-tab" role="tab" aria-controls="acc-calendar" aria-selected="true">${t("Financial year & periods")}</button>
      <button type="button" class="acc-tab" id="acc-settings-tab" role="tab" aria-controls="acc-settings" aria-selected="false" tabindex="-1">${t("Accounting settings")}</button>
    </nav>
    <div id="acc-message-home"><p id="acc-message" class="acc-message" role="status"></p></div>
    <section id="acc-calendar" role="tabpanel" aria-labelledby="acc-calendar-tab">
      <section class="acc-panel">
        <div class="acc-section-head"><div><h2 id="acc-year-title">${t("Financial years")}</h2><p class="acc-muted">${t("Manage the start and end dates of each financial year.")}</p></div><button id="acc-add-year" class="acc-btn" type="button" data-manage hidden>${t("Add financial year")}</button></div>
        <form id="acc-year-form" data-manage hidden>
          <div class="acc-grid">
            <label><span>${t("Year name")} <em>*</em></span><input name="nameEn" maxlength="80" placeholder="e.g. FY 2027" required></label>
            <label><span>${t("Arabic name")} <small>${t("(optional)")}</small></span><input name="nameAr" maxlength="80" dir="auto"></label>
            <label><span>${t("Start date")} <em>*</em></span><input name="startDate" type="text" data-acc-date inputmode="numeric" placeholder="dd-MM-yyyy" maxlength="10" autocomplete="off" dir="ltr" required></label>
            <label><span>${t("End date")} <em>*</em></span><input name="endDate" type="text" data-acc-date inputmode="numeric" placeholder="dd-MM-yyyy" maxlength="10" autocomplete="off" dir="ltr" required></label>
          </div>
          <div class="acc-actions"><button id="acc-cancel-edit" class="acc-btn secondary" type="button" hidden>${t("Cancel")}</button><button type="submit" class="acc-btn">${t("Save financial year")}</button></div>
        </form>
        <div class="acc-table-scroll"><table aria-label="${t("Financial years")}"><thead><tr><th>${t("Financial year")}</th><th><span class="acc-desktop-date">${t("Start date")}</span><span class="acc-mobile-date">${t("Date range")}</span></th><th>${t("End date")}</th><th>${t("Periods")}</th><th id="acc-year-action" class="acc-right">${t("Action")}</th></tr></thead><tbody id="acc-years"></tbody></table></div>
      </section>
      <section class="acc-panel">
        <div class="acc-section-head">
          <div><h2>${t("Accounting periods")}</h2><p class="acc-muted">${t("Create monthly periods or define a custom date range.")}</p></div>
          <div class="acc-year-select"><label for="acc-year-filter">${t("Financial year")}</label><select id="acc-year-filter" aria-label="${t("Financial year")}"></select></div>
        </div>
        <p id="acc-calendar-gap" class="acc-muted" hidden>${t("Calendar has uncovered dates.")}</p>
        <div id="acc-period-controls" data-manage hidden>
          <div class="acc-actions acc-period-actions"><button type="button" class="acc-btn" id="acc-generate">${t("Generate monthly periods")}</button><button type="button" class="acc-btn secondary" id="acc-add-period">${t("Add custom period")}</button></div>
          <form id="acc-period-form" hidden>
            <h3 id="acc-period-form-title" hidden>${t("Edit accounting period")}</h3>
            <div class="acc-grid">
              <label><span>${t("Period name")} <em>*</em></span><input name="name" maxlength="80" placeholder="e.g. 2027-01" required></label>
              <label><span>${t("Start date")} <em>*</em></span><input name="startDate" type="text" data-acc-date inputmode="numeric" placeholder="dd-MM-yyyy" maxlength="10" autocomplete="off" dir="ltr" required></label>
              <label><span>${t("End date")} <em>*</em></span><input name="endDate" type="text" data-acc-date inputmode="numeric" placeholder="dd-MM-yyyy" maxlength="10" autocomplete="off" dir="ltr" required></label>
            </div>
            <div class="acc-actions"><button type="button" id="acc-remove-period" class="acc-btn secondary acc-remove" hidden>${t("Remove")}</button><button type="button" id="acc-cancel-period" class="acc-btn secondary">${t("Cancel")}</button><button class="acc-btn" type="submit">${t("Save period")}</button></div>
          </form>
        </div>
        <div class="acc-table-scroll"><table aria-label="${t("Accounting periods")}"><thead><tr><th>${t("Period")}</th><th><span class="acc-desktop-date">${t("Start date")}</span><span class="acc-mobile-date">${t("Date range")}</span></th><th>${t("End date")}</th><th>${t("Status")}</th><th id="acc-period-action" class="acc-right">${t("Action")}</th></tr></thead><tbody id="acc-periods"></tbody></table></div>
      </section>
    </section>
    <section id="acc-settings" role="tabpanel" aria-labelledby="acc-settings-tab" hidden>
      <section class="acc-panel">
        <div class="acc-section-head"><div><h2>${t("Reporting preferences")}</h2><p class="acc-muted">${t("Choose accounting basis and report language.")}</p></div></div>
        <form id="acc-settings-form">
          <div class="acc-grid acc-settings-main">
            <label><span>${t("Reporting basis")} <em>*</em></span><select name="reportingBasis"><option value="Unspecified">${t("Unspecified")}</option><option value="Accrual">${t("Accrual")}</option><option value="Cash">${t("Cash")}</option></select><small id="acc-basis-locked" hidden>${t("Reporting basis locked after posting.")}</small></label>
            <label><span>${t("Reporting language")} <em>*</em></span><select name="reportingLanguage"><option value="Both">${t("English & Arabic")}</option><option value="EN">${t("English")}</option><option value="AR">${t("Arabic")}</option></select></label>
          </div>
          <div class="acc-divider"><h2>${t("Legal details")} <small>${t("(optional)")}</small></h2></div>
          <div class="acc-grid acc-settings-legal">
            <label><span>${t("Legal form")}</span><input name="legalForm" maxlength="80"></label>
            <label><span>${t("Registration no.")}</span><input name="registrationNo" maxlength="80"></label>
            <label><span>${t("Tax identifier")}</span><input name="taxIdentifier" maxlength="80"></label>
          </div>
          <div class="acc-actions" data-manage><button class="acc-btn" type="submit">${t("Save settings")}</button></div>
        </form>
      </section>
    </section>
    <dialog id="acc-lock-dialog" aria-labelledby="acc-lock-title">
      <h2 id="acc-lock-title"></h2><p id="acc-lock-description" class="acc-muted"></p>
      <form id="acc-lock-form"><p id="acc-dialog-message" class="acc-message error" role="alert" hidden></p><label id="acc-reason-label" hidden>${t("Reason")} <em>*</em><textarea name="reason" maxlength="500" rows="3"></textarea></label>
      <div class="acc-actions"><button type="button" id="acc-lock-cancel" class="acc-btn secondary">${t("Cancel")}</button><button type="submit" id="acc-lock-confirm" class="acc-btn">${t("Confirm")}</button></div></form>
    </dialog>`;
  const $ = id => root.querySelector("#" + id);
  const yearForm = $("acc-year-form"), periodForm = $("acc-period-form"), settingsForm = $("acc-settings-form");
  const msg = $("acc-message"), yearFilter = $("acc-year-filter");
  const dateValue = value => value ? String(value).slice(0,10) : "";
  const formatDate = window.AccountingUi.formatDate;
  const formData = form => window.AccountingUi.readForm(form,t);
  window.AccountingUi.bindDateInputs(root);
  function message(text, error=false, form=null) {
    if (error && form) form.insertBefore(msg, form.querySelector(".acc-actions"));
    else $("acc-message-home").append(msg);
    msg.textContent=text ? t(text) : ""; msg.classList.toggle("error",error);
    msg.setAttribute("role",error?"alert":"status");
  }
  async function request(path, method="GET", data) {
    return window.AccountingUi.request(api+path, token, method, data);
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
      if(cursor<=end){if(end>=last)return null;cursor=addDays(end,1);}
      if(cursor>last)return null;
    }
    return cursor<=last?{start:cursor,end:last}:null;
  }
  function button(label, action) {
    const el=document.createElement("button");el.type="button";el.className="acc-btn link";el.textContent=t(label);el.addEventListener("click",action);return el;
  }
  function empty(body, text, span) {
    const tr=document.createElement("tr");const td=cell(tr,t(text),"acc-empty");td.colSpan=span;body.append(tr);
  }
  function writeState(flag) {
    busy=flag;
    root.querySelectorAll("button[type=submit],#acc-generate").forEach(b=>b.disabled=flag || !model);
    if(!flag && model) $("acc-generate").disabled=!model.canGeneratePeriods || !yearId || model.periods.some(p=>p.financialYearId===yearId);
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
      const form=focus?.closest("form");
      if($("acc-lock-dialog").open){
        $("acc-dialog-message").hidden=false;$("acc-dialog-message").textContent=t(error.message);
      } else {
        let detail=error.message;
        if (error.fields && form) {
          const fieldName=Object.keys(error.fields)[0]?.split(".").pop()?.toLowerCase();
          const field=[...form.elements].find(el=>el.name?.toLowerCase()===fieldName);
          if(field){field.setAttribute("aria-invalid","true");focus=field;}
          const validation=Object.values(error.fields).flat()[0];
          if(typeof validation==="string")detail=validation;
        }
        message(detail,true,form);
      }
      if(focus)focus.focus();
    }
    finally{writeState(false);}
  }
  function setYearForm(open) {
    open=!!(editingId?model?.canEditYear:model?.canAddYear)&&open;
    showYearForm=open;
    yearForm.hidden=!open;
    $("acc-add-year").hidden=!model?.canAddYear||open;
    $("acc-cancel-edit").hidden=!model?.years.length;
    $("acc-year-title").textContent=t(open?(editingId?"Edit financial year":"New financial year"):"Financial years");
  }
  function resetYear() {
    editingId=null; editingVersion=null;
    message('');
    yearForm.reset();
    yearForm.elements.startDate.readOnly=false;
    yearForm.elements.endDate.readOnly=false;
    setYearForm(!model?.years.length);
  }
  function editYear(year) {
    editingId=year.id;editingVersion=year.version;message('');yearForm.elements.nameEn.value=year.nameEn;
    yearForm.elements.nameAr.value=year.nameAr || "";
    yearForm.elements.startDate.value=formatDate(year.startDate);yearForm.elements.endDate.value=formatDate(year.endDate);
    const hasPeriods=model.periods.some(period=>period.financialYearId===year.id);
    yearForm.elements.startDate.readOnly=hasPeriods;
    yearForm.elements.endDate.readOnly=hasPeriods;
    setYearForm(true);yearForm.elements.nameEn.focus();
  }
  function renderPeriods() {
    const body=$("acc-periods");body.replaceChildren();
    const selected=model.periods.filter(p=>p.financialYearId===yearId).sort((a,b)=>dateValue(a.startDate).localeCompare(dateValue(b.startDate)));
    const showActions=model.canLockPeriods||selected.some(p=>p.canCorrect);
    $("acc-period-action").hidden=!showActions;
    if(!selected.length)empty(body,yearId?"No periods yet. Generate monthly periods or add a custom period.":"Create a financial year first.",showActions?5:4);
    for(const p of selected){
      const tr=document.createElement("tr");cell(tr,p.name);dateCells(tr,p);
      const badge=document.createElement("span");badge.className="acc-pill"+(p.isLocked?" locked":"");badge.textContent=t(p.isLocked?"Locked":"Open");cell(tr,badge);
      if(showActions){
        const actions=document.createElement("div");actions.className="acc-row-actions";
        if(p.canCorrect){
          actions.append(button("Edit",()=>editPeriod(p)));
        }
        if(model.canLockPeriods)actions.append(button(p.isLocked?"Reopen":"Lock",()=>openLock(p)));
        cell(tr,actions,"acc-right");
      }
      body.append(tr);
    }
    const year=model.years.find(y=>y.id===yearId);
    const gap=firstGap(year,selected);
    const start=year?new Date(dateValue(year.startDate)+"T00:00:00Z"):null;
    const end=year?new Date(dateValue(year.endDate)+"T00:00:00Z"):null;
    const months=start&&end?(end.getUTCFullYear()-start.getUTCFullYear())*12+end.getUTCMonth()-start.getUTCMonth()+1:0;
    $("acc-calendar-gap").hidden=!gap||!selected.length;
    $("acc-period-controls").hidden=!periodEditing&&(!gap || !(model.canAddPeriod||(model.canGeneratePeriods&&!selected.length&&months<=24)));
    $("acc-generate").hidden=!model.canGeneratePeriods||selected.length>0||showPeriodForm||months>24;
    $("acc-generate").disabled=busy||!model.canGeneratePeriods||!gap||selected.length>0;
    $("acc-add-period").hidden=showPeriodForm||!model.canAddPeriod;
    periodForm.hidden=!periodEditing&&(!gap||!showPeriodForm||!model.canAddPeriod);
    $("acc-period-form-title").hidden=!periodEditing;
    $("acc-remove-period").hidden=!periodEditing;
    if(year){
      for(const name of ["startDate","endDate"]){periodForm.elements[name].dataset.minDate=dateValue(year.startDate);periodForm.elements[name].dataset.maxDate=dateValue(year.endDate);}
    }
  }
  function localName(en,ar){return language==="ar"&&ar?ar:en;}
  function renderProfile() {
    const p=model.profile||{};
    const branch=localName(p.branchEn,p.branchAr);
    $("acc-company-name").textContent=localName(p.nameEn||model.company.nameEn,p.nameAr||model.company.nameAr);
    $("acc-branch-name").textContent=branch||"";
    $("acc-branch-name").hidden=!branch;
    $("acc-currency").textContent=model.company.baseCurrency+" · "+model.company.precision+" "+t("decimals");
    const fields=$("acc-profile-fields");fields.replaceChildren();
    const values=[
      ["Company name",localName(p.nameEn,p.nameAr)],["Branch",branch],["Address",localName(p.addressEn,p.addressAr)],
      ["Store code",p.storeCode],["POS number",p.posNo],["Phone",p.phone],["Email",p.email],["WhatsApp",p.whatsappNo]
    ];
    for(const [label,value] of values) {
      if(!value)continue;
      const dt=document.createElement("dt"),dd=document.createElement("dd");
      dt.textContent=t(label);dd.textContent=value;fields.append(dt,dd);
    }
    $("acc-profile").hidden=!fields.children.length;
  }
  function render() {
    renderProfile();
    setYearForm(showYearForm||!model.years.length);
    $("acc-settings-tab").hidden=!model.canViewSettings;
    settingsForm.querySelectorAll("input,select,button").forEach(el=>{
      el.disabled=!model.canViewSettings;
      if(model.settings&&el.name)el.value=model.settings[el.name]|| (el.name==="reportingBasis"?"Unspecified":el.name==="reportingLanguage"?"Both":"");
    });
    settingsForm.elements.reportingBasis.disabled=!model.canViewSettings||model.reportingBasisLocked;
    $("acc-basis-locked").hidden=!model.reportingBasisLocked;
    const tbody=$("acc-years");tbody.replaceChildren();yearFilter.replaceChildren();
    $("acc-year-action").hidden=!model.canEditYear;
    if(!model.years.length){empty(tbody,"No financial years yet.",model.canEditYear?5:4);const opt=new Option(t("No financial year"),"");yearFilter.add(opt);yearFilter.disabled=true;}
    else {
      yearFilter.disabled=false;
      for(const y of model.years){
        const tr=document.createElement("tr");cell(tr,localName(y.nameEn,y.nameAr));dateCells(tr,y);
        cell(tr,model.periods.filter(p=>p.financialYearId===y.id).length);
        const actions=document.createElement("div");
        if(model.canEditYear){actions.append(button("Edit",()=>editYear(y)));cell(tr,actions,"acc-right");}
        tbody.append(tr);
        yearFilter.add(new Option(localName(y.nameEn,y.nameAr),String(y.id)));
      }
      if(!model.years.some(y=>y.id===yearId)){
        const today=dateValue(model.businessDate);
        yearId=(model.years.find(y=>dateValue(y.startDate)<=today&&dateValue(y.endDate)>=today)||model.years[0]).id;
      }
      yearFilter.value=String(yearId);
    }
    renderPeriods();writeState(busy);
  }
  async function refresh(){const state=await request("/setup");if(!state.company||!Array.isArray(state.years)||!Array.isArray(state.periods))throw new Error('Invalid response from the accounting server.');model=state;render();}
  function openLock(period){
    lockedPeriod=period;periodAction="lock";
    $("acc-dialog-message").hidden=true;
    $("acc-dialog-message").textContent="";
    $("acc-lock-title").textContent=t(period.isLocked?"Reopen accounting period":"Lock accounting period");
    $("acc-lock-description").textContent=t(period.isLocked?"Reopening permits authorized accounting changes. Enter the reason.":"Lock this period to prevent normal postings.")+" ("+period.name+")";
    $("acc-reason-label").hidden=!period.isLocked;
    const reason=$("acc-lock-form").elements.reason;reason.value="";reason.required=period.isLocked;
    $("acc-lock-confirm").textContent=t(period.isLocked?"Reopen period":"Lock period");
    $("acc-lock-dialog").showModal();
  }
  function editPeriod(period) {
    message("");
    periodEditing=period;showPeriodForm=true;
    periodForm.elements.name.value=period.name;
    periodForm.elements.startDate.value=formatDate(period.startDate);
    periodForm.elements.endDate.value=formatDate(period.endDate);
    renderPeriods();periodForm.elements.name.focus();
  }
  function openRemove(period) {
    periodAction="remove";lockedPeriod=period;
    $("acc-dialog-message").hidden=true;
    $("acc-lock-title").textContent=t("Remove accounting period");
    $("acc-lock-description").textContent=t("Remove this unused period? The change is recorded in audit history.")+" ("+period.name+")";
    $("acc-reason-label").hidden=true;
    const reason=$("acc-lock-form").elements.reason;reason.value="";reason.required=false;
    $("acc-lock-confirm").textContent=t("Remove");
    $("acc-lock-dialog").showModal();
  }
  $("acc-remove-period").addEventListener("click",()=>{if(periodEditing)openRemove(periodEditing);});
  $("acc-lock-cancel").addEventListener("click",()=> $("acc-lock-dialog").close());
  $("acc-lock-form").addEventListener("submit",e=>{
    e.preventDefault();if(!lockedPeriod)return;
    const p=lockedPeriod, reason=e.currentTarget.elements.reason.value;
    if(periodAction==="remove"){
      write("/periods/"+p.id+"/remove","POST",{version:p.version},()=>{periodEditing=null;showPeriodForm=false;periodForm.reset();$("acc-lock-dialog").close();});
      return;
    }
    if(p.isLocked&&!reason.trim()) {e.currentTarget.elements.reason.focus();return;}
    write("/periods/"+p.id+"/lock","POST",{locked:!p.isLocked,reason,version:p.version},()=> $("acc-lock-dialog").close());
  });
  yearForm.addEventListener("submit",e=>{e.preventDefault();const data=formData(yearForm);if(!data)return;const id=editingId;if(id)data.version=editingVersion;write(id?"/years/"+id:"/years",id?"PUT":"POST",data,()=>{editingId=null;editingVersion=null;yearForm.reset();yearForm.elements.startDate.readOnly=false;yearForm.elements.endDate.readOnly=false;showYearForm=false;yearId=null;},yearForm.elements.nameEn);});
  $("acc-cancel-edit").addEventListener("click",resetYear);
  $("acc-add-year").addEventListener("click",()=>{editingId=null;editingVersion=null;message("");yearForm.reset();yearForm.elements.startDate.readOnly=false;yearForm.elements.endDate.readOnly=false;setYearForm(true);yearForm.elements.nameEn.focus();});
  yearForm.elements.startDate.addEventListener("change",()=>{const iso=window.AccountingUi.parseDate(yearForm.elements.startDate.value);if(!yearForm.elements.nameEn.value && iso)yearForm.elements.nameEn.value="FY "+iso.slice(0,4);});
  yearFilter.addEventListener("change",()=>{yearId=Number(yearFilter.value)||null;periodEditing=null;message("");periodForm.reset();showPeriodForm=false;renderPeriods();});
  periodForm.addEventListener("submit",e=>{
    e.preventDefault();const data=formData(periodForm);if(!yearId||!data)return;
    const editing=periodEditing;
    if(editing)data.version=editing.version;
    write(editing?"/periods/"+editing.id:"/years/"+yearId+"/periods",editing?"PUT":"POST",data,
      ()=>{periodEditing=null;periodForm.reset();showPeriodForm=false;},periodForm.elements.name);
  });
  $("acc-generate").addEventListener("click",()=>{if(yearId)write("/years/"+yearId+"/generate","POST",{},()=>{periodForm.reset();showPeriodForm=false;});});
  $("acc-add-period").addEventListener("click",()=>{
    periodEditing=null;message("");
    const year=model.years.find(y=>y.id===yearId);
    const periods=model.periods.filter(p=>p.financialYearId===yearId).sort((a,b)=>dateValue(a.startDate).localeCompare(dateValue(b.startDate)));
    const gap=firstGap(year,periods);
    if(!gap)return;
    const start=new Date(gap.start+"T00:00:00Z");
    const last=new Date(Date.UTC(start.getUTCFullYear(),start.getUTCMonth()+1,0)).toISOString().slice(0,10);
    periodForm.elements.startDate.value=formatDate(gap.start);
    periodForm.elements.endDate.value=formatDate(last<gap.end?last:gap.end);
    periodForm.elements.name.value=gap.start.slice(0,7);
    showPeriodForm=true;renderPeriods();periodForm.elements.name.focus();
  });
  $("acc-cancel-period").addEventListener("click",()=>{periodEditing=null;showPeriodForm=false;message("");periodForm.reset();renderPeriods();});
  settingsForm.addEventListener("submit",e=>{
    e.preventDefault();
    const data=formData(settingsForm);if(!data)return;
    data.version=model.settings.version;
    if(model.reportingBasisLocked)data.reportingBasis=model.settings.reportingBasis;
    write("/settings","POST",data,null,settingsForm.elements.legalForm);
  });
  const tabs=[$("acc-calendar-tab"),$("acc-settings-tab")];
  function selectTab(i){if(tabs[i].hidden)return;tabs.forEach((tab,j)=>{tab.setAttribute("aria-selected",String(i===j));tab.tabIndex=i===j?0:-1;$(tab.getAttribute("aria-controls")).hidden=i!==j;}); $("acc-title").textContent=t(i?"Accounting Settings":"Company & Financial Year");$("acc-subtitle").textContent=t(i?"Manage reporting preferences and legal details.":"Set your fiscal calendar and accounting preferences.");message("");}
  tabs.forEach((tab,i)=>{tab.addEventListener("click",()=>selectTab(i));tab.addEventListener("keydown",e=>{if((e.key==="ArrowLeft"||e.key==="ArrowRight")&&!tabs[1-i].hidden){e.preventDefault();selectTab(1-i);tabs[1-i].focus();}});});
  root.addEventListener("input",e=>e.target.removeAttribute("aria-invalid"));
  for(const form of [yearForm,periodForm,settingsForm])window.AccountingUi.bindEnterNavigation(form);
  writeState(true);
  refresh().then(()=>{writeState(false);message("");}).catch(e=>{message(e.message,true);writeState(true);root.querySelectorAll("input,select,button").forEach(el=>el.disabled=true);});
})();