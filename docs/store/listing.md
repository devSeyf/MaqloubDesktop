# Microsoft Store listing – Maqloub

Copy these texts into Partner Center (Store listings → English / Arabic).
Images are in `docs/store/images/` (regenerate with `dotnet run --project tools/Maqloub.Snapshots -- store`).

---

## English (en-us)

**Product name:** Maqloub

**Short description** (up to 100 chars)
Typed in the wrong keyboard layout? Select the text, press one shortcut, and it's fixed.

**Description**
Typed a whole sentence before noticing the keyboard was on the wrong language? Maqloub fixes it in a second.

Select the text, press your shortcut (Ctrl + Shift + Space by default), and Maqloub replaces it with what you meant to type. It then switches your keyboard to the right language so you can keep typing.

• Works with any two keyboard layouts installed in Windows: Arabic, English, Turkish, French, Russian, Hebrew, Persian and more.
• Works in almost any app: browsers, Word, chat apps, code editors.
• Nothing selected? It fixes the wrongly typed words at the end of the line.
• Undo button after every flip, or press the shortcut again.
• Switches your keyboard layout for you after flipping (optional).
• Fixes Caps Lock mistakes too: hELLO becomes Hello.
• Optional third layout: press the shortcut again to try the next one.
• Excluded apps: turn the shortcut off in games or apps that use the same keys.
• English and Arabic interface.
• Starts with Windows and stays quietly in the tray.
• 100% offline. No account, no ads, no data collection.

**What's new in this version**
First Microsoft Store release.

**Features** (one per line, up to 20)
Fix text typed on the wrong keyboard layout with one shortcut
Works with any two installed Windows keyboard layouts
Switches the keyboard layout automatically after fixing
Fix the end of the line without selecting anything
Undo button after every flip
Fixes text typed with Caps Lock on by mistake
Optional third keyboard layout
Excluded apps list for games and special apps
English and Arabic interface
Starts with Windows, lives in the tray
Fully offline, no data collection

**Search terms** (up to 7)
keyboard layout, wrong language, arabic keyboard, text converter, layout switcher, typing fix, layout fixer

**Screenshots:** `store-1-en.png`, `store-2-en.png`

---

## العربية (ar-sa)

**اسم المنتج:** مقلوب

**وصف مختصر**
كتبت على لغة الكيبورد الغلط؟ حدد النص واضغط اختصاراً واحداً ويتصلّح فوراً.

**الوصف**
كتبت جملة كاملة ثم انتبهت أن الكيبورد على اللغة الغلط؟ مقلوب يصلحها في ثانية.

حدد النص واضغط الاختصار (افتراضياً Ctrl + Shift + Space)، فيستبدله مقلوب بما كنت تقصد كتابته، ثم يبدّل لغة الكيبورد إلى اللغة الصحيحة لتكمل الكتابة مباشرة.

• يعمل مع أي لغتين مثبتتين في Windows: العربية، الإنجليزية، التركية، الفرنسية، الروسية، العبرية، الفارسية وغيرها.
• يعمل في أغلب البرامج: المتصفح، Word، برامج المحادثة، محررات الأكواد.
• لم تحدد شيئاً؟ يصلح الكلمات المكتوبة غلط في آخر السطر.
• زر تراجع بعد كل قلب، أو اضغط الاختصار مرة ثانية.
• يبدّل لغة الكيبورد تلقائياً بعد القلب (اختياري).
• يصحح النص المكتوب وCaps Lock شغّال بالغلط: hELLO تصبح Hello.
• لغة ثالثة اختيارية: اضغط الاختصار مرة ثانية لتجربة اللغة التالية.
• قائمة برامج مستثناة: أوقف الاختصار داخل الألعاب أو البرامج التي تستخدم نفس الأزرار.
• واجهة بالعربي والإنجليزي.
• يعمل مع بدء تشغيل Windows ويبقى بهدوء بجانب الساعة.
• يعمل بالكامل بدون إنترنت. بلا حساب، بلا إعلانات، ولا يجمع أي بيانات.

**الجديد في هذه النسخة**
أول إصدار على متجر مايكروسوفت.

**المزايا**
صحّح النص المكتوب على لغة الكيبورد الغلط باختصار واحد
يعمل مع أي لغتين مثبتتين في Windows
يبدّل لغة الكيبورد تلقائياً بعد التصحيح
صحّح آخر السطر بدون تحديد أي شيء
زر تراجع بعد كل قلب
يصحح النص المكتوب مع Caps Lock
يدعم لغة كيبورد ثالثة
قائمة برامج مستثناة للألعاب والبرامج الخاصة
واجهة بالعربي والإنجليزي
يعمل مع بدء Windows ويبقى بجانب الساعة
بدون إنترنت ولا يجمع أي بيانات

**كلمات البحث**
لغة الكيبورد, كيبورد عربي, تحويل النص, لغة غلط, مقلوب, تبديل اللغة, keyboard layout

**الصور:** `store-1-ar.png`, `store-2-ar.png`

---

## Other Partner Center fields

| Field | Value |
|---|---|
| Category | Productivity (sub-category: none) or Utilities & tools |
| Price | Free |
| Privacy policy URL | Publish `docs/store/privacy-policy.md` (for example on GitHub) and paste its link |
| Age rating | IARC questionnaire: no violence, no user interaction, no data sharing → 3+ |
| Restricted capability `runFullTrust` | Justification: "Maqloub is a desktop (Win32) app. It registers a global shortcut and sends Ctrl+C / Ctrl+V to the active window to convert the selected text." |
| Store logo | `docs/store/images/logo-300.png` (1:1) |

## Before submitting

1. In Partner Center reserve the name **Maqloub**, then open *Product identity* and build with the exact values:
   ```powershell
   .\build-msix.ps1 -IdentityName "<Package/Identity/Name>" -Publisher "<Package/Identity/Publisher>" -PublisherDisplayName "<Publisher display name>"
   ```
   The Store signs the package itself, so no certificate is needed for submission.
2. Run the Windows App Certification Kit on the `.msix` (needs an administrator PowerShell):
   ```powershell
   & "C:\Program Files (x86)\Windows Kits\10\App Certification Kit\appcert.exe" test -appxpackagepath ".\artifacts\msix\Maqloub_1.0.0.0_x64.msix" -reportoutputpath ".\artifacts\wack-report.xml"
   ```
3. Upload the `.msix` (optionally also an arm64 build: `.\build-msix.ps1 -Architecture arm64`).
