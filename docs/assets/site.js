// Maqloub site: language switch, the "Try it" converter and the hero demo.
(() => {
  // Flip to true once the app is live on the Microsoft Store.
  const STORE_LIVE = false;

  /* ---------- Translations ---------- */
  const ar = {
    pageTitle: "مقلوب · صحّح النص المكتوب على لغة الكيبورد الغلط",
    name: "مقلوب",
    navFeatures: "المزايا",
    navHow: "طريقة الاستخدام",
    navFaq: "أسئلة",
    eyebrow: "مجاني لـ Windows 10 و 11",
    heroTitle: "كتبت على لغة الكيبورد الغلط؟",
    heroLead: "حدد النص واضغط اختصاراً واحداً، ومقلوب يصلحه. وبعدها يبدّل لغة الكيبورد إلى اللغة الصحيحة لتكمل الكتابة مباشرة.",
    storeBtn: "حمّله من Microsoft Store",
    storeSoon: "قريباً على Microsoft Store",
    tryBtn: "جرّبه هنا",
    heroMeta: "بلا حساب · بلا إعلانات · يعمل بدون إنترنت",
    toastTitle: "تم القلب إلى العربية",
    toastBody: "وتبدّلت لغة الكيبورد أيضاً.",
    toastTitleEn: "تم القلب إلى الإنجليزية",
    undo: "تراجع",
    tryTitle: "جرّبه هنا مباشرة",
    tryLead: "اكتب والكيبورد على اللغة الغلط، ثم اضغط الزر (أو Ctrl + Shift + Space). هذه التجربة تقلب بين الإنجليزية (US) والعربية (101)، أما البرنامج فيعمل مع أي لغات عندك.",
    tryPlaceholder: "lvpfh fhguhgl",
    flip: "اقلب",
    examples: "أمثلة:",
    featuresTitle: "كل ما تحتاجه، ولا شيء زائد",
    f1t: "أي لغتين",
    f1d: "العربية، الإنجليزية، التركية، الفرنسية، الروسية، العبرية، الفارسية وغيرها. أي لغة مثبتة في Windows.",
    f2t: "يبدّل لغة الكيبورد",
    f2d: "بعد تصحيح النص يبدّل مقلوب لغة الكيبورد إلى الصحيحة لتكمل الكتابة.",
    f3t: "بدون تحديد",
    f3d: "لم تحدد شيئاً؟ يصلح الكلمات المكتوبة غلط في آخر السطر.",
    f4t: "تراجع في أي وقت",
    f4d: "زر تراجع صغير بعد كل قلب، أو اضغط الاختصار مرة ثانية لترجع النص الأصلي.",
    f5t: "أخطاء Caps Lock",
    f5d: "<code>hELLO wORLD</code> تصبح <code>Hello World</code>، ويُطفأ Caps Lock.",
    f6t: "برامج مستثناة",
    f6d: "أوقف الاختصار داخل الألعاب أو البرامج التي تستخدم نفس الأزرار.",
    f7t: "عربي وإنجليزي",
    f7d: "البرنامج كله متوفر باللغتين، مع واجهة من اليمين لليسار.",
    f8t: "خصوصيتك أولاً",
    f8d: "يعمل بالكامل بدون إنترنت. بلا حساب ولا إحصائيات، ونصك لا يغادر جهازك.",
    howTitle: "طريقة الاستخدام",
    s1t: "اضبطه مرة واحدة",
    s1d: "اختر لغتي الكيبورد والاختصار، ثم اضغط حفظ. ينتظر مقلوب بهدوء بجانب الساعة.",
    s2t: "حدد النص",
    s2d: "في أي برنامج: المتصفح، Word، واتساب، محرر الأكواد. أو لا تحدد شيئاً لتصحيح آخر السطر.",
    s3t: "اضغط الاختصار",
    s3d: "Ctrl + Shift + Space افتراضياً. يتصلّح النص ويصبح الكيبورد على اللغة الصحيحة.",
    shot1: "نافذة الإعدادات",
    shot2: "بعد كل قلب",
    faqTitle: "أسئلة",
    q1: "هل هو مترجم؟",
    a1: "لا. هو يصلح أخطاء لغة الكيبورد: <code>lvpfh</code> المكتوبة على كيبورد إنجليزي تصبح <b>مرحبا</b>، لأنها نفس الأزرار على الكيبورد العربي.",
    q2: "هل يرسل نصي إلى أي مكان؟",
    a2: "لا. مقلوب لا يتصل بالإنترنت أبداً، ويستجيب لاختصاره فقط ولا يسجّل ما تكتبه. اقرأ <a href=\"privacy.html\">سياسة الخصوصية</a>.",
    q3: "لماذا لا يعمل في بعض البرامج؟",
    a3: "لا يسمح Windows للبرامج العادية بتعديل النص داخل البرامج التي تعمل كمسؤول (Administrator). في هذه الحالة يُظهر مقلوب رسالة قصيرة بدل أن يفشل بصمت.",
    q4: "ما اللغات المدعومة؟",
    a4: "أي لغتين مثبتتين في Windows، ولغة ثالثة اختيارية. أضف اللغات من الإعدادات ← الوقت واللغة ← اللغة والمنطقة.",
    q5: "هل هو مجاني؟",
    a5: "نعم، مجاني ومفتوح المصدر. الكود على <a href=\"https://github.com/devSeyf/MaqloubDesktop\">GitHub</a>.",
    q6: "وجدت مشكلة أو عندي فكرة.",
    a6: "<a href=\"https://github.com/devSeyf/MaqloubDesktop/issues/new/choose\">افتح Issue</a> على GitHub. سجل مقلوب (الإعدادات ← حول ← فتح السجل) يساعد كثيراً ولا يحتوي أبداً على نصك.",
    finalTitle: "لا تعِد الكتابة. اقلبها.",
    privacy: "الخصوصية",
    feedback: "ملاحظات",
    privacyTitle: "مقلوب · سياسة الخصوصية",
    backHome: "← الصفحة الرئيسية",
  };
  const en = { toastTitleEn: "Flipped to English", pageTitle: document.title, privacyTitle: document.title };

  const root = document.documentElement;
  const nodes = [...document.querySelectorAll("[data-i18n]")];
  nodes.forEach(el => { en[el.dataset.i18n] ??= el.innerHTML; });
  const placeholders = [...document.querySelectorAll("[data-i18n-placeholder]")];
  placeholders.forEach(el => { en[el.dataset.i18nPlaceholder] ??= el.placeholder; });

  let lang = "en";
  const t = key => (lang === "ar" ? ar[key] : en[key]) ?? en[key] ?? key;

  function setLang(next, save) {
    lang = next === "ar" ? "ar" : "en";
    root.lang = lang;
    root.dir = lang === "ar" ? "rtl" : "ltr";
    nodes.forEach(el => { el.innerHTML = t(el.dataset.i18n); });
    placeholders.forEach(el => { el.placeholder = t(el.dataset.i18nPlaceholder); });
    document.title = t(document.body.dataset.page === "privacy" ? "privacyTitle" : "pageTitle");
    document.querySelectorAll("[data-lang-toggle]").forEach(b => { b.textContent = lang === "ar" ? "English" : "العربية"; });
    document.querySelectorAll("[data-shot-en]").forEach(img => { img.src = lang === "ar" ? img.dataset.shotAr : img.dataset.shotEn; });
    if (save) { try { localStorage.setItem("maqloub-lang", lang); } catch { /* private mode */ } }
  }

  const params = new URLSearchParams(location.search);
  let saved = null;
  try { saved = localStorage.getItem("maqloub-lang"); } catch { /* private mode */ }
  const preferred = params.get("lang") || saved || ((navigator.language || "").toLowerCase().startsWith("ar") ? "ar" : "en");
  setLang(preferred, false);
  document.querySelectorAll("[data-lang-toggle]").forEach(b =>
    b.addEventListener("click", () => setLang(lang === "ar" ? "en" : "ar", true)));

  if (STORE_LIVE) document.querySelectorAll("[data-store-link]").forEach(a => a.classList.remove("soon"));

  /* ---------- Converter: English (US) <-> Arabic (101) ---------- */
  const enToAr = {
    q: "ض", w: "ص", e: "ث", r: "ق", t: "ف", y: "غ", u: "ع", i: "ه", o: "خ", p: "ح", "[": "ج", "]": "د",
    a: "ش", s: "س", d: "ي", f: "ب", g: "ل", h: "ا", j: "ت", k: "ن", l: "م", ";": "ك", "'": "ط",
    z: "ئ", x: "ء", c: "ؤ", v: "ر", b: "لا", n: "ى", m: "ة", ",": "و", ".": "ز", "/": "ظ", "`": "ذ",
    Q: "َ", W: "ً", E: "ُ", R: "ٌ", T: "لإ", Y: "إ", U: "‘", I: "÷", O: "×", P: "؛", "{": "<", "}": ">",
    A: "ِ", S: "ٍ", D: "]", F: "[", G: "لأ", H: "أ", J: "ـ", K: "،", L: "/", ":": ":", "\"": "\"",
    Z: "~", X: "ْ", C: "}", V: "{", B: "لآ", N: "آ", M: "’", "<": ",", ">": ".", "?": "؟", "~": "ّ",
  };
  const arToEn = {};
  for (const [k, v] of Object.entries(enToAr)) if (!(v in arToEn)) arToEn[v] = k;
  const ligatures = ["لا", "لأ", "لإ", "لآ"];
  const arabicRe = /[؀-ۿ]/;

  function toArabic(s) { return [...s].map(ch => enToAr[ch] ?? ch).join(""); }
  function toEnglish(s) {
    let out = "";
    for (let i = 0; i < s.length;) {
      const pair = s.slice(i, i + 2);
      if (ligatures.includes(pair)) { out += arToEn[pair]; i += 2; continue; }
      out += arToEn[s[i]] ?? s[i];
      i += 1;
    }
    return out;
  }
  function invertedCaps(s) {
    const words = s.match(/[A-Za-z]+/g) || [];
    return words.some(w => /^[a-z][A-Z]+$/.test(w)) && !words.some(w => /^[A-Z]?[a-z]+$/.test(w) && w.length > 1);
  }
  function flip(s) {
    if (arabicRe.test(s)) return { text: toEnglish(s), to: "en" };
    if (invertedCaps(s)) return { text: [...s].map(c => c === c.toUpperCase() ? c.toLowerCase() : c.toUpperCase()).join(""), to: "caps" };
    return { text: toArabic(s), to: "ar" };
  }

  /* ---------- Try it ---------- */
  const input = document.getElementById("try-input");
  const flipBtn = document.getElementById("try-flip");
  if (input && flipBtn) {
    const doFlip = () => {
      const { selectionStart: a, selectionEnd: b, value } = input;
      const hasSelection = b > a;
      const source = hasSelection ? value.slice(a, b) : (value || input.placeholder);
      const result = flip(source).text;
      input.value = hasSelection ? value.slice(0, a) + result + value.slice(b) : result;
      if (hasSelection) input.setSelectionRange(a, a + result.length);
      input.classList.remove("flash"); void input.offsetWidth; input.classList.add("flash");
      input.focus();
    };
    flipBtn.addEventListener("click", doFlip);
    input.addEventListener("keydown", e => {
      if (e.ctrlKey && e.shiftKey && (e.code === "Space" || e.key === " ")) { e.preventDefault(); doFlip(); }
    });
    document.querySelectorAll("[data-example]").forEach(chip => chip.addEventListener("click", () => {
      input.value = chip.dataset.example; input.focus(); input.select();
    }));
  }

  /* ---------- Hero demo ---------- */
  const demoText = document.querySelector("[data-demo-text]");
  const keys = document.querySelector("[data-demo-keys]");
  const toast = document.querySelector("[data-demo-toast]");
  const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  if (demoText && keys && toast) {
    const scenes = [
      { from: "lvpfh fhguhgl", title: "toastTitle" },
      { from: "اثممخ صخقمي", title: "toastTitleEn" },
    ];
    const wait = ms => new Promise(r => setTimeout(r, ms));
    const setLine = s => { demoText.textContent = s; demoText.parentElement.dir = arabicRe.test(s) ? "rtl" : "ltr"; };
    const toastTitle = toast.querySelector("strong");

    async function typeOut(s) {
      setLine("");
      for (const ch of s) { setLine(demoText.textContent + ch); await wait(75); }
    }
    async function play() {
      for (let i = 0; ; i = (i + 1) % scenes.length) {
        const scene = scenes[i];
        await typeOut(scene.from);
        await wait(700);
        demoText.classList.add("selected");
        await wait(500);
        keys.classList.add("show");
        const kbds = [...keys.children];
        for (const k of kbds) { k.classList.add("down"); await wait(120); }
        await wait(250);
        kbds.forEach(k => k.classList.remove("down"));
        demoText.classList.remove("selected");
        setLine(flip(scene.from).text);
        toastTitle.innerHTML = t(scene.title);
        toast.classList.add("show");
        await wait(2600);
        keys.classList.remove("show");
        toast.classList.remove("show");
        await wait(600);
      }
    }
    if (reduced) {
      setLine(flip(scenes[0].from).text);
      toast.classList.add("show");
    } else {
      play();
    }
  }
})();
