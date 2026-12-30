// Shared labels and date control; reusable by every accounting screen.
window.AccountingUi = (() => {
  "use strict";
  const arabic = {
  "Company & Financial Year": "الشركة والسنة المالية",
  "Set your fiscal calendar and accounting preferences.": "حدد السنة المالية والفترات المحاسبية.",
  "Financial year & periods": "السنة المالية والفترات",
  "Accounting settings": "إعدادات المحاسبة",
  "Accounting setup": "إعدادات المحاسبة",
  "Financial years": "السنوات المالية",
  "Manage the start and end dates of each financial year.": "إدارة تاريخ بداية ونهاية السنة المالية.",
  "Add financial year": "إضافة سنة مالية",
  "Year name": "اسم السنة",
  "Arabic name": "الاسم بالعربية",
  "(optional)": "(اختياري)",
  "Start date": "من تاريخ",
  "End date": "إلى تاريخ",
  "Cancel": "إلغاء",
  "Save financial year": "حفظ السنة المالية",
  "Financial year": "السنة المالية",
  "Periods": "الفترات",
  "Action": "الإجراء",
  "Date range": "نطاق التاريخ",
  "Accounting periods": "الفترات المحاسبية",
  "Create monthly periods or define a custom date range.": "إنشاء فترات شهرية أو تحديد فترة مخصصة.",
  "Generate monthly periods": "إنشاء الفترات الشهرية",
  "Add custom period": "إضافة فترة مخصصة",
  "Period name": "اسم الفترة",
  "Save period": "حفظ الفترة",
  "Period": "الفترة",
  "Status": "الحالة",
  "Reporting preferences": "تفضيلات التقارير",
  "Choose accounting basis and report language.": "اختر أساس المحاسبة ولغة التقارير.",
  "Reporting basis": "أساس المحاسبة",
  "Unspecified": "غير محدد",
  "Accrual": "الاستحقاق",
  "Cash": "النقدي",
  "Reporting language": "لغة التقارير",
  "English & Arabic": "الإنجليزية والعربية",
  "English": "الإنجليزية",
  "Arabic": "العربية",
  "Legal details": "البيانات القانونية",
  "Legal form": "الشكل القانوني",
  "Registration no.": "رقم التسجيل",
  "Tax identifier": "الرقم الضريبي",
  "Save settings": "حفظ الإعدادات",
  "Reason": "السبب",
  "Confirm": "تأكيد",
  "New financial year": "سنة مالية جديدة",
  "Edit financial year": "تعديل السنة المالية",
  "Edit": "تعديل",
  "Open": "مفتوحة",
  "Locked": "مغلقة",
  "Lock": "إغلاق",
  "Reopen": "إعادة فتح",
  "Reopen accounting period": "إعادة فتح الفترة المحاسبية",
  "Lock accounting period": "إغلاق الفترة المحاسبية",
  "Reopening permits authorized accounting changes. Enter the reason.": "تسمح إعادة الفتح بالتعديلات المحاسبية المصرح بها. أدخل السبب.",
  "Lock period": "إغلاق الفترة",
  "Reopen period": "إعادة فتح الفترة",
  "Lock this period to prevent normal postings.": "إغلاق هذه الفترة لمنع الترحيل المحاسبي المعتاد.",
  "No financial years yet.": "لا توجد سنوات مالية حتى الآن.",
  "No financial year": "لا توجد سنة مالية",
  "No periods yet. Generate monthly periods or add a custom period.": "لا توجد فترات. أنشئ الفترات الشهرية أو أضف فترة مخصصة.",
  "Create a financial year first.": "أنشئ سنة مالية أولاً.",
  "Accounting Settings": "إعدادات المحاسبة",
  "Manage reporting preferences and legal details.": "إدارة تفضيلات التقارير والبيانات القانونية.",
  "Company details": "بيانات الشركة",
  "Company name": "اسم الشركة",
  "Branch": "الفرع",
  "Address": "العنوان",
  "Store code": "رمز المتجر",
  "POS number": "رقم نقطة البيع",
  "Phone": "الهاتف",
  "Email": "البريد الإلكتروني",
  "WhatsApp": "واتساب",
  "decimals": "منازل عشرية",
  "Financial year saved.": "تم حفظ السنة المالية.",
  "Accounting period saved.": "تم حفظ الفترة المحاسبية.",
  "Monthly periods generated.": "تم إنشاء الفترات الشهرية.",
  "Period locked.": "تم إغلاق الفترة.",
  "Period reopened.": "تم إعادة فتح الفترة.",
  "Accounting settings saved.": "تم حفظ إعدادات المحاسبة.",
  "Saved.": "تم الحفظ.",
  "Saved successfully. Refresh the page to see the latest values.": "تم الحفظ. حدّث الصفحة لرؤية أحدث القيم.",
  "Accounting access is not permitted.": "لا يسمح بالوصول إلى المحاسبة.",
  "Accounting setup access is not permitted.": "لا يسمح بالوصول إلى إعدادات المحاسبة.",
  "Unable to save. Please check the details and try again.": "تعذر الحفظ. تحقق من البيانات وحاول مرة أخرى.",
  "Financial years cannot overlap.": "لا يمكن أن تتداخل السنوات المالية.",
  "Enter a valid financial year date range.": "أدخل نطاق تاريخ صحيح للسنة المالية.",
  "Year dates cannot change when accounting periods exist.": "لا يمكن تغيير تواريخ السنة عند وجود فترات محاسبية.",
  "Financial year not found.": "السنة المالية غير موجودة.",
  "Enter a valid period range.": "أدخل نطاق فترة صحيح.",
  "Select a financial year containing the entire period.": "اختر سنة مالية تشمل الفترة كاملة.",
  "Accounting periods cannot overlap.": "لا يمكن أن تتداخل الفترات المحاسبية.",
  "Use manual periods for years spanning more than 24 months.": "أنشئ الفترات يدوياً للسنوات التي تتجاوز 24 شهراً.",
  "Accounting period not found.": "الفترة المحاسبية غير موجودة.",
  "Reopen reason is required.": "سبب إعادة الفتح مطلوب.",
  "Select a reporting basis.": "اختر أساس المحاسبة.",
  "Select a reporting language.": "اختر لغة التقارير.",
  "Reporting basis locked after posting.": "أساس المحاسبة مغلق بعد الترحيل.",
  "Reporting basis cannot change after posting.": "لا يمكن تغيير أساس المحاسبة بعد الترحيل.",
  "Start and end dates are required.": "تاريخا البداية والنهاية مطلوبان.",
  "Enter a valid date as dd-MM-yyyy.": "أدخل تاريخاً صحيحاً بصيغة يوم-شهر-سنة.",
  "Date is outside the selected financial year.": "التاريخ خارج نطاق السنة المالية المحددة.",
  "Financial year name is required.": "اسم السنة المالية مطلوب.",
  "Period name is required.": "اسم الفترة مطلوب.",
  "Input is too long.": "النص المدخل طويل جداً.",
  "Accounting company not found.": "الشركة المحاسبية غير موجودة.",
  "This record has changed. Refresh and try again.": "تم تعديل السجل. حدّث الصفحة وحاول مرة أخرى.",
  "Session expired. Sign in again, then retry.": "انتهت الجلسة. سجّل الدخول مجدداً ثم حاول مرة أخرى.",
  "Invalid response from the accounting server.": "استجابة غير صالحة من خادم المحاسبة.",
  "Check the highlighted values and try again.": "تحقق من القيم المحددة وحاول مرة أخرى.",
  "Edit accounting period": "تعديل الفترة المحاسبية",
  "Remove": "إزالة",
  "Remove accounting period": "إزالة الفترة المحاسبية",
  "Remove this unused period? The change is recorded in audit history.": "هل تريد إزالة هذه الفترة غير المستخدمة؟ سيتم تسجيل التغيير.",
  "Accounting period removed.": "تمت إزالة الفترة المحاسبية.",
  "Only unused and unlocked fiscal calendars can be corrected.": "يمكن تصحيح التقويم غير المستخدم وغير المغلق فقط.",
  "Select a lock state.": "حدد حالة الإغلاق.",
  "Calendar has uncovered dates.": "توجد تواريخ غير مغطاة في التقويم."
};
  function translator(language) {
    return text => language === "ar" ? (arabic[text] || text) : text;
  }

  function formatDate(value) {
    const parts = String(value || "").slice(0, 10).split("-");
    return parts.length === 3 ? parts[2] + "-" + parts[1] + "-" + parts[0] : "";
  }

  function parseDate(value) {
    const match = /^(\d{2})-(\d{2})-(\d{4})$/.exec(value || "");
    if (!match || match[3] === "0000") return null;
    const iso = match[3] + "-" + match[2] + "-" + match[1];
    const date = new Date(iso + "T00:00:00Z");
    return !Number.isNaN(date.getTime()) && date.toISOString().slice(0, 10) === iso ? iso : null;
  }

  function bindDateInputs(root) {
    root.querySelectorAll("[data-acc-date]").forEach(input => {
      input.addEventListener("input", () => {
        const normalized = input.value.replace(/[٠-٩]/g, digit => String(digit.charCodeAt(0) - 1632))
          .replace(/[۰-۹]/g, digit => String(digit.charCodeAt(0) - 1776));
        const raw = normalized.replace(/\D/g, "").slice(0, 8);
        input.value = raw.slice(0, 2) + (raw.length > 2 ? "-" + raw.slice(2, 4) : "") +
          (raw.length > 4 ? "-" + raw.slice(4) : "");
        input.setCustomValidity("");
      });
    });
  }

  function readForm(form, translate) {
    const result = Object.fromEntries(new FormData(form));
    for (const input of form.querySelectorAll("[data-acc-date]")) {
      const iso = parseDate(input.value);
      let error = !iso ? "Enter a valid date as dd-MM-yyyy." : "";
      if (iso && ((input.dataset.minDate && iso < input.dataset.minDate) ||
        (input.dataset.maxDate && iso > input.dataset.maxDate)))
        error = "Date is outside the selected financial year.";
      input.setCustomValidity(error ? translate(error) : "");
      if (error) {
        input.reportValidity();
        input.focus();
        return null;
      }
      result[input.name] = iso;
    }
    return result;
  }

  async function request(url, token, method = "GET", data) {
    const response = await fetch(url, {
      method, credentials: "same-origin",
      headers: { Accept: "application/json", ...(method === "GET" ? {} : {
        "Content-Type": "application/json", "RequestVerificationToken": token
      }) },
      ...(data === undefined ? {} : { body: JSON.stringify(data) })
    });
    if (response.redirected || response.status === 401)
      throw new Error("Session expired. Sign in again, then retry.");
    const contentType = response.headers.get("content-type") || "";
    if (!contentType.includes("json")) {
      if (response.status === 403) throw new Error("Accounting access is not permitted.");
      throw new Error("Invalid response from the accounting server.");
    }
    let body;
    try { body = await response.json(); }
    catch { throw new Error("Invalid response from the accounting server."); }
    if (!body || typeof body !== "object" || Array.isArray(body))
      throw new Error("Invalid response from the accounting server.");
    if (!response.ok) {
      const error = new Error(body.message || (response.status === 403 ? "Accounting access is not permitted." :
        body.errors ? "Check the highlighted values and try again." : "Unable to save. Please check the details and try again."));
      error.fields = body.errors;
      throw error;
    }
    if (method !== "GET" && typeof body.message !== "string")
      throw new Error("Invalid response from the accounting server.");
    return body;
  }

  function bindEnterNavigation(form) {
    form.addEventListener("keydown", e => {
      if (e.key !== "Enter" || e.target.tagName !== "INPUT") return;
      const fields = [...form.querySelectorAll("input,select")].filter(el =>
        !el.disabled && !el.readOnly && !el.hidden && el.type !== "hidden" && el.getClientRects().length);
      const index = fields.indexOf(e.target);
      if (index >= 0 && index < fields.length - 1) {
        e.preventDefault();
        fields[index + 1].focus();
      }
    });
  }

  return { translator, formatDate, parseDate, bindDateInputs, readForm, request, bindEnterNavigation };
})();
